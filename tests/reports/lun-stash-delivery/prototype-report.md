# 物资投递独立原型与离线测试报告（编码 B）

> 分支 `spike/lun-stash-delivery`（自 `6e5d40b5afb41a3035074ea2b474f241f19403dc`）。上游调查见 `stash-investigation.md`。
> **本报告为离线原型与离线测试；正式核心源码只读链接用于验证真实 `StageDrop`/编解码逻辑，但存储适配器、Unity 渲染、真实储物格与实机生命周期均未运行。离线通过 ≠ 实机通过。**

## 一、本轮产出

| 文件 | 作用 |
|---|---|
| `tests/spikes/lun-stash-delivery/LunStash.Core/StashDeliveryModels.cs` | 储物格状态/写入结果/目标接口/物资池接口/日志模型 |
| `tests/spikes/lun-stash-delivery/LunStash.Core/StashDeliveryRunner.cs` | 投递执行器：真实 `ServiceOrder.StageDrop` + 真实 `LunStateCodec` 克隆；状态副本操作、成功才 commit；失败保留、版本拦截、异常兜底 |
| `tests/spikes/lun-stash-delivery/LunStash.Core/CandidatePool.cs` | **测试夹具**确定性池 v1（`fixture_` 前缀，非正式物资池）；splitmix64 稳定种子 |
| `tests/spikes/lun-stash-delivery/LunStash.Core/SimulatedStashTarget.cs` | 仅测试替身：容量/创建失败/无效 ID/中途失败回滚/旧物资保留 |
| `tests/spikes/lun-stash-delivery/LunStash.Tests/Program.cs` + `.csproj` | 离线测试（net10.0；只读链接正式 `src/PlotExpansion/Core/*.cs`；引用本机 `Newtonsoft.Json.dll` 仅本地产物、不随仓库提交） |
| `tests/spikes/lun-stash-delivery/LunStash.UnityAdapter/NativeStashTarget.cs` + `.csproj` | 真实接口适配**编译校验**草案（`Private=false`，不部署、不修改游戏目录） |
| `tests/spikes/lun-stash-delivery/README.md` | 运行方式与边界 |

未修改 `src/PlotExpansion/`、正式测试工程及共享入口、`PROJECT-STATUS.md`、`ROADMAP.md`、`tests/test-log.md`、`tests/CODING-HANDOFF.md`、总控/剧情文档；未新增正式存档字段；未部署任何 DLL；未读写真实存档。

## 二、原型设计要点

1. **真实核心复用**：测试工程以 `<Compile Include>` 只读链接正式 `src/PlotExpansion/Core/*.cs`（`LunState.cs`、`LunStateCodec.cs`、`ServiceOrder.cs`、`LunRules.cs`、`LunSchedule.cs` 等全部 Core），直接调用真实 `ServiceOrder.StageDrop`、`ServiceOrder.Stage`、`ServiceOrder.Available`、`LunStateCodec.TrySerialize/TryDeserialize`；**未复制、未改写任何正式规则**。
2. **投递执行器 `StashDeliveryRunner.Run(current, day, target, pool, commit, onAppliedItems)`**：
   - `day<=0` 或无 `StashDeliveries` → 直接返回（不探测储物格）；
   - 只因"存在 `Kind ∈ {L3,L5}` 且 `DeliverDay<=day` 的待办"才探测 `target.Probe()`；
   - 状态经正式 `LunStateCodec` 序列化/反序列化克隆，所有修改作用于副本；仅当至少一条待办被 `StageDrop` 成功移除才 `commit(clone)`，原对象不被改动；
   - 按 `L3`、`L5` 顺序循环处理同 kind 的多条到期记录（失败即停该类，保留其余）；
   - 版本处理：`PoolVersion==1` 的条目才交给正式 `StageDrop`（其内部硬编码 `PoolVersion==1`）；其他版本只记录日志并**保留待办**，不静默丢弃，也不进入 append；
   - 适配器返回失败/抛异常：`StageDrop` 返回 false、pending 保留；异常映射为失败日志（含异常类型），不提交。
