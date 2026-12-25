# M1-B 实施前技术核查与详细实施方案（修订版 · 待审查）

> 修订日期：2026-12-25（第四轮修订，按创作者/ChatGPT 对 `6f84724` 的审查意见：仅更新基线并澄清 `TrySave` 持久化语义，不重写方案；第三轮 R1–R3 内容已通过审查，未改动）
> 仓库基线：`main` @ `6f8472473281e41160dd9ff7b78888ecbc697775`（第四轮文档修订前基线；M1-B 方案 rev3 第三轮定点修订在此提交）；代码基线仍为 `0b6ad2c`（M1-A rev2）
> 状态：**仅技术调查、方案修订与文档同步；M1-B 未获编码批准、尚未开始；本文所有实现方案/校验边界/接口命名/分批建议均为小D的技术建议，不构成创作者已确认剧情/数值规则。**
> 本轮未修改任何 `.cs`、测试程序、工程配置或 `manifest.xml`；未编译、未运行测试、未部署、未启动游戏、未接触存档。

---

## 0. 基线与环境核查

- 分支：`main`；HEAD：`6f84724`（`docs(M1-B): third-round point revisions (delta 0-3, strict JSON guarantees, reduction id dedupe)`；第三轮 R1–R3 已通过审查）；与 `origin/main` 一致；工作区仅剩 3 份未跟踪的中文设定/规格工作副本（按既有约定不入库），无未提交的已跟踪改动。
- 环境：.NET SDK `10.0.405`；`src/PlotExpansion/local.props` 存在（`GameDir` 指向本机游戏目录，不入库）。
- 游戏内已部署 DLL 仍为 M0 版（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`）；`Managed` 目录内 `Newtonsoft.Json.dll` 为程序集 `Newtonsoft.Json` 版本 `13.0.0.0`（691,712 字节）。
- 已按当前 GitHub `main` 重新读取：`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`、`docs/plans/m1-b-pre-implementation-review.md`、`docs/specs/len-v0.1-implementation-spec.md`、`docs/systems/variables.md`、`docs/decisions/decisions.md`；当前 `LunState.cs`、`LunRules.cs`、`Main.cs`、`DebugPanel.cs`、两个 `.csproj`、`Program.cs`（结构与既有 10 组测试）。
- 本轮第三轮新增只读取证：`Newtonsoft.Json.dll`（13.0.0.0）元数据中的 `JsonLoadSettings`（`_duplicatePropertyNameHandling` 字段及 `DuplicatePropertyNameHandling` 属性）、`DuplicatePropertyNameHandling` 枚举（`Replace`/`Ignore`/`Error`）、`CommentHandling` 枚举（**仅 `Ignore`/`Load`，无 Error**）、`JsonToken.Comment`（枚举值 5）、`JsonTextReader` 的 `ParseObject` / `ParsePostValue` 方法体及异常字符串；以及 13.0.1 公开源码（`JamesNK/Newtonsoft.Json`，与 13.0.0.0 程序集对应同一 13.0.x 行为线，仅作行为参考，最终以离线测试实测为准）。

---

## 1. Q1–Q7 审查结论与落实方式

| 编号 | 审查结论 | 本方案落实 |
|---|---|---|
| Q1 未知字段 | 创作者原则确认：**fail-closed**；未知字段拒绝读取；未知 schema 拒绝读取；不得静默忽略；未来升级必须显式迁移；读取失败保留原文、禁止自动覆盖 | 见 §4.1：根对象白名单 + 嵌套对象白名单逐层校验；未知 JSON 字段一律失败；`schema != 1` 失败；不依赖 Newtonsoft 的宽松设置 |
| Q2 校验边界 | 重新制作完整字段表，按 A（正式规格明确）/ B（可由已确认规则推导）/ C（依据不足、保守或待定）分类；不得擅自增加上限/跨字段约束；`pendingAddictionDelta` 不得限 2；`contrabandTotal` 不得设上限；`weekday`/`visit.kind`/`visit.phase` 先核实 | 见 §4.2–§4.4（逐字段表与依据）；**`pendingAddictionDelta` 经第三轮审查修订为 `0–3`（B：三源各 +1；不限 2、不允许 99）**；`contrabandTotal` 只判 `≥0` 无上限；`visit.phase` 证据为 `buy`/`nearness`（U-05）；`visit.kind` 为开放集合；`pendingReport.weekday` 仅校验整数（C） |
| Q3 字段映射 | 采纳 `[JsonProperty]` 显式指定 JSON 字段名；核实覆盖、重命名风险、防遗漏、依赖影响 | 见 §5.1：全部属性加 `[JsonProperty("camelCase")]`；字段名冻结规则；全字段键集合往返测试；`LunState.cs` 引入 Newtonsoft.Json 依赖说明 |
| Q4 过时注释 | 允许 M1-B-1 修改 `LunState.cs` 时顺便修正旧 +3 与 `item_*` 前缀注释；只改注释，不改 `LunRules.cs` 旧逻辑、不提前实现 D-61 | 见 §7：仅在 `LunState.cs` 两处注释文字；不动常量/逻辑/`LunRules.cs` |
| Q5 服务分层 | 采纳纯逻辑服务 + 存档适配器 + `FakeSaveBackend` | 见 §5.3：`ISaveBackend` 接口、`ModHelperSaveBackend`（Main 内）、`LunStateService` 职责/依赖/调用顺序/错误处理；`FakeSaveBackend` 仅在测试工程 |
| Q6 会话防串档与事务式修改 | 采纳代次 + `runID` + `PlayerStore` 引用令牌；提供 `IsTokenCurrent`；预留事务式 `TryMutate` | 见 §5.2/§5.3：`TryMutate(token, mutate, out error)` 先克隆→副本修改→完整校验→成功才替换；`TrySave(token, out error)` 同样要求传入捕获的令牌；旧回调令牌必然被拒 |
| Q7 测试工程引用 | 接受测试工程引用本机 `Managed` 的 `Newtonsoft.Json.dll`；不入库、只复制到测试 bin、用 `GameDir` 定位、MOD 工程 `Private=false`、缺失时明确报错 | 见 §5.5：csproj 拟改片段（本轮不改工程）；`.gitignore` 已含 `tests/**/bin/`、`tests/**/obj/` |

### 1.1 第三轮审查（`4f2a344`）三项修订落实

审查结论：整体方案方向认可；本轮**只做三项定点修订**，其余不重写。

| 修订项 | 审查意见 | 本文落实位置 |
|---|---|---|
| R1 `pendingAddictionDelta` 范围 | 三独立来源（购买/上缴/越权）各最多 +1 → 单次来访临时记录最多 3；不得限 2，也不得允许 99；D-61 只约束每周最终实际并入成瘾度 ≤+2；即使第三源发生时周额度已满，仍为有效增加（增加优先于减少）。改为 **0–3，B 类** | §4.2 表；§6 A-14、A-20 |
| R2 JSON 严格解析保证 | 逐项说明重复键、注释、尾随逗号、根对象后多余内容在 `Newtonsoft.Json 13.0.0.0` 下的实际拒绝机制，并各留独立离线测试 | §4.1.1（新增）；§6 A-09a–A-09e |
| R3 `reductionItemIds` 去重 | 依 D-52/D-55“同次来访同一物品 ID 最多计一次”，重复 ID 直接拒绝、不自动去重、原文保留并坏档锁定；由 C 待定改为 **B 类** | §4.4 表；§6 A-17；§8 待定项移除该项 |
| 其余审查确认 | `pendingReport.weekday` 保持仅整数待定；`visit.kind` 保持开放字符串；`visit.phase` 保持 U-05 的 `""/buy/nearness`；`patrolOpp7` 接受仅 `"disabled"`；不新增 JSON `modId`，沿用 `plot_expansion_lun` + `lun_state_v1`；保留 `OnGameLoadedNormal` 与 M1-C 实机验证门禁；不改剧情规则/数值/代码 | §4.2/§4.4/§2.4/§3.2 保持；§8 更新 |

---

## 2. 新增技术核查：MOD 之间的存档数据隔离

### 2.1 概念区分（不得混为一谈）

| 概念 | 本项目中是什么 | 作用域 / 冲突域 |
|---|---|---|
| C# 属性名 | `LunState.LowPotencyFeedbackPending` 等（PascalCase） | 仅 C# 代码内部；不直接决定 JSON |
| JSON 字段名 | `lowPotencyFeedbackPending` 等（camelCase，`[JsonProperty]` 指定） | 单个 JSON 对象内部；不同 MOD 的 JSON 字符串互相独立 |
| JSON 内部 `schema` 字段 | 我们的 JSON 字符串里的 `"schema": 1` | 仅在我们自己 `lun_state_v1` 这个字符串值内部生效，不会与其他 MOD 的 `schema` 相遇 |
| 游戏 `modData` 存储键名 | `ModHelper.SetModData(modId, key, value)` 实际写入字典键 `modId + ":" + key`；计划为 `plot_expansion_lun:lun_state_v1` | 一局 `PlayerStore.modData` 字典内的键名前缀 |
| MOD 唯一身份标识 | 游戏清单 `manifest.xml` 的 `<ID>plot_expansion</ID>`；`ModHelper` 的 `modId` 参数是调用方传入的字符串 | 加载器身份与 `ModHelper` 参数不是同一层校验 |
| C# 命名空间 / 程序集 | `PlotExpansion` / `PlotExpansion.dll`，另含 `PlotExpansion.Core` 命名空间 | .NET 编译期；与存档键无关 |

### 2.2 反汇编证据

| 证据 | IL 行为 | 结论 |
|---|---|---|
| `ModHelper.ModDataKey(modId, key)` | `return modId + ":" + key;` | 存储键由调用方传入的 `modId` 和 `key` 拼成，前缀即命名空间隔离层 |
| `ModHelper.SetModData(modId, key, value)` | `ModDataStore(true)`；null 直接返回；写 `store[ModDataKey(modId,key)] = value ?? ""` | 只有一个共享字典 `PlayerStore.modData`（`Dictionary<string,string>`），没有按 MOD 分开的字典 |
| `ModHelper.GetModData(modId, key, fallback)` / `HasModData` / `RemoveModData` | 都用 `ModDataKey(modId,key)` 访问同一个 `PlayerStore.ModData()` 字典 | 读写按 `modId + ":"` 前缀隔离 |
| `ModHelper.GetModDataKeys(modId)` | 取字典所有键，用 `key.StartsWith(modId + ":")` 过滤后返回 | 官方也按前缀枚举某 MOD 的键 |
| `ModHelper.ClearModData(modId)` | 取所有键，删除 `StartsWith(modId + ":")` 的项 | 清理只影响同一前缀；不会清别的 MOD |
| `ModHelper.GetModDataFolder(modId)` | `Path.Combine(Application.persistentDataPath, "ModData", SafeFolderName(modId))`（并创建目录） | 另有**按 MOD 分文件夹**的文件存储 API（`ModDataFile*` 系列）；这是文件级隔离，与按局存档的 `modData` 字典是两套机制。本 MOD 的伦警官状态按规格走 `SetModData`（随存档槽走），不使用文件目录 |
| `SetModData/GetModData/HasModData/RemoveModData` 方法体 | 均未校验 `modId` 是否属于当前调用模组；无调用方身份检查 | 隔离是**命名约定**，不是访问控制；任意 MOD 代码可主动传入别人的 `modId` 读写。MOD 都是本机可信代码，这不构成防御边界 |

### 2.3 回答核查问题

1. 游戏是否为每个 MOD 提供独立 `modData` 存储区域？——**否**。一局一个 `PlayerStore.modData` 共享字典；但所有官方接口都以 `modId + ":"` 前缀做逻辑隔离。
2. 是所有 MOD 共用同一个字典吗？——**是**（`PlayerStore.modData`）。
3. 通过什么方式取得自己的存档数据？——调用 `ModHelper.GetModData(modId, key, fallback)`，传自己的 `modId` 与 `key`。
4. 访问时是否需要提供 MOD ID、键名？——**需要**：`modId` 为第一参数，`key` 为第二参数；底层拼成 `modId:key`。
5. 两个 MOD 使用相同 JSON 字段名 `schema` 是否覆盖？——**不会**。各自 JSON 是不同键值字符串；`schema` 只在各自字符串内部。
6. 两个 MOD 使用相同存档键名是否可能覆盖？——若 `modId` 不同，键分别是 `A:key` 与 `B:key`，**不会**；只有两者使用**相同 `modId` 字符串**（或恶意传入对方 `modId`）才会落在同一键。理论拼接碰撞：`modId1 + ":" + key1 == modId2 + ":" + key2`，需要一方 `modId`/`key` 含冒号等特殊构造，正常 MOD ID 不会如此，但 `SetModData` 本身不校验参数格式。
7. 游戏是否按 MOD 身份自动隔离？——**按调用方传入的 `modId` 字符串做前缀隔离**，不是按加载器身份强制鉴权。
8. 计划键名是否足够独特？——`plot_expansion_lun` 作为 `modId` 参数 + `lun_state_v1` 实际键 `plot_expansion_lun:lun_state_v1`；该命名空间是规格 §5.1 明文规定（规格第 200 行），且与我们的 manifest ID `plot_expansion` 有区分，足够独特。小D建议保持规格原值不改；若未来要绑定 manifest ID，应走规格修订。
9. 若没有隔离机制，如何设计命名空间？——实际官方**有前缀隔离**；无需额外设计。仍建议：所有读写只通过同一个 `ModHelperSaveBackend`，把命名空间/键名收敛为常量，避免散落硬编码；不直接碰 `PlayerStore.modData` 字典。

### 2.4 是否需要新增 JSON 字段 `modId`

**小D建议：不新增，也不应在本阶段修改 §5.1 的 27 字段结构。** 依据：
- 两个 MOD 即使都在 JSON 内部用 `schema`，其 JSON 字符串也在不同 `modData` 键下；`modId` 字段对隔离没有增益，属于冗余。
- 新增字段会改变正式规格 §5.1 / 编解码白名单与既有“缺字段默认”的约定，收益不足。
- 仅当游戏没有前缀隔离时才有必要；现已由 `ModDataKey = modId + ":" + key` 证明存在。
- 结论：**不新增 JSON `modId` 字段**（审查已接受；沿用正式规格的 `plot_expansion_lun` + `lun_state_v1`）。

### 2.5 离线模拟测试（D 组）

离线测试无法加载 `Assembly-CSharp.dll` 运行真实 `ModHelper`，但可以让 `FakeSaveBackend` 完全复刻 `modId + ":" + key` 拼接，测试：
- MOD A 与 MOD B 各存一份含 `"schema":1` 的状态 JSON 到自己的命名空间/键 → 两串互不覆盖、读回各自内容。
- MOD A 与 MOD B 使用相同 key 名但不同 namespace → 两个不同字典项。
- 我们的 `LunState` 与另一 MOD 同名字段（例如另一份 JSON 也含 `schema`、`visit` 等）各自解析互不影响。
- 说明：这是对反汇编行为的模拟，不等于真实 ModHelper 运行验证；真实隔离需 M1-C 或独立测试 MOD 验证（列为待验证）。

---

## 3. 读档生命周期与存档安全核查（含 ES3 发现）

### 3.1 关键发现：游戏用 ES3 整体保存/恢复 `PlayerStore`

| 位置 | 反汇编事实 |
|---|---|
| `PlayerStore.WriteSlotFile` | `SaveFiles.Slot(saveSlotId)` → `ES3.Create(path, null)`（`ES3Writer.Create`）→ `writer.Save("playerStore", this)`、`writer.Save("storeStation", StoreStation.Instance)` → `writer.Save()` + `Dispose()` |
| `PlayerStore.InitialSave` | 分配 `saveSlotId = SaveFiles.NextFreeSlotId()`；`runID = Guid.NewGuid().ToString()`；写 `runNumber`/索引；随后 `PlayerStore.SaveGame()`（内部最终 `WriteSlotFile`） |
| `PlayerStore.SaveGame` | 先 `FireOnGameSaving`，再收集各保存项与 `EncodeSaveItem` 字符串；结尾 `WriteSlotFile`、`AutosaveHelper.OnGameSaved`、`FireOnGameSaved` |
| `PlayerStore.LoadGame` 内 `<LoadGame>b__0` lambda | `ES3.LoadInto("playerStore", path, this)`（`MemberRef ES3.LoadInto`，目标实例为 `PlayerStore` 本身） |
| `<LoadGame>b__1` | `ES3.LoadInto("storeStation", path, StoreStation.Instance)` |
| `PlayerStore` 字段元数据 | `modData`、`runID`、`saveSlotId` 均为 **public 实例字段**，`fdNotSerialized = false`（均无 `[NonSerialized]`）；`modData` 为 `Dictionary<string,string>` |

因此 `modData` 不是单独读写的，它作为 `PlayerStore` 的 public 字段随 `playerStore` 键由 ES3 一起保存与 `LoadInto` 恢复；`runID`、`saveSlotId` 同理。

### 3.2 `PlayerStore.LoadGame` 调用顺序（IL 偏移）

1. `002A` `SaveFiles.ResolveLoadFile`；`0041` Slot；`0056` `ES3.FileExists`（缺失则清索引并返回）
2. `0083` **`ModHook.FireOnGameLoadedInit`** —— **此时 ES3 数据尚未读取，`modData`/`runID`/`saveSlotId` 尚未恢复**
3. `0094` `SaveFiles.WithIORetry(...)` → 第一个 lambda：`ES3.LoadInto("playerStore", path, this)`；`00A5` 第二个 `WithIORetry` → `ES3.LoadInto("storeStation", ...)`
4. `00AA–0113` 自定义难度、`HealIntroducedAfterLoad`、`NetworkUpgrade.AddMissingAfterLoad`、`StoreReputation.AddMissingPerksAfterLoad`、`Difficulty.ResolveId`、`FireOnDifficultyApplied`
5. `0118–0123` 从 `NewGameData` 取 `saveSlot`
6. `0128` **`ModHook.FireOnGameLoadedEarly`**
7. `0138` `SaveFiles.IndexLoad`、`totalPlayTimeSeconds` 等读取；`0190/01A6/01BC/01D2/0210` `PlayerStore.GuardedLoadStep`（`power`、`store poster`、`store decorations`、`shotgun`、PC 等相关步骤）
8. `0215` **`ModHook.FireOnGameLoadedNormal`**
9. `021A–059x` `DecodeSavedInventory`（多组背包）等
10. `061F` `AutosaveHelper.OnGameLoaded`
11. `0624` **`ModHook.FireOnGameLoadedLate`**

结论（基于 IL，非实机）：`OnGameLoadedInit` 触发过早（数据未恢复，**不可用于读 modData**）；`OnGameLoadedEarly` 在 ES3 恢复之后、其余加载步骤之前；`OnGameLoadedNormal` 在核心 `PlayerStore`（含 `modData`、`runID`、`saveSlotId`）恢复之后、库存解码之前；`OnGameLoadedLate` 最晚。**M1-B 采用 `OnGameLoadedNormal` 读取，`OnGameLoadedLate` 仅作为 M1-C 若发现异常时的备选（不双订阅）。**

仍存的不确定性（标记）：ES3 的全局序列化设置（Easy Save 3 默认序列化 public 字段/属性）未逐项反编译确认；`modData` 等确实为 public 且未标 `[NonSerialized]`，故按默认行为应随 `playerStore` 恢复。该点仍需 **M1-C 实机日志核实**（在 `OnGameLoadedNormal` 打印 `runID` 非空与 `HasModData/GetModData` 结果），不得写成已实机验证。

### 3.3 新游戏流程（IL 偏移）

`EmporiumEntry.Start`：
- `0C67` `PlayerStore.Instance` → `0C6C` `StartNewGame()`（`.ctor` 刚创建的新实例：`runID=""`、`saveSlotId` 默认 0、`modData` 为空字典）
- `0C71` `StartingPerkContent.HandleNewGamePerkBeforeItems`
- `0C77` `EmporiumEntry.AddStartingItem` → `NewGameData.HandleInitialItem` → `GivePerkStartingItems` → `+0x00C2` **`FireOnNewGameStarted`**
- `0C86` `StartingPerkContent.HandleNewGamePerk`
- `0C8B` `PlayerStore.Instance` → `0C90` `InitialSave()`（此处才生成 `runID` GUID、分配 `saveSlotId` 并 `SaveGame`）

结论：`OnNewGameStarted` 触发时 `runID` 仍为 `""`、`saveSlotId` 尚未分配、`modData` 为空。方案用“空 runID 令牌 + 首次保存前刷新令牌”处理（§5.2）。

### 3.4 钩子安全性与“不得用 `HasModData == false` 判新档”

- 所有 `Fire*` 经 `ModHook.SafeInvoke` 逐处理器 `try/catch`，异常记 `ModHook.LogHandlerError`；不会因单个处理器异常中断游戏读档。但本模组处理器仍各自 try/catch，不抛异常。
- **禁止错误流程**：`OnGameLoadedNormal` 时若 `HasModData == false`，只表示“本局没有本模组的键”（旧档未装模组 / 新开档 / 被移除），**不等于“这是新游戏”**。方案把它当作“当前局使用默认状态（仅内存）”，**不写回、不自动保存**；只有 `OnNewGameStarted` 才明确进入新游戏重置流程（它本身不需要读旧键，也不会写）。
- M1-B 不订阅 `OnHandlingNightlyServicesLate`，不启用任何自动保存；只有显式 `TrySave(token, ...)` 才写。自动保存是否/何时启用留到 M1-C 验证日切与保存时机后由创作者决定；若日切不可靠则保持手动保存。
- `OnDisable` 只做退订与 `Shutdown`（令牌失效、清内存），不写档。
- 重复生命周期：每次 `OnGameLoadedNormal`/`OnNewGameStarted` 都 `BeginSession`（代次 +1、旧令牌全部失效）并重置/重读；不会重复初始化叠加状态。
- 延迟旧回调：执行 `TryMutate`/`TrySave` 时必须传入捕获时令牌，服务内部先验令牌，再操作；换档/新游戏/停用后必然拒绝。
- 主菜单/未进档：`getStoreOrNull` 用 `PlayerStore.HasInstance ? PlayerStore.Instance : null`（避免 `Instance` 懒创建）；为 null 时服务所有操作安全拒绝，不访问 backend。

---

## 4. 字段校验规格

### 4.1 总则（Q1 fail-closed）

1. **根与 JSON 文本**：空串/空白/非法 JSON/截断/尾随内容/注释/尾随逗号/重复键 → 失败；根不是 JSON 对象（数组、字符串、数字、布尔、`null`）→ 失败；`state=null`、`error` 带原因。逐项技术实现与证据见 §4.1.1。
2. **未知字段（fail-closed）**：每一层对象（顶层及 `opps[i]`、`pendingReport`、`visit`、`stashDeliveries[i]`、`inspection`、`routineReview`、`reviewFlags`）都使用**显式白名单**：出现任何白名单外的属性 → 失败。实现方式：用 `JObject.Load` 后枚举 `Properties()` 自行比对白名单（不依赖序列化器的忽略策略）。若使用直接反序列化路线则需 `MissingMemberHandling = MissingMemberHandling.Error` 且 `MemberSerialization.OptIn`；本方案采用手动 JToken 校验，因此**无论 Newtonsoft 默认设置如何，未知字段都会被拒绝**。
3. **缺失 vs `null` 严格区分**：
   - 属性**缺失** → 使用该字段默认值（§4.2 表；旧档兼容依据：规格 §5.1 第 200 行“字段可增，旧档缺失字段取默认值”与 M1 计划 §4）。
   - 属性**显式 `null`** → 除规格标为“对象/空”的 5 个顶层字段（`pendingReport`、`visit`、`inspection`、`routineReview`、`reviewFlags`）外，**一律失败**；标量、布尔、字符串、数组（`opps`、`stashDeliveries`、`visit.reductionItemIds`）、枚举均不接受 `null`（数组默认是 `[]`/固定 6 项，不是 null；这是统一严格类型原则，非新增剧情规则）。
   - 数组元素 `null` 或缺失 → 失败；对象字段存在但缺少内部键 → 取该键默认，再按该字段规则校验（可能因默认值不合法而失败，例如 `pendingReport:{}` 的 `oppId` 默认 0 不在 1–6；`stashDeliveries:[{}]` 的 `kind` 默认 `""` 不在 L3/L5；见各表）。
4. **类型严格**：`int` 只接受 JSON 整数（不接受 `5.0`、`"5"`、`true`）；数值只接受 JSON number 且有限（拒绝 NaN/Infinity 字面量或溢出）；`bool` 只接受 `true/false`；`string` 只接受 JSON string；对象只接受 object；数组只接受 array。
5. **`schema`**：缺失 → 默认 `1`（按缺失取默认）；类型错误/`null` → 失败；值不是 `1`（含 0、2、更高版本、负数、`1.5`、`"1"`）→ 失败（Q1：未知 schema 拒绝读取）。将来升级必须升 `schema` 并显式设计迁移函数；M1-B 不含任何迁移。
6. **跨字段不变量**：M1-B **不**校验 `rank` 与已完成机会数一致、`line=white` 时 `addiction=0`、`visit.tierAtArrival` 与 `addictionTier` 一致等语义关系（正式规格与 M1 计划均未将其列为 JSON 校验项；且 M1-C 调试修改可能产生中间态）。仅单字段校验；测试中“非法跨字段状态”仅在有正式规格明文要求时增加，目前没有这样的 JSON 校验条文（列入 §8 待确认事项）。
7. **解析失败原文不变**：`LunStateCodec` 不接触存储；`LunStateService` 在任何解析/校验失败时保留原始字符串、置坏档锁定、禁止保存与修改，不调用 backend 写入。

### 4.1.1 严格 JSON 解析的技术保证（`Newtonsoft.Json 13.0.0.0`，R2）

**前提证据（只读核查本机 `Managed\Newtonsoft.Json.dll`，程序集 13.0.0.0）**：

| 事实 | 证据 |
|---|---|
| 读取器本身是宽松 JSON 方言，不是严格 RFC 8259 | 元数据中有 `ParseNumberNaN` / `ParseNumberPositiveInfinity` / `ParseNumberNegativeInfinity` 方法；13.0.1 源码 `ParseProperty()` 接受 `'...'` 单引号属性名与 `ValidIdentifierChar` 无引号属性名，并抛出 `"Invalid property identifier character: {0}."` |
| 注释会被 token 化为 `JsonToken.Comment`（枚举值 5），而 `JsonLoadSettings.CommentHandling` 只有 `Ignore` / `Load` 两个值 | 枚举 `Newtonsoft.Json.JsonToken` 字段顺序确认 `Comment=5`；`Newtonsoft.Json.Linq.CommentHandling` 仅 `Ignore`、`Load`；**默认（Ignore）会被 `JObject.Load` 静默丢弃** → 仅靠默认 `JObject.Load` 不能拒绝注释 |
| 重复属性名有显式拒绝开关 | `Newtonsoft.Json.Linq.JsonLoadSettings` 含 `_duplicatePropertyNameHandling` 字段及 `get/set_DuplicatePropertyNameHandling`；枚举 `DuplicatePropertyNameHandling` 含 `Replace` / `Ignore` / **`Error`** |
| 根后多余内容在非多内容模式下抛异常 | `JsonTextReader.ParsePostValue` 源码：`if (SupportMultipleContent && Depth == 0) { ...; return false; } throw JsonReaderException.Create(this, "After parsing a value an unexpected character was encountered: {0}."...)`；DLL 字符串堆确认存在 `"After parsing a value an unexpected character was encountered"` 与 `"Additional text encountered"` |
| 读取器对尾随逗号不保证拒绝（**不能依赖**） | 13.0.1 源码 `ParsePostValue()` 的 `case ',': _charPos++; SetStateBasedOnCurrent(); return false;` 不做前瞻；数组上下文 `ParseValue()` 遇 `]` 直接 `SetToken(JsonToken.EndArray)` 返回；即 `[1,]` 一类输入可能被接受 |

**结论：单独调用 `JObject.Parse` / `JsonConvert.DeserializeObject` 无法同时满足四项拒绝**（注释默认被忽略、尾随逗号可能被接受、单引号/无引号属性名被接受）。因此 `LunStateCodec.TryDeserialize` 采用**三层防线**，不把正确性寄托在序列化器默认配置上：

1. **第一层（主保证）：自带严格 RFC 8259 文法扫描 `StrictJsonText`**，直接对原始 `string` 做字符级递归下降校验（不建树、不改原文），任何不合法立即失败并给出字符位置。它显式规定：
   - 对象文法：`'{' ws ( member ( ws ',' ws member )* )? ws '}'` —— `,` 后必须紧跟成员；`{"a":1,}` 在期望属性名处读到 `}` → 拒绝。
   - 数组文法：`'[' ws ( value ( ws ',' ws value )* )? ws ']'` —— `[1,]`、`[,]` 在期望值处读到 `]`/`,` → 拒绝。
   - 字符串只接受 `"` 起止，拒绝单引号、未转义控制字符、非法 `\u` / 转义；数字只接受 `-?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?`，拒绝前导零、前导 `+`、`.5`、`1.`、`NaN`、`Infinity`、`undefined`（读取器虽支持，但非 JSON）。
   - 跳过空白只认 JSON 空白（空格、`\t`、`\r`、`\n`）；遇 `/` 立即拒绝（**行注释 `//` 与块注释 `/* */` 在任何位置都不可能进入后续阶段**）。
   - 每个对象的成员名在此层完成解码后，用 `HashSet<string>(StringComparer.Ordinal)` 查重；同一对象内重复（含 `"fa\u0076or"` 与 `"favor"` 这类转义等价）→ 拒绝；不同层对象的同名键互不影响。
   - 根值消费完毕后只允许 JSON 空白直到字符串结束；`{"a":1}{"b":2}`、`{"a":1} x`、`{"a":1} 0` → 拒绝。
   - 嵌套深度上限常量 `MaxJsonDepth = 16`（本模型最大深度 3 层：根 → `visit` → `reductionItemIds`），防资源耗尽。
