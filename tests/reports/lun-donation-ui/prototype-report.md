# 独立原型与离线测试报告（编码 B）

> 分支 `spike/lun-donation-ui`。上游调查见 `native-donation-ui-investigation.md`。**离线原型/离线测试结果不等于原版实机通过**；Unity 渲染与实机交互全部未运行、未验证。
> 本版按创作者 2027-01-03 正式 UI 裁决（任务单第七、八、九、十节）修订，替代上一轮原型与报告中与之冲突的内容。

## 一、本轮产出

| 文件 | 作用 |
|---|---|
| `tests/spikes/lun-donation-ui/LunDonation.Core/DonationSheetModels.cs` | 模式、行状态、快照（展示合计与后台口径分离）、提交请求/结果、反馈事件、已确认默认文案（可注入）、评价回调接口、堆叠价值安全乘法 |
| `tests/spikes/lun-donation-ui/LunDonation.Core/DonationSheetSession.cs` | 刷新（签名比较 + 内容变化推进 epoch）、合计/门槛、**点击可交互与真实提交资格分离**、不足反馈（`LEN-OVER-SHORT`）、确认/取消/隐藏/失效状态机（提交中拒绝并延后意图）、双令牌防迟到回调 |
| `tests/spikes/lun-donation-ui/LunDonation.Tests/Program.cs` + `.csproj` | 离线自动化测试（net10.0，无第三方包，43 项 / 302 断言） |
| `tests/spikes/lun-donation-ui/LunDonation.UnityAdapter/NativeDonationTabletView.cs` + `.csproj` | 复用原版 `NegotiationTabletFrame` prefab 与 `TabletUI` 的 Unity 适配**编译校验**原型（含会话拒绝时不隐藏/不销毁、隔离不表现成功、反馈事件） |
| `tests/spikes/lun-donation-ui/README.md` | 运行方式与边界 |

未修改 `src/PlotExpansion/`、共享测试工程、总控文档、剧情文档；未新增正式存档字段；未部署任何 DLL。

## 二、按裁决修订的内容（相对上一轮）

