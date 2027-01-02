# 三级/五级物资投递：储物格、目录与周一生命周期调查（编码 B）

> 分支 `spike/lun-stash-delivery`，自正式编码基线 `6e5d40b5afb41a3035074ea2b474f241f19403dc` 创建。总控机制基线 `570eeaa4f15bc4220be7e04a491597af1f2c18cb`。
> 全部为**静态只读分析 + 离线模拟**：未启动游戏/Steam、未部署 DLL、未读写真实存档、未修改正式源码与权威文档。静态结论基于本地 `Assembly-CSharp.dll` SHA-256 `EF911B18…CDE59`（与项目 102-REV2 基线一致）。
> 本报告按任务单第三、十三、十四、十五节组织；原型与实测见 `prototype-report.md`。

## 一、结论摘要

1. **真实储物格 = `HiddenStashHelper` + 原版物品 `dumping_ground_stash`**（内含 8×8 网格容器，需 4 次修理解锁可放物品）。它不在地面时寄存在 `EmporiumEntry.Instance.stashHolderElement`（隐藏窗口），保存时进 `dumpingGroundStashInvJSON`，随原版同一存档文件落盘；**物品是否长期保留取决于它属于哪个容器：放入 `dumping_ground_stash` 的 `contentWindow.child`（GameInventory）内，随该物品被递归保存，场景切换不会丢失**（实机仍需验证，V-S2）。
2. **投入接口**：`DirectoryMaster.Item(id, isOwned:true)` 创建（**未知 ID 会返回占位 dummy 物品而非 null**，必须先 `DirectoryMaster.Has<GameItem>(id)` 校验），再用 `GraphUtils.CanAccept` + `GraphUtils.TryAcceptAll(inventory, item)` 追加；`inventory.Expel(item)` 可撤回。禁止 `TryAcceptAllOrDestroy`（会静默销毁放不下的物品）。
3. **正式投递链路目前只实现了一半**：`ServiceOrder.Stage` 已写 `StashDeliveries`（`DeliverDay = day+3`、`PoolVersion=1`、`Seed`），`ServiceOrder.StageDrop` 已存在并消费待办，但**正式 `LunScheduler` 没有任何代码调用 `StageDrop` 或写入物品**（全仓仅测试调用）。需要编码 A 在周一节点接入。
4. **最稳定的周一节点**：`PlayerStore.SaveGame()` 开头的 `ModHook.FireOnGameSaving`，其触发序列为：`OnEndDayButtonClick → EndNight → BeginDay（StoreStation.StartDay 使 dayCounter++）→ SaveGame（OnGameSaving → 模组 Save() 先 Dawn() 再 TrySave → 原版编码各库存含储物格 → 单文件写盘）`。即"周日睡前存档时"日计数器已经是下周一，模组状态与原版储物格库存**在同一次 `SaveGame` 的同一存档对象、同一文件写入中一起落盘**；同时 `OnWakingUpEarly` 与 `OnGameLoadedLate` 也是同一 `Run/Dawn` 的入口，可作为兜底。**不要**只在 `OnWakingUpEarly` 里投递——那会在夜间存档之后修改内存，必须等下一次保存才能落盘。
5. **现存风险**：① `StageDrop` 硬编码 `PoolVersion == 1`，版本变化后旧待办永久滞留且不产生任何日志；② `Save()` 在 `TrySave` 失败时仍继续原版保存，可能出现"库存已写入、待办未清除"从而下次读档重复投递；③ `TrySave` 失败后目前没有任何补偿；④ 储物格未修复（`IsRepaired=false`）时容器拒绝放入，必须保留待办等待修复。
6. **商品目录真实数值（价格/类别/是否食物/违禁/可堆叠/保质期）无法从 DLL 静态取得**：`LootRegistry` 战利品表与物品定义均来自运行时 ScriptableObject/Addressables 资源。本报告只提供**有静态证据的物品 ID** 与**待编码 A 实机提取清单**，不虚构价格；候选池三档只给框架与待填区间，不是正式设计。

## 二、原版储物格技术调查（回答任务单第十三节 12 项）

