# M1-B 实施前技术核查与详细实施方案（待创作者审查）

> 生成日期：2026-12-25（Asia/Shanghai）
> 仓库基线：`main` @ `317d878`（`docs: clarify lowPotencyFeedbackPending ownership for M1-B`）；M1-A rev2 代码基线仍为 `0b6ad2c`
> 状态：**仅调研、设计与方案汇报；未批准、未开始编码**。本文档中的实现方案、字段校验边界、接口命名、分批建议均为**小D的技术建议**，不是创作者已确认规则；需创作者逐项审查批准后才可编码。
> 本文档不改变任何已定稿剧情规则、数值、公式；不改变 M1-A rev2 已验收结论。
> 本轮未修改任何 `.cs`、测试程序、工程配置或 `manifest.xml`；未编译、未运行测试、未部署、未启动游戏、未接触存档。游戏内部署仍是 M0 版 DLL（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`）。

---

## 0. 本次任务与资料读取范围

- 任务：M1-B（状态持久化、JSON 编解码、坏档保护、会话防串档）实施前技术核查与详细实施方案；只做调查、设计和方案汇报，不改代码。
- 已读文档（以当前 GitHub `main` 为准）：
  - `docs/PROJECT-HANDOFF.md`
  - `docs/HANDOFF-小D.md`
  - `docs/plans/m1-implementation-plan.md`
  - `docs/specs/len-v0.1-implementation-spec.md`（§4.1、§5.1、§6.2、§7–§11、U-01 等）
  - `docs/systems/variables.md`
  - `docs/decisions/decisions.md`（D-01–D-61、O 列表、撤回表）
- 已读代码与工程：`Core/LunState.cs`（216 行）、`Core/LunRules.cs`（635 行）、`Main.cs`（63 行）、`DebugPanel.cs`（84 行）、`PlotExpansion.csproj`、`manifest.xml`、`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`tests/PlotExpansion.Tests/Program.cs`（1067 行，10 组测试）、`.gitignore`。
- 技术核查方式（只读，未启动游戏）：
  - 用 `dnfile` 读取 `Assembly-CSharp.dll`、`Newtonsoft.Json.dll` 元数据并反汇编目标方法（`ModHelper.*ModData*`、`PlayerStore.*`、`ModHook.*`、`EmporiumEntry.Start`、`NewGameData.*` 等）；
  - 哈希核对游戏内已部署 DLL 与 `Newtonsoft.Json.dll`；
  - 未重新编译或运行现有 401 条离线测试（按本次任务约束）。

---

## 1. 环境与当前代码基线核查

| 项 | 核查结果 | 证据 |
|---|---|---|
| 分支 / HEAD | `main` @ `317d878` | `git log --oneline -1` |
| 与远端关系 | 与 `origin/main` 一致；工作区干净（无已跟踪改动；3 份设定/规格工作副本按既有约定不入库） | `git status -sb`、`git fetch origin` |
| 本地工作仓库 | 新工作区 `Plot-Expansion/`（用户复制自旧窗口工作区） | 目录实存 |
| .NET SDK | `10.0.405`（`C:/Users/garsbary/.dotnet`） | `dotnet --version` |
| `local.props` | 存在（`src/PlotExpansion/local.props`，`GameDir` 指向本机游戏目录；不入库） | 文件实存 |
| 游戏版本记录 | 1.0.1.5（Steam buildid 27316719；以 `tests/test-log.md` M0 记录为准） | 文档既有记录；本轮未启动游戏 |
| 当前部署 | 游戏 `Mods/PlotExpansion/PlotExpansion.dll` 7,680 字节，SHA256 `81e6524e…60c46` = **M0 版 DLL** | 哈希核对 |
| `Newtonsoft.Json.dll` | 游戏 `Managed` 目录内存在，691,712 字节，程序集版本 `13.0.0.0` | 元数据读取 |
| 工程引用现状 | MOD 工程只引用 `Assembly-CSharp` / `UnityEngine` / `UnityEngine.CoreModule`（均 `Private=false`）；**未引用 Newtonsoft.Json** | `PlotExpansion.csproj` |
| 测试工程现状 | `net10.0` 控制台；只链接 `Core/LunState.cs`、`Core/LunRules.cs`；不引用任何游戏 DLL / Newtonsoft | `PlotExpansion.Tests.csproj` |
| M1-A rev2 状态 | 代码基线 `0b6ad2c`：ChatGPT 独立代码审查通过、创作者正式验收通过（离线 401 PASS / 0 FAIL、编译 0 警告 0 错误，为既有报告记录；本轮未重跑）；**未接入 `Main.cs`、未部署、未实机验证** | 交接文档与既有报告 |
| M1-B | **尚未开始**；`LunStateCodec` / `SaveSessionGuard` / `LunStateService` 均不存在 | 文件系统 + `git ls-files` |

### 1.1 M1-A rev2 当前代码实际包含什么

