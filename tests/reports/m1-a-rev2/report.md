# M1-A rev2 批次报告：成瘾规则、奥克莫吸注射器纯度与每日 tick 去重

> 日期：2026-12-24　｜　阶段：M1-A rev2　｜　状态：**已按批准方案实施，编译与离线测试全部通过；待代码审查与创作者验收**（未进入 M1-B）
> 批准依据：创作者 2026-12-24 批准 `cd64ac4` 中的 `docs/plans/m1-addiction-tick-revision-plan.md`
> 纪律：未改动 `Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、`local.props`；未部署 DLL、未启动游戏、未接触任何存档；未制作顾客、对话、日程或剧情，不进入 M1-B。
> 历史记录：`tests/reports/m1-a/` 保留为旧规则（奥克莫吸 −2、减少可重复累计、tick 无持久化去重）的历史证据，未修改其原始输出。
> 行数口径：`wc -l`（UTF-8、LF、含空行与注释；文件末尾单个换行不额外计一行）。

## 1. 修改文件清单

| 文件 | 变更 | 当前行数 | 内容 |
|---|---|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 修改 | 216 | 新增 `LunState.LastExposureTickDay`（int，默认 0）、`LunState.PendingAddictionReduction`（int，默认 0）、`VisitSnapshot.ReductionItemIds`（`List<string>`，默认空列表）；收紧 `PendingAddictionDelta` 注释为仅正向增加 |
| `src/PlotExpansion/Core/LunRules.cs` | 修改 | 635 | 真正实现每日 tick 水位去重；新增治疗药常量与 `GetAddictionReductionAmount(itemId, purityPercent)`；以 `TryAddAddictionReduction(state, itemId, purityPercent)` 取代旧 `AddAddictionReduction(state, amount)`；`CommitPendingAddiction` 实现三源任一有效增加即本次所有减少不生效、不抵消、不结转 |
| `tests/PlotExpansion.Tests/Program.cs` | 修改 | 1067 | 更新为新 API，新增每日 tick 去重、三源增加上限、赛纳普斯/合规奥克莫吸注射器纯度边界、按物品 ID 去重、增加优先与不结转、来访重置、新字段默认值等断言；共 10 组 401 条断言 |

**非 C# 配套改动：**

- 新增 `tests/reports/m1-a-rev2/build-mod.txt`、`build-tests.txt`、`test-output.txt`、`report.md`（本文件）。
- `tests/reports/m1-a/report.md`：顶部后注标明旧规则历史记录，并指向本报告。
- `docs/plans/m1-addiction-tick-revision-plan.md`：状态改为已批准并实施待验收；确认点记录为已全部批准。
- `docs/plans/m1-implementation-plan.md`：M1-A 状态更新为 rev2 已实施、离线测试通过、待验收。
- `README.md`：入口标签更新为已批准、M1-A rev2 已实施待验收。
- `CHANGELOG.md`：新增 `[0.1.0 · M1-A · rev2]` 条目。

**未改动**：`Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、`.gitignore`、所有规格/设计/数值文档、`tests/test-log.md`。

## 2. 关键代码实现及解释

### 2.1 每日越界 tick 防重复（`LunRules.ApplyDailyExposureTick`）

- 入口校验：`state == null` 抛 `ArgumentNullException`；`day < 1` 或 `day <= state.LastExposureTickDay` 直接返回 `false`，不改任何状态。
- 当 `day > state.LastExposureTickDay`：**先无条件写入 `state.LastExposureTickDay = day`**，表示该游戏日已处理。
- 随后按原条件判断是否实际增加越界：仅 `line == "grey"`、`phase == "post"`、`day > FrozenUntilDay`、`dailyExposureRate > 0` 时 `AddExposure(exposure, rate)`；白线、`pre`、冻结日、已达 30 均不涨但水位已推进。
- 同一天重复调用或日期回拨返回 `false` 且不改状态；跨多日（如 5 → 8）只在 8 这一次执行一次，不补算中间日；旧档缺失字段默认 0，D1 可正常处理。
- 返回值语义保持为“是否实际改变了 exposure”。

