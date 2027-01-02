# 原版圣诞老人捐赠交易 UI 复用技术调查与方案比较

> 编码 B · 专项分支 `spike/lun-donation-ui`。**本轮仅静态调查、离线原型与离线测试；未启动 Probably Stolen、未启动 Steam、未部署 DLL、未读写真实存档。** 本文所有"可用/可行"均为静态或离线原型结论，不代表原版实机通过。

## 一、结论摘要

1. 原版"圣诞老人捐赠交易 UI"不是独立界面，而是通用议价平板 `NegociationUIManager` 的 **Buying 模式**：当当前访客 `StoreClient.clientItemFeatureBuying` 含 `"bribeDonation"` 时，同一个购买清单把底部合计改为"已捐赠额度"、主按钮改为 `Donate (N)`，按 `OnSellAllClick → SellMultiple` 一次性卖出全部可售背柜台物品。
2. 该 UI **不依赖** 圣诞老人专属 ID、真实日期或节日开关（这些只在 `XmasHelper.RollSantaVisit` / `CreateGeorgioSanta` 的访客生成与回调里）；`CreateGeorgioSanta` 本身可被直接入队（`XmasDebug.Santa` 即"whatever the date"）；但 `CreateGeorgioSanta` 的闭包会写入 `isSantaVisited`、发放礼物和下层声望，**不得用于伦警官**。
3. 真正绑定圣诞老人身份的是回调，不是 UI：`TakeDonation`、`donatedValueFunc`、`onItemBought`、`tryInterceptDismiss`、`OnDismiss` 全部挂在普通 `StoreClient` 字段上。理论上任何自定义访客都能复用同一套 Buying 面板，但若走原版确认路径，会经过 `PlayerStore.SellItem`：现金结算、`PerformOnSoldCheck`（犯罪/脏水等检查）、物品移入 `sold bag`、`soldItemsTracker`、`soldStolenOrContrabandThisRun` 等原版副作用**无法在 `onItemBought` 回调里阻止**（S-01c 已有实机反证：原版二次出售支付了 33 信用点）。
4. `NegociationUIManager` 的列表构建、标题、按钮文案、金额来源与回调都是 private/硬编码到 `StoreClient` 的，无法干净地替换成"上缴 / 越级交付"两种语义。**推荐方案 B**：不动 `NegociationUIManager` 与正式访客 `StoreClient`，只复用原版平板 prefab（`tabletPrefab` → `NegotiationTabletFrame`）与 `TabletUI` 公共构件，新建独立面板 + 独立数据/会话状态机；数据源仍读 `EmporiumEntry.Instance.backInvinvElement.childItems`，保留原版柜台拖放与实时刷新；确认回调接现有 `CounterPayment`（复用其固定整批证据、整批移除、失败恢复与隔离逻辑）。**不需要 Harmony，不需要新持久化字段。**
5. 如实机发现第二份 `NegotiationTablet` prefab 实例在 paper 层、输入或关闭按钮上有冲突，则降级为方案 C（同一 Core 会话模型，改为 `CustomUIManager` 通用窗口 + `TabletUI` 组件自建外观）。方案 A（直接让伦警官充当 `bribeDonation` 客户走原版 `SellMultiple`）不推荐：与 D-66/F-27"上缴不付款"及 S-01c 实机记录冲突，且污染访客状态与存档安全。

## 二、适用口径声明

| 项 | 内容 |
|---|---|
| 分析对象 | `E:\SteamLibrary\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed\Assembly-CSharp.dll` |
| SHA-256 | `EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59`（与项目文档记录的 102-REV2 基线一致） |
| 程序集标识 | `Assembly-CSharp, Version=0.0.0.0`；Unity 播放器文件版本 `2021.3.45f2`（来自 `Probably Stolen.exe` 版本信息） |
| 分析工具 | `ilspycmd 11.3.0.10298`（本地临时安装，仅只读反编译到仓库外 `asm-analysis/`，未入库） |
| 仓库基线 | 编码分支 `feature/lun-deferred-promotions` @ `6e5d40b5afb41a3035074ea2b474f241f19403dc`（专项分支由此创建） |
| 参考总控机制 | `docs/lun-mechanics-review` @ `570eeaa4f15bc4220be7e04a491597af1f2c18cb` |
| 参考剧情 | `docs/len-dialogue-d26-draft` @ `ea43d0e1bcd17f90d62f91a25337c0ce81acddbd`（仅对接口径，未改剧情稿） |
| 阶段 | 仅静态只读反编译 + 离线原型/离线测试；**无游戏实机证据** |
| 工具链 | .NET SDK 10.0.405（`dotnet`）；git 2.55.0；无游戏内运行 |

**已核对的分支现状**：远端不存在 `spike/lun-stash-delivery` 与 `spike/lun-donation-ui`；本专项未夹带物资专项改动。

## 三、原版捐赠完整调用链（静态证据）

### 3.1 访客建立（圣诞路线，仅供对照）

- `StoreClientManager.HandleXmasClient()`：`if (XmasHelper.RollSantaVisit()) AddClient(StoreClientUniqueList.CreateGeorgioSanta());`
- 抽签门槛 `XmasHelper.RollSantaVisit()`：`IsSeason()`（`DateTime.Now`：12/17–1/2，可用 `isSeasonForced` 强制）且 `CanSantaVisit()`（`dayCounter > 13`；skipIntro 时要求 `HasMetGeorgio()`）且 `!StoreClientData.isSantaVisited` 且 `RNG.Roll(25)`。
- `XmasHelper.IsSeasonForced` / `XmasDebug.Santa()`：调试可直接 `AddNextClient(CreateGeorgioSanta())`，注释明言"whatever the date, the day and even if he already came in this run"，证明**访客构建本身不检查日期/节日**。

### 3.2 `StoreClientUniqueList.CreateGeorgioSanta()` 闭包要点

- `identifier = "georgio_santa"`；`displayName` 本地化；`spriteName = "georgio_santa"`；`clientFaction = "FACTION_LOWER_LEVEL"`；`StoreClientFactionSetup.InitScav(storeClient)`。
- `clientIntent = DIALOGUE`；`clientBuyingTagList` 仅加 `FOOD`、`MEDICAL`、`HOUSEHOLD_GOOD`；`clientItemFeatureBuying.Add("bribeDonation")`。
- `isNoContributeToEvidence = true`；`IsPersonalConsumption = false`；`isBargainAvailable = false`；`acceptRetailMarkup = false`；`OnArrival = XmasHelper.OnSantaArrived`（写 `StoreClientData.isSantaVisited = true`）。
- 闭包 `int donatedValue = 0; bool isFinished = false;`；`donatedValueFunc = () => donatedValue`。
- `onItemBought = (item, value) => { donatedValue += XmasHelper.TakeDonation(item); }`。
- `finish()`（仅一次）：`tryInterceptDismiss = null; clientIntent = DIALOGUE; XmasHelper.OnSantaDonationsFinished(donatedValue);`
- `waitLine`（`dialog_georgio_santa_7`，`priority = 6`）`startAction`：`if (!isFinished) clientIntent = BUY;`；带一个 `$` 选项 → 玩家台词 → `doneLine`。
- `onDealAccepted`：若未结束且当前对话不是 `waitLine`，`HideChoiceBubble()` + `StartDialogue(waitLine, forcedStart: true)`（允许连续多轮捐赠）。
- `doneLine` 的 `startAction`：`HideChoiceBubble(); finish();`；`endAction`：若当前访客仍是该 blueprint，则 `DismissCurrentClient(callNextWhenPossible: false)`。
- `tryInterceptDismiss`：未结束时 `HideChoiceBubble(); return StartDialogue(doneLine, forcedStart: true);`（**阻止遣散并强制进入结束结算**）。
- `OnDismiss = finish`（幂等）。
- `customOnArrestDialogue` 复用 `dialog_georgio_arrest_client_1` / `dialog_georgio_arrest_sec_1`。
- `CompleteClientCreation(IgnoreExposeFunc: true)`。