1. **不接受商品灰显**：`Ineligible` 行保留并灰显（`Rejected=true`、`Note="不接受"`），不计入合计；`Unreadable` 同样灰显并禁用点击。`VisibleRows()` 始终返回全部行（移除旧 `ShowIneligibleRows/ShowRetainedRows` 过滤开关，因裁决要求两模式均保留相关柜台商品行）。
2. **灰线私留不再公开**：移除旧 `RetainedLabel`、`ShowRetainedValue` 公开开关；`Retained` 行对外与普通收取行一致（`Collected=true`、灰显=false、`Note=""`）；新增派生展示属性 `DonationSnapshot.DisplayTotalValue`（Handoff = `PublicValue + RetainedValue`，Overpay = `PublicValue`），**后台 `PublicValue/RetainedValue` 含义不变**（`PublicValue` 仍只计交公/③ 或越级门槛，`RetainedValue` 仅后台私留）。仅私留时显示 100 而非 0，`CanSubmit` 为真。`SummaryLine()/TotalLine()` 不出现"私留/交公/贡献"字样与 400/100 拆分。
3. **确认上缴单击即提交**：无二次确认弹窗；防双击/单飞/迟到回调/重复收取保留。
4. **越级不足可点击**：新增 `CanClickConfirm`（可点击）与 `CanSubmit`（真实提交资格）。不足时 `CanClickConfirm=true`、`CanSubmit=false`；点击返回 `Submitted=false, Outcome=Rejected, Feedback=Short, DialogueId="LEN-OVER-SHORT", FeedbackText="……这些还不够。"`，**不调用提交端口**、不改 epoch、不改状态、物品留台可补交。
5. **空台 / 无合格商品 / 不可读分别反馈**：按钮不可点击；若经回调到达，分别返回 `EmptyCounter` / `NoQualifyingItem` / `Unreadable`，文本取现有可配置提示，不编造新对白 ID。
6. **超额与足额**：足额即全收 `PublicValue`（不取最小子集、不找零、非成瘾品留台）；`Overage > 0` 时输出「超额不返还」；`DonationCommitRequest` 带全部行与 `PublicValue/RetainedValue/SnapshotSignature/SnapshotEpoch`。
7. **关闭与取消分离**：`Hide()` 只进 `Hidden` 并使旧令牌失效；`Show()` 必须重新 `Refresh`；`Cancel()` 独立（对话选项路径），隐藏中也可取消；`Invalidate()` 为访客离场/切换/强制关闭。
8. **提交期间意图**：`busy` 时 `Hide()/Cancel()` 返回 `false` 并记录延后意图；提交 `Accepted/Quarantined` 时忽略（成功/隔离胜出），`Failed/Short/Invalid/Busy` 时按延后意图转为 `Hidden/Canceled`。`Invalidate()` 在提交中立即生效，返回结果不再进入 `Confirmed`，`Feedback=StaleCallback`。
9. **结果分类处理**：`Accepted → Confirmed + Succeeded`；`Quarantined → Quarantined + Quarantined（IsSuccess=false，锁定不可刷新/取消）`；`Failed/Busy → 保留可重试`；`Short/Invalid → 要求重新刷新（stale=true、epoch++）`；`Rejected` 为会话层拒绝且未调端口。
10. **内容变化使旧回调失效**：`Refresh` 签名包含 `InstanceId:UnitCount:Value:Status:Identifier:DisplayName`；签名变化即 `epoch++`，此前渲染的按钮闭包令牌被拒（`stale callback`）。
11. **D-122 评价去重收紧**：仅 `OverpayDelivery` 对 `Eligible` 行触发；回调带 `visitorKey`；同一 `InstanceId` 在会话内（含刷新/隐藏/显示）只评价一次；`Handoff` 不触发。
12. **金额口径**：新增 `DonationItemMath.TryStackTotal(unitValue, unitCount, out total)`（负单价、0/负数量、溢出返回 `false`）；`UnitCount<=0` 或 `Value<0` 的行标记为 `Unreadable` 并禁止确认。适配层约定 `Value` 传"该堆叠最终总价值"，与正式 `CounterPayment` 口径一致，不得沿用原版捐赠信用值。
13. **默认文案**：改为已确认展示方案（伦警官 / 上缴物品 / 交付物品 / 确认上缴 / 确认交付 / 取消上缴 / 取消交付 / 上缴总价值 / 当前交付价值 / 要求价值 / 尚缺 XX¢ / 超额不返还），仍全部可注入替换；引用剧情分支既有 `LEN-OVER-SHORT`。
14. **Unity 适配层安全修订**：
    - `OnCloseClicked`：仅当 `session.Hide()` 返回 true 才隐藏窗口；
    - `CancelAndClose()`：仅当 `session.Cancel()` 返回 true 才 `DisposeNow()`，返回 `bool`；新增 `ForceClose()`（`Invalidate` + 销毁）用于离场/强制关闭；
    - `Dispose()`：`session.Busy` 时只记 `pendingDispose`，由提交返回后收尾；
    - `OnConfirmClicked`：仅 `Accepted && State==Confirmed` 时隐藏并触发 `Settled`；`Quarantined && State==Quarantined` 走 `Quarantined` 回调（不成功、不隐藏）；其余触发 `Feedback` 并保留面板；随后按 `Hidden/Canceled/Invalidated` 处理延后意图与收尾；
    - 新增 `Show()` 重新显示并强制重新读取快照（隐藏后新增柜台商品可重开）。

## 三、逐项安全检查（任务单第九节 10 项）

