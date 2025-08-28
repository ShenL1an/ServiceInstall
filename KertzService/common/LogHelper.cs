using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KertzService2F
{
    public static class LogHelper
    {
        private static readonly string logDirectory;
        private static readonly object lockObj = new object();

        static LogHelper()
        {
            // 取得安裝目錄
            string basePath = AppContext.BaseDirectory;

            // 建立 Log 資料夾路徑
            logDirectory = Path.Combine(basePath, "Log");

            // 確保資料夾存在
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }
        }

        public static void WriteLog(string message)
        {
            try
            {
                string logFile = Path.Combine(logDirectory, $"{DateTime.Now:yyyyMMdd}.log");
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";

                lock (lockObj)
                {
                    File.AppendAllText(logFile, logEntry + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                // 可選：記錄錯誤或忽略
            }
        }
    }


}