3. **确定性池 `CandidatePoolV1`**：仅夹具。同 `(Kind, PoolVersion, Seed, DeliverDay)` → 完全相同的物品清单；不依赖 `string.GetHashCode()`；`Supports(v) => v==1`。**真实池内容（商品/数量/概率/价值）未定稿，接入方替换此实现即可。**
4. **状态与保存建议**：`onAppliedItems` 回调给上层"本批真实加入的物品清单"，用于 `TrySave` 失败时回滚（详见调查报告第四节，候选方案 S1）。
5. **适配层草案 `NativeStashTarget`**（仅编译校验）：`Probe()` 依次判 `dumpingGroundStashFound` → `EmporiumEntry` 存在 → 找 `IsStash` 物品（`afterhourInventory` → `stashHolderElement` → `GetParkedItems()`）→ `HiddenStashHelper.IsRepaired`；`TryAppend` 先 `DirectoryMaster.Has<GameItem>` 校验全部 ID，再逐件 `DirectoryMaster.Item(id, isOwned:true)` + `GraphUtils.CanAccept` + `GraphUtils.TryAcceptAll`；任一失败用 `inventory.Expel(item)` + `item.Destroy()` 回滚已加入实例（append-only，旧物资不动）。**未在游戏内运行。**

## 三、实际运行结果

### 3.1 离线测试（已实际运行）

命令（`tests/spikes/lun-stash-delivery/LunStash.Tests`，`dotnet run -c Release -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen"`）退出码 **0**：

```text
tests passed=27 failed=0 assertions=147
```

| 任务单要求场景 | 测试（`LunStash.Tests/Program.cs`） |
|---|---|
| 三级单独投递 | `L3 alone on due Monday delivers once and consumes the pending entry` |
| 五级单独投递 | `L5 alone on due Monday delivers independent pool` |
| 不同类型同时到期 | `both L3 and L5 due same Monday: both delivered, deterministic order, both consumed`；`multiple same-kind pending (legacy state) both delivered in one run` |
| 未到日期 | `before due day: nothing probed, nothing appended, pending kept` |
| 正常周一投递（周五+3=周一 36） | `formal Stage: L3/L5 set DeliverDay = Friday+3 (Monday=36) and require stash found`；`L3 alone…` |
| 周一重复调用 | `repeat call same Monday is idempotent (no duplicate items, no extra append)` |
| 投递成功后读档 | `reload after delivery: persisted state has no pending, items stay` |
| 失败后重试 | `capacity insufficient keeps pending, then retry succeeds once`；`partial append failure rolls back and keeps pending; retry yields exactly one batch` |
| 储物格未发现 | `stash unavailable states keep pending and append nothing`（`Undiscovered`） |
| 储物格未加载 | 同上（`NotLoaded`）；另有 `LockedNotRepaired` |
| 容量不足 | `capacity insufficient keeps pending, then retry succeeds once` |
| 已有未领取物资 | `existing unclaimed items are preserved (append-only)` |
| 部分物品加入失败 | `partial append failure rolls back and keeps pending; retry yields exactly one batch` |
| 物品创建失败 | `item creation failure keeps pending and adds nothing`；`adapter exception keeps pending (no partial state change)` |
| 物品 ID 无效 | `invalid item id keeps pending and adds nothing` |
| 相同种子重复执行 | `same seed + version + kind produces identical plan; different seeds differ` |
| 物资池版本发生变化 | `pool version change: v2 entry is blocked by formal StageDrop filter and stays pending` |
| 旧档缺少相关字段 | `formal codec: old save without stashDeliveries loads empty, not null` |
| 死亡终止未执行物资 | `D-127 death: pending cleared at accept, already-delivered stash items remain`（真实 `ServiceOrder.Stage` 的 `Toxic` 分支） |
| 已投递物资在死亡后保留 | 同上（已投递实例数不变） |
| 内部清查不清合法待办 | `internal audit / inspection state does not clear legitimate pending`（真实编码器校验的 `InspectionState`） |
| 跨槽及 runId 隔离 | `cross-slot / runId isolation: two worlds do not share pending or items` |
| 逾期顺延（候选行为） | `late catch-up (day 38 with due 36) still delivers once` |

