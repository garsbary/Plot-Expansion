# M1-B-3 实施报告（状态服务与生命周期接线）

- 批次：M1-B-3「`LunStateService`（读档/坏档锁定/事务式修改/手动保存/停用）+ `Main.cs` 适配与 2 个钩子接线 + B/C/D 服务级离线测试」
- 日期：2026-12-25
- 代码基线（本批前）：`15056b7`（M1-B-2）；状态同步文档提交：`e9ec6cc`
- 方案依据：`docs/plans/m1-b-pre-implementation-review.md` §5.3、§5.4、§6 B/C/D 组、§9 M1-B-3
- 审查修订（针对原提交 `7611fc7`）：按代码审查意见**删除公开 `State` 属性**，正式状态仅由私有字段持有；外部读取只能经 `TryCopyState` 取得独立副本，状态修改必须统一经 `TryMutate`。同目录 `build-mod.txt`、`build-tests.txt`、`test-output.txt` 为修订后重新生成。
- 审查修订 2（针对 `d1a63bd`，消除 `TryMutate` 状态引用泄漏）：原实现在完整校验通过后直接执行 `state = working`，外部 `Action<LunState> mutate` 委托可保存传入的 `working` 引用（或其嵌套对象/集合引用），并在 `TryMutate` 成功后继续修改正式状态，绕过完整校验与 `Dirty` 标记。修订为：校验通过后用已校验 JSON 经 `LunStateCodec.TryDeserialize` **再创建独立提交对象**，再把该对象赋给正式 `state`；委托保存的 `working` 及其 `Visit`/`Opps`/`Opp`/`StashDeliveries`/`PendingReport` 等引用后续再被修改也不影响正式状态。
- 审查修订 3（针对 `74598d3`，`TryMutate` 外部委托期间会话变化/停用/嵌套重入）：外部 `mutate` 委托可调用服务公开方法（`OnNewGameStarted`/`OnGameLoadedNormal`/`Shutdown` 或嵌套 `TryMutate`），原实现委托返回后直接提交外层 `commit`，可能覆盖新会话、新读档、内层已提交状态或破坏停用语义。修订为：委托执行、完整校验并生成独立提交对象后，正式提交前调用 `TryVerifyCommitPreconditions` 复核：服务仍 `active`；当前 store 引用与本次开始时一致；当前 `runID` 与开始时一致；原 `SaveSessionToken` 经 `guard.TryValidate` 仍有效；状态仍 `Loaded` 且非 `BadLocked`；内部正式 `state` 仍是本次开始时捕获的原对象引用。任一失败返回 false、不提交外层 working、不修改当前状态/Dirty、不写存储并给出明确原因。重入语义：允许内层 `TryMutate` 正常执行提交；内层成功替换正式状态后外层因引用不一致被拒；内层失败未替换状态时外层可继续提交。同目录 `build-mod.txt`、`build-tests.txt`、`test-output.txt` 为修订 3 后重新生成。
- 性质：**仅离线编译与离线单元测试**；未部署、未启动游戏、未读写任何真实存档；**真实存档、生命周期钩子与磁盘持久化均未实机验证**（归 M1-C）。

## 1. 修改文件