- `Core/LunState.cs`：纯数据模型与常量（`CurrentSchema=1`、`OpportunityCount=6`、`DefaultPatrolOpp7="disabled"`），不含 JSON 映射特性、不访问游戏对象。
- `Core/LunRules.cs`：纯函数规则层（成瘾档/每日增量、越界与触发、每日 tick 去重、好感、成瘾增减与结算、警衔/机会、服务/越权查表）。**仍是旧口径**：`MaxAddictionGainPerVisit = 3`、治疗常量 `item_black_injector` / `item_pink_alt_injector`；不含 D-61 每周 +2、真实裸 ID 修正、2026-12-25 购买/检测/低药效反馈/毒性死亡逻辑。
- `Main.cs` / `DebugPanel.cs`：仅 M0 日志 + F9 面板 3 个按钮；**未订阅任何 `ModHook` 生命周期钩子**；无存档读写。
- `tests/PlotExpansion.Tests/Program.cs`：10 组离线测试（旧口径规则），既有报告 401 PASS。**不含任何 JSON / 会话守卫 / 服务测试**。

### 1.2 当前状态模型与正式规格 §5.1 的差异

| 项目 | 规格 §5.1 | `LunState.cs` 现状 | 差异 |
|---|---|---|---|
| 顶层字段（27 个） | schema、phase、line、favor、addiction、exposure、frozenUntilDay、lastExposureTickDay、rank、opps、pendingReport、lastVisitDay、visit、pendingAddictionDelta、pendingAddictionReduction、thanksPending、**lowPotencyFeedbackPending**、inspectionReplaceArmed、evidenceRemoveDay、stashDeliveries、contrabandTotal、inspection、routineReview、reviewFlags、patrolOpp7、deathPending、lunDead | 26 个；默认值（`schema=1`、`phase="pre"`、`line=""`、数值 0 / 0.0、`pendingReport/visit/inspection/routineReview/reviewFlags=null`、`stashDeliveries=[]`、`opps`=6×`locked/0`、`patrolOpp7="disabled"`、bool=false）全部一致 | **缺顶层 `lowPotencyFeedbackPending`（bool，默认 false）**；M1-B 必须补入模型与编解码 |
| `visit` 子对象（13 字段） | day、kind、phase、rankAtArrival、tierAtArrival、favorAtArrival、serviceUsed、contrabandUsed、purchaseAddiction、contrabandAddiction、overturnAddiction、reductionItemIds、weeklyFavorGained | 全部存在，默认一致（`reductionItemIds=[]`） | 无缺失 |
| `stashDeliveries` 元素 | kind、deliverDay、poolVersion、seed | 存在 | 无缺失 |
| `inspection` 对象 | triggeredDay、paperDay、auditorDay、status、result、bountyPaid | 存在；默认 `"none"` / `""` / `false` | 无缺失 |
| `routineReview` 对象 | scheduledDay、done、result、applied | 存在 | 无缺失 |
| `reviewFlags` 对象 | lunReviewGood、lunReviewWarn、lunReviewedAtRank | 存在 | 无缺失 |
| JSON 字段名映射 | 字段名与 §5.1 一致 | 完全没有 | M1-B 补 `[JsonProperty]` 或 codec 手写映射（待定 Q3） |
| 过时注释 | 现行规则为裸 ID 与 D-61 每周 +2 | `LunState.cs:65` 注释“合计最多 +3”；`:71` 注释 `item_pink_alt_injector` | 仅注释文字、无行为影响；是否顺手修正待定 Q4 |
| 规则层旧常量 | 属后续批次（M4 前修 ID；D-61 另行获准） | `LunRules.cs` 仍旧 `+3` 与 `item_*` | **不属 M1-B 范围，本次不动**，仅登记 |
| `.gitignore` | 原计划要求补 `tests/**/bin/`、`tests/**/obj/` | 已存在（第 14–17 行） | 原计划该项已过期，M1-B 无需再改 |

---

## 2. API 与生命周期核查证据（反编译 `Assembly-CSharp.dll`）

> 以下均为只读反汇编结论；游戏内实际触发时机仍需 M1-C 实机日志确认。

### 2.1 存档接口（`ModHelper`）

| 成员 | 反汇编行为 | 结论 |
|---|---|---|
| `ModHelper.SetModData(string modId, string key, string value)`（public static） | 调 `ModDataStore(true)`；返回 null 直接返回；否则写 `PlayerStore.ModData()[modId + ":" + key] = value ?? ""` | 无局时只 `Debug.LogWarning`，**不写入**；键最终为 `plot_expansion_lun:lun_state_v1` |
| `ModHelper.GetModData(string modId, string key, string fallback)` | `ModDataStore(false)`；null 或键不存在 → 返回 `fallback` | 无局返回 fallback，不警告 |
| `ModHelper.HasModData(string modId, string key)` | 无 store → `false`；否则 `ContainsKey(modId + ":" + key)` | 无局返回 false |
| `ModHelper.RemoveModData(...)` | 无 store → `false`；否则 `Remove` | 无局 no-op |
| `ModHelper.ModDataStore(bool warnIfUnavailable)` | `PlayerStore.Instance?.ModData()`；为 null 且 `warn=true` → `Debug.LogWarning("[ModHelper] Mod data is only available while a run is loaded")` | 主菜单调用 `SetModData` 只告警不写 |
| `ModHelper.ModDataKey(modId, key)` | `modId + ":" + key` | 命名空间与键以冒号拼接 |

### 2.2 `PlayerStore` 会话与字段