2. **第二层（纵深防御，使用 13.0.0.0 实际 API）**：把已通过第一层的同一字符串交给 `JsonTextReader` + `JObject.Load`：
   ```csharp
   using var sr = new StringReader(json);
   using var reader = new JsonTextReader(sr)
   {
       DateParseHandling = DateParseHandling.None,   // 不把日期样式字符串转 DateTime
       FloatParseHandling = FloatParseHandling.Double,
       MaxDepth = MaxJsonDepth,
       SupportMultipleContent = false                // 根后多余内容抛 JsonReaderException
   };
   var settings = new JsonLoadSettings
   {
       CommentHandling = CommentHandling.Load,        // 不静默忽略：加载后若发现 Comment 则拒绝
       DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error, // 13.0.0.0 已确认存在
       LineInfoHandling = LineInfoHandling.Ignore
   };
   var root = JObject.Load(reader, settings);         // 重复键 / 多余内容 → JsonReaderException
   if (reader.Read()) return Fail("根值之后存在多余内容");
   if (ContainsComment(root)) return Fail("不允许 JSON 注释"); // 遍历 JToken，遇 JTokenType.Comment 拒绝
   ```
   第一层已挡住绝大多数非法输入；第二层即使第一层出现假设外缺陷（或未来 Newtonsoft 行为差异）仍有独立拒绝路径，且所有 `JsonReaderException`/`JsonException` 被捕获转成失败（`state=null`），绝不冒泡。
