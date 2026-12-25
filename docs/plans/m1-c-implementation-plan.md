# M1-C 实施前技术调查与详细实施方案（草案 · 待审查与创作者批准）

> 编制日期：2026-12-26
> 仓库文档基线：`main` @ `c1f537c`（`c1f537c01f3f38ac369c66337b5d3d05e40a3103`）；代码基线 `fe04d4f`（`fe04d4fc2d88f1966a800daee67aedbab427b8f7`）
> 状态：**仅完成技术调查与方案编写；M1-C 尚未开始，未获编码、部署或实机批准。**
> 本轮未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件；未编译、未运行测试、未部署、未启动游戏、未接触存档。
> 证据口径：**静态取证（只读反编译 / IL 调用链扫描）≠ 游戏实机验证**。文中“已确认”仅指静态取证或离线测试层面；凡标注“待实机验证”的项目不得视为已通过。离线测试通过、ChatGPT 代码审查通过、创作者验收通过、游戏实机验证是四种不同状态，不能互相替代。

---

## 0. 结论摘要

1. **M1-C 范围不变**（依据 `docs/plans/m1-implementation-plan.md` 与 `docs/PROJECT-HANDOFF.md` §7.2）：把 F9 面板扩为 M1 版（状态 / 修改 / 存档 / 测试四类）、提供“强制重置本模组数据（二次确认 + 记录重置前原文与操作日志）”、部署到游戏 `Mods\PlotExpansion\`、运行 `mod-scan`、在独立测试存档上实机验证（真实存档读写、生命周期钩子、磁盘持久化“保存→退出→重新加载”、坏档保护、换档/防串档、停用、重新加载）、更新 `tests/test-log.md` 并完成 M1 整体验收。不做 M2，不改剧情规则/数值。
2. **当前真实状态**：代码基线 `fe04d4f` 已通过审查与验收，但**从未部署、从未实机**；游戏内 `Mods\PlotExpansion\PlotExpansion.dll` 仍是 M0 版（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`），F9 只有 M0 的 3 个按钮。
3. **M1-B 接线事实**：`Main.cs` 只订阅 `OnGameLoadedNormal` 与 `OnNewGameStarted`；**未订阅日切钩子、没有自动保存、没有强制重置入口、F9 没有接入服务**。`LunStateService` 不暴露可修改的正式状态，只读经 `TryCopyState`、修改经 `TryMutate`、保存经 `TrySave`。
4. **F9 官方 API 足够做 M1 面板，但形态受限（已确认）**：`ModHelper.AddDebugPanel` / `AddDebugFunction` 只提供**无参数 `Action` 按钮**，没有输入框、确认弹窗、动态按钮文字或禁用态；面板最多 6 个自定义分类；模组面板出现在 F9 主面板 **Special** 列；按钮回调异常会被官方 `Run` 捕获并记 `LogError`。因此“打印/查看”输出到日志（F8 / `Player.log`），“二次确认”须由面板自己做两击/限时武装状态并绑定当前会话令牌。
5. **`OnHandlingNightlyServicesLate` 专项调查结论（静态）**：该钩子只在 `PlayerStore.EndNight()` 中触发；`EndNight()` 只由 `EndOfDayUIManager.OnEndDayButtonClick` 的黑屏过渡回调调用，且**先于** `BeginDay()`→`StoreStation.StartDay()`（`dayCounter++`）与同一流程末尾的 `PlayerStore.SaveGame()`。正常结束一天时，在钩子内写入的内存 `modData` **预期**会被随后的 `SaveGame()` 一起落盘（**静态推断，待实机证实**）；但反应堆爆炸 / aug 满值等 game over 分支会改走 `ExecuteGameOver()` 而**不调用 `SaveGame()`**。**建议 M1-C 首批不实现自动保存，只做 F9 手动保存；自动保存另列为可选的 M1-C-3，先实机探查触发时机与安全性后再由创作者决定是否启用。**
6. **测试安全方法**：存档目录为 `C:\Users\garsbary\AppData\LocalLow\Questing Goose Studio\Probably Stolen`。沿用 M0 的“完整备份 → 只用新建测试存档槽 → 退出后 `robocopy /MIR` 还原 → 逐文件 SHA256 一致”流程；不加载、不改写正式存档槽；测试期间关闭游戏进程后才做备份/还原；需处理 Steam 云与游戏自带自动保存的干扰（见 §6 待决定项）。
7. **建议分批**：M1-C-1 代码（F9 + `TryForceReset` + 离线测试，不部署）→ M1-C-2 部署 + 实机核心验证 + `mod-scan` + 还原校验 → M1-C-3（可选，须另行批准）日切钩子探查 / 受控自动保存 → M1-C-4 文档收尾与 M1 整体验收。每批提交后停止，等待审查/验收后再进入下一批。
8. **必须由创作者决定的事项已单独列于 §6**（共 8 项，含是否纳入自动保存、强制重置语义、确认交互、测试授权与 Steam 云处置等），本方案不替创作者决定。

---

## 1. 基线与现状核对

### 1.1 仓库、环境与部署现状