| 项 | 反汇编事实 | 设计含义 |
|---|---|---|
| `PlayerStore.Instance`（public static 属性） | `get_Instance` 在静态字段为 null 时**会 `new PlayerStore()`** 并 `Debug.Log("A new PlayerStore has been created")` | **禁止用 `PlayerStore.Instance == null` 探测是否在局内** |
| `PlayerStore.HasInstance` / `IsInstanceExist()`（均 public static） | 只判断静态字段是否为 null，不创建 | 服务取当前 store 应使用 `HasInstance ? Instance : null` |
| `PlayerStore.ResetData()`（public static） | 仅 `instance = null`；调用点：`<MainMenuWithAnalytics>d__28.MoveNext`（同处还调 `EmporiumEntry.ResetData`、`StoreStation.ResetData`） | 回主菜单后旧实例清空，旧令牌引用校验失效 |
| `runID`（public 实例字段，string） | 构造函数初始化为 `""`；仅在 `PlayerStore.InitialSave` 中由 `Guid.NewGuid().ToString()` 赋值 | **新游戏 `OnNewGameStarted` 时 runID 仍为空**；生成 GUID 在 `InitialSave` |
| `saveSlotId`（public 实例字段，int） | `InitialSave` 中由 `SaveFiles.NextFreeSlotId` 赋值 | 同样晚于 `OnNewGameStarted` |
| `modData`（public 实例字段，`Dictionary<string,string>`） | 构造函数新建；`ModData()` 为 null 时懒建；仅 `ModData()` 与 `.ctor` 直接引用该字段 | 存档数据挂在本局 `PlayerStore` 上 |

### 2.3 钩子调用点与顺序

| 事件 | 触发位置（IL 偏移） | 顺序结论 |
|---|---|---|
| `ModHook.OnNewGameStarted`（`Action<string>`） | `NewGameData.GivePerkStartingItems +0x00C2`；后者由 `NewGameData.HandleInitialItem` 调用；`HandleInitialItem` 由 `EmporiumEntry.AddStartingItem` 调用 | `EmporiumEntry.Start`：`0C6C StartNewGame` → `0C71 HandleNewGamePerkBeforeItems` → `0C77 AddStartingItem`（内触发 `OnNewGameStarted`）→ `0C86 HandleNewGamePerk` → `0C90 InitialSave`（才生成 runID） |
| `OnGameLoadedInit` | `PlayerStore.LoadGame +0x0083`（文件存在性检查后、读档前） | LoadGame 第 1 个模组钩子 |
| `OnGameLoadedEarly` | `PlayerStore.LoadGame +0x0128` | 第 2 个 |
| `OnGameLoadedNormal` | `PlayerStore.LoadGame +0x0215` | 第 3 个；随后仍继续 Decode 库存等步骤 |
| `OnGameLoadedLate` | `PlayerStore.LoadGame +0x0624`（`AutosaveHelper.OnGameLoaded` 之后） | 最后一个 |
| `OnHandlingNightlyServicesLate` | `PlayerStore.EndNight +0x020B`（`Early +0x018D` → 各 `Handle*` 之后） | 日切末尾 |
| `OnWakingUpEarly` | `StartOfDayUIManager.OpenUI +0x0000` | 仅记录，M1-B 不订阅 |
| 调用入口顺序 | `EmporiumEntry.Start`：`0C1A/0C1F` 取实例并 `LoadGame`；`0C67/0C6C` 走新游戏 `StartNewGame`；`0C90 InitialSave` | 读档/新游戏由 `EmporiumEntry.Start` 分流 |
| 事件派发 | `Fire*` 均调 `ModHook.SafeInvoke(name, delegate)`：遍历 `GetInvocationList()` 逐个 `Invoke`，每个处理器各自 `catch` 后 `ModHook.LogHandlerError(name, handler, ex)` | 单个处理器异常不打断其他处理器与读档流程；本模组仍要求处理器自行 try/catch 不抛 |
| 订阅/退订 | 标准静态事件（`add_*`/`remove_*` 做 `Delegate.Combine`/`Remove`） | 必须成对 `+=`/`-=`；`OnEnable` 重复调用需防重复订阅 |

**尚不能从 IL 完全确认的事项**：`runID` / `saveSlotId` / `modData` 的恢复相对 `OnGameLoadedNormal` 的精确时点（`LoadGame` 内部还原步骤未能完全映射到字段写入），列为 M1-C 实机核实风险（若 Normal 时不可用，退到 `OnGameLoadedLate`，不双订阅）。

---

## 3. 需要创作者决定的问题（未确认前按保守“建议”处理）