3. **第三层（语义校验）**：即 §4.2–§4.7 的逐字段白名单/类型/范围/集合校验；`JObject.Properties()` 逐层比对字段名白名单，出现未知属性即失败（不依赖任何 `MissingMemberHandling` 设置）。

**四种情况分别如何被拒绝（实现方式与对应测试）**：

| 情况 | 拒绝机制（实际实现） | 独立离线测试（§6） |
|---|---|---|
| 重复属性名 | 第一层 `HashSet<string>(Ordinal)` 在对象内查重（键为解码后的成员名）；第二层 `JsonLoadSettings.DuplicatePropertyNameHandling = Error` 再兜底，`JObject.Load` 抛 `JsonReaderException` 被捕获 | A-09a（顶层 / 嵌套 / 转义等价重复键，各独立断言） |
| 注释 | 第一层扫描器在字符串外遇到 `/` 直接拒绝（含 `//`、`/* */`、根前/根后/对象内/数组内）；第二层 `CommentHandling.Load` + `ContainsComment` 兜底（防第一层失效时被 `Ignore` 静默吞掉） | A-09b（行注释、块注释、根后注释、对象内注释） |
| 尾随逗号 | **不依赖 Newtonsoft**（读取器可能接受 `[1,]`）；第一层对象/数组文法在 `,` 之后强制要求下一个成员/值，遇到 `}`/`]` 即失败 | A-09c（对象尾随逗号、数组尾随逗号、嵌套尾随逗号） |
| 根对象后多余内容 | 第一层要求根值后仅 JSON 空白至末尾；第二层 `SupportMultipleContent=false`（默认）在根后遇非空白抛 `JsonReaderException`（“After parsing a value…”/“Additional text encountered…”）并额外 `reader.Read()` 检查 | A-09d（两个根值、根后垃圾文本、根后数字、根后注释） |

**失败语义**：任一层失败 → `TryDeserialize` 返回 `false`、`state=null`、`error` 为中文原因（含字段路径或字符位置，如 `位置 12: 对象成员后出现多余的逗号`）；`json` 输入串按 `string` 不可变原样保留，service 不调用 `backend.Set`、不改写存储，并将 `RawText` 原样留档、进入 `BadLocked`。**不做“先清理注释/去尾逗号/自动去重再解析”的修复式读取**。

### 4.2 顶层字段校验表（27 项；JSON 名 = camelCase，C# 属性为 PascalCase）

分类：**A** = 正式规格已明确；**B** = 可由已确认规则/已批准计划推导；**C** = 依据不足，保守处理或待创作者/ChatGPT 判定。当前代码状态：模型均已有（除新增字段外），**JSON 编解码均未实现（M1-B 实现）**。