### 3.3 进入捐赠交易状态与面板生成

- 对话推进到 `waitLine` 时 `clientIntent = BUY`。
- 玩家把**已拥有**物品放到背柜台（`EmporiumEntry.backInvinvElement`）。`GameItem` 构造器里的 `onSlotAddItemFunc`：若 `!IsRootedInBackInv()` 先清理临时特征；否则当 `PlayerStore.Instance.currentClientInstance != null && parentInventory?.GetParentItem() == null` 时，遍历当前 blueprint 的 `clientItemFeatureBuying`，逐个 `AddItemFeature(ItemFeatureList.SpecialFeature[item2]())`。`"bribeDonation"` 对应 `ItemFeatureList.SpecialFeature` 注册的 `ItemFeatureList.Donation()`。
- `PlayerStore.AddedItemToWeightedArea → HandleAutoNegoUIDisplay`：当 `EmporiumOption.AutoOpenNegotiationUI`（默认 true）、有 `currentClientInstance`、`isClientArrived`、`GetCurrentClientIntent() == BUY`、`GeneralHelper.IsItemOwned(item)`、非 `ItemPinHelper.IsPinned`、`clientBlueprint.IsClientBuyingThisItem(item)` 时，调用 `NegociationUIManager.Instance.OpenUI()`。
- `NegociationUIManager.Start()`（`MonoBehaviour`）在场景初始化时 `CreateWindow()`：`CustomUIManager.Instance.CreateWindow("negotiation_tablet", null, "paper", tabletPrefab).SetDraggable(true).GetWindow()`；`frame = window.root.GetComponent<NegotiationTabletFrame>()`；`window.closeButton.onClick.AddListener(CloseUI)`、`resizeButton → OnResizeClick`、`bargainButton → OnBargainClick`；`frame.confirmRoot.SetActive(false)`；`uiObject.SetActive(false)`。
- `OpenUI`：`SetActive(true)`、`PaperPanelFocusStamp.BumpPanel`、`RefreshNow()`（首次激活时）。

### 3.4 面板刷新、商品获取与过滤

- `Update()`：`uiObject.activeSelf` 时每 `0.2s` 调 `RefreshUI()`（只置 `refreshQueued=true`）；`LateUpdate → RefreshNow()`。
- `RefreshNow()`：校验 `currentNegociatedItem`/`selectedItem` 仍在背柜台（`OnBackCounter`: `item.parentInventory == backInvinvElement`）；`Client()` = `PlayerStore.Instance.currentClientInstance.GetClientBlueprint()`；`mode = ResolveMode(storeClient)`；`AutoSelectLoneItem`；`RefreshClientHeader`（`frame.clientName = storeClient.displayName`；`clientSubtitle` 由 `attractedItemId/attractedType` 决定）；`frame.sectionHeader.text = SectionTitle(storeClient)`；`RefreshBargainControl()`；`text = BuildSignature(storeClient)`；仅当签名变化才 `Rebuild(storeClient)`。
- `ResolveMode(storeClient)`：`storeClient == null || isBusinessComplete → None`；`clientIntent` 为 `BUY → Buying`、`SELL → Selling`、`SELLNBUY` 按是否背柜台/是否出价等细分、`BARTER → Barter`、`INFORMATION_DEALER → InfoDealer`、`GUNSMITH → GunOrder`。
- `SectionTitle`：按 `clientIntent` 取 `LocHelper.GetLocalizedUI("ui_nego_title_buying"/...)`，**无自定义入口**。
- `BuildBuying(storeClient, locked)`（`Mode.Buying`）：
  1. `BuildInfoBlock(storeClient)`：按 `isRequireVariety` / `noAcceptingContraband` / `isSecurity` / `clientBlackTagList` / `clientBuyingTagList` 生成限制/兴趣标签行（`TabletUI.InfoRow` + `TagSpec`）。**类别提示就在这里**。
  2. `ownedBackInvItems = GetOwnedBackInvItems()`：`EmporiumEntry.Instance.GetBackInvItems()` 中 `GeneralHelper.IsItemOwned(item)` 的项。
  3. `sellableBackInvItems = GetSellableBackInvItems(storeClient)`：`IsItemOwned && !ItemPinHelper.IsPinned(item) && storeClient.IsClientBuyingThisItem(item)`。
  4. 对每个 owned 背柜物品调 `BuildItemRow(item, refusalLabel, refusalLabel=="" ? TabletUI.Credits(item.GetNegociatedValue()) : refusalLabel)`：`GetRefusalLabel` 先看 `IsPinned`（"ui_nego_row_pinned"）再 `!IsClientBuyingThisItem`（"ui_nego_row_not_interested"）。
  5. 页脚：`useClientBudget` → "客户预算"行；否则 `donatedValueFunc != null` → "已捐赠"行 `LocHelper.GetLocalizedUIOrDefault("ui_nego_donated","Donated") + TabletUI.Credits(donatedValueFunc())`；否则空 17.5。
  6. 合计行：`ui_nego_total`，值 `SumNegociatedValue(sellable)`，超过预算标红。
  7. 主按钮 `TabletUI.BigButton(frame, frame.buttonHost, 153f, 0f, label, OnSellAllClick)`：
     - `label = IsDonationClient(storeClient) ? LocHelper.GetLocalizedUIOrDefault("ui_nego_donate_items","Donate ({0})", TabletUI.Credits(SumDonationCreditValue(sellable))) : LocHelper.GetLocalizedUI("ui_nego_sell_items", sellable.Count)`；
     - `primaryButton.SetInteractable(sellable.Count > 0 && !locked)`。
  8. 返回后 `Rebuild` 调 `BuildStockPageSelector(storeClient, num)`；`TabletUI.LayoutSection(frame, num, withSeparator, 432f)`；恢复滚动位置。
- `IsDonationClient(storeClient)`：`storeClient.clientItemFeatureBuying != null && clientItemFeatureBuying.Contains("bribeDonation")`。

### 3.5 `StoreClient` 收购判定（能否进入清单的关键）

- `IsClientBuyingThisItem(gameItem)`：先 `IsClientRefusingItem(gameItem)`（`NOT_FOR_RESALE`、`clientBlackIdList`、`clientBlackTagList`、`noAcceptingContraband && ContrabandHelper.IsContraband`、`isRequireVariety && IsItemInVarietyList`、`ChemicalProductHelper.HasChemicalPurity && !WillAcceptNarcotic(..., acceptedChemicalProductGrade)`、`HazardousWaste`、`refusesHazardousWaterLabel`、`IsRefusingLuxuryItem`、以及容器内容递归拒绝（非 `ignoreContents` 且未锁且非 `ADV_GUN_TAG`））；然后接受条件：`clientBuyingTagList` 含 `ALL_TYPE` / `clientBuyingIdList` 含 identifier / `ALL_TYPE_EXCEPT_CONTRABAND` 且非 `CONTRABAND` 标签 / `clientBuyingTagList` 任一标签命中 `gameItem.IsTag` / `willAcceptItemPreference(gameItem)`。
- **`IsClientBuyingThisItem` 不检查 `bribeDonation` 等 `clientItemFeatureBuying` 特征**；`bribeDonation` 特征仅改变估值与 UI 判定。圣诞老人之所以有商品清单，是 `clientBuyingTagList` 命中的 FOOD / MEDICAL / HOUSEHOLD_GOOD 标签。
- 其他同样把物品"半价/零元收走"的原版访客也复用 `bribeDonation` 特征（`LouOperativeHelper`、`StoreClientList.CreateBusinessPermit` 许可官贿赂、`StoreClientListWanted` 多处、Li 供应商 `wanted6_supply`），它们各自设置 `clientBuyingTagList` 或 `clientBuyingIdList` 并自管 `onItemBought`。