| 编号 | 待确认问题 | 小D建议（非已确认） |
|---|---|---|
| Q1 | JSON 未知字段处理 | **拒绝为失败**（fail-closed，避免拼写错误静默丢字段；版本演进靠 `schema` 升级/迁移）；若希望未来新档旧读则改为忽略 |
| Q2 | 规格未写明的校验边界 | `pendingReport.weekday` ≥0（或 0–6？）；`visit.phase` 仅允许 `""/"pre"/"post"`；`visit.kind` 仅要求非 null 字符串；`stashDeliveries.kind` 仅 `"L3"/"L5"`；`patrolOpp7` 仅 `"disabled"`；`reviewFlags.lunReviewedAtRank` 0–5；`weeklyFavorGained` 0–20；`pendingAddictionDelta` 只判 ≥0 不设上限；不校验跨字段不变量（`rank` 与机会数、`line=white` 与 `addiction` 等） |
| Q3 | 映射方式 | `LunState` 属性加 `[JsonProperty]`（字段名集中）；codec 反序列化仍手写 JToken 严格校验。备选：模型零依赖、codec 内全手写映射 |
| Q4 | 是否顺手修正 `LunState.cs` 两处过时注释（“合计最多 +3”、`item_pink_alt_injector`） | 仅改注释文字、不动任何逻辑/常量；若要求严格零触碰可保持原样 |
| Q5 | 服务分层 | `LunStateService` 做成纯逻辑类（注入 `ISaveBackend`、store/runID/slotId 访问器与日志回调），`Main.cs` 提供 `ModHelper`/`PlayerStore` 适配器与钩子订阅；便于离线测试覆盖坏档/令牌/Disable/重复事件 |
| Q6 | M1-B 是否预先提供 `TryMutate` / `IsTokenCurrent` 两个服务入口（不接 F9 界面） | 提供；仅供 M1-C 与离线单测调用 |
| Q7 | 测试工程引用本机游戏 `Managed` 目录的 `Newtonsoft.Json.dll`（仅复制到被忽略的测试 `bin/`） | 接受；DLL 不入库，换机需 `local.props`/`GameDir` |

---

## 4. 建议的模块设计与调用关系

> 以下均为草案设计，待批准后实施；不改变已定稿规则数值。

### A. `LunState` 与 `LunStateCodec`

**模型改动**：
- `LunState` 新增顶层 `public bool LowPotencyFeedbackPending { get; set; }`（默认 `false`）。
- **只做模型与编解码**；不实现购买触发、下次来访台词反馈与清理（M4）；不放进 `visit`。
- 建议给全部属性加 `[JsonProperty("...")]` 固定 JSON 字段名（或按 Q3 备选做 codec 手写映射）。
- `LunState.cs` 内两处旧口径注释按 Q4 决定是否修正。

**`TrySerialize(LunState state, out string json, out string error)`**：
1. `state == null` → 失败。
2. 先用与反序列化共用的字段校验器校验内存状态（范围、枚举、步长、集合）；非法状态拒绝序列化，避免写坏档。
3. `JsonConvert.SerializeObject`：`Formatting.None`、`NullValueHandling.Include`（`null` 对象字段也写出，便于往返与差异核对）；固定字段名。
4. 失败时 `json=null`，不改变任何存储内容，不修改 `state`。

**`TryDeserialize(string json, out LunState state, out string error)`**：
1. `null` / 空串 / 纯空白 → 失败。
2. 用 `JsonTextReader`（`DateParseHandling.None`、`FloatParseHandling.Double`、设置合理 `MaxDepth`）+ `JObject.Load`（`DuplicatePropertyNameHandling.Error` 拒绝重复键）；拒绝注释、尾随逗号、根对象之后多余内容。
3. 根必须是对象；按白名单逐字段处理：**未知字段失败**（待 Q1）；缺失字段取 §5.1 默认值（旧档兼容）。
4. 严格类型检查（不接受 Newtonsoft 宽松转换：`"5"` 不算 int、`5.0` / `1.5` 不算 int、字符串不算 bool）。
5. 逐字段规则（建议）：

| 字段 | 校验 | 缺失时 |
|---|---|---|
| `schema` | 整数且 `== 1` | `1` |
| `phase` | `"pre"` / `"post"` | `"pre"` |
| `line` | `""` / `"white"` / `"grey"` | `""` |
| `favor` / `addiction` / `rank` | 整数 `0–100` / `0–12` / `0–5` | `0` |
| `exposure` | 数值（非 NaN/∞），`0–30`，且为 `0.5` 整数倍（`v*2` 为整数，容差 1e-9） | `0.0` |
| `frozenUntilDay` / `lastExposureTickDay` / `lastVisitDay` / `evidenceRemoveDay` / `contrabandTotal` / `pendingAddictionDelta` / `pendingAddictionReduction` | 整数且 `≥ 0` | `0` |
| `thanksPending` / `inspectionReplaceArmed` / `deathPending` / `lunDead` / `lowPotencyFeedbackPending` | 布尔；显式 `null` 失败 | `false` |
| `opps` | 数组且长度**恰为 6**；每项为非 null 对象：`state ∈ {locked,open,done,missed}`、`day` 整数 `≥ 0` | 6×`{locked,0}` |
| `pendingReport` | 允许 `null`；对象：`oppId` 整数 `1–6`、`weekday` 整数 `≥ 0` | `null` |
| `visit` | 允许 `null`；对象：`day ≥ 0`、`kind` 非 null 字符串、`phase` 字符串（Q2）、`rankAtArrival 0–5`、`tierAtArrival 0–3`、`favorAtArrival 0–100`、布尔字段、`reductionItemIds` 非 null 数组且元素为非空字符串、`weeklyFavorGained 0–20` | `null` |
| `stashDeliveries` | 非 null 数组；元素非 null 对象：`kind ∈ {"L3","L5"}`、`deliverDay ≥ 0`、`poolVersion ≥ 0`、`seed` 整数 | `[]` |
| `inspection` | 允许 `null`；对象：三 day `≥ 0`、`status ∈ {none,paper,auditor,done}`、`result ∈ {"",pretty,barely,fail,betray}`、`bountyPaid` 布尔 | `null` |
| `routineReview` | 允许 `null`；对象：`scheduledDay ≥ 0`、`done` 布尔、`result ∈ {"",good,neutral,warn}`、`applied` 布尔 | `null` |
| `reviewFlags` | 允许 `null`；对象：两布尔、`lunReviewedAtRank 0–5` | `null` |
| `patrolOpp7` | 仅允许 `"disabled"`（Q2） | `"disabled"` |