| JSON 字段 | C# 属性 / 类型 | 缺失时默认 | 允许 `null`？ | 合法范围 / 枚举 / 集合 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| `schema` | `Schema` int | `1` | 否 | 整数且 `== 1`；其他值拒绝（Q1） | 规格 §5.1 第 204 行；M1 计划第 111 行；Q1 结论 | A |
| `phase` | `Phase` string | `"pre"` | 否 | `"pre"` / `"post"` | 规格 §5.1 第 205 行；`LunPhases` | A |
| `line` | `Line` string | `""` | 否 | `""` / `"white"` / `"grey"` | 规格 §5.1 第 206 行；`LunLines` | A |
| `favor` | `Favor` int | `0` | 否 | `0–100` | 规格 §5.1 第 207 行；`LunRules.FavorMin/Max` | A |
| `addiction` | `Addiction` int | `0` | 否 | `0–12` | 规格 §5.1 第 208 行；`AddictionMin/Max` | A |
| `exposure` | `Exposure` double | `0.0` | 否 | 数值，`0–30`，`0.5` 整数倍（容差 1e-9） | 规格 §5.1 第 209 行；D-21/D-24/D-25；`ExposureStep=0.5` | A |
| `frozenUntilDay` | `FrozenUntilDay` int | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 210 行；M1 计划第 111 行“非负天数” | B |
| `lastExposureTickDay` | `LastExposureTickDay` int | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 211 行；D-54；M1 计划第 111 行 | B |
| `rank` | `Rank` int | `0` | 否 | `0–5` | 规格 §5.1 第 212 行；Q-04 | A |
| `opps` | `Opps` `Opportunity[]` | 6×`{locked,0}` | 否（数组本身） | 数组长度**恰为 6**；元素为非 null 对象，规则见 §4.3 | 规格 §5.1 第 213 行 `opps[1..6]`；M1 计划“opps 1..6” | A |
| `pendingReport` | `PendingReport` `PendingReport?` | `null` | **是** | 对象，子字段见 §4.3 | 规格 §5.1 第 214 行“对象/空” | A |
| `lastVisitDay` | `LastVisitDay` int | `0` | 否 | 整数 `≥0` | M1 计划第 111 行“非负天数”；规格第 215 行 | B |
| `visit` | `Visit` `VisitSnapshot?` | `null` | **是** | 对象，子字段见 §4.4 | 规格 §5.1 第 216 行“对象/空” | A |
| `pendingAddictionDelta` | `PendingAddictionDelta` int | `0` | 否 | 整数 **`0–3`**（B，R1 修订）：三个来源（购买 / 上缴 / 越权）各自独立最多 +1，单次来访临时记录最多 **3**；**不得限制为 2**，也不允许 4 以上/99；D-61 约束的是每个自然周**最终实际并入成瘾度**的累计增量 ≤+2，即使第三源发生时周额度已满，它仍须作为有效增加被记录（增加优先于减少）；结算时才对 `pendingAddictionDelta` 应用 D-61（周额度与增加优先规则），校验层不截断、不合并三源 | 规格 §5.1 第 217 行“≥0”、第 281、289、295 行；D-51/D-53/D-61；本轮审查 R1 | B（`≤3` 由三源各 ≤+1 推导）；A（`≥0`） |
| `pendingAddictionReduction` | `PendingAddictionReduction` int | `0` | 否 | 整数 `≥0`（正数表示减多少）；不设上限 | 规格 §5.1 第 218 行；D-52/D-55 | B（类型/正负）；范围 C（无上限依据） |
| `thanksPending` | `ThanksPending` bool | `false` | 否 | 布尔 | 规格 §5.1 第 219 行 | A |
| `lowPotencyFeedbackPending` | `LowPotencyFeedbackPending` bool（**M1-B 新增**） | `false` | 否 | 布尔；旧档缺字段→false；M1-B 仅字段与编解码，不含购买触发/反馈台词/清理（M4） | 规格 §5.1 第 220、302、436、511 行；交接文档归属说明 | A |
| `inspectionReplaceArmed` | `InspectionReplaceArmed` bool | `false` | 否 | 布尔 | 规格 §5.1 第 221 行 | A |
| `evidenceRemoveDay` | `EvidenceRemoveDay` int | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 222 行；M1 计划“非负天数” | B |
| `stashDeliveries` | `StashDeliveries` `List<StashDelivery>` | `[]` | 否（数组本身） | 数组可为空；元素为非 null 对象，规则见 §4.5；无去重/唯一性要求（R-07 默认允许叠加多批投递） | 规格 §5.1 第 223、472 行；`LunState.cs` 默认 `new List` | A（空数组允许）；B（不查重） |
| `contrabandTotal` | `ContrabandTotal` int | `0` | 否 | 整数 `≥0`；**不设任何上限**（只增不减、不过期、不设上限） | 规格 §5.1 第 224 行（Q-08）；D-36 | A（无上限）；B（非负） |
| `inspection` | `Inspection` `InspectionState?` | `null` | **是** | 对象，子字段见 §4.6 | 规格 §5.1 第 225 行“对象” | A |
| `routineReview` | `RoutineReview` `RoutineReviewState?` | `null` | **是** | 对象，子字段见 §4.6 | 规格 §5.1 第 226 行“对象” | A |
| `reviewFlags` | `ReviewFlags` `ReviewFlags?` | `null` | **是** | 对象，子字段见 §4.7 | 规格 §5.1 第 227 行“对象” | A |
| `patrolOpp7` | `PatrolOpp7` string | `"disabled"` | 否 | 仅允许 `"disabled"`（v0.1 不读写、不加入、不计错过；将来接回需升 schema/迁移）——**审查已接受** | 规格 §5.1 第 228 行；Q-04；`LunState.DefaultPatrolOpp7` | B（v0.1 只允许 disabled） |
| `deathPending` | `DeathPending` bool | `false` | 否 | 布尔 | 规格 §5.1 第 229 行；Q-10 | A |
| `lunDead` | `LunDead` bool | `false` | 否 | 布尔 | 规格 §5.1 第 229 行 | A |

### 4.3 子对象字段表：`opps[i]`、`pendingReport`

| 对象 / JSON 字段 | C# 属性 / 类型 | 缺失默认 | 允许 null | 范围 / 枚举 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| `opps[i]`（元素） | `Opportunity` | — | 否（元素不能 null/非对象） | 对象；数组长度 6；位置 0..5 对应机会 ①..⑥ | 规格 §5.1 第 213 行 | A |
| `opps[i].state` | `State` string | `"locked"` | 否 | `locked` / `open` / `done` / `missed` | 规格 §5.1 第 213 行；`OpportunityStates` | A |
| `opps[i].day` | `Day` int | `0` | 否 | 整数 `≥0`（完成日；0=未完成/默认；不强制 `done` 时 `day>0`，规格未写该跨字段约束） | M1 计划“非负天数”；`LunState.cs` 默认 0 | B |
| `pendingReport.oppId` | `OppId` int | `0` | 否 | 整数 `1–6`；因结构体默认 0 不在范围内，`pendingReport:{}` 缺 `oppId` 会失败（须显式给出 1–6） | 规格 §5.1 第 214 行；机会 1–6 | A（对象内缺失时的处理为 B） |
| `pendingReport.weekday` | `Weekday` int | `0` | 否 | **仅校验整数；暂不限定 0–6 或 1–7（C）**。证据：规格第 214 行仅称“完成的星期序号”；U-02 第 342 行定义游戏内星期 `(day-1)%7`（0..6），但当前无任何代码/规格明确写出 `pendingReport.weekday` 的编号基准与写入公式；命名、默认 0 与读取场景不构成足够依据 | 规格 §5.1 第 214 行；U-02 第 342 行；待创作者/ChatGPT 明确 | C（待定） |

### 4.4 子对象字段表：`visit`（13 字段）

| JSON 字段 | C# 属性 / 类型 | 缺失默认 | 允许 null | 范围 / 枚举 / 集合 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| `visit.day` | `Day` int | `0` | 否 | 整数 `≥0` | M1 计划“非负天数” | B |
| `visit.kind` | `Kind` string | `""` | 否 | **非 null 字符串；不设白名单/不限定枚举**。规格仅举例 `fri/d20/d30/d44/d23/...`（含省略号，为开放集合）；默认值 `""` 来自模型，缺失时可取 `""` | 规格 §5.1 第 216 行；`VisitSnapshot` 默认 `""`；U-03 第 353 行 | C（白名单不可建；仅类型约束） |
| `visit.phase` | `Phase` string | `""` | 否 | 建议允许 `""` / `"buy"` / `"nearness"`。证据：U-05 第 373 行“读取数据：`visit.phase`（buy/nearness）”、第 425 行“`visit.phase=buy`”、第 443 行“修改数据：更新 `visit.phase=nearness`”；模型默认 `""`（快照刚建或字段缺失时） | 规格 U-05 第 370–446 行；`VisitSnapshot` 默认 `""` | B（枚举来自 U-05；`""` 来自默认值，建议保留） |
| `visit.rankAtArrival` | `RankAtArrival` int | `0` | 否 | `0–5` | 规格 §5.1 第 212 行 rank 范围；“到店快照”语义 | B |
| `visit.tierAtArrival` | `TierAtArrival` int | `0` | 否 | `0–3` | 规格 §5.1 派生值 `addictionTier` 定义（0–3）；第 231–233 行 | B |
| `visit.favorAtArrival` | `FavorAtArrival` int | `0` | 否 | `0–100` | 规格 §5.1 第 207 行 favor 范围 | B |
| `visit.serviceUsed` | `ServiceUsed` bool | `false` | 否 | 布尔 | 规格 §5.1 第 216 行；D-08 | A |
| `visit.contrabandUsed` | `ContrabandUsed` bool | `false` | 否 | 布尔 | 同上；D-08/D-34 | A |
| `visit.purchaseAddiction` | `PurchaseAddiction` bool | `false` | 否 | 布尔 | 规格 §5.1 第 216 行；D-51/D-56 | A |
| `visit.contrabandAddiction` | `ContrabandAddiction` bool | `false` | 否 | 布尔 | 同上 | A |
| `visit.overturnAddiction` | `OverturnAddiction` bool | `false` | 否 | 布尔 | 同上；D-53 | A |
| `visit.reductionItemIds` | `ReductionItemIds` `List<string>` | `[]` | 否（数组本身）；元素也不得 null | 数组可为空；元素必须为非空字符串（`string.IsNullOrWhiteSpace` 拒绝）；**同一数组内不得出现重复成员（解码后按 `StringComparer.Ordinal` 精确比较）；遇重复直接拒绝，不自动去重、不清理**；不做物品 ID 白名单（物品表随里程碑扩充） | 规格 §5.1 第 216、286 行；D-52/D-55“同次来访同一物品 ID 最多计一次”；`LunRules.cs:394–405` `TryAddAddictionReduction` 以 `Contains` 去重；本轮审查 R3 | B |
| `visit.weeklyFavorGained` | `WeeklyFavorGained` int | `0` | 否 | `0–20` | D-09/variables §1.1 每周好感上限 +20；`LunRules.WeeklyFavorGainCap=20` 与 `GainWeeklyFavor` 夹取；`visit` 只记“每周已累计获得好感” | B |

### 4.5 子对象字段表：`stashDeliveries[i]`

| JSON 字段 | C# 属性 / 类型 | 缺失默认 | 允许 null | 范围 / 枚举 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| 元素本身 | `StashDelivery` | — | 否（元素不能 null/非对象） | 对象 | 规格 §5.1 第 223 行 | A |
| `stashDeliveries[i].kind` | `Kind` string | `""`（模型默认） | 否 | 仅 `"L3"` / `"L5"`；缺失得 `""` 因而失败 | 规格 §5.1 第 223 行明文 `{kind: "L3"/"L5", ...}`；U-18/U-19 | A |
| `stashDeliveries[i].deliverDay` | `DeliverDay` int | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 223、473 行（下周一日期）；M1 计划“非负天数” | B |
| `stashDeliveries[i].poolVersion` | `PoolVersion` int | `0` | 否 | **仅整数；不设范围/上限**（规格未定义其含义与取值域） | 规格 §5.1 第 223 行仅列字段名；模型默认 0 | C（待后续里程碑确认） |
| `stashDeliveries[i].seed` | `Seed` int | `0` | 否 | **仅整数；不设范围**（可为负整数；规格未定义） | 同上 | C |

