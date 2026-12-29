# S-09-A · 102-REV2 · 2026-12-30

[柜台日志](purchase.txt)。基于 2be8b6c，在[批次构建](../m3-schedule/final.md)中选择 purchase，本地指定测试槽和 runId，载入该档 D1。仅在 P0_BATCH 编译。开店一次，跳日并让目标访客优先，D11 原版生成，后续用原版工厂和 M3 调度器在同一营业场景依次生成。不是自然日推进。用 GraphUtils 摆至实际柜台及 Expel 取下，非玩家鼠标拖回背包。

## 失败与修复

1. 00B16F889986 首轮 D11 拒售有效，但只追加观察回调，原版仍启动盘查对白。测试主动遣散触发 DismissCurrentClient → InterruptDialog → ExecuteEndAction → SecurityDialogOnContrabandOnCounter → ContrabandHelper.StartInspection，访客已清空，0x55 附近 NullReferenceException。立即退出，测试槽文件未更新。没有罚款或逮捕证据，不能证明入口无副作用。
2. CompleteSecClient 把检查追加在 onItemAddedToWeighted、onItemAddedToClient、OnItemAddedToShowcase。DD0A16E5115B 只隔离当前客的探针样品，D11 正常离开，D12 首件成交。第二件测试 ID bandage 无效，中止。按原版注册名修为 bandage_item。
3. 4FF863F9A786 复测四日均通过。每次用真实双标签 MEDICAL + NARCOTIC 的 fanta_pill，同帧摆放后调用 SellItemFromTable，取下重摆再走批量 SellMultiple 和议价 TrySellItem。八次均拒收，仍在台上，购买回调 0，现金、预算、原版成瘾、好感及 mask 不变。对照 nurseMinor2 的拒收名单不变。D11/16/23 各一次意图，D12 占位拒收对白启动一次，后续咖啡因片与绷带实售，现金 550→562→571，预算 100→88→79，好感只增 10。D23 手动调用关店处理后定白，D26 快照白线 0 级好感 10。普通顾客完整实售、修改实际议价条件、真实盘查、D12 四组合的实机跨日读回未验证。

## 接入建议

在目标实例进店前用 clientBlackIdList，IsClientBuyingThisItem 先查 IsClientRefusingItem，优先于通用标签。单件与批量路径均先 TryReinspectBeforeSale，再由 CanSellThisItem 重查。PlayerStore.SellItem 本身不兜底，先改预算再 OnItemBought，禁止在 BindTrade 回滚。SellAllItemFromTable 旧接口仅检查当前选中件，静态未见原版直接调用，禁止借它处理混放。正式接入还需门控触发后的其他交易、按铃与离场，避免中断原版带处罚的对白。不得全局停用治安部检查。

`pwsh -File scripts/Test-VisitLog.ps1 tests/reports/s09-s08/purchase.txt -VisitsOnly` 检查四日拒售。完整日志加载及四日通过，两个 yes 占位项归因未明。历史精灵和 retired_farmer 提示单列。回归脚本新增五例含篡改与缺证，合计 44 项。