| # | 检查点 | 结论 | 证据 |
|---|---|---|---|
| 1 | 金额不足点击入口与正式提交资格分离 | 已解决：`CanClickConfirm` 与 `CanSubmit` 分离；不足点击不调端口 | 测试 `overpay 49/50/51…`、`overpay: short click keeps items…`、`feedback sink…` |
| 2 | 显示总价值与后台交公价值分离 | 已解决：`DisplayTotalValue` 仅用于展示；`PublicValue/RetainedValue` 不变；提交请求仍带后台口径 | 测试 `handoff: 400 public + 100 retained…`、`retained-only…`、`public text never leaks…` |
| 3 | 关闭重开先读新快照 | 已解决：`Show()` 置 stale，未 `Refresh` 不可提交；重新读取的新值进入提交 | 测试 `hide invalidates old callbacks; show requires fresh refresh…`（重开后读到 80 而非旧 50） |
| 4 | 同一商品真实取下重摆与普通刷新区分 | 部分模型化：会话内以 `InstanceId` 区分"每次摆上"；真实取下重摆产生新实例才重新评价，普通刷新不重评。真实实例号规则由适配层/编码 A 保证 | 测试 `D-122 remark: not replayed on refresh/hide/show…` |
| 5 | 仅关闭/重开/刷新不重复评价 | 已解决 | 同上；`handoff never triggers overpay remark sink` |
| 6 | 商品增减/数量/改价/身份变化使旧回调失效，提交前正式逻辑再核对 | 已解决（模型侧）：签名变化 → epoch++；请求带 `SnapshotSignature/SnapshotEpoch/全部行` 供正式端口复核 | 测试 `counter change invalidates previous confirm token`、`unit/name/identifier change also bumps epoch` |
| 7 | Commit 中收到取消/隐藏/强制关闭 | 已解决（模型+视图）：会话拒绝并延后；`Invalidate` 立即生效且不确认；视图按会话接受结果才隐藏/销毁 | 测试 `cancel requested during commit…`、`hide requested during commit…`、`invalidate during commit…` |
| 8 | Accepted/Quarantined/Failed/Invalid/Busy/Short 分别处理 | 已解决 | 测试 `quarantined result locks sheet and is not reported as success`、`port Invalid requires refresh; Failed does not`、`port Busy…`、`port Short…`；视图 `OnConfirmClicked` 分支 |
| 9 | 不同访客/会话/同日重进/延迟回调隔离 | 已解决（模型侧）：双令牌 + `Invalidate` | 测试 `cross-visitor and cross-session callbacks rejected…`、`same visitor re-entering gets new session…`、`two visitors keep independent…` |
| 10 | 真实金额与 `CounterPayment` 口径一致 | 模型侧已提供安全乘法与不可读判定；**真实取价仍需实机 V6 核对** | 测试 `invalid stack (units<=0 / negative value)…`、`stack math helper…`；待 V6 |

## 四、实际运行结果

### 4.1 离线测试（已实际运行）

命令（工作目录 `tests/spikes/lun-donation-ui/LunDonation.Tests`，`dotnet run -c Release`）退出码 **0**：

```text
tests passed=43 failed=0 assertions=302
```

覆盖场景（测试名见 `LunDonation.Tests/Program.cs`）：

