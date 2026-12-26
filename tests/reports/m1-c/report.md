# M1-C-1 实施报告（F9 M1 调试面板、受控强制重置、Dirty 重新读取确认、确认状态机与离线测试）

- 批次：M1-C-1「`LunStateService` 受控强制重置 `TryForceReset` + 只读 `RawTextPresence` + 纯确认状态机/入口令牌解析 `Core/PanelActionConfirm.cs` + `DebugPanel.cs` M1 四分类面板 + `Main.cs` 接线调整 + 离线测试扩展（保留原 920 条并新增第 23–25 组 200 条）」
- 日期：2026-12-26
- 授权记录：创作者于 2026-12-26 明确批准“正式开始 M1-C-1 编码”，并确认：**D-C-3** 确认窗口统一 15 秒；**D-C-4** 实机测试前关闭自动保存并暂停 Steam 云同步；**D-C-5** 创作者亲自操作实机测试，ChatGPT 提供逐步清单，小D负责代码与报告；**D-C-6** 规则自检只检查当前已验收代码中的规则（不含 D-61）；**D-C-7** 坏档注入只提供一个固定非法数据载荷按钮；**D-C-8** 版本号保持 `0.1.0`；**R2 双段快照正式采纳**（存储原始 JSON 与当前内存状态 JSON 分段记录，内存状态序列化失败必须拒绝重置）。本次批准**仅覆盖 M1-C-1**。
- 方案依据：`docs/plans/m1-c-implementation-plan.md` rev3 §3.2/§3.3/§3.4/§3.5/§4/§5.1（S-70–S-89、S-90–S-97、S-100–S-105）
- 代码基线（本批提交前）：`fe04d4f`（`fe04d4fc2d88f1966a800daee67aedbab427b8f7`）；本批前的文档基线：`0687572`（M1-C 方案 rev3）；本批代码提交 SHA 见 Git 历史及后续交接文档同步记录。
- 性质：**仅离线编译与离线单元测试**；**未部署、未启动游戏、未读取/修改/接触任何真实存档、未订阅 `OnHandlingNightlyServicesLate`、未实现自动保存**。真实存档读写、生命周期钩子时序、磁盘持久化与 F9 面板真实交互均**未实机验证**（归 M1-C-2，须另行授权）。

## 1. 修改文件

