using System;
using System.Collections.Generic;

namespace DB.Models;

/// <summary>
/// 機台資料設定
/// </summary>
public partial class Mrp_Machine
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
    public string machineid { get; set; } = null!;

    /// <summary>
    /// 機台名稱
    /// </summary>
    public string machinename { get; set; } = null!;

    /// <summary>
    /// 部門代碼
    /// </summary>
    public string deptid { get; set; } = null!;

    /// <summary>
    /// 場所代碼
    /// </summary>
    public string placeid { get; set; } = null!;

    /// <summary>
    /// 管理人員代碼
    /// </summary>
    public string empid { get; set; } = null!;

    /// <summary>
    /// 管理人員名稱
    /// </summary>
    public string empname { get; set; } = null!;

    /// <summary>
    /// 圖片原始名稱
    /// </summary>
    public string picname { get; set; } = null!;

    /// <summary>
    /// 圖片編碼名稱
    /// </summary>
    public string picnamenew { get; set; } = null!;

    /// <summary>
    /// 圖片大小(KB)
    /// </summary>
    public int picsize { get; set; }

    /// <summary>
    /// 圖片路徑
    /// </summary>
    public string picpath { get; set; } = null!;

    /// <summary>
    /// 備註
    /// </summary>
    public string memo { get; set; } = null!;

    /// <summary>
    /// 建立者
    /// </summary>
    public string createuser { get; set; } = null!;

    /// <summary>
    /// 建立日期
    /// </summary>
    public DateTime createdate { get; set; }

    /// <summary>
    /// 修改者
    /// </summary>
    public string modifyuser { get; set; } = null!;

    /// <summary>
    /// 修改日期
    /// </summary>
    public DateTime modifydate { get; set; }

    /// <summary>
    /// 啟用狀態
    /// </summary>
    public string active { get; set; } = null!;

    /// <summary>
    /// 製令單號
    /// </summary>
    public string mono { get; set; } = null!;

    /// <summary>
    /// 預計數量
    /// </summary>
    public decimal exptqty { get; set; }

    /// <summary>
    /// 瓶頸機台
    /// </summary>
    public string isdrum { get; set; } = null!;

    /// <summary>
    /// 對應外接系統的機台編號
    /// </summary>
    public string relationmachineid { get; set; } = null!;

    /// <summary>
    /// 品號
    /// </summary>
    public string goodid { get; set; } = null!;

    /// <summary>
    /// 機台類型
    /// </summary>
    public string machinetype { get; set; } = null!;

    /// <summary>
    /// 計數類型
    /// </summary>
    public string counttype { get; set; } = null!;

    /// <summary>
    /// 廠牌
    /// </summary>
    public string label { get; set; } = null!;

    /// <summary>
    /// 資產編號
    /// </summary>
    public string assetnum { get; set; } = null!;

    /// <summary>
    /// 開機時間
    /// </summary>
    public string starttime { get; set; } = null!;

    /// <summary>
    /// 開始生產分鐘數
    /// </summary>
    public int leadtime { get; set; }

    public string normaltarget { get; set; } = null!;

    public string overtimetarget { get; set; } = null!;

    /// <summary>
    /// 流程類型
    /// </summary>
    public string processtype { get; set; } = null!;

    /// <summary>
    /// 連線類型
    /// </summary>
    public string linktype { get; set; } = null!;
}