### 4.6 子对象字段表：`inspection`、`routineReview`

| JSON 字段 | C# 属性 / 类型 | 缺失默认 | 允许 null | 范围 / 枚举 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| `inspection.triggeredDay` / `paperDay` / `auditorDay` | `int` | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 225 行；M1 计划“非负天数” | B |
| `inspection.status` | `Status` string | `"none"` | 否 | `none` / `paper` / `auditor` / `done` | 规格 §5.1 第 225 行明文；`InspectionState` 默认 `"none"` | A |
| `inspection.result` | `Result` string | `""`（模型默认） | 否 | `""` / `"pretty"` / `"barely"` / `"fail"` / `"betray"`（四个结果值来自规格明文；`""` 为未出结果/字段缺失时的模型默认，须允许） | 规格 §5.1 第 225 行；`InspectionState.Result=""` | A（四值）；B（允许 `""`） |
| `inspection.bountyPaid` | `BountyPaid` bool | `false` | 否 | 布尔 | 规格 §5.1 第 225 行 | A |
| `routineReview.scheduledDay` | `ScheduledDay` int | `0` | 否 | 整数 `≥0` | 规格 §5.1 第 226 行；M1 计划“非负天数” | B |
| `routineReview.done` | `Done` bool | `false` | 否 | 布尔 | 规格 §5.1 第 226 行 | A |
| `routineReview.result` | `Result` string | `""`（模型默认） | 否 | `""` / `"good"` / `"neutral"` / `"warn"`（三值来自规格明文；`""` 为默认待出结果，须允许） | 规格 §5.1 第 226 行；`RoutineReviewState.Result=""` | A（三值）；B（允许 `""`） |
| `routineReview.applied` | `Applied` bool | `false` | 否 | 布尔 | 规格 §5.1 第 226 行 | A |

### 4.7 子对象字段表：`reviewFlags`

| JSON 字段 | C# 属性 / 类型 | 缺失默认 | 允许 null | 范围 / 枚举 | 依据 | 分类 |
|---|---|---|---|---|---|---|
| `reviewFlags.lunReviewGood` | `LunReviewGood` bool | `false` | 否 | 布尔 | 规格 §5.1 第 227 行 | A |
| `reviewFlags.lunReviewWarn` | `LunReviewWarn` bool | `false` | 否 | 布尔 | 同上 | A |
| `reviewFlags.lunReviewedAtRank` | `LunReviewedAtRank` int | `0` | 否 | `0–5`（正式警衔范围） | 规格 §5.1 第 212 行 rank 0–5；第 227 行仅列字段名，按“评查时的警衔”取值 | B |

### 4.8 汇总：不允许缺失或为 null 的字段

- **缺失**：正式规格 §5.1 第 200 行“字段可增，旧档缺失字段取默认值”+ M1 计划第 111 行“缺失字段用默认值，不视为坏档”，故**所有已知字段都允许缺失并取默认值**，没有“必须出现”的顶层字段（含 `schema` 缺失默认 1）。但**数组元素与父对象存在时的子键缺失会按默认值继续校验**，从而可能因默认值不在合法域而失败（`pendingReport` 缺 `oppId`=0；`stashDeliveries[i]` 缺 `kind`=""）。
- **`null`**：仅 §4.2 表中 5 个“对象/空”字段允许；其余所有字段（含 `schema`、字符串、枚举、布尔、数值、数组、数组元素）显式 `null` 均失败。

---

## 5. 模块设计与调用关系（Q3、Q5、Q6、Q7）

### 5.1 `LunState` 与 `[JsonProperty]` 映射（Q3）

- `LunState.cs` 全部属性（27 个顶层 + 所有嵌套类属性）加 `[JsonProperty("精确 camelCase 名")]`，与 §4 表及规格 §5.1 完全一致；新增 `LowPotencyFeedbackPending`（C#）↔ `"lowPotencyFeedbackPending"`。
- 覆盖核对：27 个顶层键 + `opps[i]` 2 键 + `pendingReport` 2 键 + `visit` 13 键 + `stashDeliveries[i]` 4 键 + `inspection` 6 键 + `routineReview` 4 键 + `reviewFlags` 3 键全部显式标注。
- 重命名风险：`[JsonProperty]` 让 JSON 名与 C# 属性名解耦，但也意味着若有人改动特性里的名称，旧档字段将被判未知/缺失。规则：**JSON 字段名视为冻结接口**，只允许随 `schema` 升级新增/迁移，不得重命名或删除；代码审查重点核对特性字符串。
- 防手动映射遗漏：① 全部属性特性化，写单测反射检查 `LunState` 所有 public 可写属性的 `JsonPropertyAttribute.PropertyName` 集合与白名单常量表完全相等；② 序列化键集合测试断言 JSON 恰含 27 个顶层键且无多余；③ 全字段往返测试逐字段覆盖（见 §6）。
- Newtonsoft 依赖影响：`LunState.cs` 编译需引用 `Newtonsoft.Json.dll`；`Core` 不再是“零外部依赖”，但仍在游戏自带 13.0.0.0 内、不需 NuGet；测试工程显式引用同一 DLL；MOD 工程 `Private=false` 不打包；游戏 `Managed` 已有该 DLL。若需要保持 Core 无 Newtonsoft 依赖，则退回 codec 内手写映射（不推荐，重复字段名易漂移）。
- 手动 JToken 反序列化仍使用集中定义的字段名常量/白名单，避免“特性名正确但校验白名单拼错”。

### 5.2 `SaveSessionGuard` 与事务式修改（Q6）

```csharp
public sealed class SaveSessionToken
{
    public long Generation { get; }   // 代次（单调递增）
    public string RunId { get; }      // 绑定时 store.runID（新游戏首次绑定可为 ""）
    public int SlotId { get; }        // 仅日志
    public object Store { get; }      // 游戏侧为 PlayerStore 引用
}

public sealed class SaveSessionGuard
{
    public SaveSessionToken BeginSession(object store, string runId, int slotId); // store 非 null；代次+1；替换当前
    public void Invalidate();          // 代次+1；清空当前
    public bool IsCurrent(SaveSessionToken token, object storeNow, string runIdNow);
    public SaveSessionToken Current { get; }
    public long Generation { get; }
}
```

- `IsCurrent` 必须同时满足：`token != null`；无当前会话时 false；`token.Generation == guard.Generation`；`ReferenceEquals(token.Store, guard.Current.Store)`；`ReferenceEquals(token.Store, storeNow)`；`string.Equals(token.RunId, runIdNow, Ordinal)`。任一项失败即拒绝。
- 失效来源：新游戏 `BeginSession` → 代次 +1；读档/换档 `OnGameLoadedNormal` → `BeginSession` → 代次 +1；`OnDisable`/`Shutdown` → `Invalidate` → 代次 +1 且清空；回主菜单 `PlayerStore.ResetData()` 把静态实例置空 → 后续 `storeNow=null` → 引用校验失败（另有下一次 `BeginSession` 递增）。即便旧令牌碰巧与旧 `runID` 相同，代次条件也保证其不等于新会话。
- 新游戏空 runID：`OnNewGameStarted` 时 `BeginSession(store, "", slotId)`；之后任一 `TryMutate` / `TrySave` / `TryCopyState` 入口先调用内部 `RefreshRunIdIfPending(store)`：若当前令牌 `RunId == ""` 且 `store` 与当前令牌引用相同且 `getRunId(store)` 已非空（`InitialSave` 后生成 GUID），则以同一 store + 新 runID 重新 `BeginSession`（代次再 +1，旧空 runID 令牌作废）。因此新游戏首存前需要重新取一次 `CurrentToken`；旧令牌（含 `""` runID 的）都被拒绝。
- **不使用“清空/重置当前状态”冒充隔离**：令牌本身带独立代次和引用，过期调用即使在新会话已建立后到达，也因代次/引用/runID 不匹配被服务拒绝。

### 5.3 `LunStateService` 分层、接口与事务式 `TryMutate`（Q5、Q6）

**依赖方向**：`Main.cs`（游戏胶水：钩子 + 后端适配器）→ `LunStateService` → `ISaveBackend` / `SaveSessionGuard` / `LunStateCodec` → `LunState`。Core 纯逻辑不引用 `ModHelper`/`PlayerStore`。

```csharp
public interface ISaveBackend
{
    bool Has(string ns, string key);          // ModHelper.HasModData
    string Get(string ns, string key);        // ModHelper.GetModData(ns,key,null)
    void Set(string ns, string key, string value); // ModHelper.SetModData
}
```

服务构造注入：`ISaveBackend backend`；`Func<object> getStoreOrNull`（Main 实现为 `() => PlayerStore.HasInstance ? PlayerStore.Instance : null`）；`Func<object,string> getRunId`；`Func<object,int> getSlotId`；日志回调（info/warning/error）。

建议公开接口：

| 成员 | 行为 |
|---|---|
| `const string ModDataNamespace = "plot_expansion_lun"; const string StateKey = "lun_state_v1";` | 存储命名收敛；仅 `ModHelperSaveBackend` 使用 |
| `void OnGameLoadedNormal()` | 读档完成：取 store（null 则 warn 返回）；`BeginSession`；`backend.Has` false → 内存默认 `LunState`、Loaded、不写回；true → `backend.Get` → `Codec.TryDeserialize`：成功 Loaded、保留 `RawText=raw`；失败 BadLocked、`RawText=raw` 原样、`State=null`、错误日志。异常一律捕获；读取阶段出现异常同样进入锁定、禁止写 |
| `void OnNewGameStarted(string arg)` | 新游戏：取 store（null 则 warn 返回）；`BeginSession(store, getRunId(store) ?? "", getSlotId(store))`；内存默认 `LunState`、`Status=Loaded`、`Dirty=false`、`RawText=null`；**不读 backend、不写**；参数内容不用于身份判断 |
| `bool IsTokenCurrent(SaveSessionToken token)` | 取当前 store（无则 false）；`guard.IsCurrent(token, store, getRunId(store))` |
| `SaveSessionToken CurrentToken { get; }` | 当前会话令牌；无会话/已停用为 null |
| `bool TryCopyState(SaveSessionToken token, out LunState copy, out string error)` | 供 M1-C 只读查看/测试：校验 token/活跃/Loaded；用 `TrySerialize→TryDeserialize` 深拷贝返回，调用方改副本不影响正式状态 |
| `bool TryMutate(SaveSessionToken token, Action<LunState> mutate, out string error)` | **事务式**：① 活跃、store 存在、刷新空 runID、令牌有效；② `Status==Loaded` 且未锁且 `State!=null`；③ 用编解码往返克隆出 `working`；④ `mutate(working)`（异常→整体失败）；⑤ `Codec.TrySerialize(working)` 完整校验（失败→整体失败）；⑥ 全部成功才 `State=working; Dirty=true`。任何失败/异常：`working` 丢弃，原 `State`/`Dirty` 完全不变 |
| `bool TrySave(SaveSessionToken token, out string error)` | 手动保存（M1-B 仅 API，不接 UI/不自动调用）：① 活跃、store 存在、刷新空 runID、校验 token；② 必须 Loaded 且非 BadLocked；③ `Codec.TrySerialize(State)` 成功；④ 写前再次校验 token；⑤ `backend.Set(ns,key,json)`（异常→捕获、返回 false、`RawText` 不变、`Dirty` 保持）；⑥ 成功后 `RawText=json; Dirty=false`。**返回 `true` 的含义仅限：`SetModData` 调用未抛异常、JSON 已写入当前 `PlayerStore.modData` 内存对象，等待游戏保存流程落盘；不代表磁盘存档已写入**（详见下方“持久化语义”）。BadLocked 永久拒绝直到后续 M1-C 授权重置（M1-B 不提供重置入口） |
| `void Shutdown()` | 活跃置 false；`guard.Invalidate()`；清空 `State`/令牌/引用；**不调用 backend.Set**；幂等 |