### 2.2 成瘾减少：物品 ID、纯度门槛与同一来访去重

- 新增常量：
  - `SanapusItemId = "item_black_injector"`，`SanapusAddictionReduction = 10`
  - `OkomoxiInjectorItemId = "item_pink_alt_injector"`，`OkomoxiAddictionReduction = 1`，`OkomoxiMinPurityPercent = 45.0`
  - 不把 `liquid_nomore` 定义为减量物品；查表返回 0。
- `GetAddictionReductionAmount(string itemId, double purityPercent)`：
  - 赛纳普斯 → 10（忽略纯度参数，传 0 / NaN 仍为 10）；
  - `item_pink_alt_injector` → 仅当 `purityPercent >= 45.0` 且非 NaN 时返回 1，否则 0；
  - `liquid_nomore`、空/空白、未知 ID → 0。
- `TryAddAddictionReduction(LunState state, string itemId, double purityPercent)`：
  - `state == null` 抛异常；非灰线、`itemId` 空白、`Visit == null` → `false`；
  - 先查表，`amount <= 0` → `false`，**不写入去重列表**（低纯度注射器、`liquid_nomore` 不占名额）；
  - `Visit.ReductionItemIds` 为空时初始化新列表；用 `StringComparison.Ordinal` 线性查重，已包含该 ID → `false`（同一来访同一物品 ID 最多计一次）；
  - 首次记录：加入列表、`PendingAddictionReduction += amount`、返回 `true`；
  - 不修改 `PendingAddictionDelta`；即使本次已有正向增加也允许记录减少，以保证成交顺序无关，由结算统一裁决；
  - 去重列表属于 `VisitSnapshot`，调用方来访结束把 `Visit` 置空即自然重置，下一次来访可重新计。
- 移除旧 `AddAddictionReduction(LunState, int)`。

### 2.3 成瘾增加三源与“增加优先于减少”结算

- `TryAccrueAddiction` 行为保持：仅灰线且有 `Visit`；购买 / 上缴 / 越权各有一个独立 bool 标记，每个来源每次来访最多成功一次（+1），重复调用返回 `false`；三源合计最多 +3；不按物品数量或物品 ID 累加。
- `CommitPendingAddiction`：
  1. 取出 `gain = PendingAddictionDelta`、`reduction = PendingAddictionReduction` 并立即清零两个 pending；异常负值防御性夹为 0。
  2. `hasIncrease = gain > 0 || (visit != null && (visit.PurchaseAddiction || visit.ContrabandAddiction || visit.OverturnAddiction))`。
  3. 灰线：`delta = hasIncrease ? gain : -reduction`；`next = clamp(addiction + delta, 0, 12)`；`next <= 0` → `addiction=0, line=white, thanksPending=true`，否则写入 `next`。
  4. 白线：`addiction=0`，不改 `line` / `thanksPending`。
  5. 未定线：只清两个 pending，不改 `addiction` / `line`。
  6. 不在此函数清空 `Visit`（由调用方在来访结束时置空）；本次未参与结算的减少已随 pending 清零，不结转下一次来访。
- 覆盖：购买/上缴/越权任一来源有效增加即只结算增加；`gain > 0` 与“仅 visit 标记为真”两种分支都会触发优先；含先减后增顺序。

## 3. 编译原始输出

命令：`dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true --nologo`（不部署；游戏未运行）

```text
  正在确定要还原的项目…
  所有项目均是最新的，无法还原。
  PlotExpansion -> src/PlotExpansion/bin/Release/netstandard2.1/PlotExpansion.dll

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:01.69
```