### 3.6 金额计算：三套口径并存

- `ItemFeatureList.Donation()`：`FeatureType.TemporarySelling`、`ValueStage.Market`、`identifier = category = "bribeDonation"`、`publicDisplay/actualDisplay` 取 `LocHelper.GetLocalizedMechanic("item_feature_donation")`、`SetPreExposedValueMod(-999)`（`usePreExposeValue = true`，`isFeatureExposed` 默认 `false`）。
- `ItemFeature.GetCurrentValueMod()`（无 `useCondition`）：已暴露 → `valueModifier`；否则若 `usePreExposeValue` → `preExposeValueModifier`（即 `-999`）；否则 0。
- `GameItem.GetNegociatedValue()`：`totalBase = unitValue + complexeItemValue`；`innateMult/marketMult/finalFactor` 累加所有启用特征（`AccumulateFeatureStages`）；`itemMiscValue = GetItemMiscValue(useMarkup:true)`；`ComposeItemValue(...)` → `((max(0, base*(1+innate/100)) * max(0,1+marketMult/100) + misc) * finalFactor)`（简单物品）。带 `bribeDonation` 且未暴露时 `marketMult += -999` → 现金价约等于 `misc`。
- `GameItem.GetDonationCreditValue()`：临时把 `bribeDonation.isDisabled = true` 后调 `GetNegociatedValue()` 再恢复，即**真实协商价**。
- `XmasHelper.TakeDonation(item)`：先 `item.RemoveItemFeatureByID("bribeDonation")`；对 `item` 及 `FindAllChildItems()` 的每个 `ItemFeature`，凡 `IsHiddenLabel(feature)` 为真（`useCondition` 且真假条件不匹配；或 `isExposable && !IsFeatureMatch()`，且未暴露、未禁用）就 `SetExposed(true)`；返回 `Mathf.Max(0, (int)item.GetNegociatedValue())`（此时特征已移除，即真实价）。
- **注意**：`GetNegociatedValue()` 与 `GetDonationCreditValue()` 都没有乘 `unitCount`。`PlayerStore.SellItem` 也只用单次 `GetNegociatedValue()`；`CounterPayment` 则用 `GetCurrentValue(false,false,true,false,0) * unitCount`。两种口径和堆叠语义不同，需编码 A 实机比价确认（见第七节 V6）。
- UI 三处金额同时出现：每行右侧 `GetNegociatedValue()`（带 bribeDonation 时≈0）；合计行 `SumNegociatedValue(sellable)`（≈0）；按钮 `Donate (N)` 用 `SumDonationCreditValue(sellable)`（真实价之和）；已捐赠行用 `donatedValueFunc()`（已收真实价累计）。

### 3.7 确认、移除与所有权变化

- `OnSellAllClick`：`currentClientInstance == null || IsTradeLocked()` 返回；`TutorialUIManager.Instance.BuyDealed()`；`IsClientHaveEnoughToBuy()` 为真则 `SellMultiple(GetSellableBackInvItems(storeClient))`，否则 `OpenConfirmPanel()`（预算不足确认框 `confirmRoot`；`OnConfirmPanelYes → SellMultiple(..., ignoreBudget: true)`）。
- `SellMultiple(items, ignoreBudget=false)`：从后往前对每件：`PlayerStore.Instance.TryReinspectBeforeSale(item)` → 若客户可揭发隐藏特征，则 `InspectItemDeep` 并跳过该件（`flag=true`）；否则 `CanSellThisItem(item, ignoreBudget)` 通过才 `SellItem(item)`。循环后若 `num>0`：播放收银音、`RefreshUI`、`PlayAcceptDealDialogueOnce(storeClient)` 或 `storeClient.OnDealAccepted()`。
- `PlayerStore.CanSellThisItem`：背柜台非空、未 pinned、`IsClientBuyingThisItem`、**`!clientBlueprint.CanClientExposeAnyFeatureDeep(gameItem)`**、预算检查、variety 检查。
- `PlayerStore.SellItem(item)` 顺序：
  1. 若 `isRequireVariety` → `TrackItemVariety`；
  2. `PerformOnSoldCheck(item, storeClient)`：`item.CloseContentWindow(true)`；对 item 与未锁子物品：`StoreReputation.CheckSoldNaloxgone`、`secData.CheckSoldContraband`、`secData.CheckSoldDirtyWater`、`secData.CheckSoldEndangermentItem`、`AmmoBoxHelper.CheckSoldAmmoBox`；
  3. `value = num = (int)item.GetNegociatedValue()`；
  4. `useClientBudget` 时按预算截断、扣预算、归零；
  5. `storeClient.OnItemBought(item, num)`（圣诞老人 → `TakeDonation`）；
  6. `playerCash += num`；
  7. `StoreReputation.OnItemTraded(clientFaction, value, num, storeClient, isPlayerSold: true, item)`；
  8. `RunStats.OnItemSold(item, num, boughtFor, storeClient)`（`cost > 0` 才计数）；
  9. `GeneralHelper.SetItemOwned(item, own:false)`（清 `IS_OWNED_TAG`）；
  10. `SoldItem.TrackItem(item, storeClient, num)`：`MarkStolenOrContrabandSale` → 有 `STOLEN_TAG`/`CONTRABAND_ITEM_TAG` 则 `PlayerStore.soldStolenOrContrabandThisRun = true`；`MoveToSoldBag` → 从当前容器 `Expel` 后移入 `EmporiumEntry.soldElement`；加入 `PlayerStore.soldItemsTracker`。
- 因此：原版"捐赠"**不是原地删除**，而是把物品移入原版售出袋（随 `sold_save_bag` 持久化）并留下已售记录；物品从柜台消失发生在 `SoldItem.TrackItem` 内。

### 3.8 取消、关闭、隐藏与真正结束的区分

