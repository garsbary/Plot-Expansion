# M1-C 实施前技术调查与详细实施方案（rev8 · M1-C-1 已通过代码审查与创作者正式验收（未实机）；M1-C-2 准备包完成 r2 修订与 r3 子目录 Junction 显式遍历加固（唯一候选 033b4a72…；73 PASS / 0 FAIL / 1 SKIP）但尚未获正式执行授权）

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](../../tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

> 编制日期：2026-12-26；rev2：记录创作者三项设计决定；rev3：按审查意见 R1–R4 修订（原始 JSON 可用性与读取异常重试、双段内存快照、S-105 修正、全文同步）；rev4：记录创作者对 D-C-3～D-C-8 的裁定、R2 正式采纳、M1-C-1 实施结果（`5e102d0`，1120 PASS / 0 FAIL）与**第一轮审查修订 R5/R6**（测试模式门禁 `Core/TestModeGate.cs` + 固定载荷限制 + 实际写入路径复核；修订代码提交 `4774775`、离线测试 1161 PASS / 0 FAIL、两工程 0 警告 0 错误）；**rev5：纯文档修订——记录第二轮审查结果并补齐 R6 文档同步；rev6：记录创作者已正式验收 M1-C-1 并整理 M1-C-2 准备包 r1；rev7：按创作者初步审查意见完成准备包 r2 修订——DLL 哈希调查并改定唯一候选 `033b4a72...`（固定 SourceRevisionId + 关闭 SourceLink）、备份/恢复根目录重解析点默认拒绝、恢复 SafetyRoot 必填、手册去除本机绝对路径改占位符、增加 EXTRA 删除警告；模拟测试 60 PASS / 0 FAIL / 1 SKIP；M1-C-2 仍未获正式执行授权；**rev8：按 ChatGPT 对 r2 的唯一补充审查项，实测 PowerShell 5.1 子目录 Junction 递归枚举行为并将备份/恢复脚本改为显式栈式逐层遍历 `Get-SafeTree`（进入每个子项前检查 `ReparsePoint`，命中立即拒绝），新增 T24/T25 子目录 Junction 模拟测试，总结果 73 PASS / 0 FAIL / 1 SKIP；仍非执行授权**
> 仓库文档基线：rev5 文档提交 `3eddbe7d346ba1cf16295d5d48159eb3470980f5`（`3eddbe7`）；本次 rev8（r3 子目录 Junction 补充核查修订）文档提交 SHA 见 Git 历史；**当前已验收 M1-C-1 代码基线仍为 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`；ChatGPT 代码审查通过，创作者于 2026-12-26 正式验收；尚未实机验证）；r2/r3 准备修订仅改准备脚本/候选包/测试/文档（未改代码）**；初版 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`）；实施前代码基线 `fe04d4f`（`fe04d4fc2d88f1966a800daee67aedbab427b8f7`）
> 状态：**M1-C-1（`4774775724aff32208444e90741e0cc4b456c8b6`，`4774775`）已通过 ChatGPT 代码审查与创作者正式验收（2026-12-26，在文档同步提交 `3eddbe7` 之后完成验收，故 `3eddbe7` 中的“验收待决定”属验收前历史口径，本 rev6 已更正）；M1-C-1 尚未通过游戏实机验证或真实存档持久化验证，也不代表 M1-C 整体完成。当前处于 M1-C-2「部署与真实游戏测试」准备与审查阶段：准备包 r3 已修订（r2 + r3 子目录 Junction 显式遍历加固；唯一候选 `deploy/m1-c-2/PlotExpansion.dll` SHA256 `033b4a72...`；`scripts/m1-c-2/` 根目录重解析点默认拒绝、`SafetyRoot` 必填、模拟测试 T1–T25 共 73 PASS / 0 FAIL / 1 SKIP（SymbolicLink 因权限未实测；子目录 Junction 已由 T24/T25 实测拒绝）；手册已去除本机绝对路径并增补目录树内部重解析点拒绝说明；`tests/reports/m1-c-2/preparation-report.md`（r3）、`dll-hash-investigation.md` 与 `ps51-subdir-junction-analysis.md`），但 M1-C-2 尚未获得创作者正式执行授权。本轮未部署 DLL、未启动游戏、未访问/备份/恢复/修改真实存档、未修改自动保存或 Steam 云同步设置；自动保存仍未获批准，M1-C-3 夜切钩子探查仍未执行。**
> **D-C-1=B 的“`OnHandlingNightlyServicesLate` 只读日志探查设计”仍仅设计获准（M1-C-3）；不批准现在订阅钩子或实现自动保存，执行须另行批准。**
> M1-C-1 实施与修订修改了 `src/PlotExpansion/Core/TestModeGate.cs`（新增）、`Core/PanelActionConfirm.cs`（新增 + 增补 `EnableTestMode`）、`LunStateService.cs`、`DebugPanel.cs`、`Main.cs`、`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`Program.cs` 并更新 `tests/reports/m1-c/`；**未修改 `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`manifest.xml`（版本仍 `0.1.0`）、游戏文件或存档**。 **rev5（2026-12-26）为纯文档修订：仅补齐 R6 文档同步与第二轮审查状态记录，未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件，未编译、未运行测试、未部署、未启动游戏、未接触存档。**
> 证据口径：**静态取证（只读反编译 / IL 调用链扫描）与离线测试 ≠ 游戏实机验证**。文中“已确认”仅指静态取证或离线测试层面；凡标注“待实机验证”的项目不得视为已通过。小D报告完成、ChatGPT 代码审查通过、创作者验收通过、游戏实机验证是四种不同状态，不能互相替代。

---

## 0. 结论摘要

1. **M1-C 范围不变**（依据 `docs/plans/m1-implementation-plan.md` 与 `docs/PROJECT-HANDOFF.md` §7.2）：把 F9 面板扩为 M1 版（状态 / 修改 / 存档 / 测试四类）、提供受控“强制重置本模组数据”（连续点击两次确认 + 记录重置前原文与操作日志）、部署到游戏 `Mods\PlotExpansion\`、运行 `mod-scan`、在独立测试存档上实机验证（真实存档读写、生命周期钩子、磁盘持久化“保存→退出→重新加载”、坏档保护、换档/防串档、停用、重新加载）、更新 `tests/test-log.md` 并完成 M1 整体验收。不做 M2，不改剧情规则/数值。
2. **当前真实状态（rev6 更新）**：M1-A rev2（`0b6ad2c`）与 M1-B-1/2/3（`1cfa80d`/`15056b7`/`fe04d4f`）已通过 ChatGPT 代码审查与创作者验收，但均未实机；M1-C-1 初版 `5e102d0` 第一轮审查暂不通过（R5/R6）后完成修订 `4774775`，经第二轮审查确认 R5 代码审查通过、rev5 补齐 R6 文档同步，**创作者已于 2026-12-26 正式验收 M1-C-1（未实机验证）**；M1-C-2 准备包已就绪，但**尚未获得 M1-C-2 正式执行授权**。游戏内 `Mods\PlotExpansion\PlotExpansion.dll` 仍是 M0 版（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`），F9 实机仍是 M0 的 3 个按钮。
3. **接线事实（rev6 更新）**：`Main.cs` 只订阅 `OnGameLoadedNormal` 与 `OnNewGameStarted`，**未订阅日切钩子、无自动保存**；M1-C-1 已新增受控 `TryForceReset`、只读 `RawTextPresence`、F9 M1 四分类 21 按钮（状态 3 / 修改 8 / 存档 4 / 测试 6，含测试模式启用/关闭）、默认关闭的 `TestModeGate` 门禁与固定载荷限制、`Dirty` 重新读取确认、`Main.TryWriteRawForTest` 独立复核。**以上 M1-C-1 能力仅离线验证（1161 PASS / 0 FAIL、两工程 0 警告 0 错误）并通过代码审查与创作者验收，尚未部署、未实机。**
4. **F9 官方 API 足够做 M1 面板，但形态受限（已确认）**：`ModHelper.AddDebugPanel` / `AddDebugFunction` 只提供**无参数 `Action` 按钮**，没有输入框、确认对话框、动态按钮文字或禁用态；面板最多 6 个自定义分类；模组面板出现在 F9 主面板 **Special** 列；按钮回调异常会被官方 `Run` 捕获并记 `LogError`。因此“打印/查看”输出到日志（F8 / `Player.log`），“限时两次点击确认”必须由面板自己维护绑定会话的临时状态机。
5. **创作者已确定全部设计决定（原样记录见 §6.1：D-C-1、D-C-2、Dirty 重读，以及 rev4 段 D-C-3～D-C-8 与 R2 正式采纳）**：
   - **D-C-1：B**——先对 `OnHandlingNightlyServicesLate` 做**只读日志探查**，暂不实现自动保存；探查结束后另行提交结果，由创作者决定是否加入自动保存。
   - **D-C-2：B**——`Loaded` 和 `BadLocked` 两种状态**均允许强制重置**，重置目标为**默认状态 JSON**。
   - **Dirty 状态下重新读取：B**——**允许重新读取**，但必须经过**同一按钮限时连续两次点击确认**，明确放弃未保存修改。
6. **`OnHandlingNightlyServicesLate` 仍只有静态调查结论**：该钩子只在 `PlayerStore.EndNight()` 中触发，位于 `BeginDay()`（`dayCounter++`）与同流程末尾 `SaveGame()` 之前；game over 分支不调用 `SaveGame()`。**按 D-C-1=B，M1-C-1/M1-C-2 不订阅夜切钩子、不实现自动保存**；只读探查单列为 M1-C-3（仅设计获准，执行须另行批准），产出独立报告；自动保存是否实施留待创作者依据探查结果另行决定，不在本方案预先批准。
7. **受控强制重置 `TryForceReset` 设计要点（rev5 按 R1/R2/R5 落实，R5 已通过第二轮代码审查）**：只允许 `Loaded` / `BadLocked`；`NotLoaded`、未活动、已 `Shutdown`、过期令牌、旧存档引用/旧 runID 全部拒绝；**R5 门禁：默认关闭的测试模式未显式启用或会话绑定失效时在写入前拒绝且不调用后端 `Set`（拒绝零读写、状态/令牌不变）**；重置前**强制记录快照与日志**（快照键写入 + 读回逐字符校验；**快照失败即拒绝重置**）。
   - **原始存储内容必须已确认（R1）**：服务必须区分“状态键不存在（`KeyAbsent`）/ 键存在且成功读到 `null`（`ValueNull`）/ 键存在且读到具体字符串（`ValueString`，含空串 `""`）/ 尚未成功读取（`Unknown`）”，**不得仅凭 `RawText == null` 判断**（已实现只读 `RawTextPresence` 标记，在 `OnGameLoadedNormal`/`OnNewGameStarted`/`TrySave`/`TryForceReset`/`Shutdown` 全路径维护）。若 `BadLocked` 由 `Has`/`Get` 读取异常导致（`RawTextPresence=Unknown`），必须先重新尝试读取当前状态键：确认键不存在，或确认键存在并成功取得原值（含成功读到 `null`），才允许继续快照与重置；重试仍失败则拒绝重置，保持 `BadLocked`、原文信息（`RawText` 与 `RawTextPresence`）、`LoadError`、`Dirty`、当前令牌不变，不写状态键。JSON 解析失败但原文已成功读取（`ValueString`/`ValueNull`）可直接快照与重置。
   - **快照双段内容（R2 已由创作者正式采纳并实现）**：`Loaded` 且 `Dirty=true` 强制重置时，快照明确分段记录（不得混淆）①原始存储 JSON（存储三态标记 + 原文）②当前内存状态经 `LunStateCodec` 校验序列化得到的 JSON ③原状态/`Dirty`/存档身份/操作时间；`BadLocked` 无内存状态记 `not_applicable`。当前内存状态序列化失败时**拒绝重置**（不静默丢弃无法记录的状态、不写快照/状态键、不改状态/令牌）。
   - 快照 payload 使用固定前缀信封，明确区分键不存在 / 键存在值为 null / 键存在为具体字符串；随后用 `LunStateCodec` 生成并通过校验的默认状态 JSON 写入当前存档对象内存 `modData`，成功后签发**新会话令牌**（旧令牌失效）、`Status=Loaded`、`RawText=defaultJson`、`RawTextPresence=ValueString`、`Dirty=false`（明确为“已写入内存 modData”的提交语义，不代表落盘）。
8. **Dirty 状态下重新读取设计要点**：按钮只从**当前 `PlayerStore.modData` 内存对象**读取（**不是**从磁盘重读 `.es3`）；`Dirty=false` 直接读取；`Dirty=true` 第一次点击仅进入限时确认状态并明确记录“将放弃未保存修改”，限时内再次点击同一按钮且重新验证所有会话条件通过后才执行；超时、令牌失效、换档、新游戏、重新加载、Shutdown、点击其他按钮均取消确认且不改状态/Dirty/存储。
9. **审查修订汇总（R1–R6）**：R1 修复 `BadLocked` 原始 JSON 未必可用问题——`Has/Get` 异常导致 `BadLocked` 必须重试读取确认，失败拒绝并保持锁定与原文信息；快照三态区分键不存在/值 null/具体字符串。R2 双段内存快照（存储原文 + 当前内存状态序列化 JSON，分段标记；序列化失败拒绝重置）**已由创作者 rev4 正式采纳并实现**。R3 修正 S-105：`OnGameLoadedNormal()` 无令牌参数，分别测试无存档对象、`Shutdown` 后调用与 F9 重读按钮无有效令牌拒绝。R4 全文同步。**R5（第一轮审查要求，rev4 落实）**：新增默认关闭的测试模式门禁 `Core/TestModeGate.cs`——仅内存、不持久化、绑定当前存档对象/runID/slotId/令牌引用与代次；`TryForceReset` 与 `Main.TryWriteRawForTest` 各自在写入前复核门禁；坏档注入仅接受唯一固定载荷 `{"schema":1,"favor":-1}`；拒绝路径不调用后端 `Set`；F9「测试」分类新增两击确认“启用测试模式”与“关闭测试模式”；离线新增第 26 组 S-110–S-121 共 41 条；既有 `TryForceReset` 状态语义、R1/R2 快照格式与 M1-B 规则未改。**R6（第一轮审查要求，rev4 初步统一，rev5 补齐）**：统一本文档并清理“待决定/R2 未采纳/待审查/仅计划未改”等矛盾旧状态，同步交接文档与 CHANGELOG；**第二轮审查（2026-12-26）指出报告声称 R6 文档已同步但实际文件未同步到最新提交，已由 rev5 纯文档修订补齐**。**第二轮审查结果（2026-12-26）**：**R5 测试模式门禁代码审查通过**（ChatGPT 独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径）；R6 文档问题由 rev5 处理；**创作者已正式验收（2026-12-26）**。
10. **测试安全方法**：存档目录为 `C://Users//garsbary//AppData//LocalLow//Questing Goose Studio\Probably Stolen`。沿用“完整备份 → 只用新建测试存档槽 → 退出后用受控脚本还原 → 逐文件 SHA256 一致”流程（rev6 起由 `scripts/m1-c-2/` 脚本替代 `robocopy /MIR`）；不加载、不改写正式存档槽；测试期间关闭游戏进程后才做备份/还原；按已定 D-C-4 在实机测试前关闭游戏内自动保存并暂停 Steam 云同步；破坏性操作前按 R5 在测试副本上人工显式启用测试模式（默认关闭，仅内存；使用流程见 §3.2/§3.7）。
11. **分批与当前进度**：M1-C-1（F9 + 受控 `TryForceReset` + 测试模式门禁 + 重新读取确认 + `RawTextPresence` + 离线测试，不部署、不订阅夜切钩子、不自动保存）**已提交初版 `5e102d0` 并完成 R5/R6 修订 `4774775`；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过，R6 文档同步问题由本次 rev5 纯文档修订补齐；创作者已正式验收 M1-C-1（2026-12-26）** → M1-C-2 部署 + 实机核心验证 + `mod-scan` + 还原校验（**准备包已就绪，但尚未获部署/实机正式执行授权**，须创作者审查准备包后另行正式批准）→ M1-C-3 夜切钩子**只读探查**（仅设计获准，执行须另行批准；无自动保存）→ M1-C-4 文档收尾与 M1 整体验收申请（含探查报告；若创作者决定实施自动保存，另立批次并另行审查批准）。每批提交后停止，等待审查/验收后再进入下一批。
12. **决定状态（rev6 统一口径）**：D-C-1～D-C-8 均已由创作者决定（原样见 §6.1）；R2 已正式采纳；M1-C-1 已提交（初版 `5e102d0`、R5/R6 修订 `4774775`）——**ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过**；**R6 文档同步已补齐；创作者已正式验收 M1-C-1（2026-12-26）**；M1-C-2 尚未获部署/实机授权；M1-C-3 仅设计获准、执行须另行批准；M2 及后续未开始、禁止提前开发。

### 0.1 rev4 更新（2026-12-26，M1-C-1 实施与决策记录）

1. 创作者于 2026-12-26 正式批准 **M1-C-1 开始编码**（“已获得创作者明确批准：正式开始 M1-C-1 编码”），并要求按方案 §4 M1-C-1 执行、完成后立即停止，不得自行进入 M1-C-2；本次批准**仅覆盖 M1-C-1**。
2. 创作者同时裁定 D-C-3～D-C-8，原样记录见 §6.1 rev4 段：**D-C-3** 确认窗口统一 15 秒；**D-C-4** 实机测试前关闭自动保存并暂停 Steam 云同步；**D-C-5** 创作者亲自操作实机测试，ChatGPT 提供逐步清单，小D负责代码与报告；**D-C-6** 规则自检只检查当前已验收代码中的规则（不含 D-61）；**D-C-7** 坏档注入只提供一个固定非法数据载荷按钮；**D-C-8** 版本号保持 `0.1.0`。**R2 双段内存状态快照正式采纳**（存储原始 JSON 与当前内存状态 JSON 分段记录；内存状态序列化失败必须拒绝重置）。
3. **M1-C-1 实施结果（小D报告完成并提交；未审查、未验收、未实机）**：代码提交 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`）。新增 `Core/PanelActionConfirm.cs`（`F9ConfirmAction`/`F9EntryToken`/`F9ConfirmState`，15 秒窗口、绑定令牌/store/runID/slot/代次、一次性消费）；`LunStateService.cs` 新增 `PreResetSnapshotKey`、`PreResetSnapshotPrefix`、`LunRawTextPresence`/`RawTextPresence`（全路径维护）与 `TryForceReset`（仅 `Loaded`/`BadLocked`；三态确认+`Unknown` 只读重试；双段快照写入+读回逐字符校验；内存状态序列化失败拒绝；成功换发新令牌、`Dirty=false`、`RawTextPresence=ValueString`；失败不变量）；`DebugPanel.cs` 重写为 M1 四分类面板（状态 3 / 修改 8 / 存档 4 / 测试 4 按钮；面板注册失败不注册按钮；所有按钮入口校验与异常捕获；独立武装强制重置/`Dirty` 重读/坏档注入）；`Main.cs` 调整为先建服务再建面板、提供受控测试写入委托、保持 `OnDisable` 顺序、仅两钩子、无自动保存；测试工程链接 `PanelActionConfirm.cs` 并新增第 23–25 组 200 条断言（140+30+30），原 920 条保留 PASS（其中 S-06 因新增经批准的 `TryForceReset` 由“无任何重置入口”更新为“唯一 reset/force 公开入口为 `TryForceReset` 且签名精确、无其他重置类入口”，其余 919 条未改）。两工程编译 0 警告 0 错误；离线测试 **1120 PASS / FAIL 0**、退出码 0；报告 `tests/reports/m1-c/`。
4. **未受影响的禁止项**：未部署、未启动游戏、未读取/修改/接触真实存档、未订阅 `OnHandlingNightlyServicesLate`、未实现自动保存/定时器、未修改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`manifest.xml`（版本仍 `0.1.0`）或游戏文件。M1-C-2 部署与实机测试尚未获授权；M1-C-3 只读探查仍须另行批准。
5. **第一轮代码审查与 R5/R6 修订（2026-12-26；R5 测试模式门禁代码审查已通过第二轮审查，R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26））**：ChatGPT 对 `5e102d0` 第一轮审查结论“暂不通过”，指出 **R5** 破坏性 F9 操作缺真正测试模式门禁（默认拒绝；写入路径复核；`Main.TryWriteRawForTest` 独立校验；固定载荷限制；拒绝不调用后端 `Set`；新增离线测试与防误启用流程）与 **R6** 方案文档状态未统一。修订结果：新增 `src/PlotExpansion/Core/TestModeGate.cs`（默认关闭、仅内存不持久化、绑定 store/runID/slotId/令牌引用与代次；`TryEnable/TryAuthorize/TryAuthorizeTestWrite/Disable`；`TryAuthorize` 不匹配即自动关闭）；`LunStateService` 构造强制注入门禁（null 抛异常），新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`，`TryForceReset` 在入口令牌校验后、任何读写前复核门禁（拒绝零后端读写）；`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功换发令牌/`Shutdown` 自动关闭门禁；`Main.TryWriteRawForTest` 独立复核服务活动/`PlayerStore.HasInstance`/当前令牌/门禁/固定载荷 `{"schema":1,"favor":-1}`/`Loaded` 后写入常量；`DebugPanel` 测试分类新增“启用测试模式（两击确认）”“关闭测试模式（立即生效）”（共 21 按钮），`ForceReset`/`InjectBadAndReread` 武装前与执行前检查门禁；测试工程链接 `TestModeGate.cs`，保留原 1120 条（S-70–S-89 夹具显式启用门禁以覆盖重置本体）并新增第 26 组 `TestTestModeGate` 41 条（S-110–S-121）；**离线测试 1161 PASS / 0 FAIL、退出码 0，两工程 0 警告 0 错误**；修订代码提交 `4774775724aff32208444e90741e0cc4b456c8b6`；报告 `tests/reports/m1-c/`；本文档与 `PROJECT-HANDOFF.md`/`HANDOFF-小D.md`/`CHANGELOG.md` 统一为 rev4 口径。未部署、未实机；M1-C-2 仍未获授权。

### 0.2 rev5 更新（2026-12-26，第二轮审查后纯文档修订的当时记录；后续 M1-C-1 正式验收与 M1-C-2 准备状态见 §0.3）

1. **第二轮审查结果**：ChatGPT 对代码提交 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）进行第二轮审查，结论：**R5 测试模式门禁代码审查通过**（已独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 的关键调用路径；确认默认关闭/仅内存、不持久化、15 秒双击人工启用、绑定当前存档对象/runID/slotId/令牌引用与代次、强制重置与坏档注入在实际写入路径独立复核、固定非法载荷限制、新增 41 条门禁测试、原 1120 条测试保留且总计 1161 PASS / 0 FAIL、两工程 0 警告 0 错误）。同时指出：上次报告声称已完成 R6 文档同步，但实际文件未同步到最新提交（文档同步存在缺口）。
2. **本次 rev5 纯文档修订范围**：仅更新 `docs/plans/m1-c-implementation-plan.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`CHANGELOG.md`，补齐并统一记录：R5 门禁设计与代码审查通过结果；默认关闭与人工显式启用；固定非法载荷唯一 `{"schema":1,"favor":-1}`；1161 PASS / 0 FAIL；两工程 0 警告 0 错误；`Main`/真实 F9 交互尚待实机验证；`M1-C-2` 仍未获部署/实机授权。**未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件；未编译、未运行测试、未部署、未启动游戏、未接触真实存档。**
3. **四态口径（rev6 当前值；rev5 当时记录为“验收待决定/文档待检查”，现已推进）**：小D报告与文档完成并提交=是（rev6 记录准备包）；ChatGPT 代码审查=通过（R5 门禁通过、R6 文档已补齐）；**创作者对 M1-C-1 正式验收=已通过（2026-12-26；不等于 M1-C 整体完成或实机通过）**；**游戏实机验证=否**（未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存；`Main.TryWriteRawForTest` 与真实 F9 交互、磁盘持久化、生命周期钩子尚待实机验证）。


### 0.3 rev6 更新（2026-12-26，M1-C-1 正式验收后 · M1-C-2 准备阶段 r1 当时记录；r2 修订见 §0.4）

1. **M1-C-1 正式验收确认**：M1-C-1 代码基线 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）已由 ChatGPT 完成代码审查（第二轮确认 R5 测试模式门禁代码审查通过），并由创作者**正式验收通过**。文档同步提交 `3eddbe7d346ba1cf16295d5d48159eb3470980f5`（`3eddbe7`）发生在创作者正式验收之前，故其中“创作者验收待决定”已于本 rev6 及两份交接文档、CHANGELOG 中更正。**该验收仅针对 M1-C-1，不代表 M1-C 整体完成，也不代表已通过真实游戏或真实存档持久化验证。**
2. **M1-C-2 准备包（准备阶段产物，非执行授权）**：
   - 候选部署包：`deploy/m1-c-2/`（r1 当时候选 `PlotExpansion.dll` 107,008 字节，SHA256 `d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268`，**已被 r2 唯一候选 `033b4a72...` 取代，见 §0.4**；当时以 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 固定验收提交重建；`manifest.xml` SHA256 `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b`、版本 `0.1.0`；附 `PACKAGE-INFO.md`、`MOD-SCAN.md`、`FILES.txt`、`SHA256SUMS.txt`、`build-mod.txt`）。`mod-scan` 本轮未运行（禁止启动游戏），仅做静态预检。
   - 备份与恢复脚本：`scripts/m1-c-2/Backup-SaveDirectory.ps1`、`Restore-SaveDirectory.ps1` 及模拟测试脚本 `Test-Scripts-Simulation.ps1`（**不使用 `robocopy` 或 `/MIR`**，全部逐文件非删除复制 + 清单校验）。
   - 实机测试操作手册：`docs/plans/m1-c-2-test-manual.md`（T-C-01～T-C-31 + 可选 T-C-34 + 收尾 T-C-35，共 33 个用例，每例含编号/前提/步骤/预期/PASS/FAIL/存档影响/失败处置 8 项；**不含 M1-C-3 的 T-C-32/T-C-33**）。
   - 准备报告：`tests/reports/m1-c-2/preparation-report.md`（A–J）；模拟测试日志 `tests/reports/m1-c-2/script-simulation-log.txt`（T1–T19、50 条断言全部 PASS，仅在 `%TEMP%` 独立临时目录执行并已清理，未接触真实存档）。
3. **备份/恢复执行入口更新**：自 rev6 起，M1-C-2 的整目录备份与恢复统一使用 `scripts/m1-c-2/` 脚本；§2.7/§5.2/§5.3 中旧的 `robocopy`/`/MIR` 命令示例仅作历史参考，**不得在 M1-C-2 直接执行**。
4. **授权边界**：M1-C-2 准备完成 ≠ 测试执行完成，也 ≠ 执行授权。部署、启动游戏、真实存档备份/恢复、关闭自动保存或暂停 Steam 云同步、任何实机用例，均须创作者另行正式批准 M1-C-2 执行（并确认 D-C-4/D-C-5 操作方式）后方可进行。自动保存仍未获批准；M1-C-3 仍未执行且执行须另行批准。


### 0.4 rev7 更新（2026-12-26，M1-C-2 准备包审查修订 r2 · 仍非执行授权）

1. **唯一候选 DLL 改定**：上一轮 r1 候选 `d0f8ec84...` 经实测依赖构建时文档 HEAD（SourceLink 写 `3eddbe7`；HEAD 变 `c46159c` 后同命令得 `3fd10ad8...`），已作废；旧报告 `fbb7d911...`/`a7b88441...` 的旧产物缺失、两次构建均早于提交时间且未固定元数据，无法复现（证据缺口如实保留，详见 `tests/reports/m1-c-2/dll-hash-investigation.md`）。**唯一候选改为 `deploy/m1-c-2/PlotExpansion.dll`，107,008 字节，SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`**：构建命令在 `-p:SkipModInstall=true -p:Deterministic=true` 基础上固定 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 并 `-p:EnableSourceLink=false`；`AssemblyVersion/FileVersion=1.0.0.0`，`InformationalVersion=1.0.0+4774775...`，DLL/PDB 无文档 HEAD/SourceLink 字符，重复构建一致，0 警告 0 错误。`git diff 4774775 -- src tests/PlotExpansion.Tests` 为空。**DLL 内嵌本机 PDB 路径，必须部署 Git 提交的候选二进制，不得现场重编译替代。**
2. **备份/恢复根目录重解析点拒绝**：`Backup-SaveDirectory.ps1` 在读取源前拒绝 `SourceDir` 根及已有 `BackupRoot` 根为 Junction/SymbolicLink/其他 ReparsePoint；`Restore-SaveDirectory.ps1` 在读取/改动前拒绝 `BackupDir`、`TargetDir`、已有 `SafetyRoot`、`payload` 根重解析点；命中即报 `... root directory is a reparse point ... refusing to follow, read, modify, or delete it` 退出 1，不跟随/修改/删除链接。树内部重解析点原有拒绝保留。**Junction 经 T20/T21 实测拒绝且目标内容不变、链接保留、未创建备份/安全目录；SymbolicLink 因本机非管理员无法创建，T22 标 `TEST_SKIP` 未实测；其他 reparse 类型未构造实测（仅依赖 `FileAttributes.ReparsePoint` 判定，不夸大覆盖）。**
3. **恢复脚本加固**：`-SafetyRoot` 改为 **Mandatory 必填**（无默认目录）；默认 dry-run 零修改；`EXTRA` 清单含总数、且设置 `-AllowRemoveExtraTargetFiles` 时明确输出 `WILL BE DELETED` 警告，删除前再警告；pre-restore 安全包在任何目标修改前创建并校验；失败输出 `RESTORE_FAILED` 与回滚命令；恢复后写实测 `restore_<时间戳>_verified_SHA256SUMS.txt`（在 SafetyRoot 下）并逐文件/大小/SHA256/目录集合比对，**只有完全一致才输出 `RESTORE_VERIFIED_IDENTICAL`**。审查意见四 7 点逐项复核见准备报告 E 节。
4. **手册去本机路径**：`docs/plans/m1-c-2-test-manual.md` 的命令示例改用 `<你电脑上选择的...>` 占位符（手册内 `garsbary` 与 `C:\Users\` 0 命中），新增 §0.8 路径选择/逐字核对提醒与 §0.9 根目录重解析点说明；P-04/P-08/T-C-35 更新为占位符、两步 dry-run+执行与 EXTRA 警告；33 用例 8 要素保持完整，不含 M1-C-3。所有 `-BackupRoot`/`-SafetyRoot`/`-BackupDir` 必须由创作者按自己电脑实际目录填写，禁止照抄小D机器路径；`-TargetDir` 默认按 `%USERPROFILE%` 动态解析。
5. **模拟测试重跑**：`scripts/m1-c-2/Test-Scripts-Simulation.ps1` 在 `%TEMP%` 独立临时目录运行，**60 PASS / 0 FAIL / 1 SKIP（T22 SymbolicLink）**（r2 当时记录；r3/rev8 已更新为 73 PASS，见 §0.5），退出码 0；新增 T20 4 条、T21 4 条、T23 2 条；清理先非递归删除测试 Junction 再删临时根。真实存档目录从未被访问/列出/读取/修改，游戏未启动、未部署、`mod-scan` 未运行；M1-C-2 仍**未获正式执行授权**；自动保存未批准；M1-C-3 未执行。

### 0.5 rev8 更新（2026-12-26，M1-C-2 准备包子目录 Junction 递归枚举核查与加固 r3 · 仍非执行授权）

1. **PowerShell 5.1 行为实测（新增探针）**：`scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1` 在 `%TEMP%` 独立临时目录创建 `src\sub_junction -> external\`（external 内有 `external_secret.txt`），在 **PSVersion 5.1.26100.10248（Desktop）** 实测：`Get-ChildItem -LiteralPath <src> -Recurse -Force -Directory` 只返回 Junction 自身（`Directory, ReparsePoint`），`-File` 只返回源文件（`src\src_file.txt`），两者均未进入外部目标；显式传入 Junction 路径时可直接看到目标内 1 个文件（说明目标可访问、默认递归未进入）。原始输出 `tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`；分析与边界 `tests/reports/m1-c-2/ps51-subdir-junction-analysis.md`。
2. **原检查顺序不算显式保证，已改为 `Get-SafeTree` 显式栈式遍历**：原 `Get-Manifest` 只检查枚举到的文件、不检查子目录重解析点，依赖 `-Recurse` 默认行为且备份先创建备份目录/目标目录再读清单；`Copy-TreeNoDelete` 也先建目标目录。现备份/恢复两个脚本均新增 `Get-SafeTree`（**不使用 `Get-ChildItem -Recurse`**，逐层 `Get-ChildItem -LiteralPath <current> -Force` 非递归枚举），对每个子项在压栈/读取/复制**之前**检查 `ReparsePoint`，命中抛错 `reparse point ... encountered in directory tree; refusing to follow, read, copy, modify, or delete it: <path>`；`Get-Manifest`、`Get-DirectoryList`、`Copy-TreeNoDelete` 全部改用。备份先完成源树 `Get-Manifest`+`Get-DirectoryList` 再创建备份根/目标；`Copy-TreeNoDelete` 先校验整树再建目标。脚本仍为纯 ASCII、无 BOM；`Backup-SaveDirectory.ps1` 379 行/SHA256 `84fc16da85111c3cd6fc39a5a5131624e7217c52230cd48e312195e3e662f5e1`；`Restore-SaveDirectory.ps1` 542 行/SHA256 `8ad32fe8e84084b803c560bccdc23a944c6f1126f64c060ecc66d4b987bbb9db`。
3. **新增 T24/T25 独立临时目录模拟**：T24（备份源树内子目录 Junction，8 断言）与 T25（恢复目标树内子目录 Junction，5 断言）验证拒绝、未读取/复制外部文件、未创建备份/安全目录、外部与源/目标内容哈希/数量不变、Junction 链接保留且仍为 `ReparsePoint`（T24 还验证仍可解析到外部目录）。全量重跑 **`SIMULATION_TEST_PASS count=73`（73 PASS / 0 FAIL / 1 SKIP，退出码 0）**；T22 SymbolicLink 因本机权限仍 SKIP；日志 `tests/reports/m1-c-2/script-simulation-log.txt`（253 行，SHA256 `88b9b257b3163291ec3ae7646b0cb2a829349b29791446d64cbebb9472b00049`）；临时根与 4 条测试链接先非递归删链再清理。真实存档未访问/未备份/未恢复；未部署、未启动游戏、未运行 `mod-scan`；M1-C-2 仍未获正式执行授权；自动保存未批准；M1-C-3 未执行。
4. **手册与文档**：`docs/plans/m1-c-2-test-manual.md` 更新 r3 头部并新增 §0 第 10 条（目录树内部重解析点含子目录 Junction 立即拒绝；探测/排查指引；仍无本机路径，33 用例×8 要素不变；454 行/SHA256 `e8c2698155c1f1317fd7d2353972721f2bf19b93678172ae4914ca240e3415ea`）；准备报告更新 r3（§0.1 与 D/E/F/H/I/J）；`PROJECT-HANDOFF.md`、`HANDOFF-小D.md`、`CHANGELOG.md`、`tests/test-log.md`、`tests/reports/m1-c-2/baseline-check.txt` 同步；未改任何已验收 `.cs`/测试 C#/工程配置/manifest（`git diff 4774775 -- src tests/PlotExpansion.Tests` 为空）。

---

## 1. 基线与现状核对

### 1.1 仓库、环境与部署现状

| 项 | 核对结果 | 依据 / 备注 |
|---|---|---|
| 分支 / 代码基线 | `main` @ `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，M1-C-1 第一轮审查修订 R5/R6，2026-12-26；**ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机**）；初版 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`）；实施前代码基线 `fe04d4fc2d88f1966a800daee67aedbab427b8f7`（M1-B-3 三次审查修订，已通过审查并验收） | `git log`；`docs/PROJECT-HANDOFF.md` §5.1 |
| 最新文档基线 | `3eddbe7`（rev5 纯文档同步，发生于创作者正式验收之前）；本次 rev8（r3 子目录 Junction 补充核查修订，承接 r2 提交 `b703668`/`03be8a0`）文档提交 SHA 见 Git 历史 | `git log` |
| 工作区 | 已跟踪代码/测试无改动（与 `4774775` 完全一致）；本 rev6 提交新增准备包/脚本/手册/报告及文档更新；另有 3 份未跟踪中文工作副本（按约定不入库） | `git status --short` |
| 已部署模组 | `E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\PlotExpansion\`：M0 版 DLL 7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`；`manifest.xml` 版本 0.1.0 | 只读哈希；与 `tests/test-log.md` M0-08 一致 |
| 工程配置 | MOD：`netstandard2.1`；测试：`net10.0`，链接 `Core/*.cs` 与 `LunStateService.cs`；`local.props` 不入库；SDK 10.0.405 | 未改动 |
| 离线测试现状 | **M1-C-1 修订：1161 PASS / FAIL 0**（原 1120 全部保留 PASS：920 + 第 23 组 140 + 第 24 组 30 + 第 25 组 30；R5 新增第 26 组 `TestTestModeGate` 41 条 S-110–S-121）；两工程 0 警告 0 错误；退出码 0；ChatGPT 第二轮审查确认 R5 代码审查通过 | `tests/reports/m1-c/report.md`、`test-output.txt`（M1-B-3 原基线 920 见 `tests/reports/m1-b-3/`） |
| 开发工具标记 | 游戏根目录 `dev.txt` 存在（0 字节）；`1dev.txt` 不存在 → `DevTools.IsEnabled = true`、`DevTools.IsFullEnabled = false` | 反编译 `DevTools`；`dev.txt` 不是模组随发文件 |
| 游戏版本 | M0 记录为 1.0.1.5（Steam buildid 27316719）；M1-C 实测前须在日志/界面复核 | `tests/test-log.md` 零章；本次未启动游戏 |
| 存档目录 | `C:\Users\garsbary\AppData\LocalLow\Questing Goose Studio\Probably Stolen\`（含 `saves_index.es3`、`save_*.es3`、历史 `save_*_day*.es3`、`Player.log`、`Player-prev.log`、`GameLog_*.txt`、`steam_autocloud.vdf`、`ModData\`、`ModConfigs\` 等） | 只读目录列表；未打开、未修改任何存档内容 |

### 1.2 M1-B 已有能力（M1-C 可用的接口）与明确缺口

`LunStateService` 现有公开成员（`src/PlotExpansion/LunStateService.cs`）：

- 状态查询：`IsActive`、`Status`（`NotLoaded / Loaded / BadLocked`）、`RawText`、`IsDirty`、`LoadError`、`CurrentToken`。
- 生命周期入口：`OnGameLoadedNormal()`、`OnNewGameStarted(string)`、`Shutdown()`。
- 受控读写：`IsTokenCurrent(token)`、`TryCopyState(token, out copy, out error)`（独立副本）、`TryMutate(token, Action<LunState>, out error)`（克隆→委托→完整校验→独立提交对象→提交前复核→替换并 `Dirty=true`）、`TrySave(token, out error)`（把当前状态 JSON 写入当前存档对象内存 `modData`；**不代表落盘**）。
- 不变量：正式 `state` 是私有字段，无公开属性/字段暴露；`TryMutate` 失败不改状态与 `Dirty`；坏档锁定后 `TryCopyState/TryMutate/TrySave` 全拒；`Shutdown` 不写存储。

**M1-B 基线缺口与 M1-C-1 落实情况（rev4 更新）：**

1. F9：M1-C-1 已将 `DebugPanel.cs` 重写为 M1 四分类 21 按钮面板（状态 3 / 修改 8 / 存档 4 / 测试 6，含启用/关闭测试模式），面板注册失败不注册按钮，所有按钮入口校验/异常捕获；**已提交，**R5 测试模式门禁代码审查通过；R6 文档同步已由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机**。
2. `LunStateService`：M1-C-1 新增受控 `TryForceReset`（`Loaded`/`BadLocked`，R1 三态与 `Unknown` 重试、R2 双段快照 + 读回校验、成功换发令牌、失败不变量）与 R5 默认关闭门禁（`TestModeGate`，`TryEnableTestMode/DisableTestMode/IsTestModeEnabled`）；既有状态语义、`TryMutate`/`TrySave`/`TryCopyState` 与 M1-B 规则未改。
3. `Main.cs`：M1-C-1 已调整为先 `EnsureStateService()`（创建服务与默认关闭门禁）再创建/注册面板；新增受控测试写入委托 `TryWriteRawForTest`（R5 独立复核门禁与固定载荷）；`OnDisable` 顺序保持 Shutdown → 退订 → 卸载面板；仍仅两钩子、无自动保存。
4. `OnHandlingNightlyServicesLate` 订阅与自动保存：按 D-C-1=B，M1-C-1/M1-C-2 仍不做；M1-C-3 只读探查仅设计获准、执行须另行批准。
5. 所有真实生命周期、ES3 恢复、落盘、换档、停用行为以及 F9 真实面板交互（含测试模式启用/关闭、21 按钮）均**未实机验证**（M1-C-2，须另行授权）。
6. `RawText == null` 歧义：M1-C-1 已新增只读 `RawTextPresence`（`LunRawTextPresence` 四态）并在构造、读档、新游戏、保存、强制重置、Shutdown 全路径维护，支撑 R1 三态判定；仍禁止仅凭 `RawText == null` 判断原文可用性。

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
4. **按钮形态**：按钮是固定文本 + 无参 `Action`，`tall: true` 只是加高样式；**没有输入框、复选框、确认对话框、禁用态或动态按钮文字/提示接口**。`source` 仅生成 “Added by mod '…'” 提示，公开 `AddDebugFunction` 没有自定义 tooltip 参数。面板默认 `searchable: true`，带搜索框，可按按钮名过滤高亮。
5. **回调执行与异常**：点击 → `Run(entry)` → `try { entry.action(); } catch (Exception ex) { Debug.LogError("[CustomUI] Debug function '<name>' threw: " + ex); }`。回调在 UI 主线程同步执行；抛异常会被官方吞掉并记一条 Error，面板继续可用。
6. **动态刷新**：`Add` / `Remove` 在面板已打开时触发 `RebuildIfOpen()`（按当前 `entries` 重建窗口）。`AddPanel` 同 id 重复注册会替换旧面板定义并尽量保持打开状态；本项目无此需求。
7. **卸载**：`RemoveDebugFunctions(modId)` 会移除所有 `source == modId` 的按钮，并调用 `RemovePanelCore` 关闭/清理该模组的所有面板（返回值为移除的**按钮数**，不含面板数）。`modId` 为空时直接返回 0。
8. **启用前提**：`DevTools.IsEnabled` = `1dev.txt` 存在或编辑器或 `dev.txt` 存在；`DevTools.IsFullEnabled` 仅 `1dev.txt`/编辑器。当前只有 `dev.txt`（0 字节），足够开启 F9 与模组面板；`IsFullEnabled` 只影响官方 Marketing/Story 面板与 `Marketing` 分类映射，不影响模组面板。
9. **无 F9 时的行为**：`remove` 等接口不依赖 `DevTools`；`OpenDebugPanel` 依赖。F9 面板本身由官方按键/DevTools 控制，M0 已验证当前环境 F9 可用。

**对本方案的设计约束**：状态展示一律用 `ModLog`（F8 / `Player.log`）；数值调整用固定步长按钮；二次确认用“同一按钮连续两次点击 + 限时 + 绑定当前会话令牌/存档对象身份/runID”的面板武装态，不使用（也不存在）官方弹窗；按钮回调内部必须自行 try/catch（虽然官方会兜底，但不应依赖）。

### 2.2 当前 `DebugPanel.cs` 与 F9 功能缺口

当前实现（`src/PlotExpansion/DebugPanel.cs`，84 行，M0 遗留）：

- 面板 id `m0`，标题 `Plot Expansion · M0`，分类 `状态`、`测试`。
- 按钮：`打印模组信息`（`tall`，仍打印“当前阶段：M0 工程骨架”）、`打印当前日期`（`StoreStation.GetDayCounter()`）、`写一条测试日志`。
- `Unregister()` 调用 `ModHelper.RemoveDebugFunctions(modId)`。
- 不持有 `LunStateService`，没有坏档/会话/状态概念。

**缺口与落实对照表**（对照 `docs/plans/m1-implementation-plan.md` §5 的 M1 F9 要求；**rev6 更新：M1-C-1 已实现并提交，R5 测试模式门禁代码审查通过，R6 文档同步已由 rev5 补齐；M1-C-1 已经代码审查与创作者正式验收（未实机）；游戏内部署仍为 M0 版**）：

| 计划要求 | 现状 | M1-C 目标动作 | 依赖的受控接口 |
|---|---|---|---|
| 打印模组信息 | M1-C-1 已更新为 M1-C 面板文案（R5 代码审查通过；创作者验收待定；不宣称 M1 完成或实机通过） | 保留 | `ModManifest`、`ModHelper.GetGameVersion` |
| 打印当前日期 | 有 | 保留 | `StoreStation.GetDayCounter()` |
| 打印完整状态 + 派生值 + 会话/坏档/脏标记 | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增“打印服务状态与完整状态” | `IsActive/Status/IsDirty/LoadError/RawText/RawTextPresence/CurrentToken` + `TryCopyState`；派生 `LunRules.GetAddictionTier/GetDailyExposureRate/ExpectedExposure/CalculateRank` |
| 好感 ±10、成瘾 ±1、越界 +0.5/−1、白/灰切换、推进一个晋升机会 | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增 7 个修改按钮（仅内存、标脏、不写存储） | `TryMutate`（纯函数夹取用 `LunRules.ApplyFavorDelta/AddExposure/CompleteOpportunity` 等） |
| 保存状态 | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增；日志严格区分内存写入与落盘 | `TrySave` |
| 从当前存档对象重新读取（Dirty 重读确认） | M1-B 缺；M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增按钮：`Dirty=false` 单击直接调无参 `OnGameLoadedNormal()`（仅从当前存档对象内存 modData 重新读取，不读取磁盘 .es3）；`Dirty=true` 同一按钮 15 秒内两次点击确认（首次仅警告放弃未保存修改，第二次校验通过才执行） | `OnGameLoadedNormal()` + 确认状态机 |
| 原文打印与日志口径 | M1-C-1 已按 `RawTextPresence` 四态分述实现（R5 代码审查通过；创作者验收待定） | `Unknown` 写“尚未成功读取（原始内容未知）”、`KeyAbsent` 写“已确认状态键不存在”、`ValueNull` 写“键存在且成功读取为 null”、`ValueString` 打印长度与全文（空串标长度 0）；禁止仅凭 `RawText==null` 写“(null：无原文)”或把未知写成不存在/读到 null；禁止“磁盘读取”误称 | `RawText`、`RawTextPresence` + §3.6 口径 |
| 打印存储原文/长度 | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增；同时打印 `RawTextPresence` 以区分“尚未成功读取 Unknown / 键不存在 KeyAbsent / 成功读到 null ValueNull / 具体字符串 ValueString”，坏档时保留原文 | `RawText`、`RawTextPresence`（已实现） |
| 强制重置（需先启用测试模式；连续点击两次确认 + 记录重置前原文） | M1-B 缺；M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 服务新增受控 `TryForceReset`（**`Loaded` 与 `BadLocked` 均允许**；**R5 默认关闭门禁、写前复核，未启用/失效拒绝且零后端调用**；重置目标默认状态 JSON；重置前先确认原始存储三态（`Unknown` 须重试读取，失败拒绝）；强制记录双段快照（存储原文段 + `Loaded` 内存状态段，分段标记；内存序列化失败拒绝；R2 已采纳）与日志；快照写入+读回校验；成功后签发新令牌并关闭门禁）+ F9 两击确认按钮 | `TryForceReset` + `TestModeGate` + 快照键 + `RawText`/`RawTextPresence` 日志 |
| 写测试日志 | 有 | 保留 | `ModLog` |
| 运行规则自检（纯函数，不改状态） | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增；只验证现有已验收规则（旧 +3 口径，注明不含 D-61/真实 ID 修订，按已定 D-C-6） | `LunRules` 纯函数 + 临时 `LunState` 实例（不接触服务状态与存储） |
| 旧会话令牌写入测试（预期被拒绝） | M1-C-1 已实现（R5 代码审查通过；创作者验收待定） | 新增；要求当前 `!IsDirty`（否则拒绝并提示先保存或重新读取；不得强制丢弃未保存修改），旧令牌的 `TryMutate`/`TrySave` 均拒绝且状态/存储不变 | `CurrentToken` + `OnGameLoadedNormal()` + `TryMutate`/`TrySave`（旧令牌） |
| 写入坏档数据（仅测试副本） | M1-C-1 已实现；R5 默认关闭门禁 + 固定载荷（R5 代码审查通过；创作者验收待定） | 新增“注入坏档并重新读取（仅测试副本，需先启用测试模式）”两击确认；未启用测试模式直接拒绝；Main 测试写入委托独立复核门禁与唯一固定载荷 `{"schema":1,"favor":-1}` 后写入，随即调用 `OnGameLoadedNormal()` 验证 `BadLocked` 且原文保留，门禁自动关闭 | Main 提供的测试写入委托（独立复核 `TryAuthorizeTestWrite`）+ `OnGameLoadedNormal()` |
| 启用/关闭测试模式（R5） | M1-B 无；首轮审查 R5 指出缺真正门禁 | 新增“启用测试模式（仅测试副本，默认关闭；两击确认）”“关闭测试模式（立即生效）”；默认关闭、仅内存不持久化、绑定当前 store/runID/slot/令牌；拒绝零后端写入；会话变化/重置成功自动关闭 | `TestModeGate` + `TryEnableTestMode/DisableTestMode/IsTestModeEnabled` |
| 主菜单/未进档点击安全 | 日期按钮有提示 | 所有按钮统一在无活动服务/无令牌/未加载时只记日志、不抛异常、不写存储、不武装确认 | 服务自身拒绝路径 |
| 卸载面板 | M1-C-1 已改为新面板 id/title `m1`（R5 代码审查通过；创作者验收待定） | 卸载仍走 `RemoveDebugFunctions`（一并清理按钮与面板；残留确认态随面板实例丢弃）且 `confirm.Cancel()` | `ModHelper.RemoveDebugFunctions` |
| 夜切钩子只读探查 | 未实现（M1-B 有意不做） | **不在 F9 面板内**；按 D-C-1=B 单列为 M1-C-3（仅日志记录，不调用 `TrySave`、不写 `modData`、不改原版保存流程、不实现自动保存）；执行须另行批准 | `ModHook.OnHandlingNightlyServicesLate`（仅获批后）+ 只读服务属性/游戏只读状态 |

### 2.3 `Main.cs` 与 `LunStateService.cs` 当前接线（已确认）

- `Main.Init`：仅保存 `Instance`、`Manifest`、`Log`；日志文案仍为 “M1-B…尚待实机验证”。
- `Main.OnEnable`：注册 F9 面板（`new DebugPanel(ModId, Log)` → `Register()`，文案 “Plot Expansion · M0”）→ `EnsureStateService()`（创建 `ModHelperSaveBackend` 与 `LunStateService`）→ `SubscribeLifecycleHooks()`（`hooksSubscribed` 防重复；仅 `ModHook.OnGameLoadedNormal += HandleGameLoadedNormal`、`ModHook.OnNewGameStarted += HandleNewGameStarted`）。
- 两个处理器内部 `try/catch`，只转调 `stateService.OnGameLoadedNormal()` / `OnNewGameStarted(arg)`，异常记 `Error`。
- `GetStoreOrNull`：`PlayerStore.HasInstance ? (object)PlayerStore.Instance : null`（避免懒创建）；`GetRunId` 读 `playerStore.runID`（null → 空串）；`GetSlotId` 读 `playerStore.saveSlotId`。
- `OnDisable`：`stateService.Shutdown()` → `UnsubscribeLifecycleHooks()`（分别 try/catch `-=`）→ 清空 `stateService`/`saveBackend` → `debugPanel.Unregister()` → 记 “已退订生命周期钩子并清空内存状态；未写入存档（OnDisable 不自动保存）”。
- `ModHelperSaveBackend`：`Has → ModHelper.HasModData`、`Get → ModHelper.GetModData(ns, key, null)`、`Set → ModHelper.SetModData(ns, key, value)`。
- `LunStateService`：不直接引用游戏程序集；所有公开入口内部 try/catch；M1-B 基线无重置入口（M1-C-1 已新增受控 `TryForceReset` + 默认关闭的测试模式门禁）；无日切钩子；不自动保存。
- **M1-C-1 接线点（已实现；R5 代码审查通过；创作者验收待定）**：`OnEnable` 先 `EnsureStateService()`（后端 + 默认关闭 `TestModeGate` + 服务）→ 创建 `DebugPanel(ModId, Log, stateService, TryWriteRawForTest)` 并 `Register()` → 仅订阅两钩子；面板注册失败时不注册按钮；日志明确“仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`、不订阅夜切钩子、不启用自动保存、测试模式默认关闭”；`Main.TryWriteRawForTest` 在 R5 下独立校验门禁/当前令牌/固定载荷后才写常量；`OnDisable` 保持“先 Shutdown（含关闭门禁）、再退订、再卸载面板、无写入”的顺序。**M1-C-1/M1-C-2 不增加任何夜切钩子订阅**；M1-C-3 只读探查若另行获批，才在该批次增加对应订阅/退订（处理器仅日志，不调用 `TrySave`、不写 `modData`）。

### 2.4 `ModHelperSaveBackend` 的读写方式与持久化链路（已确认 + 待实机）

**静态事实：**

- `ModHelper.ModDataKey(modId, key) = modId + ":" + key`；实际状态键为 `plot_expansion_lun:lun_state_v1`；M1-C-1 已实现重置前快照键 `plot_expansion_lun:lun_state_v1_pre_reset_snapshot`（仅作为恢复依据/证据，状态读取逻辑只读取 `lun_state_v1`，不解析快照键；R2 已由创作者正式采纳，见 §3.3）。rev4 快照 payload 采用固定前缀信封并分两段（存储原文段：三态 `absent`/`value_null`/`value_string` + UTF-8 Base64 原文；内存状态段：`present`/`not_applicable` + 序列化 JSON 的 Base64；附 UTC 时间/状态/`Dirty`/存档身份），避免 `null`/空串/分隔符歧义。
- `ModHelper.ModDataStore(warn)` 内部是 `PlayerStore.Instance?.ModData()`。**注意：`PlayerStore.Instance` 在无实例时会懒创建一个新 `PlayerStore`**（日志 “A new PlayerStore has been created”）。因此任何后端读写都必须先确认当前会话/存档对象存在；`LunStateService` 已用 `getStoreOrNull()`（`HasInstance`）门控，F9 的测试写入也必须同样门控，绝不能在主菜单调用后端。
- `SetModData` 返回 `void`：把 `value ?? ""` 写入当前 `PlayerStore.modData` 字典；不检查调用者身份、不返回失败；`GetModData(modId, key, fallback)` / `HasModData` 读同一字典。
- `PlayerStore.modData` 是 public 字段（`Dictionary<string,string>`），由 ES3 随 `"playerStore"` 一起保存/恢复（`WriteSlotFile`：`ES3Writer.Write<PlayerStore>("playerStore", this)` + `Write<StoreStation>("storeStation", StoreStation.Instance)`）。
- **持久化路径**：
  - 游戏保存 `PlayerStore.SaveGame()`：`FireOnGameSaving` → 编码各库存 → `SaveFiles` 轮转历史 → `WriteSlotFile()` 写 `.es3` → `AutosaveHelper.OnGameSaved` → `FireOnGameSaved` → 日志 `"Game Saved in Slot: N"`；失败路径日志 `"Game NOT saved in Slot: N"`。
  - 手动保存：ESC 菜单保存按钮 `EscapeUIManager.OnSaveGame()` / 保存热键 `OnSaveHotkey()` → `AutosaveHelper.BeginManualSave()` → `BeginSave()` → `SaveNow()` → `PlayerStore.AutoSave()`（置 `autosaveInProgress=true` 后调用 `SaveGame()`）。若 `GetManualSaveBlockReason()` 非空（拖拽物品、过渡中等），保存会被阻挡并提示，不写盘。
  - 游戏自带自动保存：`AutosaveHelper.Tick()`（按游戏选项间隔、静置 5 秒等条件）→ `BeginSave()` → 同上 `SaveGame()`；受模组 `ModHelper.BlockAutosave` 影响，但本项目不使用其阻断。
  - 日切保存：`OnEndDayButtonClick` 黑屏回调末尾调用 `SaveGame()`（game over 分支除外，见 §2.6）。
- **F9 `TrySave` 的语义**：只调用 `backend.Set` → 只改内存 `modData`；`Dirty=false`、`RawText=JSON` 只表示“已写入当前存档对象”。游戏未执行 `SaveGame()` 前，磁盘上的 `save_<slot>.es3` **不变**；此点可用文件 SHA256 在实机验证。
- **`TryForceReset` 的语义（M1-C-1 已实现，rev4 含 R5 修订）**：快照键与状态键都只写入当前 `PlayerStore.modData` 内存对象；同样不代表落盘；磁盘持久化依赖游戏 `SaveGame()` + 重载验证。**R5：测试模式默认关闭，必须由测试副本人工显式启用且绑定当前 store/runId/slotId/令牌引用与代次；实际写入前在服务内再次复核门禁，未启用/失效/会话变化一律拒绝且不调用后端 `Set`；`TryForceReset` 成功换发令牌后门禁自动关闭**。重置前必须先确认原始存储三态（`RawTextPresence` 为 `Unknown` 时重试读取，失败拒绝、不改字段/不写状态键），并写入双段快照且读回校验（快照失败拒绝）；`Set` 保持无返回值的“未抛异常即视为内存写入”语义，快照另行读回校验。注意 `ModHelper.SetModData` 内部把 `value ?? ""` 写入（`null` 会变成空串），因此快照三态以信封 presence 标记区分、绝不写 `null`/空串到状态键。
- `OnDisable` / 返回主菜单（`PlayerStore.ResetData()` 把静态实例置空）都不由本模组写存储；退出时未保存的状态自然丢失。

**待实机确认（不得当成已知）**：ES3 是否确实恢复 `modData`/`runID`/`saveSlotId`（在 `OnGameLoadedNormal` 时点）；`SetModData` 写入后经 `SaveGame()` 是否确实落盘；写入快照键后经 `SaveGame()` 的行为（应随 `playerStore` 落盘；不保证外部可读格式；快照键不参与状态读取）；手动保存/自动保存/日切保存的真实日志与文件变化；退出游戏时游戏自身是否会自动保存。`Has/Get` 抛异常或成功读到 `null` 的 `BadLocked` 在正常实机流程中无法安全构造（不改游戏文件/不改存档底层结构），其原文可用性重试分支由离线 S-86/S-87/S-88 覆盖，实机只验证可构造的 `value_string`/`absent` 等原文状态。

### 2.5 生命周期顺序（静态反编译结论 + 待实机点）

| 流程 | 静态顺序（只提取与本项目相关步骤） | 待实机验证 |
|---|---|---|
| 读档 `PlayerStore.LoadGame()` | `FireOnGameLoadedInit` → `ES3.LoadInto("playerStore", loadFile, this)` → `ES3.LoadInto("storeStation", loadFile, StoreStation.Instance)` → 难度等修正 → `saveSlotId = NewGameData.Instance.saveSlot` → `FireOnGameLoadedEarly` → 若干 `GuardedLoadStep` → **`FireOnGameLoadedNormal`**（M1-B-3 读档入口）→ 解码各库存 → … → `AutosaveHelper.OnGameLoaded()` → `FireOnGameLoadedLate` | `OnGameLoadedNormal` 触发时 `PlayerStore.HasInstance` 为真、`runID` 非空、`saveSlotId` 已恢复、`HasModData/GetModData` 可读到存档里的 JSON；且只触发一次 |
| 新游戏 `NewGameData.HandleInitialItem()` | `EmporiumEntry.Start()` 新游戏分支：`PlayerStore.Instance.StartNewGame()` → `HandleNewGamePerkBeforeItems` → `AddStartingItem()` → `HandleInitialItem()` → `GiveScenarioKit` → `GivePerkStartingItems()` → **`FireOnNewGameStarted(scenarioId)`**（此时 `runID == ""`、`saveSlotId` 未分配、`modData` 为空）→ `HandleSkipIntro` → `HandleNewGamePerk` → `PlayerStore.Instance.InitialSave()`（`saveSlotId = NextFreeSlotId()`、`runID = Guid.NewGuid().ToString()`、`SaveGame()`） | `OnNewGameStarted` 每次新游戏恰好一次；当时 `runID` 为空串；`InitialSave` 后 `runID` 非空、首次 F9 操作触发“重签令牌”日志；新游戏不读旧 modData、不把旧档状态带进来 |
| 结束一天 `EndOfDayUIManager.OnEndDayButtonClick()` | 黑屏过渡回调内：`ForceImmediateClose` → `storeState = MORNING` → 关闭 UI → `PlayerStore.EndNight()`（`GoingSleepEarly` → … → **`FireOnHandlingNightlyServicesLate`** → … → `GoingSleepLate`）→ `storeEventManager.OnDayEnd()` → `BeginDay()` → `StoreStation.StartDay()`（**`dayCounter++`**）→ 教程 → 若反应堆爆炸/aug 满值：`ExecuteGameOver(...)`（**不 `SaveGame`**）；否则 `SaveGame()` | 钩子触发一次/夜；钩子时 `dayCounter` 仍为刚结束的旧一天；随后 `Game Saved in Slot: N`；确认无本模组自动保存时不会出现意外写入；**M1-C-3 只读探查（获批后）按 §3.8 记录实际触发与分支证据** |
| 返回主菜单 | `PlayerStore.ResetData()` 把静态实例置空（调用点位于主菜单协程） | 回主菜单后旧令牌失效（store 为 null 或下一次 `BeginSession` 递增代次）；不残留可读状态；面板确认态在下一次点击校验时作废 |
| 模组停用 / 退出游戏 | `Main.OnDisable()`：`Shutdown()` → 退订两钩子 → 清引用 → `RemoveDebugFunctions`；模组自身不写存储 | 日志顺序正确、无 Error；`OnDisable` 未写存储；`Shutdown` 后旧令牌无效；面板确认态随面板销毁不复存在；旧确认不会在重启后生效 |

### 2.6 `OnHandlingNightlyServicesLate` 专项调查（静态结论与 D-C-1=B 探查安排）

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
| 能否安全用于自动保存？ | 仅是候选安全点；必须验证触发次数、时点、与后续 `SaveGame` 的关系、异常时游戏不中断 | **待实机（仅获批的只读探查可提供证据）** |

**按创作者决定 D-C-1=B 的处置：**

- **不实现自动保存**。M1-C-1（F9 + 服务重置）与 M1-C-2（实机核心验证）**不订阅 `OnHandlingNightlyServicesLate`**、不写 `TrySave` 定时器、不改变原版游戏保存流程。
- 新增独立的 **M1-C-3：`OnHandlingNightlyServicesLate` 只读日志探查**（设计要求见 §3.8；**仅设计在本方案中获准，实际订阅钩子/编写代码/实机执行须另行批准**）：
  - 只记录该钩子的触发情况；记录触发时日期、服务状态、Dirty 状态及相关生命周期信息；
  - **不调用 `TrySave`；不修改任何 `modData`；不新增自动保存行为；不改变原版游戏保存流程**；
  - 区分正常结束一天与 Game Over 分支（钩子处理器本身无法预知后续分支，由探查报告按同一次流程的后续日志/界面证据区分）；
  - 探查结束后形成**独立报告**（实际触发顺序、日志证据、未确认事项）；
  - **自动保存是否实施，留待创作者根据实机探查结果另行决定**；若决定实施，须另立批次、重新设计并审查批准（见 §6.1、§6.3）。
- 若未来获批自动保存：因 game over 分支不 `SaveGame`，且 `TrySave` 会把 `Dirty` 清为 `false`（按 M1-B 语义，`Dirty=false` 只表示“已写入内存 modData”，不承诺落盘），日志/报告不得写成“已落盘”；夜间钩子处理器必须极短、只做令牌校验 + 受控写入 + 日志、不抛异常、不碰 UI、不改游戏状态。**该设计不在当前批准范围。**

### 2.7 独立测试存档、备份与还原（M1-C 实机流程基础；rev8 使用受控脚本 r3：根目录与树内重解析点（含子目录 Junction）拒绝、SafetyRoot 必填、停用裸 `robocopy`）

- **存档目录**：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\`（按当前 Windows 用户动态解析；Unity `Application.persistentDataPath`；`SaveFiles.AbsolutePath(relative)` 即 `Path.Combine(Application.persistentDataPath, relative)`；文档/手册中不得把某台机器的绝对路径当作通用路径）。目录内容包括 `saves_index.es3`、`save_*.es3` 及历史 `save_*_day*.es3`、`Player.log`、`GameLog_*.txt`、`steam_autocloud.vdf`、`ModConfigs\`、`ModData\` 等。**这些是私有数据，不入库；正式槽不加载、不修改、不覆盖。**
- **rev8 强制流程（仅在未来获 M1-C-2 正式执行授权后执行；本轮未执行；r3 起脚本使用显式 `Get-SafeTree` 逐层遍历，目录树内部任何重解析点进入前拒绝）**：
  1. **前置**：确认游戏进程 `Probably Stolen` 完全退出（备份/恢复脚本都会强制检查进程，运行中即拒绝）；记录游戏版本/日期/当前部署 DLL SHA256（当前仍为 M0 版 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`）；确认游戏目录 `dev.txt` 存在、`1dev.txt` 不存在。
  2. **D-C-4 设置（创作者操作）**：由创作者关闭游戏内自动保存并暂停 Steam 云同步，记录实际设置；脚本与小D均不擅自修改这些设置。
  3. **完整备份**：运行 `scripts/m1-c-2/Backup-SaveDirectory.ps1 -BackupRoot "<你电脑上位于游戏存档目录之外且在 Git 仓库之外的备份根目录>"`（省略 `-SourceDir` 即默认精确存档路径；生产模式强制校验源目录等于该精确路径、含 `saves_index.es3` 与至少一个 `save_*.es3`）。备份位置必须位于存档目录之外且在 Git 仓库之外（脚本强制校验，拒绝备份根目录是源目录祖先，并拒绝源目录根/已有备份根为 Junction/SymbolicLink/其他重解析点）。脚本拒绝覆盖已存在的备份目录，逐文件复制到 `payload\` 并生成 `SHA256SUMS.txt`/`DIRECTORIES.txt`/`backup-info.json`，验证源目录复制前后未变化且与备份逐文件一致后才输出 `BACKUP_SUCCESS` / `VERIFIED_IDENTICAL`。
  4. **只用独立测试存档**：进入游戏后只新建专用测试槽（New Game），记录 `saveSlotId` 与 `runID`；不加载/保存/覆盖正式槽。破坏性操作（强制重置、注入坏档）还必须在 F9「测试」分类两击显式启用默认关闭的测试模式门禁（R5）。
  5. **测试期间取证**：记录 F8 日志截图、`Player.log`/`GameLog_*.txt` 中 `[Plot Expansion]`、`Game Saved in Slot`、`OnEndDayButtonClick` 等关键行，以及关键步骤前后磁盘 `save_<测试槽>.es3` 的 SHA256（区分内存 `modData` 写入与游戏自身落盘）。
  6. **恢复（替代裸 `robocopy /MIR`）**：退出游戏并确认进程结束 → 先运行 `scripts/m1-c-2/Restore-SaveDirectory.ps1 -BackupDir "<P-04备份目录>" -SafetyRoot "<你电脑上选择的安全根目录：在存档目标、备份目录、Git仓库之外>"`（`-SafetyRoot` 必填；默认 dry-run 不改任何文件，并输出完整 `EXTRA:` 清单）→ 确认后再加 `-ExecuteRestore`（测试新增了测试槽等额外文件时还需显式 `-AllowRemoveExtraTargetFiles`，脚本会先输出 `WILL BE DELETED` 警告并在安全包校验后才删除；根目录为 Junction/SymbolicLink/其他重解析点时默认拒绝）。脚本会先校验备份包 SHA256，再把当前目标整目录备份到 `SafetyRoot` 下并校验通过后才改动目标；完成后重新生成目标 SHA256 清单并逐文件/目录与备份清单比对，**只有输出 `RESTORE_VERIFIED_IDENTICAL` 且退出码 0 才算恢复通过**。失败会输出 `RESTORE_FAILED` 与用 pre-restore 安全包回滚的命令，绝不把部分恢复报告为成功。详见 `docs/plans/m1-c-2-test-manual.md`（P-01～P-09）与 `tests/reports/m1-c-2/preparation-report.md` D/E。
  7. **禁止裸同步镜像命令**：M1-C-2 不再使用 `robocopy /MIR` 或无 dry-run/前置安全备份保护的镜像同步；脚本内部完全不调用 `robocopy`，也不做任何递归同步删除。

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
11. 当前部署 DLL 为 M0 版（哈希见 §1.1）；M1-C-1 修订离线测试 1161 PASS / 0 FAIL（原 920 + 第 23–25 组 200 + 第 26 组 41）。
12. `LunStateService`（M1-B 基线）无强制重置 API；M1-C-1 已新增受控 `TryForceReset` 与默认关闭的 `TestModeGate`（`TryEnableTestMode/DisableTestMode/IsTestModeEnabled`），仍无日切钩子、无自动保存；`OnDisable` 仍只 `Shutdown`/退订/卸载面板，不写存储；`TryPrepareWriteAccess` 在空 `runID` 已生成时会先重签令牌，导致传入的旧空 `runID` 令牌失效（测试 S-22 已覆盖），`TryForceReset` 须沿用同一语义。
13. 现有 `LunStateService.TrySave` 成功仅表示 `backend.Set` 未抛异常、JSON 已写入当前存档对象内存 `modData`，不读回校验、不代表磁盘落盘。
14. `OnGameLoadedNormal()` 的 `BadLocked` 来源与 `RawText`（静态核对 `fe04d4f`；M1-C-1 未改读档异常分支）：①`backend.Has` 抛异常 → `LockWithError(..., null)`，`RawText=null`，键存在性与值均未知；②`backend.Get` 抛异常 → `RawText=null`，键存在但值未知；③`Get` 成功返回 `null` 后解析/校验失败 → `BadLocked`，`RawText=null` 但这是“已确认成功读取为 null”；④`Get` 成功返回非法字符串（含空串 `""`）→ `BadLocked`，`RawText` 为该字符串；⑤外层 catch / `OnNewGameStarted` 异常 → `BadLocked`、`RawText=null`、未完成读取。故 `RawText == null` 不能区分②③⑤等，需 `RawTextPresence` 四态标记（`Unknown`/`KeyAbsent`/`ValueNull`/`ValueString`；M1-C-1 已实现）。
15. `OnGameLoadedNormal()` 签名为无参 `void OnGameLoadedNormal()`，**不接收 `SaveSessionToken`**；`Has=false` 时为 `Loaded` 默认状态（`RawText=null`）；`Get` 成功读到 `null` 与 `Has/Get` 抛异常分别进入上述③/①②；`TrySave` 成功写入 JSON，`OnNewGameStarted` 正常时内存默认状态但未确认状态键是否存在（保守记 `RawTextPresence=Unknown`，由后续强制重置重试读取确认）。
16. `OnGameLoadedNormal()` 在 `active==false`（`Shutdown` 后）或无存档对象（`getStoreOrNull` 返回 null）时只记 warning 并提前返回：不调用 `guard.BeginSession`、不读写后端、不建新会话；`active==false` 时 `CurrentToken=null`，无 store 时即使 guard 残留旧令牌其 `IsTokenCurrent` 也为 false。

### 2.9 尚待实机验证清单（M1-C 必须逐项记录，不得先写成通过）

| # | 待验证事项 | 验证方式（场景编号见 §5.3） |
|---|---|---|
| V-01 | `OnGameLoadedNormal` 时 `modData`/`runID`/`saveSlotId` 已由 ES3 恢复，且 `HasInstance` 为真 | T-C-04、T-C-05 |
| V-02 | `OnNewGameStarted` 每次新游戏恰好一次、当时 `runID == ""`；`InitialSave` 后首次操作重签令牌 | T-C-03、T-C-17、T-C-30 |
| V-03 | `TrySave`（F9 保存）只改内存 `modData`，磁盘存档文件哈希不变 | T-C-08 |
| V-04 | 经游戏 `SaveGame()`（ESC 手动保存或日切保存）后，`modData` 随存档落盘；退出→重启→重载后状态一致 | T-C-09、T-C-28 |
| V-05 | 未落盘的内存修改（F9 只保存但未触发游戏保存，随后强退）不持久化 | T-C-10 |
| V-06 | 两测试档切换、新游戏后旧状态不串档；旧令牌被真实服务拒绝；确认态不跨档生效 | T-C-16、T-C-17、T-C-29、T-C-30 |
| V-07 | 坏档锁定在真实游戏中的表现：原文保留、所有修改/保存/副本被拒、重载仍锁定 | T-C-20、T-C-21、T-C-22 |
| V-08 | 强制重置：`Loaded` 与 `BadLocked` 均可执行；两击确认；重置前确认原始存储三态（`Unknown` 重试读取，失败拒绝）；快照双段内容（`Loaded`：存储原文段 + 内存状态序列化段，分段标记；`BadLocked`：存储段 + 内存段 `not_applicable`）写入并读回校验；重置后默认状态可用；成功换发新令牌、旧令牌失效；只写内存不落盘 | T-C-23、T-C-24、T-C-25、T-C-26、T-C-27、T-C-28 |
| V-09 | `OnDisable` 不写存储、日志顺序、旧令牌失效；退出后重新进入正常；确认态不残留 | T-C-18、T-C-31 |
| V-10 | 从当前存档对象内存重新读取：`Dirty=false` 直接成功；`Dirty=true` 首次仅确认、限时内二次确认成功、超时/其他按钮/换档/新游戏/退出均不执行；只读内存不读磁盘；旧令牌失效、新令牌有效 | T-C-11、T-C-12、T-C-13、T-C-14、T-C-15、T-C-16、T-C-17、T-C-18 |
| V-11 | 部署 M1-C 后 `mod-scan plot_expansion` 通过、manifest 覆盖检测项；F9 面板与全部按钮在真实游戏可点击 | T-C-01、T-C-02 |
| V-12 | 多 MOD 实机隔离（D-04，若存在第二测试模组；否则保持未验证风险记录） | T-C-34（可选） |
| V-13 | `OnHandlingNightlyServicesLate` 只读探查（仅 M1-C-3 另行批准后）：触发次数、日期、服务状态、Dirty、生命周期信息、与 `SaveGame` 关系、正常结束一天与 Game Over 分支差异；探查不调用 `TrySave`、不写 `modData`、不启用自动保存 | T-C-32、T-C-33 |
| V-14 | 原始 JSON 可用性三态与读取异常：`ValueString`/`KeyAbsent` 可在实机测试槽构造验证（T-C-23 含无键新档、T-C-24 坏 JSON 原文）；`Has/Get` 抛异常（`Unknown` 重试）与成功读到 `null`（`ValueNull`，`SetModData` 会把 null 归一为空串，实机通常不出现）无法安全构造，仅离线 S-86/S-87/S-88 覆盖；内存状态序列化失败分支仅离线 S-89 模拟覆盖。报告如实标注“读取异常/实机读到 null 未验证”，不得写成实机通过 | 离线 S-81、S-86～S-89；实机 T-C-23、T-C-24 |

### 2.10 风险清单与缓解（M1-C 相关）

| # | 风险 | 影响 | 缓解 / 设计选择 |
|---|---|---|---|
| R-01 | 把 `OnHandlingNightlyServicesLate` 的静态结论当成“已可自动保存” | 可能在不可靠时点自动写档或误称落盘 | 按 D-C-1=B：M1-C-1/M1-C-2 不订阅；M1-C-3 仅只读探查（另行批准）；自动保存须创作者依据探查报告另行决定；报告只按实机日志下结论 |
| R-02 | 将来若启用自动保存：game over 分支不 `SaveGame()`，但 `TrySave` 已清 `Dirty` | 当夜状态仅内存、退出即丢（不损坏存档） | 当前不启用；若未来另行批准，须在设计中明确该边界与“内存写入≠落盘”，不修改游戏保存流程 |
| R-03 | F9 测试注入坏档后，游戏自带自动保存/用户误点保存把坏数据写进测试槽 | 仅测试槽被“坏档”，若误在正式槽将污染正式存档 | 仅测试槽操作；**R5 测试模式默认关闭、仅内存不持久化，只有人工在测试副本两击显式启用并绑定当前会话后注入按钮才可用，重新读取/换档/停用后自动关闭**；注入前两击确认并在日志醒目警告；测试期按 D-C-4 关闭自动保存并暂停 Steam 云同步；整目录备份+还原+哈希 |
| R-04 | 在主菜单/无存档对象时直接调用后端（`ModHelper.*` 会懒创建 `PlayerStore`） | 产生游离 `PlayerStore` 实例、行为异常 | 所有路径先经服务校验（`IsActive` + `CurrentToken` + store 存在）；测试注入委托独立检查 `PlayerStore.HasInstance`、当前令牌与 R5 门禁及固定载荷；面板按钮统一当失败处理并记日志、不武装确认 |
| R-05 | `AddPanel` 失败仍继续加按钮 → 按钮回退进官方 `Special` 列 | 污染官方 F9 主面板、难以定位 | 面板注册失败时跳过全部 `AddDebugFunction`，仅 warning；卸载仍调 `RemoveDebugFunctions` |
| R-06 | 两击确认被绕过：单击即执行；或武装状态跨会话/跨存档生效 | 误改/误重置/误丢弃未保存修改 | 同一按钮限时两次点击；武装态绑定当前会话令牌（代次/runID/存档对象引用/槽位）+ 动作 + 时间；第二次点击前重新校验全部会话条件；超时/点击其他按钮/换档/新游戏/重新加载/Shutdown 即失效；`OnDisable` 丢弃面板后武装态不存在 |
| R-07 | 强制重置成功仅写内存 `modData`，被误认为“已落盘修复” | 玩家未让游戏保存就退出，重载仍是旧数据/坏档，误以为重置失败或丢数据 | 重置日志与方案明确“已写入当前存档对象内存，待游戏保存流程落盘”；测试 T-C-27 专门验证落盘边界（重置不改磁盘文件） |
| R-08 | 修改按钮在边界值（好感 100、成瘾 0 等）夹取后值未变，但 `TryMutate` 仍置 `Dirty=true` | 面板显示“成功”但值没变，可能让测试记录困惑 | 日志明确输出 `旧值→新值（未变化）`；说明 `Dirty=true` 是服务既有语义；不另写一套旁路逻辑 |
| R-09 | “从当前存档对象重新读取”被误解为“从磁盘重载” | 测试结论错误、玩家误以为能读回磁盘存档 | 按钮名/首次确认提示/结果日志统一写“从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）”；磁盘重载场景必须退出重启/回主菜单重新载入 `save_<slot>.es3`；禁止“磁盘读取/磁盘重新加载”措辞 |
| R-10 | 旧会话令牌写入测试依赖 `OnGameLoadedNormal()` 模拟新会话，会丢弃当前未保存修改 | 误点到未保存修改 | 该按钮前置检查 `!IsDirty`；`IsDirty==true` 时拒绝并提示先保存或使用已带确认的“重新读取”（该按钮不得静默丢弃修改）；操作日志写明已重签会话令牌、旧令牌已失效 |
| R-11 | 游戏自带自动保存 / Steam 云在测试中干扰 | 落盘时机混杂、测试存档同步上云、还原后云回写 | 测试前记录/关闭游戏内自动保存（按 D-C-4）；Steam 离线或暂停云同步；整目录备份还原并校验；报告记录实际设置 |
| R-12 | `SaveGame` 轮转历史会在存档目录生成 `save_<slot>_day*.es3` | 还原清单对不上或旧档残留 | 全目录备份 + 受控脚本恢复（默认 dry-run、前置安全备份、显式额外文件开关、SHA256 逐文件核对）；不在正式槽操作 |
| R-13 | 面板按钮回调抛异常虽被官方兜底，但会造成“点了没反应” | 难以排查 | DebugPanel 每个按钮回调内部 try/catch + `Log.Error` 明确原因；日志包含按钮名；确认状态机异常时保守取消武装 |
| R-14 | F9 无滚动/列宽问题导致按钮看不全 | 实机操作遗漏 | 4 分类 × 190px + 间距 ≈ 788px 宽、588px 高、每列可滚动；如实际分辨率不便，保留搜索框过滤（官方机制）；实机首场景确认可见可点 |
| R-15 | 规则自检按钮显示的是旧 `+3`/`item_*` 口径，与 D-61/真实 ID 修订混淆 | 误以为 D-61 已实现 | 自检只覆盖当前已验收的稳定纯函数，并在日志第一行注明“M1-A rev2 验收口径，不含 D-61/真实 ID 修订”（按已定 D-C-6） |
| R-16 | 强制重置 `Loaded` 正常/坏数据时覆盖现有状态，若快照未成功或原始内容未确认则可能无恢复依据/覆盖未知原文 | 好档被默认状态覆盖后无法追溯原值；未知原文被误当 null 覆盖 | 重置前强制确认存储三态（`Unknown` 必须重试读取，失败拒绝并保持锁定/原文信息/`LoadError`/`Dirty`/令牌）；快照写入 + `Get` 读回逐字符校验，并含存储段+内存状态段（R2）；任一失败拒绝重置、不写状态键、全部字段/令牌保持（见 §3.3） |
| R-17 | 快照键使用同一 `modData` 却位于状态键之外，状态读取/隔离逻辑误读/误删；`null`/空串/分隔符导致三态或双段内容歧义 | 坏档或证据混淆 | 快照键与状态键同命名空间不同 key；`OnGameLoadedNormal`/`TryCopyState`/`TryMutate` 只读 `StateKey`，不解析快照键；`TryForceReset` 不删键、不写 null/空串；payload 固定前缀信封 + 明确分段标签（`storagePresence` 三态 / `memoryStatePresence` 两态）+ Base64，避免 `null`/空串/分隔符歧义；离线 S-85、S-88 验证 |
| R-18 | 状态键写入沿用 `Set` 无返回值语义，极端情况下后端静默未写入而服务报告成功 | 报告“已写入内存”但实际无变化 | 与既有 `TrySave` 语义一致并明确“`Set` 未抛异常即视为内存写入”；快照步骤额外读回校验；实机用 T-C-23/T-C-24/T-C-27 与日志证据复核，不宣称落盘 |
| R-19 | Dirty 确认状态在超时/会话变化后仍可执行，或把 `Dirty=false` 误走确认 | 丢弃未保存修改或体验异常 | 确认态绑定令牌/存档对象/runID/动作/时间；每次点击先复核；超时/会话变化自动取消；`Dirty=false` 不进入确认直接读取；`Dirty=true` 首次点击只提示不执行 |
| R-20 | 强制重置 `Loaded` 且 `Dirty=true` 时丢弃未保存修改且无内存状态证据 | 未保存的手动修改丢失、无法追溯 | 面板两击确认 + 警告文案明确“将放弃未保存修改并重置为默认状态”；按 R2 快照明确分段记录存储原原文与当前内存状态序列化 JSON（内存序列化失败拒绝重置）；`Dirty=false` 的提交语义在报告写明；离线 S-72、S-84、S-89 / 实机 T-C-26、T-C-28 覆盖 |
| R-21 | 强制重置成功后签发新令牌，旧按钮/旧捕获令牌仍被代码误用 | 后续操作被拒、测试误判 | 成功日志打印新令牌；所有面板按钮每次点击重新读取 `CurrentToken`；离线 S-83/T-C-23 验证旧令牌全拒、新令牌可用 |
| R-22 | 只读探查被误当成自动保存，或实现时夹带 `TrySave`/写 `modData` | 越过创作者决定、自动写档风险 | 探查设计明确禁止 `TrySave`/`backend.Set`/状态与令牌变更；独立报告标注“未实现自动保存”；M1-C-3 执行前另行获批；代码审查核对处理器只有日志 |
| R-23 | 仅凭 `RawText == null` 判定“原文为 null/不存在”，把 `Has/Get` 抛异常导致原文未知的 `BadLocked` 当作已确认 null 并覆盖 | 未知原始数据被默认 JSON 覆盖且快照标记错误 | `RawTextPresence` 四态（`Unknown/KeyAbsent/ValueNull/ValueString`）；`Unknown` 时先重试 `Has/Get`，确认键不存在或成功取得原值（含 null）才继续；重试失败拒绝且不改字段/令牌、不写状态键；快照三态标记；S-86–S-88、T-C-23/24 覆盖可构造部分 |
| R-24 | 重试读取成功但后续失败时提前改写 `RawText/RawTextPresence/LoadError`，或部分写入导致原锁定状态丢失 | 失败不变量被破坏、坏档信息被改 | 重试结果仅作本次局部证据，不提交到正式字段；只有整个 `TryForceReset` 成功才统一更新为 `Loaded/defaultJson/ValueString/Dirty=false`；任何失败保持调用前 `state/status/rawText/RawTextPresence/loadError/dirty` 与令牌；S-78–S-80、S-87 断言 |
| R-25 | `Loaded + Dirty=true` 重置丢弃内存脏状态却只留存储原文，或内存状态序列化失败仍继续重置 | 缺少未保存修改证据、无法追溯 | R2 双段快照（存储原文段 + 内存状态段明确分段标记、不混淆）；步骤中先尝试 `LunStateCodec.TrySerialize(state,...)`，失败即拒绝（不写快照/状态键、不改状态/令牌）；S-72、S-84、S-89、S-110–S-121、T-C-26、T-C-28 覆盖；R2 已由创作者正式采纳 |
| R-26 | 把无参 `OnGameLoadedNormal()` 描述为可接受令牌参数，制造无效测试或用例；面板无令牌时未拒绝 | 测试虚假通过、无会话调用服务 | 文档/测试明确 `OnGameLoadedNormal()` 无参；分别测试无 store 调用、`Shutdown` 后调用、F9 重读入口无有效令牌拒绝（纯入口令牌解析 helper）及 null 令牌服务方法拒绝；S-105、T-C-02、T-C-21、T-C-25 覆盖 |
| R-27 | **R5**：破坏性 F9 操作（强制重置、坏档注入）在正式存档上被误触 / 无真正门禁仅靠按钮名称限制，导致覆盖真实存档 | 正式存档数据被覆盖/注入坏档，且 `modData` 可能被游戏保存写盘 | 新增默认关闭的 `TestModeGate`（仅内存、不持久化、每次 `OnEnable` 重建；人工在 F9「测试」分类两击确认启用并绑定当前 store/runID/slotId/令牌引用与代次）；`TryForceReset` 与 `Main.TryWriteRawForTest` 在实际写入前各自独立复核门禁；坏档注入只接受唯一固定载荷 `{"schema":1,"favor":-1}`；拒绝路径零后端调用（`Set=0`）；会话切换/新游戏/重新读取/重置成功换发令牌/Shutdown 自动关闭门禁；S-110–S-121 离线覆盖；使用流程见 §3.2/§3.7；M1-C-2 实机前仍必须整目录备份/还原并核对测试槽身份 |
| R-28 | **R6**：方案/交接文档残留旧 rev3、“待决定”“R2 未采纳”等矛盾状态，误导后续实施/审查；第二轮审查发现上次报告声称已同步但实际未落库 | 状态口径混乱、误认为已批准/已实现 | rev4 初步统一；**rev5 纯文档修订补齐并统一**方案与 `PROJECT-HANDOFF.md`、`HANDOFF-小D.md`、`CHANGELOG.md` 的代码基线、R5 代码审查通过、1161 PASS/0 FAIL、创作者已正式验收（2026-12-26）与未授权边界；以后每节点同步文档 |

---

## 3. M1-C 设计（rev6：D-C-1～D-C-8 已定、R2 已采纳；M1-C-1 已实现并完成 R5/R6 修订，R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26））

### 3.1 范围与不做

**做（M1-C-1 已完成编码并提交，R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐，创作者已正式验收（2026-12-26）；M1-C-2～M1-C-4 见 §4）**：F9 面板 M1 化（4 分类 21 按钮：状态 3 / 修改 8 / 存档 4 / 测试 6，含“启用测试模式”“关闭测试模式”）；受控强制重置 `TryForceReset`（`Loaded`/`BadLocked`、默认 JSON；**R5 默认关闭测试模式门禁，未显式启用/会话绑定失效在写入前拒绝且零后端调用**；重置前确认原始存储三态，`Unknown` 须重试读取且失败拒绝；重置前强制双段快照（存储原文段 + `Loaded` 内存状态段，分段标记；内存序列化失败拒绝；R2 已正式采纳）与日志；快照写入+读回校验；成功换发新令牌并自动关闭门禁）；`LunStateService` 新增只读 `RawTextPresence` 与受控 `TryForceReset`/门禁启用关闭查询方法，既有 `TryCopyState/TryMutate/TrySave/Shutdown` 语义不变；`Dirty=true` 重新读取限时两次点击确认（`Dirty=false` 直接读取）；`Main.cs`/`DebugPanel.cs` 接线与 `Main.TryWriteRawForTest` 独立门禁+固定载荷复核；离线测试扩展（保留原 920 条）；部署、`mod-scan`、独立测试存档实机验证、`tests/test-log.md` 与报告更新属 M1-C-2（**尚未获授权**）。
**按决定单列（不在 M1-C-1/2 实施）**：`OnHandlingNightlyServicesLate` 只读探查（M1-C-3，仅设计获准，执行须另行批准）；自动保存未获批准，不实现、不预留定时器。

**明确不做**：M2 顾客/对话/日程/剧情；不改 `LunRules.cs` 规则与 D-61、不改真实物品 ID；不修改 `LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs` 的既定语义；不改游戏保存流程或游戏文件；不新增绕过 `LunStateService` 的“方便接口”；不改 `manifest.xml` 版本（按 D-C-8 保持 `0.1.0`）；不绕过测试模式门禁或固定载荷限制；不在 M1-C-1/2 订阅夜切钩子、不启用自动保存；不把 M1 标为完成直到 M1-C 验收通过。

### 3.2 F9 面板设计（`DebugPanel.cs` 改造）

- 面板：id **`m1`**，标题 **`Plot Expansion · M1`**，分类 **`状态`、`修改`、`存档`、`测试`**，`searchable` 用默认 `true`。
- 注册顺序：`OnEnable` 先 `EnsureStateService()`，再创建 `DebugPanel(ModId, Log, stateService, testRawWriter)` 并 `Register()`；随后仅在 `SubscribeLifecycleHooks()` 订阅两钩子（不订阅夜切钩子）。
- `Register()`：先 `ModHelper.AddDebugPanel(modId, "m1", "Plot Expansion · M1", categories)`；**仅当返回 `true`** 时再逐个 `ModHelper.AddDebugFunction(modId, category, name, callback, tall)`；返回 `false` 时记 warning 并跳过按钮注册（避免回退污染 Special）。按钮注册后写启动日志 “F9 调试面板已注册（Special → Plot Expansion · M1）”。
- `Unregister()`：`ModHelper.RemoveDebugFunctions(modId)`（移除按钮与该模组面板；记移除按钮数）。不调用 `RemoveDebugPanel` 也可，`Remove` 已清理面板；实现时以 `RemoveDebugFunctions` 单入口为准。
- 每个按钮回调统一包一层私有 `Invoke(string name, Func<bool> isConfirmingClick, Action action)` 思路：每个按钮内部先处理自身确认逻辑；任何**其他**按钮（非当前武装动作的第二次点击）点击时先解除全部武装；异常统一 `log.Error("F9 按钮「" + name + "」异常（已捕获）：" + ex.Message)`；异常时保守解除武装。
- 所有按钮先检查 `service == null || !service.IsActive` 或 `token == null` → 统一记 “请先进入存档（当前无活动会话令牌）”，不调用后端、不武装。**所有按钮每次点击都重新读取 `service.CurrentToken`，不复用上一次点击保存的令牌**（强制重置成功会换发新令牌，旧令牌立即失效）。建议由纯入口令牌解析 helper（见下）统一判断，禁止在无有效令牌时调用任何服务读写方法。
- **R5 测试模式门禁（已实现，review 要求）**：F9「测试」分类新增“启用测试模式（仅测试副本，默认关闭；连续点击两次确认）”（`F9ConfirmAction.EnableTestMode`）与“关闭测试模式（立即生效）”；启用需两次点击确认且在待执行/执行前均检查 `service.IsTestModeEnabled(token)` / `service.TryEnableTestMode(token, out err)`，只允许 `Loaded`/`BadLocked` 且门禁绑定当前 `CurrentToken`/store/runID/slot；关闭单击立即调用 `service.DisableTestMode()` 且不修改状态/令牌/存储。`ForceReset` 与 `InjectBadAndReread` 在武装前与第二次点击执行前均先检查 `service.IsTestModeEnabled(token)`，未启用/失效即拒绝、解除其他武装、不调用服务/不写存储；实际写入前服务（`TryForceReset`）与 `Main.TryWriteRawForTest` 仍各自独立复核门禁。默认关闭、仅内存、不持久化；会话切换/重新读取/新游戏/重置成功换发令牌/Shutdown/手动关闭后自动关闭。
- **确认状态机（已实现）**：纯 C# 类 `Core/PanelActionConfirm.cs`（`F9ConfirmAction` 枚举：`None / ForceReset / InjectBad / ReRead / EnableTestMode`，`F9ConfirmState`：绑定动作、`SaveSessionToken`、令牌内的 `Store` 引用/`RunId`/`SlotId`/`Generation`、`ArmedAtUtc`；`TryArm(action, token, nowUtc, out error)`、`TryConfirm(action, nowUtc, Func<SaveSessionToken,bool> isTokenStillCurrent, out SaveSessionToken token, out reason)`、`Cancel()`；超时/失败一律 `Cancel()`）。纯类便于离线测试；`DebugPanel` 仅负责调用、读取/输出日志、执行服务操作。纯类同时提供与游戏无关的入口令牌解析 helper `TryResolveEntryToken(bool isActive, SaveSessionToken currentToken, out SaveSessionToken token, out string error)`：`isActive==false` 或 `currentToken==null` 时返回 `false`、不输出令牌、错误原因明确；所有按钮（含重读/强制重置/注入坏档/修改/保存/启用/关闭测试模式）调用服务前先经它校验，失败只记“请先进入存档（当前无活动会话令牌）”、不改状态/`Dirty`/存储、不武装。该 helper 已用于离线覆盖 R3“F9 重读按钮无有效令牌拒绝”，真实面板入口另由实机 T-C-02/T-C-21/T-C-25 验证。**不得把确认逻辑直接耦合进服务绕过令牌校验**。
  - 窗口统一为 **15 秒**（创作者决定 D-C-3；Dirty 重新读取、强制重置、注入坏档、启用测试模式共用同一机制但各自独立武装；确认过期后本次点击按“取消旧确认并作为新第一次点击重新武装”处理，不执行）。
  - 绑定校验：第二次点击时必须 `service.IsActive`、`service.CurrentToken != null`、`armedToken` 仍通过服务 `IsTokenCurrent`（同时覆盖代次、令牌 store 引用、当前会话 store 引用、当前 store 引用、令牌 runID、当前 runID，均严格相等/同一引用）、当前令牌代次/runID/slot/store 与武装记录一致，且动作匹配；任一失败：取消并记日志，**不执行、不改状态/Dirty/存储**。
  - 主动取消：超时、点击其他按钮、`OnDisable`/面板重建；令牌失效、存档切换、新游戏、重新加载、Shutdown 由下一次点击的绑定校验识别为失效并取消（不依赖事件订阅；单线程 UI 下下一点击前校验即可保证不执行）。
  - 第一次点击只记录武装并写 warning 级日志，**不执行任何写操作、不改状态/Dirty、不写存储**。
- **第二次点击前的状态前置复核（各动作特有）**：
  - `ReRead`：要求 `service.IsDirty == true` 且 `service.Status == Loaded`；若 `Dirty` 已变 `false` 或状态不再是 `Loaded`（如已坏档/未加载），取消确认并记原因，本次不执行读取；若 `Dirty=false`，提示“当前已无未保存修改，无需确认，请重新点击以直接读取”，由下一次点击按新规则直接读取（不在同一次点击内静默改走直接读取，避免同一次点击语义混杂）。**注意（R3）：`OnGameLoadedNormal()` 是无参方法，不接收 `SaveSessionToken`；按钮入口与确认校验只使用 `CurrentToken`/`IsTokenCurrent`，不得写成“向 `OnGameLoadedNormal()` 传 null 令牌”或据此设计测试。**
  - `ForceReset`：要求 `service.Status` 为 `Loaded` 或 `BadLocked` 且活动、`CurrentToken` 有效（其他状态/无会话不武装/取消）；第二次点击执行时由服务先确认原始存储三态（`RawTextPresence=Unknown` 则先重试读取，失败拒绝并保持原锁定与原文信息），再写双段快照；面板不自行读取/修改存储。
  - `InjectBad`：要求 `service.Status == Loaded`（坏档/未加载拒绝，不武装）。
- **按钮清单（按钮文案与行为，按决定修订）：**

| 分类 | 按钮 | 行为与关键细节 | 依赖接口 | 失败/边界处理 |
|---|---|---|---|---|
| 状态 | 打印模组信息（tall） | 打印 ID/名称/版本/游戏版本/当前面板阶段“M1-C 调试面板（M1-B 状态服务已接入；M1-C 尚未验收）” | `Main.Instance.Manifest`、`ModHelper.GetGameVersion()` | 异常捕获记日志 |
| 状态 | 打印当前日期 | 打印 `StoreStation.GetDayCounter()` | 游戏只读接口 | `<=0` 提示“当前没有进行中的存档天数” |
| 状态 | 打印服务状态与完整状态（tall） | 先打印 `IsActive`、`Status`、`IsDirty`、`LoadError`、`RawText` 是否为空与长度、`RawTextPresence`（`Unknown`/`KeyAbsent`/`ValueNull`/`ValueString`）、当前 `CurrentToken`、`HasModData` 不由此按钮直接查询（避免面板直连后端；是否有原文由服务 `RawText` 反映）；若 `TryCopyState` 成功，打印全部 §5.1 字段（含嵌套/集合）与派生值：`addictionTier`、`dailyExposureRate`、`E`（`ExpectedExposure`）、`rank`（`CalculateRank`）及是否触发清查阈值；失败（如 BadLocked/NotLoaded）打印拒绝原因与“坏档锁定/状态尚未加载”醒目提示 | 服务属性 + `TryCopyState` + `LunRules` 纯函数 | `TryCopyState` 失败不抛异常，按坏档/未加载显示；原文只打长度不在此按钮展开 |
| 修改 | 好感 +10 / 好感 −10 | `TryMutate` 内 `state.Favor = LunRules.ApplyFavorDelta(state.Favor, ±10)`；日志 旧值→新值 | `TryMutate` | 坏档/未加载/令牌无效时服务拒绝，记录原因；值未变也记录（未变化） |
| 修改 | 成瘾 +1 / 成瘾 −1 | `TryMutate` 内夹取到 0–12（`LunRules.AddictionMin/Max`）并写入 | 同上 | 同上 |
| 修改 | 越界 +0.5 / 越界 −1 | `TryMutate` 内 `state.Exposure = LunRules.AddExposure(state.Exposure, ±…)`（保持 0–30、0.5 步长） | 同上 | 同上 |
| 修改 | 切换白线 / 灰线 | `TryMutate` 内：`Line == white → grey`，否则（含未定线）`→ white`；日志旧线→新线 | 同上 | 同上；不修改成瘾值 |
| 修改 | 推进一个晋升机会 | 先用 `TryCopyState` 只读判断是否存在未 `done` 的机会（1..6 顺序）；无则记“没有可推进的机会”，不调用 `TryMutate`。有则 `TryMutate` 内：若该机会 `locked` → 置 `open`；若 `open` → 调 `LunRules.CompleteOpportunity(state, oppId, day)`（`day = StoreStation.GetDayCounter()`，log 好感 +20 与重算后的 rank）；日志机会编号、旧状态→新状态、`opp.Day`、好感/警衔变化 | `TryCopyState`、`TryMutate`、`LunRules.CompleteOpportunity` | 坏档/未加载拒绝；若 `CompleteOpportunity` 返回 false 记失败（正常不应发生） |
| 存档 | 保存状态（写入当前存档对象内存） | `token = CurrentToken`；`TrySave(token, out err)`；成功日志固定口径：“已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化。若要让改动写入磁盘，请在游戏内执行保存（ESC 菜单保存/保存热键）或结束一天。” | `TrySave` | 失败（令牌/坏档/未加载/写异常）记原因；不得写成“已保存到磁盘/落盘成功/已持久化” |
| 存档 | 从当前存档对象内存重新读取（不重读磁盘） | **`Dirty=false`**：单击即执行，调 `service.OnGameLoadedNormal()`（无参；按钮先经入口令牌解析，无有效令牌时拒绝且不调用服务，R3）；随后打印结果状态/新令牌/是否坏档及 `RawTextPresence`（服务按既有读档路径维护）。**`Dirty=true`**：第一次点击仅武装 `ReRead` 并 warning 记录“当前有未保存修改；限时（D-C-3 统一 15 秒）内再次点击同一按钮将放弃这些未保存修改，并从当前存档对象内存 modData 重新读取（不读取磁盘）；点击其他按钮/超时/会话变化将取消”；限时内第二次点击同一按钮且绑定校验 + `IsDirty==true && Status==Loaded` 通过才执行 `OnGameLoadedNormal()`。执行成功：旧令牌失效、新令牌签发、`Dirty=false`、状态为当前内存 `modData` 中最近写入/已加载内容；日志明确“仅从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）；旧令牌已失效，新令牌已签发；未写入存储” | `OnGameLoadedNormal()`、面板确认状态 | 确认校验失败/超时/换档/新游戏/重新加载/Shutdown/其他按钮 → 取消且不改状态/Dirty/存储；`OnGameLoadedNormal` 内部异常自行锁定并按既有读档语义处理，不写存储；日志禁止“从磁盘重新加载”措辞 |
| 存档 | 打印存储原文与长度 | 先打印 `service.RawTextPresence`：`Unknown` 写“尚未成功读取：原始内容未知（如读档读取异常/未完成读取）”；`KeyAbsent` 写“已确认状态键不存在”；`ValueNull` 写“键存在且成功读取为 null”；`ValueString` 则打印 `RawText` 长度与全文（空串 `""` 明确标出长度 0，不等同于 null/不存在）。坏档时注明“以下为坏档锁定保留的原始存储文本（或尚未确认原因）”；不得仅因 `RawText==null` 写成“(null)” | `RawText`、`RawTextPresence`（已实现） | 不直接调用后端、不重试修改；不修改状态或存储；未知不伪装成 null/不存在 |
| 存档 | 强制重置本模组数据（需先启用测试模式；连续点击两次确认）（tall） | **先检查 R5 门禁：`service.IsTestModeEnabled(token)==false`（默认关闭/已失效）→ 直接拒绝并解除/不武装、不调用服务、不写存储**。第一次点击：门禁有效且 `Status` 为 `Loaded` 或 `BadLocked` 且活动/令牌有效 → 武装 `ForceReset`，warning 记录“测试模式已启用（仅内存）、将放弃当前状态/未保存修改并重置为默认状态；仅测试存档副本使用；限时（D-C-3 统一 15 秒）内再次点击同一按钮确认；成功后门禁因换发令牌自动关闭”；不执行；否则拒绝不武装。第二次点击（限时内）：绑定/前置复核与门禁再次复核通过 → 用 `CurrentToken` 调 `TryForceReset(token, out replacedRaw, out err)`（服务内写入前再复核门禁）；服务先确认原始存储三态（`Unknown` 重试读取，失败拒绝）、准备内存状态段（`Loaded` 序列化失败拒绝）、写双段快照并读回校验（失败拒绝），成功才写默认 JSON；成功日志含原始存储三态与原文/长度、内存状态段内容（`present` 全文或 `not_applicable`）、原状态/`Dirty`、存档身份、UTC 时间、快照结果、默认状态已写入内存及“待游戏保存流程落盘（未验证磁盘持久化）”，并打印新令牌（旧令牌已失效）；失败记原因且不假装成功、不改状态/`Dirty`/存储/令牌；结束后解除武装 | `TryForceReset`（新增）、`CurrentToken`、`RawText` | 第一次只武装不执行；超时/其他按钮/会话变化解除；`NotLoaded`/未活动/`Shutdown`/无效令牌不武装；失败时原状态/原文保持；不得绕过服务写存储 |
| 测试 | 写一条测试日志 | 保留 M0 行为，输出时间戳 | `ModLog` | — |
| 测试 | 运行规则自检（纯函数，不改状态/不写存储） | 在临时 `new LunState()` 副本上跑少量固定断言（成瘾档边界 0/1/4/5/8/9/12、每日增量 0/1/1.5/2、E 公式与 ≥30 判定、越界 0.5 步长夹取、每日 tick 同日去重/水位推进、好感 0–100 夹取、`CompleteOpportunity` 先置 open 后 +20 与 rank 重算、服务价格与越权表若干），逐条或汇总写 PASS/FAIL 日志；**首行注明“当前规则层为 M1-A rev2 验收口径（旧 +3 / 旧 ID），不含 D-61 与 2026-12-25 购买/检测修订”**；绝不读写服务状态与 `ModHelper` | `LunRules` 纯函数 | 任一条失败只记日志，不改变游戏/模组状态；自检异常捕获 |
| 测试 | 旧会话令牌写入测试（预期被拒绝） | 要求 `!service.IsDirty`（否则拒绝并提示先保存或使用已带确认的“重新读取”，不得悄悄丢弃修改）；记录旧令牌 `tokenA = CurrentToken`；调用 `service.OnGameLoadedNormal()`（当前内存 modData 重新读，签发 `tokenB`，`tokenA` 失效）；分别用 `tokenA` 调 `TryMutate`（设置临时改动）与 `TrySave`，期望均返回 `false` 且错误含“会话令牌无效”；用 `TryCopyState(tokenB)` 确认状态未变、`Set` 未发生（原文长度/内容不变）；日志 PASS/FAIL、旧令牌/新令牌、拒绝原因 | `CurrentToken`、`OnGameLoadedNormal`、`TryMutate`、`TrySave`、`TryCopyState` | 若旧令牌被接受 → 记 `【FAIL】` 醒目日志（但仍不绕过服务）；若 `Dirty==true` 拒绝执行并说明原因；`OnGameLoadedNormal` 失败时记录并停止 |
| 测试 | 启用测试模式（仅测试副本，默认关闭；连续点击两次确认）（tall） | 入口校验通过且 `Status` 为 `Loaded`/`BadLocked` → 第一次点击仅武装 `EnableTestMode` 并 warning（默认关闭、不持久化、仅限独立测试副本、限时 15 秒内再次点击将为当前会话启用）；第二次点击确认通过 → `service.TryEnableTestMode(confirmedToken, out err)` 启用并绑定当前 store/runID/slot/令牌代次，日志打印绑定身份；失败保持未启用/原状态、不写存储 | `TryEnableTestMode`、确认状态机 | 无会话/状态不符不武装；点击其他按钮/超时/会话变化取消；不得自动启用或持久化门禁 |
| 测试 | 关闭测试模式（立即生效） | 解除确认并调用 `service.DisableTestMode()`（幂等），日志记录是否原本启用；不修改状态/令牌/存储 | `DisableTestMode` | 无会话按入口拒绝；关闭后强制重置/注入坏档恢复默认拒绝 |
| 测试 | 注入坏档并重新读取（需先启用测试模式；仅测试副本，连续点击两次确认）（tall） | **先检查 R5 门禁：`service.IsTestModeEnabled(token)==false` → 直接拒绝并解除/不武装、不调用写入委托、不写存储**。第一次按 `InjectBad` 武装规则（要求 `Status == Loaded`）；第二次点击（限时内且绑定/前置校验与门禁再次复核通过）：通过 Main 注入的测试写入委托（Main 独立复核门禁与固定载荷）调用同一 `ModHelperSaveBackend.Set` 写入唯一固定非法载荷 `{"schema":1,"favor":-1}`（当前内存 modData 状态键），随后立即调用 `service.OnGameLoadedNormal()`（重新读取后门禁自动关闭）；检查 `Status == BadLocked` 且 `RawText` 与载荷逐字符相等，日志 `【PASS/FAIL】`、载荷全文、LoadError；若已 `BadLocked`/`NotLoaded` 则拒绝并提示先恢复；**Dirty=true 时 injecting 会覆盖未保存修改，须在警告文案中说明** | Main 的测试写入委托 + `OnGameLoadedNormal` + 服务属性 | 写入失败/未进入 BadLocked → 记 FAIL 并保留如实现状；绝不写入正式存档槽（日志警告“仅测试副本”）；结束后武装解除 |

**两击确认（强制重置 / 注入坏档 / Dirty 重新读取 / 启用测试模式共用一套机制，各自独立武装）：**

- 状态字段（`F9ConfirmState`）：`ArmedAction`（None / ForceReset / InjectBad / ReRead / EnableTestMode）、`ArmedToken`（捕获自 `CurrentToken` 的 `SaveSessionToken` 引用）、`ArmedRunId`（`ArmedToken.RunId`）、`ArmedSlotId`、`ArmedGeneration`、`ArmedStore`（`ArmedToken.Store` 引用，仅作同一引用比较，不对外暴露）、`ArmedAtUtc`。
- 第一次点击：若服务无有效令牌、动作前置不满足 → 直接提示失败，不武装；否则 `Cancel()` 后记录武装并写 warning 级日志（说明后果、仅限测试副本/将放弃未保存修改、限时秒数、任何其他按钮点击/超时/会话变化会取消），**不执行任何写操作**。
- 第二次点击（同一按钮，限时内）：检查 (a) `DateTime.UtcNow - ArmedAtUtc <= 窗口（D-C-3 统一 15 秒）` 且时间不倒退；(b) 服务 `IsActive` 且 `CurrentToken` 非空；(c) `service.IsTokenCurrent(ArmedToken)` 为真（同时覆盖代次、当前会话 store、当前 store 引用、runID 等）；(d) 当前令牌的 `Generation/RunId/SlotId/Store` 与武装记录一致（同一引用/严格相等）；(e) 动作匹配与对应状态前置（见上）。任一不满足：解除武装并记“确认已失效（超时或会话/存档已变化），本次未执行，请重新连续点击两次”（或超时情形下说明已重新进入确认态），**不改状态/Dirty/存储**。
- 任何其他 F9 按钮点击 → 先解除所有武装；`OnDisable`/面板重建 → 新建面板实例天然清空；超时后再次点击同一按钮 → 视为取消旧确认并重新武装（不执行）。
- 执行前/后都写 `Log` 级操作日志（含 UTC 时间、slot、runID、令牌代次、动作、结果），确保日志可追溯；不记录敏感信息之外的内容，仅用于本地测试。

### 3.3 服务扩展：受控强制重置 `TryForceReset` 与测试模式门禁（D-C-2=B、R1/R2/R5 已落实；R2 已正式采纳）

> 目标：按创作者决定 D-C-2=B，`Loaded` 与 `BadLocked` 均允许强制重置，重置目标为符合当前 `LunStateCodec` 规范的默认状态 JSON；同时满足“重置前记录原文/快照、二次确认、不绕过服务不变量、失败不假装成功、不暴露可修改的正式状态”的要求；**不提供任何绕过令牌/状态检查的“测试后用”入口**。R1/R3 为审查明确要求，R2 已由创作者 rev4 正式采纳（见 §6.1/§6.2），R5 为第一轮代码审查要求（默认关闭的测试模式门禁），第二轮审查已确认 R5 门禁代码审查通过；R6 文档同步由 rev5 补齐；均不改变 D-C-1/D-C-2/Dirty 重读决定。

**实现签名与常量（M1-C-1 已提交；R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26））：**

```csharp
public const string PreResetSnapshotKey = "lun_state_v1_pre_reset_snapshot";

/// <summary>原始状态键内容确认状态（M1-C 新增只读标记；已实现，用于 R1）。</summary>
public enum LunRawTextPresence
{
    Unknown = 0,     // 尚未成功读取（Has/Get 抛异常、未执行读取、读档异常等）
    KeyAbsent = 1,   // 已确认状态键不存在（Has=false）
    ValueNull = 2,   // 已确认状态键存在且成功读取为 null
    ValueString = 3  // 已确认状态键存在且成功读取为具体字符串（含空串 ""）
}

public bool TryForceReset(SaveSessionToken token, out string replacedRawText, out string error)

// R5 测试模式门禁（默认关闭、仅内存、不持久化；绑定 store/runID/slotId/令牌引用与代次）
public bool TryEnableTestMode(SaveSessionToken token, out string error)
public bool DisableTestMode()
public bool IsTestModeEnabled(SaveSessionToken token)
// Core/TestModeGate.cs：ApprovedBadPayload = "{\"schema\":1,\"favor\":-1}"；TryEnable/TryAuthorize/TryAuthorizeTestWrite/Disable
```

> `RawTextPresence` 已实现为只读属性（返回 `LunRawTextPresence`），与 `RawText` 同步在构造、`OnGameLoadedNormal`、`OnNewGameStarted`、`TrySave`、`TryForceReset`、`Shutdown` 全部路径维护；不改变既有 `RawText`/状态语义，只消除 `RawText == null` 的三义歧义（**禁止仅凭 `RawText == null` 判断原文可用性**）。

**`RawTextPresence` 维护表（严格对应 `fe04d4f` 现有读档路径，实现时逐条复核）：**

| 路径 | `RawText` | `RawTextPresence` | 备注 |
|---|---|---|---|
| 构造后 / `OnGameLoadedNormal` 重置 / `Shutdown` | null | Unknown | 尚未确认 |
| `OnGameLoadedNormal`：`Has` 抛异常 → `BadLocked` | null | Unknown | 键存在性未知；`TryForceReset` 必须重试读取（R1） |
| `OnGameLoadedNormal`：`Has=false` → `Loaded` 默认 | null | KeyAbsent | 已确认键不存在 |
| `OnGameLoadedNormal`：`Get` 抛异常 → `BadLocked` | null | Unknown | 键存在已知、值未知；`TryForceReset` 必须重试读取（R1） |
| `OnGameLoadedNormal`：`Get` 成功返回 null → 解析失败 `BadLocked` | null | ValueNull | 已确认键存在、成功读取为 null（非读取失败） |
| `OnGameLoadedNormal`：`Get` 返回非法字符串（含空串 `""`）→ `BadLocked` | 该字符串（空串为 `""`，非 null） | ValueString | 已确认原文可用（空串亦为具体字符串） |
| `OnGameLoadedNormal`：`Get` 返回合法 JSON → `Loaded` | 该 JSON | ValueString | 已确认原文可用 |
| `OnGameLoadedNormal` 外层 catch → `BadLocked` | 保守置 null | Unknown | fail-closed；须重试读取确认后才可快照/重置 |
| `OnNewGameStarted` 正常 → `Loaded` 默认 | null | Unknown | 新游戏不读取旧存档数据；键是否存在由后续 `TryForceReset` 重试确认 |
| `OnNewGameStarted` 异常 → `BadLocked` | null | Unknown | 未完成读取；`TryForceReset` 必须重试确认 |
| `TrySave` 成功 | 写入的 JSON | ValueString | 已写入当前存档对象内存 |
| `TryForceReset` 成功 | 默认状态 JSON | ValueString | 已写入当前存档对象内存 `modData`（快照键另行写入并读回校验）；待游戏保存流程落盘（未验证磁盘持久化）；旧令牌失效并换发新令牌；R5 门禁随换发令牌自动关闭 |

> 不变量：`ValueString` ⇔ `RawText != null`（空串是有效字符串）；`KeyAbsent`/`ValueNull` ⇔ `RawText == null`；`Unknown` 时 `RawText` 必为 null 且不得被解释为“不存在”或“读到 null”。所有读取异常/外层 catch 一律保守落到 `Unknown`，宁重试不误判。

**契约（实现时必须逐条满足，并补离线测试）：**

| 阶段 | 规则 |
|---|---|
| 入口前置 | 与 `TrySave` 相同：`TryPrepareWriteAccess(token, out store, out error)`（`active` → store 非 null → 空 `runID` 过渡刷新 → `guard.TryValidate`）。任一失败返回 `false`，不触碰状态、不写快照键/状态键、不重试读取、不换令牌（空 `runID` 过渡导致旧空令牌失效的语义同 S-22/S-76）。**随后立即执行 R5 门禁复核（`testModeGate.TryAuthorize(store, runId, slotId, token, out gateError)`）：默认关闭、未启用或绑定失效返回 `false`（错误含“测试模式门禁拒绝”/“测试模式未启用”/“测试模式已失效”），不调用任何后端读写（`Set/Get/Has=0`）、不写快照键/状态键、不改状态/原文信息/`Dirty`/`LoadError`/令牌** |
| 测试模式门禁（R5） | `TestModeGate` 为构造必填依赖（传 null 抛 `ArgumentNullException`）；`TryEnableTestMode` 仅允许活动服务、有效当前令牌、`Loaded`/`BadLocked`，绑定当前 store 引用/runID/slotId/令牌引用与代次；`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功换发令牌/`Shutdown` 立即关闭门禁；门禁失效时自动关闭；日志记录启用/关闭/拒绝原因。门禁不改变后续 R1/R2/状态语义 |
| 状态要求 | 仅允许 `Status == Loaded` 或 `Status == BadLocked`；`NotLoaded` 返回 `false`（“状态尚未加载，无法重置”）；服务未活动/`Shutdown` 后由入口前置拒绝。**`BadLocked` 允许重置，但必须先按“原始存储内容确认（R1）”成功确认三态后才能继续**；`Loaded` 同样允许（覆盖当前有效状态，须两击确认 + 快照保障） |
| 捕获开始信息 | 进入时记录：`statusBefore`、`rawTextBefore`、`rawPresenceBefore`、`dirtyBefore`、`loadErrorBefore`、`runIdAtStart`、`slotIdAtStart`、令牌代次（`token.Generation`）、`nowUtc`；用于日志/快照元数据与失败不变量。记录后到成功提交前不得改写这些服务字段 |
| 生成默认状态 | 用 `LunStateCodec.TrySerialize(new LunState(), out defaultJson, out err)` 得默认 JSON；再 `LunStateCodec.TryDeserialize(defaultJson, out commit, out err)` 生成**独立提交对象**（不暴露外部）。任一步失败返回 `false`，原状态/原文/锁定/`Dirty`/令牌保持 |
| **内存状态快照准备（R2 已采纳）** | `statusBefore == Loaded`：要求 `state != null`；调 `LunStateCodec.TrySerialize(state, out memoryStateJson, out memErr)` 校验并序列化当前内存状态（含未保存修改）；失败 → **立即拒绝重置**（error 含“当前内存状态序列化失败，无法记录重置前内存状态，已拒绝重置：…”），不写快照键/状态键、不改任何字段/`Dirty`/令牌；成功则 `memoryStatePresence=present`，待写入快照内存段。`statusBefore == BadLocked`：按既有不变量 `state == null`，记 `memoryStatePresence=not_applicable`（不调用序列化）；若发现 `state != null`（不变量异常）则 fail-closed 拒绝，不写任何存储 |
| **原始存储内容确认（R1）** | 目标：得到可写入快照的已确认三态 `absent` / `value_null` / `value_string`（`value_string` 对应原文 `storageRaw`）。<br>1. 若 `rawPresenceBefore` 为 `KeyAbsent`/`ValueNull`/`ValueString` 且与 `rawTextBefore` 一致（`ValueString` 要求非 null；`KeyAbsent`/`ValueNull` 要求 null；不一致视为不变量异常，fail-closed 拒绝）→ 直接映射：`KeyAbsent→absent`、`ValueNull→value_null`、`ValueString→value_string`（`storageRaw=rawTextBefore`）。<br>2. 若 `rawPresenceBefore == Unknown`（`Has` 抛异常、`Get` 抛异常导致的 `BadLocked`，以及 `OnNewGameStarted` 后未读取、外层 catch 等）→ **必须先重新尝试读取当前状态键（只读）**：调用 `backend.Has(ModDataNamespace, StateKey)`（try/catch；抛异常 → 拒绝，error 含“原始存档内容未能确认（读取状态键存在性异常），已拒绝重置”）；`Has=false` → 确认 `absent`；`Has=true` → 调用 `backend.Get(ModDataNamespace, StateKey)`（try/catch；抛异常 → 拒绝，error 含“原始存档内容未能确认（读取状态键值异常），已拒绝重置”）；返回 null → 确认 `value_null`；返回字符串（含空串 `""`）→ 确认 `value_string` 且 `storageRaw=该字符串`。<br>3. **重试读取只作为本次重置的局部证据**：不提前写入 `rawText`/`rawTextPresence`/`loadError`/`status`/`state`；重试失败或后续任一步失败时这些字段与 `Dirty`/令牌全部保持调用前值；只有整个 `TryForceReset` 成功才统一更新为 `Loaded/defaultJson/ValueString/Dirty=false`。<br>4. **`rawTextBefore == null` 绝不能直接当作 `value_null` 或 `absent`**；必须依靠 `rawPresenceBefore` 或成功重试确认。`Unknown` 未确认前禁止进入快照/写入步骤。<br>5. 重试成功但快照/写状态键/写前令牌校验失败时，已重试读到的内容仅出现在日志/失败说明中，不写回服务字段 |
| **重置前快照（强制前置；失败即拒绝；R1+R2）** | 快照键 `PreResetSnapshotKey`（同 `ModDataNamespace`，不影响 `StateKey` 读取）。payload 为固定前缀纯文本信封 `M1C_PRE_RESET_SNAPSHOT_V1`，字段采用固定标签 + 换行分隔，原文与内存 JSON 使用 UTF-8 Base64（避免换行/分隔符/空串歧义）；元数据含 `capturedUtc=<ISO-8601 UTC>`、`statusBefore=Loaded 或 BadLocked`、`dirtyBefore=true 或 false`、`slotId=<int>`、`runId=<string>`、`tokenGeneration=<int>`。明确两个独立段：<br>• **存储原文段**：`storagePresence=absent 或 value_null 或 value_string`；`storageRawLength=<N>`；`storageRawBase64=<...>`。三态严格互斥：`absent` 与 `value_null` 的 Base64 均为空、长度 0，仅由 `storagePresence` 区分；`value_string` 即使原文为空串 `""` 也记 `value_string`（长度 0、Base64 为空）；非空串按 UTF-8 Base64 可精确还原。<br>• **内存状态段（R2，已采纳）**：`memoryStatePresence=present 或 not_applicable`；`memoryStateLength=<M>`；`memoryStateBase64=<...>`。`present` 来自“内存状态快照准备”的 `memoryStateJson`（与存储段严格分开、独立标签）；`not_applicable`（`BadLocked`、`state==null`）时长度 0、Base64 为空。<br>写入与校验：先 `backend.Set(ModDataNamespace, PreResetSnapshotKey, snapshotPayload)`，再 `backend.Get(ModDataNamespace, PreResetSnapshotKey)` 读回并**逐字符比对等于 `snapshotPayload`**。Set 抛异常、Get 抛异常、读回 null/不一致 → **快照记录失败**：返回 `false`，不写状态键、不改 `state/status/rawText/rawTextPresence/dirty/loadError`、不换令牌，记 Error“重置前快照记录失败，已拒绝重置：…”并记录失败结果。快照键不删除、不写 null/空串；快照仅写内存 modData，不代表落盘 |
| 记录原文/日志 | 无论成功或失败（含重试失败），日志记录：UTC 时间、`slotId`、`runID`、令牌代次、原 `Status`、原 `Dirty`、`LoadError`、原始存储确认结果与 `RawTextPresence`：`absent` 写“已确认状态键不存在”；`value_null` 写“键存在且成功读取为 null（非读取失败）”；`value_string` 输出完整原文与长度（空串明确标记长度 0）；`Unknown` 且重试失败写“原始内容未知（未确认），未执行快照/重置”。`Loaded` 时输出 `[存储原文段]` 与 `[内存状态段]` 两个带标签区段（内存段输出 `memoryStateJson` 全文与长度；`BadLocked` 明记 `memoryStatePresence=not_applicable`），不得混写；同时记录快照写入/读回结果与操作结果。成功时另记“重置后默认状态 JSON（长度=M）”全文。成功口径必须注明“已写入当前存档对象内存 modData，待游戏保存流程落盘（未验证磁盘持久化）” |
| 写前再校验 | 与 `TrySave` 相同：写状态键前重新读取 `NormalizeRunId(getRunId(store))` 并 `guard.TryValidate(token, store, runIdNow, out why)`；失败返回 `false`，不写状态键、不改字段/令牌；快照若已写保留作证据；记录失败结果 |
| 写入状态键 | `backend.Set(ModDataNamespace, StateKey, defaultJson)`；若抛异常：返回 `false`，**内部 `state`、`status`（含 `BadLocked`）、`rawText`、`rawTextPresence`、`loadError`、`dirty`、令牌全部不变**；原坏档仍锁定、原文信息保留；记 Error 并记录失败结果，绝不假装成功。语义沿用 `TrySave`：`Set` 未抛异常即视为写入当前存档对象内存 `modData`（void 无回执，不读回状态键、不代表落盘；快照另做读回校验） |
| 成功后状态 | `replacedRawText`：`value_string` 时为确认到的原存储字符串；`absent`/`value_null` 时为 null（区分见快照 `storagePresence` 与日志）。随后 `state = commit`（独立默认对象）；`status = Loaded`；`rawText = defaultJson`；`rawTextPresence = ValueString`；`dirty = false`；`loadError = null`；**调用 `guard.BeginSession(store, runIdAfter, slotIdAfter)` 签发新的有效会话令牌**（旧令牌立即失效；日志打印新令牌），并关闭测试模式门禁（`testModeGate.Disable()`，后续破坏性操作须重新人工启用），`error = null`；Info 日志：“强制重置完成（调试/测试用途）：重置前存储/内存证据已记录（双段快照键写入+读回校验一致；日志附原文与长度）；已把默认状态 JSON 写入当前存档对象内存 modData（字符数=N），待游戏保存流程落盘（未验证磁盘持久化）；旧令牌已失效，已签发新令牌；测试模式已随换发令牌自动关闭”。`Dirty=false` 语义：默认 JSON 已写入当前存档对象内存 `modData`，不代表磁盘已写入 |
| 失败不变量 | 任一失败/异常（含默认生成失败、内存序列化失败、读取重试失败、快照写入/读回失败、写前令牌复核失败、状态键写入异常）：内部 `state`、`Status`（坏档锁定保持）、`RawText`、`RawTextPresence`（`Unknown` 失败仍为 `Unknown`）、`LoadError`、`Dirty`、当前会话令牌均保持调用前值；不写快照（若在快照前失败）或快照保留（若快照已成功写入，作为证据）；不写状态键（除非状态键 `Set` 抛异常前底层可能部分写入，此时按“未确认写入”如实报告）；不写 null/空串、不删除任何键；不向外抛异常；错误原因明确并记录失败结果 |
| 边界 | `Loaded` 且 `Dirty=true`：允许；双段快照同时记录存储原文段与当前内存状态段（`memoryStateJson` 含未保存修改，两段明确区分）；重置丢弃未保存修改，`Dirty=false`。`Loaded` 且 `RawTextPresence=KeyAbsent`（无键读档）：快照 `storagePresence=absent`、内存段 `present`（默认状态 JSON），成功后 `RawText=defaultJson`、`RawTextPresence=ValueString`。`Loaded` 且 `RawTextPresence=ValueString`（含空串 `""`）：快照保留原文/空串标记。`Loaded` 且 `RawTextPresence=Unknown`（如新游戏后未读取）：先重试读取确认 absent/value_null/value_string 后才继续；重试失败拒绝。`BadLocked` 且 `ValueString`（非法 JSON 原文）/`ValueNull`（成功读到 null）：可直接双段快照（内存段 `not_applicable`）后重置；`BadLocked` 且 `Unknown`（`Has/Get` 异常或读取未完成）：必须先重试读取成功确认三态，失败则拒绝并保持 `BadLocked`。不删除 `StateKey`、不写 null/空串（否则 `TryDeserialize` 会判坏档）；不影响其他 `modData` 键（其他模组键、快照键自身）；不改 `schema`（默认 `1`）；不碰 `LunRules`、不调用游戏 `SaveGame`、不自动保存 |

**关于“正常 `Loaded` 状态强制重置是否需要快照”的分析结论**：需要。`Loaded` 时覆盖的是当前有效状态（可能含已保存但尚未落盘、或含 `Dirty` 未保存修改），若不留重置前存储原文与当前内存状态，事后无恢复依据；`BadLocked` 同样需要保留坏原文证据。按审查要求采用“**快照记录失败即拒绝重置**”，并将“快照记录”落实为可判定成败的“快照键写入 + 读回逐字符校验”（日志回调异常被 `SafeLog` 吞掉、不能作为拒绝依据）；日志同时记录完整元数据、存储原文与内存状态。快照键采用固定前缀信封，明确区分存储三态与内存段两态，避免 `null`/空串/分隔符造成证据歧义。`BadLocked` 由读取异常产生时原始内容尚未确认，必须先重试读取（R1），不能把 `RawText=null` 当作“无原文/原文为 null”直接覆盖。双段内存快照 R2 已由创作者 2026-12-26 正式采纳并随 M1-C-1 实现，不再待确认。

**离线测试（第 23 组，编号 S-70–S-89，共 20 项 / 140 条断言，见 `tests/reports/m1-c/report.md`；原 920 条全部保留；R5 后总数为 1161 PASS / 0 FAIL）：**

> **R5 夹具说明**：以下 S-70–S-89 用例验证 `TryForceReset` 本体语义（三态/重试/快照/令牌/不变量），因门禁默认关闭，测试夹具在准备阶段对相应服务显式调用 `TryEnableTestMode(svc.CurrentToken)`（共 37 处，测试辅助 `EnableTestModeForFixture`，失败即抛出使夹具错误可见）；未删除/弱化任何原断言。门禁默认关闭拒绝、固定载荷限制、自动失效与会话绑定由第 26 组 `TestTestModeGate`（S-110–S-121，41 条）独立覆盖。

| 编号 | 操作 | 预期结果 | 失败判据 |
|---|---|---|---|
| S-70 | `Loaded`（`RawTextPresence=ValueString`，有原文 JSON、`Dirty=false`）调用 `TryForceReset` | 返回 `true`；快照 payload 明确含 `storagePresence=value_string` 且存储段解码等于原 `RawText`，以及独立的 `memoryStatePresence=present` 且内存段解码等于当前状态经 `LunStateCodec.TrySerialize` 的 JSON（分段标签不混）；元数据含 UTC/slot/runID/令牌代次/`statusBefore=Loaded`/`dirtyBefore=false`；`Set` 顺序：快照键 → 读回校验 → 状态键默认 JSON；`replacedRawText` 等于原 `RawText`；`Status=Loaded`、`RawText=defaultJson`、`RawTextPresence=ValueString`、`Dirty=false`、`LoadError=null`；旧令牌 `IsTokenCurrent=false`、新 `CurrentToken` 有效且代次更高；日志含两段标签、原原文全文与长度、快照结果及“内存 modData/未验证磁盘持久化”口径 | 未按顺序写快照或未读回；快照缺任一段/分段混淆；存储或内存段内容不符；状态/默认值/`RawTextPresence` 不符；旧令牌仍有效；未换新令牌；日志声称落盘；`Dirty` 非 false |
| S-71 | `BadLocked`（原文为非法 JSON、`RawTextPresence=ValueString`）调用 `TryForceReset` | 返回 `true`；快照 `storagePresence=value_string` 且完整坏原文可还原，`memoryStatePresence=not_applicable`（长度 0、Base64 空）；`replacedRawText` 逐字符等于坏原文；`Status` 从 `BadLocked → Loaded`；`LoadError=null`；状态默认；`RawText=defaultJson`；`RawTextPresence=ValueString`；`Dirty=false`；新令牌有效；随后新令牌 `TryCopyState/TryMutate/TrySave` 正常；日志含坏原文、`memoryStatePresence=not_applicable` 与成功口径 | 坏原文未进快照/丢失；内存段非 `not_applicable` 或内容缺失；仍 `BadLocked` 或 `LoadError` 残留；旧令牌仍有效；修改保存仍被拒；日志缺原文 |
| S-72 | `Loaded` 且 `Dirty=true` 调用 `TryForceReset` | 返回 `true`；快照两段内容明确不同且标记分明：存储段=`storagePresence=value_string` 且为重置前 `rawText`（上次写入/加载的存储 JSON，不含未保存修改），内存段=`present` 且为当前内存状态序列化 JSON（含未保存修改）；元数据 `statusBefore=Loaded`/`dirtyBefore=true`；未保存修改丢弃；状态为默认；`Dirty=false`；`RawText=defaultJson`；`RawTextPresence=ValueString`；新令牌有效；`Set` 快照+状态键各 1 次；日志/警告口径含“放弃未保存修改”并分别标出两段 | 两段内容混淆或内存段取成存储原文；快照值错误；仍保留旧脏值；`Dirty=true`；未换令牌；未提示放弃修改 |
| S-73 | `NotLoaded`（服务构造后未读档/未建立新会话）调用 `TryForceReset` | 返回 `false`；`Set=0`、无快照/状态键写入、无重试读取；无令牌变化；状态保持 `NotLoaded`；错误原因明确“状态尚未加载”；日志记录失败结果 | 返回 true；发生任何写入/读取或重试；状态/令牌被改 |
| S-74 | `Shutdown()` 后（或服务未活动）调用 `TryForceReset` | 返回 `false`；无 `Set`、无重试读取、无快照/状态写入；`Status=NotLoaded`、`state=null`、`CurrentToken=null`；无异常外抛；日志/错误表明服务已停用；重复调用仍拒绝 | 返回 true；任何写入/读取；令牌/状态复活；外抛异常 |
| S-75 | 过期令牌/跨会话旧令牌/旧存档引用/旧 runID 调用 `TryForceReset` | 全部返回 `false`；`Set=0`、无重试读取、无快照；当前会话状态/原文/锁定不受影响；错误原因含“会话令牌无效”及 guard 原因；失败不换令牌 | 任一旧令牌被接受；发生写入/读取；当前状态/令牌被改 |
| S-76 | 空 `runID` 过渡（新游戏 `InitialSave` 前；以及 `runID` 生成后）调用 `TryForceReset` | `runID` 仍为空：当前令牌可执行成功（快照+状态键写入、换新令牌）；`runID` 已生成但传旧空 `runID` 令牌：入口前置刷新后旧令牌被拒（`false`、`Set=0`、无重试读取），改用刷新后的 `CurrentToken` 重试成功 | 与 `TrySave` 语义不一致；旧空令牌被接受；未刷新/未换令牌；入口失败却发生读取/写入 |
| S-77 | 快照成功后才允许状态键写入（顺序与读回校验） | Fake 后端记录调用序列：`Set(snapshot)` → `Get(snapshot)` 读回逐字符等于 payload → `Set(state, defaultJson)`；读回值/顺序不符即测试失败；`replacedRawText`、状态、结果均正确 | 未快照先写状态键；未做读回比对；顺序不符 |
| S-78 | 快照写入失败：Fake 在写 `PreResetSnapshotKey` 时抛异常（`Loaded` 与 `BadLocked` 各测；含 `BadLocked Unknown` 与 `BadLocked ValueString`） | 返回 `false`；错误含“快照记录失败”；不写状态键（`Set` 仅失败的快照尝试）；内部 `state/status/rawText/rawTextPresence/loadError/dirty` 与失败前完全一致（`BadLocked Unknown` 仍 `Unknown` 且原文 null，`BadLocked ValueString` 仍保留原文，`Loaded` 原值保留）；当前令牌仍有效；日志记录失败结果；无外抛 | 返回 true；状态键被覆盖；状态/原文信息/`RawTextPresence`/`Dirty` 改变；令牌被换；无失败日志 |
| S-79 | 快照读回失败：快照 `Set` 成功但 `Get(snapshot)` 抛异常或返回值不一致（两子情形；含 payload 被篡改） | 均返回 `false`；错误含“快照记录失败/读回校验失败”；状态键未写入；状态/原文信息/`RawTextPresence`/`Dirty`/令牌不变；日志记录失败结果；无外抛 | 返回 true；继续写状态键；状态/原文信息/`Dirty` 改变 |
| S-80 | 快照成功后状态键写入失败：Fake 在写 `StateKey` 时抛异常（`Loaded` 与 `BadLocked` 各测） | 返回 `false`；错误含写入异常/未确认写入；内部状态/`Status`/`RawText`/`RawTextPresence`/`LoadError`/`Dirty`/令牌全部保持；`BadLocked` 仍锁定；不假装成功；快照键保留（证据）；日志含失败结果；无外抛 | 返回 true；状态/锁定/原文信息被清；令牌被换；上报成功 |
| S-81 | `Loaded` 且 `RawTextPresence=KeyAbsent`（无键读档后）调用 `TryForceReset` | 返回 `true`；快照 `storagePresence=absent`、长度 0、Base64 空（不是 `value_null`、不写“(null)”）；内存段 `present` 且解码等于默认状态 JSON；写状态键默认 JSON 1 次；`replacedRawText==null`；`State=Loaded` 默认、`RawText=defaultJson`、`RawTextPresence=ValueString`、`Dirty=false`；新令牌有效；日志明确“已确认状态键不存在” | 未写快照或标成 value_null/(null)；`replacedRawText` 非 null；未写默认；状态/令牌不符；`RawTextPresence` 错误 |
| S-82 | 默认目标符合 `LunStateCodec` 规范且为独立提交对象 | `defaultJson` 可经 `LunStateCodec.TryDeserialize` 成功且字段等于 `new LunState()`（`Schema=1`/各默认值/集合空/`LowPotencyFeedbackPending=false`）；快照内存段在 `Loaded` 时等于该状态序列化；重置后的正式状态与临时副本互不影响（改 `TryCopyState` 副本不改变正式状态）；`RawText` 等于 `defaultJson` | 默认 JSON 无法反序列化/字段不符；暴露正式状态引用；副本可改正式状态；内存段缺失 |
| S-83 | 成功后的令牌语义 | 成功前捕获的 `token` 在成功后 `IsTokenCurrent(token)==false`；用旧令牌调 `TryCopyState/TryMutate/TrySave` 全拒且 `Set=0`；`CurrentToken` 非空、`Generation` 大于旧令牌、`IsTokenCurrent(新令牌)==true`，新令牌可正常 `TryCopyState/TryMutate/TrySave`；失败路径（S-73/S-75/S-78/S-80/S-87/S-89）不换令牌 | 旧令牌仍有效/仍可读写；未签发新令牌；失败路径错误换令牌 |
| S-84 | 成功后 `Dirty` 提交语义、保存与再次重置（双段快照） | 成功后 `Dirty=false`、`RawTextPresence=ValueString`；新令牌 `TrySave` 成功且 `Set` +1、`RawText` 不变；随后 `TryMutate` 修改使 `Dirty=true`，再次 `TryForceReset`：快照存储段=上一次默认 JSON（`value_string`）、内存段=`present` 且为含新修改的当前状态 JSON（两段内容不同且标签分明），重置成功；`Set` 再 +2；再次换发新令牌（前次令牌依次失效）；`Dirty=false` | `Dirty` 语义不符；再次重置快照两段混淆/未更新；状态/原文错误；未换令牌 |
| S-85 | 命名空间/其他键隔离与不删键 | 快照键位于 `plot_expansion_lun` 且 key 为 `lun_state_v1_pre_reset_snapshot`；其他键/其他模组同名键内容不变；重置只写快照键+状态键，不删除任何键、不写 null/空串；`OnGameLoadedNormal` 只读 `StateKey`，不因快照键存在而判坏档、不改变 `RawTextPresence` | 其他键被改/被删；写 null/空串；状态读取误读快照键；快照键命名/命名空间不符 |
| S-86 | （R1）`BadLocked` 由 `Has` 抛异常或 `Get` 抛异常导致（`RawText=null`、`RawTextPresence=Unknown`），随后后端恢复并调用 `TryForceReset`：a 重试 `Has=true` + `Get` 返回非法字符串；b 重试 `Has=false`；c `Has=true` + `Get` 返回 null；d `Has=true` + `Get` 返回空串 `""` | 调用前服务仍为 `BadLocked`/`RawText=null`/`RawTextPresence=Unknown`/原 `LoadError`（未提前提交字段）；重试只读成功确认三态后：a 快照 `value_string` 且还原等于该非法串；b `absent`（长度 0/Base64 空）；c `value_null`（长度 0/Base64 空，区别于 absent）；d `value_string`（长度 0/Base64 空，区别于 null/absent）；四种均重置成功：`Status=Loaded`、`RawText=defaultJson`、`RawTextPresence=ValueString`、`Dirty=false`、`LoadError=null`、新令牌有效、旧令牌失效；`Set` 仅快照+状态键各 1 次；日志记录重试确认结果 | 未重试即按 null/absent 处理；presence 或还原内容不符；重试成功却改写字段后失败未恢复；空串与 null/absent 混淆；缺快照/读回；状态/令牌不符；发生额外 `Set` |
| S-87 | （R1）`BadLocked Unknown` 重试仍失败：A `Has` 抛异常后重试 `Has` 仍抛异常；B `Get` 抛异常后重试 `Has=true` 但 `Get` 仍抛异常；C `Has` 抛异常后重试 `Has=true`、`Get` 抛异常；各调用 `TryForceReset` | 全部返回 `false`；错误含“原始存档内容未能确认”；`Set=0`（无快照、无状态键写入）；`Status` 仍 `BadLocked`、`RawText=null`、`RawTextPresence=Unknown`、`LoadError`/`Dirty`/令牌保持调用前值；日志记录重试失败与拒绝结果；无异常外抛 | 返回 true；任一 `Set`；状态/锁定/原文信息/`LoadError`/`Dirty`/令牌改变；`RawTextPresence` 错置为 KeyAbsent/ValueNull；无原因/日志；抛异常 |
| S-88 | （R1/R2）快照 payload 三态与双段结构：覆盖 `absent`（无键 Loaded）、`value_null`（Get 返回 null 的 BadLocked）、`value_string` 非空原文（Loaded/非法 JSON BadLocked）、`value_string` 空串 `""`（BadLocked）；以及内存段 `present`（Loaded 默认/脏状态）与 `not_applicable`（BadLocked） | 固定前缀 `M1C_PRE_RESET_SNAPSHOT_V1`；`storagePresence` 精确取 `absent`/`value_null`/`value_string` 且互斥；`storageRawBase64` 解码（value_string）逐字符等于确认原文（空串解码为空且长度 0 仍标记 `value_string`），`absent`/`value_null` 长度 0/Base64 空但 presence 不同；`memoryStatePresence` 精确取 `present`/`not_applicable`，`present` 解码等于 `LunStateCodec.TrySerialize(state)`，`not_applicable` 长度 0/Base64 空；含 `capturedUtc`/`statusBefore`/`dirtyBefore`/`slotId`/`runId`/`tokenGeneration`；两段标签分明不交叉；读回不一致按 S-79 拒绝 | 三态无法区分（尤其 absent/value_null/空串）；两段混写或标签缺失；元数据缺失/错误；解码内容不符；读回校验缺字段 |
| S-89 | （R2）`Loaded` 且 `Dirty=true` 时当前内存状态序列化失败：测试程序仅通过反射把服务私有 `state` 替换为经 `LunStateCodec.TrySerialize` 必失败的对象（模拟内部不变量被破坏；不在生产代码暴露任何接口/字段），调用 `TryForceReset` | 返回 `false`；错误含“当前内存状态序列化失败”；在任何存储写入前拒绝：`Set=0`（无快照键、无状态键）；内部 `state`/`Status`/`RawText`/`RawTextPresence`/`LoadError`/`Dirty`/令牌均保持调用前值；日志记录失败结果；无异常外抛 | 返回 true；写快照或状态键；字段/`Dirty`/令牌改变；继续重置丢弃无法记录的状态；抛异常 |

> S-89 的反射注入仅用于离线模拟不变量破坏，已随 M1-C-1 实现并保留；测试程序专用，不暴露生产接口（**不得删除该前置检查**）。

### 3.4 `Dirty` 状态下重新读取（按创作者决定修订）

> 按钮只从**当前 `PlayerStore.modData` 内存对象**读取当前状态键，**不是从磁盘重新读取/重新加载 `save_<slot>.es3`**；日志与首次确认提示必须明示这一点。

**行为规则：**

1. **入口检查**：`service == null || !service.IsActive` 或 `service.CurrentToken == null`（建议经纯入口令牌解析 helper，见 §3.2/§6.2）→ 只记日志“请先进入存档（当前无活动会话令牌）”，不调用服务、不武装、不写存储。**注意（R3）：`OnGameLoadedNormal()` 是无参方法，不接收 `SaveSessionToken`；入口检查在面板侧用 `CurrentToken` 完成，失败时根本不调用 `OnGameLoadedNormal()`，不存在“向其传 null 令牌”的调用形式。**
2. **`Dirty=false`**：允许直接读取。入口检查通过后单击按钮即调 `service.OnGameLoadedNormal()`（无参）；服务重新从当前内存 `modData` 读取（同 M1-B 读档语义）：签发新令牌（旧令牌立即失效）、状态按 `modData` 内容恢复（合法→`Loaded`、`RawTextPresence=ValueString`；无键→默认状态、`RawText=null`、`RawTextPresence=KeyAbsent`；非法字符串→`BadLocked` 保留原文、`RawTextPresence=ValueString`；读取异常→`BadLocked`、`RawTextPresence=Unknown`），不写存储（`Set=0`）、不改磁盘文件。日志记录结果状态、`RawTextPresence`、旧令牌失效与新令牌；不得声称从磁盘读取。
3. **`Dirty=true`**：
   - **第一次点击**：不执行读取、不调用 `OnGameLoadedNormal`、不改正式状态/`Dirty`/存储/令牌；只武装 `ReRead` 确认态（绑定当前 `SaveSessionToken`、存档对象引用、runID、slot、代次、动作、时间），并明确 warning 记录：“当前有未保存修改；限时（D-C-3 统一 15 秒）内再次点击同一按钮，将**放弃这些未保存修改**，并从当前存档对象内存 modData 重新读取（不读取磁盘）。点击其他按钮、超时、令牌失效、切换存档、新游戏、重新加载或停用都会取消确认。”
   - **限时内第二次点击同一按钮**：重新验证全部会话条件（活动、令牌仍为当前且 `IsTokenCurrent`、当前令牌代次/runID/slot/存档对象引用与武装记录一致）及动作前置（仍 `Dirty==true` 且 `Status==Loaded`）。全部通过 → 执行 `service.OnGameLoadedNormal()`（无参；旧令牌失效、新令牌签发），状态恢复到当前内存 `modData` 中最近一次已写入/已加载的内容（未保存修改被丢弃），`Dirty` 按读档结果置 `false`（坏档则 `BadLocked`、原文按读取结果保留、`RawTextPresence` 随之更新），`Set=0`，不写磁盘。任一校验失败 → 取消确认并记原因，**不执行、不清除原状态或 `Dirty`、不写存储**。
   - **取消条件**（满足任一即不得执行，且不改状态/`Dirty`/存储）：超时；点击其他 F9 按钮；令牌失效；切换存档（store 引用/runID/代次变化）；新游戏开始；重新加载（`OnGameLoadedNormal` 由生命周期触发后令牌换代）；`Shutdown`/停用；面板卸载重建。取消在下一次交互校验时生效（纯 UI 同步，无需事件订阅）；`OnDisable` 后旧面板实例销毁，武装态不复存在。
   - **若 `Dirty` 在确认期间变为 `false`**（例如被其他操作已保存）：第二次点击校验发现前提不再成立 → 取消确认，不执行本次读取，记日志提示当前已无未保存修改、请重新点击以直接读取（不静默执行，也不误丢数据）。
   - **读取到非法内存 JSON**：确认通过后实际执行属于正常读档路径；若内存 `modData` 中的状态 JSON 非法（成功读取到具体字符串），按 M1-B `OnGameLoadedNormal()` 既有语义进入 `BadLocked`、保留原文、`RawTextPresence=ValueString`、状态不可读、`Dirty=false`、`Set=0`、新令牌签发；这是读取结果而非确认失败，**不绕过编解码校验、不写回**。（按 S-C-4 沿用既有 `OnGameLoadedNormal` 语义，不新增旁路；若未来要求“读取到坏数据时保留旧内存状态/Dirty”，须另行设计并审查。）
4. **日志口径**：成功执行后日志明确“仅从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）；旧令牌已失效，新令牌已签发；未写入存储”；**禁止**“从磁盘重新加载”“重新读取磁盘存档”“已重载存档文件”等误导措辞。首次确认提示必须写明“放弃未保存修改”。

**离线与实机覆盖**：服务级内存重读语义见 §5.1 第 25 组；确认状态机见 §5.1 第 24 组；面板真实交互与跨生命周期取消见 §5.3 T-C-11～T-C-18。

### 3.5 `Main.cs` / `DebugPanel.cs` 接线调整

1. `OnEnable` 顺序（已实现）：`EnsureStateService()`（创建 `ModHelperSaveBackend` + **默认关闭的 `TestModeGate`** + `LunStateService`，门禁为构造必填依赖）→ `new DebugPanel(ModId, Log, stateService, TryWriteRawForTest)` → `Register()` → `SubscribeLifecycleHooks()`（仅两钩子；**不订阅 `OnHandlingNightlyServicesLate`**）。`DebugPanel` 面板本身不持有 `TestModeGate`，只通过服务方法 `IsTestModeEnabled/TryEnableTestMode/DisableTestMode` 操作与查询。
2. `TryWriteRawForTest(string raw, out string error)`（`Main` 私有方法，仅供 F9“注入坏档”测试按钮；**R5 已实现独立复核**）：不信任调用方，依次检查 (1) 服务/门禁存在且 `stateService.IsActive`；(2) `PlayerStore.HasInstance`（避免懒创建）；(3) `saveBackend` 存在；(4) `store = PlayerStore.Instance` 与 `token = stateService.CurrentToken` 均非 null；(5) `testModeGate.TryAuthorizeTestWrite(store, GetRunId(store), GetSlotId(store), token, raw, out gateError)`——门禁默认关闭/失效或载荷不逐字符等于 `TestModeGate.ApprovedBadPayload`（`{"schema":1,"favor":-1}`）均返回 false；(6) `stateService.Status == Loaded`。任一不满足直接拒绝并记 warning，**不调用后端 `Set`**；全部通过才通过同一个 `ModHelperSaveBackend.Set(LunStateService.ModDataNamespace, LunStateService.StateKey, TestModeGate.ApprovedBadPayload)` 写入常量（不接受任意原始字符串入参写入）；写入后由 F9 调服务 `OnGameLoadedNormal()` 走正式读取/锁定路径并自动关闭门禁。不接受任意 `modId`/key 参数，不暴露给其他调用方。
3. `OnDisable`：保持 `Shutdown()` → 退订（当前两钩子；若 M1-C-3 获批则再退订夜切钩子）→ 清引用 → `debugPanel.Unregister()` → 记日志；新增的 `DebugPanel` 引用释放后，确认武装态自然丢弃。
4. 日志文案更新：`Init`/`OnEnable` 不再写“M1-B…尚待实机验证”，改为“M1-C 调试面板已注册（M1-B 状态服务已接入；本模组不订阅夜切钩子、不自动保存）”；退订日志明确“已退订 OnGameLoadedNormal / OnNewGameStarted（不订阅夜切钩子）”。不得在任何阶段文档未验收前写“M1 完成”或“已实机验证”。
5. **M1-C-3 只读探查（仅设计；未获准执行）**：若另行获批，`Main` 才在 `SubscribeLifecycleHooks` 增加 `ModHook.OnHandlingNightlyServicesLate += HandleNightlyServicesLateProbe`（防重复）与对应退订；处理器只做只读日志记录（见 §3.8），不调用 `TrySave`、不调用 `OnGameLoadedNormal`/`OnNewGameStarted`、不写 `modData`、不换令牌、不抛异常。**当前方案不授权编写/订阅。**

### 3.6 日志口径（硬性）

| 场景 | 允许的表述 | 禁止的表述 |
|---|---|---|
| `TrySave` 成功 | “已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化” | “已保存到磁盘”“落盘成功”“持久化已验证”“已持久化” |
| `TryForceReset` 原始内容确认/快照成功/失败 | 成功：“原始存储已确认（absent/value_null/value_string 及对应原文或明确说明）；重置前取证已记录：[存储原文段] … [内存状态段] …（双段快照键写入并读回校验一致；日志附原文/内存状态 JSON 与长度）”；`Unknown` 读取异常重试失败：“原始内容未能确认（读取状态键异常），已拒绝重置；原状态/原文信息/存储/令牌未变”；快照失败：“重置前快照记录失败，已拒绝重置（原状态/原文信息/存储未变）” | “已备份到磁盘”“已修复磁盘坏档”“覆盖磁盘存档成功”；把 `Unknown/absent/成功读到 null/具体字符串` 混写为 `(null)` 或“无原文” |
| `TryForceReset` 成功 | “强制重置完成（调试/测试用途）；已写入当前存档对象内存 modData，待游戏保存流程落盘（未验证磁盘持久化）；旧令牌已失效并签发新令牌” | “已落盘修复”“已重置磁盘存档” |
| `TryForceReset` 失败 | “重置失败：<原因>；原状态/原文信息（含 `RawTextPresence`）/存储/令牌未变（未换令牌/未假装成功）” | “已重置但部分失败”“已自动修复”；把 `Unknown` 重试失败写成“快照成功” |
| 从当前存档对象重新读取 | “从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）；旧令牌失效、新令牌已签发；未写入存储” | “从磁盘重新加载”“重新读取磁盘存档”“重载存档文件” |
| Dirty 首次确认提示 | “当前有未保存修改；限时内再次点击同一按钮将放弃这些未保存修改并从当前存档对象内存 modData 重新读取（不读磁盘）” | “再次点击即从磁盘重新读取”“保存后读取” |
| `OnDisable` | “已停用/已退订/未写入存档（OnDisable 不自动保存）；测试模式已回到默认关闭” | “已自动保存退出” |
| R5 测试模式 | 启用：“测试模式已启用（仅内存、不持久化、默认关闭）：绑定 slotId=…，runID=…，令牌代次=…；仅限独立测试存档副本”；拒绝：“测试模式未启用/已失效（默认关闭）…未写存储”；关闭/自动关闭记录原因 | “测试模式已永久开启”“测试模式已保存到存档”“正式存档也可用” |
| 坏档 | “坏档锁定：JSON 解析/校验失败，已保留原文并禁止修改/保存（等待二次确认强制重置）”；锁定后仍禁止修改/保存/副本 | “已自动跳过/已忽略坏档”“可继续修改保存” |
| 磁盘重载验证 | “退出→重启→重新加载存档槽后状态一致（实机验证）” | 仅凭 F9 的“重新读取”或离线测试写“实机落盘通过” |
| 修改按钮 | 输出 `旧值→新值`（未变化时标注） | 隐藏夹取/未变化事实 |
| 夜切只读探查（仅 M1-C-3 获批） | “只读探查：记录触发/日期/服务状态/Dirty/生命周期信息；未调用 TrySave、未写 modData、未启用自动保存” | “已实现自动保存”“已自动存档”“已验证可安全自动保存” |

### 3.7 安全不变量（“不得绕过 `LunStateService`”的落实）

1. F9 的“修改”“保存”“强制重置”“从当前存档对象重新读取”“读取副本”“启用/关闭/查询测试模式”一律经 `LunStateService` 的公开方法，且每次点击重新获取当次 `CurrentToken`（无有效令牌时由面板入口拒绝、不调用服务）；**不直接读写 `PlayerStore.modData`、不自行新建 `PlayerStore`、不直接调用 `ModHelper.SetModData` 做状态写入**；面板不直接持有/修改 `TestModeGate`。
2. 唯一直接触碰存储的两处测试/受控入口（**R5 门禁：默认关闭；未显式启用或会话绑定失效一律拒绝且不调用后端 `Set`**）：
   - “打印存储原文”只读 `service.RawText` 与 `service.RawTextPresence`（不碰后端、不重试读取）；
   - “注入坏档”只写唯一固定非法测试载荷 `{"schema":1,"favor":-1}`（`TestModeGate.ApprovedBadPayload`，`IsApprovedPayload` 逐字符校验，拒绝任意原始字符串），经 Main 的私有测试委托 + 同一 `ModHelperSaveBackend`；委托**独立复核**服务活动、`PlayerStore.HasInstance`、当前令牌、门禁（`TryAuthorizeTestWrite` 绑定当前 store/runID/slot/令牌）与 `Status==Loaded`；面板侧另有两击确认与门禁检查；写后立刻走正式 `OnGameLoadedNormal()` 只读路径进入坏档锁定并自动关闭门禁，**不提供任何“注入成功后跳过校验”的入口**。
   - `TryForceReset` 的原始内容确认（`Unknown` 时经同一 `ISaveBackend` 重试 `Has/Get`，只读）、快照键写入/读回校验、状态键写入均在服务内部完成，经同一 `ISaveBackend`/`ModHelperSaveBackend`，不向面板暴露后端；**写入前服务内再次 `testModeGate.TryAuthorize` 复核（默认关闭/失效即拒绝，零后端调用），成功后换发令牌并自动关闭门禁**。
3. 测试专用能力（注入坏档、两击重置、测试模式门禁）不改变既有服务公开契约；不新增会放宽 `TryCopyState/TryMutate/TrySave` 条件的分支；服务仅新增只读 `RawTextPresence`、受控 `TryForceReset` 与门禁方法 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；`TryForceReset` 带严格前置/门禁复核（R5）/原始内容确认（R1）/双段快照与读回校验（R2）/失败不变量；不暴露可修改的正式状态（默认目标也是经反序列化的独立提交对象）。
4. 任何按钮在无会话/未加载时只记日志、不调用服务、不抛异常、不写存储；强制重置/坏档注入在测试模式未启用/失效时直接拒绝、不武装/解除、不调用服务、不写存储；`BadLocked` 仅允许“强制重置”在**显式启用测试模式后**按两击确认武装，实际执行仍须服务确认门禁、原始存储三态（`Unknown` 重试读取成功才继续）与双段快照成功；服务所有拒绝原因透传到日志。
5. 面板注册失败时不注册按钮；`OnDisable` 不写存储；日志口径按 §3.6；`Dirty=true` 重新读取不得静默丢弃修改，必须经过限时两次点击确认并明确提示。
6. 自动保存未实现：M1-C-1/M1-C-2 不得订阅 `OnHandlingNightlyServicesLate`、不得遗留定时器或调用 `TrySave` 的隐藏路径；M1-C-3 只读探查另须批准且不得调用 `TrySave`/写 `modData`。`RawTextPresence` 仅由服务读取路径维护，面板/测试不得直接写后端的 `Has/Get` 伪造状态（离线 Fake 除外）。
7. **R5 测试模式门禁不变量**：门禁默认关闭、仅存在于内存、不写入 `modData`/不落盘；启用仅由人工在 F9「测试」分类两击确认并经 `LunStateService.TryEnableTestMode` 绑定当前 store/runID/slotId/令牌引用与代次；`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功换发令牌/`Shutdown`/任意绑定不一致立即关闭门禁；`TryForceReset` 与 `Main.TryWriteRawForTest` 各自在写入前复核，拒绝路径不调用后端 `Set`；坏档注入只接受唯一固定载荷；`LunStateService` 构造函数缺少门禁（null）必须抛 `ArgumentNullException`（fail-closed）。

### 3.8 M1-C-3 `OnHandlingNightlyServicesLate` 只读日志探查设计（仅设计获准，未获准订阅/编码/实机）

> 依据 D-C-1=B：先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存；探查结束后另行提交结果，由创作者决定是否加入自动保存。**本次只批准设计，不批准现在开始订阅钩子、编写代码或实机执行。**

**探查目标（只记录，不干预）：**

1. 记录 `OnHandlingNightlyServicesLate` 的触发情况：每次触发写一条固定前缀日志（如 `[Plot Expansion][M1C-PROBE]`），包含：
   - 触发时间（UTC 与本地时间，供与 `Player.log`/`GameLog`/`Game Saved` 行为对齐）；
   - 触发时日期：`StoreStation.GetDayCounter()`（静态推断应为刚结束的旧一天，待证实）；
   - 服务状态：`IsActive`、`Status`、`IsDirty`、`LoadError` 是否存在、`RawText` 是否为 null/长度（只读属性）、`CurrentToken`（仅代次/runID/slot，只读）；
   - 相关生命周期信息：`PlayerStore.HasInstance`、`PlayerStore.Instance` 的 `runID`/`saveSlotId`（只读；无实例时记 null，绝不触发懒创建）、是否处于活动会话；
   - 不读取/不输出密码或无关个人信息（仅本地测试日志）。
2. **严格只读边界（硬性）**：
   - **不调用 `TrySave`**（也不调用 `TryMutate`/`TryForceReset`/`TryCopyState` 等任何可能改动或写存储的服务方法；仅读公开只读属性）；
   - **不修改任何 `modData`**：不调用 `backend.Set`/`ModHelper.SetModData`，不写快照键、不写状态键、不写其他键；
   - **不新增自动保存行为**：不启动定时器、不注册其他保存回调、不改变原版游戏保存流程（正常结束一天仍由游戏自身 `SaveGame()` 保存；game over 分支仍不保存）；
   - **不改变服务状态/令牌**：不调用 `OnGameLoadedNormal`/`OnNewGameStarted`/`Shutdown`，不重签/失效令牌，不提交状态；
   - 处理器短小、同步、只读日志；自身 try/catch，绝不抛异常、不碰 UI、不阻塞、不改游戏状态；不改变 `EndNight()` 后续流程或 `SaveGame()` 结果。
3. **区分正常结束一天与 Game Over 分支**：
   - 钩子处理器本身无法预知后续分支；探查报告在每次结束一天流程后，依据同一次流程的后续证据区分：正常分支出现 `Game Saved in Slot: N`（且无 game over 证据）；Game Over 分支不出现 `Game Saved in Slot` 并出现游戏自身的 Game Over 界面/日志证据（按实机所见记录）。
   - 若 Game Over 分支无法在测试存档中安全构造（不强行制造破坏性条件），报告必须如实写“未观察/未验证”，不得写成通过。
4. **独立报告（探查结束后单独提交，不夹带自动保存实现）**：
   - 文件建议：`tests/reports/m1-c/m1-c-3-nightly-probe.md`（或 `tests/reports/m1-c-3/`），附原始日志摘录、F8 截图/日志关键行、部署 DLL SHA256、游戏版本、测试槽编号、执行日期与授权记录；
   - 内容：实际触发顺序表（每次结束一天：探查日志行 → 是否出现 `Game Saved in Slot` → 次日日期/天数变化 → 是否 game over）、正常结束一天与 Game Over 分支分别的观察结果、`Dirty` 状态观测、是否出现重复/遗漏触发、未确认事项（如非按钮路径是否触发、不同场景/条件差异、退出/读档不触发等静态推断的实机核对）、探查期间是否有任何本模组写入（应无）；
   - 结论只描述事实与待确认项；**不代替创作者决定是否实施自动保存**；若未来创作者决定实施，须另立批次（建议称 M1-C-5，另行设计/审查/批准），不在本方案预先批准。
5. **探查自身的安全验证**：探查前后对比状态键内容/`RawText`/`IsDirty`/`CurrentToken` 与快照键不存在；确认无 `TrySave` 日志、无 `Set` 写入路径；因原版游戏结束一天会自身 `SaveGame()` 写盘/轮转历史，**不能以“存档文件哈希不变”证明探查只读**，而应以“模组未写 `modData`、状态键内容与 `Dirty` 未被探查改变、无本模组写入日志”为判据（如实说明）。

### 3.9 修改文件清单与预期影响（M1-C-1 已实施；M1-C-2/3 另列）

| 文件 | 预计改动 |
|---|---|
| `src/PlotExpansion/LunStateService.cs` | 新增 `PreResetSnapshotKey` 常量、只读 `RawTextPresence`/`LunRawTextPresence`（全路径维护）、受控 `TryForceReset`（`Loaded`/`BadLocked` 允许；R5 写前门禁复核；`Unknown` 原始内容重试读取失败拒绝；`Loaded` 内存状态序列化失败拒绝（R2）；双段快照 + 读回逐字符校验；默认 JSON 独立提交对象；成功换新令牌并关闭门禁、`Dirty=false`、`RawTextPresence=ValueString`；失败不变量）以及门禁方法 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；构造函数必填 `TestModeGate`（null 抛异常） |
| `src/PlotExpansion/Core/PanelActionConfirm.cs`（新，纯 C#，无游戏依赖；已实现） | 限时两击确认状态机：绑定动作/令牌/存档对象引用/runID/slot/代次/时间；`TryArm/TryConfirm/Cancel`；超时/失效解除；不触碰服务或存储；`F9ConfirmAction` 含 `None/ForceReset/InjectBad/ReRead/EnableTestMode`。纯入口令牌解析 helper `TryResolveEntryToken`（无活动或 `CurrentToken==null` 拒绝）供面板统一调用并离线测试（R3） |
| `src/PlotExpansion/Core/TestModeGate.cs`（新，纯 C#，无游戏依赖；R5 新增） | 默认关闭、仅内存、不持久化的测试模式门禁：`ApprovedBadPayload={"schema":1,"favor":-1}`、`IsApprovedPayload`；`TryEnable` 绑定 store 引用/runID/slotId/令牌引用与代次；`TryAuthorize` 写前复核（任一不一致即拒绝并自动关闭）；`TryAuthorizeTestWrite` 先门禁后固定载荷；`Disable` 幂等 |
| `src/PlotExpansion/DebugPanel.cs` | 重写为 M1 面板（id `m1`/标题 `Plot Expansion · M1`/4 分类 21 按钮；状态 3/修改 8/存档 4/测试 6；含“启用测试模式（两击确认）”“关闭测试模式（立即生效）”；确认武装/`Dirty` 重新读取确认/异常捕获）；强制重置与坏档注入在武装前与执行前检查 `IsTestModeEnabled`；固定载荷引用 `TestModeGate.ApprovedBadPayload`；每次点击重取 `CurrentToken`；依赖服务与测试写入委托 |
| `src/PlotExpansion/Main.cs` | 调整创建顺序与接线（先建默认关闭门禁与服务，后面板）；`TryWriteRawForTest` 独立复核活动/存档对象/令牌/门禁/固定载荷/`Loaded` 后写常量；更新日志文案（测试模式默认关闭、不订阅夜切钩子、不自动保存）；`OnDisable` 保持 Shutdown（含关闭门禁）→退订→卸载顺序；**M1-C-1 不增加夜切钩子** |
| `tests/PlotExpansion.Tests/Program.cs` | 保留原 920 条；新增第 23 组 `TryForceReset`（S-70–S-89，140 条）、第 24 组 `PanelActionConfirmState`（S-90–S-97，30 条）、第 25 组 `Dirty` 重读内存语义（S-100–S-105，30 条）、**第 26 组 `TestTestModeGate`（S-110–S-121，41 条：默认关闭、固定载荷、身份绑定、自动失效、服务启用/重置、零后端调用与构造 null 门禁 fail-closed）**；`ServiceContext` 注入 `TestModeGate`；S-70–S-89 通过 `EnableTestModeForFixture` 显式启用门禁（37 处夹具准备，未改断言）；扩展 `FakeSaveBackend` 支持按 key 注入 `Has/Get/Set` 异常/覆盖与调用历史；S-89 用测试程序专用反射 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 追加两条 `<Compile Include>` 链接：`Core/PanelActionConfirm.cs`、`Core/TestModeGate.cs`（无新依赖、不改引用） |
| `tests/reports/m1-c/`（已生成，随 R5 修订更新） | `report.md`（含 R5 门禁设计与防误启用使用流程、1161 PASS / 0 FAIL 明细）、`build-mod.txt`、`build-tests.txt`、`test-output.txt`；实机阶段新增日志摘录/截图索引；M1-C-3 探查报告单独存放（获批后） |
| `tests/test-log.md`、`tests/screenshots/` | 实机验收后记录 M1-C 场景与截图 |
| `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`、`README.md`、`src/PlotExpansion/README.md` 等 | 按批次验收后同步状态；**M1 整体完成只在 M1-C 验收通过后写** |
| 不应改 | `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`manifest.xml`（按已定 D-C-8 保持 `0.1.0`）、`PlotExpansion.csproj`、游戏文件、正式存档；测试工程仅已追加两条纯类 `<Compile Include>` |

---

## 4. 分批实施步骤与每批验收标准

> 原则：每批先向创作者汇报/提交，等待 ChatGPT 审查/文档检查与创作者验收后再进入下一批；不得跨批提前做。实机前必须完成备份/还原预案（§2.7、§5.2）。**状态（rev6）：M1-C-1 已经代码审查与创作者正式验收（未实机），早期批准编码记录如下；D-C-3～D-C-8 均已决定；第一轮审查暂不通过（R5/R6），小D已提交修订 `4774775`；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过，但发现上次报告声称 R6 文档已同步而实际未落库，本次 rev5 纯文档修订已补齐；创作者已正式验收 M1-C-1（2026-12-26）。M1-C-2 部署/实机尚未获授权（M1-C-1 已正式验收；仍须创作者审查准备包并另行批准正式执行，按 D-C-4/D-C-5 执行）；M1-C-3 仅设计获准，执行须另行明确批准（含操作授权）。**

### 批次总览

| 批次 | 内容 | 是否部署/启动游戏 | 前置批准 |
|---|---|---|---|
| **M1-C-1** | 代码：F9 M1 四分类 21 按钮面板 + 受控 `TryForceReset`（R5 默认关闭测试模式门禁 + 原始内容三态确认/`Unknown` 重试读取 + 双段快照 + 读回校验）+ 只读 `RawTextPresence` + `Dirty` 重新读取确认 + 纯确认/入口令牌解析 + `Main.TryWriteRawForTest` 独立门禁/固定载荷 + 离线测试 + 报告 | 否 | **已获创作者 2026-12-26 批准编码；已提交初版 `5e102d0` + R5/R6 修订 `4774775`；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）**（D-C-3～D-C-8 已定、R2 已采纳） |
| **M1-C-2** | 部署到 `Mods\PlotExpansion`、`mod-scan`、独立测试存档实机验证（T-C-01～T-C-31，可选 T-C-34）、还原与哈希校验、更新 `test-log.md` | 是（仅测试存档） | **准备包 r3 已完成（rev8，含目录树内部重解析点显式拒绝与 73 PASS / 1 SKIP 模拟证据），但尚未获正式执行授权**：M1-C-1 已通过代码审查与创作者正式验收；仍须创作者审查准备包并另行明确授权 M1-C-2 实机执行（按 D-C-4 关闭自动保存并暂停 Steam 云同步、按 D-C-5 创作者亲自操作、ChatGPT 提供逐步清单、小D负责代码与报告） |
| **M1-C-3** | `OnHandlingNightlyServicesLate` **只读日志探查**（仅记录；不 `TrySave`、不写 `modData`、不自动保存）；产出独立报告，供创作者决定是否另立批次实现自动保存 | 是（仅测试存档；需另行批准） | **仅设计获准，执行须另行批准**：M1-C-2 通过验收 + 创作者另行明确批准探查执行与实机授权 |
| **M1-C-4** | 收尾：文档同步、探查结果归档、M1 整体验收申请（仅当已通过项齐全且探查结果已提交；若创作者决定实施自动保存则另立批次并先行审查） | 否（如需最终复核另计） | M1-C-2（及获批的 M1-C-3）完成 + 创作者决定 |

### M1-C-1：F9 面板、受控强制重置与 Dirty 重新读取确认（仅代码 + 离线）

**工作内容（已实现并提交）**：修改 `LunStateService.cs`（`PreResetSnapshotKey` + `LunRawTextPresence`/`RawTextPresence` 全路径维护 + `TryForceReset`（R5 写前门禁复核；原始存储三态确认与 `Unknown` 重试读取、R2 双段内存状态快照与序列化失败拒绝、读回校验、默认 JSON 独立提交对象、成功换新令牌并关闭门禁）；新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；构造强制注入 `TestModeGate`）、新增 `Core/TestModeGate.cs`（默认关闭、仅内存、不持久化、会话绑定、固定载荷限制）、修改 `Core/PanelActionConfirm.cs`（确认状态机 + 入口令牌解析 helper + `EnableTestMode` 动作）、`DebugPanel.cs`（M1 四分类 21 按钮、确认武装、Dirty 重读确认、启用/关闭测试模式、强制重置/注入门禁检查、日志、异常捕获）、`Main.cs`（创建顺序、默认关闭门禁、`TryWriteRawForTest` 独立门禁/固定载荷复核、日志、OnDisable 顺序）；测试工程链接两个纯类并新增第 23–26 组测试；保留 `manifest.xml` 与其余工程配置；生成/更新 `tests/reports/m1-c/` 的 report、build-mod、build-tests、test-output。
**明确不做（仍有效）**：不订阅日切钩子、不启用自动保存、不实现只读探查的钩子订阅；不部署到游戏；不启动游戏；不接触真实存档；不改规则层/编解码/守卫语义；不改 `manifest.xml` 版本（保持 `0.1.0`）；不进入 M1-C-2。
**验收标准（全部满足才通过）**：
1. `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj`：**0 警告 0 错误**；测试工程 `dotnet build -c Release -v:m tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`：**0 警告 0 错误**。
2. 离线测试：**原 920 条全部保留并 PASS**；新增第 23 组 `TryForceReset`（S-70–S-89，140 条；含 R1 读取异常重试/三态快照、R2 双段与序列化失败）、第 24 组 `PanelActionConfirmState`（S-90–S-97，30 条）、第 25 组 `Dirty` 重读内存语义（S-100–S-105，30 条）、**第 26 组 `TestTestModeGate`（R5，S-110–S-121，41 条：默认关闭拒绝、显式启用、身份/令牌/会话变化拒绝、固定载荷限制、拒绝零后端调用、构造 null 门禁 fail-closed）**全部 PASS；**修订后合计 1161 PASS / FAIL 0**；退出码 0；报告记录各新增项实际断言条数（`tests/reports/m1-c/report.md`）。
3. `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`manifest.xml` 未被修改；业务规则与 D-61/真实 ID 未变；工程配置除测试工程可能新增的纯类 `<Compile Include>` 外无变化。
4. 服务仍无公开 `State` 属性/字段/方法暴露正式状态；`TryForceReset` 满足 §3.3 全部契约：`Loaded`/`BadLocked` 允许、`NotLoaded`/未活动/`Shutdown`/过期令牌/旧 store/旧 runID 拒绝；**R5：默认测试模式关闭时拒绝且 `Set/Get/Has=0`、状态/原文/Presence/Dirty/LoadError/令牌不变；仅显式启用且绑定当前 store/runID/slotId/令牌引用与代次时允许；启用后会话变化/重新读取/重置成功/停用自动关闭；`Main.TryWriteRawForTest` 独立复核门禁与唯一固定载荷 `{"schema":1,"favor":-1}`；拒绝路径零后端 `Set`**；**原始存储内容确认（R1）**：`RawTextPresence` 全路径维护、`Unknown` 时先只读重试 `Has/Get`，重试失败拒绝并保持 `BadLocked`/`RawText`/`RawTextPresence=Unknown`/`LoadError`/`Dirty`/令牌不变且不写状态键，重试成功三态（键不存在/成功读到 null/具体字符串）正确映射；**重置前双段快照（R2 小D建议）**：存储原文段三态与 `Loaded` 内存状态段（`BadLocked` 为 `not_applicable`）分段标记不混淆，内存状态序列化失败拒绝重置，快照写入+读回校验失败即拒绝且原字段/令牌不变；默认 JSON 经 `LunStateCodec` 生成独立提交对象、成功后签发新令牌（旧令牌失效）、`Dirty=false` 提交语义与失败不变量均有离线测试与报告说明；`Shutdown`/事务语义不变。
5. F9 面板注册失败不注册按钮；所有按钮回调 try/catch 且每次点击重取 `CurrentToken`，入口统一经无活动/无令牌拒绝（纯入口令牌解析 helper 有离线测试；`OnGameLoadedNormal()` 按无参调用，R3）；日志与 §3.6 口径一致（尤其重新读取不得写成磁盘读取、强制重置不得宣称落盘、测试模式默认关闭/不持久化）；`Dirty=false` 重新读取直接成功、`Dirty=true` 第一次仅武装/提示且不改状态/Dirty/存储、第二次限时内校验通过才执行、超时/其他按钮/令牌失效/换档/新游戏/Shutdown 不执行（纯状态机有离线测试）；所有状态写入经服务（无直写 `PlayerStore.modData` 的状态路径）；重读/强制重置/打印原文区分 `RawTextPresence` 三态不得误写；面板有“启用测试模式（两击确认）/关闭测试模式（立即生效）”，强制重置/坏档注入默认拒绝且执行前再次检查门禁；`Main` 仍只订阅两钩子，无夜切钩子/自动保存。
6. 报告列出修改的 `.cs`、编译输出、测试输入/实际输出、未验证项（明确“未部署、未实机、未接触存档、未验证夜切钩子”；`Has/Get` 读取异常与成功读到 `null` 的 `BadLocked` 仅由离线 Fake 后端覆盖，实机未验证；S-89 反射测试手段、R5 门禁夹具说明如实标注）；报告说明如何避免正式存档误启用测试模式与实际使用流程（默认关闭、仅内存不持久化、人工两击启用、绑定当前会话、自动关闭、备份/还原/核对测试槽）。
7. 提交并推送 GitHub，提供 commit、文件清单、编译与完整测试输出；**M1-C-1 已完成 ChatGPT 代码审查与创作者正式验收（2026-12-26）**；随后停止，未获 M1-C-2 正式执行授权前不得进入 M1-C-2。

### M1-C-2：部署、`mod-scan` 与实机核心验收（独立测试存档）

**前置**：**创作者已正式验收 M1-C-1（R5 测试模式门禁代码审查已通过；M1-C-1 代码审查与创作者正式验收均已通过，但未实机）**；获得创作者对实机操作与授权的确认（D-C-4/D-C-5 已定：实机前关闭自动保存并暂停 Steam 云同步；创作者亲自操作、ChatGPT 提供逐步清单、小D负责代码与报告）；游戏已关闭；完成 §5.2 的备份与清单。**本方案不构成 M1-C-2 部署/实机授权。**
**工作内容**：按 §5.2 完成备份 → 部署新构建到 `Mods\PlotExpansion`（记录 DLL SHA256；不要覆盖正在运行的游戏）→ 启动游戏 → 仅在新测试存档槽执行 §5.3 的 T-C-01～T-C-31（可选 T-C-34）→ 收集 F8 截图、`Player.log` / `GameLog` 关键摘录、关键文件哈希 → 退出游戏 → 用 `Restore-SaveDirectory.ps1` 还原整目录并 SHA256 校验一致 → 更新 `tests/test-log.md`（新增 M1-C 条目）、`tests/screenshots/`、`tests/reports/m1-c/` 实机报告。
**验收标准（全部满足才通过）**：
1. 部署成功：`Mods\PlotExpansion\PlotExpansion.dll` = 本次构建产物（SHA256 一致）；`manifest.xml` 仍为 0.1.0 且未改（若 D-C-8 另有决定按决定执行）；`dev.txt` 仅本机测试标记，不随发。
2. 装载日志：`Init`、`OnEnable：加载成功，游戏版本=…`、F9 注册 “Plot Expansion · M1”、钩子订阅仅两钩子（不订阅夜切钩子、不启用自动保存）；F8 / `Player.log` 无 `[Plot Expansion]` Error / 异常；`mod-scan plot_expansion` 通过、manifest 覆盖检测项。
3. T-C-01～T-C-31 全部达到“预期结果”，且无触发任何“失败判据”（其中如因游戏内流程限制不适用，需记录原因并由审查确认，不得直接写通过）。
4. 关键实机结论至少覆盖：`OnGameLoadedNormal` 恢复数据、`OnNewGameStarted` 顺序与空 `runID`、F9 保存只写内存（存档文件哈希不变）、经游戏保存后落盘且退出→重启→重载一致、未落盘不持久、两测试档不串档、新游戏不带旧状态、旧令牌拒绝、坏档锁定与所有拒绝路径、`Loaded` 与 `BadLocked` 强制重置两次点击确认与原始存储三态/双段快照（存储原文段 + `Loaded` 内存状态段分开记录；`BadLocked` 内存段 `not_applicable`；`Loaded Dirty=true` 两段内容区分）及日志、重置后恢复与令牌换发、`Dirty=false` 重新读取直接成功、`Dirty=true` 首次确认/限时二次成功/超时不执行/换档/新游戏/停止不执行、重新读取仅读内存不读磁盘、`OnDisable` 不写存储、未订阅夜切钩子且无自动保存。
5. 正式存档未被改动：整目录还原后文件集合/字节数/SHA256 与测试前清单完全一致（`RESTORE_VERIFIED_IDENTICAL`）；测试槽不残留。
6. 每条实机场景在 `test-log.md` 写明环境（游戏版本/日期/是否新档/保存-读档复测）、结果四态之一、证据（截图/日志行）；未通过项如实标“失败”并另开待修，不得写“通过”。
7. 报告提供：改动文件、commit、编译输出、离线测试输出（回归 920+新增）、游戏运行日志摘录、场景结果表、还原校验结果、尚未验证项（如 D-04 多 MOD、夜间探查、`Has/Get` 读取异常/实机读到 null 的 `BadLocked` 未能安全构造等）。
8. 提交并推送，**停止等待审查/验收**。

### M1-C-3：`OnHandlingNightlyServicesLate` 只读日志探查（仅设计在本方案获批；执行须另行批准）

**前置**：M1-C-2 通过验收；创作者另行明确批准开展只读探查、授权实机操作（D-C-5）并确认测试期间自动保存/Steam 云处置（D-C-4）。**M1-C-3 当前仅设计获准，本方案不构成订阅钩子/编码/实机执行批准。**
**工作内容（严格按 §3.8，只读）**：按备份/还原流程完成前期备份；部署包含只读探查处理器的构建（记录 DLL SHA256）；在独立测试存档槽中执行若干次正常“结束一天”，并记录探查日志；如安全可行，在测试槽记录 Game Over 分支（不强求、不制造不安全条件）；不调用 `TrySave`、不写 `modData`、不启用自动保存、不改原版保存流程；退出后还原整目录并 SHA256 校验；形成独立报告 `tests/reports/m1-c/`（探查报告 + 日志证据 + 未确认事项）并单独提交，供创作者决定是否加入自动保存；**不在本批实现任何自动保存**。
**验收标准**：
1. 探查构建与代码审查通过仅新增“只读探查处理器 + 订阅/退订 + 相应日志（若有）”，无 `TrySave`/`backend.Set`/状态写入/令牌变更调用；`Main` 之外机制不变；原 920+新增离线测试仍全部 PASS（如新增纯函数记录，另补测试）。
2. 连续多次正常结束一天：每次夜流程中 `OnHandlingNightlyServicesLate` 探查日志按预期出现（次数与顺序符合实况并逐条记录）；日志包含触发时间、日期（`dayCounter`）、服务状态/`Dirty`、存档身份/会话信息；与随后 `Game Saved in Slot: N` 的顺序明确记录；未出现本模组写入、未出现 `[Plot Expansion]` Error/异常；探查前后状态键内容/`IsDirty`/令牌指纹无变化证据（按 §3.8 判据）。
3. Game Over 分支：若安全构造并观察到，记录探查触发与否及“不出现 `Game Saved in Slot`”的实况；若无法安全构造，报告明确写“未观察/未验证”，不得写成通过。
4. 探查报告独立完整：实际触发顺序、正常/Game Over 分支对照、日志证据摘录、部署 DLL/游戏版本/测试槽/日期、未确认事项、是否存在重复/遗漏/时序异常、以及是否需要进一步验证；**报告不包含自动保存实现，也不替创作者决定是否启用自动保存**。
5. 还原校验 `RESTORE_VERIFIED_IDENTICAL`；`tests/test-log.md` 记录探查会话；提交并推送，停止等待创作者决定与审查。
6. 若探查未能证明钩子触发时机/安全性可靠，报告结论维持“本模组仍不启用自动保存”；不因探查无定论而默认开启。

### M1-C-4：文档收尾与 M1 整体验收申请

**工作内容**：同步 `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`、`README.md`、`src/PlotExpansion/README.md`、`tests/test-log.md`；汇总 M1-C 报告、探查报告（若完成）与所有原始证据；附创作者对是否实施自动保存的决定记录；只在验收通过后写 M1 完成。
**验收标准**：
1. 所有状态行一致区分：ChatGPT 代码审查通过 / 创作者验收通过 / 离线测试通过 / **游戏实机验证通过（仅当真实通过）**；代码基线、测试数字、DLL SHA256、部署状态、自动保存是否启用（应仍为未启用，除非另有新批准批次）均一致。
2. `tests/test-log.md` 的 M1-C 实机条目完整（环境、结果、证据）；截图与日志索引齐全；M1-C-3 探查报告（若执行）独立归档，未执行时明确写“未开始/未获批准执行”。
3. 明确列出仍**未验证**事项（如多 MOD 真实隔离 D-04、自动保存、Game Over 分支探查若未观察、M2 所有功能、D-61/真实 ID 未进代码等）与残留风险。
4. 只有全部已完成且经创作者正式验收后，才能申请把 M1 标为完成/进入 M2；否则保持“M1-C 进行中/待修复”。若创作者决定依据探查报告实施自动保存，则另立批次（建议 M1-C-5）并重新设计/审查/批准，不在 M1-C-4 夹带。

> **实施状态（2026-12-26，rev6 更新；rev5 文档同步后创作者已完成 M1-C-1 正式验收）**：创作者已明确批准 M1-C-1 开始编码并裁定 D-C-3～D-C-8、正式采纳 R2；M1-C-1 初版提交 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，1120 PASS / 0 FAIL）；ChatGPT 第一轮代码审查结论**暂不通过**（R5 测试模式门禁、R6 文档状态同步），小D已完成修订并提交 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）：MOD 与测试工程 0 警告 0 错误，离线测试 **1161 PASS / FAIL 0**（原 1120 保留 + 第 26 组 41），报告 `tests/reports/m1-c/`。**第二轮审查（2026-12-26）确认 R5 测试模式门禁代码审查通过；指出上次报告声称 R6 文档已同步而实际未落库，本次 rev5 纯文档修订已补齐文档同步。状态：小D报告/文档完成并提交（修订）；R5 代码审查通过；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存；M1-C-2 尚未获得部署或实机授权（须创作者审查准备包并另行批准正式执行）；M1-C-3 只读探查仍仅设计获准、执行须另行批准。**

---

## 5. 测试场景清单

> 所有离线场景均通过现有控制台断言程序（`[PASS]/[FAIL]`、退出码）执行；M1-C-1 已运行并产出 `tests/reports/m1-c/test-output.txt`（1161 PASS / 0 FAIL）。所有实机场景尚未运行（M1-C-2 未获授权），仅可在独立测试存档槽执行并遵守 §2.7 备份/还原。

### 5.1 离线测试（M1-C-1）

- **回归**：保留原 920 条（原 401 + A 286 + G 102 + S 131）全部 PASS；其中仅 S-06 因 M1-C-1 经批准新增唯一受控入口 `TryForceReset`，由“无公开 Reset/Clear/Force/Delete/Overwrite 入口”更新为“唯一 reset/force 公开入口为 `TryForceReset` 且签名精确、无其他重置类入口”（未删除、未弱化防护意图），其余 919 条未改动。
- **新增（M1-C-1 初版，已保留）**：第 23 组 `TestServiceForceReset`（S-70–S-89，**140 条**；覆盖 §3.3：R1 三态与 `Unknown` 重试、R2 双段快照与内存序列化失败；R5 后夹具显式启用门禁以覆盖本体语义，未改断言）、第 24 组 `TestPanelActionConfirmState`（S-90–S-97，**30 条**；覆盖 §3.2 确认状态机与入口令牌解析 helper）、第 25 组 `TestDirtyRereadMemorySemantics`（S-100–S-105，**30 条**；覆盖 §3.4 内存重读语义；S-105 按 R3 修正）；合计 200 条。
- **新增（R5 修订）**：第 26 组 `TestTestModeGate`（S-110–S-121，**41 条**；覆盖默认关闭拒绝、显式启用、身份/令牌/会话变化拒绝并自动关闭、固定载荷唯一性、服务启用/重置/重读/新游戏/Shutdown 自动关闭、拒绝零后端调用、构造 null 门禁 fail-closed）；**修订后总计 1161 PASS / FAIL 0**（1120 + 41），退出码 0；Fake 后端/服务测试上下文沿用 `FakeSaveBackend`/`ServiceContext`（`ServiceContext` 持有并注入 `TestModeGate`），不引入游戏程序集；S-89 用测试程序专用反射替换私有 `state`（仅测试代码，不暴露生产接口）。
- 通过标准：编译 0 警告 0 错误；全部 PASS、FAIL 0；输出逐条 `[PASS]/[FAIL]` 与总计，退出码 0。M1-C-1 修订实测：两工程 0 警告 0 错误；1161 PASS / 0 FAIL；退出码 0。
- 说明：`DebugPanel` / `Main` 依赖游戏 `ModHelper`/`PlayerStore`，无法离线实例化；确认状态机与 `TestModeGate` 已抽为纯类离线测试，面板与真实生命周期的整合（含强制重置/坏档注入默认拒绝与启用流程、Main 委托独立复核）由编译 + 实机 T-C 场景/代码审查覆盖，报告如实说明。

**第 26 组 `TestTestModeGate`（S-110–S-121，41 条；R5）**

| 编号 | 覆盖内容 | 预期要点 |
|---|---|---|
| S-110 | 新门禁默认状态/空目标启用/Disable 幂等 | 默认 `IsEnabled=false`、绑定字段 0；默认关闭 `TryAuthorize`/`TryAuthorizeTestWrite` 均拒绝且原因含“测试模式未启用”；空 store/token 启用拒绝保持关闭 |
| S-111 | 固定非法载荷唯一性 | `ApprovedBadPayload` 逐字符等于 `{"schema":1,"favor":-1}`；`IsApprovedPayload` 拒绝 null/空串/空白/其他合法 JSON/前后缀/改序/追加/换行/尾随 |
| S-112 | 启用身份绑定 | store 引用/runID/slotId 不一致全部拒绝；显式启用成功并绑定字段；启用后 `TryAuthorize` 与固定载荷写入复核通过 |
| S-113 | 启用后仍限制载荷 | 任意非批准载荷经 `TryAuthorizeTestWrite` 一律拒绝；载荷拒绝不关闭门禁、批准载荷仍可通过 |
| S-114 | 绑定字段变化自动失效 | store/runID/slotId/代次/同字段不同令牌引用/token=null/store=null 任一变化均拒绝、原因含“测试模式已失效”、门禁自动关闭 |
| S-115 | 服务默认关闭（Loaded）强制重置拒绝 | `IsTestModeEnabled=false`；`TryForceReset` 返回 false 含“测试模式未启用”；`Set/Get/Has=0`；状态/原文/Presence/Dirty/LoadError/令牌/门禁不变 |
| S-116 | 服务默认关闭（BadLocked）拒绝 | 同样 false + 含“测试模式未启用” + 零后端调用；仍 BadLocked、无 state、原文保留、LoadError/Dirty/令牌不变 |
| S-117 | 显式启用与成功后自动关闭 | 无令牌/过期令牌启用拒绝；Loaded 启用成功且仅当前令牌生效；启用后重置成功（Set=2、默认 JSON、换新令牌）；成功后门禁自动关闭；新令牌重新启用后可再次重置成功 |
| S-118 | BadLocked 启用重置与 Shutdown 后拒绝 | BadLocked 显式启用并重置成功（replacedRaw=坏原文、Set=2、自动关闭）；Shutdown 后启用拒绝含“服务已停用”、零后端调用 |
| S-119 | 会话变化/手动关闭自动失效 | 重新读取/新游戏/Shutdown 自动关闭门禁；重新读取后未重新启用重置拒绝 Set=0 原文不变；`DisableTestMode` 首次 true 再次 false，之后重置拒绝 Set=0 令牌未变 |
| S-120 | 写入路径复核（门禁被关闭） | 手动 `Gate.Disable()` 后 `TryForceReset` 拒绝含“测试模式未启用”、`Set/Get/Has=0`、原文/状态/Dirty 不变 |
| S-121 | 构造缺少门禁 fail-closed | `LunStateService` 传入 null `TestModeGate` 抛 `ArgumentNullException` |

**第 23 组 `TryForceReset`（S-70–S-89，共 20 项；操作/预期/失败判据见 §3.3 表；以下为覆盖映射）**

| 编号 | 场景（操作概要） | 预期要点（失败判据见 §3.3 表） |
|---|---|---|
| S-70 | `Loaded`（`ValueString`、`Dirty=false`）强制重置 | 成功；快照存储段 `value_string` 含原原文、内存段 `present` 含当前状态 JSON，两段分段标记；读回一致；默认 JSON 写入状态键；`RawTextPresence=ValueString`；`Dirty=false`；新令牌有效、旧令牌失效 |
| S-71 | `BadLocked`（非法 JSON、`ValueString`）强制重置 | 成功；快照存储段保留坏原文、内存段 `not_applicable`；`BadLocked→Loaded`；`LoadError=null`；`RawTextPresence=ValueString`；新令牌后修改/保存恢复正常 |
| S-72 | `Loaded` 且 `Dirty=true` 强制重置 | 允许；快照存储段=已有 `rawText`（不含脏修改），内存段=dirty 内存状态 JSON（含脏修改），两段不同且标记分明；未保存修改丢弃；`Dirty=false`；默认状态；新令牌 |
| S-73 | `NotLoaded` 强制重置拒绝 | `false`；`Set=0`、无重试读取/快照/状态写入；状态/令牌不变；原因明确 |
| S-74 | `Shutdown` 后（或未活动）强制重置拒绝 | `false`；`Set=0`、无重试读取/写入；状态保持停用；无异常 |
| S-75 | 过期令牌 / 跨会话旧令牌 / 旧存档引用 / 旧 runID 强制重置拒绝 | 全部 `false`；`Set=0`、无重试读取/快照；当前会话未受影响；原因含令牌无效 |
| S-76 | 空 `runID` 过渡强制重置 | `runID` 仍空时当前令牌可成功；`runID` 生成后旧空令牌刷新后失效拒绝（与 S-22 一致）；刷新后新令牌成功 |
| S-77 | 快照成功后才允许状态键写入 | 调用顺序 `Set(snapshot) → Get(snapshot) 逐字符一致 → Set(state)`；顺序/读回不符即失败 |
| S-78 | 快照写入抛异常 → 重置拒绝 | `false`；状态键未写；原状态/原文信息（含 `RawTextPresence`）/锁定/`Dirty`/令牌不变；失败日志 |
| S-79 | 快照读回异常/不一致 → 重置拒绝 | `false`；状态键未写；原状态/原文信息/`RawTextPresence`/`Dirty`/令牌不变；失败日志 |
| S-80 | 快照成功后状态键写入抛异常 | `false`；原状态/原文信息/锁定/`Dirty`/令牌不变；不假装成功；快照保留；失败日志 |
| S-81 | `Loaded` 且 `RawTextPresence=KeyAbsent` 强制重置 | 成功；快照存储段 `storagePresence=absent`（长度0/Base64空，不为 `value_null`/不写“(null)”）；内存段 `present`（默认状态 JSON）；默认 JSON 写入；`RawText=defaultJson`、`RawTextPresence=ValueString`；`Dirty=false`；新令牌 |
| S-82 | 默认目标符合 `LunStateCodec` 且独立提交对象 | 默认 JSON 可反序列化且等于 `new LunState()`；内存段为同状态序列化；副本修改不影响正式状态；无正式状态引用暴露 |
| S-83 | 成功后令牌语义、失败不换令牌 | 旧令牌全拒（副本/修改/保存）；新令牌有效可读写；失败路径（含读取重试失败/序列化失败）令牌保持 |
| S-84 | 成功后 `Dirty` 提交语义、保存与再次重置 | `Dirty=false`、`RawTextPresence=ValueString`；新令牌 `TrySave` 成功；`TryMutate` 变脏后再次重置：快照存储段=上次默认 JSON、内存段=含新修改 JSON（分段不混），再次换令牌、`Set` 再 +2 |
| S-85 | 命名空间/其他键隔离、不删键不写 null/空 | 其他键/其他模组键不变；仅快照键+状态键写入；不改其他数据；`OnGameLoadedNormal` 不误读快照键、不影响 `RawTextPresence` |
| S-86 | （R1）`BadLocked Unknown`（`Has` 或 `Get` 抛异常）重试读取成功三态 | 重试前字段保持 `BadLocked/Unknown/null/原 LoadError`；a 读到非法串→快照 `value_string`；b `Has=false`→`absent`；c `Get` 返回 null→`value_null`；d `Get` 返回空串 `""`→`value_string`（长度0/Base64空，区别于 null/absent）；四种均重置成功、新令牌；仅快照+状态键各写 1 次 |
| S-87 | （R1）`BadLocked Unknown` 重试仍失败拒绝 | `Has` 重试抛异常或 `Has=true` 后 `Get` 重试抛异常均 `false`、错误含“原始存档内容未能确认”；`Set=0`；状态仍 `BadLocked`、`RawText=null`、`RawTextPresence=Unknown`、`LoadError`/`Dirty`/令牌不变；无外抛 |
| S-88 | （R1/R2）快照 payload 三态与双段结构 | `storagePresence` 精确区分 `absent`/`value_null`/`value_string`（含空串）；`memoryStatePresence` 区分 `present`/`not_applicable`；两段标签分明、Base64 解码与原文/内存 JSON 逐字符一致；含 UTC/状态/`Dirty`/slot/runID/代次；读回校验完整 |
| S-89 | （R2）`Loaded Dirty=true` 内存状态序列化失败拒绝重置 | 返回 `false`、错误含“当前内存状态序列化失败”；`Set=0`（无快照/状态写入）；字段/`Dirty`/令牌不变；无外抛（测试程序反射注入失败状态，不暴露生产接口） |

**第 24 组 `PanelActionConfirmState`（S-90–S-97）**

| 编号 | 操作 | 预期结果 | 失败判据 |
|---|---|---|---|
| S-90 | 新建状态机（未武装）调用 `TryConfirm`；对 `None` 动作或 null 令牌调用 `TryArm`；另对入口令牌解析 helper 传 `isActive=false` 或 `currentToken=null`（R3；`TryResolveEntryToken`） | 未武装时确认返回 `false` 且无令牌输出；非法武装返回 `false`、保持未武装；入口解析返回 `false`、不输出令牌、原因明确；均无异常 | 未武装却确认成功；接受 null 令牌/`None`；入口解析接受停用/null 令牌或输出 token；抛异常 |
| S-91 | 用有效令牌对 `ForceReset` 调用 `TryArm(action, token, t0)` | 返回 `true`；`IsArmed=true`；暴露/记录的 `ArmedAction=ForceReset`、`ArmedToken` 为同一引用、`ArmedRunId=token.RunId`、`ArmedSlotId=token.SlotId`、`ArmedGeneration=token.Generation`、`ArmedAtUtc=t0`；不改任何外部状态 | 绑定字段缺失/不符；武装时产生副作用 |
| S-92 | 武装后 `TryArm` 再次调用（已武装）；随后在 `t0+10s`（窗口内）对同动作调用 `TryConfirm`（令牌校验通过） | 已武装时再次 `TryArm` 返回 `false`/需先 `Cancel`（不静默覆盖）；`TryConfirm` 在窗口内成功，输出确认令牌，返回后 `IsArmed=false`；再次确认返回 `false`（一次性消费） | 允许未取消即重复武装覆盖；窗口内确认失败；成功后仍可重复确认 |
| S-93 | 武装 `ReRead` 后在 `t0+超过窗口`（如 16s，按时长建议 15s 配置）调用 `TryConfirm`；另测恰好边界 | 超时返回 `false`，原因含超时/失效；`IsArmed=false`（已解除）；边界按 `<=` 视为有效（以最终确认时长实现为准并记录）；无副作用 | 超时仍成功；未解除武装；边界行为与实现说明不符 |
| S-94 | 武装 `ForceReset` 后对 `InjectBad` 调用 `TryConfirm`；另测 `Cancel()` 后再确认 | 动作不匹配返回 `false` 并解除；`Cancel()` 后 `IsArmed=false`、确认返回 `false`；无副作用 | 动作不匹配仍成功；`Cancel` 未清武装 |
| S-95 | 武装后在确认时传 `isTokenStillCurrent => false`；再测 `isTokenStillCurrent => true` 但当前令牌代次/runID/store 与武装记录不一致（经当前令牌提供者/谓词模拟） | 两种情形均返回 `false` 并解除；原因含令牌/会话不一致；不输出可执行令牌；无外部副作用 | 令牌失效/不一致仍确认成功；未解除 |
| S-96 | 武装时令牌 `Store`/`RunId`/`SlotId` 彼此不同（伪造旧 store/旧 runID/旧 slot 令牌）并按“当前会话未变”的谓词校验 | 绑定字段与令牌自身一致记录；若当前谓词为 false 必须拒绝；即使谓词误为 true，面板在调用前仍比较当前令牌的代次/runID/slot/Store 引用与武装记录（测试可单独断言这些字段被暴露用于面板二次比较） | 绑定不记录 store/runID/slot；旧存档/旧 runID 令牌可通过比较 |
| S-97 | `Dirty` 前提变化模拟（纯状态机侧）：武装 `ReRead` 后确认成功取出令牌，但面板层在确认后检查 `IsDirty==false` 的处理不归状态机；测试状态机本身只确认一次并解除；另验证超时与成功互斥 | 状态机不缓存/不复用成功令牌；成功与超时、失败互斥；错误原因非空 | 状态机残留可再次确认的状态；成功/超时边界混淆 |

**第 25 组 `Dirty` 重新读取内存语义（S-100–S-105）**

| 编号 | 操作 | 预期结果 | 失败判据 |
|---|---|---|---|
| S-100 | 种子合法 JSON 于内存 `modData` 状态键；读档后修改使 `Dirty=true`；记录旧令牌；在确认通过后调用 `service.OnGameLoadedNormal()`（模拟面板执行的重新读取） | 状态恢复为已写入内存 `modData` 的 JSON 值（未保存修改丢弃）；`Dirty=false`；`RawText` 为该 JSON；`Status=Loaded`；`Backend.Set=0`；旧令牌 `IsTokenCurrent=false`、新 `CurrentToken` 有效且代次更高；磁盘快照（`DiskGet`）不变 | 状态未恢复/仍保留脏修改；`Dirty=true`；发生 `Set` 写存储；旧令牌仍有效；磁盘被改 |
| S-101 | `Dirty=false`（刚读档或刚 `TrySave`）直接调用 `OnGameLoadedNormal()` | 状态/`RawText` 与内存 `modData` 一致；`Dirty=false`；`Set=0`；旧令牌失效、新令牌有效；无异常 | 直接调用失败；发生写入；令牌未轮换 |
| S-102 | 内存 `modData` 无状态键（新游戏/无键读档后修改使 `Dirty=true`）重新读取 | 恢复默认状态；`Status=Loaded`；`RawText=null`；`Dirty=false`；`Set=0`；新令牌有效 | 读到旧数据/报坏档；发生 `Set`；`RawText` 非 null |
| S-103 | 内存 `modData` 状态键为非法 JSON（模拟被外部写入坏数据）时重新读取 | 进入 `BadLocked`；`RawText` 逐字符保留该非法文本；`RawTextPresence=ValueString`；`state` 不可读；`Dirty=false`；`Set=0`；旧令牌失效、新令牌已签发；`LoadError` 非空；无异常 | 仍 `Loaded` 或吞掉错误；`RawText` 丢失或 `RawTextPresence` 非 `ValueString`；写回修正；未换令牌 |
| S-104 | 校验“只读当前内存 modData、不误称磁盘读取”的存储侧证据 | 重新读取全过程 `Backend.SetCalls=0`、磁盘快照 `DiskGet` 未变；日志不含“磁盘读取/从磁盘重新加载”等禁用措辞（服务日志检查；面板文案由审查/实机核对）；`OnGameLoadedNormal` 只调用 `Has/Get`（无状态键时 `Has=1, Get=0`） | 任何 `Set`/磁盘变化；服务日志出现误导性“磁盘读取”表述 |
| S-105 | 前置失败（按 R3 修正，`OnGameLoadedNormal()` 无令牌参数，不得写“传 null 令牌调用”）：分别测试 a) 无存档对象（`getStoreOrNull` 返回 null）时调用 `OnGameLoadedNormal()`；b) `Shutdown()` 后调用 `OnGameLoadedNormal()`；c) F9 重读入口在无有效会话令牌时拒绝（纯入口令牌解析 helper：`isActive=false` 或 `currentToken==null` 返回 false、不输出 token）及服务公开方法 `TryCopyState(null)`/`TryMutate(null)`/`TrySave(null)`/`TryForceReset(null)` 全拒 | a) 忽略并记 warning（当前没有存档对象），不调用 `Has/Get/Set`（`Set=0`）、不调用 `guard.BeginSession`（fresh service `CurrentToken=null`）、`Status=NotLoaded`、`state=null`、`RawText=null`、`RawTextPresence=Unknown`、`Dirty=false` 保持，无异常；b) 忽略并记“服务已停用”，`IsActive=false`、`CurrentToken=null`，不读写后端（`Set=0`）、不建新会话、状态保持 `NotLoaded`，无异常；c) 入口 helper 返回 false/原因明确/不输出 token，各 null 令牌服务调用返回 false、原因含令牌/参数无效，`Set=0`、不建会话、不改状态/`Dirty`/令牌，无异常；面板真实点击无会话拒绝由实机 T-C-02/T-C-21/T-C-25 验证 | a/b 发生读写或建立新会话/令牌；c 入口 helper 接受 null/停用；null 令牌调用被接受或写入；状态/`Dirty` 被清除；抛异常；文档/用例仍写“传 null 令牌调用 `OnGameLoadedNormal()`” |

### 5.2 实机前置检查与备份/还原步骤（每次实机会话必做）

| 步骤 | 操作 | 通过标准 / 记录 |
|---|---|---|
| P-01 | 确认 `Probably Stolen.exe` 未运行；记录日期、游戏版本（界面/日志复核）、Steam buildid（若可见） | 进程不存在；记录环境 |
| P-02 | 记录当前 `Mods\PlotExpansion\PlotExpansion.dll` SHA256 与大小；确认 `dev.txt` 存在；确认 `1dev.txt` 不存在 | 与构建产物/预期一致 |
| P-03 | 关闭/暂停游戏内自动保存；关闭 Steam 云同步或让 Steam 离线（按已定 D-C-4） | 记录实际设置 |
| P-04 | 运行 `scripts/m1-c-2/Backup-SaveDirectory.ps1 -BackupRoot "<你电脑上位于游戏存档目录之外且在 Git 仓库之外的备份根目录>"`（占位符由创作者按自己电脑实际目录替换，禁止照抄小D机器路径；脚本在根目录下新建 `backup_<时间戳>`）；生成 `SHA256SUMS.txt` 并自动比对源目录前后与备份 | 核对日志 `source=` 为 `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen` 且 `backupTarget=` 为自选路径；退出码 0；`BACKUP_SUCCESS` / `VERIFIED_IDENTICAL`；不覆盖旧备份；源/已有备份根非重解析点 |
| P-05 | 游戏关闭时从已审定的 `deploy/m1-c-2/` 候选包复制 `PlotExpansion.dll` 与 `manifest.xml` 到 `Mods\PlotExpansion\`（**不要用普通 `dotnet build` 自动安装或现场重编译替代**：默认会嵌入构建时 HEAD/SourceLink 或不同 PDB 路径导致哈希不同）；核对部署后 SHA256 | 部署 DLL SHA256 = `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（107,008 字节）；manifest SHA256 = `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b`（版本 `0.1.0`） |
| P-06 | 启动游戏，进入 **New Game** 建立专用测试槽（记下 `saveSlotId` 与 `runID`）；**不加载任何正式存档** | 测试槽编号记录在案（如 `save_16.es3`）；无正式槽被打开 |
| P-07 | 如测试中需要第二测试档：再新建一个 New Game 槽，仅用于换档场景 | 两个测试槽编号均记录 |
| P-08 | 退出游戏 → 确认进程结束 → 先运行 `Restore-SaveDirectory.ps1 -BackupDir "<P-04目录>" -SafetyRoot "<你电脑上选择的安全根目录>"` dry-run 核对 `RESTORE_DRY_RUN_OK` 与完整 `EXTRA:` 清单，再追加 `-ExecuteRestore`（确认仅清理测试新增文件时才显式加 `-AllowRemoveExtraTargetFiles`，脚本会警告 `WILL BE DELETED`） | `-SafetyRoot` 必填；脚本先校验备份及根路径非重解析点、生成并校验 pre-restore 安全包后才改动目标；恢复后在 SafetyRoot 写出实测 SHA256 清单并与备份逐文件/目录比对；文件集合/大小/SHA256 完全一致，无测试槽残留；退出码 0 且记录 `RESTORE_VERIFIED_IDENTICAL` |
| P-09 | 实机报告归档：F8/Player.log/GameLog 摘录、截图、P-02/P-04/P-08 哈希记录 | 写入 `tests/reports/m1-c/` 与 `test-log.md` |

### 5.3 实机场景清单（操作为主；不替代 §5.2 的备份/还原）

> 失败判据列默认都包含：“出现 `[Plot Expansion]` 未捕获异常/Error”即失败；下表只列该场景特有的失败判据。所有场景仅在测试存档槽执行。M1-C-2 执行 T-C-01～T-C-31（可选 T-C-34）；T-C-32/T-C-33 仅在 M1-C-3 另行获批后执行。
> **R5 测试模式前置（rev4）**：测试模式默认关闭且仅内存、不持久化。执行任何破坏性按钮（T-C-20/T-C-21/T-C-23～T-C-28 的强制重置与坏档注入）前，必须先在 F9「测试」分类连续点击两次“启用测试模式（仅测试副本，默认关闭；连续点击两次确认）”，并核对启用 warning 中的 `slotId`/`runID`/令牌代次属于当前测试槽；未启用/已失效时强制重置与坏档注入直接拒绝、不武装、不调用服务、不写存储（`Set=0`）。每次强制重置成功（换发令牌）或坏档注入后重新读取都会自动关闭门禁，需再次测试时重新人工启用；测试结束可点“关闭测试模式（立即生效）”或退出/停用（自动关闭）。T-C-20/T-C-23/T-C-24/T-C-26/T-C-28 的“连续点击两次”均在已启用测试模式的前提下执行。
> **实机可构造性说明（rev4，R1/R2/R4/R5）**：`ModHelper` 后端 `Has/Get` 抛异常或成功读取到 `null` 的 `BadLocked` 在不改游戏文件/不动底层存档结构的条件下无法在实机安全构造，其原始内容重试/三态/双段快照/内存序列化失败分支由离线 S-86–S-89 覆盖；实机 T-C-23～T-C-28 覆盖可构造的原文状态（`value_string` 合法/非法 JSON、无键 `absent`）与双段快照、日志口径、落盘边界和令牌换发，报告须区分“离线覆盖”与“实机通过”，不得把读取异常写成实机验证。

| 编号 | 类别 | 操作 | 预期结果 | 失败判据 |
|---|---|---|---|---|
| T-C-01 | 部署/装载 | 完成 P-01～P-06；启动游戏进入主菜单与测试新档；打开 F9；运行 `mod-scan plot_expansion`；按“打印服务状态与完整状态”观察测试模式默认状态 | 日志有 `Init`、`OnEnable：加载成功，游戏版本=…`、状态服务创建日志含“测试模式门禁默认关闭（IsEnabled=False，仅内存、不持久化）”、“F9 调试面板已注册（Special → Plot Expansion · M1）”、“已订阅 OnGameLoadedNormal / OnNewGameStarted（不订阅夜切钩子，不启用自动保存）”；F9 主面板 Special 列出现 `Plot Expansion · M1`，点开为 4 列：状态/修改/存档/测试（共 21 按钮；测试列含“启用测试模式”“关闭测试模式”）；状态日志显示测试模式已启用=False；`mod-scan` 通过、manifest covers；无 `[Plot Expansion]` Error | 任一日志缺失或报错；面板不存在/分类缺失/按钮不可见；`mod-scan` 报未声明能力或失败 |
| T-C-02 | 无会话安全 | 在主菜单或未进档时（若 F9 可打开）点击面板全部按钮（含“强制重置”“注入坏档”“从当前存档对象内存重新读取”）；再进入测试档后重复点“打印服务状态与完整状态” | 无会话时各按钮只记“请先进入存档/当前无活动会话令牌”等提示，无异常、无存储写入、无新建 `PlayerStore` 日志、不武装确认；进档后正常打印 | 无会话点击抛异常、出现 “A new PlayerStore has been created”、误武装确认、或误打错误日志/写存储 |
| T-C-03 | 新游戏生命周期 | 新建测试档进入游戏；立即按“打印服务状态与完整状态”“打印当前日期”；不保存；再点一次状态观察 | `OnNewGameStarted` 日志恰好 1 次且 `runID=<empty>`、slot 未分配；`InitialSave` 后首次 F9 调用日志出现“检测到 runID 已生成：已重签会话令牌”；状态=默认值、`Status=Loaded`、`Dirty=false`、`RawText=(null)`、模组状态键尚未写入；`dayCounter` 合理（如 D1） | `OnNewGameStarted` 未触发或重复多次；`runID` 非空时触发；首次操作无重签/报令牌无效；默认状态或 `RawText` 不符 |
| T-C-04 | 读档（真实回合） | 完成 T-C-08/T-C-09 后退出重启，载入同一测试档；按“打印服务状态与完整状态” | `OnGameLoadedNormal` 日志：有当前 store、`runID` 非空、slot 与测试档一致；读回的状态/派生值与落盘前一致；`Status=Loaded`；`Dirty=false`；`RawText` 非空且为存储 JSON；无“没有存档对象”警告 | 触发时 store 为空/`runID` 为空；读回默认值或数值不符；进入 `BadLocked`；出现警告/错误 |
| T-C-05 | 无模组键存档 | 进入一个从未保存过模组状态的测试档（新档或刚建未保存）；按“打印服务状态与完整状态”“打印存储原文与长度”；不点任何保存，直接退出并重新载入同一测试档，再打印一次 | 两次载入均为 `Status=Loaded`、默认状态、`Dirty=false`、`RawText=(null)`、`RawTextPresence=KeyAbsent`（已确认状态键不存在）；无“已写入当前存档对象”日志；重载后仍 `RawText=(null)`/`KeyAbsent`（若曾自动写回默认 JSON，重载会读到非空原文）；无任何自动写回；快照键也不应出现（未执行重置） | 任一次载入出现非空 `RawText`（说明被写回）、`RawTextPresence` 非 `KeyAbsent`（如误写 `ValueNull`/`Unknown`）、非默认状态或 `BadLocked`；出现自动写入/保存日志；快照键被创建；状态不是默认值 |
| T-C-06 | 完整状态/派生值打印 | 依次点修改按钮设：好感 +10、成瘾 +1、越界 +0.5、切换分线、推进机会两次；每次后按“打印服务状态与完整状态” | 日志完整列出 §5.1 字段与派生值：`addictionTier` 随分线/成瘾值正确（白线=0；灰线 1–4→1…）；`dailyExposureRate` 0/1/1.5/2；`E=V+5×rate` 正确；`rank` 随完成机会数变化；含会话代次/runID/slot、`Dirty`、`Status`、原文长度；字段无缺漏 | 缺字段/格式错误/派生值计算错误（含边界 30 判定）；`TryCopyState` 失败但状态应为 Loaded；日志无会话或坏档信息 |
| T-C-07 | 修改按钮与夹取 | 对每个修改按钮在边界值处点击（好感 100 时 +10、成瘾 0 时 −1、越界 0 时 −1、30 时 +0.5、未定线切换、机会依次 locked→open→done）；观察日志与状态 | 修改仅影响内存并置 `Dirty=true`；`RawText` 与存储不因修改而变化；夹取到 0/100、0/12、0/30 且保持 0.5 步长；`locked→open→done` 时 `CompleteOpportunity` 使好感 +20（不受上限）并重算 `rank`、记录完成日；边界未变化时日志标“未变化”；全部机会 done 后按钮提示无可用机会且不把 `Dirty` 置脏 | 越界/非法值写入状态；修改直接写入存储或改动 `RawText`；完成机会未 +20/未重算 rank；坏档时修改被接受；无可用机会却把 `Dirty` 置 true |
| T-C-08 | F9 保存只写内存 | 确保无游戏保存发生；记录 `save_<测试槽>.es3` SHA256；按“保存状态（写入当前存档对象内存）” | 日志含“已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化”并提示需游戏内保存；`Dirty=false`；`RawText` 更新为新 JSON（长度/内容可读）；`save_<测试槽>.es3` 的 SHA256 **不变**；无 “Game Saved in Slot” 日志 | 日志声称已落盘/磁盘保存成功；存档文件哈希发生变化；`Dirty` 仍 true 或 `RawText` 未更新；保存失败无原因 |
| T-C-09 | 真实落盘（保存→退出→重启→重载） | T-C-08 成功后：ESC 菜单点“保存游戏”（或保存热键）→ 等待日志出现 `Game Saved in Slot: N`；退出游戏；重启并载入同一测试槽；“打印服务状态与完整状态” | 日志：`Game Saved in Slot: <测试槽>`；退出前 `OnDisable` 正常（先 Shutdown/退订/Unload 面板，无 Error）；重启后 `OnGameLoadedNormal` 成功；读回状态等于保存前（含派生值），`Dirty=false`，非坏档 | 无 `Game Saved in Slot` 或出现 `Game NOT saved`；重载后数值丢失/变默认/坏档；`OnDisable` 报错或出现异常顺序 |
| T-C-10 | 未落盘不持久（负向） | 在测试槽已有磁盘基线（T-C-09）后：修改若干值并点 F9“保存状态”（只写内存，不触发游戏保存）→ 立刻强杀游戏进程（仅测试槽；任务管理器结束 `Probably Stolen.exe`）→ 重启并载入同一测试槽 | 重载后为**上一次游戏保存**的旧值，不含只在内存/F9 保存的修改；无坏档；验证“F9 保存 ≠ 落盘” | 重载出现未落盘新值（说明发生了隐藏写盘）；出现坏档/数据损坏；强杀影响正式存档（备份还原校验应排除） |
| T-C-11 | Dirty=false 直接重新读取 | 在测试槽 `Dirty=false`（刚读档或刚通过 T-C-08 保存后）：记录 `save_<测试槽>.es3` 哈希/令牌；单击“从当前存档对象内存重新读取（不重读磁盘）”一次 | 无需确认直接执行；日志“从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）；旧令牌失效、新令牌已签发；未写入存储”；状态等于内存 `modData` 内容、`Dirty=false`、`Status=Loaded`；旧令牌失效（可由日志代次变化/后续旧令牌测试佐证）；`Set` 无新增（无保存日志）；存档文件哈希不变；无“磁盘读取/磁盘重新加载”措辞 | 要求二次确认；发生 `Set`/游戏保存；状态错误；未换令牌；日志出现误导性“磁盘读取”措辞 |
| T-C-12 | Dirty=true 第一次点击仅进入确认 | 修改数值使 `Dirty=true`（不点保存）；单击“从当前存档对象内存重新读取（不重读磁盘）”一次；随后按“打印服务状态与完整状态” | 第一次点击只写 warning：“当前有未保存修改；限时内再次点击同一按钮将放弃这些未保存修改并从当前存档对象内存 modData 重新读取（不读取磁盘）；点击其他按钮/超时/会话变化取消”；状态与未保存修改仍在、`Dirty=true`、令牌不变；`Set` 无新增、存档文件哈希不变；未执行重新读取 | 第一次点击就读取/丢弃修改；状态或 `Dirty` 变化；发生存储写入；无确认提示/无丢失警告 |
| T-C-13 | Dirty=true 限时内第二次点击确认成功 | 接 T-C-12 在限定时间内（建议 15 秒，按 D-C-3 最终值）再次点击同一按钮 | 第二次点击校验全部会话条件通过后执行重新读取；未保存修改被丢弃、状态恢复为内存 `modData` 中最近已写入/已加载内容；`Dirty=false`；旧令牌失效、新令牌有效（日志代次变化）；`Set=0`、存档文件哈希不变；日志明确仅读内存 modData、不读磁盘；结果状态正确 | 未执行/状态仍为脏值；`Dirty` 仍 true；替换为用户未保存值；发生存储写入或磁盘变化；未换令牌；日志声称磁盘读取 |
| T-C-14 | Dirty=true 确认超时不执行 | `Dirty=true` 时单击一次（武装）；等待超过确认时限（> 窗口，建议 >15 秒）后再单击同一按钮一次；观察日志与状态 | 超时后该次点击不执行重新读取（按“取消旧确认并作为新一次点击重新武装”处理，仅再次给出确认 warning）；未保存修改仍在、状态/`Dirty`/令牌不变、`Set=0`、存档文件哈希不变；日志有超时/确认失效说明 | 超时后仍执行读取/丢弃修改；状态或 `Dirty` 改变；发生写入；无超时/失效日志 |
| T-C-15 | Dirty=true 确认被其他按钮取消 | `Dirty=true` 时单击一次武装；点击任意其他 F9 按钮（如“打印服务状态与完整状态”）；再单击“从当前存档对象内存重新读取”一次 | 其他按钮点击解除武装（日志可辨）；随后单击只重新进入确认态并 warning，不执行读取；未保存修改仍在、`Dirty=true`、令牌不变、`Set=0`、存档文件哈希不变 | 武装未被其他按钮清除；随后一次点击直接执行读取；修改丢失；发生写入 |
| T-C-16 | Dirty=true 确认期间切换存档不执行 | 测试槽 A 修改使 `Dirty=true` 并单击一次武装；回主菜单/切换载入测试槽 B（记录 A 的令牌）；在 B 修改使 `Dirty=true`；单击“从当前存档对象内存重新读取”一次 | A 的旧确认不生效（日志显示会话/令牌变化或旧确认失效/重新进入 B 的确认）；B 该次单击只进入确认态，不执行读取；B 的未保存修改仍在、`Dirty=true`、无 `Set`；A 状态不受影响、B 不出现 A 的值 | A 旧确认在 B 生效或自动执行；B 修改丢失；A/B 串值；发生写入；无会话变化说明 |
| T-C-17 | Dirty=true 确认期间新游戏不执行 | 测试槽 A 修改使 `Dirty=true` 并单击一次武装；回主菜单新建游戏（测试槽 C）；在 C 修改使 `Dirty=true`；单击“从当前存档对象内存重新读取”一次；观察日志与状态 | 新游戏建立新会话（`OnNewGameStarted` 正常、空 `runID` 到重签流程正常）；A 的旧确认对 C 无效；C 单击只进入新确认态，不执行读取、未保存修改仍在、`Dirty=true`、`Set=0`；C 不出现 A 的值 | A 旧确认在 C 生效；C 修改丢失；C 读入 A 数据；发生写入；新游戏会话日志异常 |
| T-C-18 | Dirty=true 确认期间退出/停用（Shutdown）不执行 | 测试槽 A 修改使 `Dirty=true` 并单击一次武装；不保存、不触发游戏保存，正常退出游戏；观察退出日志；重启并载入同一测试槽，打印状态 | 退出日志顺序：`Shutdown`（令牌失效、内存清空、未写入存档）→ 退订两钩子（不订阅夜切钩子）→ 移除 F9 面板与按钮；无自动保存/存储写入日志；重启后状态为上次已落盘存档内容（未保存脏修改不持久），无残留重新读取/默认覆盖，旧确认不存在；无 Error/异常 | `OnDisable` 出现写入/自动保存/Error；出现重置或回退覆盖；重载出现未保存脏修改；旧确认残留生效；面板/按钮未卸载残留 |
| T-C-19 | 旧会话令牌写入测试（F9） | 在测试档确保 `Dirty=false`（已保存或刚读取）；点“旧会话令牌写入测试（预期被拒绝）”；再在有 `Dirty=true` 时点击该按钮 | 干净时：日志显示旧令牌 `TryMutate`/`TrySave` 均被拒绝（原因含“会话令牌无效”）；`TryCopyState(新令牌)` 状态未变；`RawText` 不变；无新增存储写入；日志 `【PASS】`；新令牌可用。脏时：按钮拒绝执行并提示先保存或使用已带确认的“重新读取”，不改变状态、`Dirty`、不丢弃修改 | 旧令牌任何一次被接受/写入；状态被测试改动；`Dirty` 时强制执行导致未保存修改丢失；日志无 PASS/FAIL 判定 |
| T-C-20 | 注入坏档并重新读取 | 在测试档 `Status=Loaded` 时：先在「测试」分类连续点击两次“启用测试模式”（确认启用 warning 的 slotId/runID 为测试槽）；再连续点击两次“注入坏档并重新读取（仅测试副本；需先启用测试模式）”；再按“打印服务状态与完整状态”“打印存储原文与长度” | 未启用测试模式时直接点击注入按钮：拒绝并提示“测试模式未启用或已失效”，不武装、不调用写入委托、不写存储；启用后：第一次点击只武装并 warning，无写入/无变化；限时内第二次执行（Main 独立复核门禁与固定载荷）：日志载荷 `{"schema":1,"favor":-1}`、重读后 `Status=BadLocked`、`LoadError` 说明坏档锁定原因、`RawText` 与载荷逐字符相等、`TryCopyState` 被拒并显示坏档锁定；日志 `【PASS】`；明文提示仅测试副本；成功后武装解除且测试模式自动关闭 | 第一次点击即执行；未进入 BadLocked；`RawText` 被改动/不是原载荷；`TryCopyState` 仍能读；无 PASS/FAIL 日志；未解除武装 |
| T-C-21 | 坏档下拒绝修改/保存/读取 | 接 T-C-20（处于 BadLocked，测试模式已自动关闭）：依次点击所有“修改”按钮、“保存状态”、“从当前存档对象内存重新读取”单击一次、“强制重置”单击一次、“注入坏档”单击一次；随后在测试分类两击重新启用测试模式，再单击“强制重置”一次 | 所有修改/保存均被拒并记录“坏档锁定：禁止修改/保存”；`RawText` 仍等于坏档载荷；无存储写入；状态保持 BadLocked；重新读取单击（`Dirty=false`）执行后仍 `BadLocked` 且原文不变（不写存储）；未启用测试模式时强制重置/注入直接拒绝（含“测试模式未启用或已失效”）、不武装不调用服务；重新启用测试模式后强制重置第一次点击只武装 warning（按 D-C-2 允许 `BadLocked` 武装）不执行、不改状态；注入坏档按钮在 BadLocked 启用门禁后仍因状态拒绝且不武装；`Dirty=false` | 任一修改或保存被接受/写入；`RawText` 被覆盖；坏档状态被意外清除；强制重置第一次点击就执行；注入坏档在坏档状态被接受 |
| T-C-22 | 坏档落盘与跨重启 | 接 T-C-20：触发一次游戏保存（ESC 保存，观察 `Game Saved in Slot`）→ 退出重启载入同一测试槽；另做一次：注入坏档后不游戏保存→强杀→重启载入 | 第一种：重载后仍 `BadLocked`，`RawText` 仍为同一坏档载荷（原文保留）；第二种：重载为上一份合法磁盘状态（`Loaded`），不因内存注入而损坏磁盘；两种情况均无异常 | 落盘后坏档原串丢失/被自动补默认；未落盘情况磁盘被改坏；重载报异常/崩溃 |
| T-C-23 | 强制重置（Loaded）两次确认与双段快照记录 | 在 `Loaded` 测试槽（有已存原文，先记录当前原文/状态/令牌）：未启用测试模式时先单击“强制重置”确认被拒绝不武装（日志含“测试模式未启用或已失效”）；再在「测试」分类连续点击两次“启用测试模式”（核对 slotId/runID 为测试槽）；单击“强制重置本模组数据（需先启用测试模式；连续点击两次确认）”观察；限时内再单击同一按钮执行；随后打印状态/令牌；尝试用旧令牌（或通过日志令牌对比）验证失效。另在无键新游戏测试槽（`RawText=null`、`RawTextPresence` 为 `KeyAbsent` 或经服务重试确认 `absent`）执行一次重置 | 第一次：仅武装 + warning（将放弃当前状态/未保存修改并重置为默认、仅测试副本、限时、点击其他按钮/超时取消），状态/`Status`/`RawText`/`RawTextPresence`/`Dirty`/令牌不变；第二次（限时内）：执行 `TryForceReset`，日志含 UTC 时间、slot/runID/令牌代次、原 `Status=Loaded`/`Dirty`、原始存储段 `storagePresence=value_string` 与原文全文/长度、内存状态段 `memoryStatePresence=present` 与内存 JSON（两段标签分明）、快照写入并读回一致、结果成功、新令牌及“已写入内存 modData，待游戏保存流程落盘（未验证磁盘持久化）”；状态为默认值、`Status=Loaded`、`Dirty=false`、`RawText=默认 JSON`、`RawTextPresence=ValueString`；旧令牌失效、新令牌有效且可继续修改/保存；重置成功后测试模式自动关闭；无键槽：同样先在测试槽显式启用测试模式后首次/第二次两击确认，快照存储段 `storagePresence=absent`（不写 `(null)`）、内存段 `present`（默认状态 JSON），重置成功、`RawText=默认 JSON`、`RawTextPresence=ValueString`；无落盘声明 | 第一次点击即执行；超时/点其他按钮后仍执行；日志缺原原文/内存状态段/三态标记/快照结果/身份/时间；两段内容混淆；`unknown` 被写成 `absent`/`value_null`；状态非默认/`Dirty` 非 false/`RawTextPresence` 非 `ValueString`；旧令牌仍有效/未换新令牌；日志声称落盘 |
| T-C-24 | 强制重置（BadLocked）成功 | 在 T-C-20 坏档锁定状态（非法 JSON 已成功读取、`RawTextPresence=ValueString`）：先在「测试」分类两击显式启用测试模式（核对 slotId/runID）；单击一次“强制重置”观察；限时内再次单击执行；随后打印状态并尝试修改/保存 | 第一次仅武装（`BadLocked` 允许，按 D-C-2）不执行；第二次执行成功：日志含重置前坏原文全文与长度、存储段 `storagePresence=value_string`、内存段 `memoryStatePresence=not_applicable`（两段分明）、原 `Status=BadLocked`/`LoadError`、快照读回一致、结果成功、新令牌；`Status=BadLocked → Loaded`、`LoadError=null`、默认状态、`RawText=默认 JSON`、`RawTextPresence=ValueString`、`Dirty=false`；新令牌可用，修改/保存恢复可用；成功后测试模式自动关闭；无落盘声明 | 第一次点击即执行；`BadLocked` 被拒绝武装/执行；日志缺坏原文/三态标记/内存段 `not_applicable`/快照结果；仍 `BadLocked`/`LoadError` 残留；`RawTextPresence` 不符；旧令牌仍有效；修改保存仍被拒 |
| T-C-25 | 强制重置拒绝路径（无会话/未启用/取消/超时） | 主菜单/未进档（无活动会话）点击“强制重置”两次；在测试档未启用测试模式时点击“强制重置”两次；在测试档显式启用测试模式后武装、点击其他按钮再点击重置一次；重新武装后等待超时再点击一次；观察 | 无会话：直接拒绝并记“请先进入存档/当前无活动会话令牌”（面板入口检查，不调用服务、不重试读取、不写存储）、不武装；有会话但测试模式未启用：拒绝并记“测试模式未启用或已失效（默认关闭）”、不武装、不调用服务、不写存储；点击其他按钮/超时：旧武装解除，后续单击只重新武装不执行；状态/原文/`RawTextPresence`/`Dirty`/令牌/存储不变；无异常。**说明**：`NotLoaded` 与 `Unknown` 读取异常拒绝路径在实机正常流程不可安全构造（由离线 S-73/S-87 覆盖，报告如实标注，不得写实机通过） | 无会话时武装/执行；取消或超时失效后仍执行；状态/原文信息/存储被改；无拒绝/取消日志；把离线覆盖写成实机通过 |
| T-C-26 | 强制重置（Loaded 且 Dirty=true）明确放弃未保存修改与双段快照 | 在 `Loaded` 测试槽先两击显式启用测试模式；修改数值使 `Dirty=true`（不保存）：单击重置一次观察；限时内第二次点击执行；打印状态；核对日志中两段内容 | 第一次 warning 明确“将放弃未保存修改并重置为默认”；第二次成功：快照存储段=`value_string` 且为当前已存 `RawText`（不含未保存修改），内存段=`present` 且为含未保存修改的当前状态序列化 JSON，两段内容不同且标签分明；元数据 `statusBefore=Loaded`/`dirtyBefore=true`；未保存修改丢弃，状态为默认值、`Dirty=false`、`RawText=默认 JSON`、`RawTextPresence=ValueString`、新令牌有效；测试模式自动关闭；无落盘声明 | 未警告放弃修改；两段内容混淆/内存段取成存储原文/缺内存段；重置后仍保留旧脏值或 `Dirty=true`；快照值错误；`RawTextPresence` 不符；未换令牌 |
| T-C-27 | 强制重置的落盘边界 | 段一：在坏档（或 Loaded）强制重置成功后（仅内存默认、未触发游戏保存），立刻强杀进程→重启载入同一测试槽，观察状态/是否仍需处理旧数据；段二：再执行一次重置成功后用 ESC 手动保存→等待 `Game Saved in Slot`→退出重启→重载 | 段一：重载为磁盘上重置前的旧状态（坏档则仍 `BadLocked`/旧原文；正常则旧值），证明重置（含双段快照）只写内存未落盘；磁盘存档不应出现快照键；段二：游戏保存后重载为 `Status=Loaded`、默认状态/`Dirty=false`/`RawTextPresence=ValueString`（不再坏档/旧值）；快照键若已随游戏保存写入磁盘，不影响状态读取（不误判坏档、不改变 `RawTextPresence`）；两段无异常 | 第一段重置/快照被持久化（说明未获准写盘）；第二段落盘后仍坏档/数值不是默认；快照键导致误判坏档；重载异常 |
| T-C-28 | 强制重置后继续操作、修改后再重置（双段快照） | 接 T-C-23/24 成功后（测试模式已自动关闭）：用新令牌执行修改按钮（使 `Dirty=true`）+ 打印状态；再次在「测试」分类两击启用测试模式（核对 slotId/runID）；再次连续两次点击重置（限时内）；随后检查日志中两段快照 | 修改正常（`Dirty=true`、不写存储）；再次重置成功：快照存储段=`value_string` 且为上次默认 JSON（存储中上次写入内容），内存段=`present` 且为含本次未保存修改的当前状态 JSON（两段内容不同、标签分明）；快照键更新、状态键再写默认 JSON、再次签发新令牌（旧新令牌依次失效）；重置后 `Dirty=false`、`RawText=默认 JSON`、`RawTextPresence=ValueString`；`Set` 仅快照+状态键；无异常/落盘声明错误 | 重置后修改/保存被拒或报错；再次重置未更新快照/两段混淆/未换令牌；状态或原文信息错误；发生额外写入 |
| T-C-29 | 无本模组自动保存（结束一天） | 在测试槽（有磁盘基线）修改数值使 `Dirty=true` 但**不点** F9 保存；结束一天（游戏内结束一天按钮）等待流程结束与新一天；不点保存；退出重启并重载同一测试槽；另一次：先 F9 保存再结束一天，重载 | 第一次：结束日过程中游戏自身 `Game Saved in Slot` 只保存内存 modData（不含未 F9 保存的脏修改）；重载后仍为旧保存值，证明本模组未自动保存；无本模组 `TrySave`/状态键写入日志；第二次：F9 保存后结束一天，游戏保存覆盖内存 modData，重载读到新值；整个流程无 `[Plot Expansion]` 写入/Error；日志有 `OnEndDayButtonClick` 与游戏保存日志时序 | 第一次重载后出现脏修改（说明本模组在暗中自动保存）；第二次重载丢失已 F9 保存的值；结束一天出现本模组 Error/异常/钩子副作用；出现自动保存/探查日志（未获批时） |
| T-C-30 | 新游戏覆盖旧会话 | 从已有数值的测试槽 A 返回主菜单 → 新建游戏（测试槽 C）；观察日志并打印状态；不修改任何值；退出后重新载入 A | C：`OnNewGameStarted` 新会话、默认状态、`runID=<empty>`→`InitialSave` 后首次操作重签；不读取 A 的键/状态；不写 A；返回 A 后 A 数值仍在；旧 A 令牌对 C 无效；A 的旧确认态对 C 无效 | C 出现 A 的数值；C 保存时改动 A 文件；`OnNewGameStarted` 未触发/读旧档；A 旧令牌或旧确认可用于 C |
| T-C-31 | 两测试档切换/防串档 | 建测试槽 A、B；A 写入并保存数值 A（经 F9 + 游戏保存），B 写入并保存不同数值 B；记录 A 的令牌信息；回主菜单读 B；再回主菜单读 A；“打印服务状态与完整状态” | A 显示 A 值、B 显示 B 值；各自 `OnGameLoadedNormal` 触发新会话；A 加载后当前令牌与 B 时不同（代次递增）；切换期间无旧值写入对方（B 不出现 A 值，A 仍为 A 值）；`RawText` 各自正确；B 的重新读取只读 B 的内存 modData | A/B 串值；任一档出现另一档数值；旧令牌仍被接受；写操作落到错误槽；切换时出现异常 |
| T-C-32 | 夜切只读探查·正常结束一天（仅 M1-C-3 获批时） | 若另行获批：在测试槽按 §3.8 探查构建执行结束一天 2–3 次（至少一次结束前 `Dirty=true`、一次 `Dirty=false`）；记录探查日志、随后 `Game Saved in Slot`、次日天数/状态、状态键原文与 `Dirty` | 每次正常夜流程探查日志按实况出现且频率/顺序记录清楚；日志含触发时间、日期（`dayCounter` 仍为旧一天）、服务状态/`Dirty`、令牌/槽/runID 信息；随后出现 `Game Saved in Slot: N` 且比例/顺序明确；探查前后 `RawText`/`IsDirty`/令牌指纹/状态键内容未因探查改变；无 `TrySave`、无本模组写入 `modData`、无自动保存、无 Error；报告如实列出未确认项 | 探查日志缺失或重复异常；出现 `TrySave`/状态键与快照键写入/自动保存；探查改变了 `Dirty`/状态/令牌；把探查写成“自动保存已验证”；出现 Error/异常 |
| T-C-33 | 夜切只读探查·Game Over 分支（仅 M1-C-3 获批时，若可安全构造） | 若另行获批且可在测试槽安全构造 Game Over：按探查构建执行至 Game Over 分支；记录探查日志与是否出现 `Game Saved in Slot`；若不安全/不可构造，记录“未观察/未验证” | 若观察：记录探查触发与否、日期/状态/Dirty/生命周期信息；Game Over 分支无 `Game Saved in Slot`（按实况记录）；无本模组写入/自动保存/Error；若未观察：报告明确写“未观察/未验证”，不写通过，不强行破坏存档 | 不区分分支就宣称正常；观察到本模组写入/自动保存；把未观察写成通过；强造条件导致非测试数据受影响 |
| T-C-34 | 多 MOD 真实隔离（可选） | 若环境中有第二测试模组（或临时第二个本地测试 MOD 写自己的 `modId:key`）：两模组各写同名 key/JSON 字段后互查；检查本模组状态读写不触碰其他模组键、快照键仅在本模组命名空间 | 双方数据互不覆盖；清空/枚举只影响各自 `modId:` 前缀；模组存档数据不串；快照键位于本模组命名空间；若无可配合测试模组，标记“未验证”并保留 D-04 风险，不写通过 | 任一方覆盖另一方数据；`ClearModData` 误删；快照键落入其他前缀；无可测试模组却写通过 |

> 所有实机场景执行完后统一按 P-08/P-09 还原并校验；若某场景失败，记录失败证据、停止后续依赖场景，不修改备份，待审查决定修复；不得把失败项改成通过。

### 5.4 场景与批次对应

| 批次 | 覆盖场景 |
|---|---|
| M1-C-1 | 离线回归 920 + 第 23 组（S-70–S-89，140）+ 第 24 组（S-90–S-97，30）+ 第 25 组（S-100–S-105，30）+ R5 第 26 组（S-110–S-121，41）= **1161 PASS / 0 FAIL** + 两工程 0 警告 0 错误 |
| M1-C-2 | T-C-01～T-C-31（+ 可选 T-C-34）+ P-01～P-09 |
| M1-C-3 | T-C-32、T-C-33（仅另行获批后） |
| M1-C-4 | 文档一致性、test-log、还原最终核对、探查报告归档、M1 整体验收申请 |

---

## 6. 创作者决定、审查要求与历史选项记录

### 6.1 创作者已正式确定的设计决定（2026-12-26，原样记录）

> 以下 D-C-1/D-C-2/Dirty 重读三项及 rev4 段 D-C-3～D-C-8、R2 均由创作者正式确定；原样记录，不得改写为小D建议或添加未确认内容。

- **D-C-1：B**
  先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存。探查结束后另行提交结果，由创作者决定是否加入自动保存。
- **D-C-2：B**
  `Loaded` 和 `BadLocked` 两种状态均允许强制重置，重置目标为默认状态 JSON。
- **Dirty 状态下重新读取：B**
  允许重新读取，但必须经过同一按钮限时连续两次点击确认，明确放弃未保存修改。

**执行边界记录（rev4 注：此为 rev2 阶段记录；创作者已于 2026-12-26 批准 M1-C-1 开始编码，见下方 rev4 段）**：当时只批准方案中的**只读探查设计**，不批准订阅钩子或编写代码；M1-C 编码须待 ChatGPT 方案审查通过及创作者明确批准。自动保存未获批准，自动保存相关讨论（R-02、§2.6 末段）仅为未来若另行批准的保留风险说明，不构成实施计划。

**审查要求记录（rev3 阶段；R2 已由创作者 rev4 正式采纳；R5/R6 为第一轮代码审查要求，见下方 rev4 段）**：
- 强制重置前记录原始 JSON、原状态、存档身份、操作时间和操作结果；重置目标为符合 `LunStateCodec` 的默认状态 JSON；成功后建立新有效会话令牌并可继续操作；失败不得假装成功、不得清除原始坏档数据或覆盖失败前数据；不得绕过 `LunStateCodec` 校验、不得暴露可修改的正式状态。
- 正常 `Loaded` 状态强制重置时需先记录原始 JSON 快照；采用“快照记录失败就拒绝执行”（以免好数据无恢复依据被覆盖）；细化为 §3.3 的快照键写入 + 读回逐字符校验机制（该实现机制为小D技术建议，已随 M1-C-1 实现并保留）。
- Dirty 状态下重新读取：明确只从当前 `PlayerStore.modData` 内存对象读取，不是从磁盘重新读取；按钮提示与日志不得误导玩家。
- **审查 R1（对 rev2，已明确要求，rev3 落实）**：`BadLocked` 状态下 `RawText` 未必是可用原始 JSON（`Has` 抛异常、`Get` 抛异常时 `RawText=null` 且原文未成功读取）；`Has/Get` 读取异常导致的 `BadLocked` 必须先重新尝试读取当前状态键，只有成功确认键是否存在并成功取得原值（含成功读到 `null`）才允许继续快照与重置；重试仍失败则拒绝重置，保持 `BadLocked`、`RawText`/`RawTextPresence`、`LoadError`、`Dirty`、当前令牌，不写状态键；成功读到 `null` 须明确为“已确认读到 null”而非读取失败；快照 payload 必须区分键不存在/键存在值为 null/键存在为具体字符串；快照写入+读回校验仍是强制前置。D-C-2=B 不变：`Loaded` 与 `BadLocked` 均允许强制重置，此处是防止未知原始数据被错误覆盖。
- **审查 R2（小D技术建议；已由创作者 rev4 正式采纳并实现）**：`Loaded + Dirty=true` 强制重置前同时记录原始存储 JSON 与当前内存状态经 `LunStateCodec` 校验序列化的 JSON，两份内容在快照中明确分段标记不得混淆（另含原状态、`Dirty`、存档身份、操作时间）；当前内存状态序列化失败则拒绝重置，不得静默丢弃无法记录的状态。
- **审查 R3（已明确要求，rev3 落实）**：`OnGameLoadedNormal()` 不接收 `SaveSessionToken`；S-105 不得写成“传 null 令牌调用 `OnGameLoadedNormal()`”，改为分别测试无存档对象调用、`Shutdown` 后调用、F9 重读入口无有效会话令牌拒绝；上述失败路径不得写存储或错误建立新会话。
- 审查 R4（同步要求）：上述修订须同步 §0、§2.4、§2.8–§2.10、§3.3、§3.7、§4、§5.1（S-70–S-89、S-100–S-105）、§5.3（T-C-23～T-C-28 等）、§6.2、风险清单与文档状态；三项创作者决定原样保留不变。


**rev4 历史记录（2026-12-26，创作者裁定与批准；原样记录，不改写为小D建议）**：

- **D-C-3**：确认窗口统一为 15 秒。
- **D-C-4**：实机测试前关闭自动保存并暂停 Steam 云同步。
- **D-C-5**：创作者亲自操作实机测试，ChatGPT 提供逐步清单，小D负责代码与报告。
- **D-C-6**：规则自检只检查当前已验收代码中的规则，不包含 D-61。
- **D-C-7**：坏档注入只提供一个固定非法数据载荷按钮。
- **D-C-8**：版本号保持 `0.1.0`。
- **R2**：正式采纳双段快照。存储原始 JSON 与当前内存状态 JSON 分段记录；内存状态序列化失败必须拒绝重置。
- **授权记录**：创作者于 2026-12-26 明确批准 **正式开始 M1-C-1 编码**（“已获得创作者明确批准：正式开始 M1-C-1 编码”“不需要再次等待创作者批准 M1-C-1 范围内的代码修改”）；本次批准**仅覆盖 M1-C-1**；**不得部署 DLL 到游戏目录、不得启动或操作游戏、不得读取/修改/接触任何真实存档、不得订阅 `OnHandlingNightlyServicesLate`、不得实现自动保存/定时器/隐式保存路径、不得修改原版游戏文件或保存流程、不得修改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs` 的既定语义、不得修改 `manifest.xml` 版本号、不得开始 M2 或其他未批准内容**；M1-C-2 部署与实机测试必须等 M1-C-1 通过 ChatGPT 审查和创作者验收后另行授权。M1-C-1 完成后立即停止。
- **第一轮代码审查（2026-12-26，rev4 历史记录）**：ChatGPT 对 `5e102d0` 审查结论“暂不通过，要求在 M1-C-1 范围内修订”：**R5**（破坏性 F9 操作缺真正测试模式门禁：默认关闭拒绝；写入路径再次检查；`Main.TryWriteRawForTest` 独立检查门禁；不得允许任意原始字符串写入；关闭/拒绝不调用后端 `Set`；增加离线测试；说明如何避免正式存档误启用与使用流程）与 **R6**（方案文档统一 rev4、清理旧状态残留并同步交接/CHANGELOG）。小D已在 `4774775724aff32208444e90741e0cc4b456c8b6` 完成修订（`Core/TestModeGate.cs`、`LunStateService`/`DebugPanel`/`Main` 门禁接线、`TryWriteRawForTest` 固定载荷、第 26 组 41 条离线测试、1161 PASS / 0 FAIL、两工程 0 警告 0 错误），**未部署、未启动游戏、未接触真实存档。** **第二轮审查（2026-12-26）**：**R5 测试模式门禁代码审查通过**（独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径）；指出上次报告声称 R6 文档已同步而实际未落库，本次 rev5 纯文档修订补齐文档同步；创作者已正式验收 M1-C-1（2026-12-26）；**M1-C-2 仍未获授权**。

### 6.2 本次修订中采纳的小D技术建议（rev4：R2/S-C-1/S-C-7/S-C-8/S-C-9 已随 M1-C-1 获准实施；其余保留为审查记录）

| 编号 | 建议内容 | 理由 | 若审查不接受的替代 |
|---|---|---|---|
| S-C-1 | `TryForceReset` 快照键 `plot_expansion_lun:lun_state_v1_pre_reset_snapshot` + 固定前缀信封 `M1C_PRE_RESET_SNAPSHOT_V1`：存储段三态（`absent`/`value_null`/`value_string` + UTF-8 Base64 原文）+ 内存状态段（`present`/`not_applicable` + 序列化 JSON Base64，R2）+ 元数据（UTC/原状态/`Dirty`/slot/runID/令牌代次）；写入后 `Get` 读回逐字符校验；失败即拒绝；成功后保留快照键 | 满足 R1 三态区分与 R2 双段不混淆要求；让“快照记录失败即拒绝”可判定（日志回调异常被吞无法作判据）；保留恢复依据；Base64 避免 null/空串/分隔符歧义 | 若不允许新增快照键：需重新设计可判定的快照，否则无法保证“失败拒绝”；不接受降级为仅打印日志；R2 已由创作者正式采纳并随 M1-C-1 实现 |
| S-C-2 | `TryForceReset` 成功签发新令牌（`guard.BeginSession`）；`Dirty=false` 语义为“默认 JSON 已写入当前存档对象内存 `modData`” | 满足“成功后建立新的有效会话令牌”且保持服务单一会话语义；`Dirty` 与 `TrySave` 提交语义一致 | 若要求保留原令牌需创作者/审查明确修改；当前按修订要求换发 |
| S-C-3 | 确认状态机抽为纯类 `Core/PanelActionConfirm.cs`（无游戏依赖，便于离线测试）；所有确认动作建议 15 秒窗口（D-C-3 已定为统一 15 秒） | 让超时/绑定校验/取消可离线测试；不把确认逻辑混入服务 | 若不新增文件/配置：改为 `LunStateService.cs` 同文件独立类并保留测试；或接受仅实机覆盖（覆盖弱） |
| S-C-4 | Dirty 重新读取确认通过后仍调用既有 `OnGameLoadedNormal()`；若内存 JSON 非法按既有语义进入 `BadLocked`（视为读取结果，不写存储） | 不新增旁路/不改变坏档锁定语义 | 若要求“读取到坏数据时保留旧状态/Dirty”，需另行设计独立读取方法并明确与坏档锁定关系 |
| S-C-5 | 重置前快照读回校验；状态键写入沿用 `TrySave` 的“`Set` 未抛异常即视为内存写入”语义（不额外读回状态键） | 与既有持久化口径一致，不扩大改动 | 如审查要求状态键也读回校验，离线/实机测试与日志需同步扩展（R-18） |
| S-C-6 | 探查报告依据结束一天后的 `Game Saved in Slot` 日志/界面证据区分正常与 Game Over；Game Over 分支若不安全构造则记未观察 | 钩子处理器无法预知分支；不造假、不破坏测试数据 | 若创作者/审查提供安全构造 Game Over 的明确方法，可纳入探查步骤 |
| S-C-7 | `LunStateService` 新增只读 `RawTextPresence`（`LunRawTextPresence`：`Unknown`/`KeyAbsent`/`ValueNull`/`ValueString`）并在构造、`OnGameLoadedNormal`、`OnNewGameStarted`、`TrySave`、`TryForceReset`、`Shutdown` 全路径维护；`TryForceReset` 在 `Unknown` 时只读重试 `Has/Get` 确认三态 | R1 要求服务能区分“原文确实为 null”与“原文尚未成功读取”；避免仅靠 `RawText==null` 误判覆盖未知原文；不改变既有 `RawText`/状态语义 | 若审查不接受新增公开只读属性：仍需以等价内部状态实现 R1 判定（`TryForceReset` 内部可区分即可，必要时改为 `out` 参数返回 presence）；不得退回仅凭 `RawText==null` 判断 |
| S-C-8 | 纯确认类提供无游戏依赖的入口令牌解析 helper（`TryResolveEntryToken(bool isActive, SaveSessionToken currentToken, out token, out error)`）；所有 F9 按钮（含重读/强制重置）调用服务前先经它校验，无活动/无令牌拒绝；每次点击重取 `CurrentToken` | 满足 R3“F9 重读按钮没有有效会话令牌时拒绝执行”的可离线测试覆盖；统一各按钮的最后防线 | 若不放入纯类：可放 `DebugPanel` 私有静态方法（离线不可测，需改为报告说明覆盖缺口）；不得在无令牌时仍调用 `OnGameLoadedNormal()` 或其他服务方法 |
| S-C-9 | S-89 离线测试用测试程序专用反射把私有 `state` 替换为经 `LunStateCodec.TrySerialize` 必失败的对象，模拟内存状态序列化失败分支 | 生产路径在既有不变量下不易触发该防御分支；通过测试侧注入验证“失败拒绝、无写入、字段/令牌不变”，不暴露生产接口 | 若审查拒绝反射测试：需提供不暴露生产接口的等价测试接缝，或如实记录该防御分支的离线覆盖缺口（不得删除前置检查或静默改成仅日志） |
| S-C-10 | **R5 测试模式门禁**：新增 `Core/TestModeGate.cs`（默认关闭、仅内存不持久化、绑定当前 store 引用/runID/slotId/令牌引用与代次、固定载荷 `{"schema":1,"favor":-1}`）；`LunStateService` 构造强制注入并在 `TryForceReset` 写前复核；`Main.TryWriteRawForTest` 独立复核门禁+固定载荷；`DebugPanel` 测试分类新增两击确认“启用测试模式”与“关闭测试模式”；会话变化/重新读取/重置成功/Shutdown 自动关闭；拒绝零后端 `Set`；新增第 26 组 41 条离线断言 | 无法可靠区分正式存档与测试副本，采用默认关闭+人工显式启用避免正式存档误启用；对应第一轮审查 R5、第二轮审查确认 R5 代码审查通过；不改变 `TryForceReset` 既有状态语义、R1/R2 快照格式与 M1-B 规则 | 已随审查修订提交 `4774775`；仅内存门禁不可能从存档数据伪造启用；若未来要求额外物理隔离，可在 M1-C-2 以独立测试存档槽 + 备份/还原流程补强（不改变本门禁默认关闭设计） |

> **rev6 状态（2026-12-26；M1-C-1 已正式验收、未实机）**：**R2 双段内存状态快照已由创作者正式采纳并随 M1-C-1 实现**（S-C-1 快照键/固定前缀信封/三态+双段/读回校验、S-C-2 新令牌与 `Dirty=false` 语义、S-C-3 `Core/PanelActionConfirm.cs`、S-C-4 沿用既有 `OnGameLoadedNormal()`、S-C-7 只读 `RawTextPresence` 与 `Unknown` 重试、S-C-8 入口令牌解析 helper、S-C-9 测试程序反射注入 S-89 均已实现并有离线断言；S-C-5/S-C-6 口径沿用）；第一轮审查后按 R5 增补 S-C-10（默认关闭测试模式门禁、固定载荷、双层写入前复核，已随修订 `4774775` 实现并新增第 26 组 41 条）；按 R6 清理本文档旧状态。D-C-3～D-C-8 已由创作者裁定（见 §6.1 rev4 段）。当前状态：M1-C-1 修订提交经 ChatGPT 第二轮审查确认 **R5 测试模式门禁代码审查通过**；R6 文档同步由本次 rev5 纯文档修订补齐；创作者已正式验收 M1-C-1（2026-12-26）；M1-C-2 实机尚未获授权。

### 6.3 原待创作者决定事项（D-C-3～D-C-8 已由创作者于 2026-12-26 裁定，原样见 §6.1 rev4 段；下表保留为历史选项记录，不再待定）

| 编号 | 需要决定的问题 | 选项 | 小D建议 | 影响 |
|---|---|---|---|---|
| **D-C-3** | 限时两次点击的窗口时长与适用方式（Dirty 重新读取已确定“同一按钮限时连续两次点击”；强制重置/注入坏档是否共用同一机制与同一时长？） | A. 统一为同一按钮连续两次点击 + **15 秒**窗口（中间点其他按钮/超时/会话变化即取消），三个动作一致；B. 不同动作不同窗口（如重置 20 秒、重新读取 10 秒）；C. 其他时长/方式（但 Dirty 重新读取仍须保留“限时两次点击确认”的已定语义） | **A**（15 秒为建议值，可按需要调整；统一实现减少误操作与测试分支） | 决定 `F9ConfirmState` 窗口常量、按钮提示文案、离线 S-93 边界与实机 T-C-14 等待时长；窗口过短/过长影响操作与测试 |
| **D-C-4** | 实机测试期间游戏内自动保存与 Steam 云如何处置？ | A. 测前把游戏内自动保存关掉，并让 Steam 离线/暂停该游戏云同步；B. 保留自动保存并接受额外写盘，仅靠整目录备份还原；C. 仅关闭自动保存但保持 Steam 在线 | **A**（最干净：可明确区分 F9 保存/重置/重新读取与游戏保存导致的文件变化；避免测试槽同步上云） | 影响 T-C-08/T-C-10/T-C-27/T-C-29 的文件哈希断言与还原可靠性；需要创作者操作或授权 |
| **D-C-5** | 实机验证的操作人、授权范围与记录方式（含强杀测试进程、只读探查执行授权、是否允许安全构造 Game Over 分支） | A. 由创作者按清单在游戏内操作并反馈文字/截图，小D只做静态与报告；B. 明确授权小D（在备份完成后）操作本地启动/退出游戏、在测试槽按键、必要时强杀测试档进程；C. 其他分工 | **B**（若你能授权我在备份验证后操作本地游戏；否则按 A 由你操作、我给逐步清单）；同时请明确是否允许强杀测试进程模拟崩溃、以及 M1-C-3 探查/G-C 分支的授权边界 | 影响 M1-C-2、M1-C-3 能否实际执行及 T-C-10/T-C-18/T-C-27 的“未落盘”验证方法；在任何授权前我不会启动游戏 |
| **D-C-6** | F9 “规则自检”展示哪套规则口径？ | A. 只验证当前代码已验收的稳定规则（M1-A rev2 旧 +3/旧 ID 口径），并在日志明确标注不含 D-61/真实 ID 修订；B. 先另开 `M1-A rev3` 修订 D-61/T-14 再让自检覆盖新规则；C. 不做规则自检按钮 | **A**（创作者已裁定，见 §6.1 rev4 段） | 决定 F9 测试分类按钮与日志口径（已按 A 实现：自检仅当前已验收规则、不含 D-61） |
| **D-C-7** | “注入坏档”测试载荷与按钮保留范围 | A. 固定非法值载荷 `{"schema":1,"favor":-1}` 一个按钮（校验失败路径）+ 两击确认；B. 同时提供语法坏 JSON（如截断）与未知字段两个按钮；C. 不提供按钮，改由外部改档测试 | **A**（创作者已裁定，见 §6.1 rev4 段；覆盖“严格校验失败即锁定、保留原文”；语法/重复键/未知字段等已由离线 A 组覆盖；面板入口越少风险越小） | 决定测试分类按钮数、T-C-20 载荷与是否需要额外场景（已按 A 实现：唯一固定载荷一个按钮） |
| **D-C-8** | 版本与收尾口径 | A. `manifest.xml` 保持 `0.1.0`（M1 整体验收后再议）；B. M1-C 部署后立即改版本号 | **A**（创作者已裁定，见 §6.1 rev4 段） | 决定是否改 `manifest.xml` 与模组列表中的版本显示（已按 A 保持 `0.1.0`，未修改 `manifest.xml`） |

（另有已由既有规则或本次创作者决定确定、不需要重新决定的事项：M1-C 使用独立测试存档并完整备份/还原/SHA256；不改原版游戏文件；不污染正式存档；不绕过服务；M2 禁止提前开发；不改 D-61/规则与真实 ID；`OnDisable` 不写档；坏档必须保留原文并禁止自动覆盖；`Loaded` 与 `BadLocked` 均可强制重置、目标默认 JSON；Dirty 重新读取需限时两次点击确认；夜切钩子仅只读探查、不实现自动保存；`BadLocked` 读取异常时先重试确认原始内容、失败拒绝，快照三态区分键不存在/成功读到 null/具体字符串（R1）；`OnGameLoadedNormal()` 无令牌参数、无有效会话时由面板入口拒绝（R3）。）

> R2（`Dirty=true` 强制重置前同时记录存储原文段与内存状态段、内存序列化失败拒绝）**已由创作者 2026-12-26 正式采纳**（见 §6.1 rev4 段）并随 M1-C-1 实现；原 S-C-1/S-C-7/S-C-9 已落实，不再待确认。R5/R6 为第一轮代码审查要求，已随修订 `4774775` 落实。

---

## 7. 实施后仍需保留的限制与未覆盖范围

1. **D-61 每周成瘾上限 +2、2026-12-25 购买/检测/低药效/毒性规则、真实物品 ID（`item_*` → 裸 ID）仍未进入代码**；M1-C 不改 `LunRules.cs`，F9 自检与修改按钮均按现有规则口径。属后续规则修订 / M4。
2. **M2 及以后（顾客、对话、日程、服务流程、剧情、屠夫线）未开始，禁止提前开发**。
3. **多 MOD 真实隔离（D-04）** 若无可配合的第二测试 MOD，仍为未验证风险；`ModHelper` 仅按 `modId + ":"` 前缀做命名约定隔离；本模组新增快照键同在该前缀下。
4. **实机未覆盖范围**：严格来说 M1-C 的实机只验证 M1 存档/服务/面板相关路径；游戏内各种非测试存档（如已有旧版本存档、Steam 云回写冲突）只按测试副本范围验证。
5. **F9 面板为开发/测试工具**，不应作为玩家功能交付；`dev.txt` 不随模组分发；面板按钮不提供撤销，仅测试存档用。
6. **M1-C-2 若个别场景因游戏流程限制无法执行**（例如新档无法立刻结束一天、或自动保存无法关闭），须如实记录并由审查确认替代证据，不得写“通过”。
7. 任何 `TrySave`/`TryForceReset` 成功都只代表内存 `modData` 写入（`TryForceReset` 另要求快照写入+读回校验成功）；磁盘持久化仍需真实 `SaveGame()` + 重载验证（本方案已把它列为独立场景 T-C-09、T-C-27）。
8. **自动保存未实现且未获批准**：M1-C-1/M1-C-2 不订阅夜切钩子、不启用自动保存；M1-C-3 只读探查若另行获批，也不得调用 `TrySave`、不得写 `modData`、不得改变原版保存流程；自动保存若未来获准，须另立批次并重新设计/审查/批准。
9. **强制重置会覆盖当前状态**：`Loaded` 下即使 `Dirty=false` 也会把有效状态替换为默认 JSON（以快照键+日志保留重置前原文）；`Loaded` 且 `Dirty=true` 会先放弃未保存修改（面板警告 + 两次确认）；仅应在测试/调试场景使用，日志须明示。
10. **Dirty 重新读取仅读当前内存 `modData`**，不能读回磁盘上更早的存档；若需要磁盘级重载，必须退出重启/回主菜单重新读取 `save_<slot>.es3`。
11. **探查报告不能替代自动保存验证**：即使探查确认触发规律，自动保存仍需独立设计（保存条件、Dirty、game over 分支、失败处理）与额外实机验证；本方案不预判结果。
12. **`RawTextPresence` 为 M1-C-1 已实现的只读标记**；重启/重新读档后按服务读档路径重新建立（不持久化）。**不得退回仅靠 `RawText==null` 判定原文可用性**。
13. **`Has/Get` 读取异常（`Unknown` 重试）与成功读到 `null`（`ValueNull`）的 `BadLocked` 在实机无法安全构造**（不改游戏文件/不注入底层字典异常）；由离线 S-86–S-88 覆盖；实机只验证可构造的 `value_string`/`absent` 等原文状态与双段快照日志，报告必须如实区分，不得写成实机通过。
14. **R2 双段内存状态快照已由创作者正式采纳并实现**；其“内存状态序列化失败拒绝”分支由离线 S-89 以测试程序反射注入模拟（不暴露生产接口）。R5 测试模式门禁为默认关闭、仅内存、人工两击显式启用；**不改变 `TryForceReset` 既有状态语义、R1/R2 快照格式与 M1-B 规则**；使用强制重置/坏档注入前必须先核对测试槽身份并完成备份/还原预案（§2.7、§3.7）。
15. **R5 门禁的实机交互尚未验证**：F9“启用测试模式/关闭测试模式”按钮、门禁自动关闭（重新读取/新游戏/重置成功/停用）、`Main.TryWriteRawForTest` 独立复核在真实游戏中的表现归 M1-C-2（须另行授权）；离线第 26 组覆盖 `TestModeGate` 逻辑与 `LunStateService` 门禁语义，`DebugPanel`/`Main` 因依赖游戏程序集未离线实例化。
16. **R6 文档同步（rev5 补齐）**：本文档及 `PROJECT-HANDOFF.md`/`HANDOFF-小D.md`/`CHANGELOG.md` 统一记录：M1-C-1 已提交（初版 `5e102d0`、R5/R6 修订 `4774775`）；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；上次报告声称 R6 文档已同步但实际未落库，本次 rev5 纯文档修订补齐文档同步；**创作者已正式验收（2026-12-26）**；`Main`/真实 F9 交互尚待实机验证；M1-C-2 尚未获部署/实机授权；M1-C-3 仅设计获准、执行须另行批准。

---

## 8. 取证来源与参考资料（只读）

| 来源 | 读取/取证方式 | 用于本方案的事实 |
|---|---|---|
| 仓库 `src/PlotExpansion/Main.cs`、`DebugPanel.cs`、`LunStateService.cs`、`Core/*.cs`、两个 `.csproj`、`manifest.xml` | 直接阅读（只读） | 当前接线、服务 API、M0 面板、离线测试基线、空 runID 刷新语义 |
| 仓库 `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-b-pre-implementation-review.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`tests/test-log.md` | 直接阅读（只读） | M1 范围、既定约定、已验收状态与待验证项 |
| `Assembly-CSharp.dll` 的 `ModHelper`、`CustomUIDebugPanel`、`DevTools` | 只读反编译（ilspycmd） | F9 API 签名、分类/面板/按钮/异常/卸载/启用条件 |
| `Assembly-CSharp.dll` 的 `ModHook`、`PlayerStore`、`StoreStation`、`SaveFiles`、`AutosaveHelper`、`EndOfDayUIManager`、`EscapeUIManager`、`EmporiumEntry`、`NewGameData` | 只读反编译 + IL 调用者扫描 | 生命周期顺序、存档/手动保存/自动保存路径、`EndNight`/`OnHandlingNightlyServicesLate` 时点、`SaveFiles` 路径 |
| 游戏根目录 `dev.txt`、`Mods\PlotExpansion\PlotExpansion.dll`；存档目录列表 | 只读检查/哈希 | 开发工具启用状态、部署 DLL 哈希、备份目录范围 |
| 创作者 2026-12-26 对 M1-C 方案的决定与修订要求；rev2 审查意见 R1–R4；rev4 的 D-C-3～D-C-8 与 R2 采纳；M1-C-1 第一轮代码审查 R5/R6 | 对话记录（决定原样记录于 §6.1；审查要求见 §6.1 与 §6.2） | D-C-1=B、D-C-2=B、Dirty 重新读取=B、D-C-3=15 秒、D-C-4 关闭自动保存/暂停云同步、D-C-5 创作者操作实机、D-C-6 自检仅当前已验收规则、D-C-7 单一固定载荷、D-C-8 保持 0.1.0、R2 采纳；R1 原始 JSON 可用性/重试、R3 S-105 修正、R4 全文同步、R5 测试模式门禁、R6 文档状态统一 |
| 代码 `src/PlotExpansion/LunStateService.cs`（M1-B 基线 `fe04d4f` 与 M1-C-1 `5e102d0`/`4774775` 修订）、`Core/TestModeGate.cs`（R5 新增）、`Core/PanelActionConfirm.cs`、`DebugPanel.cs`、`Main.cs`；测试 `tests/PlotExpansion.Tests/Program.cs` 与 `tests/reports/m1-c/` | 直接阅读/构建/离线测试（只读存档） | `Has/Get` 异常、`Get` 返回 null、非法串、无 store、`Shutdown` 后各路径现状与 `RawText` 歧义（§2.8 第 14–16 条）；`OnGameLoadedNormal()` 无参数；R5 门禁默认关闭/启用/复核/固定载荷与第 26 组 41 条、总计 1161 PASS / 0 FAIL |
| 工作区 `.workbuddy/tmp` 下的只读取证脚本与反编译临时文件 | 前期创建的调查辅助，不纳入仓库 | 仅作调查辅助，不提交 |

**声明**：M1-C-1 实施与 R5/R6 修订已修改 `.cs`/测试工程并完成构建与离线测试（代码提交 `4774775`，`tests/reports/m1-c/` 有原始输出）；**本次文档同步提交仅更新方案/交接/CHANGELOG 文档，未修改任何 `.cs`/`.csproj`/`manifest.xml`/游戏文件/存档，未部署、未启动游戏、未接触任何真实存档**。

---

## 9. 文档状态与后续

- 本文档为 M1-C 方案 **rev6**（M1-C-1 已正式验收、M1-C-2 准备阶段状态）：已记录 D-C-1～D-C-8 全部创作者决定（§6.1）、R2 正式采纳、R5 测试模式门禁设计/使用流程与 S-110–S-121 测试及**第二轮审查确认 R5 代码审查通过**、M1-C-1 初版 `5e102d0`（1120 PASS / 0 FAIL）与第一轮审查 R5/R6 修订 `4774775`（离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误、报告 `tests/reports/m1-c/`）；`Main`/真实 F9 交互尚待实机验证。
- **当前状态（2026-12-26，rev6）**：**创作者已正式验收（2026-12-26；不代表 M1-C 整体完成或实机通过），未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存，离线 1161 PASS 不等于实机通过**；M1-C-2 部署/实机**尚未获授权**；M1-C-3 只读探查仍**仅设计获准、执行须另行批准**；M2 及后续未开始、禁止提前开发。
- 后续：提交并推送本轮 rev5 **纯文档修订**（代码基线仍为 `4774775`，本次未改代码），**M1-C-1 已经创作者正式验收；本轮 M1-C-2 仅完成准备包并立即停止**；若准备包审查发现问题，按意见修订准备材料（不改已验收代码）；**在创作者正式批准 M1-C-2 正式执行前，不进入 M1-C-2，也不自行部署或操作游戏**。
