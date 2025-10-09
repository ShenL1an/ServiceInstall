using System.Diagnostics;

namespace KertzService2F
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IConfiguration _config;
        private readonly PlcService _plc;
        private readonly int readDelay;
        private readonly int writeDelay;
        private readonly bool EnableTimeLogging;
        public Worker(ILogger<Worker> logger, IConfiguration config, PlcService plc)
        {
            _logger = logger;
            _config = config;
            _plc = plc;
            readDelay = _config.GetValue<Int32>("PLCSettings:ReadLoopInterval", 3000); //讀config中想要Delay的秒數，沒有設置的話預設3000
            writeDelay = _config.GetValue<Int32>("PLCSettings:WriteLoopInterval", 3000); //讀config中想要Delay的秒數，沒有設置的話預設3000
            EnableTimeLogging = _config.GetValue<bool>("LogSettings:EnableTimeLogging"); // 看config裡面的設定要不要log耗時出來

            // 防呆：最少 1 秒
            if (readDelay < 1000) readDelay = 1000;
            if (writeDelay < 1000) writeDelay = 1000;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {

            // Worker 啟動時先連線一次
            if (!_plc.Connect())
            {
                _logger.LogError("啟動時與 PLC 連線失敗");
            }

            // Read 任務，寫成這樣只是確定可以跟Write事件並行
            var readTask = Task.Run(async () =>
            {
                //迴圈包住確保可以一直跑
                while (!stoppingToken.IsCancellationRequested)
                {
                    var sw = Stopwatch.StartNew(); // 計時用
                    string result = _plc.ReadValue(); // 呼叫讀取事件並獲取結果
                    sw.Stop(); // 事件結束後計時停止
                    //根據不同的結果寫log
                    if (result.Contains("連線失敗"))
                        _logger.LogError("PLC連線失敗，沒有進行讀取作業\n");
                    else if (result.Contains("完成") && EnableTimeLogging)
                        _logger.LogInformation("讀取完成，耗時: {time} 秒\n", sw.Elapsed.TotalSeconds.ToString("F4")); // 只有成功才要計耗時                     
                    else if (result.Contains("錯誤"))
                        _logger.LogError($"在讀取階段遭遇錯誤\n詳細訊息: {result}\n");

                    await Task.Delay(readDelay, stoppingToken);
                }
            }, stoppingToken);

            // Write 任務，寫成這樣只是確定可以跟Read事件並行
            var writeTask = Task.Run(async () =>
            {
                //迴圈包住確保可以一直跑
                while (!stoppingToken.IsCancellationRequested)
                {
                    var sw = Stopwatch.StartNew(); // 計時用
                    string result = _plc.WriteValue(); // 呼叫寫入事件並獲得結果
                    sw.Stop(); // 事件結束後計時停止

                    // 根據不同結果寫lol
                    if (result.Contains("連線失敗"))
                        _logger.LogError("PLC連線失敗，沒有進行寫入作業\n");
                    else if (result.Contains("完成") && EnableTimeLogging)                      
                        _logger.LogInformation("寫入完成，耗時: {time} 秒\n", sw.Elapsed.TotalSeconds.ToString("F4")); // 只有成功才要計耗時                      
                    else if (result.Contains("錯誤"))
                        _logger.LogError("在寫入階段遭遇錯誤\n");

                    await Task.Delay(writeDelay, stoppingToken);
                }
            }, stoppingToken);

            // 等待兩個任務都完成（通常只會在 Service 停止時）
            await Task.WhenAll(readTask, writeTask);
        }
    }
}
