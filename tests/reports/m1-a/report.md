# M1-A 批次报告：数据模型、纯函数规则与离线单元测试

> 日期：2026-12-24　｜　阶段：M1-A　｜　状态：**本批已完成编译与离线测试，复核意见已处理，待最终验收**（未进入 M1-B）
> 对应计划：[docs/plans/m1-implementation-plan.md](../../docs/plans/m1-implementation-plan.md)（已确认，2026-12-24 起按 M1-A / M1-B / M1-C 分批实施）
> 纪律：未改动 `Main.cs`、`DebugPanel.cs`、`manifest.xml`、`PlotExpansion.csproj` 与任何设计/规格/数值文档；未部署 DLL、未运行游戏、未接触正式存档；未制作顾客、对话、日程或剧情（不开发 M2）。
> 行数口径：`wc -l`（UTF-8、LF、含空行与注释；文件末尾单个换行不额外计一行）。复核时用 `git show <commit>:<file> | wc -l` 与 `wc -l` 双重复核。
> **后注（2026-12-24）**：本报告记录的是 M1-A 初版（旧成瘾规则：奥克莫吸 −2、减少可重复累计、tick 无持久化去重）的测试结果；创作者已补充修订成瘾规则与每日 tick（见规格 §5.1「成瘾结算规则」、Q-12、`decisions.md` D-51–D-54）。本报告保留为旧规则历史证据；**2026-12-24 已完成 M1-A rev2**（按 `docs/plans/m1-addiction-tick-revision-plan.md` 实施，重新编译 0 警告 0 错误、离线测试 PASS 401 / FAIL 0），新报告见 `tests/reports/m1-a-rev2/report.md`。

## 1. 修改的 .cs 文件

| 文件 | 变更 | 内容 |
|---|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 新增（197 行） | §5.1 统一状态表数据模型：`LunState` 全部字段与默认值、`Opportunity` / `PendingReport` / `VisitSnapshot` / `StashDelivery` / `InspectionState` / `RoutineReviewState` / `ReviewFlags`，以及 `LunPhases` / `LunLines` / `OpportunityStates` 常量。纯 C#，无 Unity / Newtonsoft 依赖；不读写存档。 |
| `src/PlotExpansion/Core/LunRules.cs` | 新增（529 行） | 纯函数规则层：`addictionTier` / `dailyExposureRate` 分开取表；`E = V + 5 × dailyExposureRate` 与触发判定；越界夹取/步长/每日 tick；好感夹取与每周 +20 上限（晋升 +20 不受限）；成瘾三来源各一次合计 +3、对话结束统一结算与归 0 回白；警衔 `min(5, done 数)` 与机会 1..6 完成；服务扣费表与越权 `50 × 越级等级`。不含任何游戏对象或存档 I/O。复核追加调用方契约注释（行为未变）。 |
| `tests/PlotExpansion.Tests/Program.cs` | 新增（614 行） | 零外部测试框架的离线自检程序：8 组、204 条断言；逐条打印场景（输入）、期望值、实际值；失败退出码 1，全部通过退出码 0。复核追加 12 条成瘾多件减量断言。 |

**行数复核记录：** 初版提交 `ae48df8` 的 blob 实测为 `LunState.cs` 197 / `LunRules.cs` 525 / `Program.cs` 593（`wc -l`，与初版报告一致）；复核追加 4 行注释与 21 行测试后，当前为 **197 / 529 / 614**。若工具把末尾换行后多出的空段也计为一行（如直接 `len(text.split('\n'))`），会得到 198 / 530 / 615；本报告统一采用上表 `wc -l` 口径。

**非 C# 配套改动：**

