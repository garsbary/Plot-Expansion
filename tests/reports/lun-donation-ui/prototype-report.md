# 独立原型与离线测试报告（编码 B）

> 分支 `spike/lun-donation-ui`。上游调查见 `native-donation-ui-investigation.md`。**离线原型/离线测试结果不等于原版实机通过**；Unity 渲染与实机交互全部未运行、未验证。

## 一、本轮产出

| 文件 | 作用 |
|---|---|
| `tests/spikes/lun-donation-ui/LunDonation.Core/DonationSheetModels.cs` | 模式、行状态、快照、提交请求/结果、可注入候选文案、评价回调接口 |
| `tests/spikes/lun-donation-ui/LunDonation.Core/DonationSheetSession.cs` | 刷新（签名比较）、合计/门槛、确认/取消/隐藏/失效状态机、双令牌防迟到回调 |
| `tests/spikes/lun-donation-ui/LunDonation.Tests/Program.cs` + `.csproj` | 离线自动化测试（net10.0，无第三方包） |
| `tests/spikes/lun-donation-ui/LunDonation.UnityAdapter/NativeDonationTabletView.cs` + `.csproj` | 复用原版 `NegotiationTabletFrame` prefab 与 `TabletUI` 的 Unity 适配**编译校验**原型 |
| `tests/spikes/lun-donation-ui/README.md` | 运行方式与边界 |

未修改 `src/PlotExpansion/`、共享测试工程、总控文档、剧情文档；未新增正式存档字段；未部署任何 DLL。

## 二、原型设计要点

1. **两种模式独立数据模型**
   - `Handoff`（主动上缴）：`requiredValue` 必须为 0。`Eligible` 计入公共合计（③ 口径按现有 `StageHandoff` 只取交公值）；`Retained`（灰线真实成瘾且违禁，D-123 私留）一并收走但**不计公共合计**，单列 `RetainedValue`，默认不展示；`Ineligible`（合法品等）仅在柜台、不收取；任一 `Unreadable` 直接封锁确认。
   - `OverpayDelivery`（越级交付）：`requiredValue` 必须为正（由调用方按 `50 × 越级级数` 传入）。仅 `Eligible`（真实成瘾且可计价）计入 `PublicValue`；`Ineligible`（非成瘾品等）留台；`Shortfall = max(0, required - public)`；`CanConfirm` 要求足额、至少一件可收、无不可读、已刷新、非忙碌。
2. **商品行与显示策略**：行记录 `InstanceId / Identifier / DisplayName / UnitCount / Value / Status / Note`；`VisibleRows()` 可按 `DonationSheetTexts.ShowIneligibleRows/ShowRetainedRows` 过滤显示，但底层模型保留全部行供事务校验与审计。
3. **金额**：纯汇总输入快照的 `Value`（适配层按正式估值口径给值）；原型不乘、不除 `unitCount`；`unitCount` 仅用于行展示与签名（堆叠数量变化会触发刷新）。
4. **刷新幂等**：`Refresh(items)` 只在 `Open` 状态生效，按 `InstanceId/UnitCount/Value/Status` 签名比较返回是否变化；不调用提交端口、不改 epoch；`Show()` 后必须重新 `Refresh` 才可确认（`stale` 标记）。
5. **评价去重**：可注入 `IDonationRemarkSink`；同一会话同一 `InstanceId` 只回调一次；刷新、取消重开不重播；重新摆上产生新 `InstanceId` 才会再次回调。当前 `Submit`/`Payment` 的 `ObservePayment` 可改为把去重交给会话（或继续用其自身 `HashSet` 后置空本回调）。
6. **单飞与幂等确认**：`Confirm(sessionId, epoch)` 校验会话 id + epoch（隐藏、显示、取消、确认成功/隔离都会推进 epoch）→ 检查状态/`stale`/busy/可读性/可收项/门槛 → 置 busy → 调一次 `IDonationCommitPort.Commit` → 捕获异常归为 `Failed` → 结束清 busy。
   - `Accepted`：`Confirmed`，epoch++，面板不可再确认；`Quarantined`：`Quarantined`，epoch++，锁定；`Short/Invalid/Failed/Busy`：保持 `Open`、保留行与快照、**不推进 epoch**，允许下一次刷新/重试；`Rejected`：会话层直接拒绝，不调用提交端口（陈旧回调、隐藏后、重复点击、未刷新、外来会话）。