| 裁决测试要求 | 对应测试 |
|---|---|
| 灰线交公 400、私留 100，显示 500 | `handoff: 400 public + 100 retained shows 500, backend keeps 400/100` |
| 只有私留物品时的显示及可提交资格 | `handoff: retained-only item shows its value and still submit` |
| 合法物品和不接受物品灰显 | `handoff: legal/non-qualifying rows kept, greyed, marked not accepted…`；`overpay: non-addictive mixed in stays on counter…` |
| 公开界面不出现私留标签和私留合计 | `handoff: public text never leaks private-keep labels or split` |
| 越级 49/50/51 | `overpay 49/50/51 lifecycle…` |
| 越级 99/100/101 | `overpay 99/100/101: top-up collects all, no change, no subset` |
| 不足点击产生对白反馈但提交次数为 0 | `overpay 49/50/51 lifecycle…`、`overpay: short click keeps items…`、`feedback sink receives each click result…` |
| 不足后补交成功 | `overpay: short click keeps items; later top-up submits once` |
| 超额全部收取 | `overpay 99/100/101…`（请求 `PublicValue=101`、无需子集选择） |
| 非成瘾物品混放留台 | `overpay: non-addictive mixed in stays on counter…` |
| 确认时物品变化 | `counter change invalidates previous confirm token`、`port Short (counter changed at commit) forces refresh…` |
| 关闭重开后重新读取 | `hide invalidates old callbacks; show requires fresh refresh…` |
| 隐藏不触发取消 | `hide does not cancel; cancel works while hidden and is idempotent` |
| 空柜台仍可真正取消 | `overpay: empty counter cannot click; real cancel still works` |
| 重复刷新不重复评价 | `D-122 remark: not replayed on refresh/hide/show…` |
| 迟到回调 | `hide invalidates old callbacks…`、`cross-visitor and cross-session…` |
| 重复快速确认 | `double click after accepted…`、`rapid reentrant confirm from inside port…` |
| 提交期间尝试取消或关闭 | `cancel requested during commit…`、`hide requested during commit…` |
| 真实取消与强制离场区分 | `cancel after confirmed is ignored`、`invalidate during commit (forced leave) never yields Confirmed`、`invalidate blocks refresh/confirm/cancel/hide/show…` |
| 失败恢复与隔离状态区分 | `failed commit keeps rows, epoch and open state…`、`port exception maps to Failed…`、`quarantined result locks sheet…` |
| 切换访客时旧会话失效 | `same visitor re-entering gets new session; old session invalidated…`、`two visitors keep independent…` |
| 保留旧有有效测试 | 不可读/重复实例、门槛约束、签名幂等、堆叠数量变化、异常/忙碌重试、文案可注入、默认文案校验等 |

### 4.2 被新裁决替代的旧测试（说明旧预期为何改变）

- 旧 `visible rows can hide ineligible or retained rows by configuration` → **删除替换为** `handoff: legal/non-qualifying rows kept, greyed, marked not accepted…`：裁决要求两模式都保留不符合条件的柜台商品行（灰显），不再允许按配置隐藏；底层模型仍保留全部行。
- 旧 `showRetainedValue only toggles display, never public total` → **删除替换为** `handoff: 400 public + 100 retained shows 500…` 与 `handoff: public text never leaks…`：裁决改为显示"实际收取的全部总价值"（合并 500），并禁止公开私留标记/金额/拆分；旧"可单独显示私留 70"的逻辑与裁决冲突，已从公开接口移除（`ShowRetainedValue/ShowRetainedRows/RetainedLabel`）。
- 旧 `overpay short threshold: totals, shortfall, disabled confirm` 中断言"不足禁用且点击被拒" → **替换为** `overpay 49/50/51 lifecycle…` 与 `overpay: short click keeps items…`：裁决改为不足可点击、只播 `LEN-OVER-SHORT`、仍不提交；`Rejected`、`Submitted=false`、端口零调用等保护性断言保留。
- 旧 `default candidate texts are marked as candidates` → **替换为** `default texts follow confirmed display scheme and cite LEN-OVER-SHORT`：标题/按钮等已是创作者确认的界面展示方案，不再需要 `[候选]` 前缀；可配置性测试 `texts are injectable…` 保留。
- 旧 `overpay exact 50…`/`overpay non-addictive only…` 等的"禁用/启用"断言 → 改读 `CanClickConfirm`/`CanSubmit` 两属性（例如 `overpay: non-addictive only cannot click or submit…`），因为旧单一 `CanConfirm` 已拆分。

### 4.3 失败测试与修复记录（如实保留）

- 本轮首次运行：`tests passed=42 failed=1 assertions=297`。唯一失败为测试断言写法问题：`overpay…` 中 `!s.TotalLine().Contains("0¢")` 误匹配 `"100¢"` 的子串（`1[00¢]`），与模型行为无关；断言已改为精确相等 `"上缴总价值 100¢"`。修复后重跑：43/0/302。
- 上一轮历史失败记录（28/4 → 32/0）保留在 git 历史与本报告旧版本中，未删除。

### 4.4 适配层编译（已实际运行）

```text
已成功生成。 0 个警告 0 个错误
```