- 新增 `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`：`net10.0` 控制台工程，链接 `Core/LunState.cs`、`Core/LunRules.cs` 编译测试；不引用游戏 DLL。
- `.gitignore`：补充 `tests/**/bin/`、`tests/**/obj/`。
- 新增 `tests/reports/m1-a/`：本报告 + 原始编译输出 + 原始测试输出。
- `CHANGELOG.md`：新增 `[0.1.0 · M1-A]` 条目。
- `docs/plans/m1-implementation-plan.md`：状态更新为已确认、按三批实施，并记录四项重点。

**未改动：** `Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、规格与所有设计/数值文档。

## 2. 对应 GitHub 提交

- 初版提交：`ae48df8` — `feat(M1-A): add LunState model, pure rules, and offline tests`
- 复核修订提交：`fix(M1-A): clarify tick/reduction contracts and fix report counts`（与本次回复一并给出哈希；包含上述 3 个 `.cs`、测试输出与本报告更新）
- 同一提交包含：实际 `.cs` 文件、测试工程、原始编译/测试输出与本报告。
- 提交哈希与 GitHub 链接：见本次回复与仓库提交历史（`git log -2`）。

## 3. 编译输出

**游戏工程**（`dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true`，退出码 0；`SkipModInstall=true` 表示不覆盖游戏 `Mods\PlotExpansion\` 里已部署的 M0 DLL）：

```text
  正在确定要还原的项目…
  所有项目均是最新的，无法还原。
  PlotExpansion -> <repo>\src\PlotExpansion\bin\Release\netstandard2.1\PlotExpansion.dll

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:04.08
```

- 产物：`src/PlotExpansion/bin/Release/netstandard2.1/PlotExpansion.dll`（21,504 字节），SHA256 `f9364453f9f82fe71c7c6bee82882c638ab8d3986b73f24f958c94306396cdc0`。
- 游戏目录中已部署 DLL 未变，仍为 M0 版本（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`）。
- 原始日志：[build-mod.txt](build-mod.txt)（仅把本机仓库绝对路径替换为 `<repo>`，其余原样）。

**测试工程**（`dotnet build tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release`，退出码 0）：0 个警告、0 个错误；原始日志 [build-tests.txt](build-tests.txt)（同样仅脱敏绝对路径）。

## 4. 测试输入与实际输出

- 运行命令：`dotnet run -c Release --no-build`（在 `tests/PlotExpansion.Tests` 目录下）
- 结果：**PASS 204 / FAIL 0，退出码 0**
- 原始逐条输入/期望/实际：[test-output.txt](test-output.txt)（229 行）

覆盖分组与关键边界（均为实际输出）：