| # | 问题 | 结论与依据 | 实机边界 |
|---|---|---|---|
| 1 | 真实类/字段/方法 | `public static class HiddenStashHelper`（`HiddenStashHelper.cs`）：常量 `IDENTIFIER/INVENTORY_ID="dumping_ground_stash"`、`STASH_TAG="HIDDEN_STASH_TAG"`、`REPAIR_COUNT_INT="HIDDEN_STASH_REPAIR_COUNT_INT"`、`LOOTED_TAG`、`GRID_WIDTH=GRID_HEIGHT=8`、`REPAIR_SCRAP_NEEDED=4`；`Ground => EmporiumEntry.Instance.afterhourInventory`（private）；`Holder => EmporiumEntry.Instance.stashHolderElement`（private）；`IsStash/IsInStash/GetRepairs/IsRepaired/InitStash/GetInventory/CanRepair/Repair/OnOpened/Discover/RollDiscovery/OnArriveDumpingGround/Park/ParkForSave/RestoreAfterSave/GetParkedItems/GetAllOwnedItemsWithStash/HasParkedOwnedItem/PlaceOnGround/FindFreePlace/CreateTooltip` | `GetInventory` 为 `stash.contentWindow?.child as GameInventory`（`HiddenStashHelper.cs:123-126`）；容器网格大小来自物品 prefab，常量 8×8 是否等于实际需实机核对（V-S1） |
| 2 | 发现状态读取/保存 | `PlayerStore.dumpingGroundStashFound`（`public bool`，`PlayerStore.cs:505`）由 `HiddenStashHelper.Discover()` 置真；`PlayerStore` 由原版 ES3 整对象序列化，故随原版存档保存；读取方为 `ServiceMenu.Stash(target) => target!=3&&target!=5 || store.dumpingGroundStashFound` 与 `HiddenStashHelper.OnArriveDumpingGround` | 旧档该字段默认 false 属原版语义 |
| 3 | 已发现/未发现/未加载/不可访问区分 | 未发现：`!PlayerStore.Instance.dumpingGroundStashFound`；未加载：`EmporiumEntry.Instance == null` 或在地面/寄存区都找不到 `IsStash` 物品（`OnArriveDumpingGround` 在地面找不到且 Holder 也找不到时会新建一个并以 `force:true` 放地面）；不可访问/不可放：`HiddenStashHelper.IsRepaired(stash)==false`（`InitStash` 把 `inventory.mayInventoryAddItemFunc` 设为 `IsRepaired(stash) && 原规则`，同时 `contentWindow.isLocked = !IsRepaired`） | `Discover()` 非垃圾场时 `Holder.UncheckedAccept(stash)`，是否总能成功仅能实机证实（V-S1） |
| 4 | 实际库存容器及加入接口 | 储物格物品内的 `GameInventory`（`stash.contentWindow.child as GameInventory`），由 `InitStash` 设 `inventory.identifier="dumping_ground_stash"`、`mayInventoryRemoveItemFunc = false`（不能从该容器直接移除物品？见下）、`mayInventoryAddItemFunc` 见上。原版加物品用 `GraphUtils.TryAcceptAllOrDestroy(inventory, item, "hidden stash loot")`（`OnOpened`）；可选接口 `GraphUtils.TryAcceptAll(inv, item)` 返回未放入件数、`GraphUtils.CanAccept(inv, item)` 预检、`GraphUtils.TryAcceptAllMid`；容器 `UncheckedAccept/Expel` | `mayInventoryRemoveItemFunc=false` 的确切交互（玩家能否取出物品）需实机（V-S2）；若玩家无法取出则本需求"不限期免费领取"不成立，必须实机确认（P0） |
| 5 | 容量、格子、堆叠限制 | 容器是网格库存（`GameGridInventory`/`GameInventory`），按物品 `GridShape` 占格；`GRID_WIDTH/HEIGHT=8` 常量（实际网格看 prefab）；容量按格与形状、`CanAccept` 判定，`TryAcceptAll` 最多循环 40 次按槽合并/堆叠（`GraphUtils.TryAcceptAll`）；堆叠上限由物品自身定义（`ItemDirectory`/`GameItem`） | 实际 8×8 与可放格数、哪些物品可堆叠需实机（V-S1） |
| 6 | 原版物品创建与特殊初始化 | `DirectoryMaster.Item(identifier, isOwned:true)`：找不到时**打印警告并返回 `ItemDirectory.CreateEmptyItem(identifier)` 占位物品**（`DirectoryMaster.Item` 246-273 行）；创建后 `GeneralHelper.SetItemOwned(gameItem, isOwned)`、分配 `uniqueId`、`PermitHelper.OnNewItemCreated`。特殊初始化例：`PowerHelper.SetPowerSourceAt(item,24)`（energy_credit）、`ItemFeatureHelper.SetShabby(...)`（module_programmer）、`DirectoryMaster.Item` 后 `StartingPerkContent.CreateUnownedDegradedCassette()` 等；储物格自身 `DirectoryMaster.Item("dumping_ground_stash")` 后由 `InitStash` 挂 `HIDDEN_STASH_TAG`/修理计数 | `unitCount` 与堆叠设置方式（直接赋值 vs 拆分合并方法）需实机对照（V-S3） |
| 7 | 物品身份与持久化 | `GameItem` 有 `uniqueId`（`DirectoryMaster.Item` 在 `uniqueId==0` 时分配 `PlayerStore.Instance.GetUniqueID()`）与 `identifier`；容器内物品随宿主物品被 `PlayerStore.SaveGame` 的 `EncodeSaveItem` 递归编码（`dumpingGroundStashInvJSON = EncodeSaveItem("save_bag", stashHolderElement, stashHolderWindow)`），读档由 `DecodeSavedInventory("hidden stash", dumpingGroundStashInvJSON, stashHolderElement)` 还原（`PlayerStore.cs:1015-1017, 1225`） | 长档 ID 稳定性需实机（V-S2） |
| 8 | 场景切换时容器重建/更新 | `EmporiumEntry` 初始化时 `stashHolderElement = new GameGridInventory(afterhourInventory.width, afterhourInventory.height)`、`stashHolderWindow.Attach/Validate/SetActive(false)`；进入垃圾场 `DumpingGroundLocation.Arrive → HiddenStashHelper.OnArriveDumpingGround()`：若 `Ground` 无储物格，从 `Holder` `Expel` 或新建，再 `PlaceOnGround(force:true)`；离开 `Leave → HiddenStashHelper.Park()` 把储物格从 `Ground` 移回 `Holder`；`TransferAfterhourToInv` 也调用 `Park()`。**储物格物品本身（含其内容容器）随物品整体移动，内容不重建** | 仅实机验证（V-S2） |
| 9 | 原版保存/恢复顺序 | `PlayerStore.SaveGame()`：`ModHook.FireOnGameSaving()` → 编码 `mainInvJSON/backInvJSON/hiddenInvJSON/showcaseInvJSON/soldInvJSON/hireling/vending/trashcan/doc/cassette` → `HiddenStashHelper.ParkForSave()`（记录形状与窗口开启态并把地面储物格移入 Holder）→ `dumpingGroundStashInvJSON = EncodeSaveItem(...stashHolderElement...)` → `RestoreAfterSave()`（移回地面并还原形状/窗口）→ `posterHolder/frontInv/StorePoster` → `WriteSlotFile()`（带历史轮换与失败回滚 `RestoreFromHistory/QuarantineFile`）。读档 `LoadGame()` 解码各库存与 `DecodeSavedInventory("hidden stash", ...)` → `loadingSave=false; AutosaveHelper.OnGameLoaded(); ModHook.FireOnGameLoadedLate()` | 写在**同一存档对象、同一文件**；崩溃/部分写的恢复由原版 `SaveFiles` 轮换承担，属实机（V-S3） |
| 10 | 每日清理/刷新/自动删除风险 | 夜间 `EndNight()` 不直接清空储物格；但 `FindAllNightItems()`（`PlayerStore.cs:2069-2080`）会遍历玩家各窗 + `HiddenStashHelper.GetParkedItems()`（Holder 内全部物品，含储物格内物品），随后调用 `StolenHelper.UpdateStolenItem`（只处理 `STOLEN_TAG`，heat 逐夜递减，不销毁）、`onCycleEnd*SlotItemFunc`、`ChemicalHelper.RunNightlyChemicalSimulation()`（`GetAllItems()+GetParkedItems()`，可能对容器/化学品做模拟）、`MachineFridge.HandleColdFeatureExpiry()`（冷藏/保质期）。`OnOpened` 首次打开（已修复且未 `LOOTED_TAG`）会往储物格塞 4 件初始战利品（`energy_credit`配 24 电、`module_programmer` Shabby、`processed_meat`、`water_ration_small`），若被我们投递物占满会 `TryAcceptAllOrDestroy` 销毁未放入的初始战利品（不影响我们的物品）；`afterhourInventory` 在 `TransferAfterhourToInv` 时被清空的是地面拾荒物（`Expel`），储物格已先 `Park()` 进 Holder 不在其中 | 夜间循环对储物格内具体物品（食物/化学品/耐用品）的影响需实机（V-S4）；**建议 L3/L5 只选非食物、非化学品、非冷藏/无保质期物品** |
| 11 | 与拾荒/任务/其他投递机制冲突 | 普通拾荒池 `ScavHelper.SpawnDumpingGroundLoot()` 用 `ItemSpawner.SpawnFromTableGroup("dumpingGroundTG")`/`LootRegistry.RollGroup`，我们**不使用**它；原版 `OnOpened` 初始战利品与 `OnOpened` 的 `TryAcceptAllOrDestroy` 是唯一往储物格写入的原版代码，仅首次触发；未见其他系统写入 `dumpingGroundStashInvJSON` 或 `stashHolderElement`；`SerpicoStoryline.OnArriveDumpingGround` 只读地面状态，不写储物格 | 其他模组/DLC 物品混入需实机对照（V-S4） |
| 12 | 是否适合长期保存未领取物资 | 设计上适合：物品在自己的网格容器里、随存档持久化、离开垃圾场被 Park 进 Holder 不会丢、修复后可持续追加；`ParkForSave/RestoreAfterSave` 只在保存瞬间移动储物格，不影响内部物品。风险点：`mayInventoryRemoveItemFunc=false` 是否阻止玩家领取（**P0 实机核验**）；`GetParkedItems()` 返回 Holder 子树全部 GameItem（`GraphUtils.FindAllChildrenType<GameItem>`），夜间遍历是否递归到储物格内部物品需实机确认；夜间化学/冷藏模拟可能改变某些物品状态（避免选此类物品） | V-S1/V-S2/V-S4 |