| 文件 | 变更 |
|---|---|
| `src/PlotExpansion/LunStateService.cs` | 新增 `PreResetSnapshotKey="lun_state_v1_pre_reset_snapshot"`、`PreResetSnapshotPrefix="M1C_PRE_RESET_SNAPSHOT_V1"`、枚举 `LunRawTextPresence { Unknown, KeyAbsent, ValueNull, ValueString }` 与只读属性 `RawTextPresence`；在构造、`OnGameLoadedNormal`、`OnNewGameStarted`、`TrySave`、`TryForceReset`、`Shutdown` 全路径维护（`Has/Get` 异常与读档外层异常保守落 `Unknown`；`Has=false` → `KeyAbsent`；Get 成功读到 null → `ValueNull`；Get 成功读到具体字符串（含空串）→ `ValueString`）。新增受控 `TryForceReset(SaveSessionToken token, out string replacedRawText, out string error)`：入口前置与 `TrySave` 相同（活跃/store/空 runID 刷新/令牌校验）；仅 `Loaded`/`BadLocked` 允许；默认状态 JSON 经 `LunStateCodec` 校验并反序列化为独立提交对象；`Loaded` 时用 `LunStateCodec.TrySerialize(state)` 生成内存状态段（失败立即拒绝，无任何存储写入），`BadLocked` 记 `not_applicable`；`RawTextPresence=Unknown` 时只读重试 `Has/Get` 确认三态（异常即拒绝、不改任何字段）；写双段快照键并读回逐字符校验（失败拒绝，不写状态键）；记录两段取证日志（原文/内存状态 JSON 全文与长度、元数据、状态）；写前再校验令牌；写状态键默认 JSON（异常不改任何字段/令牌）；成功才换发新令牌（旧令牌立即失效）并更新 `Status=Loaded`/`RawText=defaultJson`/`RawTextPresence=ValueString`/`Dirty=false`/`LoadError=null`。失败不变量：内部 `state`/`Status`/`RawText`/`RawTextPresence`/`LoadError`/`Dirty`/当前令牌保持调用前值；全部入口不向外抛异常。 |
| `src/PlotExpansion/Core/PanelActionConfirm.cs`（新增） | 纯 C#、无游戏依赖。`F9ConfirmAction { None, ForceReset, InjectBad, ReRead }`；`F9EntryToken.TryResolveEntryToken(bool isActive, SaveSessionToken currentToken, out token, out error)`（无活动服务/无令牌返回 false、不输出令牌、原因含“当前无活动会话令牌；请先进入存档”）；`F9ConfirmState`：窗口 `ConfirmWindowSeconds=15`（D-C-3），`TryArm(action, token, armedAtUtc, out error)`（已武装时拒绝覆盖；绑定动作、令牌引用、代次、runID、slotId、store 引用、UTC 时间），`TryConfirm(action, nowUtc, currentToken, isTokenStillCurrent, out confirmedToken, out error)`（校验已武装/动作匹配/时间不倒退且 `<=15s`/武装令牌仍有效/当前令牌非空且 store 引用、代次、runID（Ordinal）、slotId 与绑定记录一致；任一失败立即解除武装、不输出令牌；成功输出武装令牌并一次性解除武装，不缓存复用），`Cancel()` 清空全部绑定字段；只读属性 `IsArmed/ArmedAction/ArmedToken/ArmedRunId/ArmedSlotId/ArmedGeneration/ArmedStore/ArmedAtUtc`。 |
| `src/PlotExpansion/DebugPanel.cs` | 重写为 M1 面板：面板 id `m1`、标题 `Plot Expansion · M1`、四分类 `状态/修改/存档/测试`；`Register()` 仅在 `ModHelper.AddDebugPanel` 返回 true 后注册全部按钮，返回 false 时只记 warning 且不注册任何按钮（避免按钮回退进官方 Special 列）；`Unregister()` 解除确认并调用 `RemoveDebugFunctions`。按钮：状态（打印模组信息 tall、打印当前日期、打印服务状态与完整状态 tall：服务字段/`RawTextPresence`/令牌 + `TryCopyState` 全部字段与派生值 `addictionTier/dailyExposureRate/E/rank/isInspectionTriggered`）；修改（好感 ±10、成瘾 ±1、越界 +0.5/−1、切换白线/灰线、推进一个晋升机会：`TryCopyState` 先判可用机会，`TryMutate` 内 `locked→open` 或 `CompleteOpportunity` 并输出机会编号/状态/day/好感/rank 变化）；存档（保存状态：固定“写入当前存档对象内存 modData、待游戏保存流程落盘、未验证磁盘持久化”口径；从当前存档对象内存重新读取（不重读磁盘）：`Dirty=false` 直接调无参 `OnGameLoadedNormal()`，`Dirty=true` 首次仅武装并 warning 警告放弃未保存修改、限时内第二次点击经确认与状态复核后执行；打印存储原文与长度：按四态分述、空串明确标长度 0；强制重置本模组数据：两次点击确认、`Loaded`/`BadLocked` 允许、成功打印新令牌与重置前原文/长度、失败不假装成功）；测试（写一条测试日志；运行规则自检：首行注明 M1-A rev2 口径不含 D-61/真实 ID 修订，在临时 `new LunState()` 上跑 30 项纯函数断言；旧会话令牌写入测试：`Dirty=true` 拒绝执行，`Dirty=false` 时以旧令牌调 `TryMutate/TrySave` 预期被拒并输出【PASS/FAIL】；注入坏档并重新读取：固定载荷 `{"schema":1,"favor":-1}`、两次点击确认、仅 `Loaded` 允许、`Dirty=true` 警告覆盖未保存修改、经 Main 测试写入委托写入后立即调无参 `OnGameLoadedNormal()` 验证 `BadLocked` 与原文保留）。所有按钮回调经 `Wrap` try/catch（异常记 `Error` 并取消确认）、每次点击重读 `CurrentToken` 并经 `F9EntryToken` 入口校验、点击其他按钮取消旧武装；面板不直接访问后端或 `PlayerStore.modData`。 |
| `src/PlotExpansion/Main.cs` | `OnEnable` 调整顺序：`EnsureStateService()` → 创建 `DebugPanel(ModId, Log, stateService, TryWriteRawForTest)` 并 `Register()`（成功日志“F9 调试面板已注册（Special → Plot Expansion · M1）”）→ `SubscribeLifecycleHooks()`（仍仅两个钩子）。新增私有 `TryWriteRawForTest(string raw, out string error)`：先 `PlayerStore.HasInstance` 门控，再经同一 `ModHelperSaveBackend.Set(ns, StateKey, raw)` 写固定非法载荷并记 warning，不修改服务状态。`OnDisable` 保持并明确“Shutdown → 退订两钩子 → 卸载面板”的顺序与日志。`Init` 日志更新为 M1-C 阶段（不宣称已验收/已实机）；**不订阅 `OnHandlingNightlyServicesLate`、无自动保存/定时器**。 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 仅新增一条 `<Compile Include="..\..\src\PlotExpansion\Core\PanelActionConfirm.cs" Link="Core\PanelActionConfirm.cs" />` 链接；无新依赖、不改引用。 |
| `tests/PlotExpansion.Tests/Program.cs` | 扩展 `FakeSaveBackend`（按 key 注入 `Has/Get/Set` 异常、`GetOverrides` 读回覆盖、`Calls`/`SetHistory` 调用序列与写入历史、`PokeMemory` 只改内存不计 Set；原有字段/计数/默认行为不变）。新增第 23 组 `TestServiceForceReset`（S-70–S-89，**140 条断言**）、第 24 组 `TestPanelActionConfirmState`（S-90–S-97，**30 条断言**）、第 25 组 `TestDirtyRereadMemorySemantics`（S-100–S-105，**30 条断言**）。**更新 1 处既有断言（S-06，未删减/未弱化防护意图）**：M1-B 时断言“无公开 Reset/Clear/Force/Delete/Overwrite 入口”；M1-C-1 经批准新增唯一受控入口 `TryForceReset`，S-06 改为断言“唯一 reset/force 类公开入口是 `TryForceReset(SaveSessionToken, out string replacedRawText, out string error)`（返回 bool、参数名与 out 类型精确匹配），且不存在其他 Reset/Clear/Force/Delete/Overwrite 公开入口”。其余 919 条既有断言未改动并全部 PASS。 |
| `tests/reports/m1-c/*`（新增） | 本报告、`build-mod.txt`、`build-tests.txt`、`test-output.txt`（完整原始输出）。 |