`netstandard2.1`，只读引用 `Assembly-CSharp.dll`、`UnityEngine*.dll`、`Unity.TextMeshPro.dll`（`Private=false`），未复制、未安装、未启动游戏。构建只证明类型/签名在本地 102-REV2 程序集上可编译，**不证明运行期行为**。

## 五、与现有正式源码的最小接线建议（编码 A）

1. **打开时机**：`CounterInteractions.Submit` 进入 Handoff（`BeginHandoff` 成功，Prompt `SetStartAction`）创建 `DonationSheetSession(Handoff, visitorKey, 0, ...)` + `NativeDonationTabletView.Open()`；`ServiceMenu.Payment`（fee > 0 越级交付）创建 `OverpayDelivery` 会话，`requiredValue = fee`（来自 `LunRules.GetOverreachContrabandValue`）。不打开 `NegociationUIManager`，不修改 `client.clientIntent`。
2. **映射器**：`INativeDonationItemMapper` 按现有 `CounterPayment` 口径给 `Value`（堆叠用 `DonationItemMath.TryStackTotal(unitPrice, unitCount, out total)`，乘法失败或不可读置 `ValueReadable=false`），按 `LunScheduler.ClassifyDrug` / `KeepsHandoff` 给 `Qualifies/Retained`，`InstanceId` 用物品运行期唯一编号（重摆/拆并需换新号才能触发 D-122 重新评价）。`Identifier/DisplayName` 用原版可见商品名，不使用隐藏品质/真实毒性。
3. **提交端口**：`IDonationCommitPort` 把行按 `InstanceId` 映射回 `GameItem`，核对 `SnapshotSignature/SnapshotEpoch`、访客/槽/runId 仍有效、柜台仍是同一批实例与数量后，调用现有 `CounterPayment.ConfirmService(fee, commit)`（越级）或 `CounterPayment.Confirm(0, commit, eligible, received)`（上缴）；只处理 `Collected` 行（`Eligible + Retained`），`Ineligible` 留台。结果映射：`Accepted→Accepted`、`Short→Short`、`Invalid→Invalid`、`Busy→Busy`、`Failed→Failed`、`Quarantined→Quarantined`；异常→`Failed`/`Invalid`。现有 `isolated` 治理保持。
4. **反馈与流程**：`Feedback` 事件里 `Short` 直接走 `LEN-OVER-SHORT` 对白；空台/无合格商品/不可读用现有提示，不新增正式台词。`Settled`（仅 Accepted）里关闭面板并按既有成功流程推进对话/返回菜单；`Quarantined` 走既有隔离分支；取消选项调用 `CancelAndClose()` 并按返回值决定是否收起（内部 `false` 时不销毁窗口，等提交返回后由 `OnConfirmClicked` 收尾）；离场/强制关闭调用 `ForceClose()`。
5. **隐藏后重开**：玩家在柜台新增商品后由接入方（`GameItem.onSlotAddItemFunc` 或物品放置回调）调用 `view.Show()`；不把 × 当取消，也不在面板内加取消按钮。
6. **不改正式规则/不新增存档字段**：`LunRules.StageHandoff`、`ServiceOrder.Stage`、`LunRules.MarkAccepted`、费用/越界/越界成功史/待办/D-122/126/127 全部沿用；访客在台时原版手动/自动保存被 `AutosaveHelper.FindUnsettledReason` 阻断，面板状态仍为单次来访瞬态。

## 六、已知限制与未验证项

- **Unity 运行期完全未验证**：`NativeDonationTabletView` 未在游戏内运行；prefab 第二实例层级/焦点/滚动/关闭按钮、与对话气泡共存、`CustomUIManager` 窗口 id 冲突均待编码 A 按上游报告第七节 V1–V13 实机核验。
- **ESC 行为未证实**：不预设为取消，列入 V8。
- **估值口径待实机 V6**：`GetNegociatedValue/GetDonationCreditValue` 不乘 `unitCount` 与 `CounterPayment` 不同，真实取值需实机确认；原型仅提供安全乘法与不可读判定。
- **提交中的真实重入时序**：Unity 同步端口内是否可能触发 UI 回调/重入只有实机可验（V13）；原型已按"会话拒绝 + 延后意图 + 强制失效优先"建模。
- 未实现：面板内展开行详情、分页、悬停提示、音效；是否需要由总控裁决。
- 物资投递专项（`spike/lun-stash-delivery`）在 UI 专项稳定提交后独立开展，不混入本分支。