### 2.1 储物格相关真实签名（适配层编译已通过的证据）

`NativeStashTarget`（`tests/spikes/lun-stash-delivery/LunStash.UnityAdapter/NativeStashTarget.cs`）已在本地 102-REV2 程序集上**编译通过（0 警告 0 错误）**，证明下列成员存在且可访问：`PlayerStore.Instance`、`PlayerStore.dumpingGroundStashFound`、`EmporiumEntry.Instance.afterhourInventory`、`EmporiumEntry.Instance.stashHolderElement`、`HiddenStashHelper.IsStash/IsRepaired/GetParkedItems`、`GameItem.contentWindow.child as GameInventory`、`GameItem.parentInventory`、`GameItem.Destroy()`、`DirectoryMaster.Has<GameItem>/Item(string,bool)`、`GraphUtils.CanAccept/TryAcceptAll`、`GameInventory.Expel`、`GeneralHelper`。**编译通过不等于运行期可行**。

## 三、商品目录与候选物资池（任务单第十四节）

### 3.1 数据可获得性（如实说明）

- 物品定义由运行时目录/资源提供（`DirectoryMaster.AddDirectory<T>`、`ItemDirectory : Directory<GameItem>`、`ItemDirectory.CreateEmptyItem` 走 `new GameItemElement(identifier, "Items/itematlas", "unknown")`），本机 `StreamingAssets/aa/catalog.json` 只列出 `Items/*` 图集/地址键（如 `Items/items_food`、`Items/items_medical`、`Items/items_misc`、`Items/items_material`、`Items/items_container` 等），**不含价格/类别/堆叠数值**；战利品表也是 `LootTable : ScriptableObject`（`LootRegistry.vanillaTables` 加载，`dumpingGroundTG` 为地面拾荒池）。
- 因此**无法在离线静态分析中给出真实 `unitValue`、是否食物、是否违禁、可堆叠、保质期**。本报告只列有静态证据的物品 ID，所有数值标注"待编码 A 实机提取"。

