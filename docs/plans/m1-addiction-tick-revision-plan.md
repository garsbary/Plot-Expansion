# M1 最小代码改动方案：成瘾规则、奥克莫吸注射器纯度与每日越界 tick 修订

> **2026-12-25 D-61 历史注记**：创作者已确认成瘾度每个自然周累计增加上限为 **+2**（购买/上缴/越权三源仍独立各 +1，单源 +1、两源 +2、三源全有效仍只 +2；原「三源合计最多 +3」撤回）。**本文为当时（2026-12-24）实施计划/记录，正文中的 +3、旧 `item_*` 写法等仅代表当时实现基线 `0b6ad2c`；现行规则以规格 §5.1、`decisions.md` D-61 与 `variables.md` 为准。本次未修改代码或测试程序，D-61 尚未实现。**

> 编写日期：2026-12-24（晚更新：奥克莫吸物品 ID 与纯度门槛；增加优先适用范围）　｜　状态：**方案已获创作者批准（2026-12-24，commit `cd64ac4`）；M1-A rev2 已实施并完成编译与离线测试（PASS 401 / FAIL 0），待代码审查与创作者验收；未进入 M1-B**
> 依据：规格 [`len-v0.1-implementation-spec.md`](../specs/len-v0.1-implementation-spec.md) §4.1/§5.1「成瘾结算规则」、F-16/F-17/F-29、U-14/U-20/U-21/U-22、Q-12、T-13；决定记录 `decisions.md` D-51–D-55；变量说明 `docs/systems/variables.md` §1.3/§1.4。
> 范围：只修订 M1-A 数据模型、纯函数规则与离线单元测试；**不进入 M1-B，不改 `Main.cs` / `DebugPanel.cs` / 工程文件 / `manifest.xml`，不部署、不启动游戏、不接触存档。**

## 一、数据结构（`src/PlotExpansion/Core/LunState.cs`）

| 位置 | 新增/修改 | 类型 | 默认 | 说明 |
|---|---|---|---|---|
| `LunState` | 新增 `LastExposureTickDay` | `int` | `0` | 每日越界 tick 持久化去重水位：已执行每日越界处理的最高游戏日；`0` = 尚未处理（D1 起可处理） |
| `LunState` | 新增 `PendingAddictionReduction` | `int` | `0` | 本次对话累计、待对话结束结算的成瘾减少总量（正数表示减多少；赛纳普斯 10、合规 `item_pink_alt_injector` 1） |
| `LunState.PendingAddictionDelta` | 语义收紧 | `int` | `0` | 只表示待结算的**正向**成瘾增加（仍 ≥0），不再与减少相减 |
| `VisitSnapshot` | 新增 `ReductionItemIds` | `List<string>` | `new List<string>()` | 本次来访已计入成瘾减少的物品 ID（按字符串 Ordinal 去重）；只记录实际可售且已判定合格的物品 ID（如 `item_pink_alt_injector`），不记录液体成分 ID；随 `visit` 清空，不跨来访 |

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

### 2. 成瘾减少：只认可售卖注射器、纯度门槛与按物品 ID 去重

**已核实的物品/纯度事实**（反编译 `Assembly-CSharp.dll`，详见 §六）：

- `liquid_nomore` 是瓶内液体/活性成分 ID（`ChemFinisherRecipe` 的 `activeIngredientId = "nomore"`），**不是可交易物品 ID**，不能直接售卖，因此不触发成瘾减少，也不写入去重列表。
- 唯一可交易的奥克莫吸物品是 **`item_pink_alt_injector`**（奥克莫吸注射器；`MedsItemDirectory.Injector` 生成；目录注册键 `pink_alt_injector`）。
- 注射器实际纯度由原版 `ChemicalProductHelper.GetPurity(GameItem)` 读取 `CHEMICAL_PRODUCT_PURITY_TAG`（double，0–100；`GradeProduct` 按活性成分量 / 总液量 × 100 写入；缺失标签返回 0）。原版等级条件：`lab_pure`(≥99)=6、`pharma_grade`(≥90)=5、`near_pharma`(≥80)=4、`street_standard`(≥60)=3、`cut_product`(≥45，掺兑级)=2、`junk_grade`(≥30)=1、`starch_grade`(<30)=0。
- **达标门槛**：实际纯度 **≥45.0**（grade ≥2，`cut_product` 掺兑级及以上）。

**规则层设计**：

- 新增常量：
  - `SanapusItemId = "item_black_injector"`；`SanapusAddictionReduction = 10`
  - `OkomoxiInjectorItemId = "item_pink_alt_injector"`；`OkomoxiAddictionReduction = 1`；`OkomoxiMinPurityPercent = 45.0`
  - **不把 `liquid_nomore` 定义为减量物品 ID**（查表返回 0）。