6. 嵌套对象内部缺失字段取该子对象默认值；显式 `null` 只允许在规格标注“对象/空”的 5 个顶层对象（`pendingReport`、`visit`、`inspection`、`routineReview`、`reviewFlags`）；`opps` / `stashDeliveries` / `reductionItemIds` 的 `null` 失败（默认是空数组/固定数组而非 null）。
7. 全部校验通过后**新建** `LunState` 填充返回；任何一步失败：`state=null`、返回 `false`、`error` 带字段路径（如 `visit.reductionItemIds[2]: 元素必须是非空字符串`）。
8. **不修改输入文本**：codec 不接触存储；service 失败时原样保留 `rawText`。
9. 不做跨字段不变量校验（`rank` 与已完成机会数、`line=white` 且 `addiction=0` 等），避免误锁 F9 可构造的中间态（待 Q2）。
10. `lowPotencyFeedbackPending`：缺失 → `false`；`true` / `false` 往返保留；`null` / 非布尔 → 失败。

### B. `SaveSessionGuard`

建议接口（纯 C#，可离线单测）：

```csharp
public sealed class SaveSessionToken
{
    public long Generation { get; }   // 代次
    public string RunId { get; }      // 绑定时 store.runID（新游戏首次绑定可为空串）
    public int SlotId { get; }        // 仅供日志
    public object Store { get; }      // 游戏侧为 PlayerStore 引用
}

public sealed class SaveSessionGuard
{
    public SaveSessionToken BeginSession(object store, string runId, int slotId);
    public void Invalidate();
    public bool IsCurrent(SaveSessionToken token, object storeNow, string runIdNow);
    public SaveSessionToken Current { get; }
    public long Generation { get; }
}
```

- 令牌字段：**代次 + runID + store 引用**（另加 `slotId` 仅日志用途，不参与身份判定）。
- `IsCurrent(token, storeNow, runIdNow)` 四个条件全部满足才为 true：
  1. `token != null`；
  2. `token.Generation == current.Generation`（内部代次与 `token` 生成时一致）；
  3. `ReferenceEquals(token.Store, current.Store)` 且 `ReferenceEquals(token.Store, storeNow)`；
  4. `string.Equals(token.RunId, runIdNow, StringComparison.Ordinal)`。
- 失效时机：
  - 每次 `OnGameLoadedNormal` → `BeginSession`（代次 +1、替换当前）；
  - 每次 `OnNewGameStarted` → `BeginSession`（代次 +1、替换当前）；
  - `Shutdown`（`OnDisable`）→ `Invalidate`（代次 +1、清空当前）；
  - 回主菜单：`PlayerStore.ResetData()` 已清空实例；后续校验时用 `HasInstance ? Instance : null` 得到 `storeNow=null` → 引用校验失败；重进新档/读档再有新 `BeginSession`。
- 旧回调拒绝机制：未来延迟动作/对话回调创建时捕获当时 `SaveSessionToken`；执行任何写状态或保存前调用 `service.IsTokenCurrent(token)`（内部调 guard）；返回 false 则只记日志、不改状态、不写存储。M1-B 只提供入口与测试，不安排真实回调。
- 新游戏空 runID 规则：`OnNewGameStarted` 时 `store.runID==""` → `BeginSession(store, "", slotId)`；首次保存/校验前，若同一 store 引用的当前令牌 `RunId==""` 而 `store.runID` 已变为非空 GUID（`InitialSave` 已执行），service 以同一 store + 新 runID 重新 `BeginSession`（代次再 +1，旧空 runID 令牌作废），再继续。

### C. `LunStateService`

注入依赖（构造函数）：`ISaveBackend`（`Has(ns,key)` / `Get(ns,key)` / `Set(ns,key,value)`）、`Func<object> getStoreOrNull`、`Func<object,string> getRunId`、`Func<object,int> getSlotId`、日志回调（info/warning/error）。
- `Main.cs` 内提供适配器：backend 调 `ModHelper.HasModData/GetModData/SetModData`；`getStoreOrNull = () => PlayerStore.HasInstance ? PlayerStore.Instance : null`；其余读取对应 public 字段。

常量：`ModDataNamespace = "plot_expansion_lun"`、`StateKey = "lun_state_v1"`。

内部状态：`LoadStatus { NotLoaded, Loaded, BadLocked }`、`LunState State`、`bool IsDirty`、`string RawText`、`string LoadError`、`SaveSessionToken CurrentToken`。