7. **关闭 ≠ 取消**：`Hide()` 仅隐藏并推进 epoch（旧按钮闭包失效），不取消不提交；`Show()` 可重开但必须刷新；`Cancel()` 幂等终止（对话取消路径）；`Invalidate()` 用于访客离场/切槽/runId 变化，终止一切后续回调。
8. **跨访客/跨存档隔离**：每次会话携带 `VisitorKey` + 独立 `SessionId`（默认 GUID，可注入确定性 id 供测试）；即便两个会话初始 epoch 数值相同，`Confirm` 也因 `SessionId` 不匹配拒绝外来回调。提交请求同时携带 `VisitorKey`/`SessionId`/`Mode`/`RequiredValue`/`PublicValue`/`RetainedValue`/全部行，供适配层做最终会话与快照复核。
9. **候选文案可注入**：`DonationSheetTexts` 含标题、类别标签、页脚标签、按钮/忙碌文字、不足/空台/留台/不可读提示、取消文案等；默认值全部带 `[候选]` 标记并集中在原型内，**不写入剧情表、不登记为对白**，仅验证"标题/类别/合计/按钮可替换"。
10. **事务边界留给现有 `CounterPayment`**：`IDonationCommitPort` 的正式实现应由编码 A 包一层，内部调用现有 `CounterPayment.ConfirmService`（越级交付）或 `CounterPayment.Confirm(0, ...)`（主动上缴），复用其"固定整批证据 → 整批移除并复核 → 提交 → 失败原实例恢复 / Quarantined 隔离"，不得复用原版 `SellMultiple`。原型无任何现金、声望、礼物、售出袋、`bribeDonation` 特征或标签写入逻辑。

### 2.1 Unity 适配层（仅编译校验）

`NativeDonationTabletView`（方案 B 草案）：

- `Open()`：`CustomUIManager.Instance.CreateWindow("plotlun_donation_tablet", null, "paper", NegociationUIManager.Instance.tabletPrefab).SetDraggable(true).GetWindow()`（与原版 `NegociationUIManager.CreateWindow` 相同调用形式，但独立窗口 id，不覆盖原版窗口）→ `root.GetComponent<NegotiationTabletFrame>()`；自行绑定 `frame.closeButton` 为"仅隐藏"；隐藏 resize/bargain 按钮；不触碰 `PlayerStore`/`StoreClient`/`NegociationUIManager` 的私有状态。
- `Tick(dt)`：0.2s 节拍读取 `EmporiumEntry.Instance.backInvinvElement.childItems`，经 `INativeDonationItemMapper` 转为输入后 `session.Refresh`，签名或 epoch 变化才 `Render()`，否则只 `SyncConfirmButton()`。
- `Render()`：`frame.sectionHeader.text = texts.Title`；`TabletUI.InfoRow` 画类别标签；`TabletUI.ListRow` 建清单（`Ineligible/Unreadable` 以灰显 refused 样式）；`TabletUI.FooterLine` 画当前/要求/差额（差额标红）；`TabletUI.BigButton` 建确认按钮并在闭包里捕获**渲染时 epoch**；最后 `TabletUI.LayoutSection(frame, infoHeight, true, 432f)`。
- `OnConfirmClicked(epoch)`：只调 `session.Confirm(SessionId, epoch)`；`Accepted/Quarantined` 隐藏窗口并通过 `Settled` 通知接入方推进对话；`Short/Invalid/Failed/Busy` 保留面板等待重试；未提交直接忽略。
- 显示/隐藏/关闭/取消：`OnCloseClicked → session.Hide()+window.Hide()`；`CancelAndClose → session.Cancel()+Dispose()`；`Dispose` 关闭自建窗口并解绑点击监听。

**编译校验结果**：`dotnet build -c Release -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen"` → **成功，0 警告、0 错误**（netstandard2.1；只读引用 `Assembly-CSharp.dll`、`UnityEngine*.dll`、`Unity.TextMeshPro.dll`，`Private=false`，未复制、未安装、未启动游戏）。构建只证明类型/签名在本地 102-REV2 程序集上可编译，**不证明运行期行为**。