| 分组 | 覆盖内容 | 实际结果示例 |
|---|---|---|
| 成瘾档 / 每日增量 | 0、1、4、5、8、9、12；白线与未定线恒 0；rate 0/1/1.5/2 | `addictionTier：line=grey addiction=4` → 期望 1 实际 1；`dailyExposureRate：tier=2` → 期望 1.5 实际 1.5 |
| E 与触发边界 | `V=20,tier=3 → E=30`；`V=19.5` 不触发；`tier=2: 22.5→30 / 22→29.5`；`tier=1: 25→30`；白线 29.5 不触发、30 触发 | `触发：V=20, tier=3 → E=30（等号）` → 期望 True 实际 True；`E：V=19.5, tier=3 → 29.5` → 29.5 |
| 越界增减与每日 tick | `AddExposure` 封顶/下限/0.5 步长；冻结日不涨、解冻涨；白线不涨；`phase=pre` 不涨；到 30 封顶；周五时序 | `tick：冻结日 day=10（= frozenUntilDay）不涨` → False；`周五时序：tick 后当前 V=20` → 20.0；`周五时序：对话结束 E=20+5×2=30 → 触发` → True |
| 好感 | 0–100 夹取；每周 +20 上限（10+10+10 只成功 20）；好感 95 时只计生效的 5；晋升 +20 不受周上限 | `每周好感：favor=20 周累计=20 尝试+10（第 3 次，封顶）` → 期望 20/20/0 实际 20/20/0；`晋升后：favor=70（+20 不受周上限）、周累计仍 20` → 70/20 |
| 成瘾 | 白线/无 visit 不记；三来源各一次合计 +3、重复拒绝；结算夹 0–12；1−2 归 0 回白并 `thanksPending=true`；减量不低于 0；白线恒 0；未定线保护；多件治疗逐次累计 | `灰线：越权后 pending=3（三来源合计 +3）` → 3；`灰线多件治疗：多次减量累计 pending=-12` → -12；`灰线多件治疗：结算 12-12 → 0` → 0；`灰线多件治疗：归 0 回 white` → white；`同一治疗品两次成交：pending=-20` → -20 |
| 警衔 / 机会 | 1..6 中 done 数取 min(5)；missed 不计；第 7 项不计数；完成需 open；+20 好感与重算；非法/重复拒绝 | `混合态：done 3 / open 1 / missed 1 / locked 1 → rank=3（missed 不算）` → 3；`oppId=7（⑦不加入 v0.1）：拒绝` → False；`完成⑤后：rank=5` → 5 |
| 服务与越权 | 2–5 级好感 −10/−20/−30/−40、越界 +1/+2/+3/+4；越权价值 `50×越级`；2→4 示例 | `越权成瘾品价值：2 → 4（50×2）` → 100；`服务总越界：2 → 4（基础 3 + 越权 1）` → 4；`越权示例：灰线记录越权成瘾源` → True |
| 数据模型默认值 | §5.1 全部字段默认值、机会 6 项 locked/0、独立数组、`VisitSnapshot` 默认值 | `新状态默认值（22 项标量/对象字段）` → 实际与期望完全一致；`opps 默认 6 项` → 6 |

**测试过程中的记录（仅测试代码，规则行为未改）**：初版首次运行 190 PASS / 2 FAIL，两条失败都是测试期望字符串写成 `0/0`、`3/2`，而实际格式化为 `0/0.0`、`3/2.0`；修正期望格式后复跑 192 PASS / 0 FAIL（失败时退出码实测为 1）。复核追加 12 条多件减量断言后，最终 204 PASS / 0 FAIL。

## 5. 游戏运行日志

**本批不适用（无游戏运行日志）。** 原因：

