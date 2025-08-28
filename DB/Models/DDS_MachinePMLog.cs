using System;
using System.Collections.Generic;

namespace DB.Models;

/// <summary>
/// 科治機台換水紀錄表
/// </summary>
public partial class DDS_MachinePMLog
{
    /// <summary>
    /// 所屬公司
    /// </summary>
    public string compid { get; set; } = null!;

    /// <summary>
    /// 所屬廠別
    /// </summary>
    public string siteid { get; set; } = null!;

    /// <summary>
    /// 機台代碼
    /// </summary>
    public string MachineID { get; set; } = null!;

    /// <summary>
    /// 機台名稱
    /// </summary>
    public string? MachineName { get; set; }

    /// <summary>
    /// 部門代碼(樓層)
    /// </summary>
    public string? deptid { get; set; }

    /// <summary>
    /// 線別
    /// </summary>
    public string? prodlineid { get; set; }

    /// <summary>
    /// 現在值
    /// </summary>
    public decimal currentValue { get; set; }

    /// <summary>
    /// 最小值
    /// </summary>
    public decimal minValue { get; set; }

    /// <summary>
    /// 最大值
    /// </summary>
    public decimal maxValue { get; set; }

    /// <summary>
    /// 開始時間
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 結束時間
    /// </summary>
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// 建立時間
    /// </summary>
    public DateTime Createdate { get; set; }
}