| 项 | 核对结果 | 依据 / 备注 |
|---|---|---|
| 分支 / 代码基线 | `main` @ `fe04d4fc2d88f1966a800daee67aedbab427b8f7`（M1-B-3 三次审查修订，2026-12-26 通过审查并验收） | `git log`；`docs/PROJECT-HANDOFF.md` §5.1 |
| 最新文档同步提交 | `c1f537c01f3f38ac369c66337b5d3d05e40a3103`（M1-B 验收状态同步，ChatGPT 审查通过） | `HEAD` |
| 工作区 | 仅 3 份未跟踪中文工作副本（按约定不入库），无未提交的已跟踪改动 | `git status --short` |
| 已部署模组 | `E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\PlotExpansion\`：M0 版 DLL 7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`；`manifest.xml` 版本 0.1.0 | 只读哈希；与 `tests/test-log.md` M0-08 一致 |
| 工程配置 | MOD：`netstandard2.1`；测试：`net10.0`，链接 `Core/*.cs` 与 `LunStateService.cs`；`local.props` 不入库；SDK 10.0.405 | 未改动 |
| 离线测试现状 | **920 PASS / FAIL 0**（401 + A 286 + G 102 + S 131）；两工程 0 警告 0 错误 | `tests/reports/m1-b-3/`（本次未重跑） |
| 开发工具标记 | 游戏根目录 `dev.txt` 存在（0 字节）；`1dev.txt` 不存在 → `DevTools.IsEnabled = true`、`DevTools.IsFullEnabled = false` | 反编译 `DevTools`；`dev.txt` 不是模组随发文件 |
| 游戏版本 | M0 记录为 1.0.1.5（Steam buildid 27316719）；M1-C 实测前须在日志/界面复核 | `tests/test-log.md` 零章；本次未启动游戏 |
| 存档目录 | `C:\Users\garsbary\AppData\LocalLow\Questing Goose Studio\Probably Stolen\`（含 `saves_index.es3`、`save_*.es3`、历史 `save_*_day*.es3`、`Player.log`、`Player-prev.log`、`GameLog_*.txt`、`steam_autocloud.vdf`、`ModData\`、`ModConfigs\` 等） | 只读目录列表；未打开、未修改任何存档内容 |

### 1.2 M1-B 已有能力（M1-C 可用的接口）与明确缺口

`LunStateService` 现有公开成员（`src/PlotExpansion/LunStateService.cs`）：

- 状态查询：`IsActive`、`Status`（`NotLoaded / Loaded / BadLocked`）、`RawText`、`IsDirty`、`LoadError`、`CurrentToken`。
- 生命周期入口：`OnGameLoadedNormal()`、`OnNewGameStarted(string)`、`Shutdown()`。
- 受控读写：`IsTokenCurrent(token)`、`TryCopyState(token, out copy, out error)`（独立副本）、`TryMutate(token, Action<LunState>, out error)`（克隆→委托→完整校验→独立提交对象→提交前复核→替换并 `Dirty=true`）、`TrySave(token, out error)`（把当前状态 JSON 写入当前存档对象内存 `modData`；**不代表落盘**）。
- 不变量：正式 `state` 是私有字段，无公开属性/字段暴露；`TryMutate` 失败不改状态与 `Dirty`；坏档锁定后 `TryCopyState/TryMutate/TrySave` 全拒；`Shutdown` 不写存储。

**M1-C 的明确缺口**（全部属于 M1-C，不在本轮实现）：

1. F9 没有任何 M1 功能：`DebugPanel.cs` 仍是 M0 三按钮，且“打印模组信息”仍自称 M0。
2. `LunStateService` **没有强制重置入口**；M1-B 明确“坏档永久拒绝直到 M1-C 授权重置”。
3. `Main.cs` 未把服务/后端提供给 F9；`DebugPanel` 构造时服务尚未创建（当前顺序：先建面板并注册 → `EnsureStateService()`）。
4. 没有 `OnHandlingNightlyServicesLate` 订阅与自动保存（M1-B 有意不做）。
5. 所有真实生命周期、ES3 恢复、落盘、换档、停用行为均未实机验证。

---

## 2. 技术调查报告

### 2.1 官方 F9 调试面板 API（静态取证，已确认）

取证来源：`Assembly-CSharp.dll` 只读反编译（`ModHelper`、`CustomUIDebugPanel`、`DevTools`、`CustomUIManager`）；未运行游戏。

| 公开接口（`ModHelper`） | 签名 | 实际转调 |
|---|---|---|
| `AddDebugPanel` | `bool AddDebugPanel(string modId, string id, string title, string[] categories, bool searchable = true)` | `CustomUIDebugPanel.AddPanel(id, title, categories, source: modId, searchable)` |
| `AddDebugFunction` | `void AddDebugFunction(string modId, string category, string name, Action action, bool tall = false)` | `CustomUIDebugPanel.Add(category, name, action, tall, source: modId)` |
| `RemoveDebugFunctions` | `int RemoveDebugFunctions(string modId)` | `CustomUIDebugPanel.Remove(source: modId)` |
| `RemoveDebugPanel` | `bool RemoveDebugPanel(string modId, string id)` | `CustomUIDebugPanel.RemovePanel(id, source: modId)` |
| `OpenDebugPanel` | `bool OpenDebugPanel(string modId, string id)` | `CustomUIDebugPanel.OpenPanel(id, source: modId)`；要求 `DevTools.IsEnabled` |

**关键机制（已确认）：**

1. **模组面板的注册与入口**：`AddPanel` 把面板 id 记为 `debug_panel:<source>:<id>`，分类记为 `<source>:<category>`（显示时还原为原标签）。模组面板会自动出现在 F9 主面板 **Special** 列，按钮名即面板 `title`，并带“Added by mod '<source>'”提示；点击后打开该模组自己的多列面板。
2. **分类限制**：每个面板最多 **6** 个分类；空串与重复项跳过；与内置分类同名的分类（`Store`、`Command`、`Spawn`、`Special`、`Modding`、`Scene`、`Kits`、`Items`、`Customers`、`Butcher`、`Lou`、`Eleanor`、`Serpico`、`Story Days`）在 `AddPanel` 中被**跳过**（避免占内置列）；没有任何可用分类时返回 `false`、面板不注册。中文分类（`状态`/`修改`/`存档`/`测试`）不与内置分类冲突，合法。
3. **函数分类解析**：`AddDebugFunction` 先查 `CATEGORIES`，找不到再查 `<modId>:<category>`；两者都没有则**回退到 `Special` 并打印 warning**。所以若面板注册失败，继续注册按钮会把按钮散落进官方 Special 列；M1-C 设计为**面板注册失败则不注册按钮**（仅 warning），避免污染官方面板。
4. **按钮形态**：按钮是固定文本 + 无参 `Action`，`tall: true` 只是加高样式；**没有输入框、复选框、确认对话框、动态改变按钮文字/禁用态的接口**。`source` 仅生成 “Added by mod '…'” 提示，公开 `AddDebugFunction` 没有自定义 tooltip 参数。面板默认 `searchable: true`，带搜索框，可按按钮名过滤高亮。
5. **回调执行与异常**：点击 → `Run(entry)` → `try { entry.action(); } catch (Exception ex) { Debug.LogError("[CustomUI] Debug function '<name>' threw: " + ex); }`。回调在 UI 主线程同步执行；抛异常会被官方吞掉并记一条 Error，面板继续可用。
6. **动态刷新**：`Add` / `Remove` 在面板已打开时触发 `RebuildIfOpen()`（按当前 `entries` 重建窗口）。`AddPanel` 同 id 重复注册会替换旧面板定义并尽量保持打开状态；本项目无此需求。
7. **卸载**：`RemoveDebugFunctions(modId)` 会移除所有 `source == modId` 的按钮，并调用 `RemovePanelCore` 关闭/清理该模组的所有面板（返回值为移除的**按钮数**，不含面板数）。`modId` 为空时直接返回 0。
8. **启用前提**：`DevTools.IsEnabled` = `1dev.txt` 存在或编辑器或 `dev.txt` 存在；`DevTools.IsFullEnabled` 仅 `1dev.txt`/编辑器。当前只有 `dev.txt`（0 字节），足够开启 F9 与模组面板；`IsFullEnabled` 只影响官方 Marketing/Story 面板与 `Marketing` 分类映射，不影响模组面板。
9. **无 F9 时的行为**：`remove` 等接口不依赖 `DevTools`；`OpenDebugPanel` 依赖。F9 面板本身由官方按键/DevTools 控制，M0 已验证当前环境 F9 可用。

**对本方案的设计约束**：状态展示一律用 `ModLog`（F8 / `Player.log`）；数值调整用固定步长按钮；二次确认用“同一按钮连续两次点击 + 限时 + 绑定当前会话令牌”的武装态，不使用（也不存在）官方弹窗；按钮回调内部必须自行 try/catch（虽然官方会兜底，但不应依赖）。

### 2.2 当前 `DebugPanel.cs` 与 F9 功能缺口

当前实现（`src/PlotExpansion/DebugPanel.cs`，84 行，M0 遗留）：

- 面板 id `m0`，标题 `Plot Expansion · M0`，分类 `状态`、`测试`。
- 按钮：`打印模组信息`（`tall`，仍打印“当前阶段：M0 工程骨架”）、`打印当前日期`（`StoreStation.GetDayCounter()`）、`写一条测试日志`。
- `Unregister()` 调用 `ModHelper.RemoveDebugFunctions(modId)`。
- 不持有 `LunStateService`，没有坏档/会话/状态概念。

**缺口对照表**（对照 `docs/plans/m1-implementation-plan.md` §5 的 M1 F9 要求）：

| 计划要求 | 现状 | M1-C 目标动作 | 依赖的受控接口 |
|---|---|---|---|
| 打印模组信息 | 有，但文案停留在 M0 | 更新为 M1-C 面板文案（不宣称 M1 完成） | `ModManifest`、`ModHelper.GetGameVersion` |
| 打印当前日期 | 有 | 保留 | `StoreStation.GetDayCounter()` |
| 打印完整状态 + 派生值 + 会话/坏档/脏标记 | **缺** | 新增“打印服务状态与完整状态” | `IsActive/Status/IsDirty/LoadError/RawText/CurrentToken` + `TryCopyState`；派生 `LunRules.GetAddictionTier/GetDailyExposureRate/ExpectedExposure/CalculateRank` |
| 好感 ±10、成瘾 ±1、越界 +0.5/−1、白/灰切换、推进一个晋升机会 | **全缺** | 新增 7 个修改按钮（仅内存、标脏、不写存储） | `TryMutate`（纯函数夹取用 `LunRules.ApplyFavorDelta/AddExposure/CompleteOpportunity` 等） |
| 保存状态 | **缺** | 新增；日志严格区分内存写入与落盘 | `TrySave` |
| 从当前存档读取 | **缺** | 新增“从当前存档对象重新读取（仅内存，不重读磁盘）” | `OnGameLoadedNormal()`（签发新令牌；未存修改会被丢弃） |
| 打印存储原文/长度 | **缺** | 新增 | `RawText`（坏档时为保留的原文） |
| 强制重置（二次确认 + 记录重置前原文） | **缺；服务也没有入口** | 服务新增受控 `TryForceReset` + F9 两击确认按钮 | `TryForceReset`（新增）+ `RawText` 日志 |
| 写测试日志 | 有 | 保留 | `ModLog` |
| 运行规则自检（纯函数，不改状态） | **缺** | 新增；只验证现有已验收规则（旧 +3 口径，注明不含 D-61/真实 ID 修订） | `LunRules` 纯函数 + 临时 `LunState` 实例（不接触服务状态与存储） |
| 旧会话令牌写入测试（预期被拒绝） | **缺** | 新增；要求当前 `!IsDirty`，旧令牌的 `TryMutate`/`TrySave` 均拒绝且状态/存储不变 | `CurrentToken` + `OnGameLoadedNormal()` + `TryMutate`/`TrySave`（旧令牌） |
| 写入坏档数据（仅测试副本） | **缺** | 新增“注入坏档并重新读取（仅测试副本）”两击确认；写入固定非法载荷后调用 `OnGameLoadedNormal()` 验证 `BadLocked` 且原文保留 | Main 提供的测试写入委托（经同一 `ModHelperSaveBackend`）+ `OnGameLoadedNormal()` |
| 主菜单/未进档点击安全 | 日期按钮有提示 | 所有按钮统一在无活动服务/无令牌/未加载时只记日志、不抛异常、不写存储 | 服务自身拒绝路径 |
| 卸载面板 | `RemoveDebugFunctions` | 改为新面板 id/title；卸载仍走 `RemoveDebugFunctions`（一并清理按钮与面板） | `ModHelper.RemoveDebugFunctions` |

### 2.3 `Main.cs` 与 `LunStateService.cs` 当前接线（已确认）

- `Main.Init`：仅保存 `Instance`、`Manifest`、`Log`；日志文案仍为 “M1-B…尚待实机验证”。
- `Main.OnEnable`：注册 F9 面板（`new DebugPanel(ModId, Log)` → `Register()`，文案 “Plot Expansion · M0”）→ `EnsureStateService()`（创建 `ModHelperSaveBackend` 与 `LunStateService`）→ `SubscribeLifecycleHooks()`（`hooksSubscribed` 防重复；仅 `ModHook.OnGameLoadedNormal += HandleGameLoadedNormal`、`ModHook.OnNewGameStarted += HandleNewGameStarted`）。
- 两个处理器内部 `try/catch`，只转调 `stateService.OnGameLoadedNormal()` / `OnNewGameStarted(arg)`，异常记 `Error`。
- `GetStoreOrNull`：`PlayerStore.HasInstance ? (object)PlayerStore.Instance : null`（避免懒创建）；`GetRunId` 读 `playerStore.runID`（null → 空串）；`GetSlotId` 读 `playerStore.saveSlotId`。
- `OnDisable`：`stateService.Shutdown()` → `UnsubscribeLifecycleHooks()`（分别 try/catch `-=`）→ 清空 `stateService`/`saveBackend` → `debugPanel.Unregister()` → 记 “已退订生命周期钩子并清空内存状态；未写入存档（OnDisable 不自动保存）”。
- `ModHelperSaveBackend`：`Has → ModHelper.HasModData`、`Get → ModHelper.GetModData(ns, key, null)`、`Set → ModHelper.SetModData(ns, key, value)`。
- `LunStateService`：不直接引用游戏程序集；所有公开入口内部 try/catch；无重置入口；无日切钩子；不自动保存。
- **M1-C 需要改动的接线点**：`OnEnable` 中先创建服务、再把服务与“测试用原始写入委托”交给 `DebugPanel`；面板注册失败时的分支；更新启动/停用日志文案（不再写“M1-B 尚待实机验证”，改为 M1-C 面板阶段）；`OnDisable` 保持“先 Shutdown、再退订、再卸载面板、无写入”的顺序。若后续批准自动保存，再在 `SubscribeLifecycleHooks`/`UnsubscribeLifecycleHooks` 增加第三个钩子。

### 2.4 `ModHelperSaveBackend` 的读写方式与持久化链路（已确认 + 待实机）

**静态事实：**

- `ModHelper.ModDataKey(modId, key) = modId + ":" + key`；实际键为 `plot_expansion_lun:lun_state_v1`。
- `ModHelper.ModDataStore(warn)` 内部是 `PlayerStore.Instance?.ModData()`。**注意：`PlayerStore.Instance` 在无实例时会懒创建一个新 `PlayerStore`**（日志 “A new PlayerStore has been created”）。因此任何后端读写都必须先确认当前会话/存档对象存在；`LunStateService` 已用 `getStoreOrNull()`（`HasInstance`）门控，F9 的测试写入也必须同样门控，绝不能在主菜单调用后端。
- `SetModData` 返回 `void`：把 `value ?? ""` 写入当前 `PlayerStore.modData` 字典；不检查调用者身份、不返回失败；`GetModData(modId, key, fallback)` / `HasModData` 读同一字典。
- `PlayerStore.modData` 是 public 字段（`Dictionary<string,string>`），由 ES3 随 `"playerStore"` 一起保存/恢复（`WriteSlotFile`：`ES3Writer.Write<PlayerStore>("playerStore", this)` + `Write<StoreStation>("storeStation", StoreStation.Instance)`）。
- **持久化路径**：
  - 游戏保存 `PlayerStore.SaveGame()`：`FireOnGameSaving` → 编码各库存 → `SaveFiles` 轮转历史 → `WriteSlotFile()` 写 `.es3` → `AutosaveHelper.OnGameSaved` → `FireOnGameSaved` → 日志 `"Game Saved in Slot: N"`；失败路径日志 `"Game NOT saved in Slot: N"`。
  - 手动保存：ESC 菜单保存按钮 `EscapeUIManager.OnSaveGame()` / 保存热键 `OnSaveHotkey()` → `AutosaveHelper.BeginManualSave()` → `BeginSave()` → `SaveNow()` → `PlayerStore.AutoSave()`（置 `autosaveInProgress=true` 后调用 `SaveGame()`）。若 `GetManualSaveBlockReason()` 非空（拖拽物品、过渡中等），保存会被阻挡并提示，不写盘。
  - 游戏自带自动保存：`AutosaveHelper.Tick()`（按游戏选项间隔、静置 5 秒等条件）→ `BeginSave()` → 同上 `SaveGame()`；受模组 `ModHelper.BlockAutosave` 影响，但本项目不使用其阻断。
  - 日切保存：`OnEndDayButtonClick` 黑屏回调末尾调用 `SaveGame()`（game over 分支除外，见 §2.6）。
- **F9 `TrySave` 的语义**：只调用 `backend.Set` → 只改内存 `modData`；`Dirty=false`、`RawText=JSON` 只表示“已写入当前存档对象”。游戏未执行 `SaveGame()` 前，磁盘上的 `save_<slot>.es3` **不变**；此点可用文件 SHA256 在实机验证。
- `OnDisable` / 返回主菜单（`PlayerStore.ResetData()` 把静态实例置空）都不由本模组写存储；退出时未保存的状态自然丢失。

**待实机确认（不得当成已知）**：ES3 是否确实恢复 `modData`/`runID`/`saveSlotId`（在 `OnGameLoadedNormal` 时点）；`SetModData` 写入后经 `SaveGame()` 是否确实落盘；手动保存/自动保存/日切保存的真实日志与文件变化；退出游戏时游戏自身是否会自动保存。

### 2.5 生命周期顺序（静态反编译结论 + 待实机点）

| 流程 | 静态顺序（只提取与本项目相关步骤） | 待实机验证 |
|---|---|---|
| 读档 `PlayerStore.LoadGame()` | `FireOnGameLoadedInit` → `ES3.LoadInto("playerStore", loadFile, this)` → `ES3.LoadInto("storeStation", loadFile, StoreStation.Instance)` → 难度等修正 → `saveSlotId = NewGameData.Instance.saveSlot` → `FireOnGameLoadedEarly` → 若干 `GuardedLoadStep` → **`FireOnGameLoadedNormal`**（M1-B-3 读档入口）→ 解码各库存 → … → `AutosaveHelper.OnGameLoaded()` → `FireOnGameLoadedLate` | `OnGameLoadedNormal` 触发时 `PlayerStore.HasInstance` 为真、`runID` 非空、`saveSlotId` 已恢复、`HasModData/GetModData` 可读到存档里的 JSON；且只触发一次 |
| 新游戏 `NewGameData.HandleInitialItem()` | `EmporiumEntry.Start()` 新游戏分支：`PlayerStore.Instance.StartNewGame()` → `HandleNewGamePerkBeforeItems` → `AddStartingItem()` → `HandleInitialItem()` → `GiveScenarioKit` → `GivePerkStartingItems()` → **`FireOnNewGameStarted(scenarioId)`**（此时 `runID == ""`、`saveSlotId` 未分配、`modData` 为空）→ `HandleSkipIntro` → `HandleNewGamePerk` → `PlayerStore.Instance.InitialSave()`（`saveSlotId = NextFreeSlotId()`、`runID = Guid.NewGuid().ToString()`、`SaveGame()`） | `OnNewGameStarted` 每次新游戏恰好一次；当时 `runID` 为空串；`InitialSave` 后 `runID` 非空、首次 F9 操作触发“重签令牌”日志；新游戏不读旧 modData、不把旧档状态带进来 |
| 结束一天 `EndOfDayUIManager.OnEndDayButtonClick()` | 黑屏过渡回调内：`ForceImmediateClose` → `storeState = MORNING` → 关闭 UI → `PlayerStore.EndNight()`（`GoingSleepEarly` → … → **`FireOnHandlingNightlyServicesLate`** → … → `GoingSleepLate`）→ `storeEventManager.OnDayEnd()` → `BeginDay()` → `StoreStation.StartDay()`（**`dayCounter++`**）→ 教程 → 若反应堆爆炸/aug 满值：`ExecuteGameOver(...)`（**不 `SaveGame`**）；否则 `SaveGame()` | 钩子触发一次/夜；钩子时 `dayCounter` 仍为刚结束的旧一天；随后 `Game Saved in Slot: N`；确认无本模组自动保存时不会出现意外写入 |
| 返回主菜单 | `PlayerStore.ResetData()` 把静态实例置空（调用点位于主菜单协程） | 回主菜单后旧令牌失效（store 为 null 或下一次 `BeginSession` 递增代次）；不残留可读状态 |
| 模组停用 / 退出游戏 | `Main.OnDisable()`：`Shutdown()` → 退订两钩子 → 清引用 → `RemoveDebugFunctions`；模组自身不写存储 | 日志顺序正确、无 Error；`OnDisable` 未写存储；`Shutdown` 后旧令牌无效 |

### 2.6 `OnHandlingNightlyServicesLate` 专项调查（重点）

**触发链（IL 调用者扫描 + 反编译，已确认）：**

1. `ModHook.OnHandlingNightlyServicesLate` 是 `public static event Action`；IL 扫描显示 `FireOnHandlingNightlyServicesLate()` 在程序集中**唯一直接调用者**是 `PlayerStore.EndNight()`。
2. `PlayerStore.EndNight()` 在程序集中唯一直接 IL 调用者是 `EndOfDayUIManager.OnEndDayButtonClick()` 中的黑屏回调 lambda（`<OnEndDayButtonClick>b__0`）；未见其他直接调用路径（无退出、无读档、无调试面板直接调用；不排除场景序列化/反射等非 IL 路径，实机日志可佐证）。
3. `EndNight()` 内部顺序（节选）：`FireOnGoingSleepEarly` → 夜间设施/服务处理 → `FireOnHandlingNightlyServicesEarly` → `HandleOtherServices`、`HandleJanitorial`、`HandlePower`、`HandleInsurance`、`HandleVandalism`、`HandleButcherHunting`、`Lou*`、`UseCountHelper`、`HandleInspectionEarlyWarning`、`HandleOperation`、`HandleAfterhourDebuff`、`StartingPerkContent.HandleNightEating` → **`FireOnHandlingNightlyServicesLate`** → `%7` 促销重置 → `healthData.OnSleep` → `StorePhoneClient.OnEndDay` → `storeState = MORNING` → … → `FireOnGoingSleepLate`。
4. 黑屏回调在 `EndNight()` 之后继续：`OnDayEnd()` → `BeginDay()`（其中 `StoreStation.StartDay()` 执行 `dayCounter++`；IL 扫描显示 `StoreStation.StartDay` 的唯一直接调用者是 `PlayerStore.BeginDay`，后者的唯一直接调用者也是该回调）→ 教程 → 反应堆/aug 结算 → 正常分支 `PlayerStore.Instance.SaveGame()`。
5. `ModHook.SafeInvoke` 对每个订阅者单独 `try/catch` 并记录处理器异常，一个模组处理器抛异常不会中断其他处理器或后续 `SaveGame()`。钩子在主线程同步执行，位于黑屏过渡期间。

**结论（哪些是已确认的静态事实，哪些必须实机）：**

| 问题 | 结论 | 性质 |
|---|---|---|
| 何时触发？ | 只在玩家通过“结束一天”按钮进入的夜间流程中触发，位于夜间处理末尾，**在 `BeginDay()` 之前** | 静态已确认 |
| 触发时 `dayCounter` 是几天？ | **还是刚结束的那一天**（`dayCounter++` 在之后的 `BeginDay()` 里） | 静态已确认 |
| 之后会不会落盘？ | 正常分支会在同一回调末尾 `SaveGame()`；此时 `modData` 中的内存写入应随 `PlayerStore` 被 ES3 写出 | 静态推断，**必须实机证实** |
| 是否所有情况都会落盘？ | **否**——反应堆爆炸 / aug 满值等分支走 `ExecuteGameOver`，不调用 `SaveGame()` | 静态已确认 |
| 触发几次？ | 静态路径上每次结束一天一次；实机需确认无重复/无额外调用 | 待实机 |
| 退出游戏 / 回主菜单会触发吗？ | 不会（仅 EndDay 按钮路径） | 静态已确认 |
| 能否安全用于自动保存？ | 仅是候选安全点；必须验证触发次数、时点、与后续 `SaveGame` 的关系、异常时游戏不中断 | **待实机** |

**安全评估与建议：**

- 若将来在 `OnHandlingNightlyServicesLate` 里调用 `TrySave(token)`：因为同一流程后续会 `SaveGame()`，正常夜晚能把内存写入落盘；但 `game over` 夜不会落盘，且 `TrySave` 会把 `Dirty` 清为 `false`（按 M1-B 语义，`Dirty` 只表示“已写入内存 modData”，不承诺落盘）。这是可接受的数据语义（不会损坏存档），但报告与日志不得写成“已落盘”。
- 夜间钩子的主线程同步特征、黑屏回调环境与多模组订阅顺序要求处理器**极短、只做令牌校验 + `TrySave` + 日志、不抛异常、不碰 UI、不改游戏状态**。
- 若未来 M2 日切 tick 复用该钩子，必须注意“钩子时 `dayCounter` 仍是旧一天”；本批次不实现任何 tick 业务，不在 M1-C 处理该问题。
- **建议**：M1-C-1（F9 + 服务重置）与 M1-C-2（实机核心验证）**不订阅该钩子、不启用自动保存**；把“日切安全点自动保存”单列为可选的 **M1-C-3**：先获创作者批准，再决定是只加日志探查还是直接加受控保存，实机验证通过后才可保留；若验证不可靠，按既定约定只保留 F9 手动保存（见 §6 决定项 D-C-1）。

### 2.7 独立测试存档、备份与还原（M1-C 实机流程基础）

- **存档目录**：`C:\Users\garsbary\AppData\LocalLow\Questing Goose Studio\Probably Stolen\`（Unity `Application.persistentDataPath`；`SaveFiles.AbsolutePath(relative)` 即 `Path.Combine(Application.persistentDataPath, relative)`）。目录内容核对：`saves_index.es3`、`save_1.es3`、`save_3.es3`、`save_14.es3`、`save_15.es3` 及历史 `save_*_day*.es3`、`Player.log`、`Player-prev.log`、`GameLog_*.txt`、`steam_autocloud.vdf`、`ModConfigs\`、`ModData\`、`Unity\` 等。**这些都是本机私有数据，不入库、不改动正式槽内容。**
- **M0 已验证的流程**（见 `tests/test-log.md` 零章）：测试前备份整个存档目录 → 测试期间只动测试副本 → 退出后 `robocopy /MIR` 还原 → 逐文件 SHA256 核对一致（`RESTORE_VERIFIED_IDENTICAL`）。M1-C 沿用并更严格记录：
  1. **前置**：确认游戏进程完全退出（`Probably Stolen.exe` 不存在）；记录游戏版本/日期/当前部署 DLL SHA256；确认 `dev.txt` 存在；选定备份目录（放在仓库外的工作目录，例如 `C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\probe\m1c\backup_<时间戳>\`），不在仓库内保存个人存档。
  2. **完整备份**：`robocopy "<存档目录>" "<备份目录>" /E /COPY:DAT /R:2 /W:3`；对原目录全部文件生成清单（相对路径 + 字节数 + SHA256），对备份目录生成同样清单并比对一致。
  3. **只用独立测试存档**：进入游戏后**只新建测试存档槽**（New Game），记录其 `saveSlotId` 与 `runID`（F9 打印）；**不加载、不保存、不覆盖任何正式存档槽**。所有破坏性测试（注入坏档、强杀进程）只在专用测试槽进行。
  4. **测试期间**：按场景记录 F9 日志（F8 截图）、`Player.log` / `GameLog_*.txt` 中 `[Plot Expansion]`、`[CustomUI]`、`Game Saved in Slot`、`OnEndDayButtonClick` 等关键行；记录关键步骤前后的存档文件哈希（用于证明 F9 保存未写磁盘等）。
  5. **还原**：退出游戏并确认进程结束 → 关闭/暂停可能覆盖存档的同步（见 §6）→ `robocopy "<备份目录>" "<存档目录>" /MIR /COPY:DAT /R:2 /W:3` → 重新生成清单，验证文件集合、字节数、SHA256 **完全一致**、无多余文件（`RESTORE_VERIFIED_IDENTICAL`）。
  6. **还原后**：报告里记录备份路径、清单位置、还原校验结论；截图与脱敏日志摘录放 `tests/screenshots/`、`tests/reports/m1-c/`。

PowerShell 清单示例（计划用，不在本轮执行）：

```powershell
$save   = Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'
$backup = 'C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\probe\m1c\backup_YYYYMMDD-HHmmss'
# 前置：确认游戏已关闭；备份
robocopy $save $backup /E /COPY:DAT /R:2 /W:3
Get-ChildItem -LiteralPath $save -Recurse -Force -File | ForEach-Object {
  [pscustomobject]@{
    Rel    = $_.FullName.Substring($save.Length + 1)
    Size   = $_.Length
    Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
  }
} | Sort-Object Rel | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $backup 'sha256_before.csv')
# 还原：先关闭游戏
# robocopy $backup $save /MIR /COPY:DAT /R:2 /W:3
```

**风险提示**：`Player.log`/`GameLog_*.txt` 会被每次启动重写/追加，所以必须整目录备份、退出后整目录还原；Steam 云（`steam_autocloud.vdf`）可能在测试期间把测试槽或改动同步上云，建议测试时让 Steam 离线或暂停该游戏云同步；游戏内自动保存若开启，会在任意安静时刻写盘并轮转历史，测试时建议记录其设置并在测试槽验证。

### 2.8 已确认事实清单（静态取证 / 离线测试层面）

1. `ModHelper` 的 F9 调试面板仅支持无参 `Action` 按钮、固定文字、最多 6 个自定义分类；模组面板挂在主面板 Special 列；卸载用 `RemoveDebugFunctions(modId)` 一并移除按钮与面板；回调异常由官方 `Run` 捕获记 Error。
2. `AddPanel` 失败（无可用分类等）返回 `false`；面板未注册时 `AddDebugFunction` 的未知分类会回退到 `Special` 并 warning。
3. `DevTools.IsEnabled` 由 `dev.txt`/`1dev.txt`/编辑器决定；当前 `dev.txt` 存在、`1dev.txt` 不存在。
4. `ModHelper.ModDataStore` 通过 `PlayerStore.Instance`（懒创建）取 `modData`；`SetModData` 为 `void`，只写当前局内存 `modData`；键为 `modId + ":" + key`。
5. `PlayerStore.SaveGame()` 由 `WriteSlotFile` 用 ES3 写 `"playerStore"`（含 public `modData`、`runID`、`saveSlotId`）与 `"storeStation"`；成功日志 `Game Saved in Slot: N`，失败 `Game NOT saved in Slot: N`。
6. 手动保存与自动保存走同一个 `PlayerStore.AutoSave()` → `SaveGame()`；手动保存入口 `EscapeUIManager.OnSaveGame/OnSaveHotkey` → `AutosaveHelper.BeginManualSave`。
7. 读档顺序：`OnGameLoadedInit` → ES3 `LoadInto` → … → `OnGameLoadedEarly` → … → `OnGameLoadedNormal` → 解码库存 → … → `OnGameLoadedLate`。
8. 新游戏顺序：`OnNewGameStarted`（`runID` 空、无槽、`modData` 空）→ … → `InitialSave`（分配槽 + `runID = Guid` + `SaveGame`）。
9. `EndNight()` 中 `OnHandlingNightlyServicesEarly/Late` 的位置；`OnHandlingNightlyServicesLate` 早于 `BeginDay()`（`dayCounter++`）与 `SaveGame()`；`EndNight()` 在程序集中的唯一直接 IL 调用者为结束一天按钮回调；game over 分支不 `SaveGame()`。
10. `PlayerStore.ResetData()` 置空静态实例；`PlayerStore.HasInstance` 可避免懒创建。
11. 当前部署 DLL 为 M0 版（哈希见 §1.1）；M1-B 离线测试 920 PASS / 0 FAIL。
12. `LunStateService` 当前无强制重置 API；`OnDisable` 只 `Shutdown`/退订/卸载面板，不写存储。

### 2.9 尚待实机验证清单（M1-C 必须逐项记录，不得先写成通过）

| # | 待验证事项 | 验证方式（场景编号见 §5） |
|---|---|---|
| V-01 | `OnGameLoadedNormal` 时 `modData`/`runID`/`saveSlotId` 已由 ES3 恢复，且 `HasInstance` 为真 | T-C-03、T-C-04、T-C-05 |
| V-02 | `OnNewGameStarted` 每次新游戏恰好一次、当时 `runID == ""`；`InitialSave` 后首次操作重签令牌 | T-C-03、T-C-14 |
| V-03 | `TrySave`（F9 保存）只改内存 `modData`，磁盘存档文件哈希不变 | T-C-08 |
| V-04 | 经游戏 `SaveGame()`（ESC 手动保存或日切保存）后，`modData` 随存档落盘；退出→重启→重载后状态一致 | T-C-09、T-C-12 |
| V-05 | 未落盘的内存修改（F9 只保存但未触发游戏保存，随后强退）不持久化 | T-C-10 |
| V-06 | 两测试档切换、新游戏后旧状态不串档；旧令牌被真实服务拒绝 | T-C-13、T-C-14、T-C-15 |
| V-07 | 坏档锁定在真实游戏中的表现：原文保留、所有修改/保存/副本被拒、重载仍锁定 | T-C-16、T-C-17、T-C-18 |
| V-08 | 强制重置二次确认、原文日志、重置后恢复可用；重置只写内存、不落盘 | T-C-19、T-C-20 |
| V-09 | `OnDisable` 不写存储、日志顺序、旧令牌失效；退出后重新进入正常 | T-C-21 |
| V-10 | `OnHandlingNightlyServicesLate` 触发次数、时点（`dayCounter` 旧值）、与 `SaveGame` 的关系、异常隔离（仅 M1-C-3 若获批） | T-C-22 |
| V-11 | 部署 M1-C 后 `mod-scan plot_expansion` 通过、manifest 覆盖检测项；F9 面板与全部按钮在真实游戏可点击 | T-C-01、T-C-02 |
| V-12 | 多 MOD 实机隔离（D-04，若存在第二测试模组；否则保持未验证风险记录） | T-C-23（可选） |

### 2.10 风险清单与缓解（M1-C 相关）

| # | 风险 | 影响 | 缓解 / 设计选择 |
|---|---|---|---|
| R-01 | 把 `OnHandlingNightlyServicesLate` 的静态结论当成“已可自动保存” | 可能在不可靠时点自动写档或误称落盘 | M1-C-1/2 不订阅；单列 M1-C-3 探查；须创作者批准后再做；报告只按实机日志下结论 |
| R-02 | 夜间自动保存遇 game over 分支不 `SaveGame()`，但 `TrySave` 已清 `Dirty` | 当夜状态仅内存、退出即丢（不损坏存档） | 文档/日志明确“内存写入≠落盘”；若将来启用，报告写清该边界；不修改游戏保存流程 |
| R-03 | F9 测试注入坏档后，游戏自带自动保存/用户误点保存把坏数据写进测试槽 | 仅测试槽被“坏档”，若误在正式槽将污染正式存档 | 仅测试槽操作；注入前两击确认并在日志醒目警告；测试期关闭自动保存并记录；整目录备份+还原+哈希 |
| R-04 | 在主菜单/无存档对象时直接调用后端（`ModHelper.*` 会懒创建 `PlayerStore`） | 产生游离 `PlayerStore` 实例、行为异常 | 所有路径先经服务校验（`IsActive` + `CurrentToken` + store 存在）；测试注入委托也先检查 `PlayerStore.HasInstance`；面板按钮统一当失败处理并记日志 |
| R-05 | `AddPanel` 失败仍继续加按钮 → 按钮回退进官方 `Special` 列 | 污染官方 F9 主面板、难以定位 | 面板注册失败时跳过全部 `AddDebugFunction`，仅 warning；卸载仍调 `RemoveDebugFunctions` |
| R-06 | 二次确认被绕过：单击即重置；或武装状态跨会话生效 | 误删/误改坏档或新会话状态 | 两击确认 + 15 秒时限 + 绑定当前令牌（`IsTokenCurrent(armedToken)` 与代次/runID/store 一致）+ 点击其他按钮或超时即解除；`OnDisable` 丢弃面板 |
| R-07 | 强制重置仅写内存 `modData`，被误认为“已落盘修复” | 玩家未让游戏保存就退出，重载仍坏档，误以为重置失败/丢数据 | 重置日志与方案明确“已写入当前存档对象内存，待游戏保存流程落盘”；测试 T-C-20 专门验证两种路径 |
| R-08 | 修改按钮在边界值（好感 100、成瘾 0 等）夹取后值未变，但 `TryMutate` 仍置 `Dirty=true` | 面板显示“成功”但值没变，可能让测试记录困惑 | 日志明确输出 `旧值→新值（未变化）`；说明 `Dirty=true` 是服务既有语义；不另写一套旁路逻辑 |
| R-09 | “从当前存档重新读取”被误解为“从磁盘重载” | 测试结论错误 | 按钮名/日志统一写“从当前存档对象内存重新读取（不重读磁盘）”；磁盘重载场景必须回主菜单/重启后重载 `save_<slot>.es3` |
| R-10 | 旧会话令牌写入测试依赖 `OnGameLoadedNormal()` 模拟新会话，会丢弃当前未保存修改 | 误点到未保存修改 | 该按钮前置检查 `!IsDirty`；`IsDirty==true` 时拒绝并提示先保存或重新读取；操作日志写明已重签会话令牌、旧令牌已失效 |
| R-11 | 游戏自带自动保存 / Steam 云在测试中干扰 | 落盘时机混杂、测试存档同步上云、还原后云回写 | 测试前记录/关闭游戏内自动保存（按决定项 D-C-4）；Steam 离线或暂停云同步；整目录备份还原并校验；报告记录实际设置 |
| R-12 | `SaveGame` 轮转历史会在存档目录生成 `save_<slot>_day*.es3` | 还原清单对不上或旧档残留 | 全目录备份 + `/MIR` 还原 + 逐文件 SHA256 核对文件集合；不在正式槽操作 |
| R-13 | 面板按钮回调抛异常虽被官方兜底，但会造成“点了没反应” | 难以排查 | DebugPanel 每个按钮回调内部 try/catch + `Log.Error` 明确原因；日志包含按钮名 |
| R-14 | F9 无滚动/列宽问题导致按钮看不全 | 实机操作遗漏 | 4 分类 × 190px + 间距 ≈ 788px 宽、588px 高、每列可滚动；如实际分辨率不便，保留搜索框过滤（官方机制）；实机首场景确认可见可点 |
| R-15 | 规则自检按钮显示的是旧 `+3`/`item_*` 口径，与 D-61/真实 ID 修订混淆 | 误以为 D-61 已实现 | 自检只覆盖当前已验收的稳定纯函数，并在日志第一行注明“M1-A rev2 验收口径，不含 D-61/真实 ID 修订”（见决定项 D-C-6） |

---

## 3. M1-C 设计（小D技术建议，待审查）

### 3.1 范围与不做

**做**：F9 面板 M1 化（4 分类、状态/修改/存档/测试按钮）、受控强制重置 `TryForceReset`、必要的 `Main.cs`/`DebugPanel.cs`/`LunStateService.cs` 改动、离线测试扩展（保留原 920 条）、部署、`mod-scan`、独立测试存档实机验证、`tests/test-log.md` 与报告更新、M1 整体验收申请。**可选（须批准）**：`OnHandlingNightlyServicesLate` 探查 / 受控自动保存。

**明确不做**：M2 顾客/对话/日程/剧情；不改 `LunRules.cs` 规则与 D-61、不改真实物品 ID；不改 `LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs` 的既定语义（除非审查发现必要，须先说明）；不改游戏保存流程或游戏文件；不新增绕过 `LunStateService` 的“方便接口”；不改 `manifest.xml` 版本；不启用未经验证的自动保存；不把 M1 标为完成直到 M1-C 验收通过。

### 3.2 F9 面板设计（`DebugPanel.cs` 改造）

- 面板：id **`m1`**，标题 **`Plot Expansion · M1`**，分类 **`状态`、`修改`、`存档`、`测试`**，`searchable` 用默认 `true`。
- 注册顺序：`OnEnable` 先 `EnsureStateService()`，再创建 `DebugPanel(ModId, Log, stateService, testRawWriter)` 并 `Register()`。
- `Register()`：先 `ModHelper.AddDebugPanel(modId, "m1", "Plot Expansion · M1", categories)`；**仅当返回 `true`** 时再逐个 `ModHelper.AddDebugFunction(modId, category, name, callback, tall)`；返回 `false` 时记 warning 并跳过按钮注册（避免回退污染 Special）。启动日志写 “F9 调试面板已注册（Special → Plot Expansion · M1）”。
- `Unregister()`：`ModHelper.RemoveDebugFunctions(modId)`（移除按钮与该模组面板；记移除按钮数）。不调用 `RemoveDebugPanel` 也可，`Remove` 已清理面板；实现时以 `RemoveDebugFunctions` 单入口为准。
- 每个按钮回调统一包一层私有 `Invoke(string name, Action action)`：`try { action(); } catch (Exception ex) { log.Error("F9 按钮「" + name + "」异常（已捕获）：" + ex.Message); }`；若该按钮不是“强制重置/注入坏档”的续击，则先解除这两个危险操作的武装态。
- 所有按钮先获取 `token = service.CurrentToken`；为 `null` 或 `!service.IsActive` 时统一记 “请先进入存档（当前无活动会话令牌）”，不调用后端。

**按钮清单（建议文案与行为）：**

| 分类 | 按钮 | 行为与关键细节 | 依赖接口 | 失败/边界处理 |
|---|---|---|---|---|
| 状态 | 打印模组信息（tall） | 打印 ID/名称/版本/游戏版本/当前面板阶段“M1-C 调试面板（M1-B 状态服务已接入，M1 整体尚未实机验收）” | `Main.Instance.Manifest`、`ModHelper.GetGameVersion()` | 异常捕获记日志 |
| 状态 | 打印当前日期 | 打印 `StoreStation.GetDayCounter()` | 游戏只读接口 | `<=0` 提示“当前没有进行中的存档天数” |
| 状态 | 打印服务状态与完整状态（tall） | 先打印 `IsActive`、`Status`、`IsDirty`、`LoadError`、`RawText` 是否为空与长度、当前 `CurrentToken`、`HasModData` 不由此按钮直接查询（避免面板直连后端；是否有原文由服务 `RawText` 反映）；若 `TryCopyState` 成功，打印全部 §5.1 字段（含嵌套/集合）与派生值：`addictionTier`、`dailyExposureRate`、`E`（`ExpectedExposure`）、`rank`（`CalculateRank`）及是否触发清查阈值；失败（如 BadLocked/NotLoaded）打印拒绝原因与“坏档锁定/状态尚未加载”醒目提示 | 服务属性 + `TryCopyState` + `LunRules` 纯函数 | `TryCopyState` 失败不抛异常，按坏档/未加载显示；原文只打长度不在此按钮展开 |
| 修改 | 好感 +10 / 好感 −10 | `TryMutate` 内 `state.Favor = LunRules.ApplyFavorDelta(state.Favor, ±10)`；日志 旧值→新值 | `TryMutate` | 坏档/未加载/令牌无效时服务拒绝，记录原因；值未变也记录（未变化） |
| 修改 | 成瘾 +1 / 成瘾 −1 | `TryMutate` 内夹取到 0–12（`LunRules.AddictionMin/Max`）并写入 | 同上 | 同上 |
| 修改 | 越界 +0.5 / 越界 −1 | `TryMutate` 内 `state.Exposure = LunRules.AddExposure(state.Exposure, ±…)`（保持 0–30、0.5 步长） | 同上 | 同上 |
| 修改 | 切换白线 / 灰线 | `TryMutate` 内：`Line == white → grey`，否则（含未定线）`→ white`；日志旧线→新线 | 同上 | 同上；不修改成瘾值 |
| 修改 | 推进一个晋升机会 | 先用 `TryCopyState` 只读判断是否存在未 `done` 的机会（1..6 顺序）；无则记“没有可推进的机会”，不调用 `TryMutate`。有则 `TryMutate` 内：若该机会 `locked` → 置 `open`；若 `open` → 调 `LunRules.CompleteOpportunity(state, oppId, day)`（`day = StoreStation.GetDayCounter()`，log 好感 +20 与重算后的 rank）；日志机会编号、旧状态→新状态、`opp.Day`、好感/警衔变化 | `TryCopyState`、`TryMutate`、`LunRules.CompleteOpportunity` | 坏档/未加载拒绝；若 `CompleteOpportunity` 返回 false 记失败（正常不应发生） |
| 存档 | 保存状态（写入当前存档对象内存） | `token = CurrentToken`；`TrySave(token, out err)`；成功日志固定口径：“已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化。若要让改动写入磁盘，请在游戏内执行保存（ESC 菜单保存/保存热键）或结束一天。” | `TrySave` | 失败（令牌/坏档/未加载/写异常）记原因；不得写成“已保存到磁盘/落盘成功/已持久化” |
| 存档 | 从当前存档对象重新读取（不重读磁盘） | 调 `service.OnGameLoadedNormal()`（用当前 `PlayerStore.modData` 重新读，签发新会话令牌、旧令牌失效、未写给游戏保存的脏修改被丢弃）；随后打印结果（状态/令牌/是否有坏档） | `OnGameLoadedNormal` | 无存档对象时服务 warning；坏档时正常进入 BadLocked 并提示 |
| 存档 | 打印存储原文与长度 | 打印 `service.RawText`：null 写 “(null：当前无已加载/已写入原文)”，否则写长度与全文；坏档时注明“以下为坏档锁定保留的原始存储文本” | `RawText` | 不直接调用后端；不修改状态或存储 |
| 存档 | 强制重置本模组数据（连续点击两次确认）（tall） | 见下方“两击确认”说明；第二次在时限内执行：先由服务/面板记录重置前原文（`RawText`，含长度，完整打印；若为 null 注明）；拿 `CurrentToken` 调 `TryForceReset(token, out replacedRaw, out err)`；日志重置前原文、重置后状态（默认值、Loaded、Dirty=false）及“已写入当前存档对象内存，待游戏保存流程落盘”；成功后解除武装 | `TryForceReset`（新增）、`RawText` | 第一次只武装不执行；超时/会话变化/点击其他按钮→解除；令牌无效/Set 异常→失败且原坏档与原文保持；不得解坏档以外的任何状态绕过服务 |
| 测试 | 写一条测试日志 | 保留 M0 行为，输出时间戳 | `ModLog` | — |
| 测试 | 运行规则自检（纯函数，不改状态/不写存储） | 在临时 `new LunState()` 副本上跑少量固定断言（成瘾档边界 0/1/4/5/8/9/12、每日增量 0/1/1.5/2、E 公式与 ≥30 判定、越界 0.5 步长夹取、每日 tick 同日去重/水位推进、好感 0–100 夹取、`CompleteOpportunity` 先置 open 后 +20 与 rank 重算、服务价格与越权表若干），逐条或汇总写 PASS/FAIL 日志；**首行注明“当前规则层为 M1-A rev2 验收口径（旧 +3 / 旧 ID），不含 D-61 与 2026-12-25 购买/检测修订”**；绝不读写服务状态与 `ModHelper` | `LunRules` 纯函数 | 任一条失败只记日志，不改变游戏/模组状态；自检异常捕获 |
| 测试 | 旧会话令牌写入测试（预期被拒绝） | 要求 `!service.IsDirty`（否则拒绝并提示先保存或重新读取）；记录旧令牌 `tokenA = CurrentToken`；调用 `service.OnGameLoadedNormal()`（当前内存 modData 重新读，签发 `tokenB`，`tokenA` 失效）；分别用 `tokenA` 调 `TryMutate`（设置临时改动）与 `TrySave`，期望均返回 `false` 且错误含“会话令牌无效”；用 `TryCopyState(tokenB)` 确认状态未变、`Set` 未发生（原文长度/内容不变）；日志 PASS/FAIL、旧令牌/新令牌、拒绝原因 | `CurrentToken`、`OnGameLoadedNormal`、`TryMutate`、`TrySave`、`TryCopyState` | 若旧令牌被接受 → 记 `【FAIL】` 醒目日志（但仍不绕过服务）；若 `Dirty==true` 拒绝执行并说明原因；`OnGameLoadedNormal` 失败时记录并停止 |
| 测试 | 注入坏档并重新读取（仅测试副本，连续点击两次确认）（tall） | 见下方两击说明；第二次在时限内且服务 active、令牌有效、`Status == Loaded` 时：通过 Main 注入的测试写入委托调用 `ModHelperSaveBackend.Set` 写入固定非法载荷 `{"schema":1,"favor":-1}`（当前内存 modData），随后立即调用 `service.OnGameLoadedNormal()`；检查 `Status == BadLocked` 且 `RawText` 与载荷逐字符相等，日志 `【PASS/FAIL】`、载荷全文、LoadError；若已 `BadLocked`/`NotLoaded` 则拒绝并提示先恢复 | Main 的测试写入委托 + `OnGameLoadedNormal` + 服务属性 | 写入失败/未进入 BadLocked → 记 FAIL 并保留如实现状；绝不写入正式存档槽（日志警告“仅测试副本”）；不影响 `Dirty` 以外的既有状态语义（随后被重读替换） |

**两击确认（强制重置 / 注入坏档共用一套机制，各自独立武装）：**

- 状态字段：`armedAction`（None / ForceReset / InjectBad）、`armedAtUtc`、`armedToken`（`SaveSessionToken` 引用捕获自 `CurrentToken`）、`armedRunId`、`armedSlotId`。
- 第一次点击：若服务无有效令牌或状态不允许，直接提示失败，不武装；否则记录武装并写 warning 级日志（说明后果、仅限测试副本、15 秒内再次点击同一按钮确认、任何其他按钮点击或超时都会取消），**不执行任何写操作**。
- 第二次点击（同一按钮）：检查 (a) `DateTime.UtcNow - armedAtUtc <= 15s`；(b) `service.IsActive && service.IsTokenCurrent(armedToken)`；(c) `service.CurrentToken` 与 `armedToken` 代次/runID 一致（引用 `IsCurrent` 已覆盖）。任一不满足：解除武装并记“确认已失效（超时或会话已变化），本次未执行，请重新连续点击两次”。
- 任何其他 F9 按钮点击 → 先解除所有武装；`OnDisable`/面板重建 → 新建面板实例天然清空。
- 执行前/后都写 `Log` 级操作日志（含时间、slot、runID、操作结果），确保日志可追溯。

### 3.3 服务扩展：受控强制重置 `TryForceReset`（M1-C 唯一建议新增的服务公开方法）

> 目标：满足“坏档后只有二次确认才允许覆盖 + 记录重置前原文”的既定要求，同时不破坏 M1-B 的封装与事务不变量；**不提供任何绕过令牌/状态检查的“测试后用”入口**。

**建议签名：**

```csharp
public bool TryForceReset(SaveSessionToken token, out string replacedRawText, out string error)
```

**契约（实现时必须逐条满足，并补离线测试）：**

| 阶段 | 规则 |
|---|---|
| 入口前置 | 调与 `TrySave` 相同的 `TryPrepareWriteAccess(token, out store, out error)`：`active` 为真 → 取 store（null 拒绝）→ 空 `runID` 过渡刷新 → `guard.TryValidate`（令牌对当前 store/runID 有效）。任一失败返回 `false`，不触碰状态、不写存储 |
| 状态要求 | 仅允许 `Status == Loaded` 或 `Status == BadLocked`；`NotLoaded` 返回 `false`（“状态尚未加载，无法重置”）。**坏档锁定不再永久拒绝：这是唯一被授权覆盖坏档的路径** |
| 生成默认状态 | 用 `LunStateCodec.TrySerialize(new LunState(), out defaultJson, out err)` 得到默认状态 JSON；再用 `LunStateCodec.TryDeserialize(defaultJson, out commit, out err)` 生成**独立提交对象**（`commit != null`）；任一步失败返回 `false`，原状态/原文/锁定保持 |
| 记录原文 | 捕获 `replacedRawText = rawText`（可能为 null）；服务在成功或写前日志中记录“重置前存储原文（长度=N）：<全文>；无原文时注明 `(null)`”；调用方（F9）也会在操作日志中打印同一原文，保证“记录重置前原文与操作日志”不依赖单一调用方 |
| 写前再校验 | 与 `TrySave` 相同：写入前再次读取 `NormalizeRunId(getRunId(store))` 并 `guard.TryValidate(token, store, runIdNow, out why)`；失败返回 `false` |
| 写入 | `backend.Set(ModDataNamespace, StateKey, defaultJson)`；若抛异常：返回 `false`，**状态、`Status`、`RawText`、`LoadError`、`Dirty` 全部不变**（坏档仍锁定、原文仍保留），记 Error |
| 成功后状态 | `state = commit`；`status = Loaded`；`rawText = defaultJson`；`dirty = false`；`loadError = null`；`error = null`；`replacedRawText` 输出原值；日志（Info）明确：“强制重置完成（仅测试档）：重置前原文已记录；已把默认状态 JSON 写入当前存档对象内存 modData（字符数=N），待游戏保存流程落盘（未验证磁盘持久化）”。**不轮换会话令牌、不调用 `guard.BeginSession`**（同一存档会话内继续使用当前令牌；不自动保存、不调用游戏 `SaveGame`） |
| 失败不变量 | 任一失败/异常：当前状态对象与 `Dirty` 不变；坏档锁定与原文保持；`backend.Set` 未被调用或抛异常；不写日志之外任何东西；不抛出异常 |
| 边界 | 非坏档（`Loaded`）带 `Dirty=true` 调 `TryForceReset` 也会把内存状态替换为默认值并把默认 JSON 写入内存 `modData`、`Dirty=false`（调用方须先警告）；本方法不删除键、不写 `null`/空串（否则 `TryDeserialize` 会把空串判坏档）；不影响其他 `modData` 键；不碰 `LunRules` 规则、不改 `schema`（默认 `1`） |

**离线测试（建议第 23 组，编号 S-70 起，具体数量以实现报告为准；原 920 条全部保留）：**

| 编号（建议） | 场景 | 预期 |
|---|---|---|
| S-70 | `Loaded` 且 `Dirty=false` 强制重置 | 返回 `true`；`TryCopyState` 得默认值；`Status=Loaded`；`Dirty=false`；`RawText` 为新默认 JSON；`backend.Set` 恰好 1 次且写入的是可反序列化默认 JSON；`replacedRawText` 为原 `RawText`（可为 null）；令牌仍 `IsTokenCurrent==true` |
| S-71 | `BadLocked` 强制重置 | 返回 `true`；`replacedRawText` 逐字符等于坏原文；`Status` 从 `BadLocked → Loaded`；`LoadError=null`；状态为默认；`RawText=defaultJson`；`Set` 次数 1；再次 `TryCopyState/TryMutate/TrySave` 均可正常工作；日志包含重置前原文与“内存 modData/未验证磁盘持久化”口径 |
| S-72 | 坏档 + `backend.Set` 抛异常 | 返回 `false`；`Status` 仍 `BadLocked`；`RawText` 仍坏原文；`LoadError` 保持；`state` 仍不可读；`Dirty=false`；错误原因含写入异常；无外抛 |
| S-73 | 无效/过期/空令牌、`Shutdown` 后、无 store、`NotLoaded` | 全部返回 `false`，`Set` 0 次，状态/原文/锁定/Dirty 不变；错误原因明确 |
| S-74 | 空 `runID` 过渡（新游戏首存前）强制重置 | 与 `TryPrepareWriteAccess` 一致：若 runID 已生成则刷新后允许；未生成仍可凭原空 runID 令牌执行；`Set` 1 次；令牌状态符合既有规则 |
| S-75 | `Loaded` 且 `Dirty=true` 强制重置 | 返回 `true`；丢弃脏修改并写默认 JSON 到内存；`Dirty=false`；`RawText=defaultJson`；`Set` 1 次（记录该行为为既定语义，不视为失败） |
| S-76 | 换会话后旧令牌强制重置 | 旧令牌被 `TryPrepareWriteAccess` 拒绝，`Set` 0 次；新会话状态不受影响 |
| S-77 | 重置后 `TrySave`/`TryMutate`/`TryCopyState` 正常；再次重置 | 均可工作；第二次重置 `replacedRawText` 为第一次默认 JSON，仍写默认 JSON，`Set` 再 +1，`Dirty=false` |

（实现时会确保服务内“重置前原文”日志即使调用方不同也会打印，测试同时断言日志包含原文关键字与长度。）

### 3.4 `Main.cs` / `DebugPanel.cs` 接线调整

1. `OnEnable` 顺序：`EnsureStateService()` → `new DebugPanel(ModId, Log, stateService, TryWriteRawForTest)` → `Register()` → `SubscribeLifecycleHooks()`。
2. `TryWriteRawForTest(string raw, out string error)`（`Main` 私有方法，仅供 F9“注入坏档”测试按钮）：先检查 `PlayerStore.HasInstance`（否则 `error="当前没有存档对象"` 返回 false），再通过同一个 `ModHelperSaveBackend.Set(LunStateService.ModDataNamespace, LunStateService.StateKey, raw)` 写入；try/catch 返回结果。**只作为测试输入注入，不修改服务内存状态；随后由 F9 调服务 `OnGameLoadedNormal()` 走正式读取/锁定路径。**
3. `OnDisable`：保持 `Shutdown()` → 退订 → 清引用 → `debugPanel.Unregister()` → 记日志；新增的 `DebugPanel` 引用释放后，武装状态自然丢弃。若 M1-C-3 获批，再增加退订夜切钩子。
4. 日志文案更新：`Init`/`OnEnable` 不再写“M1-B…尚待实机验证”，改为“M1-C 调试面板已注册（M1-B 状态服务已接入；本模组不自动保存，除非另行批准）；存档与游戏生命周期由钩子处理”。不得在任何阶段文档未验收前写“M1 完成”。
5. 若后续 M1-C-3 获批：`SubscribeLifecycleHooks` 增加 `ModHook.OnHandlingNightlyServicesLate += HandleNightlyServicesLate`（防重复）；处理器 `try { stateService.OnNightlyServicesLate(); } catch`；服务内或 Main 处按 §3.6 的守卫条件调 `TrySave`；`Unsubscribe` 对应 `-=`。

### 3.5 日志口径（硬性）

| 场景 | 允许的表述 | 禁止的表述 |
|---|---|---|
| `TrySave` 成功 | “已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化” | “已保存到磁盘”“落盘成功”“持久化已验证”“已持久化” |
| `TryForceReset` 成功 | “强制重置完成（仅测试档）……已写入当前存档对象内存 modData，待游戏保存流程落盘（未验证磁盘持久化）” | “已修复磁盘坏档”“覆盖磁盘存档成功” |
| `OnDisable` | “已停用/已退订/未写入存档（OnDisable 不自动保存）” | “已自动保存退出” |
| 坏档 | “坏档锁定：JSON 解析/校验失败，已保留原文并禁止修改/保存” | “已自动跳过/已忽略坏档” |
| 磁盘重载验证 | “退出→重启→重新加载存档槽后状态一致（实机验证）” | 仅凭 F9 的“重新读取”或离线测试写“实机落盘通过” |
| 修改按钮 | 输出 `旧值→新值`（未变化时标注） | 隐藏夹取/未变化事实 |

### 3.6 安全不变量（“不得绕过 LunStateService”的落实）

1. F9 的“修改”“保存”“强制重置”“读取副本”一律经 `LunStateService` 的公开方法，且每次使用当次点击获取的 `CurrentToken`；**不直接读写 `PlayerStore.modData`、不自行新建 `PlayerStore`、不直接调用 `ModHelper.SetModData` 做状态写入**。
2. 唯一直接触碰存储的两处测试设施：
   - “打印存储原文”只读 `service.RawText`（不碰后端）；
   - “注入坏档”只写固定非法测试载荷，经 Main 的私有测试委托 + 同一 `ModHelperSaveBackend`，要求活动会话 + 已加载状态 + 两击确认；写后立刻走正式 `OnGameLoadedNormal()` 只读路径进入坏档锁定，**不提供任何“注入成功后跳过校验”的入口**。
3. 测试专用能力（注入坏档、两击重置）不改变服务公开契约；不新增会放宽 `TryCopyState/TryMutate/TrySave` 条件的分支。
4. 任何按钮在无会话/未加载/坏档时只记日志、不抛异常、不写存储；服务所有拒绝原因透传到日志。
5. 面板注册失败时不注册按钮；`OnDisable` 不写存储。

### 3.7 预计修改文件（仅计划，本轮未改）

| 文件 | 预计改动 |
|---|---|
| `src/PlotExpansion/DebugPanel.cs` | 重写为 M1 面板（新面板 id/title/4 分类/按钮/两击确认/日志）；依赖服务与测试写入委托 |
| `src/PlotExpansion/Main.cs` | 调整创建顺序与接线；新增测试写入委托；更新日志文案；`OnDisable` 保持安全顺序；若 M1-C-3 获批再增钩子订阅/退订 |
| `src/PlotExpansion/LunStateService.cs` | 新增 `TryForceReset`（含原文日志、写前校验、失败不变量） |
| `tests/PlotExpansion.Tests/Program.cs` | 保留 920 条；新增第 23 组 `TryForceReset` 离线测试（S-70 起） |
| `tests/reports/m1-c/`（新） | `report.md`、构建输出、完整测试输出；实机阶段新增日志摘录/截图索引 |
| `tests/test-log.md`、`tests/screenshots/` | 实机验收后记录 M1-C 场景与截图 |
| `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`、`README.md`、`src/PlotExpansion/README.md` 等 | 按批次验收后同步状态；**M1 整体完成只在 M1-C 验收通过后写** |
| 不应改 | `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`manifest.xml`、两个 `.csproj`（无新依赖）、游戏文件、正式存档 |

