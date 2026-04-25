# Domain 模型

本文件解釋 SMT 產線的領域模型與名詞定義，
讓不熟悉製造業的工程師也能理解程式邏輯。

---

## 站位（Station）

一條 SMT 產線由多個站位串接而成，板片（Board）依序通過：

| 站位 | 英文 | 主要工作 | 常見不良 |
|---|---|---|---|
| 上料 | Loader | 把空 PCB 板送進產線 | 板邊缺損、ID 讀取失敗 |
| 印刷 | Printer | 把錫膏印到指定位置 | 錫膏不足、偏移、塌陷 |
| 貼片 | Mounter | 由機械手臂把元件貼到錫膏上 | 元件遺失、偏移、立碑 |
| 回焊 | Reflow | 高溫使錫膏熔化形成焊點 | 錫珠、橋接、空洞 |
| 檢驗 | AOI | 自動光學檢測（Automated Optical Inspection） | 此站只判讀，不產生不良 |

---

## 核心實體

### `Board`（板片）
代表一片 PCB，是整條產線的最小追溯單位。
```csharp
public record Board(
    string Id,             // 板號，唯一
    string ProductCode,    // 機種代號（例如 "MB-2026-A1"）
    string LineId,         // 所屬產線
    DateTime StartedAt,    // 進線時間
    DateTime? FinishedAt   // 出線時間（NULL = 還在產線中）
);
```

### `StationEvent`（站位事件）
板片通過某個站位產生的事件。
```csharp
public record StationEvent(
    long Id,
    string BoardId,
    Station Station,       // Loader / Printer / Mounter / Reflow / AOI
    DateTime Timestamp,
    StationResult Result,  // PASS / FAIL
    string? DefectCode,    // 不良代碼（FAIL 時必填）
    int CycleTimeMs        // 該站處理時間（可用來算 UPH）
);
```

### `DefectCode`（不良代碼）
| Code | 中文 | 常見站位 |
|---|---|---|
| `SOLDER_BALL` | 錫珠 | Reflow |
| `TOMBSTONE` | 立碑 | Mounter / Reflow |
| `BRIDGE` | 橋接（短路） | Reflow |
| `INSUFFICIENT` | 錫量不足 | Printer / Reflow |
| `MISALIGNMENT` | 偏移 | Mounter |
| `MISSING_COMPONENT` | 元件遺失 | Mounter |
| `LIFTED_LEAD` | 翹腳 | Reflow |

---

## 良率公式

### 站位良率（First Pass Yield, FPY）
某站位某段時間內，**首次通過**的板片數 ÷ **總投入**板片數

```
FPY(station, t1, t2) = pass_count / total_count
```

### 整線良率（Rolled Throughput Yield, RTY）
整條產線各站 FPY 的乘積。

```
RTY = FPY(Loader) × FPY(Printer) × FPY(Mounter) × FPY(Reflow) × FPY(AOI)
```

> 業界經驗：當 RTY < 95% 時，必須立刻找原因，否則一天下來會浪費大量物料。

---

## SPC 管制圖

統計製程管制（Statistical Process Control）用來判斷一個製程是否「在管制中」。
本 demo 實作 X-bar / R chart：

### 計算流程
1. 把資料分組（subgroup），預設每組 5 個樣本
2. 計算每組平均值 X̄ 與全距 R
3. 計算所有 X̄ 的平均 X̄̄ 與所有 R 的平均 R̄
4. UCL = X̄̄ + A2 × R̄
5. LCL = X̄̄ − A2 × R̄
6. 任何點超出 [LCL, UCL] 即視為 **out of control**

A2 是統計表中的常數（依 subgroup size 查表，5 → 0.577）。

### 觸發 SPC Alert 的規則
- **Rule 1**：單點超出管制界
- **Rule 2**：連續 7 點同方向（上升或下降）
- **Rule 3**：連續 7 點都在中心線同一側

---

## Hexagonal Architecture（埠與適配器）

```
┌─────────────────────────────────────────┐
│           Application Core              │
│  ┌──────────────────────────────────┐   │
│  │       Domain (純 C#)             │   │
│  │  - Entity / ValueObject          │   │
│  │  - Domain Service                │   │
│  │  - Domain Event                  │   │
│  └──────────────────────────────────┘   │
│           ▲              ▲              │
│           │ Port         │ Port         │
└───────────┼──────────────┼──────────────┘
            │              │
   ┌────────▼────┐   ┌─────▼──────┐
   │  Infrastructure  │  │  Adapters  │
   │  (EF Core, Cache)│  │  (REST, Hub)│
   └──────────────┘   └────────────┘
```

**鐵則**：
- Domain 不能 import 任何框架（EF Core / ASP.NET Core）
- Infrastructure 可以 import Domain
- Domain 透過 Interface（Port）和外界溝通

這樣的好處：
- 業務邏輯 100% 可被單元測試（不需資料庫）
- 換 ORM、換 Web 框架都不影響業務邏輯
- 新人讀 Domain 就能理解整個系統在做什麼