- 退出码：0；**0 警告 0 错误**。
- 产物：`src/PlotExpansion/bin/Release/netstandard2.1/PlotExpansion.dll`，**23,040 字节**，SHA256 `5f690115a931380907d017954139b127bc8f84780a8686e1d173b648df8a8144`。
- **未部署**：游戏 `Mods/PlotExpansion/PlotExpansion.dll` 仍为 M0 版 7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`。

命令：`dotnet build tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --nologo`

```text
  正在确定要还原的项目…
  所有项目均是最新的，无法还原。
  PlotExpansion.Tests -> tests/PlotExpansion.Tests/bin/Release/net10.0/PlotExpansion.Tests.dll

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:01.63
```

- 退出码：0；**0 警告 0 错误**。
- 原始日志（已去除本机绝对路径）：`tests/reports/m1-a-rev2/build-mod.txt`、`build-tests.txt`。

## 4. 测试原始输出与断言总数

命令：`dotnet run -c Release --no-build --nologo`（工作目录 `tests/PlotExpansion.Tests`，不依赖游戏、不读写存档）

- **退出码：0**
- **PASS 401 / FAIL 0**；原始输出 430 行，完整保存在 `tests/reports/m1-a-rev2/test-output.txt`。
- 输出结尾：

```text
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
总计：PASS 401 / FAIL 0
结果：全部通过（退出码 0）
```

## 5. 新增/更新测试覆盖的具体场景

1. **每日 tick 防重复（`lastExposureTickDay`）**
   - 同一游戏日重复调用只涨一次（day=1 首次 +2，再次 day=1 拒绝，exposure 不变）；
   - 白线 / `phase=pre` / 冻结日 / 已达 30 / 初始 30 均不涨但仍推进水位；
   - 冻结日水位推进、同日重复拒绝、日期回拨拒绝、解冻日恢复涨；
   - 日期回拨不改状态（day=5 → day=4 拒绝，day=6 恢复）；
   - 跳日只执行一次不补算（day=5 → day=8 只加一次，exposure=9、水位=8）；
   - `day=0` / `day=-1` 无效且不改状态；旧档默认 0 可处理 D1；已持久化水位 19 时 day=19 拒绝、day=20 涨；
   - 周五时序：周五 tick 后 V=20、水位 19，同日重复 tick 拒绝，E=30 触发；对照 V=18 不触发。

2. **成瘾增加三源与上限**
   - 购买环节 5 次调用（模拟多种/多件/多 ID）仅 1 次成功、pending=+1；第 2 次拒绝；
   - 上缴环节重复/多件只 +1；越权来源整笔只 +1；
   - 两两组合购买+上缴、购买+越权、上缴+越权均 +2；
   - 三源全触发合计 +3；11+3 封顶 12；
   - 白线、无 `Visit`、非法来源枚举均拒绝且不改状态。

3. **成瘾减少：查表、纯度边界、ID 去重**
   - 赛纳普斯 purity=0 / 100 / NaN 均返回 10；
   - `item_pink_alt_injector` purity=0 / -1 / 44.9 / 44.999 / NaN → 0；45.0 / 59.999 / 60 / 80 / 90 / 99 / 100 → 1；
   - `liquid_nomore`（0 / 45 / 100）、未知 ID、null/空/空白 ID 均返回 0 且不写入列表；
   - 白线、无 `Visit` 拒绝；低纯度注射器（44.9）拒绝且**不占去重名额**，随后 45.0 可记录 −1；
   - 多支合规注射器（45 / 60 / 99）仅 1 次成功、pendingReduction=1；同 ID 再次成交拒绝；
   - 赛纳普斯同 ID 两次仅 −10 一次；赛纳普斯 + 合规注射器 = −11，列表两项；
   - 已有正向增加时仍允许记录减少（pendingDelta=1、pendingReduction=11，顺序无关）；
   - 来访结束清空 `Visit` 后，新 `Visit` 列表为空、同一赛纳普斯与合规注射器 ID 可重新记录并结算。

4. **结算：增加优先于全部三源**
   - 无任何增加时，成瘾 12 + 赛纳普斯 + 合规注射器 → 12−10−1=**1**（仍灰线、不是 0、thanks 仍 false、两个 pending 清空、`Visit` 不由 Commit 清空）；
   - 成瘾 1 + 合规注射器 → 0 回白 + thanksPending=true；成瘾 1 + 低纯度注射器 → 仍 1 灰线、无 thanks；成瘾 2 + 赛纳普斯 → 0 回白；成瘾 3 + −11 夹取下限 0；
   - 购买 + 赛纳普斯/注射器 → 只 +1（8→9）；先记减少后记购买同样 → 9；
   - 上缴 + 赛纳普斯 → 只 +1（8→9）；**越权 + 赛纳普斯 + 合规注射器 → 只 +1（8→9）**；
   - 购买+上缴 + 减少 → +2（8→10）；购买+越权 + 减少 → +2；上缴+越权 + 减少 → +2；
   - 三源全触发 + 全部减少 → +3（8→11）；成瘾 11 + 三源 + 减少 → 12 封顶；成瘾 12 + 越权 + 赛纳普斯 → 12 不降；
   - 越级 0 不产生越权来源、不触发优先，仅赛纳普斯时 8−10 → 0 回白；
   - `gain > 0` 与仅 `Visit` 标志为真两种 `hasIncrease` 分支均触发优先；
   - 不结转：来访 1 购买优先 → 9、pendingReduction=0；来访 2 无记录再次 Commit 仍 9；新来访同 ID 重新记录并在无增加时 9−10 → 0 回白；
   - 白线结算（含 pendingDelta/Reduction 与 Visit 标志）→ 均清零、addiction 0、line white、thanks 不变；未定线只清 pending、不改 addiction/line。

5. **数据模型默认值**
   - 新增 `lastExposureTickDay=0`、`pendingAddictionReduction=0`（24 项默认摘要）；`VisitSnapshot.ReductionItemIds` 默认非 null 空列表；不同 `VisitSnapshot` 不共享列表。

## 6. 尚未验证的事项与已知风险

- **未做游戏内验证**（本批按范围不部署、不启动游戏、不接触存档）：F9 面板、`mod-scan`、日切钩子实际触发时机与次数、真实成交 `GameItem` 的 `ChemicalProductHelper.GetPurity(item)` 取值均在 M1-C / M4 实机验证。
- **M1-B 未开始**：`LunStateCodec` 尚未纳入 `LastExposureTickDay`（≥0）、`PendingAddictionReduction`（≥0）、`VisitSnapshot.ReductionItemIds`（非 null、元素非空）的 JSON 编解码与校验；损坏存档保护、会话防串档仍未实现。
- **调用方契约（M2/M4 接入时必须遵守）**：
  - 每日 tick 每个日切点调用一次即可；水位去重已保证同日最多一次，但若首日传入过小 day（如 0）不会推进，需调用方传真实 `dayCounter`（≥1）。
  - 只有实际成交的成瘾增加/减少物品才可调用对应函数；越级 0（本职）不得记录 `Overreach` 来源，否则会错误触发增加优先。
  - 来访结束时必须把 `Visit` 置空（`Visit = null` 或新来访重建 `VisitSnapshot`）；若忘记清空，上一来访的 `PurchaseAddiction/ContrabandAddiction/OverturnAddiction` 与 `ReductionItemIds` 会残留并影响下一次结算（`CommitPendingAddiction` 按设计不主动清空 `Visit`）。
  - `ChemicalProductHelper.GetPurity(item)` 缺失标签返回 0，按不达标处理；实机成交实例的真实纯度值待 M4 核对。
- **离线测试局限**：401 条断言全部为纯规则层测试，未覆盖 JSON 往返、坏档、会话隔离和真实游戏事件流；这些属于 M1-B/M1-C/后续里程碑。
- **M1 整体尚未完成、尚未验收**；未将项目阶段标记为 M1 完成。