| 文件 | 变更 |
|---|---|
| `src/PlotExpansion/LunStateService.cs`（新增） | 命名空间 `PlotExpansion`；`ISaveBackend`（`Has/Get/Set`）；`LunStateLoadStatus`（`NotLoaded/Loaded/BadLocked`）；`LunStateService`（注入 backend / getStoreOrNull / getRunId / getSlotId / 日志回调）。常量 `ModDataNamespace="plot_expansion_lun"`、`StateKey="lun_state_v1"`。公开成员：`IsActive`、`Status`、`RawText`、`IsDirty`、`LoadError`、`CurrentToken`、`OnGameLoadedNormal()`、`OnNewGameStarted(string)`、`IsTokenCurrent(token)`、`TryCopyState(token,out copy,out error)`、`TryMutate(token,mutate,out error)`、`TrySave(token,out error)`、`Shutdown()`。**正式状态 `state` 为私有字段，不通过任何公开属性/字段暴露**；受控读取仅 `TryCopyState` 独立副本，修改仅 `TryMutate`。**修订 2**：`TryMutate` 校验通过后从已校验 JSON 反序列化出独立提交对象再赋给 `state`，不直接把传入委托的 `working` 引用交给正式状态。**修订 3**：`TryMutate` 在正式提交前复核活跃/令牌/store 引用/runID/`Loaded` 非坏档/正式状态对象引用；复核失败拒绝提交（不覆盖当前状态、不误改 Dirty、不写存储）。全部公开入口内部 try/catch，不向外抛异常。 |
| `src/PlotExpansion/Main.cs` | `OnEnable` 保留 F9 面板注册，创建 `ModHelperSaveBackend` 与 `LunStateService`（日志回调接 `Log.Log/Warning/Error`），用 `hooksSubscribed` 防重复，仅订阅 `ModHook.OnGameLoadedNormal` 与 `ModHook.OnNewGameStarted`；处理器内部再包 try/catch；`OnDisable` 先 `stateService.Shutdown()`，再退订两个钩子，清空服务/适配器引用，最后卸载面板；`GetStoreOrNull` 用 `PlayerStore.HasInstance ? PlayerStore.Instance : null`（避免 `Instance` 懒创建）；`ModHelperSaveBackend` 仅调用 `ModHelper.HasModData/GetModData(ns,key,null)/SetModData`。不订阅 `OnGameLoadedInit/Early/Late`、`OnHandlingNightlyServicesLate`、任何顾客/对话/生成钩子；不启用自动保存。 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 链接 `src/PlotExpansion/LunStateService.cs`。 |
| `tests/PlotExpansion.Tests/Program.cs` | 保留原有 10 组 401 条、A 组 286 条、G 组 102 条；新增 `FakeSaveBackend`（内存字典 + 模拟磁盘快照 + 调用计数 + 可注入异常）与 `ServiceContext`；新增 4 个测试方法（第 16–19 组）共 **110 条**断言。**审查修订 1**：测试对服务状态的读取统一改走 `ReadServiceState`（内部调用 `TryCopyState` 取独立副本，不再访问任何公开状态属性），并新增第 20 组（`TestServiceStateEncapsulation`）共 **10 条**断言（S-40–S-42）。**审查修订 2**：新增第 21 组（`TestServiceMutateReferenceLeak`）共 **5 条**断言（S-50–S-53），验证委托保存的 `working` 及嵌套对象/集合引用不能修改正式状态、`Dirty`/`Set` 次数符合预期、保存写入提交对象内容、失败回滚路径同样隔离。**审查修订 3**：新增第 22 组（`TestServiceMutateReentrancyAndLifecycleGuards`）共 **6 条**断言（S-60–S-65），验证委托内 `OnNewGameStarted`、`OnGameLoadedNormal`、`Shutdown`、嵌套 `TryMutate`（内层成功 / 内层失败）及正常提交路径。 |
| `tests/reports/m1-b-3/*`（新增） | 本报告、`build-mod.txt`、`build-tests.txt`、`test-output.txt`。 |

