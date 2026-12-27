# 伦警官线 v0.1 · M1 实施计划（存档与规则内核）

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](../../tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

> **2026-12-26 状态注记（最新）**：M1-A rev2（`0b6ad2c`）与 M1-B-1（`1cfa80d`）、M1-B-2（`15056b7`）、M1-B-3（最新提交 `fe04d4f`）**均已通过 ChatGPT 代码审查与创作者正式验收**（M1-B-3 于 2026-12-26 验收；M1-B-3 离线测试 920 PASS / FAIL 0，MOD 与测试工程 0 警告 0 错误；M1-A rev2 离线 401 PASS / FAIL 0）。**M1-B 已完成代码实现、审查和创作者验收，但尚未进行游戏实机验证**（未部署、未启动游戏、未接触存档）。**M1-C 尚未开始，下一阶段为 F9 调试面板完善、部署和独立测试存档实机验证**；**M2 及后续仍未开始、禁止提前开发**。另：2026-12-26 已提交 M1-C 实施前技术调查与方案 `docs/plans/m1-c-implementation-plan.md`（仅文档，待 ChatGPT 审查与创作者批准；M1-C 仍未获编码/部署/实机批准）。同日方案已修订为 rev2 并原样记录创作者决定：**D-C-1：B**（先只读探查夜切钩子，暂不实现自动保存；探查后另行提交结果由创作者决定）、**D-C-2：B**（`Loaded` 与 `BadLocked` 均可强制重置为默认状态 JSON，重置前快照+原文日志）、**Dirty 重读：B**（仅读内存 `modData`；`Dirty=false` 直接读取、`Dirty=true` 限时同按钮两次点击确认放弃未保存修改）；仍为纯文档，未获编码/部署/实机授权。同日方案再修订为 rev3 并处理审查意见 R1–R4：R1 `BadLocked` 原始 JSON 未必可用——`Has/Get` 异常导致 `BadLocked` 须先只读重试确认存储三态（键不存在/成功读到 null/具体字符串），失败拒绝并保持锁定/原文信息/`LoadError`/`Dirty`/令牌、不写状态键；R2（小D建议，非创作者决定）`Dirty=true` 重置前双段快照（存储原文段 + 内存状态序列化段，分段标记；序列化失败拒绝）；R3 `OnGameLoadedNormal()` 无参，S-105 修正为无存档对象/`Shutdown` 后/无有效令牌入口拒绝；R4 同步测试与风险；仍为纯文档，未获编码/部署/实机授权。
>
> **2026-12-25 状态注记（历史）**：M1-A rev2（`0b6ad2c`）已通过 **ChatGPT 独立代码审查**与**创作者正式验收**（小D报告编译 0 警告 0 错误、离线测试 PASS 401 / FAIL 0；**未实机验证**）。M1-B 当时尚未开始；M1-C 未开始。创作者已确认成瘾度每个自然周累计增加上限为 **+2**（D-61；购买/上缴/越权三源仍独立各 +1，单源 +1、两源 +2、三源全有效仍只 +2；原「三源合计最多 +3」撤回）。**本文为当时（2026-12-24）实施计划/记录，正文中的 +3、旧 `item_*` 写法等仅代表当时实现基线 `0b6ad2c`；现行规则以规格 §5.1、`decisions.md` D-61 与 `variables.md` 为准。本次未修改代码或测试程序，D-61 尚未实现。**
>
> **2026-12-25 晚（M1-B 准备，历史记录）**：已提交 `docs/plans/m1-b-pre-implementation-review.md`（M1-B 实施前技术核查与详细实施方案；Q1–Q7 已在 rev2 处理，rev3 按审查定点修订 `pendingAddictionDelta` 0–3、JSON 严格解析三层防线、`reductionItemIds` 重复拒绝；其余待定项见该文档 §8）。**该方案随后获准并已在 M1-B-1/2/3 实施、审查与验收完成（见顶部 2026-12-26 状态注记）**；本文档仍保留 M1-A/B/C 分批计划与既有记录，不改变已确认的技术方案和设计规则。

> 编写日期：2026-12-23　｜　状态：**已确认（2026-12-24）；按 M1-A / M1-B / M1-C 分批实施；2026-12-24 成瘾与每日 tick 补充修订已写入规格（§5.1、Q-12、D-51–D-55），其中越权成瘾增加优先级已确认适用于全部三源；最小代码改动方案已获批准并在 M1-A rev2 实施完成（ChatGPT 审查通过、创作者验收通过；离线测试 PASS 401 / FAIL 0；未实机验证）；M1-B-1/2/3 已完成编码、ChatGPT 代码审查与创作者验收（M1-B-3 最新 `fe04d4f` 于 2026-12-26 验收；离线 920 PASS / 0 FAIL，编译 0 警告 0 错误），M1-B 尚未游戏实机验证；M1-C 尚未开始（下一阶段 F9 调试面板完善、部署和独立测试存档实机验证）；M2 及后续未开始、禁止提前开发**
> 基准：`main` 提交 `fceace7`（M0 工程骨架完成并验证通过，工作区干净）
> 依据：[实现规格与开发计划](../specs/len-v0.1-implementation-spec.md) §5.1（统一状态表）、§9 M1、§6.2 技术问题（T-06、T-08）、§8.1 Spike S-01
> 范围：只做 M1「存档与规则内核」。**不制作顾客、对话、日程或伦警官剧情，不提前开发 M2。**

**默认按以下三点执行**（有调整直接改）：

1. 存储命名严格用 `plot_expansion_lun` / `lun_state_v1`；
2. 保存 = F9 显式保存 + 日切安全点保存；
3. 游戏内验收沿用 M0 的“完整备份 → 测试副本 → 还原并逐文件哈希校验”。

---

## 一、现状检查（M0 做了什么、M1 缺什么）

### 1. 工程现状

- 已有代码（M0）：
  - `src/PlotExpansion/Main.cs`：`IMod` 入口，`Init/OnEnable/OnDisable` 仅打日志；`OnEnable` 注册 F9 面板，`OnDisable` 移除。**无任何存档读写、无游戏事件订阅**。
  - `src/PlotExpansion/DebugPanel.cs`：F9 面板 `Plot Expansion · M0`，3 个按钮：打印模组信息、打印当前日期（只读 `StoreStation.GetDayCounter()`）、写测试日志。
  - `PlotExpansion.csproj`：`netstandard2.1`，引用游戏 `Assembly-CSharp.dll` / `UnityEngine*.dll`，`local.props` 保存本机游戏目录；构建自动复制 DLL 与 `manifest.xml` 到游戏 `Mods\PlotExpansion\`。
  - `tests/test-log.md`：M0-01–M0-08 已通过；**没有任何离线测试工程**。
  - `tests/` 只有 `test-log.md` 和 4 张截图，没有单元测试代码。

### 2. 对照规格的缺口

| 规格要求 | 现状 | M1 是否要补 |
|---|---|---|
| §5.1 全部状态字段 + JSON 序列化 | 完全没有 | 是 |
| `ModHelper.SetModData("plot_expansion_lun", "lun_state_v1", JSON)` | 没有；M0 不读不写 | 是 |
| `OnGameLoaded*` / `OnNewGameStarted` 读档与新游戏处理 | 没有 | 是 |
| 好感/成瘾/成瘾档/每日越界增量/越界/警衔/机会/服务价格纯函数 | 没有 | 是 |
| 坏档保护（读失败不覆盖原数据） | 没有 | 是 |
| 会话防护（换档/新游戏旧回调不串档）骨架 | 没有 | 是 |
| F9 状态查看、改数值、保存/读取、测试 | 只有 3 个只读/日志按钮 | 是 |
| 离线单元测试 | 没有 | 是 |
| 顾客、对话、日程、剧情 | 没有 | **不做**（M2 起） |

### 3. 技术核对（已从游戏程序集/指南确认）

- **存档接口**：`ModHelper.SetModData(modId, key, value)` 实际把 `modId + ":" + key` 存进本局 `PlayerStore.modData`；`GetModData/HasModData/RemoveModData` 同套。它在 `OnGameLoadedInit` 之后、局内可用；主菜单调用会警告且不写入。按 §5.1 原样使用命名空间 `plot_expansion_lun` + 键 `lun_state_v1`。
- **生命周期钩子**：`ModHook.OnGameLoadedNormal`（存档载入完成）、`ModHook.OnNewGameStarted(string)`（新游戏初始物品放完后）可用；`PlayerStore.Instance` 可拿到当前局，`PlayerStore.runID` 字段可用于会话绑定。
- **JSON**：游戏目录自带 `Newtonsoft.Json.dll`，工程可直接引用（`Private=false`，不打包进 Mod、不入库），适合嵌套对象与坏 JSON 报错；离线测试也可复用这份 DLL。
- **§6.2 关键项**：M1 主要涉及 **T-06（换档会话串档，做骨架）**、**T-08（每日越界 tick 放在日切时、周五用 `E = V + 5 × dailyExposureRate`、单测覆盖）**；T-07 已由 M0 `mod-scan` 证实；其余 T-01～T-05、T-09～T-12 留后续里程碑。T-10 的日切优先级表在 M1 只留结构，不做调度。

---

## 二、M1 具体实施计划

### 1. 分层与预计修改文件

**新增：**

| 文件 | 用途 |
|---|---|
| `src/PlotExpansion/Core/LunState.cs` | §5.1 数据模型（纯 C#，无 Unity 依赖）；默认值与常量 |
| `src/PlotExpansion/Core/LunRules.cs` | 纯函数规则层（不读写存档、不碰游戏对象） |
| `src/PlotExpansion/Core/LunStateCodec.cs` | JSON 序列化/反序列化 + 严格校验（纯 C#） |
| `src/PlotExpansion/Core/SaveSessionGuard.cs` | 会话令牌与代次校验（纯 C#，可离线单测） |
| `src/PlotExpansion/LunStateService.cs` | 游戏侧胶水：读档/新游戏加载、保存、坏档锁定、会话绑定、`OnDisable` 清理 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 离线单测控制台工程（`net10.0`），链接 `Core/*.cs` 与游戏 `Newtonsoft.Json.dll` |
| `tests/PlotExpansion.Tests/Program.cs` | 零外部测试框架的自检程序（PASS/FAIL，失败退出码非 0） |

**修改：**

| 文件 | 改动 |
|---|---|
| `src/PlotExpansion/Main.cs` | 创建 `LunStateService`，订阅/退订游戏读档与新游戏钩子（以及日切安全点保存）；日志更新为 M1 |
| `src/PlotExpansion/DebugPanel.cs` | 扩为 M1 面板（状态 / 修改 / 存档 / 测试四类按钮） |
| `src/PlotExpansion/PlotExpansion.csproj` | 增加 `Newtonsoft.Json.dll` 引用（`Private=false`，不部署） |
| `src/PlotExpansion/README.md` | 记录 M1 数据结构、存储 key、F9 用法、测试命令 |
| `.gitignore` | 增加 `tests/**/bin/`、`tests/**/obj/`，防止测试输出入库 |
| `tests/test-log.md` | 验收后新增 `M1-01` 起的记录与截图 |
| `CHANGELOG.md` | 新增 `[0.1.0 · M1]` 条目 |
| `README.md`、`docs/specs/len-v0.1-implementation-spec.md` | 仅在 M1 验收通过后更新阶段状态（M1 完成、M2 未开始） |

不修改 `manifest.xml`（仍 `0.1.0`）；不改任何剧本文档、数值表与设计文档。

### 2. 数据结构（严格按 §5.1）

顶层 `LunState`（JSON 字段名与规格一致）：

- 存档信息：`schema=1`、`phase="pre"`、`line=""`。
- 核心数值：`favor=0`（0–100）、`addiction=0`（0–12）、`exposure=0.0`（0–30，步长 0.5）、`frozenUntilDay=0`、`lastExposureTickDay=0`（2026-12-24 新增：每日 tick 持久化去重水位）、`rank=0`（0–5）、`contrabandTotal=0`。
- 晋升：`opps`（1..6，每项 `{state:"locked", day:0}`，`state` 可为 `locked/open/done/missed`）、`pendingReport`（`oppId`、`weekday`；默认 `null`）。
- 来访：`lastVisitDay=0`、`visit`（默认 `null`；含 `day/kind/phase/rankAtArrival/tierAtArrival/favorAtArrival/serviceUsed/contrabandUsed/purchaseAddiction/contrabandAddiction/overturnAddiction/reductionItemIds/weeklyFavorGained`）、`pendingAddictionDelta=0`（正向增加）、`pendingAddictionReduction=0`（待结算成瘾减少，正整数；2026-12-24 新增）、`thanksPending=false`、`inspectionReplaceArmed=false`。
- 后续里程碑预留：`evidenceRemoveDay=0`、`stashDeliveries=[]`（`kind/deliverDay/poolVersion/seed`）、`inspection`（`triggeredDay/paperDay/auditorDay/status/result/bountyPaid`）、`routineReview`（`scheduledDay/done/result/applied`）、`reviewFlags`（`lunReviewGood/lunReviewWarn/lunReviewedAtRank`）、`patrolOpp7="disabled"`、`deathPending=false`、`lunDead=false`。

存储键（按 §5.1 原文）：
`ModHelper.SetModData("plot_expansion_lun", "lun_state_v1", json)`。所有读写只走官方 `ModHelper` 接口。

### 3. 纯函数规则层（只实现已定规则）

- **成瘾档/每日增量**：`GetAddictionTier`：0→0，1–4→1，5–8→2，9–12→3；`GetDailyExposureRate`：0→0，1→1，2→1.5，3→2。两者分开命名，不用 `d`。
- **越界与清查判定**：`ExpectedExposure(V, tier) = V + 5 × dailyExposureRate`；`IsInspectionTriggered(V, tier) = V ≥ 30 || E ≥ 30`（含 `E=30`）；`AddExposure` 限定 0–30、按 0.5 步长。
- **每日越界 tick（纯函数，2026-12-24 修订）**：仅 `day > lastExposureTickDay` 时执行当日处理，且处理完无条件写 `lastExposureTickDay = day`；处理条件为 `line=="grey"`、`phase=="post"`、`day > frozenUntilDay` 时加 `dailyExposureRate`；白线/pre/冻结日/已达 30 不涨但同样写回当日水位；同一游戏日重复调用或日期回拨忽略；跨多日只按传入当天执行一次。
- **好感**：`ApplyFavorDelta` 夹 0–100；`GainWeeklyFavor` 对购买/交违禁品这类每周增长封顶 ±20（`weeklyFavorGained`），实际只计成功增加的部分；晋升 +20 不受周上限；服务扣费单独按目标等级查表（2 级 −10/+1、3 级 −20/+2、4 级 −30/+3、5 级 −40/+4；越权另计 `50 × 越级等级`，只提供查表，不做服务流程）。
- **成瘾（2026-12-24 修订）**：`TryAccrueAddiction` 仍按购买/上缴/越权三来源各记一次（购买环节 +1、上缴环节 +1 为两个独立上限、合计 +2；越权 +1；三源合计最多 +3），购买与上缴不按物品数量/不同 ID 累加；`pendingAddictionDelta` 只存正向增加。`TryAddAddictionReduction(state, itemId, purityPercent)` 按 `visit.reductionItemIds` 去重（同一次来访同一物品 ID 最多计一次、不同 ID 分别计；去重记录随 `visit` 清空），累计到 `pendingAddictionReduction`；查表仅 `item_black_injector`→10、`item_pink_alt_injector` 且实际纯度≥45.0（掺兑级及以上）→1，`liquid_nomore` 是瓶内液体成分 ID、不查表也不计。`CommitPendingAddiction` 对话结束结算：若本次购买/上缴/越权任一来源有有效正向增加，只结算正向增加、本次所有减少均不生效（不抵消、不结转）；否则结算已去重减少；结果夹 0–12，灰线归 0 回白并置 `thanksPending`；清零两个 pending 字段；下一次来访重新判断并清空 `visit` 等临时记录。叙事依据：一边给解毒药一边给毒品要求越权 = 助戒断又利用依赖，不能同时获益。
- **警衔与机会**：`CalculateRank` = `min(5, 1..6 中 done 的数量)`；`CompleteOpportunity(1..6)` 要求 `open`、设 `done` 与完成日、+20 好感、重算警衔；不计机会⑦。

### 4. 读档、坏档保护、会话防串档

- **读档流程**：
  1. `OnGameLoadedNormal`：绑定新会话（`PlayerStore.Instance` + `runID` + `saveSlotId` 供日志），读取 `lun_state_v1`。
  2. 键不存在 → 使用默认状态（不写回）；JSON 存在 → 解析并校验（schema、枚举、范围、0.5 步长、非负天数、opps 1..6 等；缺失字段用默认值，不视为坏档）。
  3. 解析/校验失败 → **进入坏档锁定**：记录错误日志，保留原字符串不覆盖；禁止修改与保存，F9 明确显示“坏档锁定”；只有玩家在 F9 对当前测试档二次确认“强制重置本模组数据”才会覆盖。
- **保存**：显式 F9「保存状态」写回；另外在每个日切安全点（`OnHandlingNightlyServicesLate`）仅在“已加载、非坏档、有当前会话、有脏数据”时落盘。`OnDisable` 不自动写档，避免退出时把半途状态写坏。
- **新游戏**：`OnNewGameStarted` 开启新会话、重置内存为默认值，不读取旧会话数据。
- **会话防护骨架**：每次加载/新游戏/停用都会递增代次；捕获 `SessionToken(代次, runID, store 引用)`；`IsCurrent(token)` 依次校验代次、`PlayerStore.Instance` 引用与 runID。M1 的 F9 修改/保存前都校验当前令牌；M2 起每次来访开始捕获令牌，结束回调先验令牌，旧存档的延迟回调会被拒绝并记日志。

### 5. F9 调试面板（M1）

标题改为 `Plot Expansion · M1`，保留 M0 的日志能力并新增：

- **状态**：打印模组信息；打印当前日期；**打印完整状态**（全部 §5.1 字段 + 派生 `addictionTier`、`dailyExposureRate`、`E`、`rank`，以及会话代次/runID、是否坏档、是否脏）。
- **修改**（仅改内存并标脏，不自动写档）：好感 +10/−10；成瘾 +1/−1；越界 +0.5/−1；切换白线/灰线；推进一个晋升机会（locked→open→done，并演示 +20 好感与重算警衔）。
- **存档**：保存状态；从当前存档重新读取；打印存储原文/长度；重置本模组数据（二次确认，明确提示仅用于测试档）。
- **测试**（不写存档）：写一条测试日志；运行规则自检（纯函数断言，不改状态）；旧会话令牌写入测试（预期被拒绝）；写入坏档数据（仅用于测试副本，验证坏档保护后恢复）。
- 主菜单/未进档时点击写操作：只提示“请先进入存档”，不报错、不写入。

### 6. 测试方案

**离线单测**（`tests/PlotExpansion.Tests`，不依赖游戏运行）：

- 成瘾档/每日增量边界：0、1、4、5、8、9、12。
- 越界判定边界：档 3（rate 2）`V=20 → E=30` 触发；`19.5 → 29.5` 不触发；档 2（rate 1.5）`22.5 → 30` 触发、`22 → 29.5` 不触发；白线 `29.5` 不触发、`30` 触发；`V≥30` 直接触发。
- 每日 tick：灰线冻结日不加、解冻后加；白线永不加；到 30 封顶；**同一游戏日重复调用只加一次**（`lastExposureTickDay` 水位）；白线/pre/冻结日/封顶日也推进水位；日期回拨不加；跨日只执行一次不补算中间日；非正数日无效。
- 成瘾（2026-12-24 修订）：购买环节 1 种 / 多个不同 ID / 同 ID 多件均只 +1；上缴环节多个不同 ID / 多件均只 +1；购买+上缴同时触发合计 +2；只有购买或只有上缴 +1；越权 +1 另计、三源合计最多 +3；增加与减少同场 → 增加优先（适用于全部三源：购买/上缴/越权任一来源有效增加即本次所有减少不生效、不抵消、不结转；含先减后增；仅越权 +1 + 治疗药 → 只 +1；三源都触发 + 治疗药 → 只 +3；无增加时减少正常结算；下一次来访重新判断可重新计）；同 ID 减少多次成交只计一次；不同 ID 减少分别计（赛纳普斯 −10 + 合规 `item_pink_alt_injector` −1 = −11）；奥克莫吸注射器纯度边界（<45 不计、≥45 计 −1、多支同 ID 只一次；`liquid_nomore` 不计）；成瘾 12 时赛纳普斯+合规注射器同场 = 1；下次来访同 ID 可重新计（去重不跨来访）；12 封顶、减量不低于 0、pending 清空。
- 好感：每周 +20 封顶（10+10+10 只成功 20）、0/100 夹取、晋升 +20 不受周上限。
- 警衔/机会：1..6 完成数→警衔；完成 5 个到 5 级；missed 不计数；机会⑦不参与。
- 服务价格表与越权 `50 × 越级等级`（2 级→4 级 = 100）。
- JSON：默认值完整；序列化→反序列化往返一致（含 0.5 越界、嵌套对象）；缺字段取默认；坏 JSON / 超范围 / 非法枚举 / 未知 schema 全部返回失败且不修改输入；序列化失败不写原值。
- 会话防护：新会话后旧令牌失效；runID 不同失效；未绑定/空令牌失效。

**游戏内验收**（独立测试存档：沿用 M0 方式，先完整备份存档目录到 `probe/_save_backup_...`，只在测试副本上操作，结束后整目录还原并逐文件 SHA256 校验；正式存档不留任何测试改动）：

1. 新档进入 → F9 打印状态：全部默认值；未保存时无 `lun_state_v1` 键。
2. 改好感 +10、成瘾 +1、越界 +0.5、推进机会 → 保存 → 退出 → 重进同一档 → 状态保持且派生值正确。
3. 新建/载入另一测试档 → 默认值或各自数值，互不串；切回第一档恢复第一档数值；旧会话写入测试被拒绝。
4. 写入坏档 → 重新读取显示“坏档锁定”、原文不变；“保存”被拒绝；二次确认“强制重置”后才恢复且日志完整。
5. F8 日志无 Error；`mod-scan` 通过；`tests/test-log.md` 记录结果 + 截图。
6. 验收通过后才提交并推送 `main`。

### 7. 本阶段明确不做

不做顾客、对话、菜单、按铃、日程调度、周五三段、服务结算、清查演出、剧情数值变动；不修改原版任何文件与正式存档。

---

## 三、确认方式

回复“按计划开始 M1”即可开始编码与测试；若对嵌套字段命名、F9 按钮或坏档测试方式有调整，直接说明后再开工。

---

## 四、实施批次与重点（2026-12-24 确认）

用户已审核通过本计划，要求分三批实施；每批先编译、运行对应测试并汇报结果，等待验收后再进入下一批：

| 批次 | 范围 | 状态 |
|---|---|---|
| **M1-A** | 数据模型、纯函数规则、离线单元测试 | 初版已完成编译与离线测试（`b41e492`）；**2026-12-24 M1-A rev2 已按批准方案实施（每日 tick 水位去重、成瘾减少按物品 ID 去重与奥克莫吸纯度 ≥45%、增加优先适用于全部三源），编译 0 警告 0 错误、离线测试 PASS 401 / FAIL 0，报告见 `tests/reports/m1-a-rev2/report.md`；2026-12-25 已通过 ChatGPT 独立代码审查与创作者正式验收；未实机验证** |
| **M1-B** | JSON 存档、坏档保护、会话防串档 | **已完成编码、ChatGPT 代码审查与创作者正式验收**：M1-B-1（`1cfa80d`，离线 687 PASS / 0 FAIL）、M1-B-2（`15056b7`，离线 789 PASS / 0 FAIL）、M1-B-3（最新 `fe04d4f`，2026-12-26 通过审查并验收；离线 920 PASS / 0 FAIL，MOD 与测试工程 0 警告 0 错误），报告见 `tests/reports/m1-b-1/`、`m1-b-2/`、`m1-b-3/`；**尚未游戏实机验证（未部署、未启动游戏、未接触存档）** |
| **M1-C** | F9 调试面板、游戏内验证与完整验收 | **尚未开始（下一阶段：F9 调试面板完善、部署和独立测试存档实机验证）**；须经创作者批准/安排后再开始 |

**四项特别注意：**

1. 周五 `E = V + 5 × dailyExposureRate` 的计算时机必须与日切顺序一致（每日开始先做每日 tick，周五对话结束再用更新后的 V 判 E）。
2. 验证新游戏生命周期与 `runID` 的实际行为，防止旧存档数据进入新游戏。
3. F9 强制重置必须二次确认，并记录重置前的存储原文与操作日志。
4. 验证 `OnHandlingNightlyServicesLate` 的实际触发时机与安全性；如果暂时不能可靠验证，先只实现 F9 手动保存，不贸然启用自动保存。

**提交与状态要求：**

- 每次提交代码都要提供：修改的 `.cs` 文件、对应 GitHub 提交、编译输出、测试输入与实际输出、游戏运行日志、尚未验证的部分；实际代码与测试结果一并推送到 GitHub。
- 严格遵守已定稿的剧情规则与变量命名；不做 M2 顾客、对话、日程和剧情。
- 使用独立测试存档，不碰正式存档；最终验收前不提前把项目整体阶段更新为 M1 完成。

---

## 五、2026-12-24 成瘾与每日 tick 补充修订（文档已更新；代码待创作者确认后实施）

> 规格依据：[实现规格 §5.1「成瘾结算规则」](../specs/len-v0.1-implementation-spec.md)、Q-12、T-08；决定记录：`decisions.md` D-51–D-54；变量表：`docs/systems/variables.md` §1.3/§1.4。
>
> - **成瘾增加**：购买、上缴各为独立的 +1 上限（每环节无论多少种/件/不同物品 ID 都只 +1；两环节合计最多 +2；绝不按 ID 累加）；越权 +1 保留，三源最多 +3。
> - **成瘾减少**：赛纳普斯 −10；奥克莫吸只认可交易物品 **`item_pink_alt_injector`** 且实际纯度达到**掺兑级及以上（≥45%）**时 **−1**（`liquid_nomore` 是瓶内液体成分、不能直接售卖，不作独立物品 ID）；同一次来访同一物品 ID 最多计一次（多支合规注射器仍只 −1 一次）、不同 ID 分别计；去重记录仅属当前来访、不跨来访。
> - **增加优先于减少（2026-12-24 创作者确认：适用于全部三源）**：购买 / 上缴 / 越权任一来源产生有效成瘾增加时，本次**所有**成瘾减少均不生效，不抵消、不结转；无任何增加才结算减少；下一次来访重新判断并清空临时记录；对话结束统一结算并夹 0–12，回白规则不变。叙事依据：一边给解毒药一边给毒品要求越权 = 助戒断又利用依赖，不能同时获益。
> - **每日 tick 去重**：新增 `lastExposureTickDay`（默认 0），仅 `day > lastExposureTickDay` 时执行并写回当日（无论是否实际增长）；同一天重复触发/日期回拨不再加；跨多日只执行一次不补算。
> - **〔2026-12-25 历史注记〕** 上段规则为 2026-12-24 当时口径（+3、`item_*`、未含 D-61），现已被 D-57–D-61 等规则取代；最小代码改动方案当时已获批准并在 M1-A rev2 实施（`0b6ad2c`，ChatGPT 审查通过、创作者验收通过、离线测试 PASS 401 / FAIL 0；未实机验证）；D-61 与 2026-12-25 购买/检测规则仍未进入代码。历史测试报告 `tests/reports/m1-a/` 保留不改，当前证据见 `tests/reports/m1-a-rev2/`。
