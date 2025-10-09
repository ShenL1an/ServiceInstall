using DB.Models;
using KertzService2F.common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Ping9719.IoT;
using Ping9719.IoT.PLC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace KertzService2F
{
    public class PlcService
    {
        private readonly ILogger<PlcService> _logger;
        private readonly IConfiguration _config;

        private readonly string plcIP;
        private readonly int plcPort;
        private readonly string _connectionString;
        private MitsubishiMcClient client; // 共用 PLC client

        public PlcService(ILogger<PlcService> logger, IConfiguration config)
        {
            _logger = logger;
            _config = config;

            _connectionString = _config.GetValue<String>("ConnectionStrings:DBConnectionString") ?? throw new Exception("沒有DB連線字串");
            plcIP = _config.GetValue<String>("PLCSettings:Ip") ?? throw new Exception("沒有IP設定");
            plcPort = _config.GetValue<Int32>("PLCSettings:Port");     
        }
        /// <summary>
        /// 連線PLC，若已經連線就不用再連
        /// </summary>
        /// <returns></returns>
        public bool Connect()
        {
            if (client != null && client.IsConnected)
                return true;

            try
            {
                client = new MitsubishiMcClient(MitsubishiVersion.A_1E, plcIP, plcPort, 15000);
                IoTResult result = client.Open();
                _logger.LogInformation(result.IsSucceed.ToString());
                return result.IsSucceed;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return false;
            }
        }

        public string ReadValue()
        {
            if(!Connect())
            {
                return "連線失敗，沒有進行讀取";
            }
            try
            {
                using(DBCT DB = new DBCT(_connectionString))
                {
                    string compid = _config.GetValue<string>("SystemSettings:Compid") ?? "null";
                    string siteid = _config.GetValue<string>("SystemSettings:Siteid") ?? "null";
                    string deptid = _config.GetValue<string>("SystemSettings:DeptId") ?? "null";
                    string level = _config.GetValue<string>("SystemSettings:Level") ?? "null"; // 只是為了批次更新storageTime時用的
                    bool seeCost = _config.GetValue<bool>("LogSettings:SeeAllCost");
                    bool whenDiff = _config.GetValue<bool>("LogSettings:WriteDbWhenDiff");

                    // =========================
                    // 1️.資料庫讀取 (NOLOCK)
                    // =========================
                    List<DDS_MachinePLCMapping> mapping;
                    List<DDS_MachineSignal> signal;

                    var swDbRead = System.Diagnostics.Stopwatch.StartNew();
                    using (var transaction = DB.Database.BeginTransaction(System.Data.IsolationLevel.ReadUncommitted))
                    {
                        var machineIds = DB.Mrp_Machine
                            .Where(x => x.compid == compid && x.siteid == siteid && x.deptid.StartsWith(deptid)) // 科治的樓層還有細分，但前墜不會變
                            .Select(x => x.machineid.Trim())
                            .ToList();

                        mapping = DB.DDS_MachinePLCMapping
                            .Where(x => machineIds.Contains(x.MachineID.Trim()))
                            .ToList();

                        signal = DB.DDS_MachineSignal
                            .Where(x => machineIds.Contains(x.MachineID.Trim()))
                            .ToList();

                        transaction.Commit(); // NOLOCK 讀取完成
                    }
                    swDbRead.Stop();
                    if(seeCost)
                    {
                        _logger.LogInformation($"DB 資料讀取耗時: {swDbRead.Elapsed.TotalSeconds.ToString("F4")} 秒\n");
                    }          
                    DateTime timeNow = DateTime.Now; //用一個變數接現在的時間，這樣更新起來時間才不會有小落差，也可以不用一直用DateTime.Now，可能會有效能問題

                    var swLoop = System.Diagnostics.Stopwatch.StartNew();
                    DB.Database.ExecuteSqlInterpolated(
                        $"EXEC sp_set_session_context @key=N'ForceUpdate', @value={!whenDiff}");
                    

                    foreach (var item in mapping)
                    {
                        var updateData = signal.Where(x => x.MachineID.Trim() == item.MachineID.Trim()).FirstOrDefault(); //保險起見Trim一下
                        int plcValueRaw = client.ReadInt16(item.currentValue).Value;
                        string plcValueForDb = ((decimal)plcValueRaw / 100).ToString("F2"); //PLC裡面存的值很奇怪，Ex.1456其實要被存為14.56，所以要做處理，轉成decimal後在為了存到資料庫而toString
                                                
                        if (updateData != null)
                        {
                            if (whenDiff)
                            {
                                // 值有變動才更新
                                if (updateData.Value.Trim() != plcValueForDb.Trim())
                                {
                                    updateData.Value = plcValueForDb;
                                    updateData.StartTime = timeNow;
                                }
                                else
                                {
                                    continue; // 值沒變就跳過
                                }
                            }
                            else
                            {
                                // 不管值有沒有變，都更新
                                updateData.Value = plcValueForDb;
                                updateData.StartTime = timeNow;
                            }
                        }
                        else
                        {
                            // 如果資料不存在就新增
                            var newSignal = new DDS_MachineSignal
                            {
                                MachineID = item.MachineID.Trim(),
                                SignalName = "CurrentValue",
                                Value = plcValueForDb,
                                StartTime = timeNow,
                                StorageTime = timeNow
                            };
                            DB.DDS_MachineSignal.Add(newSignal);
                            signal.Add(newSignal); // List 更新同步
                        }
                    }
                    swLoop.Stop();
                    if(seeCost)
                    {
                        _logger.LogInformation($"資料比對+PLC讀取迴圈耗時: {swLoop.Elapsed.TotalSeconds.ToString("F4")} 秒\n");
                    }
                    
                    //等每筆資料都處理完之後再一次save所有change。
                    var swSave = System.Diagnostics.Stopwatch.StartNew();
                    DB.SaveChanges();
                    if(seeCost)
                    {
                        _logger.LogInformation($"DB SaveChanges 耗時: {swSave.Elapsed.TotalSeconds.ToString("F4")} 秒\n");
                    }
                    
                    //儲存時間我們批次更新，這樣可以省很多時間
                    var swUpdate = System.Diagnostics.Stopwatch.StartNew();
                    string updateStr = @"
                    UPDATE [DDS_MachineSignal]
                    SET StorageTime = GETDATE()
                    WHERE MachineID LIKE @prefix";
                   
                    DB.Database.ExecuteSqlRaw(updateStr, new SqlParameter("@prefix", level + "%"));
                    swUpdate.Stop();
                    if(seeCost)
                    {
                        _logger.LogInformation($"批次更新 StorageTime 耗時: {swUpdate.Elapsed.TotalSeconds.ToString("F4")} 秒\n");
                    }                    
                    return "完成作業";
                }
                
            }
            catch(Exception ex)
            {
                _logger.LogError(ex.InnerException.Message);
                return $"在ReadValue階段發生錯誤: {ex.Message}";
            }
        }
        public string WriteValue()
        {
            if(!Connect())
            {
                return "連線失敗，沒有進行寫入";
            }   
            try
            {
                using(DBCT DB = new DBCT(_connectionString))
                {
                    string compid = _config.GetValue<string>("SystemSettings:Compid") ?? "null";
                    string siteid = _config.GetValue<string>("SystemSettings:Siteid") ?? "null";
                    string deptid = _config.GetValue<string>("SystemSettings:DeptId") ?? "null";

                    // =========================
                    // 1️.資料庫讀取 (NOLOCK)
                    // =========================
                    List<DDS_InsertToPLCLog> insertToPlcData;
                    List<DDS_MachinePLCMapping> mapping;
                    List<DDS_MachinePLCMapping> mappingForPM;
                    List<DDS_InsertToPLCLog> pmLog;
                    using (var transaction = DB.Database.BeginTransaction(System.Data.IsolationLevel.ReadUncommitted))
                    {
                        // Step 1️ 取得該程式所有機台 MachineID
                        var machineIdList = DB.Mrp_Machine
                            .Where(x => x.compid == compid && x.siteid == siteid && x.deptid.StartsWith(deptid)) // 科治的樓層還有細分，但前墜不會變
                            .Select(x => x.machineid.Trim())
                            .ToList();

                        // Step 2️ 取出該部門下需要更新進 PLC 的最新資料
                        insertToPlcData = DB.DDS_InsertToPLCLog
                            .Where(x => machineIdList.Contains(x.MachineID.Trim()) &&x.updated == "N")
                            .GroupBy(x => x.MachineID)
                            .Select(g => g.OrderByDescending(x => x.createdate).First())
                            .ToList();

                        // Step 3️ 拿出所有該部門機台對應的 Mapping 資料
                        mapping = DB.DDS_MachinePLCMapping
                            .Where(x => machineIdList.Contains(x.MachineID.Trim()))
                            .ToList();

                        // Step 4️ 取得機台換水(PM)資訊
                        pmLog = DB.DDS_InsertToPLCLog
                            .Where(x => machineIdList.Contains(x.MachineID.Trim()) && x.isPM != "")
                            .ToList();

                        // Step 5️ 取出有換水資訊的機台編號
                        var pmMachineIdList = pmLog.Select(x => x.MachineID.Trim()).Distinct().ToList();

                        // Step 6️ 取出這些有換水資訊的機台的對應 Mapping
                        mappingForPM = mapping
                            .Where(x => pmMachineIdList.Contains(x.MachineID.Trim()))
                            .ToList();

                        transaction.Commit(); // NOLOCK 讀取完成
                    }

                    // 組合換水用的資料
                    var pmInfo = (from pm in pmLog
                                  join map in mappingForPM on pm.MachineID.Trim() equals map.MachineID.Trim()
                                  select new
                                  {
                                      MachineID = pm.MachineID,
                                      addressOfPM = map.isPM,
                                      valueOfisPM = pm.isPM == "S" ? true : false
                                  }).ToList();

                    // 控制燈號的迴圈
                    foreach(var item in pmInfo)
                    {
                        client.Write(item.addressOfPM, item.valueOfisPM);                        
                    }

                    //跑完後把"控制是否換水中的燈號"的資料刪掉
                    DB.RemoveRange(pmLog);

                    // 組合資料方便後續迴圈處理(這邊已經是在記憶體內了，不用包在nolock查詢也可以)
                    var combineInfo = (from ITP in insertToPlcData
                                       join map in mapping on ITP.MachineID.Trim() equals map.MachineID.Trim()
                                       select new
                                       {
                                           addressOfMaxValue = map.maxValue,
                                           addressOfMinValue = map.minValue,
                                           addressOfTest = map.testTrigger,                                          
                                           maxValueInsertToPlc = ITP.maxValue,
                                           minValueInsertToPlc = ITP.minValue,                                           
                                           machineId = ITP.MachineID,
                                           testTrigger = ITP.testTrigger,
                                           createDate = ITP.createdate
                                       }).ToList();


                    foreach (var item in combineInfo)
                    {
                        //看這筆資料是不是只是要做測試，是的話就不要寫上下限
                        if (item.testTrigger == 0)
                        {
                            //有提到PLC裡面存的值很奇怪，所以這邊一連串的動作只是為了讓DB裡面的浮點數，變得能在PLC裡面是正常的
                            client.Write<Int16>(item.addressOfMinValue, (short)(Math.Round(item.minValueInsertToPlc * 100, MidpointRounding.AwayFromZero)));
                            client.Write<Int16>(item.addressOfMaxValue, (short)(Math.Round(item.maxValueInsertToPlc * 100, MidpointRounding.AwayFromZero)));
                        }
                        else if (item.testTrigger == 1)
                        {
                            client.Write<Int16>(item.addressOfTest, (short)item.testTrigger);
                        }
                        var updateData = insertToPlcData.Where(x => x.MachineID.Trim() == item.machineId.Trim() && x.isPM == "").FirstOrDefault();
                        if (updateData != null)
                        {
                            updateData.updated = "Y";
                            updateData.updatedTime = DateTime.Now;
                        }
                    }

                    // 以下都是刪資料的過程
                    // 先拉回資料回記憶體
                    var allData = DB.DDS_InsertToPLCLog
                        .Where(x => x.compid == compid
                                 && x.siteid == siteid
                                 && x.deptid == deptid
                                 && x.updated == "N")
                        .ToList();

                    // 先把 insertToPlcData 轉成 Dictionary，方便查每台最新 createDate
                    var latestPerMachine = insertToPlcData
                        .ToDictionary(x => x.MachineID, x => x.createdate);

                    // 找出舊資料（testTrigger == 0）若有舊的且還沒被執行過的要刪掉(不然會再把機台設回比較舊的上下限)
                    var oldDataToDelete = allData
                        .Where(x => x.compid == compid
                                 && x.siteid == siteid
                                 && x.deptid == deptid
                                 && x.updated == "N"
                                 && x.testTrigger == 0
                                 && x.isPM == ""
                                 && latestPerMachine.ContainsKey(x.MachineID)
                                 && x.createdate < latestPerMachine[x.MachineID])
                        .ToList();
                    DB.DDS_InsertToPLCLog.RemoveRange(oldDataToDelete);

                    // 找出 testTrigger 資料（testTrigger == 1）如果是testTrigger那就只刪除自己，這樣才能再去抓這個機台想要設定的上下限
                    var testTriggerToDelete = allData
                        .Where(x => x.compid == compid
                                 && x.siteid == siteid
                                 && x.deptid == deptid
                                 && x.testTrigger == 1
                                 && latestPerMachine.ContainsKey(x.MachineID)
                                 && x.createdate == latestPerMachine[x.MachineID])
                        .ToList();

                    DB.DDS_InsertToPLCLog.RemoveRange(testTriggerToDelete);
                    DB.SaveChanges();
                    return "完成寫入作業";
                }               
            }
            catch(Exception ex)
            {
                return "在WriteValue階段發生錯誤";
            }
        }
    }
}