### 3.2 失败测试与修复记录（如实保留）

首次运行：`tests passed=24 failed=3 assertions=133`，三项均为原型/测试自身问题，非环境：

1. `pool version change` 失败：发现正式 `ServiceOrder.StageDrop` 用 `x.PoolVersion==1` 过滤，v2 待办导致 `Find` 返回 null、执行器日志未被写入（默认值恰为 `Ok`）。→ 修正执行器：显式区分"正式可处理（v1）"与"被正式过滤器拦截（其他版本）"，后者记录 `CreationFailed` 并保留待办；测试改为断言**v2 即使池源声明支持也不会被正式 `StageDrop` 投递**（真实发现，已写入调查报告）。
2. `D-127 death` 失败：测试先塞入 L5 待办再调 `Stage(target=5)`，而 `ServiceOrder.Available` 对 L5 要求"当前无同 kind 待办"→ 真实规则拒绝。→ 改为先挂 L3 待办（模拟另一未履约服务），`Stage(5, Toxic)` 成功清空全部待办；测试数据问题，规则本身正确。
3. `internal audit…` 失败：`InspectionState.status/result` 合法取值分别为 `none/paper/auditor/done`、`""/pretty/barely/fail/betray`，测试写了非法值被真实编码器拒绝。→ 改为 `done`/`pretty`。此失败反向验证正式编码器校验有效。

修复后重跑：27 通过 / 0 失败 / 147 断言 / 退出码 0。

### 3.3 适配层编译（已实际运行）

```text
已成功生成。 0 个警告 0 个错误
```

`LunStash.UnityAdapter`（netstandard2.1）只读引用 `Assembly-CSharp.dll`、`UnityEngine.dll`、`UnityEngine.CoreModule.dll`、`Newtonsoft.Json.dll`（`Private=false`），未复制、未部署、未启动游戏。编译仅证明所调用的原版成员签名与可访问性，**不证明运行期行为**。

### 3.4 保存一致性候选方案对比（离线模拟，非已定机制）

| 场景 | 模拟结果 | 结论 |
|---|---|---|
| S1 崩溃于保存前（内存投递未落盘） | 重载后待办仍在、库存为空 → 重放一次，最终恰好一批 | 安全（重放，无重复） |
| S2 无补偿：库存落盘而状态保存失败 | 重载后待办仍在 + 库存已有物品 → 再投一次 → **库存 2 倍** | **存在重复风险（已实证）** |
| S3 推荐补偿：状态保存失败则回滚本批实例 | 回滚后库存为空、待办保留 → 重试一次 → 最终恰好一批，旧物资保留 | 最小改动可消除重复 |
| S4 状态落盘而库存未落盘（现实中不应出现） | 重载无待办且无物品 → **丢失** | 说明状态与库存必须同一次 `SaveGame` 落盘；不得先只保存状态 |
| S5 候选"已投递指纹"字段 | 跳过重复投递、无重复 | 需新增正式字段（本轮禁止），且对 S4 有反向丢失风险，待总控评估 |

## 四、已知限制与未验证项