**`OnGameLoadedNormal()`（读档完成）**：
1. `store = getStoreOrNull()`；为 null → 日志提示并返回，不读写 backend。
2. `CurrentToken = guard.BeginSession(store, getRunId(store), getSlotId(store))`；清空旧内存状态。
3. `backend.Has(ns,key) == false` → `State = new LunState()`、`Status=Loaded`、`IsDirty=false`、`RawText=null`；**不写回**。
4. 存在 → `raw = backend.Get(ns,key)`；`LunStateCodec.TryDeserialize(raw, out state, out error)`：
   - 成功：接管新状态，`RawText=raw`、`Status=Loaded`、`IsDirty=false`；
   - 失败：`Status=BadLocked`、`LoadError=error`、`RawText=raw` 原样保留、`State=null`；**绝不调用 `Set`、不修改存储**。

**`OnNewGameStarted(string arg)`**：
- 取 `store`（null 则记日志返回）；`CurrentToken = guard.BeginSession(store, getRunId(store) ?? "", getSlotId(store))`；
- `State = new LunState()`、`Status=Loaded`、`IsDirty=false`、`RawText=null`；**不读取旧档数据、不写**；参数不用于身份判断。

**`TrySave(out string error)`**（供给 M1-C F9 手动保存；M1-B 不接 UI、不自动调用）：
1. 活跃检查（已 `Shutdown` → 拒绝）；`store=getStoreOrNull()` 为 null → 拒绝“请先进入存档”，不写入。
2. 若当前令牌 `RunId==""` 且 `getRunId(store)` 已非空 → 按 B 节刷新令牌。
3. `guard.IsCurrent(CurrentToken, store, getRunId(store))` 不成立 → 拒绝（记日志）。
4. `Status == BadLocked` → 拒绝（坏档锁定，禁止覆盖）。
5. `Status != Loaded` 或 `State == null` → 拒绝；`LunStateCodec.TrySerialize(State, out json, out error)` 失败 → 拒绝，存储不变。
6. 写前再次校验令牌与 store 一致性 → `backend.Set(ns, key, json)`；成功后 `RawText=json`、`IsDirty=false`；记日志（长度/脏标记）。`SetModData` 为 void、无返回值，以日志与后续读取为准。
7. 不自动重试、不自动覆盖坏档。

**`TryMutate(Action<LunState> mutate, out string error)`**（建议预留 M1-C 修改按钮；M1-B 只做方法与单测）：
- 非活跃 / 未加载 / `BadLocked` / 令牌失效 → 拒绝且状态不变；
- 成功仅改内存、`IsDirty=true`；不写存储。若回调抛异常由服务捕获并保持状态不变（不做半成品提交可用先校验后替换，具体实现在编码批次细化）。

**`Shutdown()`（`OnDisable` 调用）**：
- `guard.Invalidate()`；置非活跃；清空 `State`/store 引用/令牌；**绝不调用 `backend.Set`**；`CurrentToken=null`。

**强制重置**：M1-B 不实现 F9 交互，也不提供可被误用的公开重置入口；锁定状态只能随“不保存退出”自然结束；二次确认强制重置、记录重置前原文与操作日志留待 M1-C。

**与读档时点风险的接口**：若 M1-C 实测 `OnGameLoadedNormal` 时 `modData`/`runID` 尚未恢复，则把订阅改到 `OnGameLoadedLate`（不同时订阅两者）；M1-B 编码按现行计划先接 `OnGameLoadedNormal`，并在报告中标记未实机验证。

### D. `Main.cs` 生命周期接线

- `OnEnable`：保留现有 F9 面板注册；创建 `LunStateService` + `ModHelper` 适配器；`Subscribe()`：
  - `ModHook.OnGameLoadedNormal += service.OnGameLoadedNormal;`（`Action`）
  - `ModHook.OnNewGameStarted += service.OnNewGameStarted;`（`Action<string>`）
- **M1-B 不订阅** `OnHandlingNightlyServicesLate`、`OnWakingUp*`、`OnGenerateCustomer*` 等任何其他钩子；不启用自动保存。
- `OnDisable`：先 `service.Shutdown()`，再 `-=` 两个钩子，移除 F9 面板；日志记录；**不写档**。
- 处理器内部各自 try/catch（即使 `SafeInvoke` 会隔离异常，也不主动抛出），记录 `Log.Warning/Error`。
- 防重复订阅：内部 `hooksSubscribed` 布尔；`OnEnable` 已订阅则跳过；`OnDisable` 幂等。
- 重复事件安全性：每次 `OnGameLoadedNormal` / `OnNewGameStarted` 都 `BeginSession`（代次 +1）、重置内存并重读/重置；旧令牌全部失效。

---

## 5. 预计文件修改清单

