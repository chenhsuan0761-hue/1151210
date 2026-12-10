# Step1. 機丙機台監控 — 三菱 PLC FX3U 序列通訊介面設計與實作紀錄

本文件記錄依據 [Step1.機丙機台監控_FX3U.txt](file:///C:/Users/USER/Downloads/1151210/%E9%9C%80%E6%B1%82/Step1.%E6%A9%9F%E4%B8%99%E6%A9%9F%E5%8F%B0%E7%9B%A3%E6%8E%A7_FX3U.txt) 所規劃與建置之 **C# Windows Forms** 監控介面、獨立 **FX3U Serial Port 通訊類別**、開發過程分析及驗證結果。

---

## 一、需求彙整

1. **開發環境與語言**：C#，Visual Studio 2026（Windows Forms 桌面應用程式）。
2. **連接對象**：真實三菱 PLC FX3U，透過序列埠（Serial Port）連線：
   - Baud Rate：`9600`
   - Data Bits：`7`
   - Parity：`Even`
   - Stop Bits：`1`
3. **通訊獨立封裝**：將 FX3U 序列通訊協議與 SerialPort 讀寫獨立封裝為單一類別（[Fx3uSerialClient.cs](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/Communication/Fx3uSerialClient.cs)）。
4. **輸出控制功能（16 個按鈕）**：
   - 對應 `Y0~Y7`、`Y10~Y17` 共 16 個輸出點。
   - 畫面上須記錄目前從 PLC 讀取到的 Y 狀態：若目前讀取到該 Y 點為 `OFF`，按下按鈕時發送強制 `ON` 指令；反之（目前為 `ON`）則發送強制 `OFF` 指令。
5. **狀態讀取與燈號顯示（32 個燈號）**：
   - 對應 `Y0~Y7`、`Y10~Y17`（16 個）及 `X0~X7`、`X10~X17`（16 個）。
   - 接點為 `ON` 時亮綠燈（`LimeGreen`），為 `OFF` 時燈號熄滅（暗灰色）。

---

## 二、開發過程與架構設計

### 步驟 1：通訊協議解析與規格核對

依需求規格檔剖析三菱 FX3U Programming Port 序列協議格式：

1. **封包結構**：
   - 讀取指令（11 bytes）：`02 (STX)` + `'0'` + `4位Hex起始位址` + `2位Hex讀取byte數` + `03 (ETX)` + `2位ASCII Hex Checksum`
   - 讀取回應（8 bytes）：`02 (STX)` + `4個ASCII Hex字元 (D0 D1 D2 D3)` + `03 (ETX)` + `2位ASCII Hex Checksum`
   - 強制 Y ON/OFF 指令（9 bytes）：`02 (STX)` + `'7'(ON) / '8'(OFF)` + `4位小端序Bit位址` + `03 (ETX)` + `2位ASCII Hex Checksum`
   - 強制回應（1 byte）：`06 (ACK)` 成功，或 `15 (NAK)` 失敗。

2. **Checksum 演算法**：
   - 自 `STX (0x02)` 之後第一個位元組起，累加至 `ETX (0x03)`（含 `ETX`），取總和的低位元組（`sum & 0xFF`），轉成 2 位大寫十六進位 ASCII 字元。

3. **讀取位元對應規則（4 個 ASCII Hex 字元）**：
   - `D0`（`response[1]`）：`Y4~Y7` / `X4~X7`（`bit0`~`bit3`）
   - `D1`（`response[2]`）：`Y0~Y3` / `X0~X3`（`bit0`~`bit3`）
   - `D2`（`response[3]`）：`Y14~Y17` / `X14~X17`（`bit0`~`bit3`）
   - `D3`（`response[4]`）：`Y10~Y13` / `X10~X13`（`bit0`~`bit3`）

4. **規格文件筆誤與示意值備註**：
   - **X0~X17 說明文字筆誤**：原需求檔第 30 行文字誤植為「第一個數值代表Y4~Y7...表示X4:ON和X7:ON」，對照十六進位 `0x35`（ASCII `'5'` = 二進位 `0101`），實際應為 **`X4~X7`** 中之 `bit0 (X4)` 與 `bit2 (X6)` 為 ON。程式已依標準二進位 `bit0~bit3` 實作正確解碼。
   - **回傳範例 Checksum 示意值**：原需求檔第 18、28 行範例 `02 35 35 38 34 03 43 33` 中，資料 `"5584"` 依標準算法之 Checksum 為 `0x35+0x35+0x38+0x34+0x03 = 0xD9`（`44 39`），原檔中之 `43 33`（`"C3"`）為示意值。實機連線時，真實 FX3U 會回傳正確 Checksum，故 `Fx3uSerialClient` 預設啟用嚴格 Checksum 驗證以確保資料完整性。

### 步驟 2：建立獨立通訊類別 `Fx3uSerialClient`

於 [Fx3uSerialClient.cs](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/Communication/Fx3uSerialClient.cs) 實作：
- 固定設定序列埠為 `9600, 7, Even, 1`，提供 `Connect(portName)` / `Disconnect()` / `IsConnected`。
- 使用 `lock (_syncRoot)` 保護所有 `SerialPort` 讀寫週期，確保背景自動輪詢與使用者按下強制按鈕不會同時搶佔序列埠。
- 針對分片接收問題，實作逐位元組輪詢讀取直到收齊 8 bytes（讀取回應）或 1 byte `ACK/NAK`（強制回應），並提供逾時保護（預設 1000 ms）。
- 提供核心方法：
  - `ReadY0ToY17()`：讀取 `0x00A0`（2 bytes）回傳 `bool[16]`
  - `ReadX0ToX17()`：讀取 `0x0080`（2 bytes）回傳 `bool[16]`
  - `ForceY(int yIndex, bool turnOn)`：對 `0x0500 + yIndex` 發送 `'7'` 或 `'8'` 強制指令並驗證 `ACK`
  - `ToggleY(int yIndex, bool currentIsOn)`：依目前讀取狀態反向送出 ON 或 OFF
  - `PacketLogged` 事件：即時回報 TX/RX 原始 Hex 封包供畫面除錯記錄。

### 步驟 3：建立 WinForms 監控介面與 Visual Studio 專案

建立專案與主畫面：
- 方案檔：[FX3UMonitor.sln](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor.sln)
- 專案檔：[FX3UMonitor.csproj](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/FX3UMonitor.csproj)
- 主視窗：[MainForm.cs](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/MainForm.cs)、[MainForm.Designer.cs](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/MainForm.Designer.cs)、[Program.cs](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/Program.cs)

介面功能規劃：
1. **PLC 連線設定區**：支援 COM Port 自動掃描與重新整理、顯示固定參數 `9600 / 7 / Even / 1`、連線狀態綠燈、自動輪詢切換與週期設定（預設 200 ms）、單次讀取按鈕。
2. **輸出監控與強制控制區（Y0~Y7, Y10~Y17）**：16 組圓形 LED 燈號與強制按鈕並排顯示；`_currentYStates` 陣列保存最新讀取結果，按下按鈕時依據該陣列值決定發送 `Y ON` 或 `Y OFF`，送出成功後立即回讀更新燈號。
3. **輸入狀態監控區（X0~X7, X10~X17）**：16 組圓形 LED 燈號與 `ON/OFF` 文字標籤即時顯示。
4. **通訊封包與事件紀錄區**：顯示強制指令、連線狀態與錯誤訊息；可勾選「顯示輪詢封包」即時觀察週期輪詢 TX/RX Hex 內容。

### 步驟 4：建置與單元測試驗證

1. **編譯驗證**：以系統內建 `.NET Framework 4.8` C# 編譯器（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）編譯完整 WinForms 專案程式碼（`Program.cs`、`MainForm.cs`、`MainForm.Designer.cs`、`Fx3uSerialClient.cs`），結果為 **0 錯誤、0 警告**。
2. **通訊協議單元測試**：撰寫並執行協議測試程式（驗證 65 項斷言）：
   - 預設序列埠參數（`9600, 7, Even, 1`）：通過
   - `ReadY0ToY17` 指令封包（`02 30 30 30 41 30 30 32 03 36 36`）：通過
   - `ReadX0ToX17` 指令封包（`02 30 30 30 38 30 30 32 03 35 44`）：通過
   - `Y0~Y7`、`Y10~Y17` 共 32 組強制 ON/OFF 指令逐 byte 比對需求檔：32/32 全部通過
   - 回傳資料 `02 35 35 38 34 03 44 39` 解碼（`Y0, Y2, Y4, Y6, Y12, Y17` 為 ON，其餘為 OFF）及 Checksum 異常拋出 `FormatException`：通過
   - 八進位點位名稱格式化（`Y0~Y7`, `Y10~Y17`, `X0~X7`, `X10~X17`）：通過
   - **總計：65 項通過，0 項失敗**。

> [!NOTE]
> 本機開發環境未連接實體三菱 FX3U PLC，因此與實體硬體之序列埠實體收發尚未進行現場實機測試；所有封包組裝、Checksum 與解碼邏輯皆已透過自動化測試驗證完全符合規格。

---

## 三、專案檔案清單

```text
1151210/
├── 需求/
│   └── Step1.機丙機台監控_FX3U.txt
├── md/
│   └── Step1.機丙機台監控_FX3U.md
└── FX3UMonitor/
    ├── FX3UMonitor.sln
    └── FX3UMonitor/
        ├── FX3UMonitor.csproj
        ├── Program.cs
        ├── MainForm.cs
        ├── MainForm.Designer.cs
        └── Communication/
            └── Fx3uSerialClient.cs
```

---

## 四、Visual Studio 2026 開啟與建置說明

1. 使用 **Visual Studio 2026** 開啟 [FX3UMonitor.sln](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor.sln)。
2. 專案預設目標框架為 `net8.0-windows`，並透過 NuGet 套件 `System.IO.Ports (8.0.0)` 提供序列埠支援；首次建置時 Visual Studio 會自動還原 NuGet 套件。
3. 若您的 Visual Studio 2026 環境僅安裝 **.NET 10.0** 或 **.NET Framework 4.8**，可編輯 [FX3UMonitor.csproj](file:///C:/Users/USER/Downloads/1151210/FX3UMonitor/FX3UMonitor/FX3UMonitor.csproj)：
   - 改用 .NET 10：將 `<TargetFramework>net8.0-windows</TargetFramework>` 改為 `net10.0-windows`。
   - 改用 .NET Framework 4.8：將 `<TargetFramework>` 改為 `net48`，並移除 `<PackageReference Include="System.IO.Ports" ... />`（因 `.NET Framework` 已內建 `System.IO.Ports`），C# 程式碼無需任何修改即可建置。
4. 執行程式後：
   - 選擇連接至 FX3U 的 `COM Port`（如 USB-to-RS422/RS232 轉換器），點擊 **「連線」**。
   - 系統會自動輪詢讀取 `Y0~Y17` 與 `X0~X17` 狀態並點亮對應綠燈。
   - 點擊 `Y0~Y17` 任一按鈕，系統會依據畫面上目前讀取記錄到的 Y 狀態自動發送 `ON` 或 `OFF` 指令。
