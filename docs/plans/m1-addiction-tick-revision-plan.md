# M1 最小代码改动方案：成瘾规则与每日越界 tick 修订

> 编写日期：2026-12-24　｜　状态：**待创作者确认（尚未修改任何 `.cs` / 测试代码）**
> 依据：规格 [`len-v0.1-implementation-spec.md`](../specs/len-v0.1-implementation-spec.md) §5.1「成瘾结算规则」、F-16/F-17/F-29、U-14/U-20/U-21/U-22、Q-12；决定记录 `decisions.md` D-51–D-54；变量说明 `docs/systems/variables.md` §1.3/§1.4。
> 范围：只修订 M1-A 数据模型、纯函数规则与离线单元测试；**不进入 M1-B，不改 `Main.cs` / `DebugPanel.cs` / 工程文件 / `manifest.xml`，不部署、不启动游戏、不接触存档。**

## 一、数据结构（`src/PlotExpansion/Core/LunState.cs`）

| 位置 | 新增/修改 | 类型 | 默认 | 说明 |
|---|---|---|---|---|
| `LunState` | 新增 `LastExposureTickDay` | `int` | `0` | 每日越界 tick 持久化去重水位：已执行每日越界处理的最高游戏日；`0` = 尚未处理（D1 起可处理） |
| `LunState` | 新增 `PendingAddictionReduction` | `int` | `0` | 本次对话累计、待对话结束结算的成瘾减少总量（正数表示减多少；赛纳普斯 10、奥克莫吸 1） |
| `LunState.PendingAddictionDelta` | 语义收紧 | `int` | `0` | 只表示待结算的**正向**成瘾增加（仍 ≥0），不再与减少相减 |
| `VisitSnapshot` | 新增 `ReductionItemIds` | `List<string>` | `new List<string>()` | 本次来访已计入成瘾减少的物品 ID（按字符串 Ordinal 去重）；随 `visit` 清空，不跨来访 |

- `PurchaseAddiction` / `ContrabandAddiction` / `OverturnAddiction` 保持现有 bool 标记：分别表示购买环节、上缴环节、越权来源本次是否已记 +1；**不新增**按物品 ID 的增加记录（规则禁止按 ID 累加）。
- 编码/解码（M1-B `LunStateCodec`）以后需同步默认值与校验：`lastExposureTickDay >= 0`、`pendingAddictionReduction >= 0`、`reductionItemIds` 非 null/元素非空。**本次不改 M1-B。**

## 二、规则层（`src/PlotExpansion/Core/LunRules.cs`）

### 1. 每日越界 tick 去重：`ApplyDailyExposureTick(LunState state, int day)`

- 入口校验：`state == null` 抛参数异常；`day < 1` 或 `day <= state.LastExposureTickDay` 直接返回 `false`（不改任何状态）。
- 一旦 `day > state.LastExposureTickDay`：**先无条件写入 `state.LastExposureTickDay = day`**（表示该日已处理）。
- 然后仍按原条件决定是否涨越界：仅当 `line == grey` 且 `phase == post` 且 `day > FrozenUntilDay` 且 `rate > 0` 时 `exposure = AddExposure(exposure, rate)`；白线 / `pre` / 冻结日 / 已达 30 均不涨，但水位已推进。
- 返回值仍表示 `exposure` 是否实际改变。
- 不补算跨过的中间日：`day` 从 5 跳到 8 时只在 8 这次调用中处理一次（按 8 的当前状态），水位记为 8；之后 9 再处理一次。
- 与周五时序的关系：周五当天 `day=19` 先调用 tick（若尚未处理）→ 更新 V → 对话结束再用 `E = V + 5 × dailyExposureRate` 判定；触发后 `frozenUntilDay=下周三`，周三（含）前 tick 不涨但推进水位，周四恢复涨。
- 旧档缺字段时 `LastExposureTickDay=0` 为默认，下一次 tick 视为未处理。

### 2. 成瘾减少：替换为按物品 ID 去重

- 新增常量/查表（把已定数值收口到规则层）：
  - `SanapusAddictionReduction = 10`（赛纳普斯 `item_black_injector`）
  - `OkomoxiAddictionReduction = 1`（奥克莫吸 `liquid_nomore` / `item_pink_alt_injector`；原 2 撤回）
  - `GetAddictionReductionAmount(string itemId)`：上述 ID 分别返回 10 / 1；其余返回 0。