### 2.2 与现有正式源码的最小接线建议（编码 A）

1. **打开时机**：`CounterInteractions.Submit` 进入 `Handoff`（`BeginHandoff` 成功，对话 Prompt（"行，放柜台上吧。"）`SetStartAction`）时创建 `DonationSheetSession(Handoff, visitorKey, 0, ...)` 与 `NativeDonationTabletView` 并 `Open()`；`ServiceMenu.Payment`（fee > 0 的越级交付）同样在 `prompt.SetStartAction` 创建 `OverpayDelivery` 会话，`requiredValue = fee`（来自 `LunRules.GetOverreachContrabandValue`）。不打开 `NegociationUIManager`，不修改 `client.clientIntent`（继续由现有菜单切 `DIALOGUE`）。
2. **映射器**：实现 `INativeDonationItemMapper`，按现有 `CounterPayment` 口径逐件计算 `Value`、按 `LunScheduler.ClassifyDrug` / `KeepsHandoff` 给出 `Qualifies/Retained/ValueReadable`。`InstanceId` 用物品实例运行期唯一编号；若原 `ObservePayment` 需按"每次实际摆上"重评，摆上/取下时由适配层刷新或换发新编号。
3. **提交端口**：实现 `IDonationCommitPort`，把行里的实例映射回 `GameItem`（按 `InstanceId` 的字典），在 `Commit` 里重新核对：会话/访客/槽/runId 仍有效、柜台仍是同一批实例与数量。之后调用现有 `CounterPayment.ConfirmService(fee, commit)`（越级交付，或复用 `ServiceOrder.Stage` 的 commit 回调）或 `CounterPayment.Confirm(0, commit, eligible, received)`（主动上缴）：`Delivery<GameItem>.Result.Accepted → Accepted`、`Short → Short`、`Invalid → Invalid`、`Busy → Busy`、`Failed → Failed`、`Quarantined → Quarantined`；映射失败/异常 → `Failed`/`Invalid`。现有 `Quarantined` 时置 `isolated=true` 的治理保持。
4. **对话与回调**：确认按钮的 `Settled` 回调里推进对话到现有成功分支（`Accepted`）；`Quarantined` 走现有隔离分支；`Cancel` 走现有取消选项（`算了`）；`Settled`/对话跳转前再次核验 `Owns()/ticket/page` 等现有令牌，面板 epoch/会话锁只作第一道防线。
5. **离场/异常**：`LunVisitor.Leave()` / `Reset()` / `DismissCurrentClient` 实际解绑后调用 `view.CancelAndClose()`（或 `session.Invalidate()` + `Dispose()`）；不做任何跨访客复用。
6. **不改正式规则**：`LunRules.StageHandoff`、`ServiceOrder.Stage`、`LunRules.MarkAccepted`、费用/越界/越界成功史/待办/首办、D-122/126/127 全部沿用现有实现；本原型不新增任何存档字段（理由见上游报告第六节：访客在台时原版手动/自动保存被 `AutosaveHelper.FindUnsettledReason` 阻断，面板状态是单次来访瞬态）。

## 三、实际运行结果

### 3.1 离线测试（已实际运行）

命令（工作目录 `tests/spikes/lun-donation-ui/LunDonation.Tests`，`dotnet run -c Release`）退出码 **0**：

```text
tests passed=32 failed=0 assertions=165
```

覆盖场景（完整测试名见 `LunDonation.Tests/Program.cs`）：

