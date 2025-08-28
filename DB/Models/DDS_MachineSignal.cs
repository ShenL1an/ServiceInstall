using System;
using System.Collections.Generic;

namespace DB.Models;

public partial class DDS_MachineSignal
{
    /// <summary>
    /// 資料鍵值
    /// </summary>
    public string PK_ID { get; set; } = null!;

    /// <summary>
    /// 機台編號
    /// </summary>
    public string MachineID { get; set; } = null!;

    /// <summary>
    /// 訊號名稱
    /// </summary>
    public string SignalName { get; set; } = null!;

    /// <summary>
    /// 訊號接收時間
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 訊號值
    /// </summary>
    public string Value { get; set; } = null!;

    /// <summary>
    /// 儲存時間
    /// </summary>
    public DateTime StorageTime { get; set; }
}