- 平板窗口：`CloseUI()` 仅 `HideConfirmPanel(); uiObject.SetActive(false); BargainUIManager.Instance.CloseUI(); EmporiumAudioPlayer.PlayUnMatched();`——**只隐藏**，不结束对话、不改 `clientIntent`、不取消交易、不遣散访客。
- `resizeButton` → `StoreUI.ToggleZoom()`；`bargainButton` → `BargainUIManager.ToggleUI()`（`RefreshBargainControl` 在 `isBargainAvailable == false` 时将其隐藏并关闭议价面板）。
- ESC：谈判平板窗口未调用 `SetCloseOnEscape`（`CustomUIWindow.closeOnEscape` 默认 false），`CustomUIManager.HandleEscape` 只关闭 `closeOnEscape == true` 的最上层窗口，故 ESC 不关平板；`StoreUIManager` 的返回键处理经 `CloseTopmostEscapeTarget()` 后退到 `EscapeUIManager.OpenEscapeMenu()`。此时手动保存被 `AutosaveHelper.GetManualSaveBlockReason → FindUnsettledReason(pauseMenuCounts:false)` 以 `currentClientInstance != null`（"somebody is at the counter"）或 `DialogUIManager.currentDialog != null`（"a conversation is running"）阻断。自动存档同理（`GetBlockReason`）。
- 圣诞老人的"结束"只有两条：对话选项 `doneLine`（玩家明确选结束）或红铃/遣散按钮触发 `TryPlayerDismissCurrentClient` → `tryInterceptDismiss` 被清空后调用 → 播放 `doneLine`。
- `doneLine.startAction` → `finish()`：`isFinished=true`；`tryInterceptDismiss=null`；`clientIntent=DIALOGUE`；`XmasHelper.OnSantaDonationsFinished(donatedValue)`。
- `OnSantaDonationsFinished(int)`：`left = donatedValue`；按 5000/400/150/30 逐个 `GiveGifts`（`given` 上限 8，`left >= cost` 且未满 8 时发 `DirectoryMaster.Item(giftId)` 并 `GeneralHelper.SetItemOwned` + `GraphUtils.EmporiumTryAdd(frontInvinvElement, gift)`）；若 `given == 0` 至少发 1 个 `gift_small`；`StoreReputation.ModReputation("FACTION_LOWER_LEVEL", Mathf.RoundToInt(donatedValue * 0.005f))`；打印 `[Xmas]` 日志。
- `doneLine.endAction` → `DismissCurrentClient(false)`（若当前仍是该 blueprint）。

## 四、逐项回答（A–N）

| 项 | 结论 | 依据（类.方法/字段） | 限制/是否需实机 |
|---|---|---|---|
| A 普通自定义访客能否用同一 UI | **可以，但需满足模式与数据条件**：`currentClientInstance` 非空且 blueprint `clientIntent==BUY`、`!isBusinessComplete`；物品在背柜台、owned、未 pinned、`IsClientBuyingThisItem` 为真 | `NegociationUIManager.ResolveMode/RefreshNow/Client/BuildBuying`；`PlayerStore.HandleAutoNegoUIDisplay`；`StoreClient.IsClientBuyingThisItem`；多个原版非圣诞访客（许可官、Lou 特工、通缉客、Li 供应商）都用同一路径 | 自定义访客用同一 UI 的交互效果（输入、层级、对话气泡）未实机 |
| B 是否依赖圣诞老人专属 ID | **UI 不依赖**；`georgio_santa` 只出现在访客创建/抽签/调试与本地化。UI 只认 `clientItemFeatureBuying.Contains("bribeDonation")` 与普通 `StoreClient` 字段 | `NegociationUIManager.IsDonationClient`；全程序集 `georgio_santa` 引用仅在 `XmasHelper`、`StoreClientManager`、`XmasDebug`、`StoreClientUniqueList` | 静态确认 |
| C 是否依赖真实日期或节日开关 | **UI 不依赖**；仅 `RollSantaVisit`（`IsSeason(DateTime.Now)`、`isSeasonForced`、`isSantaVisited`、`dayCounter > 13`、25% 抽签）依赖。`CreateGeorgioSanta` 无日期检查（`XmasDebug.Santa` 备注"whatever the date"） | `XmasHelper.RollSantaVisit/IsSeason/CanSantaVisit`；`StoreClientManager.HandleXmasClient`；`XmasDebug.Santa` | 静态确认 |
| D 能否仅复用界面和商品列表 | **能**。界面：`NegotiationTabletFrame : TabletFrame : TabletSkin`（字段全 public）+ `TabletUI` 全 public static + `TabletListRow`/`TabletButton`；prefab 引用 `NegociationUIManager.tabletPrefab`（public 字段）。列表构建 `BuildBuying` 是 private 且硬绑 `StoreClient`/`StockPageHelper`，需用 `TabletUI` 重建等价行；数据直接读 `EmporiumEntry.Instance.backInvinvElement.childItems` | `TabletUI.*`；`NegotiationTabletFrame`；`NegociationUIManager.tabletPrefab`、`CustomUIManager.CreateWindow(id, title, layerId, windowPrefabOverride)` | 第二份 prefab 实例实机未验证（V1） |
| E 能否替换标题、类别、底部合计、按钮文字 | 独立面板：**全部可替换**（`frame.sectionHeader.text`；`TabletUI.InfoRow` + `TagSpec`；`TabletUI.FooterLine`；`TabletUI.BigButton` + `TabletButton.SetLabel/SetInteractable`）；原版 `NegociationUIManager`：**不能**（固定 `LocHelper` 键，无参数入口，需 Harmony 或改全局本地化表） | `BuildBuying/SectionTitle/BuildInfoBlock`；`TabletUI.InfoRow/FooterLine/BigButton`；`TabletButton.SetLabel/SetInteractable` | 静态确认 |
| F 能否独立控制确认按钮可用状态 | 独立面板：**能**（`TabletButton.SetInteractable(bool)`）；原版：仅 `sellable.Count > 0 && !locked`，无金额门槛逻辑 | `BuildBuying`；`TabletButton.SetInteractable` | 静态确认 |
| G 能否替换金额来源和确认回调 | 独立面板：**能**（自行计算并接现有 `CounterPayment`）；原版：**不能**（金额硬连 `GetNegociatedValue/GetDonationCreditValue/donatedValueFunc`；`OnSellAllClick` 硬编码 `SellMultiple`） | `BuildBuying`；`OnSellAllClick`；`SellMultiple`；`SellItem` | 静态确认 |
| H 能否实时响应新增、取回、移动及堆叠变化 | **能**。原版：`Update` 每 0.2s `RefreshUI`、`LateUpdate → RefreshNow`、`BuildSignature` 含每个背柜物品 `HashCode:GetNegociatedValue:owned/clientside:refusalLabel(:donationCredit)`，变化即 `Rebuild`；`PlayerStore` 在 `PlacedItemForSelling/AddedItemToWeightedArea/RemovedItemToWeightedArea/OnWeightedAreaChanged` 等再调 `UpdateUI/RefreshUI/ClearUI`。独立面板可模仿同一签名刷新；注意 `TryAcceptAll` 可能拆并堆使原引用失效 | `NegociationUIManager.Update/LateUpdate/RefreshUI/RefreshNow/BuildSignature/Rebuild`；`PlayerStore` 相关入口；`CounterPayment` 注释 | 静态确认；真实拖放刷新需实机（V2） |
| I 能否保留当前访客实例及对话状态 | 独立面板：**能**，不改 `currentClientInstance`、不改 `StoreClient` 字段；原版路径：会改 blueprint 的 `clientIntent`/标签/`willAcceptItem`，并可能触发 `OnDealAccepted` 的默认交易后对话（仅当访客没自管 `onDealAccepted` 时） | `StoreClient.OnDealAccepted`；`StoreClientInstance.IsClientBusinessDone`；`NegociationUIManager` 只读 `currentClientInstance` | 静态确认；实机需验证面板不遮挡对话气泡 |
| J 面板关闭、收起、ESC、真正交易取消区分 | 原版平板：关闭按钮→`CloseUI()` 仅隐藏；无 ESC 关闭；真正"结束"只能靠对话选项或红铃拦截（Santa）；没有"取消后不结算"的取消交易按钮。独立面板必须自定义：隐藏只隐藏并令旧回调失效；取消由对话选项触发；结束/受理由 Core 状态机锁定 | `NegociationUIManager.CloseUI`；`CustomUIWindow.closeOnEscape=false`；`CustomUIManager.HandleEscape`；`EscapeUIManager.OpenEscapeMenu`；`PlayerStore.TryPlayerDismissCurrentClient/DismissCurrentClient`；`CreateGeorgioSanta` | 静态确认；ESC/菜单交互需实机（V8） |
| K 是否自动移除特征、改标签、所有权等 | **是**。放入背柜：`onSlotAddItemFunc` 挂 `bribeDonation`（Market -999%）等 `clientItemFeatureBuying` 特征；成交：`TakeDonation` 移除 `bribeDonation` 并把物品及子物品的隐藏标签 `SetExposed(true)`；`SellItem` 清 `IS_OWNED_TAG`（`SetItemOwned(false)`）；`SoldItem.TrackItem` 移入 `sold bag` 并可能置 `soldStolenOrContrabandThisRun`；离柜/访客离开由 `RemoveTemporaryClientFeatureFromItems` 等清理临时特征 | `GameItem` 构造器 `onSlotAddItemFunc`、`RemoveTemporaryClientFeature/RemoveFeatureTemporaryBuying/RemoveTemporaryClientFeatureFromItems`；`XmasHelper.TakeDonation`；`PlayerStore.SellItem`；`SoldItem.TrackItem` | 静态确认；特征暴露对具体物品影响需实机（V10） |
| L 额外货币、礼物、声望、原版统计/节日存档副作用 | **有，且多层**：现金 `playerCash += GetNegociatedValue()`（挂上 -999 时≈0；**没挂上就是真付款**，S-01c 实机已见 33）；礼物+下层声望仅在 `OnSantaDonationsFinished`（Santa 专属 finish 才调用）；`isSantaVisited=true` 由 `OnArrival` 写入；`OnItemTraded` 用 0/0（`tradeReputationMultiplier` 伦/圣诞均非正贡献）；`RunStats.OnItemSold` 仅 cost>0 计；`SoldItem` 入袋/跟踪；`CheckSoldDirtyWater`/`CheckSoldNaloxgone`/`AmmoBoxHelper.SellBadAmmo`/`soldStolenOrContrabandThisRun` 等见第五节 | `SellItem`、`PerformOnSoldCheck`、`OnItemBought`、`OnItemTraded`、`XmasHelper.TakeDonation/OnSantaDonationsFinished/OnSantaArrived`、`SecData.CheckSold*`、`StoreReputation.CheckSoldNaloxgone`、`AmmoBoxHelper.CheckSoldAmmoBox`、`SoldItem`、`AchievementTracker.CheckHonestMerchant` | 静态确认；具体数值变化需实机（V2/V5） |
| M 原版捐赠价值 vs 实际商品价值差异 | 捐赠**现金** = 带 `bribeDonation` 特征的 `GetNegociatedValue()`（市场 -999% 钳 0，只余 `lateUnitValue` 类 misc）；**捐赠额度** = `GetDonationCreditValue()`（临时禁用该特征后的真实价）；成交后 `TakeDonation` 返回同样真实价并累加为 `donatedValue`。UI 行显示现金/与额度不一致；两者都不乘 `unitCount`；`CounterPayment` 用 `GetCurrentValue*unitCount`，口径不同 | `ItemFeature.GetCurrentValueMod`；`GameItem.GetNegociatedValue/GetDonationCreditValue/ComposeItemValue`；`XmasHelper.TakeDonation`；`NegociationUIManager.BuildBuying/SumDonationCreditValue/SumNegociatedValue`；`CounterPayment.Price` | 需实机比价（V6） |
| N 能否直接从库存勾选，还是面板只是柜台清单 | **面板只是背柜台（`backInvinvElement`）实时清单**：数据 `GetBackInvItems()` 仅返回 `backInvinvElement.childItems`，`GetOwnedBackInvItems` 再筛 owned；无库存勾选、无多选状态（`selectedItem` 只用于行展开）。操作是"Donate/Sell all"对全部 sellable 一次性执行（`SellMultiple` 倒序），不是逐项勾选；玩家须自行把物品拖到背柜台 | `NegociationUIManager.BuildBuying/GetOwnedBackInvItems/GetSellableBackInvItems/OnRowClick/OnSellAllClick/SellMultiple`；`EmporiumEntry.GetBackInvItems` | 静态确认 |