- **持久化语义（第四轮澄清，必读）**：
  - `ModHelper.SetModData(ns, key, value)` 只把值写入当前 `PlayerStore.modData` **内存字典**（键 `ns:key`），**不写存档文件**；其返回类型为 `void`，无成功/失败返回值。
  - 存档落盘由游戏自身的保存流程完成：`PlayerStore.SaveGame()` → `WriteSlotFile`（ES3 写 `"playerStore"` 等）→ 存档文件（见 §3.1）。
  - 因此 `TrySave` 返回 `true` **仅表示**：令牌/状态校验通过、`backend.Set` 调用未抛异常、JSON 已写入当前游戏存档对象（内存 `modData`），**等待后续游戏保存流程落盘**；它**不能证明**磁盘存档已写入、也不能证明下一次读档必然读回。
  - `Dirty=false` 仅表示 MOD 状态已交给游戏存档对象（与服务内存副本一致），**不代表磁盘落盘已确认**。
  - 若写入后游戏未保存即退出/崩溃，该内存值会随未保存的游戏进度一起丢失；不得称为“已保存”。
  - M1-B **不新增自动保存、不修改游戏保存钩子或保存流程**；持久化结果必须由 **M1-C 实机**按“实际保存 → 退出 → 重新启动/重新加载”路径验证（见 §8）。
  - 日志与测试报告用词：写“已写入当前存档对象（内存 `modData`），待游戏保存落盘 / 未验证磁盘持久化”，**不得**写“已保存到磁盘”“落盘成功”“持久化已验证”。
- **调用关系**：`Main.OnEnable` → 创建服务/适配器 → 订阅 2 钩子；钩子调用 `OnGameLoadedNormal`/`OnNewGameStarted`；M1-C 按钮（未实现）→ 取 `CurrentToken` → `TryCopyState`/`TryMutate`/`TrySave`；旧延迟回调（未来 M2 起）创建时捕获 `token` → 之后带同一 `token` 调 `TryMutate`/`TrySave`，过期即拒。
- **错误处理**：所有公开入口不向外抛异常（内部 try/catch 记日志、返回 false/空）；`ModHelper.SetModData` 返回 void，成功返回只代表 API 调用未报告错误/未抛异常，**无法感知内存写入是否被游戏保存流程采纳、更无法感知落盘**；`backend.Get` 抛异常按“不可读”锁定处理，不覆盖。读取失败/异常/锁定后均不写。

### 5.4 `Main.cs` 生命周期接线

- `OnEnable`：保留现有 F9 面板注册；创建 `ModHelperSaveBackend`、服务（注入上述委托与日志回调）；若未订阅则 `ModHook.OnGameLoadedNormal += service.OnGameLoadedNormal; ModHook.OnNewGameStarted += service.OnNewGameStarted;`，置 `hooksSubscribed=true`。
- `OnDisable`：先 `service.Shutdown()`，再 `-=` 两个钩子并复位 `hooksSubscribed`，最后卸载 F9 面板；不写档；幂等。
- **不订阅**：`OnGameLoadedInit`（数据未恢复）、`OnGameLoadedEarly`（不必要）、`OnGameLoadedLate`（备选不双订阅）、`OnHandlingNightlyServicesLate`（不启用自动保存）、任何顾客/对话/生成钩子。
- 处理器内部再包 try/catch，任何异常不冒泡；`hooksSubscribed` 防止 `OnEnable` 重复订阅导致一次读档触发两遍。

### 5.5 `Newtonsoft.Json` 与工程配置（Q7；本轮只写方案、不改工程）

- `PlotExpansion.csproj` 增加：
  ```xml
  <Reference Include="Newtonsoft.Json">
    <HintPath>$(ManagedDir)\Newtonsoft.Json.dll</HintPath>
    <Private>false</Private>
  </Reference>
  ```
  `ManagedDir` 已为 `$(GameDir)\Probably Stolen_Data\Managed`；`Private=false` 确保不复制/不打包进 Mods（`InstallMod` 只复制 `$(TargetPath)` 与 `manifest.xml`）。
- `PlotExpansion.Tests.csproj` 增加（拟议）：
  ```xml
  <Import Project="..\..\src\PlotExpansion\local.props" Condition="Exists('..\..\src\PlotExpansion\local.props')" />
  <PropertyGroup>
    <GameDir Condition="'$(GameDir)' == '' and '$(GAME_DIR)' != ''">$(GAME_DIR)</GameDir>
    <ManagedDir>$(GameDir)\Probably Stolen_Data\Managed</ManagedDir>
  </PropertyGroup>
  <Target Name="CheckGameDirForTests" BeforeTargets="PrepareForBuild">
    <Error Condition="'$(GameDir)' == ''" Text="未找到游戏安装目录：请复制 src/PlotExpansion/local.props.example 为 local.props 并填写 GameDir，或设置 GAME_DIR。" />
    <Error Condition="!Exists('$(ManagedDir)\Newtonsoft.Json.dll')" Text="未找到 $(ManagedDir)\Newtonsoft.Json.dll：请检查 GameDir 是否指向正确的游戏安装目录。" />
  </Target>
  <ItemGroup>
    <Reference Include="Newtonsoft.Json">
      <HintPath>$(ManagedDir)\Newtonsoft.Json.dll</HintPath>
      <Private>true</Private>
    </Reference>
  </ItemGroup>
  ```
  `Private=true` 仅复制到测试输出 `tests/PlotExpansion.Tests/bin/`（`.gitignore` 已有 `tests/**/bin/`、`tests/**/obj/`），DLL 不入库、不上 GitHub；MOD 侧保持 `Private=false`。无需再改 `.gitignore`。
- 测试工程新增链接：`Core/LunState.cs`、`Core/LunStateCodec.cs`、`Core/SaveSessionGuard.cs`、`LunStateService.cs`。

---

## 6. 离线测试计划（详细表）

方式：沿用现有控制台断言（`Check<T>`，逐条输入/期望/实际；失败退出码 1）。测试工程链接纯逻辑源文件 + 引用 `Newtonsoft.Json.dll`；使用 `FakeSaveBackend`（内存字典、`Set` 计数、可注入异常）与假 store 对象（独立 `runID` 字段/引用）。**离线测试通过 ≠ 真实游戏存档 API/生命周期已验证**（后者留给 M1-C）。

### A. JSON 编解码（主要属 M1-B-1）