### 3.2 静态证据可确认的物品 ID（仅 ID 与出处，不含数值）

以下 ID 来自程序集字符串（`DirectoryMaster.Item("...")` 调用/常量），仅为候选范围；**是否属于非食物/违禁/堆叠未知**，需实机逐项读取：

- 储物格/拾荒相关：`dumping_ground_stash`（储物格本体）、`energy_credit`、`module_programmer`、`processed_meat`、`water_ration_small`（`OnOpened` 初始战利品，L3 明确排除食物 → 不选 `processed_meat`/`water_ration_small`）。
- 杂货/材料类候选（L3 方向，ID 证据见 `DirectoryMaster.Item` 调用统计）：`toilet_paper`、`printer_plastic`、`common_electronic`、`metal_ingot`、`steel_sheet`、`common_ore`、`scrap_metal`、`nuts_metal`、`packet_red_cigarette`、`caffeine_pill`、`smelling_salt`、`bottled_water`（水/饮料是否算食物需实机确认）。
- 医疗/治安补给类候选（L5 方向）：`bandage_item`、`hemostatic_bandage_item`、`blood_bag`、`nutrient_tablet`、`phagimycin_pill`、`bicarsole_pill`、`armor_lining`、`small_pistol_ammo_nl`、`gun_part`、`sec_keycard`。
- 明显应排除：`pink_injector`/`green_injector`/`blue_injector`/`red_injector`/`turquoise_injector`/`large_purple_injector`（化学/成瘾品/药品类，D-123 与越级逻辑相关）、`dream_dust`/`fanta_pill`/`dream_cap`/`galaxy_blend`（成瘾品/化学）、任何 `FOOD`/`PROCESSED_FOOD` 类型（L3 禁止食物）。

### 3.3 编码 A 实机提取清单（只读，不启动真实经营）

对每个候选 ID 在隔离存档/调试环境读取并回传表格：`DirectoryMaster.Has<GameItem>(id)`；`DirectoryMaster.Item(id)` 后 `identifier / unitValue / unitCount / IsGameItemType("FOOD"|"PROCESSED_FOOD"|"WATER"|"WATER_RATION"|"NARCOTIC"|"SUBSTANCE"|"MEDICAL"|"HOUSEHOLD_GOOD"|"TOOL"|"MATERIAL"|"SUPPLY_CRATE"|"SECURITY_SUPPLY")`、`IsTag("CONTRABAND_LEVEL_*")`、`GetTagReadonly("STOLEN_TAG")`、堆叠上限、是否带 `onCycleEnd*`/冷藏/保质期/`onOneSecondItemFunc`、`GetAllValues`/市场价来源。产出：真实 ID、显示名（LocHelper）、类别、基础价值、是否食物/违禁、是否特殊任务物品、可堆叠性、保质期/损坏/特殊初始化。