- 新增 `TryAddAddictionReduction(LunState state, string itemId, int amount)`，**移除旧 `AddAddictionReduction(LunState, int)`**（旧签名无 ID，无法满足按 ID 去重；仓库中仅测试调用）。
  - `state == null` 抛异常；`line != grey`、`amount <= 0`、`itemId` 为空/空白、`state.Visit == null` → 返回 `false`（白线不收、不记；无当前来访不记）。
  - 若 `visit.ReductionItemIds == null` 初始化为空列表；用 `StringComparer.Ordinal` 判断：已包含该 `itemId` → 返回 `false`（同一来访同 ID 多次成交只计一次）。
  - 未包含 → 加入列表、`state.PendingAddictionReduction += amount`、返回 `true`。
  - **不同 ID 分别计**：赛纳普斯 + 奥克莫吸同场 → 分别 +10 / +1；同一 ID 多次调用仅第一次成功。
  - **不跨来访**：去重列表属于 `VisitSnapshot`，来访结束 `visit=null` 后自然清空；下一次来访新建快照可重新计同 ID。
  - 即使本次已有正向增加成交，也允许把减少记入 `PendingAddictionReduction`（保证成交顺序无关）；是否抵消由结算统一裁决。
- 数值来源：调用方（M4 购买成交结算）用 `GetAddictionReductionAmount(item.Id)` 取 amount 后调用；M1 不实现购买系统。

### 3. 成瘾增加：保持现有来源上限并明确语义

- `TryAccrueAddiction(state, source)` 行为不变（仅灰线、有 `visit`、按来源各记一次）：
  - `Purchase`：购买环节首次成功 +1 并置 `visit.PurchaseAddiction=true`；此后再调用（不论多少种/件/不同 ID）均返回 `false`。
  - `Contraband`：上缴环节首次成功 +1 并置 `visit.ContrabandAddiction=true`；重复/多 ID 均返回 `false`。
  - `Overreach`：越权来源首次成功 +1 并置 `visit.OverturnAddiction=true`；重复返回 `false`。
- 购买与上缴是两个独立标记：两者都成功 → `pendingAddictionDelta = 2`；加越权最多 3。**不会按物品 ID 分别增加**。
- 仅更新注释与相关测试预期（原「三源各一次」仍成立，但补充两环节独立上限与不按 ID 累加）。

### 4. 对话结束统一结算：增加优先于减少

`CommitPendingAddiction(LunState state)`：

1. 取出 `gain = PendingAddictionDelta`、`reduction = PendingAddictionReduction`、`visit` 引用；随后两个 pending 字段清零。
2. `hasIncrease = gain > 0 || visit != null && (visit.PurchaseAddiction || visit.ContrabandAddiction || visit.OverturnAddiction)`。
   - 说明：购买、上缴、越权任一有效成瘾增加成交都算有效增加（越权也是当面成交的成瘾品，按现有 +1 规则保留）。
3. 灰线：
   - 有增加：`delta = +gain`；`reduction` 忽略（不抵消、不结转）。
   - 无增加：`delta = -reduction`。
   - `next = clamp(addiction + delta, 0, 12)`；`next <= 0` → `addiction=0`、`line=white`、`thanksPending=true`；否则 `addiction=next`。
4. 白线：`addiction=0`（不变），不改 `line` / `thanksPending`。
5. 未定线（`line` 为空，含 `phase=pre`）：只清两个 pending，不改 `addiction` / `line`。
6. 不在此函数清 `visit` 或 `visit.ReductionItemIds`：由来访结束统一把 `visit` 置空（M2 接入）；但 `pending` 字段已清零，未参与结算的减少不结转。

**关键边界**：成瘾 12，本次只有赛纳普斯 + 奥克莫吸（无增加）→ 12−10−1=**1**（仍灰线，不是 0）；成瘾 12，同场有购买成瘾增加 +1 与赛纳普斯 −10 → 增加优先 → 12+1 夹到 12，减少不抵消；成瘾 1，奥克莫吸 −1 → 0 回白并置感谢。

## 三、离线测试（`tests/PlotExpansion.Tests/Program.cs`）