- 未在游戏内运行；储物格实际网格尺寸、玩家能否取出物品（`mayInventoryRemoveItemFunc=false`）、夜间循环对内部物品影响均待 V-S1–V-S4 实机。
- 真实物资池未定稿：`CandidatePoolV1` 是夹具（`fixture_*` ID 与假设价值），**不是正式池、不代表真实价格**。
- 未实现真实 `IStashPoolSource` 与真实 `TryMutate` 集成代码（属编码 A 的 `src/` 权限）；`NativeStashTarget` 的逐件创建/堆叠方式（每件 `DirectoryMaster.Item` 建 1 个）与真实堆叠合并策略需实机对照。
- 未修改 `ServiceOrder.StageDrop` 的 `PoolVersion==1` 硬编码（正式源码，禁止本轮修改）；相关的旧待办迁移策略待总控/创作者决定。
- 漏投补发规则未确认；当前 `DeliverDay<=day` 的顺延行为只是现有正式语义，不是新决定。

## 五、提交总控复核

### 已完成及验证结果

- 储物格、物品创建/容器写入、保存/加载顺序、夜间清理范围、场景移动等 12 项调查完成（见 `stash-investigation.md`）。
- 周一投递节点比较并推荐：主节点 `OnGameSaving`（`Save()` 内现有 `Dawn()`），兜底 `OnWakingUpEarly`/`OnGameLoadedLate`；不采用开店钩子。
- 离线原型：真实正式 Core（`StageDrop`/`LunStateCodec`/`Stage`/`Available`）只读链接，27 测试通过 / 0 失败 / 147 断言；适配草案编译 0 警告 0 错误；保存一致性 S1–S5 场景对比完成。
- 新发现已记录：`StageDrop` 的 `PoolVersion==1` 硬编码；`DirectoryMaster.Item` 未知 ID 返回占位物；`TrySave` 失败无补偿的重复窗口；`StageDrop` 无生产调用方。

### 未解决的技术问题

1. 储物格是否允许玩家取物（P0）与真实网格/堆叠行为（V-S1/V-S2）。
2. 夜间 `FindAllNightItems()`/`ChemicalHelper`/`MachineFridge` 对储物格内物品的真实影响（V-S4）。
3. `StageDrop` 的 `PoolVersion==1` 硬编码导致非 v1 待办永久滞留：需正式源码变更或迁移策略。
4. `NativeStashTarget` 的逐件创建、堆叠与失败回滚未实机验证；`GraphUtils.CanAccept` 对可堆叠物品的预检可能偏保守或需先合并。
5. 实证了无补偿时"库存已存、状态未存"会重复投递；S1 补偿需要 `LunScheduler.Save()` 在 `TrySave` 失败分支调用回滚（属编码 A 正式源码改动）。

### 等待创作者裁决的事项

- 物资池具体商品、数量、概率、总价值与三档取舍（O-06 / Q-09 R-03）——需等 3.3 真实数据提取后由创作者定稿。
- 逾期未投（漏投）后的补发/顺延规则（当前沿用 `DeliverDay<=day` 顺延，属未确认规则）。
- 物资池版本变化后的旧待办：保留等待支持 / 按新池重投 / 通知后丢弃。
- 若 V-S1 证实玩家无法取出储物格物品，是否要求编码 A 额外处理。

### 与其他窗口的接口依赖

- **编码 A**：① 实现 `IStashDeliveryTarget`（有 `NativeStashTarget` 草案）并实机核对；② 实现真实 `IStashPoolSource`；③ 在 `LunScheduler.Run(null,false)` 接入 `StashDeliveryRunner` 并通过 `TryMutate` 提交；④ `Save()` 的 `TrySave` 失败补偿回滚；⑤ `StageDrop` 版本硬编码调整；⑥ 按 V-S1–V-S7 实机核验与 3.3 商品数据提取。
- **总控**：复核本报告与调查报告；裁决 S1/S2 与版本策略；批准后续正式源码修改（本轮未改 `src/`）。
- **剧情窗口**：无改动；投递/领取无提示、纸条、对白（D-125）。

### 下一阶段建议

1. 先做 V-S1（储物格可用性与领取能力）与 V-S3（保存一致性），二者决定整体可行性与接入方式。
2. 并行做商品提取，回填真实候选池后交创作者定稿。
3. 总控确认 S1 与 `StageDrop` 版本处理后，由编码 A 在正式分支接入。