---

## 4. 分批实施步骤与每批验收标准

> 原则：每批先向创作者汇报/提交，等待 ChatGPT 审查与创作者验收后再进入下一批；不得跨批提前做。实机前必须完成备份/还原预案（§2.7、§5.2）。

### 批次总览

| 批次 | 内容 | 是否部署/启动游戏 | 前置批准 |
|---|---|---|---|
| **M1-C-1** | 代码：F9 M1 面板 + `TryForceReset` + 离线测试 + 构建/测试报告 | 否 | 本方案获批后 |
| **M1-C-2** | 部署到 `Mods\PlotExpansion`、`mod-scan`、独立测试存档实机验证（T-C-01～T-C-21 及可选 T-C-23）、还原与哈希校验、更新 `test-log.md` | 是（仅测试存档） | M1-C-1 通过审查/验收 + 明确授权实机 |
| **M1-C-3**（可选） | `OnHandlingNightlyServicesLate` 专项探查（先日志后可选受控保存）；是否纳入由创作者决定 | 视批准 | 另行批准（决定项 D-C-1） |
| **M1-C-4** | 收尾：文档同步、M1 整体验收申请（仅当上述全部通过） | 否（如需最终复核另计） | M1-C-2（及 M1-C-3 若启用）通过 |

### M1-C-1：F9 面板与受控强制重置（仅代码 + 离线）