- 更新既有减量用例到新 API（带 `itemId` + `GetAddictionReductionAmount`），新增至少以下断言/场景：
  - 购买环节：1 种成瘾增加物品 → +1；多个不同 ID → 仍 +1；同 ID 多次成交 → 仍 +1；重复调用来源被拒。
  - 上缴环节：多个不同 ID/多件 → 仍 +1；与购买独立。
  - 同一次来访购买 + 上缴都触发 → 合计 +2；只有购买 → +1；只有上缴 → +1；再触发越权 → 合计最多 +3。
  - 增加优先：购买有增加同时有赛纳普斯/奥克莫吸减少（含先记减少后记增加两种顺序）→ 只结算 +1，减少不抵消；上缴有增加 + 减少 → 只 +1；越权有增加 + 减少 → 只 +1。
  - 减少去重：同一赛纳普斯 ID 多次成交 → 只 −10 一次；同一奥克莫吸 ID 多次成交 → 只 −1 一次；不同 ID 分别计；赛纳普斯 + 奥克莫吸 → −11。
  - 成瘾 12 时赛纳普斯 + 奥克莫吸同场（无增加）→ **1**（不是 0，不回白）；成瘾 1 时奥克莫吸 → 0 回白并置 `thanksPending`。
  - 下一次来访重新计：来访结束清空 `visit` 后新建 `VisitSnapshot`，同 ID 减少可再次记录/结算一次。
  - 白线：增加与减少均不记；无 `visit` 时减少不记；空 ID / amount≤0 拒绝。
  - 每日 tick 去重：同一天重复调用只涨一次；白线/pre/冻结日/封顶日也写回水位；日期回拨不涨；跨日恢复涨；跳日只执行一次不补算；`day < 1` 无效；旧默认 0 可处理 D1。
- 编译与运行命令（确认后执行）：
  - `dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true --nologo`（需 0 警告 0 错误；不部署）
  - `dotnet build tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --nologo`
  - `dotnet run --project tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --no-build --nologo`
- 新增批次输出目录 `tests/reports/m1-a-rev2/`（保留旧 `m1-a/` 作为旧规则历史证据）：`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`。
- 同步更新 `CHANGELOG.md`、`tests/reports/m1-a/report.md` 顶部后注（标注旧规则）；规格/变量/计划已在本轮先行更新；**未验收前不把 M1 整体标为完成**。

## 四、预计修改文件（确认后）

| 文件 | 改动 |
|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 新增 3 个字段 + 注释 |
| `src/PlotExpansion/Core/LunRules.cs` | tick 水位；治疗药 ID 查表 + 按 ID 去重；结算增加优先 |
| `tests/PlotExpansion.Tests/Program.cs` | 更新减量用例 + 新增上述断言 |
| `tests/reports/m1-a-rev2/*` | 新的编译/测试原始输出与批次报告 |
| `tests/reports/m1-a/report.md` | 顶部历史后注 |
| `CHANGELOG.md` | 修订条目 |

**不改**：`Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、`local.props`；不部署、不启动游戏、不接触任何正式存档；不进入 M1-B。

## 五、需要确认的点

1. 数据字段名/默认值：`LastExposureTickDay=0`、`PendingAddictionReduction=0`、`VisitSnapshot.ReductionItemIds=[]`。
2. 移除旧 `AddAddictionReduction(state, amount)`，改用 `TryAddAddictionReduction(state, itemId, amount)`，并新增 `GetAddictionReductionAmount(itemId)`（赛纳普斯 10 / 奥克莫吸 1）。
3. 越权成瘾品 +1 也算“有效正向增加成交”，会触发增加优先、让本次治疗药减少不参与结算（保留现有越权 +1 规则）。
4. 奥克莫吸按**字面物品 ID**去重：`liquid_nomore` 与 `item_pink_alt_injector` 是两个不同 ID，若同场都成交各计 −1 一次；若视为同一物品只计一次请告知。
5. 跳日只执行一次每日 tick、不补算中间日；tick 水位在当天任何未涨情形（白线/pre/冻结日/已 30）也推进。
6. 上述通过后按本方案修改代码、重编译并跑全部离线测试；**M1-A 重新验收前不进入 M1-B**。