| 编号 | 测试输入 | 预期结果 | 验证方法 | 失败时保护 |
|---|---|---|---|---|
| A-01 | 默认 `new LunState()` 序列化→反序列化 | 成功；全字段等于默认值；JSON 恰含 27 个顶层键 | 逐字段比较 + 键集合断言 | 测试失败不改代码/存储 |
| A-02 | 构造全字段非默认状态（27 顶层 + 全部嵌套对象/数组、`exposure=17.5`、`lowPotencyFeedbackPending=true`、`lastExposureTickDay=23`）→序列化→反序列化 | 逐字段相等；嵌套数组顺序保留 | 字段级比较；覆盖每个字段至少 1 条 | 同上 |
| A-03 | 反射核对全部 `JsonProperty` 名称集合 | 等于 §5.1 白名单（27+嵌套），无缺漏/多余 | 反射断言 | 防手动映射遗漏 |
| A-04 | 各新增/易漏字段缺失：`lastExposureTickDay`、`pendingAddictionReduction`、`visit.reductionItemIds`、`lowPotencyFeedbackPending`、`lowPotencyFeedbackPending` 整字段缺失；`{}`；`{"favor":30}` | 成功；缺省 `0`/`0`/`[]`/`false`/`false`；`{}`→全默认；`{"favor":30}` 其余默认 | 逐字段断言 | 不误判旧档为坏档 |
| A-05 | `lowPotencyFeedbackPending`: `true` / `false` / 缺失 / `null` / `"true"` / `1` | 布尔往返；缺失 false；后三者失败 | 各一条断言 | 仅数据，不触发任何业务 |
| A-06 | 未知字段：顶层 `{"unknown":1}`；各嵌套对象内未知键（`visit`、`opps[0]`、`inspection` 等） | 全部失败，`state=null`，error 指出字段路径 | 每个对象层至少 1 条 | Q1 fail-closed |
| A-07 | 未知 schema：`0/2/-1/999/1.5/"1"/null/true` | 全部失败，`state=null` | 各一条 | 不迁移、不猜测 |
| A-08 | 缺失 schema `{}` | 成功且 `schema=1` | 断言 | 缺失默认而非坏档 |
| A-09 | 非法 JSON：空串、空白、截断（`{"favor":`）、非法 token（`{"favor":@}`）、裸标识符（`{favor:1}`）、单引号字符串（`{'favor':1}`）、未闭合字符串 | 全部失败；错误含位置且非空 | 逐例断言 | 原文不被 codec 修改 |
| A-09a | **重复属性名**（独立测试）：顶层 `{"favor":1,"favor":2}`；嵌套 `{"visit":{"day":1,"day":2}}`；数组对象内 `{"opps":[{"state":"open","state":"locked"},…]}`；转义等价 `{"favor":1,"fa\u0076or":2}`；对照：同名键出现在不同对象层 `{"schema":1,"opps":[{"day":1,"state":"open"},…]}`（`day/state` 各自只出现一次） | 前四例失败（`state=null`、错误指出重复名/路径），确认不会被“后者覆盖前者”；对照用例不因跨对象同名失败（语义合法性由第三层字段校验决定） | 逐例断言（来自 §4.1.1 表） | 拒绝不静默覆盖 |
| A-09b | **注释**（独立测试）：行注释 `{"favor":1 // c\n}`、根前 `// c\n{"favor":1}`、根后 `{"favor":1}\n/* end */`、对象内 `{/*c*/"favor":1}`、数组内 `{"visit":{"reductionItemIds":["a", // c\n "b"]}}`、未闭合块注释 `{"favor":1}/*` | 全部失败 | 逐例断言 | 注释不得被静默忽略 |
| A-09c | **尾随逗号**（独立测试）：对象 `{"favor":1,}`；数组 `[1,]`（根非对象也应在此层先被判非法）；嵌套对象 `{"visit":{"day":1,}}`；嵌套数组 `{"visit":{"reductionItemIds":["black_injector",]}}`；空对象 `{,}` | 全部失败 | 逐例断言 | 不依赖 Newtonsoft 宽松/拒绝行为 |
| A-09d | **根后多余内容**（独立测试）：`{"favor":1}{"favor":2}`；`{"favor":1} x`；`{"favor":1} 0`；`{"favor":1} null`；`{"favor":1} trailing`；`{}[]` | 全部失败 | 逐例断言 | 不多内容解析 |
| A-09e | **额外非 JSON 方言**（独立测试）：`NaN`/`Infinity`/`-Infinity` 作为数值字面量；前导零 `01`；前导 `+` `{"favor":+1}`；`.5`；`1.`；非 JSON 空白（`\u00A0`） | 全部失败（`exposure:NaN` 等同样拒绝） | 逐例断言 | 严格 RFC 8259 |
| A-10 | 根类型错误：`[]`、`"x"`、`123`、`true`、`null`、`[{}]` | 全部失败 | 逐例断言 | 不产生半成品状态 |
| A-11 | 显式 `null`：标量/布尔/字符串/数组字段 `null`（如 `favor:null`、`thanksPending:null`、`opps:null`、`stashDeliveries:null`、`visit.reductionItemIds:null`） | 全部失败 | 逐字段抽样 | 统一严格类型 |
| A-12 | 可空对象 `pendingReport/visit/inspection/routineReview/reviewFlags` 设为 `null` | 成功且往返保持 `null` | 逐字段断言 | 与“默认对象”不混 |
| A-13 | 空集合：`stashDeliveries: []`、`visit.reductionItemIds: []` 成功；`opps: []` 失败；`stashDeliveries:[{}]`（kind 缺失→""）失败；`pendingReport:{}`（oppId 缺失→0）失败 | 符合预期 | 逐例断言 | 数组默认与元素校验 |
| A-14 | 超范围/类型错误：`favor=-1/101/1.5/"5"`；`addiction=-1/13`；`exposure=-0.5/30.5/0.3/30.25/NaN 字面量`；`rank=-1/6`；`lastExposureTickDay=-1`；`frozenUntilDay=-1`；`contrabandTotal=-1`（`contrabandTotal=999999` 应成功，无上限）；`pendingAddictionReduction=-1`；**`pendingAddictionDelta` 逐值**：`-1`/`4`/`99`/`1.5`/`"3"` → 失败；`0`/`1`/`2`/`3` → 成功且原值保留（`3` 表示三源各 +1 的临时记录，不截断为 2）；`weeklyFavorGained=-1/21`；`lunReviewedAtRank=-1/6` | 除注明“成功”外均失败；`pendingAddictionDelta=3` 不被改写；`4/99` 被拒 | 逐值断言 | 范围 0–3（B）；不加其他上限 |
| A-15 | 非法枚举：`phase="POST"/"x"/null`；`line="black"/null`；`opps[i].state="unknown"`；`visit.phase="pre"/"x"`；`inspection.status="x"`；`inspection.result="x"`；`routineReview.result="x"`；`patrolOpp7="enabled"` | 失败 | 逐例断言 | 枚举严格 |
| A-16 | 合法枚举边界：`visit.phase=""/"buy"/"nearness"`；`inspection.result=""`；`routineReview.result=""`；`stashDeliveries` 的 `kind` 分别为 `"L3"/"L5"` | 成功 | 逐例断言 | 不误拒默认值 |
| A-17 | 集合成员非法：`reductionItemIds` 为 `[null]`、`[""]`、`["  "]`、`[1]`、`"not-array"`；`stashDeliveries` 为 `[null]`；`opps` 长度 5/7、含 `null`；**`reductionItemIds` 重复**：相邻重复 `["black_injector","black_injector"]`、非相邻重复 `["a","b","a"]` → 均失败；对照：`["black_injector","pink_alt_injector"]` 不同 ID 成功；`["a"," a"]` 按 Ordinal 不相等（带前导空格仍是非空字符串，不视为重复） | 重复一律失败、`state=null`、不自动去重；不同 ID 正常；失败时不产生半成品状态 | 逐例断言 | 重复=坏档，原文保留 |
| A-18 | 跨字段状态：`rank=5` 但 `opps` 全 `locked`；`line="white"` 且 `addiction=5`；`visit.tierAtArrival` 与 `addiction` 档不一致 | **M1-B 不拒绝**（仅记录为语义不变量；无规格 JSON 校验依据，见 §4.1 第 6 条） | 明确记录“当前接受”；若创作者要求强制则另立规则/测试 | 不擅自增加跨字段约束 |
| A-19 | 解析失败后原文不变（service/codec 分层）：`FakeSaveBackend` 存坏 JSON → `OnGameLoadedNormal` → 观察 `RawText`、`backend.Set` 计数；再调用 `TrySave` | `RawText` 与坏串逐字符相等；`Set` 0 次；`TrySave` 返回 false | 测试断言 + 原串比较 | 保护原始数据 |
| A-20 | `pendingAddictionDelta` 三源语义（R1）上下文化：`visit` 快照含 `purchaseAddiction/contrabandAddiction/overturnAddiction=true` 时 `pendingAddictionDelta=3` 的成功往返与值保持；序列化不把 3 改写成 2；`pendingAddictionDelta` 与 `pendingAddictionReduction` 同时存在时（如 3 与 1）两者独立保留、由结算层处理（M1-B 不结算） | 成功且逐字段相等；无任何截断/合并 | 往返字段断言 | 不提前实现 D-61 结算 |

### B. 坏档保护（主要属 M1-B-3）

| 编号 | 输入 | 预期 | 验证 | 失败保护 |
|---|---|---|---|---|
| B-01 | 加载后读/写（无坏档）；坏档锁定后 `TryMutate` | 正常可改；锁定后拒绝、状态为 null、`Set` 0 次 | 返回值+后端计数 | 锁定不可被绕过 |
| B-02 | 坏档锁定后 `TrySave` 多次 | 每次 false；`Set` 0 次；原文不变 | 同上 | 禁止覆盖 |
| B-03 | `backend.Get` 抛异常 / `backend.Has` 抛异常 | 服务捕获、记错误、进入锁定、不写；不抛出到调用方 | 注入异常 FakeBackend | 读失败不当空档 |
| B-04 | 损坏内容在锁定后随便再次触发 `OnGameLoadedNormal`（仍读到坏串） | 仍锁定、原文不变、无写入 | 连续调用 | 重复事件不覆盖 |
| B-05 | “强制重置”入口 | M1-B **不提供**任何重置/清除坏档 API；无授权路径可覆盖 | 接口清单/反射核查（无方法可调用） | 避免误用；留 M1-C 二次确认 |
| B-06 | `backend.Set` 抛异常（正常保存时） | `TrySave` false、`RawText` 不变、`Dirty` 保持 true、记错误；不抛出 | 注入异常 | 不假装保存成功 |

### C. 会话隔离与事务式修改（M1-B-2 / 3）

| 编号 | 输入 | 预期 | 验证 | 失败保护 |
|---|---|---|---|---|
| C-01 | 正常加载后以当前 `token` 调 `IsTokenCurrent` / `TryCopyState` / `TryMutate` / `TrySave` | 均成功；写入键恰为 `plot_expansion_lun`/`lun_state_v1`（Fake 按 `ns:key` 模拟） | 断言+后端记录 | 正常路径基线 |
| C-02 | 空 token / 伪造代次 / 伪造 runID / 不同 store 引用 | `IsTokenCurrent=false`；`TryMutate`/`TrySave` 拒绝、无写入、状态不变 | 逐例断言 | 令牌三要素缺一不可 |
| C-03 | 会话 1 取 token A → `OnNewGameStarted` → 用 A 调 `TryMutate`/`TrySave` | 拒绝；新游戏状态为默认值；`Set` 0 次（若未成功保存） | 断言 | 旧会话不能写新档 |
| C-04 | 会话 1 token A → `OnGameLoadedNormal` 另一 fake store（不同引用/不同 runID；以及相同 runID 不同引用；相同引用不同 runID） | A 全部失效；新会话状态来自新 store；A 写入被拒 | 三种组合分别测试 | 换档防串档 |
| C-05 | 延迟旧回调模拟：捕获 token A → 新会话建立 → 调用 `TryMutate(A, …)` 与 `TrySave(A, …)` | 均 false；新会话状态/存储完全未变；日志记录拒绝原因 | 断言 | 不靠调用方“记得检查” |
| C-06 | `Shutdown()`（模拟 `OnDisable`）→ 旧 token 调 `IsTokenCurrent`/`TryMutate`/`TrySave` | 全 false；`Set` 0 次；无自动写档；`Shutdown` 再次调用幂等 | 断言 | 停用不保存 |
| C-07 | 重复 `OnGameLoadedNormal` 两次 / 重复 `OnNewGameStarted` 两次 | 代次每次 +1；每次旧 token 失效；状态重置/重读正确；无异常无多余写入 | 断言 | 重复生命周期不叠加 |
| C-08 | 新游戏空 runID：`OnNewGameStarted`（store.runID=""）→ token A → 模拟 `InitialSave` 后 store.runID="GUID" → 重新取 `CurrentToken`（或带 A 调用） | 带 A 的调用被拒；取新 token 后 `TrySave` 成功；`RawText`/写入为默认状态；不会带入旧数据 | 断言 | 空 runID 过渡期安全 |
| C-09 | 事务式 `TryMutate` 异常：`mutate` 抛异常；或 `mutate` 把 `favor` 改成 101；或设 `exposure=0.3` | `TryMutate` 返回 false；原 `State` 逐字段未变；`Dirty` 未变；`backend.Set` 0 次 | 比较修改前后状态快照 | 半成品修改被丢弃 |
| C-10 | 事务式 `TryMutate` 成功：多次字段修改后 `TrySerialize` 校验通过 | 返回 true、新状态生效、`Dirty=true`；未写存储直到 `TrySave` | 断言 | 只有全成功才替换 |
| C-11 | `TryCopyState` 返回副本修改后 | 正式 `State` 不受影响 | 修改副本再核对 | 防止外部直接改内部状态 |
| C-12 | 无局 / 主菜单：`getStoreOrNull()` 返回 null 时调用 `OnGameLoadedNormal` / `OnNewGameStarted` / `TrySave`（带旧 token） | 不抛异常、backend 零调用、返回 false/日志“请先进入存档” | Fake store=null | 主菜单安全 |
| C-13 | 旧 `PlayerStore` 回主菜单模拟：store 置空后再恢复新 store（新引用） | 旧 token 始终 false；新会话重建后才可操作 | 断言 | ResetData 场景 |
| C-14 | **持久化语义与报告口径**：FakeBackend 记录 `Set` 调用并维护“内存字典”与模拟“磁盘快照”两份（`Set` 只改内存，不触碰磁盘快照）；正常状态调 `TrySave` 成功后观察返回值、`Dirty`、日志文本、Fake 内存/磁盘 | `TrySave=true`、`Dirty=false`、内存字典含新 JSON、**模拟磁盘快照未变**；服务返回/日志仅表述“已写入当前存档对象（待游戏保存落盘）”，日志不含“磁盘成功/落盘成功/已持久化”等字样；测试报告注明“仅验证到内存 `modData` 写入，落盘与重读归 M1-C” | 断言返回值/`Dirty`/日志文本/Fake 两快照差异 | 不把内存写入当磁盘保存；不新增自动保存/不改游戏保存流程 |

### D. MOD 数据隔离（离线可模拟部分；真实机制需 M1-C/独立测试 MOD）

| 编号 | 输入 | 预期 | 验证 | 失败保护 |
|---|---|---|---|---|
| D-01 | `FakeSaveBackend` 按 `ns + ":" + key` 存储：写入 `plot_expansion_lun:lun_state_v1` 一份 JSON，再写入另一 MOD 的 `other_mod:lun_state_v1` 含同名 `"schema"` 字段 JSON | 两条键各自独立；读回各自原文；互不覆盖 | 字典断言 | 模拟官方拼接语义 |
| D-02 | 另一 MOD 的 JSON 同样含 `schema/visit/favor` 字段与不同取值 | 我们的 codec 只解析自己的串；互不影响 | 往返断言 | JSON 字段名不跨 MOD 共享 |
| D-03 | 相同 key 名不同 namespace；同 namespace 不同 key 名 | 键不同，互不覆盖 | 字典断言 | 命名空间+键双层 |
| D-04 | 真实 `ModHelper` / `PlayerStore.modData` 行为与独立第三方测试 MOD | **离线不能验证**；M1-C 或独立测试 MOD 实测：两个 MOD 用相同 JSON 字段名/相同 key 名不会串档 | 待 M1-C 记录 | 标明未验证，不写成已确认事实 |