**明确未修改**：`src/PlotExpansion/Core/LunRules.cs`、`Core/LunState.cs`、`Core/LunStateCodec.cs`、`Core/SaveSessionGuard.cs`、`src/PlotExpansion/PlotExpansion.csproj`、`src/PlotExpansion/manifest.xml`（版本仍 `0.1.0`，按 D-C-8）、`.gitignore`、游戏文件与任何存档。未实现 D-61、2026-12-25 购买/检测规则、M4、M2、自动保存或夜切钩子探查。

## 2. 关键实现语义

### 2.1 `RawTextPresence` 全路径维护

| 路径 | `RawText` | `RawTextPresence` |
|---|---|---|
| 构造后 / 重置读取前 / `Shutdown` | null | `Unknown` |
| `OnGameLoadedNormal`：`Has` 抛异常 → `BadLocked` | null | `Unknown`（键存在性未知） |
| `OnGameLoadedNormal`：`Has=false` → `Loaded` 默认 | null | `KeyAbsent` |
| `OnGameLoadedNormal`：`Get` 抛异常 → `BadLocked` | null | `Unknown`（值未知） |
| `OnGameLoadedNormal`：`Get` 返回 null → 校验失败 `BadLocked` | null | `ValueNull`（成功读到 null） |
| `OnGameLoadedNormal`：`Get` 返回非法字符串（含 `""`）→ `BadLocked` | 该字符串 | `ValueString` |
| `OnGameLoadedNormal`：`Get` 返回合法 JSON → `Loaded` | JSON | `ValueString` |
| `OnGameLoadedNormal` 外层 catch → `BadLocked` | null | `Unknown` |
| `OnNewGameStarted` 正常 / 异常 | null | `Unknown`（新游戏不读旧键，存在性待重试确认） |
| `TrySave` 成功 | 写入 JSON | `ValueString` |
| `TryForceReset` 成功 | 默认 JSON | `ValueString` |

不变量：`ValueString ⇔ RawText != null`；`Unknown/KeyAbsent/ValueNull ⇔ RawText == null`。`RawTextPresence` 为只读运行期标记，不持久化。

### 2.2 `TryForceReset` 失败不变量与快照格式