| 路径 | 操作 | 内容 |
|---|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 修改 | 新增 `LowPotencyFeedbackPending`（bool，默认 false）与 `[JsonProperty]` 字段名映射（Q3）；是否改旧注释按 Q4 |
| `src/PlotExpansion/Core/LunStateCodec.cs` | 新增 | `TrySerialize` / `TryDeserialize` 及内部校验 |
| `src/PlotExpansion/Core/SaveSessionGuard.cs` | 新增 | `SaveSessionToken`、`SaveSessionGuard` |
| `src/PlotExpansion/LunStateService.cs` | 新增 | 纯逻辑服务（注入依赖，可离线测试） |
| `src/PlotExpansion/Main.cs` | 修改 | 服务/适配器创建、钩子订阅退订、`Shutdown`、日志 |
| `src/PlotExpansion/PlotExpansion.csproj` | 修改 | 增加 `Newtonsoft.Json.dll` 引用（`Private=false`） |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 修改 | 链接 3 个新文件；引用 `Newtonsoft.Json.dll`（测试输出复制，bin 已忽略） |
| `tests/PlotExpansion.Tests/Program.cs` | 修改 | 保留现有 10 组，新增 codec / guard / service 测试组 |
| `tests/reports/m1-b/` | 新增 | `report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt` |
| `CHANGELOG.md`、本方案相关文档 | 修改 | 编码批次完成后追加记录；`tests/test-log.md` 不新增实机条目（M1-B 不实机） |
| 明确不动 | — | `DebugPanel.cs`、`LunRules.cs`、`manifest.xml`、`.gitignore`（已覆盖）、剧情规则/数值、正式存档、部署目录 |

---

## 6. 离线测试计划及预期覆盖

