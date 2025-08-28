using System;
using System.Collections.Generic;

namespace DB.Models;

/// <summary>
/// 科治機台PLC對照表
/// </summary>
public partial class DDS_MachinePLCMapping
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
    /// 部門代碼(樓層)
    /// </summary>
    public string deptid { get; set; } = null!;

    /// <summary>
    /// 現在值(的欄位)
    /// </summary>
    public string currentValue { get; set; } = null!;

    /// <summary>
    /// 下限值(的欄位)
    /// </summary>
    public string minValue { get; set; } = null!;

    /// <summary>
    /// 上限值(的欄位)
    /// </summary>
    public string maxValue { get; set; } = null!;

    /// <summary>
    /// 換水中(的欄位)
    /// </summary>
    public string isPM { get; set; } = null!;

    public string testTrigger { get; set; } = null!;
}
