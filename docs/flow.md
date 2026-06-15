# KertzService 流程說明文件

> 本文件針對 `PlcService.cs` 中的兩個核心方法 `ReadValue` 與 `WriteValue` 進行說明，  
> 協助接手人員快速理解資料流向與主要邏輯。

---

## 目錄

1. [整體架構概觀](#整體架構概觀)
2. [設定檔說明](#設定檔說明)
3. [資料表關係說明](#資料表關係說明)
4. [ReadValue — PLC → DB](#readvalue--plc--db)
5. [WriteValue — DB → PLC](#writevalue--db--plc)
6. [流程圖](#流程圖)

---

## 整體架構概觀

程式以 **Windows Service（BackgroundService）** 的形式運行，進入點為 `Worker.cs`。  
啟動後會**同時**開啟兩個獨立的非同步迴圈：

| 迴圈 | 呼叫方法 | 預設間隔 | 方向 |
|------|----------|----------|------|
| readTask | `PlcService.ReadValue()` | 8,000 ms（可設定） | PLC → DB |
| writeTask | `PlcService.WriteValue()` | 5,000 ms（可設定） | DB → PLC |

兩個迴圈**彼此獨立、互不等待**，各自依設定間隔持續執行。  
`PlcService` 中維護一個共用的 `MitsubishiMcClient client` 負責與三菱 PLC 的 TCP 通訊（A_1E 協定）。

> **關於資料的其他來源**：`DDS_InsertToPLCLog` 這張表的資料並不是由本程式寫入，  
> 而是由上游系統（透過 Trigger 或其他業務流程）新增，本程式只負責**消費**這份資料並將其寫入 PLC。  
> 有需要可追蹤 DB 端的 Trigger 定義或上游應用程式原始碼。

---

## 設定檔說明

所有參數集中在 `appsettings.json`：

```json
"PLCSettings": {
    "Ip": "192.168.91.21",       // PLC IP
    "Port": 1025,                // PLC Port
    "ReadLoopInterval": 8000,    // ReadValue 執行間隔 (ms)
    "WriteLoopInterval": 5000    // WriteValue 執行間隔 (ms)
},
"SystemSettings": {
    "CompId": "01",    // 公司代碼，對應 DB 中的 compid
    "SiteId": "A",     // 廠別代碼，對應 DB 中的 siteid
    "DeptId": "12",    // 部門代碼前綴（樓層），用 StartsWith 篩選
    "Level": "2"       // 用於批次更新 StorageTime 的 MachineID 前綴
},
"LogSettings": {
    "EnableTimeLogging": true,   // 是否記錄每次執行耗時
    "SeeAllCost": false,         // 是否記錄 ReadValue 各段細部耗時
    "WriteDbWhenDiff": false     // ReadValue 是否只在值有變動時才更新 DB
}
```

---

## 資料表關係說明

| 資料表 | 用途說明 |
|--------|----------|
| `Mrp_Machine` | 機台主檔，記錄所有機台的基本資訊與所屬樓層（deptid） |
| `DDS_MachinePLCMapping` | PLC 位址對應表，紀錄每台機台在 PLC 中的各暫存器位址（現在值、上限、下限、換水狀態） |
| `DDS_MachineSignal` | 機台訊號紀錄，由 `ReadValue` 持續寫入 PLC 讀回的現在值 |
| `DDS_InsertToPLCLog` | 待寫入 PLC 的命令佇列，由上游系統新增，`WriteValue` 負責消費並寫入 PLC 後標記或刪除 |

---

## ReadValue — PLC → DB

### 說明

定期從 PLC 讀取每台機台的**現在值**，轉換後存回資料庫的 `DDS_MachineSignal` 表。

### 資料流

```
PLC (各機台 currentValue 暫存器)
    │  client.ReadInt16(address)
    ▼
原始整數值 (e.g. 1456)
    │  ÷ 100 → ToString("F2")
    ▼
字串浮點數 (e.g. "14.56")
    │
    ▼
DB: DDS_MachineSignal (Value, StartTime 更新 / 新增)
    │  DB.SaveChanges()
    ▼
DB: DDS_MachineSignal (StorageTime 批次 UPDATE)
```

**資料來源（讀取）：**
- `Mrp_Machine` → 取得本程式負責的機台清單（以 compid / siteid / deptid 篩選）
- `DDS_MachinePLCMapping` → 取得每台機台對應的 PLC 現在值位址（`currentValue` 欄位）
- `DDS_MachineSignal` → 取得現有訊號記錄（用於比對值是否有變動）

**資料輸出（寫入）：**
- `DDS_MachineSignal` → 更新或新增機台現在值（`Value`、`StartTime`）
- `DDS_MachineSignal` → 批次更新 `StorageTime`（Raw SQL，依 `Level` 設定前綴篩選）

### 詳細步驟

1. **連線確認**：呼叫 `Connect()`，若連線失敗直接回傳錯誤訊息。

2. **DB NOLOCK 讀取**（`ReadUncommitted` 交易）：
   - 以 `compid` + `siteid` + `deptid.StartsWith(deptid)` 查詢 `Mrp_Machine` 取得機台清單
   - 依機台清單查詢 `DDS_MachinePLCMapping`（PLC 位址對應）
   - 依機台清單查詢 `DDS_MachineSignal`（目前 DB 中的訊號值）

3. **設定 session context**：呼叫 `sp_set_session_context` 傳入 `ForceUpdate`，  
   此值由 `!whenDiff` 決定，主要供 DB 端的觸發器判斷是否強制更新。

4. **逐筆 Mapping 迴圈**：
   - 以 `currentValue` 欄位的 PLC 位址呼叫 `client.ReadInt16()`
   - 原始值除以 100（PLC 內整數格式，1456 = 14.56°C）轉為兩位小數字串
   - **訊號已存在**：
     - `whenDiff = true`：只有值改變才更新 `Value` + `StartTime`，否則 `continue` 跳過
     - `whenDiff = false`：無條件更新
   - **訊號不存在**：新增一筆 `DDS_MachineSignal`（SignalName 固定為 `"CurrentValue"`）

5. **`DB.SaveChanges()`**：一次提交所有變更（批次方式，效能較佳）。

6. **批次更新 StorageTime**：Raw SQL 更新所有符合 `Level + "%"` 前綴的機台紀錄的 `StorageTime = GETDATE()`。

---

## WriteValue — DB → PLC

### 說明

從資料庫的命令佇列（`DDS_InsertToPLCLog`）讀取待處理項目，寫入 PLC 後標記完成並清理舊資料。  
處理兩種類型的命令：**換水（PM）燈號控制** 與 **上下限數值設定**。

### 資料流

```
DB: DDS_InsertToPLCLog (updated = "N" 的待處理記錄)
    │  JOIN DDS_MachinePLCMapping (取得 PLC 位址)
    ▼
【換水 PM 燈號】                    【上下限數值 / 測試觸發】
client.Write(address, bool)         client.Write<Int16>(address, value × 100)
    │                                   │
    ▼                                   ▼
PLC 換水燈號位址寫入               PLC 上下限暫存器寫入
    │                                   │
    ▼                                   ▼
DB: DDS_InsertToPLCLog (pmLog 刪除)  DB: DDS_InsertToPLCLog (updated = "Y")
                                        DB: 舊記錄 / testTrigger 記錄刪除
```

**資料來源（讀取）：**
- `Mrp_Machine` → 取得本程式負責的機台清單
- `DDS_InsertToPLCLog` where `updated = "N"` → 待寫入 PLC 的命令（每台取最新一筆）
- `DDS_InsertToPLCLog` where `isPM != ""` → 換水狀態控制命令
- `DDS_MachinePLCMapping` → PLC 位址對應

**資料輸出（寫入）：**
- PLC 換水燈號位址（`isPM` 對應位址，bool 值）
- PLC 下限位址（`minValue` 對應位址，Int16）
- PLC 上限位址（`maxValue` 對應位址，Int16）
- PLC 測試觸發位址（`testTrigger` 對應位址，Int16）
- `DDS_InsertToPLCLog`：pmLog 整批刪除、主資料標記 `updated = "Y"`、清理舊記錄

### 詳細步驟

1. **連線確認**：呼叫 `Connect()`，若連線失敗直接回傳錯誤訊息。

2. **DB NOLOCK 讀取**（`ReadUncommitted` 交易）：
   - 查詢 `Mrp_Machine` 取得機台清單
   - 查詢 `DDS_InsertToPLCLog`（`updated = "N"`，每台機台取 `createdate` 最新一筆）→ `insertToPlcData`
   - 查詢 `DDS_MachinePLCMapping` → `mapping`
   - 查詢 `DDS_InsertToPLCLog`（`isPM != ""`）→ `pmLog`（換水命令）
   - 從 pmLog 取出有換水命令的機台清單，再從 mapping 中篩出對應的 `mappingForPM`

3. **換水（PM）燈號處理**：
   - JOIN `pmLog` + `mappingForPM`，`isPM = "S"` 代表換水開始（`true`），其他為結束（`false`）
   - 逐筆呼叫 `client.Write(isPM位址, bool值)` 寫入 PLC
   - 寫完後 `DB.RemoveRange(pmLog)` 刪除這批命令

4. **上下限 / 測試觸發處理**：
   - JOIN `insertToPlcData` + `mapping` 組合出 `combineInfo`
   - `testTrigger == 0`（正常上下限設定）：  
     - 數值 × 100 轉 Int16（DB 浮點 14.56 → PLC 整數 1456）  
     - 寫入下限（`minValue` 位址）與上限（`maxValue` 位址）
   - `testTrigger == 1`（測試觸發）：  
     - 寫入測試觸發位址（值為 1）  
     - 寫完後不更動同機台的上下限設定（設計意圖：讓下一輪迴圈繼續處理上下限）
   - 對應記錄標記 `updated = "Y"`、`updatedTime = now`

5. **資料清理**：
   - 重新從 DB 查詢 `updated = "N"` 的所有待處理資料到記憶體
   - 刪除「同機台、testTrigger == 0、createdate 早於最新一筆」的舊記錄（避免過時設定被套用）
   - 刪除「testTrigger == 1、createdate 等於最新一筆」的測試觸發記錄（已寫入即可刪除）
   - `DB.SaveChanges()` 一次提交

---

## 流程圖

### 整體架構

```mermaid
graph LR
    subgraph Worker["Worker (BackgroundService)"]
        direction TB
        RT["readTask\n每 8,000 ms"]
        WT["writeTask\n每 5,000 ms"]
    end

    subgraph PLC["三菱 PLC (A_1E 協定)"]
        P1["現在值暫存器\ncurrentValue"]
        P2["上下限暫存器\nmin / maxValue"]
        P3["換水燈號位址\nisPM"]
        P4["測試觸發位址\ntestTrigger"]
    end

    subgraph DB["SQL Server Database"]
        D1["Mrp_Machine\n機台主檔"]
        D2["DDS_MachinePLCMapping\nPLC 位址對應"]
        D3["DDS_MachineSignal\n機台現在值記錄"]
        D4["DDS_InsertToPLCLog\n待寫入命令佇列"]
    end

    RT -- "ReadValue()" --> P1
    P1 -. "讀回現在值" .-> RT
    RT -- "更新 / 新增" --> D3
    RT -. "讀取" .-> D1
    RT -. "讀取" .-> D2
    RT -. "讀取比對" .-> D3

    WT -- "WriteValue()" --> P2
    WT -- "WriteValue()" --> P3
    WT -- "WriteValue()" --> P4
    WT -. "讀取" .-> D1
    WT -. "讀取" .-> D2
    WT -. "讀取消費" .-> D4
    WT -- "標記 / 刪除" --> D4

    Upstream["上游系統 / DB Trigger"] -- "新增待寫命令" --> D4
```

---

### ReadValue 詳細流程

```mermaid
flowchart TD
    A([開始 ReadValue]) --> B{Connect PLC}
    B -- 失敗 --> ZR([回傳: 連線失敗])
    B -- 成功 --> C["DB NOLOCK 讀取\nMrp_Machine → 機台清單\nDDS_MachinePLCMapping → PLC 位址\nDDS_MachineSignal → 現有訊號"]
    C --> D["設定 session_context\nForceUpdate = !whenDiff"]
    D --> E["迴圈開始\n逐一處理 mapping 中每台機台"]
    E --> F["client.ReadInt16(currentValue 位址)\n讀取 PLC 現在值"]
    F --> G["數值轉換\nraw ÷ 100 → string F2\n例: 1456 → '14.56'"]
    G --> H{"DDS_MachineSignal\n此機台已有記錄?"}
    H -- 無記錄 --> I["新增 DDS_MachineSignal\nSignalName = 'CurrentValue'"]
    H -- 有記錄 --> J{"whenDiff\n= true?"}
    J -- No --> K["更新 Value + StartTime\n無條件覆蓋"]
    J -- Yes --> L{"值有變動?"}
    L -- No --> M["continue\n跳過此筆"]
    L -- Yes --> K
    K --> NXT{"還有下一筆\nmapping?"}
    I --> NXT
    M --> NXT
    NXT -- Yes --> E
    NXT -- No --> N["DB.SaveChanges()\n一次提交所有變更"]
    N --> O["Raw SQL 批次更新\nStorageTime = GETDATE()\nWHERE MachineID LIKE 'Level%'"]
    O --> P([回傳: 完成作業])
```

---

### WriteValue 詳細流程

```mermaid
flowchart TD
    A([開始 WriteValue]) --> B{Connect PLC}
    B -- 失敗 --> ZW([回傳: 連線失敗])
    B -- 成功 --> C["DB NOLOCK 讀取\nMrp_Machine → 機台清單\nDDS_InsertToPLCLog → 待寫命令 (updated=N, 每台取最新)\nDDS_MachinePLCMapping → PLC 位址\nDDS_InsertToPLCLog → pmLog (isPM != '')"]

    C --> D["組合 pmInfo\npmLog JOIN mappingForPM"]
    D --> E["迴圈: PM 換水燈號"]
    E --> F["client.Write(isPM 位址, bool)\nisPM='S' → true 換水中\n其他 → false 換水結束"]
    F --> G{"還有下一筆\npmInfo?"}
    G -- Yes --> E
    G -- No --> H["DB.RemoveRange(pmLog)\n刪除換水命令記錄"]

    H --> I["組合 combineInfo\ninsertToPlcData JOIN mapping"]
    I --> J["迴圈: 上下限 / 測試觸發"]
    J --> K{"testTrigger\n== 0?"}
    K -- Yes --> L["client.Write (minValue 位址, min×100)\nclient.Write (maxValue 位址, max×100)\n寫入上下限 (浮點×100→Int16)"]
    K -- No --> M{"testTrigger\n== 1?"}
    M -- Yes --> N["client.Write (testTrigger 位址, 1)\n寫入測試觸發"]
    M -- No --> O["不寫 PLC"]
    L --> P["標記對應 insertToPlcData\nupdated = 'Y'"]
    N --> P
    O --> P
    P --> Q{"還有下一筆\ncombineInfo?"}
    Q -- Yes --> J
    Q -- No --> R["重查 DB: updated='N' 全部資料 → allData"]

    R --> S["找出舊上下限記錄\ntestTrigger=0, isPM='', createdate < 最新\n→ RemoveRange"]
    S --> T["找出已完成測試觸發記錄\ntestTrigger=1, createdate == 最新\n→ RemoveRange"]
    T --> U["DB.SaveChanges()"]
    U --> V([回傳: 完成寫入作業])
```

---

> **補充 — 如需用外部工具繪圖**，可使用以下 Prompt：
>
> *「請依照以下描述繪製一張系統資料流程圖：  
> 一個 Windows Service 內有兩條獨立的無限迴圈。  
> 第一條（ReadValue）每 8 秒從三菱 PLC 讀取各機台的現在值（整數除以 100 轉浮點），  
> 並將結果更新到 SQL Server 的 DDS_MachineSignal 表，  
> 資料流方向為 PLC → DB。  
> 第二條（WriteValue）每 5 秒從 SQL Server 的 DDS_InsertToPLCLog 表讀取待寫入命令（上游系統新增），  
> 分兩種類型：換水燈號（bool 值）和上下限數值（浮點×100 轉 Int16），  
> 分別寫入 PLC 對應位址後，在 DB 中標記已完成並刪除舊記錄，  
> 資料流方向為 DB → PLC。  
> 請以方塊流程圖呈現，標出主要判斷條件與資料表名稱。」*
