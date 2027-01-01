# 晋升中断与 O-24 增量复核

## 跨进程续播实机

后续增量，取代下文 D68、D75 仅离线的证据状态。游戏 102-REV2，代码基线 3dfdd7f，临时探针 SHA256 7431E89CEF1DF805D0469A07177271676DD4314D8196057B9CA28966DDC2D7DB。批前整目录 VERIFIED_IDENTICAL，Steam AC Launch 为 Sync Disabled。[两进程日志](cut68-75.txt)中 opening-index 为运行中实际观测的当前对话节点，从零开始。未改逐字稿。

| 进程与阶段 | 结果 |
|---|---|
| 载入 D62 原生保存 | 4 级、80 好感、已付 15、已播 3、评查日 62、低药效已清。模拟追加 D63 ⑤达成。 |
| 跳到 D68 实际开店 | 续播③④，批次 12，预算 257，无二次支付。节点 0–8 已播仍为 3，进入预警节点 9 变为 15，随即强离。 |
| 原生睡眠后 D69 | 存档中⑤仍为 earned、日期 63。退出游戏，下一进程从游戏菜单载入，核对通过。 |
| 跳到 D75 实际开店 | 批次 16，仅⑤。4→5 级、80→100 好感、预算 312。节点 0–9 已播 15，预警节点 10 变为 31，购买需求节点 11 保持 31。 |
| D75 收尾及 D76 | 游戏内 StoreBell.OnClick 进入近况，选择末项离场。原生睡眠后核对存档，前五项 done 日期为 29/36/54/57/63，已播 31，最后开场 75，评查日仍为 62。 |

两次均插入原版房东工厂实例，伦离场后仍不能关闸，移除该夹具后可关闸。未操作真实房东剧情。D68 未继续购买，D75 未实售。日期由探针跳转，周五开场和对话由游戏驱动，未覆盖连续自然经营、实际委托交货、物理鼠标点击柜铃、评查执行或逐字视觉验收。D76 为读盘检查。

以 966c1a3 和总控 dad923c 为基线。修正 843cb5a。测试入口仅在 P0_BATCH 且槽及 runId 完整匹配 interrupt966 时使用。原版 102-REV2。

## 静态核验和修正

原来购买需求开始才确认晋升，预警阶段中断会重播。PlayerStore.DismissCurrentClient 先处理 OnDismiss，再调用 InterruptDialog（IL_00fb），后者也执行当前句 ExecuteEndAction（IL_0031）。因此既不能用当前句开始，也不能单凭 endAction 证明已读完。现在每个模块最后一句的后继开始时才确认。晋升在预警开始或无预警的购买需求开始时确认。感谢、越级追加、低药效各自确认。D29 用请求开始确认低药效。D-91 在报级后进入介绍时排程，O-17 在回白感谢后排程，重复回调不改已有日期。

手动 GetManualSaveBlockReason 和自动 TickDue 均检查未结束状态，FindUnsettledReason 检查柜台、对白、暂停对白和队列。PlayerStore.SaveGame 调用 FireOnGameSaving。支付更新当局状态，未额外写盘。若退出前没有合法保存，重载回到旧快照，不能保证保留内存奖励。已支付未确认且完成保存则续播整批，暂缓新贡献。未做逐句游标。异常退出、场景强切未做破坏性实测。

## 实机与替身边界

[D61 实机节选](cut61.txt)。项目测试档 D59 跳到 D61，维稳为 skipped。用夹具设定①②已播、③④达成和低药效待播，原版房东工厂实例插队，非自然同日生成。两种队序均不能关闸，重复生成后伦仅一位。支付从 2 级、40 好感升到 4 级、80 好感，预算 267。柜台手动及自动保存均受阻。进入首个功能介绍后低药效已消费，已播仍为 3，已兑现为 15，评查排在 D62。此时强离，房东仍在队，关闸仍受限。移除探针房东后限制解除，关店后才观察到两种保存检查均放行。原版睡眠过日至 D62。

[D62 独立进程读回及后续离线回放](cut62-replay.txt)。从 D62 游戏存档副本仅提取 plot_expansion_lun:lun_state_v1 对应的解转义 JSON，在仓库根目录将该字符串通过标准输入传给 `dotnet run --project tests/PlotExpansion.Tests -c Release -- --replay-cut62`。不传整档。返回 2 表示缺样本或前置不符，1 表示回放失败，0 通过。落盘保留 29/36/54/57、4 级、80 好感和评查日。内存追加 D63 ⑤，按 FridayText 展开并模拟后继开始。D68 进入预警才从 3 到 15，模拟强离、编解码后 D75 仅兑现⑤，5 级、100 好感，预警时到 31，评查未重复安排。未模拟评查本身执行。游戏重启停在选档前，后续桌面控制通道不可用，未取得 D68/75 游戏演出证据。

## 离线回归及安全