- 入口前置与 `TrySave` 相同：`TryPrepareWriteAccess`（`active` → store 非 null → 空 `runID` 过渡刷新令牌 → `guard.TryValidate`）。未读档/无令牌/停用/过期/旧 store/旧 runID/旧代次全部拒绝且无任何后端调用。
- 状态检查顺序：入口前置 → 捕获调用前字段 → 校验 presence 与原文一致 / Loaded 有 state / BadLocked 无 state → 仅 `Loaded`/`BadLocked` → 生成默认 JSON 并反序列化为独立提交对象 → `Loaded` 时序列化当前内存状态（**失败立即拒绝，发生在任何存储调用之前**；`BadLocked` 记 `not_applicable`）→ `Unknown` 时只读重试 `Has/Get` 确认三态（异常即拒绝，不改字段）→ 写快照键 + 读回逐字符校验（失败拒绝、不写状态键）→ 记录两段取证日志 → 写前再校验令牌与身份 → 写状态键（异常不改字段/令牌，快照保留）→ 成功才 `guard.BeginSession` 换新令牌并统一更新字段。
- 快照 payload 固定前缀信封（`\n` 分隔，原文/内存 JSON 用 UTF-8 Base64）：
  - 首行 `M1C_PRE_RESET_SNAPSHOT_V1`
  - `capturedUtc`（UTC ISO-8601）、`statusBefore`（`Loaded|BadLocked`）、`dirtyBefore`（`true|false`）、`slotId`、`runId`、`tokenGeneration`
  - 存储原文段：`storagePresence=absent|value_null|value_string`、`storageRawLength`、`storageRawBase64`（`absent`/`value_null` 长度 0/Base64 空，仅由 presence 区分；`value_string` 含空串时长度 0/Base64 空仍记 `value_string`）
  - 内存状态段：`memoryStatePresence=present|not_applicable`、`memoryStateLength`、`memoryStateBase64`（`present` 为当前 `Loaded` 内存状态（含未保存修改）经 `LunStateCodec.TrySerialize` 的 JSON；`not_applicable` 长度 0/Base64 空）
- 成功口径：默认 JSON 已写入当前存档对象内存 `modData`，待游戏保存流程落盘（未验证磁盘持久化）；快照仅写内存 `modData`（读回校验），不代表落盘；不删除状态键/不清除其他键/不写 null/空串到状态键；`replacedRawText` 在 `value_string` 时为原存储字符串（空串保留为空串），`absent`/`value_null` 时为 null。
- 日志口径：两段取证日志含 `[存储原文段]` 与 `[内存状态段]` 标签、原文/内存 JSON 全文与长度、`statusBefore`/`dirtyBefore`/`loadError`/`slotId`/`runID`/令牌代次/UTC、快照读回校验结果；`Loaded+Dirty=true` 成功日志含“放弃未保存修改”；所有成功日志明确“内存 modData / 待游戏保存流程落盘（未验证磁盘持久化）”，无“已落盘修复/已重置磁盘存档”等表述；失败日志不假装成功。

### 2.3 `Dirty` 重新读取（面板侧）

- 入口统一检查 `service.IsActive` + `CurrentToken`（`F9EntryToken`）；无活动/无令牌只记 warning，不调用服务、不写存储、不武装。
- `Dirty=false`：单击即调用无参 `OnGameLoadedNormal()`（从当前存档对象内存 `modData` 重新读取，不读磁盘 `.es3`；旧令牌失效、新令牌签发、不写存储）。
- `Dirty=true`：首次点击只武装 `ReRead` 并 warning（明确“15 秒内再次点击同一按钮将放弃这些未保存修改，并从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）”，并列出点击其他按钮/超时/令牌失效/切档/新游戏/重新加载/停用取消）；限时内第二次点击确认通过且 `IsDirty==true && Status==Loaded` 复核通过才执行 `OnGameLoadedNormal()`；确认失败/超时/取消不执行、不改状态/Dirty/存储；超时后该次点击按新的第一次点击处理（若前置仍满足则重新武装并再次 warning，需再点一次才执行）；如确认通过后 `Dirty` 已变 false 或状态不再是 `Loaded`，取消且不执行，不静默改走直接读取。
- 日志措辞禁止“从磁盘重新加载/磁盘读取/重新读取磁盘存档/重载存档文件”；服务与面板日志经离线断言检查（服务侧）与实机 T-C 检查（面板侧，M1-C-2）。

### 2.4 安全边界