- 新增 `GetAddictionReductionAmount(string itemId, double purityPercent)`：
  - `item_black_injector` → 10（不要求纯度参数，传任意值均 10）。
  - `item_pink_alt_injector` → `purityPercent >= 45.0` 时返回 1，否则返回 0（`NaN` 视为不达标）。
  - 其余（含 `liquid_nomore`、未知 ID）→ 0。
- 新增 `TryAddAddictionReduction(LunState state, string itemId, double purityPercent)`，**移除旧 `AddAddictionReduction(LunState, int)`**（旧签名无 ID/纯度，无法满足按 ID 去重与门槛；仓库中仅测试调用）。
  - `state == null` 抛异常；`line != grey`、`itemId` 为空/空白、`state.Visit == null` → 返回 `false`（白线不收、不记；无当前来访不记）。
  - 先算 `amount = GetAddictionReductionAmount(itemId, purityPercent)`；`amount <= 0` → 返回 `false`（**不计入去重列表**，例如未达 45% 的注射器不占名额；`liquid_nomore` 永远 0）。
  - 若 `visit.ReductionItemIds == null` 初始化为空列表；用 `StringComparer.Ordinal` 判断：已包含该 `itemId` → 返回 `false`（同一来访同 ID 多次成交只计一次）。
  - 未包含 → 加入列表、`state.PendingAddictionReduction += amount`、返回 `true`。
  - **同一次来访中符合纯度条件的 `item_pink_alt_injector` 无论成交多少件，只计一次 −1**（同一 ID 去重）；赛纳普斯与 `item_pink_alt_injector` 是不同 ID，可分别计（−10 / −1）。
  - **不跨来访**：去重列表属于 `VisitSnapshot`，来访结束 `visit=null` 后自然清空；下一次来访新建快照可重新计同 ID。
  - 即使本次已有正向增加成交，也允许把减少记入 `PendingAddictionReduction`（保证成交顺序无关）；是否抵消由结算统一裁决。
- 游戏侧调用约定（M4 成交结算接入时使用，不在 M1 代码内调用游戏 API）：
  - 只对实际成交的 `GameItem` 调用；若 `item.identifier == "item_pink_alt_injector"`，取 `double purity = ChemicalProductHelper.GetPurity(item);` 后调用 `TryAddAddictionReduction(state, "item_pink_alt_injector", purity)`；
  - 赛纳普斯 `"item_black_injector"` 可直接调用（纯度参数忽略）；
  - 不按瓶内 `liquid_nomore` 调用；不把未实际成交/只是摆上柜台的物品算作减量；
  - `GetPurity` 对缺少标签的物品返回 0，按门槛自然判为不合格；M4 实机验收时再核对真实成交实例上的 `GetPurity(item)` 值。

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
   - 说明：购买、上缴、越权任一有效成瘾增加成交都算有效增加（越权也是当面成交的成瘾品，按现有 +1 规则保留）。**2026-12-24 创作者确认：增加优先适用于全部三源（购买 +1 / 上缴 +1 / 越权 +1，各自独立、合计最多 +3）；任一来源产生有效增加，本次所有成瘾减少物品均不生效，不抵消、不结转；下一次来访重新判断并清空临时记录。** 叙事依据：玩家一边给伦警官解毒药、一边又给他毒品并要求他越权办事，等于一边帮助他戒断、一边利用他的依赖，两种行为不能同时获得收益。
3. 灰线：
   - 有增加：`delta = +gain`；`reduction` 忽略（不抵消、不结转）。
   - 无增加：`delta = -reduction`。
   - `next = clamp(addiction + delta, 0, 12)`；`next <= 0` → `addiction=0`、`line=white`、`thanksPending=true`；否则 `addiction=next`。
4. 白线：`addiction=0`（不变），不改 `line` / `thanksPending`。
5. 未定线（`line` 为空，含 `phase=pre`）：只清两个 pending，不改 `addiction` / `line`。
6. 不在此函数清 `visit` 或 `visit.ReductionItemIds`：由来访结束统一把 `visit` 置空（M2 接入）；但 `pending` 字段已清零，未参与结算的减少不结转。

**关键边界**：成瘾 12，本次只有赛纳普斯 + 合规 `item_pink_alt_injector`（无增加）→ 12−10−1=**1**（仍灰线，不是 0）；成瘾 12，同场有购买成瘾增加 +1 与赛纳普斯 −10 → 增加优先 → 12+1 夹到 12，减少不抵消；成瘾 1，合规 `item_pink_alt_injector` −1 → 0 回白并置感谢。

## 三、离线测试（`tests/PlotExpansion.Tests/Program.cs`）