### 3.4 候选组合框架（**候选，非正式决定；O-06/Q-09 R-03 待创作者定稿**）

| 档位 | L3（低价值非食物）建议结构 | L5（高价值治安部物资）建议结构 | 说明 |
|---|---|---|---|
| 保守 | 2 种 × 各 1 件，总价值约 40–70¢ | 1–2 种 × 各 1 件，总价值约 90–140¢ | 价值明显低于一次越级（50¢/级）的返还感 |
| 适中 | 2–3 种 × 各 1–2 件，总价值约 70–120¢ | 2 种 × 1 件，总价值约 150–240¢ | 与 L5 好感 40、V+4 的成本相称 |
| 丰厚 | 3 种 × 各 2 件，总价值约 120–180¢ | 2–3 种 × 1–2 件，总价值约 240–360¢ | 偏高，需评估与 `ContrabandTotal`/晋升③ 的经济关系 |

- 以上**只是待验证区间**：必须在 3.3 提取真实 `unitValue` 后用真实数值重新计算并回填；不得把本表当作正式数值。
- 约束：L3 不含食物、不走 `ScavHelper.SpawnDumpingGroundLoot` 拾荒池；L5 独立池；两池均不含成瘾品/化学/任务物品/可损坏或保质期物品；`Seed` 确定生成，同 `kind+PoolVersion+Seed` 结果稳定。

## 四、周一投递时机（任务单第十五节）

### 4.1 实际生命周期调用顺序（静态证据）

```text
玩家点"结束营业/睡觉" EndOfDayUIManager.OnEndDayButtonClick
  └─ StoreShutterButton.ForceImmediateClose(); storeState=MORNING; CloseAllUI()
     └─ PlayerStore.EndNight()
         ├─ ModHook.FireOnGoingSleepEarly()         ← 模组 LunScheduler.Close() → Run(null,true)
         ├─ (存档/夜间账单/保险等原版处理)
         ├─ ModHook.FireOnHandlingNightlyServicesEarly() ← 模组 EvidenceNight（仅证据消除）
         ├─ (其他夜间服务、DLC 助手、FindAllNightItems 夜物品循环、ChemicalHelper 夜间模拟等)
         └─ ModHook.FireOnHandlingNightlyServicesLate()
     └─ storeClientManager.OnDayEnd(); storeState=MORNING
     └─ PlayerStore.BeginDay() → StoreStation.StartDay()  ← dayCounter++ （日期在这里变成"下一天"）
     └─ PlayerStore.SaveGame()
         ├─ ModHook.FireOnGameSaving()             ← 模组 Save()：先 Dawn()/Run(null,false) 再 TrySave(state)
         ├─ 原版 EncodeSaveItem(main/back/hidden/showcase/sold/...)
         ├─ HiddenStashHelper.ParkForSave() → EncodeSaveItem(dumpingGroundStashInvJSON = stashHolder)
         ├─ HiddenStashHelper.RestoreAfterSave()
         ├─ frontInv / StorePoster ...
         └─ WriteSlotFile()（历史轮换/失败恢复）
  (黑屏回调结束)
     └─ StartOfDayUIManager.OpenUI()
         ├─ ModHook.FireOnWakingUpEarly()          ← 模组 Dawn() → Run(null,false)
         ├─ ShowMorningReport()
         └─ ModHook.FireOnWakingUpLate()           ← 模组 Riot
（读档）
  PlayerStore.LoadGame() → 解码各库存含 "hidden stash"(stashHolder)
     → loadingSave=false; AutosaveHelper.OnGameLoaded(); ModHook.FireOnGameLoadedLate() ← 模组 Dawn() → Run(null,false)
（开店）
  PlayerStore.OnShutterOpened() → CheckCrime(); SoldItem.HandleSoldItem(); storeClientManager.GenerateClient()
     → Generate 内依次触发 OnGenerateCustomerVeryEarly/Early/Normal/Late/VeryLate
（调试跳日）
  LunScheduler.Jump(day) → StoreStation.dayCounter = day; Dawn() → Run(null,false)
```

### 4.2 候选投递节点比较