## 七、提交总控复核

### 已完成及验证结果

- 创作者 2027-01-03 的 UI 裁决 10 项已全部落地到独立原型与离线测试：43 项测试通过 / 0 失败 / 302 断言（`dotnet run -c Release` 退出码 0）；适配层仅编译校验 0 警告 0 错误；未部署、未实机、未修改正式源码与权威文档。
- 第九节 10 项安全核验中，1–9 项在模型/视图层已落实并有测试对应；第 10 项模型侧已提供安全乘法与不可读判定，真实取价仍需 V6 实机核对。
- 旧测试被裁决替代的四类已逐条说明并给出替换测试，未简单删除断言。

### 未解决的技术问题

1. ESC 原版行为（`closeOnEscape=false` + `EscapeUIManager`）需实机 V8；当前不定义为取消。
2. 平板 prefab 第二实例的运行期层级/输入/焦点/滚动需实机 V1、V4、V13。
3. `CounterPayment` 真实估值口径与堆叠/拆并（V6）需实机比价后固定 mapper。
4. 提交期间真实重入时序（同步端口内是否能触发 UI 事件）需实机 V13 确认；原型已按最保守模型处理。
5. 面板隐藏后"重新显示"的触发源（`onSlotAddItemFunc`/放置回调/其他）需在正式接入时由编码 A 选择并复核是否覆盖所有新增路径。

### 等待创作者裁决的事项

- **无新增裁决项**。上一轮 10 项已关闭。
- 可选文案配置：`ShowNoChangeNote`（"超额不返还"是否在超额时显示，默认显示）与「确认上缴/确认交付」等文案可由剧情窗口润色；属配置，不阻塞开发。
- 若实机 V8 发现 ESC 会误关面板或误触取消，需总控决定是否拦截 ESC；当前未做任何 ESC 处理。

### 与其他窗口的接口依赖

- **编码 A**：`INativeDonationItemMapper`、`IDonationCommitPort`、`Settled/Quarantined/Feedback` 回调、`CancelAndClose()/ForceClose()/Show()` 的接入位置（见第五节）；`OnConfirmClicked` 依赖正式端口同步返回 `DonationCommitOutcome`。
- **剧情窗口**：`LEN-OVER-SHORT` 与"……这些还不够。"引用自既有对白，本轮未改动；界面文案（标题/类别/按钮/提示）由剧情窗口润色，代码侧可替换。
- **总控**：请复核本报告与上游调查第八节的裁决登记，并将 2027-01-03 UI 裁决同步到机制分支文档；请复核 `CanClickConfirm` 与 `CanSubmit` 的职责切分是否符合 D-120/D-122 的"不足可补交"语义。

### 下一阶段建议

1. 编码 A 优先实机 V1、V2、V6、V10，确认面板共存、零副作用刷新、估值口径与不触发隐藏标签暴露。
2. V6 定稿后固定 mapper 取价，再接入 `CounterPayment` 与对话/菜单流程；接入后由总控复核按钮可点击性与提交资格分离。
3. 实机 V12/V13/V4 通过后再评估是否需要正式测试工程纳入本原型用例（由总控决定，本轮不改共享测试入口）。

## 八、提交与复现

- 专项分支：`spike/lun-donation-ui`，自 `6e5d40b5afb41a3035074ea2b474f241f19403dc` 创建。
- 复现：`dotnet run -c Release --project tests/spikes/lun-donation-ui/LunDonation.Tests`；适配层编译按 README（需本机 `GameDir`；不部署任何产物）。
- 推送后可用 `git ls-remote origin refs/heads/spike/lun-donation-ui` 核对最新提交哈希。