---

## 7. 预计文件修改清单（编码时；本轮均未改）

| 路径 | 操作 | 内容 |
|---|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 修改（M1-B-1） | 新增顶层 `LowPotencyFeedbackPending`；全部属性加 `[JsonProperty]`；按 Q4 仅修正两处过时注释（`:65` “合计最多 +3”、`:71` `item_pink_alt_injector` 文字），不改任何常量/规则/逻辑 |
| `src/PlotExpansion/Core/LunStateCodec.cs` | 新增（M1-B-1） | §4 字段校验、§4.1.1 三层严格解析（`StrictJsonText` 文法扫描 + `JsonTextReader`/`JObject.Load` 纵深防御 + 逐字段校验）、序列化、错误信息 |
| `src/PlotExpansion/Core/SaveSessionGuard.cs` | 新增（M1-B-2） | `SaveSessionToken`、`SaveSessionGuard` |
| `src/PlotExpansion/LunStateService.cs` | 新增（M1-B-3） | 纯逻辑服务（`ISaveBackend` + store/runId/slotId/日志注入）；含事务式 `TryMutate`、`TrySave`、`TryCopyState`、`IsTokenCurrent`、`Shutdown` |
| `src/PlotExpansion/Main.cs` | 修改（M1-B-3） | `ModHelperSaveBackend` 适配器、服务创建、2 个钩子订阅/退订、`Shutdown`、日志；不订阅夜切 |
| `src/PlotExpansion/PlotExpansion.csproj` | 修改（M1-B-1） | 增加 `Newtonsoft.Json` 引用（`Private=false`） |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 修改（M1-B-1） | 链接 4 个源文件；引用 `Newtonsoft.Json.dll`（`Private=true`，`GameDir` 报错检查） |
| `tests/PlotExpansion.Tests/Program.cs` | 修改（M1-B-1/2/3） | 保留现有 10 组 401 条；新增 A/B/C/D 测试组 |
| `tests/reports/m1-b-1/`、`m1-b-2/`、`m1-b-3/` | 新增 | 每批 `report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`；报告必须注明：离线 `src` 层 `TrySave` 仅验证到 `SetModData` 对应接口写入（内存 `modData` 语义），**未验证、也不声称磁盘落盘或重读成功**（归 M1-C 实机） |
| `CHANGELOG.md`、交接文档 | 修改 | 每批完成后追加记录；不提前标 M1-B 完成 |
| 明确不动 | — | `LunRules.cs`（旧 +3 / `item_*` / 无 D-61）、`DebugPanel.cs`、`manifest.xml`、`.gitignore`（已覆盖）、剧情规则/数值、正式存档、部署目录；不实现任何 M2/M4 业务 |

**本阶段禁止范围**：不实现 D-61 业务代码、购买检测/真实 ID/欣快度/毒性、M4 低药效反馈业务、顾客/对话/日程/剧情、M1-C 的 F9 改造/部署/实机验证；不因模型新增字段而顺手写对应剧情行为。

---

## 8. 风险、未解决问题、仍待创作者/ChatGPT 决定的事项

**已由代码/反汇编证实（非实机）**：`ModHelper` 键拼接 `modId:key`、共享字典、按前缀枚举/清理；`PlayerStore.Instance` 懒创建、`HasInstance` 只判空；`ResetData` 清空实例；ES3 `LoadInto("playerStore")` 在 `Init` 之后、`Early` 之前；`OnNewGameStarted` 在 `InitialSave` 之前；`SafeInvoke` 逐处理器捕获；`Newtonsoft.Json` 13.0.0.0 存在；`JsonLoadSettings.DuplicatePropertyNameHandling`（`Error`）存在；`CommentHandling` 仅 `Ignore`/`Load`、默认忽略注释；`JsonTextReader` 接受单引号/无引号属性名与 `NaN`/`Infinity` 字面量、尾随逗号不保证拒绝（均仅用于论证不能只靠 Newtonsoft 默认，需三层防线，见 §4.1.1）。

**第三轮审查已定（不再列为待定）**：`pendingAddictionDelta` 校验 `0–3`（B，R1）；JSON 严格解析四类拒绝机制与独立测试（§4.1.1，R2）；`reductionItemIds` 重复成员直接拒绝（B，R3）；`patrolOpp7` 仅允许 `"disabled"`（B）；不新增 JSON `modId`，沿用 `plot_expansion_lun` + `lun_state_v1`；`OnGameLoadedNormal` 方案与 M1-C 门禁保留；测试工程引用本机 DLL 口径；`visit.phase` 按 U-05 的 `""/buy/nearness`；`visit.kind` 开放字符串；`pendingReport.weekday` 暂仅校验整数。

**仅由反汇编推断 / 需 M1-C 实机验证**：
- ES3 对 public 字段（`modData`/`runID`/`saveSlotId`）的实际恢复效果与默认序列化配置（未反编译 ES3 第三方库本身）；`OnGameLoadedNormal` 时三者确实可用的确认；`OnHandlingNightlyServicesLate` 触发时机与安全性（M1-B 不订阅）；真实 `ModHelper` 与多 MOD 隔离的实机表现（D 组）。
- **持久化链路**：`SetModData` 仅写当前 `PlayerStore.modData` 内存对象（void，无错误返回）→ 落盘依赖游戏自身 `PlayerStore.SaveGame()`/`WriteSlotFile` 流程；`TrySave=true` 与 `Dirty=false` 不证明磁盘已写入；实际“保存 → 退出 → 重新启动/重新加载”后值是否仍在，必须由 **M1-C 实机**验证。
- 离线测试通过不代表真实存档 API/钩子已验证。§4.1.1 的三层实现（`StrictJsonText` 扫描、`JObject.Load` 设置、`reader.Read()` 复查）需在 M1-B-1 离线测试逐项实测确认；测试前视为“设计保证”。

**仍需确认/决定 / 未解决技术问题**：
1. **`pendingReport.weekday` 的取值范围/编号基准**（C）：当前仅校验整数；若确认是 `(day-1)%7` 0–6 或 1–7，再补范围校验与测试。
2. **`visit.phase` 是否还有其他状态值**（除 `buy`/`nearness` 与空串）；若有补充请给出。
3. **`visit.kind`** 保持开放字符串集合（不白名单）；若未来有完整值表再收紧。
4. **`stashDeliveries.poolVersion` / `seed`**（C）：规格未定义含义与取值域，当前仅校验整数；后续里程碑确认后再定范围。
5. **字段名冻结与迁移规则**：`[JsonProperty]` 方案下“只允许随 `schema` 升级新增/迁移，不得重命名或删除”的约定，请确认作为长期纪律。
6. **`reductionItemIds` 重复判定边界**：按 `Ordinal` 精确比较（`"a"` 与 `"a "`/`"A"` 视为不同字符串）；在无物品 ID 白名单前不进行语义归一化。若需大小写/别名归一化请明确物品 ID 规范。
7. **跨字段不变量**：M1-B 维持不做跨字段语义校验（`rank` 与 `opps` 一致性、`line=white` 与 `addiction` 等）；如需强制请作为规格新增条文另行确认。
8. **M1-C 实机门禁**：`OnGameLoadedNormal` 时 `modData`/`runID`/`saveSlotId` 已恢复、新游戏空 `runID` 刷新、`OnHandlingNightlyServicesLate` 是否启用自动保存、多 MOD 实机隔离（D-04），均待 M1-C 实测，不因本轮文档通过而改变。
9. **持久化落盘验证（M1-C）**：按“实际保存 → 退出游戏 → 重新启动并加载同一存档槽”验证 `modData` 中 JSON 仍在且可被 `LunStateCodec` 读回；同时验证未保存退出/崩溃时不误称已保存。M1-B 不新增自动保存、不改保存钩子、不提前实现 M1-C。

---

## 9. 建议的分批编码顺序与验收标准（获批后才开始）

每批均**只做离线编译/测试/报告**：不部署、不启动游戏、不接触存档、不进入 M1-C；每次提交同时提供六项（修改的 `.cs`、GitHub 提交、编译输出、测试输入与实际输出、游戏运行日志（标注“不适用”）、未验证事项）以及 `.cs`/报告直链与 commit 链接。

| 批次 | 范围 | 验收标准 |
|---|---|---|
| **M1-B-1 · 模型与编解码** | `LunState.cs`（新增字段 + `[JsonProperty]` + 按 Q4 修两处注释）；`Core/LunStateCodec.cs`（含 `StrictJsonText`）；`PlotExpansion.csproj` 与测试工程引用/链接；A 组测试 | 两工程编译 0 警告 0 错误；原有 10 组 401 条全过 + A 组全过；键集合/全字段往返/默认值/fail-closed 未知字段/schema/根类型/null/越界/枚举/集合/原文不变均覆盖；**A-09a–A-09e 各自独立证明重复键/注释/尾随逗号/根后内容/非 JSON 方言被拒；A-14 证明 `pendingAddictionDelta` 仅 `0–3`、3 不被改写、4/99 被拒；A-17 证明重复 `reductionItemIds` 被拒且不自动去重；A-20 证明三源临时记录 3 往返不变**；未改 `Main.cs`/`DebugPanel.cs`/`LunRules.cs`；未部署 |
| **M1-B-2 · 会话守卫** | `Core/SaveSessionGuard.cs`；C 组中令牌/代次/引用/空 runID 过渡（纯 guard 部分）测试 | 编译 0/0；`IsCurrent` 全部条件正反用例通过；`BeginSession`/`Invalidate` 代次单调、旧令牌失效；未接线钩子、无部署 |
| **M1-B-3 · 服务与接线** | `LunStateService.cs`；`Main.cs` 适配器 + 2 钩子订阅/退订 + `Shutdown`；B/C/D 服务级测试；`tests/reports/m1-b-3/` | 编译 0/0（MOD `-p:SkipModInstall=true`）；全量测试 PASS（401 + 新增）/FAIL 0；静态核查 `Main.cs` 仅 2 钩子、`OnDisable` 不写档、`TryMutate` 事务式、坏档无覆盖入口、未知字段拒绝；**C-14 证明日志/报告只声明“写入当前存档对象（内存 modData）”、不宣称落盘；报告显式列“未验证：磁盘持久化/重读（M1-C）”**；未部署；普通 commit + push；交 ChatGPT 审查与创作者验收 |

---

## 10. 汇报与链接口径

- 自本轮起，每次任务完成后向创作者发回**提交记录网址**（commit URL）；代码提交批次同时按六项汇报并附修改 `.cs` 与测试/编译报告直链。
- 持久化口径：任何汇报/报告/日志不得把 `TrySave` 的“写入当前存档对象（内存 `modData`）”表述为“已保存到磁盘/落盘成功/持久化验证通过”；磁盘落盘与重读一律标为 **M1-C 待验证**。
- 本轮（仅文档修订）六项中：修改的 `.cs` = 无（仅文档）；编译输出 = 不适用（未编译）；测试 = 不适用（未运行）；游戏运行日志 = 不适用（未部署未启动）；未验证 = M1-B 全部代码与实机项（含磁盘持久化）。