**工作内容**：修改 `LunStateService.cs`（新增 `TryForceReset` 及注释）、`DebugPanel.cs`（M1 面板全部按钮与两击确认、日志、异常捕获）、`Main.cs`（创建顺序/测试写入委托/日志/OnDisable 顺序）；保留 `manifest.xml` 与 `.csproj`；更新/新增离线测试；生成 `tests/reports/m1-c/` 的 report、build-mod、build-tests、test-output。
**明确不做**：不订阅日切钩子、不启用自动保存；不部署到游戏；不启动游戏；不改规则层/编解码/守卫语义。
**验收标准（全部满足才通过）**：
1. `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj`：**0 警告 0 错误**；测试工程 `dotnet build -c Release -v:m tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`：**0 警告 0 错误**。
2. 离线测试：**原 920 条全部保留并 PASS**；新增 `TryForceReset` 组全部 PASS（覆盖 §3.3 表 S-70–S-77 场景）；**FAIL 0**；退出码 0。
3. `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`manifest.xml`、`.csproj` 未被修改；业务规则与 D-61/真实 ID 未变。
4. 服务仍无公开 `State` 属性/字段/方法暴露正式状态；新增 `TryForceReset` 的失败不变量、坏档原文保留、写前令牌校验有测试与报告说明；`Shutdown`/事务语义不变。
5. F9 面板注册失败不注册按钮；所有按钮回调 try/catch；日志与 §3.5 口径一致；所有状态写入经服务（无直写 `PlayerStore.modData` 的状态路径）。
6. 报告列出修改的 `.cs`、编译输出、测试输入/实际输出、未验证项（明确“未部署、未实机、未接触存档”）。
7. 提交并推送 GitHub，提供 commit、文件清单、编译与完整测试输出；**停止等待 ChatGPT 审查与创作者验收**。

### M1-C-2：部署、`mod-scan` 与实机核心验收（独立测试存档）

**前置**：M1-C-1 已审查/验收通过；获得创作者对实机操作与授权的确认（决定项 D-C-4/D-C-5）；游戏已关闭；完成 §5.2 的备份与清单。

**工作内容**：按 §5.2 完成备份 → 部署新构建到 `Mods\PlotExpansion`（记录 DLL SHA256；不要覆盖正在运行的游戏）→ 启动游戏 → 仅在新测试存档槽执行 §5.3 的 T-C-01～T-C-21（可选 T-C-23）→ 收集 F8 截图、`Player.log` / `GameLog` 关键摘录、关键文件哈希 → 退出游戏 → 还原整目录并 SHA256 校验一致 → 更新 `tests/test-log.md`（新增 M1-C 条目）、`tests/screenshots/`、`tests/reports/m1-c/` 实机报告。
**验收标准（全部满足才通过）**：
1. 部署成功：`Mods\PlotExpansion\PlotExpansion.dll` = 本次构建产物（SHA256 一致）；`manifest.xml` 仍为 0.1.0 且未改；`dev.txt` 仅本机测试标记，不随发。
2. 装载日志：`Init`、`OnEnable：加载成功，游戏版本=…`、F9 注册 “Plot Expansion · M1”、钩子订阅（仅两钩子）正常；F8 / `Player.log` 无 `[Plot Expansion]` Error / 异常；`mod-scan plot_expansion` 通过、manifest 覆盖检测项。
3. T-C-01～T-C-21 全部达到“预期结果”，且无触发任何“失败判据”（其中 T-C-12 若因游戏内流程限制不适用，需记录原因并由审查确认，不得直接写通过）。
4. 关键实机结论至少覆盖：`OnGameLoadedNormal` 恢复数据、`OnNewGameStarted` 顺序与空 `runID`、F9 保存只写内存（存档文件哈希不变）、经游戏保存后落盘且退出→重启→重载一致、未落盘不持久、两测试档不串档、新游戏不带旧状态、旧令牌拒绝、坏档锁定与所有拒绝路径、强制重置二次确认与原文日志、重置后恢复、`OnDisable` 不写存储。
5. 正式存档未被改动：整目录还原后文件集合/字节数/SHA256 与测试前清单完全一致（`RESTORE_VERIFIED_IDENTICAL`）；测试槽不残留。
6. 每条实机场景在 `test-log.md` 写明环境（游戏版本/日期/是否新档/保存-读档复测）、结果四态之一、证据（截图/日志行）；未通过项如实标“失败”并另开待修，不得写“通过”。
7. 报告提供：改动文件、commit、编译输出、离线测试输出（回归 920+新增）、游戏运行日志摘录、场景结果表、还原校验结果、尚未验证项（如 D-04 多 MOD、夜间自动保存等）。
8. 提交并推送，**停止等待审查/验收**。

### M1-C-3（可选，须另行批准）：`OnHandlingNightlyServicesLate` 探查 / 受控自动保存

**前置**：M1-C-2 通过验收；创作者明确决定是否开展（决定项 D-C-1）。

**工作内容（按批准范围二选一或分两小步）**：
- **3a 只读探查**：仅在 `OnHandlingNightlyServicesLate` 记录日志（当前 `dayCounter`、`HasInstance`、服务 `Status/Dirty/IsLast`…、令牌信息、与随后 `SaveGame` 日志的先后），**不写存储**；实机结束一天 2–3 次并重启验证日志顺序；交报告决定是否进入 3b。
- **3b 受控自动保存**（仅在 3a 结果证明钩子每次正常触发且落盘可靠后）：`Main` 订阅 `OnHandlingNightlyServicesLate`；处理器获取 `CurrentToken`，仅当 `IsActive && Status==Loaded && !IsBadLocked && IsDirty && IsTokenCurrent(token)` 时调用 `TrySave(token, out err)`；否则只记 skip 日志（含原因）；处理器 try/catch 不抛出；`OnDisable` 对应退订；不加入任何 tick/剧情规则。
**验收标准**：
1. 3a：连续多个结束日流程中，每次钩子只触发一次；日志显示钩子时 `dayCounter` 仍为旧一天，`BeginDay` 后 +1，随后出现 `Game Saved in Slot: N`；未出现异常/重入；无存储写入（`RawText`/文件哈希不变）——若任一不符则**不进入 3b**，报告结论维持“只保留 F9 手动保存”。
2. 3b（若做）：仅在 `Dirty` 且安全时发生一次 `TrySave`；结束一天→退出→重启→重载可读回该夜写入值；不脏时不写；坏档/停用/无令牌时跳过并记录；game over 分支行为按实况记录（不宣称落盘）；新增离线测试覆盖守卫条件（如有纯逻辑）；实机结果与报告同步。
3. 未获批准时，M1-C 面板、Main、文档必须保持“未订阅夜切钩子、无自动保存”的表述，不得提前写入自动保存已实现。

### M1-C-4：文档收尾与 M1 整体验收申请

**工作内容**：同步 `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`、`README.md`、`src/PlotExpansion/README.md`、`tests/test-log.md`；汇总 M1-C 报告与所有原始证据；只在验收通过后写 M1 完成。
**验收标准**：
1. 所有状态行一致区分：ChatGPT 代码审查通过 / 创作者验收通过 / 离线测试通过 / **游戏实机验证通过（仅当真实通过）**；代码基线、测试数字、DLL SHA256、部署状态、自动保存是否启用均一致。
2. `tests/test-log.md` 的 M1-C 实机条目完整（环境、结果、证据）；截图与日志索引齐全。
3. 明确列出仍**未验证**事项（如多 MOD 真实隔离 D-04、M2 所有功能、D-61/真实 ID 未进代码等）与残留风险。
4. 只有全部已完成且经创作者正式验收后，才能申请把 M1 标为完成/进入 M2；否则保持“M1-C 进行中/待修复”。

---

## 5. 测试场景清单

### 5.1 离线测试（M1-C-1）

- **回归**：保留原 920 条（原 401 + A 286 + G 102 + S 131）全部 PASS。
- **新增**：第 23 组 `TestServiceForceReset`（建议编号 S-70–S-77，覆盖 §3.3 表全部 8 个场景；最终条数以报告为准）；Fake 后端/服务测试上下文沿用现有 `FakeSaveBackend`/`ServiceContext` 模式，不引入游戏程序集。
- 通过标准：编译 0 警告 0 错误；全部 PASS、FAIL 0；输出逐条 `[PASS]/[FAIL]` 与总计，退出码 0。
- 说明：`DebugPanel` 依赖游戏 `ModHelper`，无法离线实例化；其行为（按钮可见性、日志、两击确认）由编译 + 实机 T-C 场景覆盖，报告如实说明。

### 5.2 实机前置检查与备份/还原步骤（每次实机会话必做）

| 步骤 | 操作 | 通过标准 / 记录 |
|---|---|---|
| P-01 | 确认 `Probably Stolen.exe` 未运行；记录日期、游戏版本（界面/日志复核）、Steam buildid（若可见） | 进程不存在；记录环境 |
| P-02 | 记录当前 `Mods\PlotExpansion\PlotExpansion.dll` SHA256 与大小；确认 `dev.txt` 存在；确认 `1dev.txt` 不存在 | 与构建产物/预期一致 |
| P-03 | 关闭/暂停游戏内自动保存（按决定项 D-C-4）；关闭 Steam 云同步或让 Steam 离线（按决定项） | 记录实际设置 |
| P-04 | 全目录备份 `AppData\LocalLow\Questing Goose Studio\Probably Stolen` 到仓库外 `probe\m1c\backup_<时间戳>\`；生成原目录与备份的 SHA256 清单并比对 | 两份清单一致；备份目录存在且完整 |
| P-05 | 部署本次构建（游戏关闭时复制 DLL 与 `manifest.xml`，或使用 `dotnet build -c Release` 自动安装）；核对部署 DLL SHA256 | 部署副本 = 构建产物；manifest 未变 |
| P-06 | 启动游戏，进入 **New Game** 建立专用测试槽（记下 `saveSlotId` 与 `runID`）；**不加载任何正式存档** | 测试槽编号记录在案（如 `save_16.es3`）；无正式槽被打开 |
| P-07 | 如测试中需要第二测试档：再新建一个 New Game 槽，仅用于换档场景 | 两个测试槽编号均记录 |
| P-08 | 退出游戏 → 关闭进程 → 还原备份目录（`robocopy /MIR`）→ 生成还原后清单并比对原清单 | 文件集合/大小/SHA256 完全一致；无 `save_16` 等残留；记录 `RESTORE_VERIFIED_IDENTICAL` |
| P-09 | 实机报告归档：F8/Player.log/GameLog 摘录、截图、P-02/P-04/P-08 哈希记录 | 写入 `tests/reports/m1-c/` 与 `test-log.md` |

### 5.3 实机场景清单（操作为主；不替代 §5.2 的备份/还原）

> 失败判据列默认都包含：“出现 `[Plot Expansion]` 未捕获异常/Error”即失败；下表只列该场景特有的失败判据。所有场景仅在测试存档槽执行。

| 编号 | 类别 | 操作 | 预期结果 | 失败判据 |
|---|---|---|---|---|
| T-C-01 | 部署/装载 | 完成 P-01～P-06；启动游戏进入主菜单与测试新档；打开 F9；运行 `mod-scan plot_expansion` | 日志有 `Init`、`OnEnable：加载成功，游戏版本=…`、“F9 调试面板已注册（Special → Plot Expansion · M1）”、“已订阅 OnGameLoadedNormal / OnNewGameStarted（不订阅夜切钩子，不启用自动保存）”；F9 主面板 Special 列出现 `Plot Expansion · M1`，点开为 4 列：状态/修改/存档/测试；`mod-scan` 通过、manifest covers；无 `[Plot Expansion]` Error | 任一日志缺失或报错；面板不存在/分类缺失/按钮不可见；`mod-scan` 报未声明能力或失败 |
| T-C-02 | 无会话安全 | 在主菜单或未进档时（若 F9 可打开）点击面板按钮；再进入测试档后重复点“打印服务状态与完整状态” | 无会话时各按钮只记“请先进入存档/当前无活动会话令牌”等提示，无异常、无存储写入、无新建 `PlayerStore` 日志；进档后正常打印 | 无会话点击抛异常、出现 “A new PlayerStore has been created”、或误打错误日志/写存储 |
| T-C-03 | 新游戏生命周期 | 新建测试档进入游戏；立即按“打印服务状态与完整状态”“打印当前日期”；不保存；再保存一次测试值观察 | `OnNewGameStarted` 日志恰好 1 次且 `runID=<empty>`、slot 未分配；`InitialSave` 后首次 F9 调用日志出现“检测到 runID 已生成：已重签会话令牌”；状态=默认值、`Status=Loaded`、`Dirty=false`、`RawText=(null)`、模组键尚未写入；`dayCounter` 合理（如 D1） | `OnNewGameStarted` 未触发或重复多次；`runID` 非空时触发；首次操作无重签/报令牌无效；默认状态或 `RawText` 不符 |
| T-C-04 | 读档（真实回合） | 完成 T-C-08/T-C-09 后退出重启，载入同一测试档；按“打印服务状态与完整状态” | `OnGameLoadedNormal` 日志：有当前 store、`runID` 非空、slot 与测试档一致；读回的状态/派生值与落盘前一致；`Status=Loaded`；`Dirty=false`；`RawText` 非空且为存储 JSON；无“没有存档对象”警告 | 触发时 store 为空/`runID` 为空；读回默认值或数值不符；进入 `BadLocked`；出现警告/错误 |
| T-C-05 | 无模组键存档 | 进入一个从未保存过模组状态的测试档（新档或刚建未保存）；按“打印服务状态与完整状态”“打印存储原文与长度”；不点任何保存，直接退出并重新载入同一测试档，再打印一次 | 两次载入均为 `Status=Loaded`、默认状态、`Dirty=false`、`RawText=(null)`；无“已写入当前存档对象”日志；重载后仍 `RawText=(null)`（若曾自动写回默认 JSON，重载会读到非空原文）；无任何自动写回 | 任一次载入出现非空 `RawText`（说明被写回）、非默认状态或 `BadLocked`；出现自动写入/保存日志；状态不是默认值 |
| T-C-06 | 完整状态/派生值打印 | 依次点修改按钮设：好感 +10、成瘾 +1、越界 +0.5、切换分线、推进机会两次；每次后按“打印服务状态与完整状态” | 日志完整列出 §5.1 字段与派生值：`addictionTier` 随分线/成瘾值正确（白线=0；灰线 1–4→1…）；`dailyExposureRate` 0/1/1.5/2；`E=V+5×rate` 正确；`rank` 随完成机会数变化；含会话代次/runID/slot、`Dirty`、`Status`、原文长度；字段无缺漏 | 缺字段/格式错误/派生值计算错误（含边界 30 判定）；`TryCopyState` 失败但状态应为 Loaded；日志无会话或坏档信息 |
| T-C-07 | 修改按钮与夹取 | 对每个修改按钮在边界值处点击（好感 100 时 +10、成瘾 0 时 −1、越界 0 时 −1、30 时 +0.5、未定线切换、机会依次 locked→open→done）；观察日志与状态 | 修改仅影响内存并置 `Dirty=true`；`RawText` 与存储不因修改而变化；夹取到 0/100、0/12、0/30 且保持 0.5 步长；`locked→open→done` 时 `CompleteOpportunity` 使好感 +20（不受上限）并重算 `rank`、记录完成日；边界未变化时日志标“未变化”；全部机会 done 后按钮提示无可用机会且不把 `Dirty` 置脏 | 越界/非法值写入状态；修改直接写入存储或改动 `RawText`；完成机会未 +20/未重算 rank；坏档时修改被接受；无可用机会却把 `Dirty` 置 true |
| T-C-08 | F9 保存只写内存 | 确保无游戏保存发生；记录 `save_<测试槽>.es3` SHA256；按“保存状态（写入当前存档对象内存）” | 日志含“已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化”并提示需游戏内保存；`Dirty=false`；`RawText` 更新为新 JSON（长度/内容可读）；`save_<测试槽>.es3` 的 SHA256 **不变**；无 “Game Saved in Slot” 日志 | 日志声称已落盘/磁盘保存成功；存档文件哈希发生变化；`Dirty` 仍 true 或 `RawText` 未更新；保存失败无原因 |
| T-C-09 | 真实落盘（保存→退出→重启→重载） | T-C-08 成功后：ESC 菜单点“保存游戏”（或保存热键）→ 等待日志出现 `Game Saved in Slot: N`；退出游戏；重启并载入同一测试槽；“打印服务状态与完整状态” | 日志：`Game Saved in Slot: <测试槽>`；退出前 `OnDisable` 正常（先 Shutdown/退订/Unload 面板，无 Error）；重启后 `OnGameLoadedNormal` 成功；读回状态等于保存前（含派生值），`Dirty=false`，非坏档 | 无 `Game Saved in Slot` 或出现 `Game NOT saved`；重载后数值丢失/变默认/坏档；`OnDisable` 报错或出现异常顺序 |
| T-C-10 | 未落盘不持久（负向） | 在测试槽已有磁盘基线（T-C-09）后：修改若干值并点 F9“保存状态”（只写内存，不触发游戏保存）→ 立刻强杀游戏进程（仅测试槽；任务管理器结束 `Probably Stolen.exe`）→ 重启并载入同一测试槽 | 重载后为**上一次游戏保存**的旧值，不含只在内存/F9 保存的修改；无坏档；验证“F9 保存 ≠ 落盘” | 重载出现未落盘新值（说明发生了隐藏写盘）；出现坏档/数据损坏；强杀影响正式存档（备份还原校验应排除） |
| T-C-11 | 从当前存档对象重新读取 | 在无保存修改后：修改若干值（`Dirty=true`，不点 F9 保存）→ 点“从当前存档对象重新读取（不重读磁盘）” | 日志说明仅从当前存档对象内存重读、不读磁盘；状态回退为内存 modData 中最近一次已保存/已加载内容；`Dirty=false`；会话代次 +1（旧令牌失效，新令牌有效）；页面无异常；磁盘文件哈希不变 | 未保存的脏修改仍保留；未换令牌/旧令牌仍有效；实际未从 modData 正确恢复；磁盘文件被改动 |
| T-C-12 | 无本模组自动保存（日切） | 在内存中修改值但**不点** F9 保存；结束一天（游戏内“结束一天”按钮）等待流程结束与新一天；不点保存；退出重启并重载同一测试槽（重复一次：先 F9 保存再结束一天） | 第一次：结束日过程中游戏自身 `Game Saved in Slot` 只保存内存 modData（不含未 F9 保存的脏修改）；重载后仍为旧保存值，证明本模组未自动保存。第二次：F9 保存后结束一天，重载读到新值（游戏保存落盘覆盖内存 modData）。日志有 `OnEndDayButtonClick` 与保存日志时序 | 第一次重载后出现脏修改（说明本模组在暗中自动保存）；第二次重载丢失已 F9 保存的值；结束一天出现本模组 Error/异常/钩子副作用 |
| T-C-13 | 两测试档切换/防串档 | 建测试槽 A、B；A 写入并保存数值 A（经 F9 + 游戏保存），B 写入并保存不同数值 B；记录 A 的令牌信息；回主菜单读 B；再回主菜单读 A；“打印服务状态与完整状态” | A 显示 A 值、B 显示 B 值；各自 `OnGameLoadedNormal` 触发新会话；A 加载后当前令牌与 B 时不同（代次递增）；切换期间无旧值写入对方（B 不出现 A 值，A 仍为 A 值）；`RawText` 各自正确 | A/B 串值；任一档出现另一档数值；旧令牌仍被接受；写操作落到错误槽；切换时出现异常 |
| T-C-14 | 新游戏覆盖旧会话 | 从已有数值的测试槽 A 返回主菜单 → 新建游戏（测试槽 C）；观察日志并打印状态；不修改任何值；退出后重新载入 A | C：`OnNewGameStarted` 新会话、默认状态、`runID=<empty>`→`InitialSave` 后首次操作重签；不读取 A 的键/状态；不写 A；返回 A 后 A 数值仍在；旧 A 令牌对 C 无效 | C 出现 A 的数值；C 保存时改动 A 文件；`OnNewGameStarted` 未触发/读旧档；A 旧令牌可用于 C |
| T-C-15 | 旧会话令牌写入测试（F9） | 在测试档确保 `Dirty=false`（已保存或刚读取）；点“旧会话令牌写入测试（预期被拒绝）”；再在有 `Dirty=true` 时点击该按钮 | 干净时：日志显示旧令牌 `TryMutate`/`TrySave` 均被拒绝（原因含“会话令牌无效”）；`TryCopyState(新令牌)` 状态未变；`RawText` 不变；无新增存储写入；日志 `【PASS】`；新令牌可用。脏时：按钮拒绝执行并提示先保存/重新读取，不改变状态 | 旧令牌任何一次被接受/写入；状态被测试改动；`Dirty` 情况仍强制执行导致未保存修改丢失；日志无 PASS/FAIL 判定 |
| T-C-16 | 注入坏档并重新读取 | 在测试档 `Status=Loaded` 时：连续点击两次“注入坏档并重新读取（仅测试副本）”；再按“打印服务状态与完整状态”“打印存储原文与长度” | 第一次点击只武装并 warning，无写入/无变化；15 秒内第二次执行：日志载荷 `{"schema":1,"favor":-1}`、重读后 `Status=BadLocked`、`LoadError` 说明 favor 校验失败/坏档锁定、`RawText` 与载荷逐字符相等、`TryCopyState` 被拒并显示坏档锁定；日志 `【PASS】`；明文提示仅测试副本 | 第一次点击即执行；未进入 BadLocked；`RawText` 被改动/不是原载荷；`TryCopyState` 仍能读；无 PASS/FAIL 日志 |
| T-C-17 | 坏档下拒绝所有写操作 | 接 T-C-16（处于 BadLocked）：依次点击所有“修改”按钮、“保存状态”、“从当前存档对象重新读取”、“强制重置第一次点击”（不确认） | 所有修改/保存均被拒并记录“坏档锁定：禁止修改/保存”；`RawText` 仍等于坏档载荷；无存储写入；状态保持 BadLocked；重读仍是 BadLocked（载荷仍在）；未武装/未执行重置；`Dirty=false` | 任一修改或保存被接受/写入；`RawText` 被覆盖；坏档状态被意外清除；第一次点击就触发重置 |
| T-C-18 | 坏档落盘与跨重启 | 接 T-C-16：触发一次游戏保存（ESC 保存，观察 `Game Saved in Slot`）→ 退出重启载入同一测试槽；另做一次：注入坏档后不游戏保存→强杀→重启载入 | 第一种：重载后仍 `BadLocked`，`RawText` 仍为同一坏档载荷（原文保留）；第二种：重载为上一份合法磁盘状态（`Loaded`），不因内存注入而损坏磁盘；两种情况均无异常 | 落盘后坏档原串丢失/被自动补默认；未落盘情况磁盘被改坏；重载报异常/崩溃 |
| T-C-19 | 强制重置二次确认与原文记录 | 在坏档（或 Loaded，按实现允许）状态：点第一次“强制重置本模组数据（连续点击两次确认）”→观察；点另一个按钮再点重置→观察；超时（>15s）后再点→观察；最后在 15 秒内连续点两次 | 第一次：仅武装 + warning（说明后果、仅测试档、上限时间），状态/Status/RawText/Dirty 不变；其他按钮/超时后解除，再次单击只重新武装不执行；连续两次：第二次执行重置，日志完整打印重置前原文（含长度）与操作日志；成功后 `Status=Loaded`、默认状态、`Dirty=false`、`RawText=默认 JSON`、`TryCopyState` 成功、修改/保存恢复可用、当前令牌仍有效；无自动落盘声明 | 单击即执行；超时/点其他按钮仍执行；跨会话武装生效；日志未包含重置前原文；重置后仍 BadLocked/仍无法修改保存/状态非默认；令牌意外失效或报错 |
| T-C-20 | 强制重置的落盘边界 | 在坏档状态按 T-C-19 成功重置后（内存已默认、磁盘仍是坏档）：不触发游戏保存，强杀进程→重启载入同一测试槽；再执行一次重置→ESC 保存→退出重启→重载 | 第一段：重载仍 `BadLocked` 且 `RawText` 为原坏档（证明重置只写内存未落盘）；第二段：游戏保存后重载为 `Status=Loaded`、默认状态、`Dirty=false`，不再坏档 | 第一段重置被持久化（说明未获准写盘）；第二段落盘后仍坏档/数值不是默认；退出或重载异常 |
| T-C-21 | 停用/退出与不自动保存 | 在测试档修改使 `Dirty=true`（不点 F9 保存、不触发游戏保存）→ 正常退出游戏；检查日志；重启载入同一测试槽 | 退出日志顺序：`Shutdown`（令牌失效、内存清空、未写入存档）→ 退订两钩子 → 移除 F9 面板与按钮（共 N 项）；无本模组写存储/自动保存日志；重载为上次磁盘状态；无 Error/异常 | `OnDisable` 出现写入、自动保存或 Error；顺序颠倒；重载出现未保存的脏修改；面板/按钮未卸载残留 |
| T-C-22 | 夜切钩子探查（仅 M1-C-3 获批时） | 若批准：按 M1-C-3 方案执行 3a（仅日志）实机结束一天 2–3 次；如批准 3b 再验证自动保存与重启读回 | 3a：每次夜流程钩子恰好触发一次；日志显示钩子时 `dayCounter` 为旧一天，随后 `BeginDay` 后 +1；随后出现 `Game Saved in Slot: N`；无本模组写入；无异常。3b：仅 `Dirty` 安全时 `TrySave` 一次，重启读回；不脏/坏档/停用/无令牌跳过并记录；game over 分支如实记录不宣称落盘 | 钩子未触发或重复触发；时点与预期不符；3a 出现存储写入；3b 条件外写入/未写入可读回；任何异常；把静态推断写为“已验证” |
| T-C-23 | 多 MOD 真实隔离（可选） | 若环境中有第二测试模组（或临时第二个本地测试 MOD 写自己的 `modId:key`）：两模组各写同名 key/JSON 字段后互查 | 双方数据互不覆盖；清空/枚举只影响各自 `modId:` 前缀；模组存档数据不串 | 任一方覆盖另一方数据；`ClearModData` 误删；若无可配合测试模组，标记“未验证”并保留 D-04 风险，不写通过 |

> 所有实机场景执行完后统一按 P-08/P-09 还原并校验；若某场景失败，记录失败证据、停止后续依赖场景，不修改备份，待审查决定修复；不得把失败项改成通过。

### 5.4 场景与批次对应

| 批次 | 覆盖场景 |
|---|---|
| M1-C-1 | 离线回归 920 + 新增第 23 组（S-70–S-77 建议集）+ 两工程编译 |
| M1-C-2 | T-C-01～T-C-21（+ 可选 T-C-23）+ P-01～P-09 |
| M1-C-3 | T-C-22（仅获批后） |
| M1-C-4 | 文档一致性、test-log、还原最终核对、M1 整体验收申请 |

---

## 6. 需要创作者决定的事项（单独列出；未决定前不实施对应项）

> 以下均为小D建议，不构成已确认决定；请逐项裁定后我们再按裁定实施。

| 编号 | 需要决定的问题 | 选项 | 小D建议 | 影响 |
|---|---|---|---|---|
| **D-C-1** | `OnHandlingNightlyServicesLate` 自动保存是否纳入 M1-C？如何纳入？ | A. 本阶段完全不纳入，M1 只做 F9 手动保存；B. M1-C-3 先做**只读日志探查**，再决定是否做受控保存；C. 直接在 M1-C-1 实现受控自动保存并在 M1-C-2 实机验证 | **A 或 B**（先不做自动保存；建议 B：先拿日志证据再决定，3b 必须另行批准） | 直接决定 M1-C-1 是否改 Main 钩子、是否增加 T-C-22；若选 C，风险最高（静态时点尚未实测，且有 game over 不落盘分支） |
| **D-C-2** | 强制重置的存储语义与适用范围 | A. 把**默认状态 JSON** 写入 `modData`（覆盖原值）；B. 删除 `plot_expansion_lun:lun_state_v1` 键（默认状态仅内存、读档即默认）；同时：是否允许在 `Loaded`（非坏档）时也可强制重置，还是仅 `BadLocked` 时允许 | **A + 两态均可**（A 不扩展 `ISaveBackend`、避免删键依赖；`Loaded` 时也允许便于测试脚本，但须二次确认）；若希望更保守可仅 `BadLocked` | 决定 `TryForceReset` 契约与离线/实机测试预期（T-C-19/T-C-20）；删除键需要新增后端 API，影响范围更大 |
| **D-C-3** | 强制重置 / 注入坏档的确认交互 | A. 同一按钮 15 秒内**连续点击两次**（中间点其他按钮或超时即失效）；B. 两个独立按钮（“重置-准备”+“确认重置”）；C. 其他时长/方式 | **A**（F9 无弹窗/输入框；A 不增加分类按钮数，且日志可明确记录武装/取消；15 秒可改 10–20 秒） | 决定面板按钮数量、武装实现与 T-C-19 步骤；两击窗口过短/过长影响操作 |
| **D-C-4** | 实机测试期间游戏内自动保存与 Steam 云如何处置？ | A. 测前把游戏内自动保存关掉，并让 Steam 离线/暂停该游戏云同步；B. 保留自动保存并接受额外写盘，仅靠整目录备份还原；C. 仅关闭自动保存但保持 Steam 在线 | **A**（最干净：可明确区分 F9 保存/游戏保存导致的文件变化；避免测试槽同步上云） | 影响 T-C-08/T-C-10/T-C-12 的文件哈希断言与还原可靠性；需要创作者操作或授权 |
| **D-C-5** | 实机验证的操作人、授权范围与记录方式 | A. 由创作者按清单在游戏内操作并反馈文字/截图，小D只做静态与报告；B. 明确授权小D（在备份完成后）操作本地启动/退出游戏、在测试槽按键、必要时强杀测试档进程；C. 其他分工 | **B**（若你能授权我在备份验证后操作本地游戏；否则按 A 由你操作、我给逐步清单）；同时请明确是否允许强杀测试进程模拟崩溃 | 影响 M1-C-2 能否实际执行以及 T-C-10/T-C-20 的“未落盘”验证方法；在任何授权前我不会启动游戏 |
| **D-C-6** | F9 “规则自检”展示哪套规则口径？ | A. 只验证当前代码已验收的稳定规则（M1-A rev2 旧 +3/旧 ID 口径），并在日志明确标注不含 D-61/真实 ID 修订；B. 先另开 `M1-A rev3` 修订 D-61/T-14 再让自检覆盖新规则；C. 不做规则自检按钮 | **A**（M1-C 不改规则层；让 F9 自检与当前代码一致，避免误以为 D-61 已实现）；若你计划马上做 M1-A rev3，可选 B 但会扩大 M1-C 范围 | 决定 F9 测试分类按钮与日志口径；选 B 会把规则修订带入 M1-C，需另立批次与测试 |
| **D-C-7** | “注入坏档”测试载荷与按钮保留范围 | A. 固定非法值载荷 `{"schema":1,"favor":-1}` 一个按钮（校验失败路径）+ 两击确认；B. 同时提供语法坏 JSON（如截断）与未知字段两个按钮；C. 不提供按钮，改由外部改档测试 | **A**（覆盖“严格校验失败即锁定、保留原文”；语法/重复键/未知字段等已由离线 A 组覆盖；面板入口越少风险越小）；如担心真实语法错误路径，可选 B | 决定测试分类按钮数、T-C-16 载荷与是否需额外场景；C 会让实机坏档测试依赖外部工具 |
| **D-C-8** | 版本与收尾口径 | A. `manifest.xml` 保持 `0.1.0`，M1-C 完成后是否升级 `ModVersion`（如 `0.1.0` 不动，M1 整体验收后再议）；B. M1-C 部署后立即改版本号 | **A**（保持 0.1.0；版本号变更可能影响模组列表/信任记录，且非 M1-C 目标） | 决定是否改 `manifest.xml`（当前计划不改）与模组列表中的版本显示 |

（另有已由既有规则确定、不需要重新决定的事项：使用独立测试存档并备份/还原/SHA256；不改原版游戏文件；不污染正式存档；不绕过服务；M2 禁止提前开发；不改 D-61/规则与真实 ID；`OnDisable` 不写档；坏档必须保留原文并禁止自动覆盖。）

---

## 7. 实施后仍需保留的限制与未覆盖范围

1. **D-61 每周成瘾上限 +2、2026-12-25 购买/检测/低药效/毒性规则、真实物品 ID（`item_*` → 裸 ID）仍未进入代码**；M1-C 不改 `LunRules.cs`，F9 自检与修改按钮均按现有规则口径。属后续规则修订 / M4。
2. **M2 及以后（顾客、对话、日程、服务流程、剧情、屠夫线）未开始，禁止提前开发**。
3. **多 MOD 真实隔离（D-04）** 若无可配合的第二测试 MOD，仍为未验证风险；`ModHelper` 仅按 `modId + ":"` 前缀做命名约定隔离。
4. **实机未覆盖范围**：严格来说 M1-C 的实机只验证 M1 存档/服务/面板相关路径；游戏内各种非测试存档（如已有旧版本存档、Steam 云回写冲突）只按测试副本范围验证。
5. **F9 面板为开发/测试工具**，不应作为玩家功能交付；`dev.txt` 不随模组分发；面板按钮不提供撤销，仅测试存档用。
6. **M1-C-2 若 T-C-12 因游戏流程限制无法执行**（例如新档无法立刻结束一天、或自动保存无法关闭），须如实记录并由审查确认替代证据，不得写“通过”。
7. 任何 `TrySave`/`TryForceReset` 成功都只代表内存 `modData` 写入；磁盘持久化仍需真实 `SaveGame()` + 重载验证（本方案已把它列为独立场景）。

---

## 8. 取证来源与参考资料（只读）

| 来源 | 读取/取证方式 | 用于本方案的事实 |
|---|---|---|
| 仓库 `src/PlotExpansion/Main.cs`、`DebugPanel.cs`、`LunStateService.cs`、`Core/*.cs`、两个 `.csproj`、`manifest.xml` | 直接阅读（只读） | 当前接线、服务 API、M0 面板、离线测试基线 |
| 仓库 `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-b-pre-implementation-review.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`tests/test-log.md` | 直接阅读（只读） | M1 范围、既定约定、已验收状态与待验证项 |
| `Assembly-CSharp.dll` 的 `ModHelper`、`CustomUIDebugPanel`、`DevTools` | 只读反编译（ilspycmd） | F9 API 签名、分类/面板/按钮/异常/卸载/启用条件 |
| `Assembly-CSharp.dll` 的 `ModHook`、`PlayerStore`、`StoreStation`、`SaveFiles`、`AutosaveHelper`、`EndOfDayUIManager`、`EscapeUIManager`、`EmporiumEntry`、`NewGameData` | 只读反编译 + IL 调用者扫描 | 生命周期顺序、存档/手动保存/自动保存路径、`EndNight`/`OnHandlingNightlyServicesLate` 时点、`SaveFiles` 路径 |
| 游戏根目录 `dev.txt`、`Mods\PlotExpansion\PlotExpansion.dll`；存档目录列表 | 只读检查/哈希 | 开发工具启用状态、部署 DLL 哈希、备份目录范围 |
| 工作区 `.workbuddy/tmp` 下的只读取证脚本与反编译临时文件 | 本轮创建，不纳入仓库 | 仅作调查辅助，不提交 |

**声明**：本轮没有编译、运行测试、修改 `.cs`/`.csproj`/`manifest.xml`、修改游戏目录或存档目录内容，也没有启动游戏；只新增了本方案文档及后续的文档同步/提交。

---

## 9. 文档状态与后续

- 本文档为 M1-C **实施前草案**，待 ChatGPT 审查与创作者批准；其中所有实现细节、按钮文案、分批与测试均为小D技术建议，不构成创作者已确认决定。
- 在获得批准之前：不开始 M1-C 编码、不部署、不启动游戏、不接触存档。
- 获批后按 §4 的 M1-C-1 起步（仅代码与离线测试），并在开始前再向创作者汇报一次准备步骤。