| 节点 | 调用点 | 优点 | 缺点/风险 | 结论 |
|---|---|---|---|---|
| A. `OnGameSaving`（模组 `Save()` 内 `Dawn()`） | `PlayerStore.SaveGame` 开头 | 日计数器已是"下周一"；**原版储物格库存编码紧随其后、同一文件写入**；手动保存/自动保存/夜间保存天然覆盖；失败可补偿 | 保存路径上执行写物需保持幂等与低耗时；若 `TrySave` 失败需回滚物品 | **推荐主节点**（无需新节点，直接复用 `Dawn/Run`） |
| B. `OnWakingUpEarly`（现有 `Dawn`） | `StartOfDayUIManager.OpenUI` | 玩家可见前完成；`EmporiumEntry` 已就绪 | 在夜间 `SaveGame` **之后**执行 → 本次投递只在内存，必须等下一次保存才落盘；若玩家直接强退，重载后重放（不重复但玩家可能看到物品"消失"） | 保留为兜底（同一 `Dawn` 入口天然具备） |
| C. `OnGameLoadedLate`（现有 `Dawn`） | `PlayerStore.LoadGame` 末尾 | 读档后立即补投遗留待办（旧档/失败重试/池版本恢复后） | 同上只在内存，需下次保存；读档瞬间写物需确保 `EmporiumEntry`/`stashHolder` 已解码（静态看是） | 保留为兜底（同一 `Dawn`） |
| D. `OnGenerateCustomerEarly/Normal`（开店） | `PlayerStore.OnShutterOpened → GenerateClient` | 一定在开门前 | 若玩家整天不开门就不投递（违背"周一投递"）；且 `Hide` 延迟到开门才出现 | **不采用** |
| E. `OnShutterOpenedEarly` | 开店 | 语义"开门前" | 同上：未开门不投递 | 不采用 |

**推荐：A 为主（同一次 `SaveGame` 原子落盘），B/C 为同一 `Dawn()` 的自然兜底；不新增钩子、不改原版。**

### 4.3 逐项评估任务单要求的异常场景

| 场景 | 行为 | 结论/风险 |
|---|---|---|
| 周一首次进入游戏（读档） | `OnGameLoadedLate → Dawn`：若待办仍在（旧档/上次未成功）则投递到内存；`OnWakingUpEarly` 再次 `Dawn` 为幂等 | 稳定；需下一次保存落盘 |
| 周一未正常开门 | 投递发生在夜间 `SaveGame`/晨起 `Dawn`，与开门无关 | 稳定 |
| 周一直接跳日（调试 `Jump`） | `Jump` 改 `dayCounter` 后调用 `Dawn()` → 到期条件 `DeliverDay <= day` 成立 | 稳定 |
| 周一载入旧档 | `OnGameLoadedLate → Dawn` 补投 | 稳定（内存） |
| 投递过程中退出 | 若在 `SaveGame` 前：两处都未落盘 → 重放；若在 `SaveGame` 写文件中失败：原版 `SaveFiles` 回滚存档文件 | 需 V-S3 实机 |
| 容器暂未初始化 | 状态机：`EmporiumEntry==null` 或找不到储物格 → `NotLoaded`，保留待办不扣不生成 | 由适配层 `Probe()` 保证 |
| 物品已加入但待办尚未清除 | 仅当 `StageDrop` 的 `append` 返回 true 才 `Remove(due)`（正式代码）；失败不会移除 | 正式代码已保证；本轮测试覆盖 |
| 待办已清除但实际物品未保存 | 发生在非原子窗口（`TrySave` 成功写内存但 `SaveGame` 后续写盘失败/崩溃） | 需 V-S3；建议依赖 `SaveGame` 单文件 + 补偿 |
| 同一游戏日重复调用 | `Stage` 时 `Available` 阻止同 kind 新待办；`StageDrop` 成功即移除；幂等 | 已测 |
| 多个待办同时到期 | 循环 `L3`→`L5`，同 kind 多条逐条处理；一条失败不影响另一条 | 已测 |
| 跨周未领取物资 | 已投递物品在储物格内不被清理（静态）；后续新投递只追加 | 需 V-S4 实机 |
| 场景切换造成库存重建 | 储物格物品整体在 `Ground`↔`Holder` 之间移动，内部容器不重建 | 需 V-S2 实机 |

### 4.4 保存事务一致性评估与候选恢复方案

**事实**：模组状态在 `OnGameSaving` 中写入当前存档对象内存（`backend.Set(ModDataNamespace,"lun_state_v1",json)`，`LunStateService.TrySave` 明确注释"仅写入内存 modData，待游戏保存流程落盘"），原版随后在同一 `SaveGame` 中编码全部库存（含 `dumpingGroundStashInvJSON`）并一次 `WriteSlotFile()`。因此 **`Dawn` 在 `SaveGame` 内执行时，状态与库存同属一次存档写入**——这是可保证一致性的关键设计。

**不能保证的窗口**：
1. `Save()` 中 `TrySave` 失败（返回 false，只 Error 日志）而原版继续保存 → 库存含新物品、模组状态仍是旧 JSON（待办仍在）→ 下次读档再投一次 → **物品重复**。
2. 投递在 `OnWakingUpEarly`/`OnGameLoadedLate` 执行后、下一次保存前强退 → 两处都未落盘，重载后重放（不重复、不丢失，但玩家可能观察到物品被"退回"）。
3. `Dawn` 内先改状态后写物品时若物品写入中途失败（适配层抛异常）→ 状态副本未提交则无影响（`StageDrop` 仅 append 成功才移除）；但若适配层未回滚已加入实例 → **残留部分物品且待办仍在** → 下次重复。故适配层必须自行回滚（`NativeStashTarget.Rollback` 已实现思路）。