- M1-A 只新增离线 Core 源码与测试工程，未改动 `Main.cs` / `DebugPanel.cs`，没有把任何规则或数据接入游戏事件；
- 构建使用 `-p:SkipModInstall=true`，未覆盖游戏 `Mods\PlotExpansion\` 中的 M0 DLL（已核对哈希仍为 `81e6524e…793260c46`）；
- 未启动游戏、未读写存档；正式存档与测试存档均未触碰。

游戏内日志、F9 面板记录与 `mod-scan` 结果在 **M1-C** 产生并记入 `tests/test-log.md`。

## 6. 尚未验证的部分

**M1-A 范围内未覆盖（按计划留给后续批次/里程碑）：**

- 规则层尚未接入游戏：`TryAccrueAddiction`、`AddAddictionReduction`、`CommitPendingAddiction`、`ApplyDailyExposureTick`、`CompleteOpportunity` 目前只有离线单测，尚无真实调用路径。
- 每日越界 tick 的“同一游戏日最多执行一次”**尚无持久化保证**：`ApplyDailyExposureTick` 不记录当天是否执行过，重复调用会重复增加；是否新增字段待确认（见第 7 节）。
- 成瘾减量的事件级防重复由购买/成交调用方负责，尚未接入（M4）。
- 机会状态 `locked → open`、`open → missed` 的迁移，以及 `pendingReport` 写入/清空的时序，属后续事件与报级流程（M3/M9），本批只建字段与完成规则。
- 越界触发后的“清零、`frozenUntilDay=下周三`、写入 `inspection`”等状态写入，属 U-22/清查流程（M10）；本批只判定 `IsInspectionTriggered`。
- 预留对象字段（`stashDeliveries.poolVersion/seed`、`inspection`、`routineReview`、`reviewFlags`）只建数据模型，不参与任何计算；`poolVersion/seed` 暂定 int，M8 使用前再核对。
- 未运行 `mod-scan`、未做游戏内验证（M1-C 负责）。
- 尚未实现/验证 JSON 存档、坏档保护、会话防串档（M1-B）。
- 尚未实现 F9 状态/修改/存档/测试按钮（M1-C）。

**用户特别提醒的四项，当前状态：**

1. **周五 `E = V + 5 × dailyExposureRate` 计算时机**：离线规则已固定为“周五每日开始先执行每日 tick 一次，周五对话结束再用更新后的 V 判 E”，并用 `day=19`（周五）序列单测（tick 前 V=18 不触发 → tick 后 V=20、E=30 触发）验证；**游戏内日切钩子的实际先后顺序尚未验证**，留待 M1-C。
2. **新游戏生命周期与 `runID` 实际行为**：尚未验证；M1-B 做会话令牌骨架，M1-C 在测试存档验证“新游戏/换档不串数据”。
3. **F9 强制重置**：尚未实现；M1-C 必须做二次确认，并记录重置前存储原文与操作日志。
4. **`OnHandlingNightlyServicesLate` 触发时机与安全性**：尚未验证；在可靠验证前，M1-C 只启用 F9 手动保存，不贸然开启自动保存。

**M1 整体状态：未完成、未验收。** 等待 M1-A 最终验收通过后再进入 M1-B。

## 7. ChatGPT 复核意见处理（2026-12-24）

| 编号 | 复核意见 | 处理决定 | 依据与状态 |
|---|---|---|---|
| R1 | `ApplyDailyExposureTick` 无“当天已 tick”记录，同一天重复调用会重复增加越界 | **M1-A 不擅自加字段、不改行为；提出持久化去重方案待确认**。推荐在 §5.1 增加 `lastExposureTickDay`（int，默认 0）：日切每日 tick 入口仅在 `day > state.lastExposureTickDay` 时执行，并无论当天是否实际加值（白线 / `pre` / 冻结日）都写回 `lastExposureTickDay = day`，表示该游戏日已在日切点处理；同一日重复回调直接忽略。旧档缺字段取 0。待确认后由 M1-B 补编解码/校验，M1-C 结合真实钩子顺序验证 | 现有纯函数只按传入 `day` 计算，无持久化字段；§5.1 无合适现成字段（`frozenUntilDay`/`lastVisitDay` 语义不同）。日切钩子尚未接入实测，不能确认“每日只调一次”。当前仅在 `LunRules.cs` 注释中明确调用方契约，未改状态表与存档字段 |
| R2 | `AddAddictionReduction` 允许多次累计，需确认设计意图与防重复归属 | **保持允许同一来访多次累计；核心函数不做事件级去重**。每次“实际成交的治疗品”各调用一次（赛纳普斯 −10 / 奥克莫吸 −2），可多件；单件成交去重与“菜单未成交不扣”由调用方（购买阶段成交结算）按成交事件/物品实例负责，不塞进规则函数 | 规格 U-14 / U-21 / F-16 / F-29 只写“照收/−10/−2/对话结束结算”，没有“每次来访限一次”；正向成瘾明确有“每次来访最多 +3”而减量没有此上限。已补 12 条断言（多件治疗 −10+−2→0 回白；同治疗品两次成交 −20→夹 0） |
| R3 | 报告行数与实际文件行数不一致 | 已复核并更新报告：初版提交 `ae48df8` 实测 197 / 525 / 593（`git show \| wc -l`，与初版报告一致）；复核新增注释与测试后当前为 **197 / 529 / 614**，已更新表格并写明统计口径（`wc -l`，含空行/注释，末尾换行不另计） | 差异来源是计数口径（如 `split('\n')` 会把末尾换行多算一行：198/530/615）及复核后行数变化；当前数字以 `wc -l` 实测为准 |