## 五、副作用与风险清单（复用原版 `SellMultiple` 路径时）

| 副作用/风险 | 触发点 | 性质 | 伦警官场景判断 |
|---|---|---|---|
| 真实现金入账 | `SellItem`: `playerCash += num` | 若物品未挂上 `bribeDonation`（或特征被移除/暴露异常）则按真实价付款；S-01c 已实测原版二次出售付 33 | **禁止**：主动上缴/越级交付均不应付款（D-66、F-27） |
| 预算扣减与业务完成 | `SellItem` 的 `useClientBudget` 分支；`StoreClientInstance.IsClientBusinessDone` | 若给伦设预算，可能改变购买结束判定与 `allDoneDialogue` 路径 | 伦无预算（现状），但 A 方案若误设会有 |
| 犯罪/执法检查（`PerformOnSoldCheck` 先于 `onItemBought`，无法回调阻止） | `SellItem` 第 2 步：`CheckSoldContraband`（受 `isNoContributeToEvidence` 阻断）、`CheckSoldEndangermentItem`（同）、`CheckSoldDirtyWater`（**不受阻断**）、`CheckSoldNaloxgone`（不改 `secData` 但改下层声望）、`SellBadAmmo`（可能写 `secData`） | 上缴违禁品反而可能记犯罪或声望变化；S-01c 报告明确"无法靠成交后回调阻止前置检查" | 需避免走该路径；独立面板 + 现有 `CounterPayment` 不调用这些检查（只清点/移除/状态提交） |
| 物品进入售出袋与已售统计 | `SoldItem.TrackItem`：`MoveToSoldBag`、`soldItemsTracker.Add`、`MarkStolenOrContrabandSale` | 售出物品随 `sold_save_bag` 持久化；置 `soldStolenOrContrabandThisRun`（影响 `ACH_HONEST_MERCHANT`）；关店 `OnShutterOpened` 调 `HandleSoldItem` 对化学物品做 `CheckSoldChem` 记账 | 与"上缴/交付后离开玩家"语义冲突，且遗留可返回系统的记录 |
| 隐藏标签永久暴露 | `XmasHelper.TakeDonation` 对 item+children 的隐藏特征 `SetExposed(true)` | 物品状态机变化；若物品仍留在玩家侧（例如未来回滚或未销毁）会造成信息泄露 | 独立面板不走 `TakeDonation`，避免主动暴露 |
| 礼物发放与下层声望 | `OnSantaDonationsFinished`（仅 Santa finish / `XmasDebug.Gifts`） | 平白发 `gift*` 到前柜台并加 `FACTION_LOWER_LEVEL` 声望 | **禁止**给伦调用（凭证剧情需求） |
| 节日存档位被占用 | `OnArrival = XmasHelper.OnSantaArrived` 写 `StoreClientData.isSantaVisited=true` | 当前 run 原版圣诞老人不再出现 | **禁止**复用 `CreateGeorgioSanta` |
| 客户端回调覆盖 | `StoreClient.onItemBought`、`onDealAccepted`、`tryInterceptDismiss`、`OnDismiss` 是单委托字段 | 一旦赋值即覆盖原值；模组现有 `LunVisitor` 已用 `client.onItemBought` 与 `client.tryInterceptDismiss`；`LunVisitor` 尚未用 `onDealAccepted` | 方案 A 需妥善合并，容易与现逻辑冲突 |
| `bribeDonation` 特征混入物品与估值 | `GameItem` 入槽时依 `clientItemFeatureBuying` 自动添加 | 影响 `GetNegociatedValue/GetCurrentValue`、工具提示、特征列表、`FindItemFeatureByID`；模组 `CounterPayment.ReadEffects` 读取的是化学特征不受影响，但后续任何依赖估值/特征列表的逻辑都会变化 | 独立面板不挂此特征，保持原值 |
| 客户端揭假/对峙 | `SellMultiple → TryReinspectBeforeSale → InspectItemDeep → ClientExposeFeature`（发 `CanClientExposeFeature` 对话并 `StoreReputation.ModReputation(clientFaction, -4)`） | 假标/低纯度物品可能被原版客户揭发并触发对峙、声望变化、隐藏特征暴露 | 与 D-122 O-25 展示错标仅一句评价冲突；独立面板不调用 `TryReinspectBeforeSale` |
| 交互锁定与二次确认框 | `NegociationUIManager.IsTradeLocked()`（`isClientBeingArrested` / `isHandlingShootout` / `StoreUIManager.isShot`）；`OpenConfirmPanel` 预算不足弹窗 | 复用原版面板会继承预算确认框与锁定逻辑 | 独立面板自管锁定与确认 |