**候选恢复方案（独立评估，未擅自定稿）**：

| 方案 | 做法 | 能否消除重复 | 是否需改正式字段/源码 | 评估 |
|---|---|---|---|---|
| S0 无保护（现状若直接接 `OnWakingUpEarly`） | 投递即内存改；依赖下次保存 | 否：窗口 1 会重复；窗口 3 残留 | 否 | **不推荐** |
| S1 回调补偿（**推荐候选，最小改动**） | 主节点用 `OnGameSaving`：`Save()` 中 `Dawn()` 投递成功后立即 `TrySave`；**若 `TrySave` 返回 false，用 runner 提供的 `onAppliedItems` 回滚本批已加入储物格实例**（`inventory.Expel(item)+item.Destroy()`），保持待办 | 是（窗口 1/3 均被补偿；窗口 2 本就重放） | 否（仅改模组 `Save()` 错误分支行为，不改正式字段；需编码 A 实现并总控复核） | 推荐 |
| S2 新增已投递指纹字段（如 `stashDeliveries[].deliveredDay/deliveredSeed` 或 `stashDropLog`） | 投递前先写"已投递标记"随状态保存；读档发现标记存在但物品已部分被玩家取走时无法安全判断…… | 可覆盖窗口 1，但若"库存未落盘"会误判为已投递而丢失 | **是（新增正式字段，本轮禁止）** | 仅作为备选，需总控/创作者裁决 |
| S3 存储顺序调整（先写状态后写物品） | 不可行：同一 `SaveGame` 内原版库存编码顺序固定，模组无法在其后插入 | — | 需改原版流程 | 不采用 |
| S4 读档时按库存内容启发式比对 | 若储物格里已有计划清单的物品就跳过 | 否：玩家可能已取走或本来就持有同 ID 物品，误判高 | 否 | 不采用 |

**结论**：在现有正式字段下，**S1（主节点 `OnGameSaving` + `TrySave` 失败回滚本批实例）** 能以最小改动避免重复与残留；S2 需新增字段且存在"状态已存、物品未存→丢失"的反向风险，需总控评估后再定。漏投后的补发规则未确认——本报告不设定；现有 `DeliverDay <= day` 语义意味着逾期未投会顺延到下一次 `Dawn`（候选行为，待创作者裁决）。

### 4.5 现有正式源码需要的最小调整建议（供总控/编码 A）

1. `LunScheduler.Run(null,false)`（`Dawn` 路径）在状态 tick 之后增加：`StashDeliveryRunner.Run(...)`，使用 `Change(token, ...)` 提交；`commit` 必须走现有 `TryMutate` 事务（把 `working` 作为 mutate 结果复制到正式状态，而不是替换引用）。
2. `LunScheduler.Save()`：捕获 `Dawn()` 返回已加入实例清单；`service.TrySave` 失败时调用适配层回滚这些实例。
3. `ServiceOrder.StageDrop`：`PoolVersion==1` 硬编码需改为"由注入的池版本判定"或至少对不支持版本记录日志（否则 v2 待办永久沉默滞留）。**属正式源码修改，不在本轮权限内。**
4. 适配层注入时机：`Main` 初始化时构造 `NativeStashTarget` 与正式池实现（真实池未定稿前可为空实现 → 不投递、保留待办）。

## 五、给编码 A 的最小实机核验清单（隔离槽、关云同步、先备份；本清单不授权我方执行）

| 编号 | 核验项 | 通过判据 | 优先级 |
|---|---|---|---|
| V-S1 | 用复制/调试方式取得已发现且已修复的储物格，读取 `stash.contentWindow.child as GameInventory` 的实际网格尺寸、`mayInventoryAddItemFunc`、`mayInventoryRemoveItemFunc` | 能放入 `DirectoryMaster.Item` 生成的非食物物品；确认玩家**能否把物品取出**（`mayInventoryRemoveItemFunc=false` 是否为只读禁取，若不能取出则需立即上报——直接影响"免费领取"需求） | P0 |
| V-S2 | 放入 1–2 件测试物品 → 走到垃圾场打开储物格 → 离开 → 手动保存 → 退出重进 → 再进垃圾场 | 物品仍在、可看到、可取出或按 V-S1 结论；`Park/ParkForSave/RestoreAfterSave` 全过程不丢不复制 | P0 |
| V-S3 | 在周一夜间保存与读档路径分别触发投递（含 `TrySave` 强制失败的注入测试），检查状态与库存是否一致 | 正常路径两者一致；`TrySave` 失败时库存被回滚且待办保留，下次重试只投一次 | P0 |
| V-S4 | 投递后连续过夜 ≥ 7 天（跨周、不清查/清查各一轮），每天检查 | 物品无丢失、无变质、无被夜间模拟删除；内部清查不删除待办/已投递物；死亡终止只清未投递待办 | P1 |
| V-S5 | 库存已满/剩余空间不足/储物格未修复/储物格未发现/未加载 各情形运行 | 不扣费、不丢待办、不残留半批物品、无异常日志 | P1 |
| V-S6 | 旧档（无 `stashDeliveries` 字段）载入并投递 | 按空列表处理，不报错；新受理后可正常投递 | P1 |
| V-S7 | 同物品堆叠/拆并、`PoolVersion` 变化、`Seed` 相同重放 | 同种子结果一致；版本不支持时保留待办并记录日志（不静默丢弃） | P2 |