方式：沿用零框架控制台断言（`Check<T>`，逐条打印输入/期望/实际，失败退出码 1）；新增测试组链接 `LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`LunStateService.cs`，引用本机 `Newtonsoft.Json.dll`；service 用内存 `FakeSaveBackend` + 假 store 对象测试，不依赖游戏运行。

| 组 | 输入 / 场景 | 预期结果 |
|---|---|---|
| 1 默认与往返 | 默认状态序列化→反序列化；全字段非默认（`exposure=17.5`、全嵌套对象、`reductionItemIds`、`lowPotencyFeedbackPending=true`、`lastExposureTickDay=23`）往返 | 成功；逐字段一致；JSON 含全部 27 个顶层键与嵌套键名 |
| 2 全字段覆盖 | 27 个顶层字段 + `visit` 13 字段 + 各子对象字段逐一改变→往返 | 每字段至少 1 条断言，无遗漏 |
| 3 缺失字段默认 | `{}`、`{"favor":30}`、缺 `lastExposureTickDay`/`pendingAddictionReduction`/`reductionItemIds`/`lowPotencyFeedbackPending` 的旧档 JSON | 成功并取默认 0 / 0 / `[]` / false；不误判坏档 |
| 4 `lowPotencyFeedbackPending` | 缺失、true、false、null、`"true"`、`1` | 缺失→false；布尔往返；其他失败 |
| 5 非法 JSON | 空串、空白、截断、尾随字符、根为非对象、重复键、注释、尾随逗号 | 失败，`state=null`，error 非空 |
| 6 未知 schema | 0 / 2 / -1 / 1.5 / `"1"` / null | 失败 |
| 7 超范围/类型错误 | `favor=-1/101/1.5/"5"`、`addiction=-1/13`、`exposure=-0.5/30.5/0.3/30.25`、`rank=-1/6`、各 day 负、`pending*=-1`、`weeklyFavorGained=-1/21`、`contrabandTotal=-1` 等 | 全部失败并带字段路径 |
| 8 非法枚举 | `phase="POST"/"x"/null`、`line="black"/null`、`opps[i].state="unknown"`、`visit.phase` 非法、`stash.kind="L4"`、`inspection.status/result` 非法、`routineReview.result` 非法、`patrolOpp7="enabled"` | 失败 |
| 9 非法集合 | `opps` 为 null/长度 5/长度 7/元素 null/非数组；`stashDeliveries` 为 null/非数组/元素 null；`reductionItemIds` 为 null/非数组/含 null/含空串/含数字 | 失败；允许处的显式 `[]` 成功 |
| 10 显式 null 规则 | 标量/布尔字段 null；5 个可空对象 null | 前者失败；后者成功且保留 null |
| 11 序列化失败不改原值 | 状态置 `exposure=0.3` / `favor=101` → `TrySerialize`；service 层 | 返回 false、`json=null`；FakeBackend 未收到 Set，旧串不变 |
| 12 解析失败原文不变 | FakeBackend 预置坏 JSON → 加载 → 尝试保存 | `BadLocked`；`RawText` 与预置串逐字符相等；`Set` 调用 0 次；`TrySave`/`TryMutate` 失败 |
| 13 坏档锁定 | 锁定后反复 `TrySave`/`TryMutate`/重复重新读 | 全部拒绝，原串不变 |
| 14 正常保存闭环 | 无键加载→`TryMutate`→`TrySave`→新 service 读回 | 加载不写；保存 1 次 `Set("plot_expansion_lun","lun_state_v1",json)`；读回一致；dirty 清除 |
| 15 令牌有效/失效 | 正确 token 为 true；错代次 / null 为 false | 符合 `IsCurrent` |
| 16 新游戏/换档防串档 | 会话1 token → `OnNewGameStarted`；会话1 token → `OnGameLoadedNormal` 另一 fake store；不同 runID 同 store；同 runID 不同 store 引用 | 旧 token 全部失效；旧 token 发起的保存/修改被拒且无写入；新游戏为默认状态且未读旧键 |
| 17 新游戏空 runID 刷新 | `OnNewGameStarted`（runID=""）取 token A → store.runID="GUID" → `TrySave` | 自动重签令牌（代次 +1）；token A 失效；保存成功；未带入旧数据 |
| 18 `OnDisable` | 加载取 token → `Shutdown()` → 校验 / `TrySave` / 模拟旧回调 | 均 false；`Set` 0 次；无自动写档 |
| 19 重复生命周期事件 | 连续两次 `OnGameLoadedNormal`、两次 `OnNewGameStarted`、Shutdown 后重启服务再加载 | 代次递增；旧令牌失效；状态正确；无异常；无多余写入 |
| 20 未进档安全 | store 为 null 时调用加载/保存 | 不抛异常、backend 零调用、返回失败与日志 |
| 21 静态核查 | `Main.cs` 无 `OnHandlingNightlyServicesLate` / `OnWakingUp` 订阅；`OnDisable` 不调用 `Set`；`DebugPanel.cs` 未改 | 人工/grep 记录入报告 |

预期：原有 401 条保持通过，新增测试跑出 PASS/FAIL 总数与原始输出；`tests/test-log.md` 不添加实机条目（M1-B 不部署不启动游戏）。

---

## 7. 风险、无法核实事项与未确认清单

**风险 / 未核实**
1. `modData`/`runID`/`saveSlotId` 在 `OnGameLoadedNormal` 前是否已完成恢复未从 IL 完全证明 → M1-C 实机日志核实；必要时退到 `OnGameLoadedLate`。
2. 新游戏 `OnNewGameStarted` 早于 `InitialSave`（IL 已证）→ `runID` 为空；空 runID 令牌刷新方案需 M1-C 实测首存/二存正常。
3. `PlayerStore.Instance` 会懒创建，任何“判空即探测”的写法都会造出假实例 → 必须用 `HasInstance` / `IsInstanceExist()` / `ResetData` 语义。
4. `OnHandlingNightlyServicesLate` 未实测，M1-B 不订阅不自动保存；自动保存是否/何时启用留待 M1-C 实机验证后由创作者决定。
5. Newtonsoft 严格解析细节（重复键、注释、尾随逗号、NaN/∞、深层嵌套）需测试钉死；`Newtonsoft.Json.dll` 存在且版本 13.0.0.0 已确认，但本轮未编译调用。
6. 测试工程依赖本机 `GameDir` 下 DLL，换机需配置 `local.props`/`GameDir`；DLL 不入库。
7. M1-B 完成时游戏内仍无可观察变化（部署仍是 M0 DLL）；任何“已保存/已读档”实机结论须等 M1-C。
8. 模型若采用 `[JsonProperty]` 会使 `Core/LunState.cs` 依赖 Newtonsoft（同一程序集引用；测试工程同步引用）；若要求 Core 零外部依赖则按 Q3 备选改为 codec 内映射。

**仍需创作者的既有待确认项（不属本次新问题）**：T-16 五项、T-15 精确欣快度=0/毒性=0 读取、R-01–R-07 等，均不阻断 M1-B。本次新增待确认：见 §3 Q1–Q7。

---

## 8. 建议的分批编码顺序与每批验收条件

以下每批均**只到离线测试与报告**：不部署、不启动游戏、不接触存档、不进入 M1-C；每批产出实际 `.cs`、对应 GitHub 提交、编译输出、测试输入与实际输出、游戏运行日志（不适用时明确写“不适用”）、未验证事项。

| 批次 | 范围 | 验收条件 |
|---|---|---|
| M1-B-1 模型与编解码 | `LunState.cs` 加字段/映射；`Core/LunStateCodec.cs`；测试工程引用 Newtonsoft 并链接新文件；第 1–11 组测试 | 两工程编译 0 警告 0 错误；原有 401 条通过 + 新增 codec 断言全通过；未改 `Main.cs`/`DebugPanel.cs`/规则层；未部署 |
| M1-B-2 会话守卫 | `Core/SaveSessionGuard.cs`；第 14–16、18 组（guard 部分）测试 | 编译 0/0；代次/runID/store 引用三类失效与空 runID 刷新逻辑单测通过；无钩子接线、无部署 |
| M1-B-3 服务与接线 | `LunStateService.cs`；`Main.cs` 适配 `ModHelper`/`PlayerStore.HasInstance`、订阅退订、`Shutdown`；第 12–21 组测试；`tests/reports/m1-b/` 报告 | 编译 0/0（MOD 用 `-p:SkipModInstall=true`）；全量离线测试 PASS（401+新增）/ FAIL 0；静态核查 `Main.cs` 仅订阅 2 个钩子、`OnDisable` 不写档；未部署、游戏内仍是 M0 DLL；普通 commit + push 后交 ChatGPT 审查与创作者正式验收 |

---

## 9. 汇报口径（自本方案提交起执行）

创作者要求：以后每次提交代码都要同时提供以下六项，且不只是文字报告，实际修改的 `.cs` 与测试结果要一起推送到 GitHub：

1. 修改的 `.cs` 文件（实际文件随提交入库）；
2. 对应 GitHub 提交（commit）；
3. 编译输出；
4. 测试输入与实际输出；
5. 游戏运行日志（未启动游戏则明确写“不适用”，不得伪造）；
6. 尚未验证的部分。

本方案为文档提交（无 `.cs` 改动），上述第 1、3、4、5 项在本次提交中如实标注“不适用（仅文档，未改代码/未编译/未测试/未启动游戏）”。