## 六、三种技术方向比较与推荐

| 维度 | 方案 A：原版管理器的捐赠模式（伦充当 bribeDonation 客户） | 方案 B（推荐）：独立控制器 + 原版平板 prefab 与 `TabletUI` 构件 | 方案 C：不借用平板 prefab，自建通用窗口 + `TabletUI` |
|---|---|---|---|
| 开发工作量 | 小~中（配置 StoreClient + 若干 Harmony 改文案/回调） | 中（独立窗口、行渲染、刷新签名、会话状态机；已给 Core 原型） | 中~偏大（需自搭平板外观/滚动容器） |
| 原版兼容性 | 差：文案/金额/回调硬编码，必须 patch private 方法 | 好：只使用 public prefab 字段与 public static `TabletUI`；不 patch 任何原版方法 | 好：不依赖 prefab 内部结构 |
| 访客及交易状态污染 | 高：改 `clientIntent`（BUY/DIALOGUE）、`clientItemFeatureBuying`、`onItemBought`、`donatedValueFunc`；走 `SellItem`/`OnDealAccepted` 可能触发原版交易对话与 business 完成判定 | 低：不碰 `StoreClient` 与 `PlayerStore`；访客/对话/会话完全留给现有 `LunVisitor` | 低（同 B） |
| 对其他 NPC 的影响 | 若 Harmony 只 patch 本访客可受限，但改 `NegociationUIManager` 私有构建方法或 `LocHelper` 文案会波及其他客户，需极窄作用域 | 无（新窗口 id 独立，关闭/销毁由自己管理；不修改原版单例字段） | 无 |
| 存档及物品安全 | 低：`SellItem` 现金/售出袋/售出记录/`soldStolenOrContrabandThisRun` 等不可回滚；`bribeDonation` 特征写入物品；`TakeDonation` 暴露隐藏标签 | 高：确认仍走现有 `CounterPayment`（固定证据→整批移除校验→提交→失败恢复/隔离），不改物品特征与标签，不产生售出袋记录 | 高（同 B） |
| 游戏更新后的维护成本 | 高（依赖 `BuildBuying/OnSellAllClick/BuildSignature` 私有实现） | 中低（依赖 prefab 组件字段与 `TabletUI` 公共方法；若 prefab 结构变动需小修） | 中低（只依赖 `TabletUI` 与通用窗口） |
| 能否复用现有 `CounterPayment` | 否（原版确认路径直接 `SellMultiple`，无法插入 `CounterPayment` 的整批校验/回滚） | 能（确认回调直接调用 `ConfirmService` / `Confirm`，同一 `Delivery<GameItem>` 事务） | 能（同 B） |
| 是否需要修改正式交易逻辑 | 是（要改伦的客户配置、回调字段、可能 patch 原版 UI） | 否（仅新增独立组件；正式结算规则不动） | 否 |
| 是否需要新增持久化字段 | 可能（为防重复/恢复需额外标记） | 不需要：面板状态是单次来访内瞬态；访客在台时原版手动/自动保存均被 `AutosaveHelper.FindUnsettledReason` 阻断（`currentClientInstance != null`），无"交易中读档"窗口；既有 `LunVisit` 阶段位与 `CounterPayment` 回滚足够 | 不需要（同 B） |
| 是否需要 Harmony 补丁 | 是（改 `OnSellAllClick`/`BuildBuying`/文案/或压制默认交易对话） | 否 | 否 |
| 与"保留原版柜台拖放 + 实时清单"目标契合度 | 高度契合（但代价见上） | 高度契合：数据源同为背柜台，0.2s/事件刷新，原版组件样式 | 契合，但外观需自行对齐 |

**推荐：方案 B。** 若 V1 实机发现复用 `tabletPrefab` 第二实例存在层级/输入冲突，则按同一 Core 会话模型切换为方案 C（只替换 View，不改数据/事务协议）。**不建议方案 A**：S-01c 已证明"原版二次出售确实可用，但会向玩家付款，违反 F-27"；且 `SellItem` 的前置检查和售出袋副作用无法在回调中阻止。

### 6.1 推荐落地结构（供编码 A 接入）

- `DonationSheetSession`（纯 C#，无 Unity 依赖）：保存模式（`Handoff` / `OverpayDelivery`）、访客会话键、`requiredValue`、显示文本、`state`（Open/Hidden/Confirmed/Canceled/Quarantined）、`epoch`、`busy`、最近一次 `DonationSnapshot`；对重复点击/迟到回调/隐藏后旧回调/旧访客回调全部以 epoch+会话键拒绝；刷新幂等、只读。
- `NativeDonationTabletView`（Unity 侧薄适配）：创建独立 `CustomUIWindow("plotlun_donation_tablet", null, "paper", NegociationUIManager.Instance.tabletPrefab)` → `NegotiationTabletFrame`；绑定自己的 `closeButton`（隐藏即 `session.Hide()` + 窗口隐藏）；用 `TabletUI.SubHeader / InfoRow(TagSpec) / ListRow / FooterLine / BigButton / LayoutSection` 根据 `DonationSnapshot` 重建；`Update`/`LateUpdate` 与 `PlayerStore` 放置/移除回调触发刷新；点击主按钮调用 `session.Confirm(epoch)`，Core 再调注入的 `IDonationCommitPort`（实现类内部调用现有 `CounterPayment.ConfirmService / Confirm`）。
- 两个模式的已确认展示方案（2027-01-03 创作者裁决，见第八节；文本仍走可注入 `DonationSheetTexts`，由剧情窗口后续润色）：主动上缴为「上缴物品 / 违禁品、赃物 / 上缴总价值 / 确认上缴」，取消为柜台旁独立对话选项「取消上缴」；越级交付为「交付物品 / 成瘾品 / 当前交付价值 / 要求价值 / 尚缺 XX¢ / 超额不返还 / 确认交付」，取消为「取消交付」。不足时按钮仍可点击，只播 `LEN-OVER-SHORT` 对白反馈、不进入提交；足额才允许真实提交。已按此修订核心模型（见 `prototype-report.md`）。

## 七、需要编码 A 的最小实机核验清单

> 所有项均在隔离测试槽、关闭云同步、备份完成后进行；本清单不授权我方执行。每项须记录构建哈希、槽号、runId 与脱敏日志摘录。