- 更新既有减量用例到新 API（带 `itemId` + 纯度参数），新增至少以下断言/场景：
  - 购买环节：1 种成瘾增加物品 → +1；多个不同 ID → 仍 +1；同 ID 多次成交 → 仍 +1；重复调用来源被拒。
  - 上缴环节：多个不同 ID/多件 → 仍 +1；与购买独立。
  - 同一次来访购买 + 上缴都触发 → 合计 +2；只有购买 → +1；只有上缴 → +1；再触发越权 → 合计最多 +3。
  - 增加优先（2026-12-24 创作者确认适用于全部三源）：购买有增加同时有赛纳普斯/合规注射器减少（含先记减少后记增加两种顺序）→ 只结算 +1，减少不生效；上缴有增加 + 减少 → 只 +1；越权有增加 + 减少 → 只 +1；购买+上缴+越权三源都触发且同场有治疗药 → 只结算 +3，治疗全部不生效；仅越权 +1 + 赛纳普斯 −10 → 只 +1；无任何增加时治疗药正常结算；下一次来访清空 `visit`/pending 后，同 ID 减少可重新记录并在无增加时结算，上次未生效的减少不结转。
  - 减少去重：同一赛纳普斯 ID 多次成交 → 只 −10 一次；同一 `item_pink_alt_injector` ID 多次成交（多支合规）→ 只 −1 一次；不同 ID 分别计；赛纳普斯 + 合规注射器 → −11。
  - 奥克莫吸纯度门槛：`item_pink_alt_injector` purity `0` / `44.9` / `44.999` → 不记（false）；`45.0` / `59.999` / `60` / `80` / `90` / `99` → 记 −1；`liquid_nomore` 即使传 ≥45 也返回 false；缺失标签按 `0`（可由测试直接以 0 表示）不记；低纯度不合格的注射器不占用去重名额。
  - 赛纳普斯不受纯度参数影响：purity 传 0 仍 −10。
  - 成瘾 12 时赛纳普斯 + 合规 `item_pink_alt_injector` 同场（无增加）→ **1**（不是 0，不回白）；成瘾 1 时合规注射器 → 0 回白并置 `thanksPending`；成瘾 1 时低纯度注射器 → 仍 1、不回白。
  - 下一次来访重新计：来访结束清空 `visit` 后新建 `VisitSnapshot`，同 ID 减少可再次记录/结算一次。
  - 白线：增加与减少均不记；无 `visit` 时减少不记；空 ID / 低纯度拒绝。
  - 每日 tick 去重：同一天重复调用只涨一次；白线/pre/冻结日/封顶日也写回水位；日期回拨不涨；跨日恢复涨；跳日只执行一次不补算；`day < 1` 无效；旧默认 0 可处理 D1。
  - 三源上限与优先级补充：购买/上缴/越权各 +1、两两组合 +2、三源 +3；同源重复/多物品/多 ID 不累加；越权仅 +1 且同场有减少 → 只 +1；越级 0 不产生增加、不触发优先级；三源任一增加与减少同场（含先减后增）→ 减少全部不生效；下一次来访重置后可重新结算减少。
- 编译与运行命令（确认后执行）：
  - `dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true --nologo`（需 0 警告 0 错误；不部署）
  - `dotnet build tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --nologo`
  - `dotnet run --project tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --no-build --nologo`
- 新增批次输出目录 `tests/reports/m1-a-rev2/`（保留旧 `m1-a/` 作为旧规则历史证据）：`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`。
- 同步更新 `CHANGELOG.md`、`tests/reports/m1-a/report.md` 顶部后注（标注旧规则）；规格/变量/决定/计划已先行更新；**未验收前不把 M1 整体标为完成**。

## 四、预计修改文件（确认后）

| 文件 | 改动 |
|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 新增 3 个字段 + 注释 |
| `src/PlotExpansion/Core/LunRules.cs` | tick 水位；治疗药常量/查表（含纯度门槛与 `liquid_nomore` 排除）+ 按 ID 去重；结算增加优先 |
| `tests/PlotExpansion.Tests/Program.cs` | 更新减量用例 + 新增上述断言 |
| `tests/reports/m1-a-rev2/*` | 新的编译/测试原始输出与批次报告 |
| `tests/reports/m1-a/report.md` | 顶部历史后注 |
| `CHANGELOG.md` | 修订条目 |

