# 開發規範

## 程式碼風格

- 遵循 [.NET Coding Conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- 啟用 nullable reference types（`<Nullable>enable</Nullable>`）
- 啟用 `TreatWarningsAsErrors`，警告即視為錯誤
- 統一用 `dotnet format` 格式化（Pre-commit 會自動跑）

## 命名

| 類型 | 慣例 | 範例 |
|---|---|---|
| 類別 / Record | PascalCase | `BoardEvent`, `YieldCalculator` |
| 介面 | I + PascalCase | `IBoardRepository` |
| 私有欄位 | `_` + camelCase | `_repository` |
| 區域變數 | camelCase | `boardCount` |
| 常數 | PascalCase | `DefaultWindowMinutes` |
| 檔案名 | 與主類別同名 | `BoardEvent.cs` |

## 分層原則（Hexagonal）

```
Api  ─── 只能依賴 → Domain, Infrastructure
Infrastructure ─ 只能依賴 → Domain
Domain ─ 不依賴任何專案
```

⚠️ 任何 PR 若違反此依賴方向，CI 會直接失敗（用 `NetArchTest` 規則檢查）。

## Commit Message

採用 [Conventional Commits](https://www.conventionalcommits.org/)：

```
feat(yield): add rolling window calculator
fix(spc): correct A2 constant for subgroup size = 5
docs(api): add SignalR event schema
test(domain): cover yield edge cases
chore(deps): bump EF Core to 8.0.10
```

類型：`feat`、`fix`、`docs`、`test`、`refactor`、`perf`、`chore`、`ci`。

## Branch 策略

- `main`：永遠可部署
- `develop`：日常合併目標（如果有的話，小專案可省略）
- `feature/<short-name>`：新功能
- `fix/<short-name>`：修 bug
- `chore/<short-name>`：雜事

PR 必須：
- 通過 CI（build + test + lint）
- 至少 1 位 reviewer 核准
- Squash merge 到 main

## 測試規範

| 層 | 必測 | 工具 |
|---|---|---|
| Domain | ✅ 必須，覆蓋率 ≥ 80% | xUnit + FluentAssertions |
| Infrastructure | ✅ 整合測試，用 SQLite in-memory | xUnit + Testcontainers (進階) |
| Api | ✅ WebApplicationFactory 端對端 | xUnit |

測試命名格式：`MethodUnderTest_Scenario_ExpectedResult`
```csharp
[Fact]
public void CalculateYield_WhenAllBoardsPass_ReturnsOne() { ... }
```

## Logging

- 用 `ILogger<T>`，不要用 `Console.WriteLine`
- 結構化日誌（structured logging）：
  ```csharp
  _logger.LogInformation("Board {BoardId} completed at {Station}", boardId, station);
  ```
- 不要把敏感資訊（token、密碼）寫進 log

## 設定管理

- 預設值寫在 `appsettings.json`
- 環境覆寫寫在 `appsettings.{Environment}.json`
- **絕對不可** 把實際 secret 寫進 git
- 本機開發用 `dotnet user-secrets`
- 生產環境用環境變數或 Key Vault

## PR Template

每個 PR 必須回答：
1. 這個 PR 解決什麼問題？
2. 怎麼測試的？
3. 有沒有 breaking change？
4. 是否需要 DB migration？

## 安全規範

- 任何 SQL 必須用參數化查詢（EF Core 已天然防止 SQL Injection）
- 對外 API 必須有 input validation（用 FluentValidation）
- 任何外部呼叫必須有 timeout 與 retry policy（用 Polly）
- 輸入長度與頻率限制（Rate Limiting）必須開啟