| 编号 | 核验项 | 通过判据 | 优先级 |
|---|---|---|---|
| V1 | 运行中创建第二个 `NegotiationTablet` 窗口（新 id）并与对话同时存在 | 面板可见、可滚动、可拖动、关闭按钮只隐藏；对话选项气泡可点；无异常日志 | P0 |
| V2 | 面板开启时玩家手动拖入/取回/移动/堆叠物品；观察 0.2s 内行与合计变化 | 行、类别、合计、按钮状态与背柜台一致；现金、声望、`secData`、`sold bag`、`soldItemsTracker`、`isSantaVisited`、`soldStolenOrContrabandThisRun` 均无变化 | P0 |
| V3 | 用隔离替身分别模拟正常/不足/整批移除失败/提交失败/隔离确认 | 单次提交；成功才清行；失败原实例与数量恢复；隔离后锁按钮并提示 | P0 |
| V4 | 面板隐藏/重开/双击/重复回车确认；隐藏后点旧按钮（若可达）；隐藏后新增柜台商品再重开 | 隐藏不产生结算；重开按当前快照刷新且未刷新前不可确认；新增商品后可重新显示面板；不重复提交 | P0 |
| V5 | 面板开启时按红铃、ESC 打开暂停菜单、关店/离场；随后手动保存并重读 | 面板关闭、无残留窗口/回调；手动保存被原版条件正确阻断或完成；读档无残留状态 | P0 |
| V6 | 同物品比价：`GetNegociatedValue`、`GetDonationCreditValue`、`GetCurrentValue(false,false,true,false,0)` 与 `× unitCount` | 确认单件/堆叠/拆并后各口径数值；决定界面行值与合计使用哪一套；不得把整堆再乘数量造成偏差；与正式 `CounterPayment` 口径一致 | P0 |
| V7 | 灰线混交：真实成瘾且违禁（私留）、普通违禁/赃物（交公计③）、合法品、非成瘾成瘾品等 | 行分类/合计/③贡献与 `StageHandoff` 现有语义一致；面板只显示合并总价值（如 400+100 显示 500），不出现私留标记/拆分；③ 仍仅 400 | P1 |
| V8 | 面板开启时按 ESC，再返回 | 记录原版真实行为（是否仅开暂停菜单、是否影响本面板）；不误触发取消/提交；**不预设 ESC 为取消** | P1 |
| V9 | 普通顾客与圣诞老人/其他 `bribeDonation` 客户对照 | 我方面板不影响原版议价平板、原版捐赠与普通交易；不共享窗口 id | P1 |
| V10 | 带隐藏/伪造标签的成瘾品放在背柜台并开启面板 | 面板刷新与确认**不**触发 `TryReinspectBeforeSale`/`ClientExposeFeature`/`TakeDonation` 的标签暴露，不触发原版对峙与声望 -4 | P1 |
| V11 | 访客离场后再次进入、以及中途发生异常（退出进程/切槽）后重进 | 旧面板/旧 epoch 回调不作用于新访客；跨访客/跨 runId 无状态复用 | P1 |
| V12 | 越级交付 49/50/51、99/100/101 与补件后足额 | 不足按钮可点击、只播 `LEN-OVER-SHORT`、不扣费/不增越界/不记次数/不写待办、物品留台；足额后全收、不找零、非成瘾留台；数值沿用现有 `Stage`/D-122 规则 | P1 |
| V13 | 点击确认后提交处理期间触发关闭按钮、红铃、取消选项 | 会话拒绝隐藏/取消时不销毁或隐藏窗口；原子提交结束后按真实结果收尾；不出现"交易已执行但界面已结束"或永久锁定 | P1 |

## 八、交互问题的裁决状态（2027-01-03 更新）

上一轮第八节列出的 10 项候选问题，已由创作者 2027-01-03 裁决（见本轮任务单第七、八节）全部关闭。裁决**尚未同步到总控机制分支文档**（总控基线仍为 `570eeaa`），本轮不修改总控权威文档，只在本报告与原型中记录与实现。

| # | 上一轮候选问题 | 裁决结果 | 原型落地（`DonationSheetSession` / `NativeDonationTabletView`） |
|---|---|---|---|
| 1 | 不可交公物品是否列出、是否灰显 | **已解决**：两个模式均保留全部柜台商品行；不符合条件者灰显并显示「不接受」，不计入合计；合法品留台；灰线私留**不得**归为不接受 | 行状态 `Ineligible` → `Rejected=true`、`Note="不接受"`；`Retained` → `Collected=true`、灰显=false、`Note=""`；`VisibleRows()` 保留全部行 |
| 2 | 灰线私留金额是否公开 | **已解决**：主动上缴只显示本次实际收取的全部总价值（交公 + 私留合并），不显示私留标记/金额/数量/拆分/③进度/后台成瘾；仅私留时不得显示 0 或禁止确认；展示与结算字段职责分离 | 新增 `DisplayTotalValue = PublicValue + RetainedValue`（仅 Handoff）；`PublicValue/RetainedValue` 后台含义不变；移除旧 `RetainedLabel/ShowRetainedValue/ShowRetainedRows` 公开开关；`TotalLine()` 只输出单一合计 |
| 3 | 确认上缴是否二次确认 | **已解决**：单击直接提交，无二次确认弹窗；保留防双击/竞争/迟到回调/重复收取保护 | 保持：`Confirm` 单飞 + 双令牌；无确认弹窗 |
| 4 | 越级交付门槛显示格式 | **已解决**：人物「伦警官」、标题「交付物品」、类别「成瘾品」、第一行当前交付价值、第二行要求价值、不足「尚缺 XX¢」、超额「超额不返还」、按钮「确认交付」、取消「取消交付」 | `TotalLine()/RequiredLine()/ShortfallLine()/OverageLine()` 与 `DonationSheetTexts.DefaultFor` 默认值 |
| 5 | 不足时禁用按钮还是可点击反馈 | **已解决**：不足可点击，点击后调用既有 `LEN-OVER-SHORT`（"……这些还不够。"）；不收取物品、不扣好感、不增越界、不计服务次数、不登记成功历史、不占名额、不写待办；物品留台可补交或取消；不得以放开按钮为由让不足进入真实提交事务 | 拆分 `CanClickConfirm`（交互入口）与 `CanSubmit`（真实提交资格）；不足点击返回 `Submitted=false, Feedback=Short, DialogueId="LEN-OVER-SHORT"`，不调用 `IDonationCommitPort`、不改 epoch/状态 |
| 6 | 超额不找零是否明示 | **已解决**：界面明确提示「超额不返还」；足额全收柜台真实成瘾品、不找零、不自动取最小子集、不收非成瘾品 | `OverageLine()` 在 `PublicValue > RequiredValue` 时输出「超额不返还」；`DonationCommitRequest` 携带全部行与 `PublicValue`，由端口按行状态整批处理 |
| 7 | 关闭按钮与取消语义 | **已解决**：右上角 × 仅隐藏，不触发取消/收取/盘查/退台/结算/退出对话；隐藏后可重新显示；真正取消为柜台旁独立人物对话选项（参考原版"结束捐赠"位置）；不在面板内加第二个取消按钮；上缴取消沿用 D-67/68/71/83/96，越级取消回服务菜单（D-120）；ESC 原版行为待编码 A 实机核验，不自行定义为取消 | `Hide()` 只转 `Hidden`；`Show()` 需重新 `Refresh`；`Cancel()` 独立；视图 `OnCloseClicked` 仅在会话接受隐藏时隐藏窗口 |
| 8 | 非成瘾品混放是否显示并标注留台 | **已解决**：不符合条件商品灰显 +「不接受」，不收取、不计入合计；越级中非成瘾品留台 | 同 #1；`DonationCommitRequest.Rows` 带行状态供端口只处理 `Collected` 行 |
| 9 | 两面板最终标题/类别/页脚/按钮文案 | **已解决（界面展示方案）**：见 #4 与任务单第八节主动上缴文案；默认值不再带 `[候选]` 前缀，仍保留可配置性供剧情窗口润色 | `DonationSheetTexts.DefaultFor` 已改为已确认文案；不修改剧情权威文件 |
| 10 | 成功流程、确认期间是否锁定 | **已解决**：成功后关闭面板并按既有流程播放反馈、回到对应菜单/结束交互；提交处理中防重复确认/取消竞争/迟到回调，仅在必要原子提交期间限制冲突操作，不造成永久锁定；真实死亡、隔离、交易失败不得走成功反馈 | `Confirm` 期间 `busy` 拒绝再次确认与取消/隐藏（意图延后到未成功时执行）；`Accepted` 才进 `Confirmed` 并触发 `Settled`；`Quarantined` 单独回调不作成功；`Failed/Short/Invalid/Busy` 保留面板可重试 |