## 六、与 `spike/lun-donation-ui`、正式文档的关系

- 本专项分支仅包含 `tests/spikes/lun-stash-delivery/` 与 `tests/reports/lun-stash-delivery/`；未混入 UI 专项任何提交，未修改 `src/PlotExpansion/`、共享测试入口、总控/剧情文档。
- 本报告结论用于总控 O-06 裁决参考；商品池与经济数值均未定稿，禁止当作正式决定。

## 七、提交总控复核

### 已完成及验证结果

- 储物格 12 项技术调查全部给出类/方法/字段级依据（见第二节），并明确区分静态结论与需实机验证项。
- 生命周期顺序（EndNight→BeginDay→SaveGame→OpenUI→Load）逐点核对（第四节），比较 5 个候选投递节点并推荐：主节点 `OnGameSaving`（`Save()` 内 `Dawn()`），兜底 `OnWakingUpEarly`/`OnGameLoadedLate`（同一 `Dawn` 入口），不采用开店钩子。
- 离线原型与测试：27 项通过 / 0 失败 / 147 断言，退出码 0；正式 Core 源码（`LunState.cs`/`LunStateCodec.cs`/`ServiceOrder.cs`/`LunRules.cs` 等）只读链接、真实 `StageDrop` 与编码器实测；Unity 适配草案仅编译校验 0 警告 0 错误（未部署、未运行）。详见 `prototype-report.md`。
- 重要发现：① 正式 `StageDrop` 硬编码 `PoolVersion==1`，其他版本待办被静默留在列表（无日志）；② `DirectoryMaster.Item` 对未知 ID 返回占位 dummy 物品，必须先 `Has`；③ 模组 `Save()` 在 `TrySave` 失败时仍让原版继续保存，存在"库存已写、待办未清"的重复窗口；④ `ServiceOrder` 目前无生产调用方。

### 未解决的技术问题

1. 储物格实际网格大小、`mayInventoryRemoveItemFunc=false` 对玩家取物的确切影响（P0）。
2. `GetParkedItems()`/夜间化学与冷藏模拟是否递归处理储物格内部物品、是否改变其状态（P1）。
3. 池版本迁移策略（v2 待办如何处置：迁移、丢弃并告知、还是阻止 v1 池更新）需总控/创作者决定；当前原型仅记录并保留待办。
4. 漏投补发规则未确认；当前 `DeliverDay <= day` 会在下次 `Dawn` 顺延投递（候选行为）。
5. 商品池真实数值缺失，需编码 A 按 3.3 提取后由创作者定稿。

### 等待创作者裁决的事项

- 三级/五级物资池的具体商品、数量、概率、总价值（O-06 / Q-09 R-03）——本轮只给候选框架与待验证区间，未定稿。
- 逾期（周一未成功投递）后补发/顺延/取消的选择。
- 物资池版本变化后的旧待办处理方式（保留到支持、按新池重投、或通知后丢弃）。
- 若 V-S1 发现玩家无法从储物格取出物品，需决定是否要求编码 A 额外处理（超出本轮技术范围）。

### 与其他窗口的接口依赖

- **编码 A**：① 实现真实 `IStashDeliveryTarget`（草案 `NativeStashTarget` 已编译通过，需实机验证并完善原子回滚/异常隔离）；② 实现真实 `IStashPoolSource`（待创作者定稿池内容）；③ 在 `LunScheduler.Run(null,false)` 接入 `StashDeliveryRunner`，走现有 `TryMutate` 事务；④ 在 `LunScheduler.Save()` 的 `TrySave` 失败分支做回滚补偿；⑤ 处理 `ServiceOrder.StageDrop` 的 `PoolVersion==1` 硬编码（正式源码修改）；⑥ 按 V-S1–V-S7 实机核验。
- **总控**：复核本报告与原型；裁决 S1/S2 方案与池版本策略；确认 `ServiceOrder.StageDrop` 是否需要扩展；把关后续正式源码修改（本轮不改 `src/`）。
- **剧情窗口**：本轮无对白变更；投递/领取按 D-125 无提示无纸条，未改动剧情文件。

### 下一阶段建议

1. 编码 A 先做 V-S1（储物格可用性与玩家能否取物），这是整个需求的前提；再做 V-S3 保存一致性。
2. 同步推进 3.3 商品提取，回填候选池真实数值后交创作者定稿。
3. 总控复核本报告后决定 S1 是否直接纳入正式接入、以及 `StageDrop` 版本策略的正式修改。
