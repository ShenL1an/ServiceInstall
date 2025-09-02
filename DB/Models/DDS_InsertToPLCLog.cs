using System;
using System.Collections.Generic;

namespace DB.Models;

/// <summary>
/// 科治機台更新紀錄表
/// </summary>
public partial class DDS_InsertToPLCLog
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
    public string MachineName { get; set; } = null!;

    /// <summary>
    /// 部門代碼(樓層)
    /// </summary>
    public string deptid { get; set; } = null!;

    /// <summary>
    /// 線別
    /// </summary>
    public string prodlineid { get; set; } = null!;

    /// <summary>
    /// 機台類型
    /// </summary>
    public string MachineType { get; set; } = null!;

    /// <summary>
    /// 上限值
    /// </summary>
    public decimal maxValue { get; set; }

    /// <summary>
    /// 下限值
    /// </summary>
    public decimal minValue { get; set; }

    /// <summary>
    /// 建立時間
    /// </summary>
    public DateTime createdate { get; set; }

    /// <summary>
    /// 是否更新
    /// </summary>
    public string updated { get; set; } = null!;

    /// <summary>
    /// 更新時間
    /// </summary>
    public DateTime updatedTime { get; set; }

    /// <summary>
    /// 測試用
    /// </summary>
    public int testTrigger { get; set; }

    /// <summary>
    /// 換水狀態
    /// </summary>
    public string isPM { get; set; } = null!;
}