**仍未关闭的原版行为项**（需实机，非创作者裁决项）：
- `ESC` 在本面板与对话同时存在时的原版行为（`CustomUIWindow.closeOnEscape=false`、原版 ESC 走暂停菜单且此时手动/自动保存被 `AutosaveHelper` 阻断）→ 编码 A 实机核验（V8），**不预设为取消**。
- 第二份 `NegotiationTablet` prefab 实例与对话气泡共存时的层级/焦点/滚动（V1）。
- 确认期间红铃/主菜单的实际交互顺序（V5、V13）。

## 九、调研证据与复现方式

- 反编译只读证据保留在仓库外 `asm-analysis/`（未入库、未上传）：`NegociationUIManager.cs`、`StoreClient.cs`、`StoreClientUniqueList.cs`、`XmasHelper.cs`、`PlayerStore.cs`、`GameItem.cs`、`ItemFeature.cs`、`ItemFeatureList.cs`、`TabletUI.cs`、`NegotiationTabletFrame.cs`、`SoldItem.cs`、`SecData.cs`、`AutosaveHelper.cs`、`EscapeUIManager.cs`、`CustomUIManager.cs` 等。
- 复核命令（只读，仓库外输出）：`ilspycmd -t NegociationUIManager <Assembly-CSharp.dll>`；`ilspycmd -t StoreClientUniqueList <...>` 等。`ilspycmd` 为本地临时工具，不入库、不分发。
- 离线原型与测试见 `tests/spikes/lun-donation-ui/`，实测结果与接入建议见 `tests/reports/lun-donation-ui/prototype-report.md`。

## 提交总控复核

### 已完成及验证结果

- 原版圣诞老人捐赠/议价平板完整调用链、A–N 逐项回答、三方案比较（`SellMultiple`/`SellItem`/`TakeDonation` 副作用清单）已完成并静态取证；方案 B 已获总控认可为下一阶段优先技术路线。
- 2027-01-03 创作者 UI 裁决 10 项已在本报告第八节逐项登记为**已解决**，并在独立原型中落地（详见 `prototype-report.md`）。本裁决**尚未同步总控机制分支**（当前机制基线 `570eeaa`），本轮未修改总控权威文档。
- 离线回归：43 项通过 / 0 失败 / 302 断言，退出码 0；Unity 适配层仅编译校验 0 警告 0 错误（未部署、未运行）。静态调查基于本地 `Assembly-CSharp.dll` SHA-256 `EF911B18…CDE59`（与项目 102-REV2 基线一致）。

### 未解决的技术问题

1. **ESC 行为未证实**：静态看平板窗口 `closeOnEscape=false`、ESC 走 `EscapeUIManager` 暂停菜单；实机是否吞键、是否遮挡面板、是否影响对话气泡需要编码 A 按 V8 核验。裁决要求不得自行把 ESC 定义为取消。
2. **第二份平板 prefab 实例的运行期表现未证实**：`CustomUIManager.CreateWindow` 以独立 id 复用 `NegociationUIManager.tabletPrefab` 的层级、输入、滚动、焦点与关闭按钮行为只能实机确认（V1、V4、V13）。
3. **估值口径差异（V6）**：原版 `GetNegociatedValue/GetDonationCreditValue` 不乘 `unitCount`，现有 `CounterPayment` 乘 `unitCount`；裁决要求真实金额必须与 `CounterPayment` 口径一致。原型新增 `DonationItemMath.TryStackTotal` 作为统一乘法入口并要求适配层传"该堆叠最终总价值"，但真实取值仍需实机比价后由编码 A 固定。
4. **视图层在提交期间的行为**：`NativeDonationTabletView` 已改为"会话拒绝隐藏/取消时不改变窗口状态、按会话最终状态收尾"，但 Unity 主线程内端口是否可能触发同步回调/重入，只有实机可验证（V13）。
5. 无 Harmony、无新存档字段、无原版全局状态修改；如后续实机发现必须 patch 原版，需重新提交总控评估。

### 等待创作者裁决的事项

- **无新增裁决项**。上一轮 10 项候选已由 2027-01-03 裁决关闭，原型默认文案已改为已确认展示方案。
- 仅保留 `ShowNoChangeNote`（是否始终显示"超额不返还"）为可配置项，默认在超额时显示；如创作者希望始终常显，属文案配置，不属机制裁决。
- 确认失败/隔离时除既有流程外的额外提示文案未获正式对白，原型仅提供事件与可配置文本，不构成新对白。

### 与其他窗口的接口依赖

- **编码 A（正式接入与实机）**：实现 `INativeDonationItemMapper`（背柜台 `GameItem` → `DonationCounterItem`，`Value` 用与 `CounterPayment` 一致的总价值）与 `IDonationCommitPort`（接入现有 `CounterPayment.ConfirmService / Confirm`，不得走 `SellMultiple`）；在 `CounterInteractions.Submit`（Handoff）与 `ServiceMenu.Payment`（Overpay）创建会话与视图；柜台旁独立对话选项调用 `CancelAndClose()`（返回 `false` 时不得销毁）；离场/强制关闭调用 `ForceClose()`；点击失败/不足通过 `Feedback` 事件接入，不足直接引用 `LEN-OVER-SHORT`。
- **剧情窗口**：`LEN-OVER-SHORT` 及"……这些还不够。"来自剧情分支现有对白，本轮未修改；界面标题/类别/按钮/提示文字由剧情窗口按需润色（可配置，不改代码逻辑）。
- **总控**：需把 2027-01-03 UI 裁决同步到机制分支文档；本轮报告仅作记录，不替代权威文档。

### 下一阶段建议

1. 编码 A 优先实机核验 V1、V2、V6、V10（面板共存、实时刷新零副作用、估值口径、不触发隐藏标签暴露），再验 V12、V13、V4。
2. 实机确认 V6 后固定 mapper 的价值算法，再接入正式 `CounterPayment`；接入后由总控复核按钮可点击性（`CanClickConfirm`）与提交资格（`CanSubmit`）是否仍被正确区分。
3. 本专项后续文档以本轮报告为准；物资投递专项按任务单在 `spike/lun-stash-delivery` 独立开展，不含任何 UI 专项提交。