明确未改：`Core/LunState.cs`、`Core/LunStateCodec.cs`、`Core/LunRules.cs`、`Core/SaveSessionGuard.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、`.gitignore`。未实现 D-61 结算、购买检测/真实 ID/欣快度/毒性、M4 低药效反馈、M2 顾客/对话/日程/剧情、M1-C F9 面板或强制重置交互。

## 2. 关键实现语义

- **读档 `OnGameLoadedNormal`**：取 store（null 则警告返回，不读写）→ `guard.BeginSession(store, runId ?? "", slotId)` → `backend.Has`：false → 内存默认 `LunState`、`Loaded`、`Dirty=false`、`RawText=null`、不写回；true → `backend.Get` → `LunStateCodec.TryDeserialize`：成功 → `Loaded`、保留 `RawText=raw`；失败 → `BadLocked`、`State=null`、`RawText=raw` 原样、禁止修改/保存；`Has`/`Get` 异常同样 `BadLocked` 且不写。
- **新游戏 `OnNewGameStarted`**：签发新会话令牌（可为空 `runID`），默认状态，`Loaded`、`Dirty=false`、`RawText=null`；不读 backend、不写；参数内容不用于身份判断。
- **空 runID 过渡**：任一写入口（`TryCopyState`/`TryMutate`/`TrySave`）先 `EnsureRunIdRefreshed`：仅当当前令牌 `RunId==""`、同一 store 引用且 `getRunId(store)` 已非空时，以同一 store + 新 `runID` 重签（代次 +1，旧空 runID 令牌作废）；调用方需重新读取 `CurrentToken`。
- **状态封装（审查修订）**：不提供公开 `State` 属性或任何公开字段/属性返回正式 `LunState`；`TryCopyState` 校验令牌/活跃/`Loaded` 后用编解码往返返回深度副本，调用方改副本不影响正式状态（也不置 `Dirty`、不写存储）；`TryMutate` 是修改正式状态的唯一入口；`SaveSessionToken` 不携带 `LunState`，`LunStateCodec` 不持有正式状态；`Main.cs` 仅以私有字段持有 `LunStateService`、无公开访问器；现有 `LunRules` 公开方法仅接受调用方传入的 `LunState` 做规则运算，不持有服务正式状态。
- **事务式 `TryMutate`**：活跃/store/刷新/令牌 → 非坏档且 `Loaded` → 捕获本次 `stateAtStart`/`runIdAtStart` → codec 往返克隆 → `mutate(副本)` → `TrySerialize` 完整校验 → 用已校验 JSON 经 `LunStateCodec.TryDeserialize` 再创建独立提交对象 → **提交前复核**（仍 `active`、当前 store 引用与开始一致、当前 `runID` 与开始一致、原令牌 `guard.TryValidate` 有效、状态仍 `Loaded` 且非 `BadLocked`、正式 `state` 仍与 `stateAtStart` 为同一引用）→ 全部通过才以提交对象替换内部状态并置 `Dirty=true`；**不直接将传入外部委托的 `working` 对象赋给正式状态**，委托保存的 `working` 及其嵌套对象/集合引用在成功后继续被修改也不影响正式状态；任何失败/异常（含提交对象创建失败、提交前复核失败）原内部状态/当前会话状态/`Dirty`/存储完全不变。委托期间若调用 `OnNewGameStarted`/`OnGameLoadedNormal`/`Shutdown` 或嵌套 `TryMutate` 成功替换状态，外层复核拒绝提交；嵌套 `TryMutate` 内层失败未替换状态时外层可正常提交。
- **`TrySave`（持久化口径）**：校验令牌与状态 → `TrySerialize` → 写前再次校验令牌 → `backend.Set(ns,key,json)`；成功后 `RawText=json; Dirty=false`，日志为“已写入当前存档对象（内存 modData）……待游戏保存流程落盘（未验证磁盘持久化）”。**返回 true/`Dirty=false` 只表示 JSON 已写入当前存档对象内存字典，不代表磁盘存档已写入**；`Set` 抛异常时返回 false、`RawText` 不变、`Dirty` 保持，不假装成功。
- **`Shutdown`（OnDisable）**：活跃置 false、`guard.Invalidate()`、清空内存状态/引用；不调用 `backend.Set`、不自动保存；可重复调用；停用后生命周期通知被忽略，服务不可复活。
- **`Main` 接线核对**：仅出现 `OnGameLoadedNormal +=/-=`、`OnNewGameStarted +=/-=` 四个钩子操作；无夜切/Init/Early/Late 钩子；存档调用仅 `HasModData` / `GetModData(ns,key,null)` / `SetModData`；`OnDisable` 路径不调用 `SetModData`。

## 3. 编译结果（原始输出见同目录 `build-mod.txt`、`build-tests.txt`）

| 工程 | 命令 | 结果 |
|---|---|---|
| MOD（`src/PlotExpansion/PlotExpansion.csproj`） | `dotnet build -c Release -p:SkipModInstall=true -v:m` | **成功，0 个警告 / 0 个错误**；未安装到 `Mods\PlotExpansion`；产物不含 `Newtonsoft.Json.dll` |
| 测试（`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`） | `dotnet build -c Release -v:m` | **成功，0 个警告 / 0 个错误** |

## 4. 测试结果（原始完整输出见同目录 `test-output.txt`）

- 运行：`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`，退出码 0。
- **总计：PASS 920 / FAIL 0**（原提交 `7611fc7` 为 899 条；审查修订 1 新增 10 条至 909 条；审查修订 2 新增第 21 组 5 条至 914 条；审查修订 3 保留全部原有断言并新增第 22 组 6 条至 920 条）。
  - 原有 10 组：401 PASS（未改动）。
  - A 组（M1-B-1 JSON 编解码）：286 PASS（未改动）。
  - G 组（M1-B-2 会话守卫）：102 PASS（未改动）。
  - S 组（M1-B-3 服务/接线）：**131 PASS / 0 FAIL**（第 16–19 组 110 条 + 第 20 组 10 条 + 第 21 组 5 条 + 第 22 组 6 条；对正式状态的读取统一经 `ReadServiceState`→`TryCopyState` 副本）：
    - 第 16 组（46 条）：B-01–B-06、C-12 读档部分。覆盖无键读档默认/不写回、合法 JSON 读档、6 种坏输入（重复键/未知字段/超范围/未知 schema/根非对象/截断）均 `BadLocked` 且原文逐字符保留、坏档锁定后 `TrySave`/`TryMutate`/`TryCopyState` 全拒且 `Set=0`、重复读档仍锁定、`Has`/`Get` 异常捕获并锁定、反射核查无 Reset/Clear/Force/Delete/Overwrite 公开入口、未进档所有入口安全且 backend 零调用。
    - 第 17 组（29 条）：C-01/C-09/C-10/C-11/C-14、B-06。覆盖委托异常、超范围、部分合法+非法步长、非法枚举、重复 `reductionItemIds`、`pendingAddictionDelta=99` 均回滚且原状态不变；成功修改后 `Dirty=true` 未写存储；`TryCopyState` 深拷贝且改副本不影响正式状态；`TrySave` 只写内存字典、模拟磁盘快照未变、日志用词为“写入当前存档对象（内存 modData）/待游戏保存流程落盘”且不含“已保存到磁盘/落盘成功/持久化已验证/已持久化”；`Set` 抛异常时 `RawText` 不变、`Dirty` 保持、内存旧 JSON 未被覆盖、错误日志记录、恢复后重试成功；新服务实例读回写入的 JSON。
    - 第 18 组（29 条）：C-02–C-08、C-12 保存部分、C-13。覆盖空/伪造令牌拒绝且状态不变；新游戏后旧令牌失效、状态默认、不读取/不写；空 `runID` 在模拟 `InitialSave` 后旧令牌被拒、自动重签后新令牌可存默认状态；换档后旧令牌对新档/旧视图均失效、新会话读取新档数据；延迟旧回调携带旧令牌写入被拒且新会话/存储未受影响；`Shutdown` 后令牌失效、不自动保存、重复停用幂等、停用后通知忽略；回主菜单 `store=null` 与重进相同 `runID/slot` 新 store 旧令牌不复活；重复 `OnGameLoadedNormal`/`OnNewGameStarted` 安全且无多余写入。
    - 第 19 组（6 条）：D-01–D-03 离线模拟。以 `ns:key` 字典模拟 `ModHelper` 拼接语义：另一 MOD 同名 key 与同 JSON 字段名（`schema`/`favor`）独立存在、互不覆盖、可各自读回；本 MOD 只读写 `plot_expansion_lun:lun_state_v1`，同命名空间其他 key 不变。
    - **审查修订新增第 20 组（10 条，S-40–S-42）**：
      - S-40（6 条）：反射核查 `LunStateService` 公开属性中没有 `State` 且无任何属性返回 `LunState`（公开属性仅 `IsActive`/`Status`/`RawText`/`IsDirty`/`LoadError`/`CurrentToken`）；公开字段不含 `state`/`State` 或 `LunState` 类型；公开方法无直接返回 `LunState`；`TryCopyState` 以 `out` 副本方式提供受控读取；`SaveSessionToken` 不携带 `LunState`；`LunStateCodec` 无持有/返回正式状态的公开属性或字段。
      - S-41（2 条）：修改 `TryCopyState` 返回的副本（`favor`/`exposure`/`lowPotencyFeedbackPending`/`visit.kind`/`reductionItemIds`/`opps`）不影响正式状态；修改副本不改变 `Dirty`（保持 `true`）且不触发存储写入（`Set=0`）。
      - S-42（2 条）：无有效令牌时 `TryCopyState` 拒绝且不返回副本；坏档锁定后 `TryCopyState`/`TryMutate` 均被拒且无法取得/触碰正式状态。
    - **审查修订 2 新增第 21 组（5 条，S-50–S-53）**：
      - S-50（1 条）：在 `TryMutate` 委托中保存 `working` 及 `Visit`/`Opps`/`Opp`/`StashDeliveries`/`PendingReport` 引用；成功后经 `TryCopyState` 确认修改已提交，`Dirty=true`、存储写入次数 `Set=0`。
      - S-51（2 条）：通过保存的 `working` 与各嵌套对象/集合引用修改 `Favor`/`Exposure`/`PendingAddictionDelta`/`LowPotencyFeedbackPending`/`Phase`/`Line`、`Visit` 字段与 `ReductionItemIds`、`Opps` 元素及 `Opp` 字段、`StashDeliveries`、`PendingReport` 后，正式状态完全不变；`Dirty` 保持 `true`、`Set` 仍为 0。
      - S-52（1 条）：`TrySave` 写入存储的是提交对象内容（篡改后的引用未被写入），成功后 `Dirty=false`、`Set=1`。
      - S-53（1 条）：校验失败回滚路径中委托同样保存了失败的 `working` 引用，之后修改该引用不影响正式状态、存储原文、`Dirty=false` 与 `Set` 计数。
    - **审查修订 3 新增第 22 组（6 条，S-60–S-65）**：
      - S-60（1 条）：mutate 委托内 `OnNewGameStarted` → 外层拒绝提交（错误含提交前复核失败/原会话令牌已失效）、旧令牌失效、新令牌有效、新游戏默认状态保留（favor=0）、`Dirty=false`、`Set=0`。
      - S-61（1 条）：mutate 委托内 `OnGameLoadedNormal` → 外层拒绝提交、旧令牌失效、新令牌有效、新读档状态保留（favor=55）、`Dirty=false`、`Set=0`。
      - S-62（1 条）：mutate 委托内 `Shutdown` → 外层拒绝提交（服务已停用）、服务保持停用、`Status=NotLoaded`、状态不可读、`Dirty=false`、`Set=0`。
      - S-63（1 条）：mutate 委托内嵌套 `TryMutate` 且内层成功 → 内层 favor=30 提交保留，外层旧副本被拒（错误含正式状态已被其他操作替换），`Dirty=true`、`Set=0`。
      - S-64（1 条）：嵌套 `TryMutate` 内层校验失败未替换状态 → 外层复核通过并提交 favor=40、`Dirty=true`、`Set=0`。
      - S-65（1 条）：正常 `TryMutate`（无重入/无生命周期变化）复核通过并成功提交 favor=42、`Dirty=true`、`Set=0`、无错误。
  - **D-04（真实 `ModHelper`/`PlayerStore.modData` 多 MOD 隔离）离线无法验证，留待 M1-C/独立测试 MOD。**

## 5. 尚未验证事项

- **真实存档与磁盘持久化**：`TrySave=true`/`Dirty=false` 只验证到写入当前存档对象（内存 `modData`）；游戏 `PlayerStore.SaveGame()`/`WriteSlotFile` 落盘、退出重进读回、未保存退出丢失行为均未实机验证（M1-C 按“保存→退出→重新加载”验证）。
- **生命周期钩子**：`OnGameLoadedNormal` 时 `modData`/`runID`/`saveSlotId` 是否已恢复、`OnNewGameStarted` 早于 `InitialSave` 的实机时序与空 `runID` 刷新、重复触发情况、`OnDisable` 实际调用，均仅依赖反汇编证据与离线模拟，未实机验证。
- **真实 `ModHelper` 行为与 MOD 隔离**：`HasModData/GetModData/SetModData` 在游戏进程内的实际调用、其它 MOD 同名键/同 JSON 字段名真实隔离未实测（D-04）。
- **M1-C 功能**：F9 扩展面板、坏档提示与显示、强制重置二次确认、部署、`mod-scan`、独立测试存档实机验收均未开始。
- **未实现的业务规则**：D-61 每周 +2 结算、购买检测/真实物品 ID/欣快度/毒性、M4 低药效反馈业务、M2 顾客/对话/日程/剧情均不在本批范围，未改动。

## 6. 口径声明

- 审查修订 3 仅为 `TryMutate` 增加提交前完整复核（活跃/令牌/store 引用/runID/加载状态/正式状态对象引用），保留修订 2 的独立提交对象隔离，并新增第 22 组复核测试；未改变业务规则、事务回滚语义、`Dirty` 标记口径、令牌逻辑、生命周期钩子设计或持久化口径，未新增自动保存。
- 本批仅离线编译与离线测试；**未部署、未启动游戏、未接触任何真实存档**。
- 离线测试通过 ≠ 游戏实机存档/生命周期/落盘验证通过；任何报告与日志均不得表述为“已保存到磁盘/落盘成功/持久化已验证”。
