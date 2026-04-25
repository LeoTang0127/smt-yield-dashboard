# API 規格

Base URL：`http://localhost:5080`

所有時間欄位皆為 ISO-8601 UTC 格式。

---

## 1. 即時良率

### `GET /api/yield/current`
取得當下整線即時良率（基於最後 N 分鐘的滾動視窗）。

**Query**
| Name | Type | Default | 說明 |
|---|---|---|---|
| `lineId` | string | LINE-A | 產線代號 |
| `windowMinutes` | int | 10 | 滾動視窗大小 |

**Response 200**
```json
{
  "lineId": "LINE-A",
  "timestamp": "2026-04-25T10:30:00Z",
  "windowMinutes": 10,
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

---

## 2. 歷史良率查詢

### `GET /api/yield/history`
按時間範圍取得歷史良率資料（聚合到分鐘）。

**Query**
| Name | Type | Required | 說明 |
|---|---|---|---|
| `lineId` | string | ✓ | 產線代號 |
| `from` | datetime | ✓ | 起始時間（UTC） |
| `to` | datetime | ✓ | 結束時間（UTC） |
| `granularity` | enum | minute | minute / hour / day |

**Response 200**
```json
{
  "lineId": "LINE-A",
  "granularity": "minute",
  "points": [
    { "ts": "2026-04-25T10:00:00Z", "yield": 0.9920, "total": 124 },
    { "ts": "2026-04-25T10:01:00Z", "yield": 0.9919, "total": 123 }
  ]
}
```

---

## 3. 不良 Top-N (Pareto)

### `GET /api/defects/top`
**Query**
| Name | Type | Required | 說明 |
|---|---|---|---|
| `lineId` | string | ✓ | 產線代號 |
| `from` | datetime | ✓ | 起始時間 |
| `to` | datetime | | 結束時間，預設 now |
| `n` | int | | Top N，預設 10 |
| `station` | string | | 限定某一站位 |

**Response 200**
```json
[
  { "code": "SOLDER_BALL",  "name": "錫珠",   "count": 38, "ratio": 0.42 },
  { "code": "TOMBSTONE",    "name": "立碑",   "count": 19, "ratio": 0.21 }
]
```

---

## 4. SPC 管制圖

### `GET /api/spc/xbar-r`
取得 X-bar / R 管制圖資料。

**Query**
| Name | Type | Required | 說明 |
|---|---|---|---|
| `lineId` | string | ✓ | 產線代號 |
| `from` | datetime | ✓ | 起始時間 |
| `subgroupSize` | int | | 子組大小，預設 5 |

**Response 200**
```json
{
  "centerLine": 0.9905,
  "ucl": 0.9982,
  "lcl": 0.9828,
  "points": [
    { "ts": "2026-04-25T10:00:00Z", "value": 0.9920, "outOfControl": false },
    { "ts": "2026-04-25T10:05:00Z", "value": 0.9810, "outOfControl": true,  "rule": "BEYOND_LCL" }
  ]
}
```

---

## 5. SignalR Hub `/yieldHub`

### Client → Server methods

#### `Subscribe(lineId: string)`
訂閱某條產線的即時事件。

#### `Unsubscribe(lineId: string)`
取消訂閱。

### Server → Client events

#### `YieldUpdated`
每 1 秒推送一次當下良率快照。
```json
{ "lineId": "LINE-A", "ts": "...", "yieldRate": 0.9904, "delta": -0.0008 }
```

#### `BoardCompleted`
有新板片完成所有站位。
```json
{ "lineId": "LINE-A", "boardId": "PCB-12345", "result": "PASS", "stations": {...} }
```

#### `SpcAlert`
SPC 規則觸發。
```json
{
  "lineId": "LINE-A",
  "ts": "...",
  "rule": "BEYOND_UCL",
  "metric": "yield",
  "value": 0.9810,
  "limit": 0.9982,
  "severity": "WARNING"
}
```

---

## 錯誤格式

所有錯誤統一回傳：
```json
{
  "error": {
    "code": "INVALID_LINE_ID",
    "message": "Line 'XYZ' not found",
    "traceId": "00-abc..."
  }
}
```

| HTTP | 用法 |
|---|---|
| 400 | 參數驗證失敗 |
| 404 | 資源不存在 |
| 422 | 業務規則違反 |
| 500 | 系統錯誤（含 traceId 方便追查） |
