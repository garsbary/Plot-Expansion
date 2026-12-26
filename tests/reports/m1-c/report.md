# M1-C-1 审查修订报告（R5 测试模式门禁 + R6 文档状态同步；离线测试 1161 PASS / 0 FAIL）

> **后续说明（2026-12-26 M1-C-2 准备阶段 r2，rev7）**：本报告为 M1-C-1 提交时的历史记录（其中 `robocopy` 恢复步骤已由 `scripts/m1-c-2/` 脚本取代，见方案 rev7 §2.7）。本文件旧版本曾记 DLL 哈希 `fbb7d911...`（`5e102d0` 报告）/`a7b88441...`（`4774775` 报告），对应旧产物缺失、构建早于提交且未固定元数据，无法复现，**已作废不作部署校验**（详见 `tests/reports/m1-c-2/dll-hash-investigation.md`）。M1-C-2 唯一候选为固定 `SourceRevisionId=4774775...` + `EnableSourceLink=false` 构建的 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（见 `deploy/m1-c-2/` 与 `tests/reports/m1-c-2/preparation-report.md`，待审查确认）。另：M1-C-1 后续已通过创作者正式验收（2026-12-26），但仍未实机验证。

- 批次：M1-C-1「F9 M1 调试面板、受控强制重置 `TryForceReset`、只读 `RawTextPresence`、确认状态机、`Dirty` 重读确认」**第一轮审查修订**
- 日期：2026-12-26
- 依据：ChatGPT 对 M1-C-1 提交 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5` 的第一轮独立代码审查结论「暂不通过，要求在 M1-C-1 范围内修订」：
  - **R5**：破坏性 F9 操作缺真正的测试模式门禁（强制重置、坏档注入默认拒绝；实际写入路径再次检查；`Main.TryWriteRawForTest()` 独立检查门禁；不得允许任意原始字符串写入；关闭/拒绝时不调用后端 `Set`；新增离线测试；说明如何避免正式存档误启用并给出使用流程）。
  - **R6**：`docs/plans/m1-c-implementation-plan.md` 与其他文档统一为 rev4 状态，清理过时/矛盾的“待决定”“R2 未采纳”等残留。
- 本次授权范围：**仅修订 M1-C-1**，不授权 M1-C-2。未部署、未启动游戏、未读取/修改/接触任何真实存档、未订阅 `OnHandlingNightlyServicesLate`、未实现自动保存/定时器。
- 修订前代码基线：`5e102d0`（`5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`）；本轮修订代码提交 SHA 见 Git 历史（`src/` + `tests/` + 本报告）。
- 状态口径：小D报告完成并提交 = 是；ChatGPT 代码审查通过 = **否（第一轮暂不通过；本轮为 R5/R6 修订，待 ChatGPT 复审）**；创作者验收通过 = 否；游戏实机验证通过 = 否。

## 1. R5 测试模式门禁设计与实现

### 1.1 新增 `src/PlotExpansion/Core/TestModeGate.cs`（纯 C#、无游戏依赖、可离线测试）

| 成员 | 语义 |
|---|---|
| `ApprovedBadPayload` | 唯一批准固定非法载荷 `{"schema":1,"favor":-1}`（D-C-7）；`IsApprovedPayload(raw)` 要求逐字符相等，null/空串/空白/其他合法 JSON/改序/前后缀/追加等任意变体一律拒绝 |
| `IsEnabled` / `BoundSlotId` / `BoundRunId` / `BoundGeneration` / `EnableCount` | 只读诊断；默认关闭（`IsEnabled=false`） |
| `TryEnable(store, runId, slotId, token, out error)` | 显式启用：store/token 非 null，且令牌的 `Store` 引用、`RunId`、`SlotId` 与传入当前身份一致；只记录内存绑定字段（store 引用、runID、slotId、令牌引用、代次），不读写存储、不修改服务状态 |
| `TryAuthorize(store, runId, slotId, token, out error)` | 实际写入前复核：必须已启用，且 store 引用、runID、slotId、令牌引用、代次、令牌自身字段全部与启用时一致；任一不满足立即 `Disable()` 并返回 false（原因含“测试模式未启用”或“测试模式已失效”） |
| `TryAuthorizeTestWrite(store, runId, slotId, token, rawPayload, out error)` | 坏档注入写前统一复核：先门禁/会话（未启用或失效即拒绝），再固定载荷校验；默认关闭时任何载荷均返回“测试模式未启用” |
| `Disable()` | 清空全部绑定字段，幂等，不触碰存储/服务状态/令牌 |

### 1.2 防误启用设计（无法可靠区分正式存档与测试副本 → 默认关闭 + 明确人工启用）

1. **默认关闭**：每次 `Main.OnEnable` 新建 `TestModeGate`，初始 `IsEnabled=false`；任何读档/新游戏/加载都不会自动启用。
2. **仅内存、不持久化**：门禁状态不写入 `modData`、不落盘、不随存档保存；重启游戏/重新启用模组后必然回到关闭；游戏存档内容无法把门禁“恢复”为启用。
3. **仅人工显式启用**：仅在 F9「测试」分类连续点击两次“启用测试模式（仅测试副本，默认关闭；连续点击两次确认）”并 15 秒内二次确认、经入口令牌与当前会话校验、且服务状态为 `Loaded`/`BadLocked`，才由 `LunStateService.TryEnableTestMode(token, out error)` 绑定**当前**存档对象/runID/slotId/当前令牌启用；启用日志醒目标注当前 slotId/runID/令牌代次与“仅限独立测试存档副本”。另有“关闭测试模式（立即生效）”可随时手动关闭（幂等）。
4. **会话绑定、自动失效**：门禁绑定到启用时的具体存档对象引用、runID、slotId、令牌引用与代次；`OnGameLoadedNormal`（重新读取/读档）、`OnNewGameStarted`（新游戏）、`TryForceReset` 成功换发新令牌、`Shutdown`、以及任何绑定字段不一致都会立即关闭门禁（原因明确写入日志），再次测试须重新人工启用。
5. **实际写入路径双层独立复核**：
   - 强制重置：`LunStateService.TryForceReset` 在入口令牌校验后、读取/写入任何内容前调用 `testModeGate.TryAuthorize(store, runId, slotId, token, out error)`；拒绝时 `error="测试模式门禁拒绝：…"`，`Set/Get/Has=0`，状态/原文/Presence/Dirty/LoadError/令牌保持调用前值。`TryForceReset` 的既有状态语义、R1 三态重试、R2 双段快照格式与读回校验均未改变（仅增加门禁前置）。
   - 坏档注入：`Main.TryWriteRawForTest(raw, out error)` **独立检查**（不信任调用方）：服务/门禁存在且活动 → `PlayerStore.HasInstance`（不懒创建）→ 后端可用 → 当前令牌非 null → `testModeGate.TryAuthorizeTestWrite(store, runId, slotId, token, raw, out gateError)`（门禁 + 固定载荷）→ `Status==Loaded`；全部通过才调用同一 `ModHelperSaveBackend.Set(ns, StateKey, TestModeGate.ApprovedBadPayload)`；任一不满足直接拒绝且**不调用后端 `Set`**。写入值使用常量而非调用方传入串。
   - 面板层（F9）：`ForceReset` / `InjectBadAndReread` 在武装前与第二次点击执行前均调用 `service.IsTestModeEnabled(token)`；关闭时拒绝、解除/不武装、不调用服务、不写存储。面板不自行写后端。
6. **构造 fail-closed**：`LunStateService` 构造函数新增必填 `TestModeGate testModeGate` 参数，传 null 抛 `ArgumentNullException`（不允许无门禁运行）。
7. **实际使用流程（仅独立测试存档副本）**：
   1. 按 M1-C 方案 §2.7 关闭游戏、整目录备份存档并生成 SHA256 清单；按 D-C-4 关闭自动保存并暂停 Steam 云同步；
   2. 启动游戏，**只新建/载入独立测试存档槽**（不打开任何正式存档）；打开 F9「状态」→“打印服务状态与完整状态”，核对日志中的 slotId/runID 确认为测试槽；
   3. 到「测试」分类，连续点击两次“启用测试模式（仅测试副本，默认关闭；连续点击两次确认）”（15 秒内），看到启用 warning（含 slotId/runID/代次）后才可使用破坏性按钮；
   4. 需要强制重置/坏档注入时，各自再连续点击两次对应按钮（15 秒窗口）；每次成功后会因换发令牌/重新读取自动关闭测试模式，需再次测试时重新启用；
   5. 测试结束点击“关闭测试模式（立即生效）”或直接退出/停用（自动关闭）；退出游戏后按备份清单 `robocopy /MIR` 还原并逐文件 SHA256 校验 `RESTORE_VERIFIED_IDENTICAL`。
   - 说明：由于无法从代码层可靠区分“正式存档”与“测试副本”，采用上述**默认关闭、仅内存、不持久化、人工两击显式启用并绑定当前会话**的安全方案，避免正式存档被意外启用；但仍要求操作前必须核对测试槽并具备备份/还原流程，此要求同时写入方案 rev4 与交接文档。

### 1.3 文件修改清单

| 文件 | 变更 |
|---|---|
| `src/PlotExpansion/Core/TestModeGate.cs`（新增） | R5 门禁纯类（默认关闭/显式启用/会话绑定/自动失效/固定载荷限制/统一写前复核） |
| `src/PlotExpansion/Core/PanelActionConfirm.cs` | 枚举新增 `F9ConfirmAction.EnableTestMode = 4`（启用测试门禁的两击确认动作） |
| `src/PlotExpansion/LunStateService.cs` | 构造注入必填 `TestModeGate`（null 抛异常）；新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；`OnGameLoadedNormal`/`OnNewGameStarted`/`Shutdown`/`TryForceReset` 成功后自动关闭门禁；`TryForceReset` 写入前门禁复核（拒绝零后端读写）；既有状态/快照/令牌语义未改 |
| `src/PlotExpansion/DebugPanel.cs` | 测试分类新增“启用测试模式（仅测试副本，默认关闭；连续点击两次确认）”“关闭测试模式（立即生效）”（共 21 按钮）；`ForceReset`/`InjectBadAndReread` 武装前/执行前检查门禁；状态打印显示测试模式；日志/警告同步 R5 口径；固定载荷引用 `TestModeGate.ApprovedBadPayload` |
| `src/PlotExpansion/Main.cs` | 每次 `OnEnable` 新建默认关闭 `TestModeGate` 传入服务；`TryWriteRawForTest` 独立复核活动/存档对象/令牌/门禁/固定载荷/Loaded 后才写常量；`OnDisable` 清引用；日志说明测试模式默认关闭 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 追加链接 `Core/TestModeGate.cs` |
| `tests/PlotExpansion.Tests/Program.cs` | `ServiceContext` 持有 `Gate` 并注入服务；新增 `EnableTestModeForFixture` 并在既有 S-70–S-89 的 37 处用例中显式启用门禁（仅夹具准备，未删除/弱化任何业务断言，原 1120 条全部保留）；新增第 26 组 `TestTestModeGate` 41 条断言（S-110–S-121） |
| `tests/reports/m1-c/*` | 本报告、新构建输出（`build-mod.txt`、`build-tests.txt`）、完整测试输出（`test-output.txt`） |

**明确未修改**：`LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`PlotExpansion.csproj`、`manifest.xml`（版本仍 `0.1.0`）、游戏文件、任何真实存档；未部署、未启动游戏、未订阅夜切钩子、未实现自动保存。

## 2. R6 文档状态同步

- `docs/plans/m1-c-implementation-plan.md` 统一为 **rev4**：清理 §0/§1/§2.4/§2.8/§2.10/§3/§4/§5/§6/§7/§9 中残留的“rev3/待创作者决定/R2 尚未采纳/本方案待审查/仅计划未改”等矛盾表述；补充 R5 测试模式门禁设计、使用流程与 S-110–S-121 测试；状态统一为“D-C-1～D-C-8 均已决定、R2 已正式采纳、M1-C-1 已提交待 ChatGPT 审查与创作者验收（第一轮 R5/R6 修订已提交）、M1-C-2 尚未获部署/实机授权、M1-C-3 仍仅设计获准执行须另行批准”。
- `docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`CHANGELOG.md` 同步最新代码基线、离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误、R5/R6 修订记录、四态口径与未授权边界；不把离线测试写成实机验证，不把修订提交写成审查通过/验收通过。

## 3. 编译结果（原始输出见 `build-mod.txt`、`build-tests.txt`）

| 工程 | 命令 | 结果 |
|---|---|---|
| MOD | `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj` | 成功，**0 个警告 / 0 个错误**；未安装到游戏目录；产物 `PlotExpansion.dll` 107,008 字节，SHA256 `a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3`（仅本机构建产物记录，未部署） |
| 测试 | `dotnet build -c Release -v:m tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 成功，**0 个警告 / 0 个错误** |

> 本机用户级 SDK：`C:\Users\garsbary\.dotnet\dotnet.exe`，版本 10.0.405。

## 4. 测试结果（完整原始输出见 `test-output.txt`）

- 运行：`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`；**退出码 0**；**总计 PASS 1161 / FAIL 0**。
- 保留既有 **1120 PASS**（逐组断言数与修订前一致）：
  - 原 10 组 401 + A 组 286 + G 组 102 + S 组 131 = 920；
  - 第 23 组 `TestServiceForceReset`（S-70–S-89）140；第 24 组 `TestPanelActionConfirmState`（S-90–S-97）30；第 25 组 `TestDirtyRereadMemorySemantics`（S-100–S-105）30。
  - 既有 S-70–S-89 用例仅在夹具准备阶段显式调用 `TryEnableTestMode` 以通过 R5 门禁到达原业务分支；断言内容与预期未改动、未删除、未弱化（如 S-78/S-79/S-80/S-87/S-89 仍验证失败不变量与零写入）。
- 新增第 26 组 `TestTestModeGate`（**41 条断言全部 PASS**，S-110–S-121）：
  - S-110（5 条）：门禁默认关闭（`IsEnabled=false`/绑定字段 0/`EnableCount=0`）；默认关闭 `TryAuthorize` 与固定载荷 `TryAuthorizeTestWrite` 均拒绝且原因含“测试模式未启用”；`TryEnable` 空 store/空 token 拒绝且保持关闭；`Disable` 幂等。
  - S-111（3 条）：批准载荷逐字符等于 `{"schema":1,"favor":-1}`；`IsApprovedPayload` 接受唯一常量、拒绝 null/空串/空白/`{}`/其他合法 JSON 值/前后缀/改序/追加字段/换行/尾随字符。
  - S-112（3 条）：`TryEnable` 对 store 引用/runID/slotId 不一致全部拒绝（保持关闭）；显式启用成功并绑定字段；启用后 `TryAuthorize` 与固定载荷 `TryAuthorizeTestWrite` 通过。
  - S-113（2 条）：启用后非固定载荷（其他 JSON/空串/null）经 `TryAuthorizeTestWrite` 一律拒绝并给固定载荷错误；载荷拒绝不关闭门禁且批准载荷仍可通过。
  - S-114（7 条）：启用后 store 引用/runID/slotId/令牌代次/同字段不同令牌引用/令牌 null/存档对象 null 任一变化均拒绝、原因含“测试模式已失效”、门禁立即自动关闭。
  - S-115（4 条）：服务默认关闭（`Gate.IsEnabled=false`、`IsTestModeEnabled=false`）；Loaded 下 `TryForceReset` 拒绝且错误含“测试模式未启用”；`Set/Get/Has=0`；状态/原文/Presence/Dirty/LoadError/令牌/门禁全部不变。
  - S-116（2 条）：BadLocked 默认关闭同样拒绝（含“测试模式未启用”、`Set/Get/Has=0`、仍 BadLocked、原文保留、LoadError/Dirty/令牌/门禁不变）。
  - S-117（6 条）：未读档/无令牌 `TryEnableTestMode` 拒绝（含“令牌”）；过期令牌拒绝（含“会话令牌无效”、门禁关闭）；Loaded 显式启用成功且只对当前令牌生效；启用后强制重置成功（Set=2、默认 JSON、新令牌有效、旧令牌失效）；成功后门禁自动关闭；新令牌重新显式启用后可再次重置成功（Set=2、再次自动关闭）。
  - S-118（2 条）：BadLocked 可显式启用并重置成功（replacedRaw=坏原文、Set=2、门禁自动关闭）；`Shutdown` 后 `TryEnableTestMode` 拒绝（含“服务已停用”、零后端调用、门禁关闭）。
  - S-119（5 条）：`OnGameLoadedNormal` 自动关闭门禁且未重新启用即重置拒绝（Set=0、原文未改）；`OnNewGameStarted` 自动关闭；`DisableTestMode` 首次 true/再次 false、之后重置拒绝且 Set=0、令牌未变；`Shutdown` 自动关闭。
  - S-120（1 条）：门禁被手动/外部失效后 `TryForceReset` 在写入前复核拒绝（含“测试模式未启用”、`Set/Get/Has=0`、原文/状态/Dirty 不变）。
  - S-121（1 条）：`LunStateService` 构造缺少 `TestModeGate`（null）抛 `ArgumentNullException`（fail-closed）。
- 说明：`DebugPanel.cs` 与 `Main.cs` 依赖游戏程序集 `ModHelper`/`PlayerStore`，离线测试工程不链接；其门禁调用顺序（面板层 UX 检查、服务 `TryForceReset` 写前复核、`Main.TryWriteRawForTest` 独立复核固定载荷）由代码审查与 M1-C-2 实机验证覆盖；门禁逻辑本身已由第 26 组离线覆盖。

## 5. 尚未验证事项

1. 未部署（游戏内仍为 M0 版 DLL）；未启动游戏；未进入任何存档；未读写任何真实存档。
2. F9 真实面板 21 个按钮（含新增启用/关闭测试模式按钮）、两次点击 15 秒窗口、会话切换自动关闭门禁的实机交互未验证（M1-C-2，须另行授权）。
3. 生命周期钩子实机时序、磁盘持久化（保存→退出→重启→重载）、`mod-scan`、多 MOD 隔离（D-04）均未实机验证。
4. `Has/Get` 读取异常导致 `BadLocked` 的 `Unknown` 重试分支与成功读到 null、内存序列化失败分支仅由离线 Fake/反射覆盖，实机无法安全构造，报告不写成实机通过。
5. M1-C-3 只读探查仅设计获准、执行须另行批准；自动保存未实现；M2 及后续未开始。
6. 本修订后尚未通过 ChatGPT 复审与创作者验收。