核心 50150 通过，0 失败。单项及双项支付后、事件中、报级后、预警及购买、连续中断、同日重入、回拨、旧回调、D61 短访插队见 Interruptions.cs。无中断续播时 D75 清新账，旧批一次或两次中断后分别 D82、D89 清账。预警与购买为同一确认边界之后的状态断言。

O-24 合法历史 3–6 项已付未播只在副本计算分组需 2–3 次，未迁移、未新增对白。等级矛盾、已播越界、日期缺失独立构造。上述七类在模拟存储均阻止写回、保留原文，跨槽和原槽新 runId 可正常保存，旧令牌不可写。历史回顾范围仍待创作者决定。

批前备份已校验，临时 DLL SHA256 7964A50E24429086B33B39DF383EA338E27B1D599E31A84F50E437CB2CF21AB9。游戏已退出，原 DLL 已还原并核对 SHA256 5363BDD4E2BB00E1C8AF9C6732CDE1694575DD542067F9845AF1CC5495B851D3。其他 13 个槽文件与备份一致。保留项目测试槽，未上传整档、令牌或玩家标识。未执行真实处罚。

## P1

最终 Release 编译 0 警告、0 错误，跳过安装，SHA256 48E5B7951FE491BFFD4678C97F0E7B0302C222923E47F97A05D1DB27346E069A，无 InterruptSample、StartBatch、P0Test 标记。核心 50165 通过、0 失败，日志 39 通过，D62 离线回放再通过。以下改动未部署到游戏。

### 交易与关闸

- 静态检查。StoreClientList.AddScavGeneralStock 在 IL_0769 调 RNG.Roll(10)，命中后上架 pure_white_injector。StoreClientListSupplier.AddScavMedStock 在 IL_0090 也有该药的随机分支。ExchangeList.DreamDustBarter 中 dream_dust 是交易条件，不能据此证明玩家取得梦尘。没有自然库存和成交凭据。
- 单件 SellItemFromTable 先 TryReinspectBeforeSale 再判断可售。议价 OnSellAllClick 和 OnConfirmPanelYes 汇入 SellMultiple，逐件重检再 SellItem。SellItem 先扣买家预算，在 IL_007c 发 OnItemBought，IL_008a 才写现金。模组去重只能约束自身回调，不能替原版证明第二次现金提交不存在。StoreBell.RingBell 检查 IsClientDimissable，随后 TryPlayerDismissCurrentClient 才到 tryInterceptDismiss。
- 旧实现仅 D21 离场主动断开交易。D12/16 当日若迟到回调携带新实物，原去重集合不足以拒绝。现三日均在 OnDismiss 关闭收件，再按日期和会话清理，D21 仍以此前已生效的原版成瘾值分线。离线逐日检查新实物、重复、二次离场、离场后的旧实物和新实物，共 15 项。尚无真实竞态复现。
- 原版遣散在 IL_006d 清当前买家，再于 IL_00fb 中断对白。因此当前人物检查可以拦住这条强离路径的迟到 endAction。未覆盖柜台人物仍在的其他中断。关闸多人证据限上文两个排位和强离。尚缺实体柜铃、正常房东接待、异常队列跨档、完整普通客实售、自然备货重摆、议价竞争和 D21 实售后强离。D26 上缴仍是演示菜单，购买加私留至 5 只有规则测试，D29 低药效后继实际播放未验。

### 暴乱冲突与维稳

原版 Assembly-CSharp SHA256 EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59。HandleLowerLevel 先调用 CanFactionQueueOperation("FACTION_LOWER_LEVEL")，同时检查活动和预排。直接 ActivateEvent 绕过此处。Riot 工厂调用 InitNormalEvent，未调用 InitOperation，不能从返回实例推断势力。IsEventCompatible 检查活动事件的排斥名单，当前 IsEventCompatiblePreCheck 恒真。增加活动下层区行动检查，保留任意势力预排时避让的既有策略。GetActiveEvents 会执行原版优先级排序。静态调用点未发现原版下层区工厂主动设置势力标记，同势力用例为防御性夹具，不能证明其自然出现。

在仓库根目录以本地游戏目录设置 GAME_DIR，构建 Release 后运行 `pwsh -NoProfile -File tests/Test-RiotConflict.ps1`。独立进程构造原版 StoreEventManager 和 StoreEvent，调用正式 DLL 的 RiotConflict。仅使用目标标识 ll_riot，封锁为模拟参数，无原版激活、无写档。11 项通过。放行空场、冷却归零、活动异势力、预排普通事件。阻止封锁、已有同名活动、剩余冷却、活动互斥、活动同势力、预排同名和预排势力。检查活动及预排对象和冷却保持。保留[此前实际日切但未开店证据](roll112.txt)。D56 送达、D57–59 开店及 D61 两种结果仍只有规则和夹具覆盖，未完成连续实机经营。