- `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs` 语义未变；`LunStateService` 仍不暴露公开 `LunState` 状态属性/字段，正式状态仅私有 `state`，只读经 `TryCopyState` 副本、修改经 `TryMutate`；`TryForceReset` 目标默认状态也是经 `LunStateCodec.TryDeserialize` 生成的独立提交对象。
- `Main.cs` 仍只订阅 `OnGameLoadedNormal` / `OnNewGameStarted`；无夜切钩子、无自动保存/定时器；`OnDisable` 顺序仍为先 `Shutdown`、再退订、最后卸载面板；`TryWriteRawForTest` 仅由面板“注入坏档”使用固定载荷并经 `PlayerStore.HasInstance` 门控。
- 未修改 `manifest.xml`（版本 `0.1.0`）、未修改工程引用、未部署构建产物到游戏目录（MOD 构建使用 `-p:SkipModInstall=true`）。

## 3. 编译结果（原始输出见同目录 `build-mod.txt`、`build-tests.txt`）

| 工程 | 命令 | 结果 |
|---|---|---|
| MOD（`src/PlotExpansion/PlotExpansion.csproj`） | `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj` | **成功，0 个警告 / 0 个错误**；未安装到 `Mods\PlotExpansion`；产物 `PlotExpansion.dll` SHA256 `fbb7d911628d2520ba44eca5164e2b4979ccad4d5650efc1f73cab24037c9079`（仅本机构建产物记录，未部署） |
| 测试（`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`） | `dotnet build -c Release -v:m tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | **成功，0 个警告 / 0 个错误** |

> 实际命令使用本机用户级 SDK 10.0.405（`C:\Users\garsbary\.dotnet\dotnet.exe`，`dotnet --version` = 10.0.405；系统 PATH 中 `C:\Program Files\dotnet\dotnet.exe` 无 SDK）。

## 4. 测试结果（完整原始输出见同目录 `test-output.txt`）

- 运行：`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`；**退出码 0**；**总计 PASS 1120 / FAIL 0**。
- 回归：原 920 条全部 PASS（原 10 组 401 + A 组 286 + G 组 102 + S 组 131：第 16–19 组 110 + 第 20 组 10 + 第 21 组 5 + 第 22 组 6），其中 S-06 按 M1-C-1 新契约由“无任何重置入口”更新为“唯一受控入口 `TryForceReset` 且签名精确、无其他重置类入口”（见 §1 说明），其余 919 条未改动。
- 新增：**200 条断言全部 PASS**
  - 第 23 组 `TestServiceForceReset`（S-70–S-89）：**140 条 PASS**。覆盖：
    - S-70 Loaded/ValueString 成功路径：状态/默认 JSON/`RawTextPresence`/令牌换发、快照两段解码一致、元数据（UTC/状态/Dirty/slot/runID/代次）、调用顺序 `Set(快照)→Get(快照)→Set(状态键)`、磁盘快照不变、日志口径；
    - S-71 BadLocked/ValueString（非法 JSON）成功路径：坏原文入快照、内存段 `not_applicable`、恢复 Loaded 且新令牌可正常修改/保存；
    - S-72 Loaded+Dirty=true：存储段=原 `rawText`、内存段=含未保存修改的状态 JSON（两段不同）、元数据 `dirtyBefore=true`、日志“放弃未保存修改”；
    - S-73 未读档/无令牌拒绝 + 反射覆盖 `Status=NotLoaded` 防御分支；S-74 Shutdown 后拒绝且无任何读写；S-75 过期令牌/旧 store/旧 runID/错误代次四类拒绝且当前会话不受影响；S-76 空 runID 过渡（空 runID 当前令牌可重置；runID 生成后旧空令牌被刷新失效拒绝、刷新后的 `CurrentToken` 重试成功）；
    - S-77 调用顺序与读回一致；S-78 快照写入异常（Loaded / BadLocked Unknown 重试成功 / BadLocked ValueString）拒绝且字段/令牌不变；S-79 快照读回异常 / 读回不一致拒绝；S-80 快照成功后状态键写入异常（Loaded / BadLocked）拒绝、字段/令牌不变、快照保留；S-81 Loaded+KeyAbsent（无键读档）成功，存储段 `absent`；
    - S-82 默认目标经 `LunStateCodec` 可反序列化且字段等于 `new LunState()`（schema=1/pre/未定线/全默认/opps 6 locked/pendingReport 等 null/stash 空/patrolOpp7=disabled）、副本隔离；
    - S-83 成功后旧令牌全拒/新令牌可读写、失败路径不换令牌；S-84 再次保存后修改再重置的双段快照（存储段=上次默认 JSON、内存段=含新修改 JSON、再次换令牌）；S-85 命名空间/其他键/其他模组键隔离、不删键不写 null/空串、重读只读 `StateKey` 不读快照键；
    - S-86 BadLocked Unknown 重试成功四态（a 非法串 / b 键不存在 / c 成功读到 null / d 空串）；S-87 重试仍失败三种（Has 仍抛 / Get 仍抛 / Has 恢复后 Get 抛）拒绝且字段/令牌不变、Set=0；S-88 五种 payload 三态/双段/元数据/不混写；S-89（测试程序反射注入 `Favor=999` 模拟内存状态序列化失败）拒绝、Set/Get/Has=0、字段/令牌/state 引用不变。
  - 第 24 组 `TestPanelActionConfirmState`（S-90–S-97）：**30 条 PASS**。覆盖未武装/None/null 令牌、入口 helper 三态、窗口常量 15 秒、武装绑定字段、已武装拒绝覆盖、窗口内确认成功且一次性消费、超时/边界 `<=15s`/时间倒退、动作不匹配与 `Cancel()`、令牌失效谓词/缺少谓词/四种字段不一致/当前令牌 null、伪造令牌绑定字段与 Store 引用二次比较、成功与超时互斥及成功后不缓存复用令牌。
  - 第 25 组 `TestDirtyRereadMemorySemantics`（S-100–S-105）：**30 条 PASS**。覆盖 Dirty=true 重读恢复内存 `modData` 内容并丢弃未保存修改（Set=0、盘快照不变、令牌轮换）、Dirty=false 直接重读（刚读档/刚 `TrySave`）、无键新游戏重读恢复默认+`KeyAbsent`、内存非法 JSON 重读进入 `BadLocked` 保留原文并换令牌、服务日志无“磁盘读取”措辞、无键读档 `Has=1/Get=0/Set=0`、S-105（R3）无存档对象调用无参 `OnGameLoadedNormal()` / `Shutdown` 后调用无参 `OnGameLoadedNormal()` / 入口 helper 无有效令牌拒绝 / 加载后服务公开方法传 null 令牌全部拒绝且无读写、状态/Dirty/令牌不变。
- 说明：`DebugPanel` 依赖游戏程序集 `ModHelper`/`StoreStation`/`PlayerStore`，离线测试工程不链接 `DebugPanel.cs`，故面板按钮的离线覆盖仅限纯状态机/入口 helper/服务语义与编译期 0 警告 0 错误；真实面板点击、`ModHelper` 后端异常、F9 注册与卸载日志在 M1-C-2 实机验证（T-C-01～T-C-31）。

## 5. 尚未验证事项

1. **未部署**：游戏目录 `Mods\PlotExpansion\PlotExpansion.dll` 仍为 M0 版；本次构建产物未复制到游戏目录。
2. **未实机**：未启动游戏、未进入任何存档；真实 `OnGameLoadedNormal`/`OnNewGameStarted` 触发时序、`ES3` 对 `modData/runID/saveSlotId` 的恢复、`TrySave`/`TryForceReset` 后经游戏保存流程（ESC 保存/保存热键/结束一天）落盘、退出→重启→重载一致性、F9 真实面板四分类与全部按钮、`mod-scan`、`ResetData`/`OnDisable` 真实日志顺序均未验证（M1-C-2，须 M1-C-1 通过 ChatGPT 审查与创作者验收后另行授权）。
3. `Has/Get` 抛异常导致 `BadLocked` 的 `Unknown` 重试分支（S-86/S-87）与成功读到 null 的 `BadLocked`（S-88 value_null）由离线 Fake 后端覆盖，实机正常流程无法安全构造，报告不写成实机通过。
4. 内存状态序列化失败分支（S-89）通过测试程序反射注入 `Favor=999` 的状态模拟，不暴露生产接口；`Status=NotLoaded` 且令牌有效的防御分支（S-73）通过测试侧反射覆盖，实机正常流程不可达。
5. 多 MOD 实机隔离（D-04）未验证；M1-C-3 `OnHandlingNightlyServicesLate` 只读探查仍未获执行批准、尚未进行；自动保存未实现。
6. 规则自检仅覆盖当前已验收的 M1-A rev2 稳定纯函数（旧 +3 / 旧 `item_*` ID），不含 D-61 与 2026-12-25 购买/检测修订（按 D-C-6）。
7. 面板真实交互细节（按钮可见性/列宽滚动、连续点击时序、其他按钮取消、切档/新游戏/强杀场景）只能由 M1-C-2 实机场景验证。
