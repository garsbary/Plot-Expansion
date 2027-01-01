# 伦警官分项复核与编码交接

> 历史交接与验证记录。芬太片、预警、求助和台词状态以 [D-113–120](len-offers-services.md) 为准，O-19 已关闭。

## 当前复核 · b911ff9

> **创作者后续修订 D-105**　以下 11 点仅描述 b911ff9 旧规则。若各笔成交仍有效，三次各 +1，D26 两支纳洛通合计 +1，新预期为 4。再加一次合格私留上缴才到 5。必须复跑交易链及按新档位重测 D26 购买、越界、清查预测，不再用旧样本要求新增 D29 三档演出。剧情分支已更新至 6414710，失败短访一致，无暴乱兼容措辞仍为候选。

[编码分支提交](https://github.com/garsbary/Plot-Expansion/commit/b911ff9e73500362e9e129d829bc3f979bf4cb37) 对照总控 da4361f、剧情 6414710。认可定向证据和状态设计方向，暂不合并或整体验收。总控在独立导出副本运行 tests/Test-VisitLogCases.ps1 -WithCore，日志 39 项，核心 17074 通过、0 失败。以下补充实验未计入原套件。实机证据来自编码窗口，总控未启动游戏。

### 先修复的两项问题

1. **缺日导致无关晋升持续冻结。** [PromotionWindow.cs](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/src/PlotExpansion/Core/PromotionWindow.cs#L9-L10) 的 Holding 包含 unknown，Boundary 只能推进 request 或 violation，Open 在冻结时不释放任何贡献。总控独立复现：白线空档 D54 开场确认后③达成，D56 送达，只有 D57 和 D59 关店证据，保存重载后 D62 交⑤、D63 举报④。D68、75、82 每次开场批次均 0，警衔及好感均 0，③④⑤一直 earned。缺证时不得假定⑥成功或失败，但也不能永久阻断其他贡献。建议将⑥疑义独立保存，增加可复核及恢复入口。确切放行时点待裁定，禁止默判短访或补发⑥。
2. **无 earned 时警衔一致性漏检。** [Valid](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/src/PlotExpansion/Core/PromotionWindow.cs#L12-L26) 仅循环到 earned 时校验警衔。旧档样本仅① done，已播位 1，实际等级 1，好感 20。去掉本批七个新增字段读回正常，历史未知，D54 批次 0，无重付。仅把 rank 改成 5 仍被 TryDeserialize 接受，可能提前开放服务。另删 reportedMask 且无可信单项待播时正确拒读。要求对所有正式读写路径校验 rank=min(5,done 数)，歧义保留原文、诊断并禁止破坏性回写，不能靠重发奖励修正。补调试样本与真实旧档的兼容验证。

### 四项裁定与证据边界

- **O-19 可达性**。[样本 E](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/tests/reports/m3-schedule/reach.md) 与[交易日志](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/tests/reports/m3-schedule/reach-max.txt) 从 0 起，D12、16、21 梦尘单价 33，件数 3、2、3，余预算 1、28、1，成瘾 3→7→10。D26 两支白针同一购买来源只加 1。D29 排队 11、三档，无需私留或越级。使用跳日、筛选生成物和直接柜台调用，证明交易路径，未证明连续自然备货、完整接待或最高值。静态封顶 12。
- **晋升与旧档**。[延期规则](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/tests/reports/m3-schedule/deferred.md) 保留达成日，earned 未兑现，done 才计级，reportedMask 仅含 done。旧版严格白名单不能承诺降级，回退须用升级前备份。新四位越级历史可读写，真实服务结算尚未接全。旧 done 不追扣也不重付。
- **D54–75**。[实机日志](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/tests/reports/m3-schedule/window.txt) 中③④为模拟达成，D58 真实 SellItem，D60 重启保持 failed/7、0 级、好感 10。D61 实际营业仅巡逻，提示、关闸和离场解除成立，末句完成回调佐证，未逐字截图。感谢、低药效和贡献保留。D68 调用开场得到 batch=12、2 级、好感 50，told=0，不能据此宣称两项已播完。D68 漏接补访至 D75 释放仅离线覆盖。D54 整访漏接当前到 D56 送达才暂存，与规格建议的调度点兜底不同，保留为待协调边界。未补全正常日程、短访打断重入和已排评查共存。
- **D52 暴乱**。同意用模组计划位，在 D56 原版日切后尝试一次，取代旧规格中必须写原版预排的解读。静态核对 102-REV2，ActivateEvent 成功后仍会调用 ApplyCooldown，不能说直接激活没有冷却。IsEventCompatiblePreCheck 在该版恒真，IsEventCompatible 只看活动事件的冲突表，不能代替 CanFactionQueueOperation 的同势力检查。当前对未来任意势力行动都放弃，需加验活跃同势力、无关预排、D52/56 读档、封锁、重复调用、民怨和革命力量、D59 价格恢复与冷却。无暴乱开场占位后仍接卖武器赚钱的句子，需剧情核对。不能强占冲突，维稳日期不动。

[编码侧范围与限制](https://github.com/garsbary/Plot-Expansion/blob/b911ff9/tests/reports/m3-schedule/window.md) 中的真实处罚、强制没收竞争、完整高级服务、毒性死亡和自然连续经营均未验收。探针不进入正式构建。


## 历史复核 · 58bf18c

[关闸与历史](https://github.com/garsbary/Plot-Expansion/blob/58bf18c65c2c46d972c57af5cd6bd22def215df0/tests/reports/m3-schedule/gate.md)、[暴乱及履约](https://github.com/garsbary/Plot-Expansion/blob/58bf18c65c2c46d972c57af5cd6bd22def215df0/tests/reports/m3-schedule/riot.md)、[报级回归](https://github.com/garsbary/Plot-Expansion/blob/58bf18c65c2c46d972c57af5cd6bd22def215df0/tests/reports/m3-schedule/report93.md) 已复核。剧情基线 5af8ad0。权威规则见 [D-96–104](../decisions/decisions.md)，下文旧复核仅保留取证背景。

- D-93/94 正式代码已更新。编码侧报告核心 15628/0、日志 39 通过，含 729 个状态组合。沿用原确认边界，但当前 FridayReport 仅以 done 减 reportedMask，不能接收尚未兑现的贡献。需重测延期、全批消费和新旧档迁移。未遍历新版实机对白。
- 关闸实机跳日分别在 D33、D40 漏接。直接禁止打发会阻断柜铃和拒绝，隔离补丁收紧 CanEndDay 有效。测试调用真实提示和点击方法，未测鼠标渲染。不同日期替身、异常仍在队、退出日历音频异常、晨间其他过日入口和正式包挂接仍需验证。不得把 P0_BATCH、替身或临时事件管理器带入正式构建。
- 四位历史离线 16 组合，隔离槽跨进程实测 15，reportedMask=7、thirdReachedGrey=true，另一槽无隔离键。真实服务结算与正式字段迁移仍待验。O-17 暂行要求修正现有 ThirdReachedGrey 一律排除的判断。
- 暴乱隔离管理器同一实例 D56–58 剩余 3/2/1，D59 移除。左轮 240→360、弹药 20→30、消音器 55 不变，均为原版计价。未证明自然势力日切安全。跳日同队为替身，真实 SellItem 使用构造顾客，未走完整议价。PeaceLab 缺日会悬置，正式实现须区分已证实违规和单纯缺证据。⑤履约真实扣物并入账 278，开场顺序仍为模拟。
- O-19 复核 102-REV2。CreateOfficerLunShot 预算 100、麻醉品回调 +1；CreateOfficerLunBackOnDuty 预算 94、符合条件的麻醉品 +2；LunScheduler.Medical 预算 100、逐件 +1。BindTrade 按实物引用去重，只有好感限一次。早期回放 D16 两不同实例 0→2→4。示例 D12 一件、D16 两件、D21 两件共 7，D26 购买和私留上缴各有效一次可到 9。此为可达条件，尚未证明连续合法实售。测试需核来源、可负担价格、件数、有效性、毒性、回调与存读档。不得因探针注入三档即宣布自然可达。
- D-97 原版对非 isAug 的摆放揭假基值 −4，议价路径 −1 不适用。原生检测还看是否已揭示、真实价值等。检查重摆和非原生揭示的标签不符，不重复叠加原生处罚。映射至模组好感的同额规则需标明来源。

## 历史复核 · f6293de（旧建议由上述决定取代）


基线为 [编码 f6293de](https://github.com/garsbary/Plot-Expansion/tree/f6293decbec455644d5cdad38c3f8d0428b5fa3c)、剧情 01d527a、总控 040c0ce、main 570c98d。原版 102-REV2 的 Assembly-CSharp.dll 静态核验，SHA256 EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59。总控未启动游戏。以 [D-92–95、O-21–23](../decisions/decisions.md) 为界，提案不作为正式存档契约。

## 越级服务历史 · O-21

| 方案 | 能力与代价 | 结论 |
|---|---|---|
| A 复用 | 低成本。Visit.ServiceUsed 只覆盖本访，InspectionReplaceArmed、EvidenceRemoveDay、StashDeliveries 记录待处理效果，不能证明历史办理方式。ReportedMask、ThirdReachedGrey、ThanksPending 都没有服务身份 | 无法可靠还原 |
| B 首次成功 | 四项各一位，目标级 2 替换、3 收缴池、4 消证、5 治安部池分开。读取简单，成本集中在成功边界、迁移和回归 | 推荐，尚待批准 |
| C 通用介绍 | 不改档，避免首次或已执行断言，维护成本最低 | 未确认和历史未知时使用 |

建议只在确为越级、资格与支付通过、服务效果或待办和费用一并提交成功时置位。资格、开菜单、不足、取消、失败与回滚均不记。普通服务不置位也不擦除。重复回调须由原交易去重，按位或只保证历史幂等。跨周、升级、回白保留。周五逐项查新增能力，已知未办用首次版，已办仍灰用转正式版，已办现白用回顾版。一级自动预警无此分支。

已安排替换但尚未发生盘查也算办过，不能说已替换成功。物资安排不等于送达，消证预约不等于生效。四位不能重建每一步或永久证明执行。若要描述实际执行，需在替换消耗、对应池到货、消证实际生效另取带来源的证据。旧档缺字段且无法证明历史时须保留未知语义，不能把零默认值当未办证明。需验证缺省、非法值、异常档禁止回写、版本回退与跨槽隔离。

**离线实验**　仅在 git archive 导出副本给 LunState 临时加入整数、LunStateCodec 加白名单和 0–15 严格读取。进程一按位重复写入 16 种组合，灰线 D33 一级序列化到临时 JSON。另一进程读回，改为白线 D61 五级再次往返。16/16 一致，删除字段默认零，−1、16 均拒绝。仅模拟状态变化，未走正式交易、日切、原版存档和游戏重启。

## 重要来访与关闸 · O-22

**原版静态**　PlayerStore.CanEndDay 检查 clientStack 和 currentClientInstance.GetClientBlueprint()，任一 dismissable=false 即阻止。StoreShutterButton.GetTooltip 选择 inte_shutter_cant，营业态 OnClick 同样检查。关开发模式，排除 lockShutterButtonFlag 独立影响。开闸后 OnShutterOpened 生成队列，光有日程不阻止关闸。晨间 StoreBedroll.OnClick 不符合已关店状态，MapUIManager.Sleep 可进入日终界面，但晨间是否可达必须实测。不能保证不会连续错过，保留 D-89。

**风险**　LunVisitor、NightDuty、LunScheduler 当前有显式可打发设置。StoreBell.RingBell、StoreDismissButton.OnClick 在 TryPlayerDismissCurrentClient 之前检查 IsClientDimissable，直接改标志可能阻断柜铃、拒绝及举报。原版检查要求阻塞对象退出队列和当前位，不要求成交。

**优先探针**　先做原版重要客对照、现状、直接改标志三组。若副作用成立，试仅在原本允许关闸且本档当天有真实可推进的伦排队或在场时收紧 CanEndDay，保留原提示、柜铃及其他锁。钩子可用性待验。用档、日、实例匹配，离场按实例释放，多个目标不能提前全放。生成失败不设锁，队列孤儿或被事件阻断时诊断并只撤本模组附加限制，禁止全局强开、删除其他客或伪造完成。

先 D33/D40 连续尝试跳过，再覆盖 D11/12/16/21、D26 起每周五、D29、D36/41、D56 与后续重要事件。测不开店、地图睡眠、开店即关、队中与当前、同日多人、正常/零成交/拒绝/模拟强离、重入、读档、重复生成。记录悬停、实际点击、柜铃、当日结束与次日结果。无正式实例时标待测，替身探针单列。

## 暴乱与维稳 · D-92 / O-23

**原版静态**　OperationListLL.Riot 的 ll_riot 默认持续 1 日、冷却 8、重要度 7，受封锁限制，革命力量 +10、民怨 −40。StoreOperationManager.HandleLowerLevel 调整后民怨 ≥85 才进入该候选路径，另有势力排他、活动/预排、冷却与候选抽取。QueueOperation 经 QueueFuturEvent 延后 4 天，D52 只是目标排队点。StoreEventManager.OnDayStart 处理倒计时与激活，日终递减到期撤销。同 ID 延长、冲突停用和封锁都要实测。原版不能保证指定三天。

WEAPON、AMMUNITION 各 +50，FOOD +30。GameItem.GetCurrentValue 在启用事件计价时按标签累加适用百分比，ComposeStagedValue 还受其他系数、限幅和取整影响。不能承诺成交现金固定乘 1.5。标签定价与任务违规分类分开，特别测改装件、多标签、同品无事件对照。

建议只在隔离探针验证单个目标实例持续三天，避免每日重复触发；核预排和旧档已有事件、D56 同日房东及其他客、封锁、新闻、数值变化、其他行动、主线和 D59 价格恢复。不得全局改工厂、强删冲突或重复发放效果。D57–58 同时涨价和考核，D59 仍考核。若无法隔离，保留原版调度，回报冲突供选择。

D56 请求送达后，D57 首笔至 D59 末笔实售计入，展示、撤单、没收不算。验证 D56/D60 边界、改装件、重复回调、结算前后读档。建议 D56 未送达不白送成功也不判失败，缺经营记录不推定合规。失败作为贡献模块独立前句，感谢后、成功前，零成功亦可播，D61 未接待保留。反馈需可去重，不能挪用成功位。上述异常策略和插入位置待定。

## 编码分支复核

- [原实机报告](https://github.com/garsbary/Plot-Expansion/blob/f6293decbec455644d5cdad38c3f8d0428b5fa3c/tests/reports/m3-schedule/night.md) 支持 D29 错物换药后咖啡因实售、灰线无成交重复铃、D33 承接①并注入④⑤后本访模拟新增③留后批及 D34 评查排程。注入不证明自然进度。总控独立复跑原离线测试 5076 通过、0 失败，保留阶段证据，不整体验收。
- FridayReport 按完成集合减已播，已报等级由已播位数封顶五推导。LunVisitor 到购买需求开始确认冻结批次，不吞开场后新增项。白一级隐藏，灰一级按档位提供入口，仍需核实际服务资格、返回及预警。ThirdReachedGrey 对回白评查的现状不裁决 O-17。补 reportedMask、thirdReachedGrey 游戏跨进程与对话中断重入。
- 原 Lines 到第 4 项才概括，已经播了两短。改为先数整批。重测 64 子集及历史已播组合，⑥③④⑤→⑥，①③④⑤和②③④⑤→③，均只接概括，全批消费。补路线单升、跨级、4→5 含两贡献、2→5、5→5。已有 Rank<=Previous 跳过报级符合新规则。无正式失败反馈证据。
- [S-05](https://github.com/garsbary/Plot-Expansion/blob/f6293decbec455644d5cdad38c3f8d0428b5fa3c/tests/reports/m3-schedule/retirement.md) 保留原相对门槛。⑤真实交付成功提交先于周五冻结则本批，之后含同帧后提交进下批。验证排队后开场前、到期、反复回调、旧档与竞争，模型不能替代自然成功。O-18 不改值。D9 商人有早期货源线索，未证实自然举报成功，O-20 继续开放。
