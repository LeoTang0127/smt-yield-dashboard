# SMT Yield Dashboard

> 一個展示 **SMT 產線即時良率監控** 的 .NET 8 後端 demo，模擬上料 → 印刷 → 貼片 → 回焊 → AOI 五站位資料流，含 SPC 統計製程管制與 Top-N 不良分析。

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![CI](https://img.shields.io/badge/CI-GitHub_Actions-2088FF?logo=githubactions)](.github/workflows/ci.yml)

---

## 📌 為什麼有這個專案

製造業的痛點：**產線資料散落在各站位、各機台、各表格**。
領班巡線靠經驗、品保查料靠 Excel、主管要報表靠 IT 加班撈資料。

這個 demo 回答一個簡單但很常見的問題：

> **「能不能讓所有站位的良率資料，1 秒內看見、5 秒內找到問題？」**

本專案模擬一條 SMT 產線的資料流，並透過 SignalR 即時推播到任何訂閱端（前端 dashboard、
告警系統、ERP 介接），完整展示一個產線資料平台的最小骨架。

---

## 🎯 核心功能

| 功能 | 說明 |
|---|---|
| 🏭 **產線模擬器** | 模擬上料、印刷、貼片、回焊、AOI 五個站位的板片流動，可調整 UPH、不良率、隨機波動 |
| 📊 **即時良率計算** | 滾動視窗（rolling window）計算各站位 / 整線即時良率 |
| 📡 **SignalR 推播** | 任何站位有新事件 → 訂閱者 1 秒內收到，無需輪詢 |
| 📉 **SPC 管制圖** | 計算 X-bar / R chart 的 UCL / LCL，超出管制即發出警報事件 |
| 🔝 **不良 Top-N 分析** | 按時間 / 站位 / 機種彙總不良原因，回傳 Pareto 排序 |
| 📦 **批次查詢 API** | 支援按時間、站位、機種、批號的歷史資料查詢與匯出 |

---

## 🏗 系統架構

```
┌──────────────────────────────────────────────────────┐
│                    SMT Production Line                │
│  Loader → Printer → Mounter → Reflow → AOI            │
└──────────────────────────────────────────────────────┘
                        │ Events (board pass/fail/defect)
                        ▼
┌──────────────────────────────────────────────────────┐
│              Simulator (BackgroundService)           │
│  以 ChannelWriter 推送事件到 Domain Layer            │
└──────────────────────────────────────────────────────┘
                        │
                        ▼
┌──────────────────────────────────────────────────────┐
│   Domain Layer  ─  純業務邏輯 (Yield/SPC/Pareto)    │
│   Infrastructure ─  EF Core + SQLite (預設)         │
└──────────────────────────────────────────────────────┘
                        │
              ┌─────────┴─────────┐
              ▼                   ▼
       ┌────────────┐     ┌──────────────┐
       │  REST API  │     │  SignalR Hub │
       │ /yield/... │     │  /yieldHub   │
       └────────────┘     └──────────────┘
              ▲                   ▲
              │                   │
        前端 / Postman      前端 / 告警系統 / ERP
```

> 設計原則：**Domain 不依賴任何外部框架**，方便未來把 EF Core 換成 Dapper、把 SQLite 換成 SQL Server 都不用動業務邏輯。

---

## 🚀 快速開始

### 前置條件
- .NET 8 SDK
- Docker（選用，但推薦）

### 方式 1：本機跑

```bash
git clone https://github.com/LeoTang0127/smt-yield-dashboard.git
cd smt-yield-dashboard

dotnet restore
dotnet run --project src/Api
```

開啟 http://localhost:5080/swagger 即可看到所有 API。

### 方式 2：Docker 一鍵啟動

```bash
docker compose up
```

---

## 📚 API 範例

### 取得目前整線即時良率
```http
GET /api/yield/current
```
```json
{
  "lineId": "LINE-A",
  "timestamp": "2026-04-25T10:30:00Z",
  "totalBoards": 1248,
  "passBoards": 1236,
  "failBoards": 12,
  "yieldRate": 0.9904,
  "byStation": {
    "Loader":   { "yield": 1.0,    "throughput": 1248 },
    "Printer":  { "yield": 0.9992, "throughput": 1247 },
    "Mounter":  { "yield": 0.9968, "throughput": 1243 },
    "Reflow":   { "yield": 0.9984, "throughput": 1241 },
    "AOI":      { "yield": 0.9952, "throughput": 1236 }
  }
}
```

### 取得不良 Top-N（Pareto 分析）
```http
GET /api/defects/top?from=2026-04-25T00:00:00Z&n=5
```
```json
[
  { "code": "SOLDER_BALL",     "count": 38, "ratio": 0.42 },
  { "code": "TOMBSTONE",       "count": 19, "ratio": 0.21 },
  { "code": "INSUFFICIENT",    "count": 14, "ratio": 0.15 },
  { "code": "MISALIGNMENT",    "count":  9, "ratio": 0.10 },
  { "code": "BRIDGE",          "count":  6, "ratio": 0.07 }
]
```

### SignalR 訂閱（JavaScript 範例）
```javascript
const conn = new signalR.HubConnectionBuilder()
  .withUrl("/yieldHub")
  .build();

conn.on("YieldUpdated", (e) => console.log("即時良率：", e));
conn.on("SpcAlert",     (a) => console.warn("SPC 異常：", a));

await conn.start();
await conn.invoke("Subscribe", "LINE-A");
```

完整 API 文件請見 [docs/API.md](docs/API.md)。

---

## 🗂 專案結構

```
src/
├── Api/                 # ASP.NET Core Minimal API + SignalR Hub
├── Domain/              # 業務邏輯（Yield、SPC、Pareto），純 C#，零依賴
├── Infrastructure/      # EF Core, Repository 實作
└── Simulator/           # BackgroundService 模擬器
tests/
└── ...                  # xUnit 單元測試（Domain 層覆蓋率 > 80%）
docs/
├── API.md               # API 完整規格
├── DOMAIN.md            # Domain 模型說明
└── DEPLOYMENT.md        # 部署指南
```

詳細開發規範請見 [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)。

---

## 🧪 測試

```bash
dotnet test                              # 跑所有測試
dotnet test --collect:"XPlat Code Coverage"   # 含覆蓋率
```

---

## 📈 SPC 管制圖原理（簡介）

X-bar / R chart 是製造業最經典的統計製程管制圖。本 demo 計算：

- **X-bar**：每個子組（subgroup）的良率平均值
- **UCL** = X̄ + A2 · R̄
- **LCL** = X̄ - A2 · R̄

當有任一點超出 UCL/LCL，或出現 7 點連續上升等趨勢，
即推送 `SpcAlert` 事件到 SignalR，下游系統可立即做出反應。

---

## 🛠 技術棧

| 類別 | 選用 | 為什麼 |
|---|---|---|
| Runtime | .NET 8 | LTS、效能佳、Minimal API 簡潔 |
| Web | ASP.NET Core Minimal API | 適合輕量 API，啟動快 |
| Realtime | SignalR | 微軟原生，整合最簡單 |
| ORM | EF Core 8 | 與 .NET 生態契合，遷移方便 |
| DB（預設） | SQLite | 零安裝即可跑 demo |
| DB（生產） | SQL Server / PostgreSQL | 改 connection string 即可切換 |
| Test | xUnit + FluentAssertions | 業界標準 |
| 容器 | Docker / Docker Compose | 一鍵啟動 |

---

## 🧭 設計取捨

### 為什麼模擬器和 API 在同一個專案？
Demo 目的是讓任何人 `dotnet run` 立刻看到資料流動。生產環境會把 Simulator 拆成獨立服務（或直接接真機台）。

### 為什麼用 SignalR 不用 MQTT / Kafka？
SMT 產線資料量在 1k-10k events/sec 之間，SignalR 完全夠用且部署最簡單。
若資料量突破 100k events/sec 或要跨資料中心，建議改 Kafka + Outbox Pattern。

### 為什麼 Domain Layer 是純 C#？
方便日後把任何資料來源（資料庫、訊息佇列、機台 SDK）替換掉，
業務邏輯（良率計算、SPC 分析）不需修改一行。這是 Hexagonal Architecture 的精神。

---

## 📝 License

MIT — 自由使用、修改、商用。

---

## 👤 Author

**Leo Tang**
- GitHub: [@LeoTang0127](https://github.com/LeoTang0127)
- Email: mrleowin@gmail.com

如果你在做製造業 / SMT 相關專案，歡迎來信交流 ☕