| 要求 | 对应测试 |
|---|---|
| 两种模式独立数据模型 | handoff builds rows…；overpay short threshold…；overpay requires positive threshold… |
| 商品行构建、合格/不合格显示策略 | handoff builds rows…；visible rows can hide ineligible or retained rows；showRetainedValue only toggles display |
| 金额合计与门槛比较 | handoff public/retained totals；overpay 70/100 shortfall 30；exact 50；99+2=101 |
| 不足与足额状态切换 | overpay short threshold（禁用）；overpay exact 50（足额启用）；overpay 99 then top-up 2 |
| 关闭/取消/隐藏区分 | hide invalidates old callbacks…；cancel is idempotent…；cancel while hidden works…；invalidate blocks… |
| 重复点击与重复回调防护 | double click after accepted…；reentrant confirm from inside port… |
| 刷新不产生重复扣费/重复评价 | refresh is idempotent…；remark not replayed…；stack count change… |
| 面板关闭后回调失效 | hide invalidates old callbacks…（旧 epoch 拒绝、隐藏期间拒绝） |
| 不同访客/跨会话隔离 | cross-visitor and cross-session callbacks rejected…；two visitors keep independent rows/totals/state；visitor key and session id carried… |
| 失败保留与重试 | failed commit keeps rows…；short result keeps sheet open… |
| 隔离锁定与异常 | quarantined result locks sheet…；port exception maps to Failed…；busy returned by port… |
| 不可读/重复实例保护 | readable=false blocks confirm…；duplicate instance id marks unreadable… |
| 文案与类别可替换 | texts are injectable…；default candidate texts… |

### 3.2 适配层编译（已实际运行）

```text
LunDonation.UnityAdapter -> ...\bin\Release\netstandard2.1\LunDonation.UnityAdapter.dll
已成功生成。 0 个警告 0 个错误
```

### 3.3 失败测试与修复记录（如实保留）

首次运行 `passed=28 failed=4 assertions=162`，四项均非环境问题：

1. `handoff legal-only…`：`SummaryLine()` 在"无任何可收项但不为空台"时未输出不足提示 → 修正汇总条件为 `!CanConfirm && !busy` 时追加不足提示。
2. `overpay non-addictive only…`：测试断言笔误（把 500 价值当成件数）→ 断言改为件数 1；模型行为本身正确。
3. `hide…show`：`Show()` 后仍用隐藏前快照直接可确认 → 模型新增 `stale` 标志：首次刷新前、每次 `Show()` 后置为 true，`Refresh` 清除，`CanConfirm/Confirm` 要求非 stale。该修复强化了"面板重开后先刷新再确认"的防旧数据语义。
4. `showRetainedValue…`：测试把"公合计 30 + 私留 70"误期望显示 100 → 断言改为公合计仍 30、配置后才单列 70，确认该开关只影响展示不影响合计。

修复后重新运行：32 项通过、0 失败、165 条断言、退出码 0。

## 四、已知限制与未验证项

- **Unity 运行期完全未验证**：`NativeDonationTabletView` 未经游戏内运行；prefab 第二实例的层叠/输入/滚动/关闭按钮、与对话气泡共存、`CustomUIManager` 窗口 id 冲突、`NegotiationTabletFrame` 在 `paper` 层的实际表现均待编码 A 按上游报告第七节 V1–V12 实机核验。
- **静态反编译未实机对照**：反编译基于本地 102-REV2 程序集哈希 `EF911B18…CDE59`；其它游戏版本可能变化。
- **未验证原版真实堆叠/拆并行为对本面板的影响**：`InstanceId`、`unitCount` 与剔除/合并时序需实机（V6）；上游报告已指出 `GetNegociatedValue` 不乘 `unitCount` 与现有 `CounterPayment` 口径不同。
- **未实现**：面板内展开行详情、StockPage 分页、鼠标悬停提示、音效；是否需要在原型/正式版提供由总控裁决。
- **未决定**：上游报告第八节的 10 项交互问题（私留金额是否公开、不足是禁用还是提示、关闭是否等于取消等）仍需创作者裁决；原型中的默认值只是可配置的候选，不是正式决定。
- **物资投递专项（`spike/lun-stash-delivery`）本轮未开展**：远端无该分支、本地无相关提交，未夹带任何物资专项改动，仍按补充说明保留待总控安排。

## 五、提交与复现

- 专项分支：`spike/lun-donation-ui`，自 `6e5d40b5afb41a3035074ea2b474f241f19403dc` 创建。
- 复现：先 `dotnet run -c Release --project tests/spikes/lun-donation-ui/LunDonation.Tests`，再按 README 执行适配层编译校验（需要本机 `GameDir`；不部署任何产物）。
- 推送后可用 `git ls-remote origin refs/heads/spike/lun-donation-ui` 核对最新提交哈希。