**不改**：`Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、`local.props`；不部署、不启动游戏、不接触任何正式存档；不进入 M1-B。

## 五、确认点与批准记录（2026-12-24 已全部批准）

1. 数据字段名/默认值：`LastExposureTickDay=0`、`PendingAddictionReduction=0`、`VisitSnapshot.ReductionItemIds=[]`。
2. 移除旧 `AddAddictionReduction(state, amount)`，改用 `TryAddAddictionReduction(state, itemId, purityPercent)`；新增 `GetAddictionReductionAmount(itemId, purityPercent)`：仅 `item_black_injector`→10（忽略纯度）、`item_pink_alt_injector` 且纯度 ≥45.0→1；`liquid_nomore` 与其余 ID→0。
3. 奥克莫吸纯度门槛定为 **45.0**：与游戏 `GradeProduct` 的 `cut_product` 下限（常量 45）及 `GetGradeNumber("cut_product")=2` 一致；`junk_grade` / `starch_grade` 不计；`GetPurity` 缺失返回 0 按不达标。是否同意直接以 `purityPercent >= 45.0` 作为核心规则（游戏侧用 `ChemicalProductHelper.GetPurity(item)` 取值；必要时可交叉用 `GetGradeNumber(GetCurrentChemicalConditionId(item)) >= 2` 核对）。
4. **已确认（2026-12-24 创作者）**：越权成瘾品 +1 算“有效正向增加成交”，成瘾增加优先适用于购买、上缴、越权全部三源；任一来源产生有效增加，本次所有成瘾减少均不生效、不抵消、不结转；下一次来访重新判断并清空临时状态。叙事依据：一边给解毒药一边给毒品要求越权 = 助戒断又利用依赖，不能同时获益。以上第 1、2、3、5、6 项已随 2026-12-24 批准的 M1-A 最小代码改动方案（`cd64ac4`）一并确认。
5. 跳日只执行一次每日 tick、不补算中间日；tick 水位在当天任何未涨情形（白线/pre/冻结日/已 30）也推进。
6. 本方案已在 M1-A rev2 实施（见 `tests/reports/m1-a-rev2/report.md`）；**M1-A 重新验收前不进入 M1-B**。

## 六、游戏数据核实记录（2026-12-24，反编译 `Assembly-CSharp.dll`）

| 项 | 核实结果 | 依据（方法/字段） |
|---|---|---|
| `liquid_nomore` 性质 | 瓶内液体/活性成分 ID（`nomore`），不能独立售卖，不是物品 ID | `ChemFinisherRecipe.activeIngredientId`；`SetCompositionByPurity(..., "nomore")`；`ChemicalHelper` 液体内容 |
| 可售奥克莫吸注射器 | `item_pink_alt_injector`（目录注册键 `pink_alt_injector`，本地化键 `item_pink_alt_injector_name/desc`） | `MedsItemDirectory.InitDirectory`：`Add("pink_alt_injector", ...)` → `Injector(11, "item_pink_alt_injector_name", "pink_injector_alt")` |
| 注射器生成 | `SetNomoreInjectorPurity(45, 60)` → `SetCompositionByPurity(item, 45, 60, 4000, "nomore")` → `GradeProduct(item)`；随后 `InitChemicalProduct(item, "nomore")` | `MedsItemDirectory.SetNomoreInjectorPurity`、`Injector`；常量 `NOMORE_PROTOTYPE_MIN_PURITY=45`、`MAX=60` |
| 实际纯度字段 | `GameItem` 标签 `CHEMICAL_PRODUCT_PURITY_TAG`（double，0–100） | `ChemicalProductHelper.GradeProduct`：`purityRatio = 活性成分量 / 总液量 × 100`，`SetDouble(purityRatio)`；`<>c__DisplayClass24_0.<GradeProduct>b__0` |
| 读取方法 | `ChemicalProductHelper.GetPurity(GameItem)` 返回 double；无标签返回 0（公开 static） | `ChemicalProductHelper.GetPurity` IL；方法公开性已验证 |
| 等级与阈值 | `lab_pure`(≥99)=6、`pharma_grade`(≥90)=5、`near_pharma`(≥80)=4、`street_standard`(≥60)=3、`cut_product`(≥45)=2、`junk_grade`(≥30)=1、`starch_grade`(<30)=0；标签中文：实验室纯级 / 药用级 / 近药用级 / 街头标准 / 掺兑级 / 垃圾级 / 淀粉级 | `ChemicalProductHelper.GradeProduct` 阈值；`GetGradeNumber` 字符串映射；元数据常量 `*_GRADE` 与 `CONDITION_*`；`loc_zh.json` `Mechanic.mech_condition_*` |
| 等级条件读取 | `CATEGORY_CHEMICAL_PURITY` ItemFeature 的 condition `identifier`；`GetCurrentChemicalConditionId(GameItem)` + `GetGradeNumber(string)` 可得 0–6/-1 | `ChemicalProductHelper.GetChemicalFeature` / `GetCurrentChemicalConditionId`；`ItemFeature.GetCurrentItemCondition` |
| 反应/混合后纯度 | 原版以实际液体成分计算；本次只在成交时读取实际 `GameItem` 的 `GetPurity`，不猜任何显示文本 | 同上；`ChemicalFeedbackHelper.GetPurityGradeDifference` 也使用 `CATEGORY_CHEMICAL_PURITY` current/real 条件 |
