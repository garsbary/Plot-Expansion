# 伦警官前期与定访交互审查

> [D-121–125 实施与验收](../specs/len-service-acceptance.md)。临柜评价与是否收取分开验证，按 D-124 区分提议、首次成功、越级成功与履约。
> 本轮按 [D-113–120 实施与验证](../specs/len-offers-services.md)。D12/16/21 均可买芬太片，D16 按实购谢药。预警无有效倒计时静默。求助同页，店主只说所选对白。
[当前交接与兼容回归](len-friday-settlement.md) · [决定 D-106–112](../decisions/decisions.md) · [实现规格](len-v0.1-implementation-spec.md)

> D-105 取代原版逐件正增长，见 U-10。旧样本与历史说明保留取证用途，D16 原生 +2 必须限制为本访总计最多 +1。

## 晋升复核

以下旧实现分析只作沿革。现行统一按 D-106–112。

[剧情 01d527a](https://github.com/garsbary/Plot-Expansion/blob/01d527af488678b671250e3538b327d5ca0a1c63/docs/specs/len-dialogue.md) 表内 119 个唯一 ID，D29 七项已选。后续周五草案的末件规则由 D-88–90 替代，逐字稿仍归剧情窗口。灰线普通医疗品已有 LEN-G-BUY-MED-REFUSE，D29 普通错物改用 LEN-D29-WRONG。

**状态核查**　55c2f1b 的 LunRules.CompleteOpportunity 仅认①–⑥ open，写 done/day、+20、即时重算 rank，尚未维护待播集合。LunState.PendingReport 仅 oppId 和 weekday，LunStateCodec 严格校验单项；opps.day 可说明完成日，不能证明是否已播或区分同日开场前后。LunSchedule.Queued 在排队就固定等级（D26 强制 0），排队至到店之间可能完成④⑤。必须复核实际开场与购买预算、预警、菜单使用一致的快照。未消费不能以 lastVisitDay 代替。

**迁移建议**　新档复用 done 及已播集合，差集生成待播（逻辑上也可用未播集合）。旧档若历史不足，单个 pendingReport 只能证明该有效项待报；禁止将全部 done 重播，也不能把 pending 之外的全部默认为已播。仅对有可靠旧记录的项自动迁移。来源不明时保留原始状态、记录歧义并阻止破坏性回写，先检查是否存在真实可达旧档。缺失历史不能凭星期或自然周恢复。上次已报等级可从已确认批次推导，若中途可保存须分离模块进度与等级确认。不得在清空批次时丢掉同帧新完成项。

**增量验收**　按完成日而非开场先后，枚举未达成、待兑现、已付未播、已播。核查两种排序、D61 短访、连续积压、单升双升、5 级、O-17 及旧档中断。

### S-05 退休烧烤派对（静态复核，未改触发值）

本机 102-REV2，Assembly-CSharp.dll SHA256 EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59。核对简中、英文及共享本地化表。以下为程序集依据，不算实机通过。

- StoreRequestList.LunRetirementParty：unique_lun_retirement，FACTION_SECURITY。request_lun_retirement_title 为「退休烧烤派对」。request_lun_snackbar_requester 为伦警官。request_lun_retirement_desc 为「我们正在凑钱，想为布歇警官办一场像样的退休烧烤派对。」英文为 Officer Boucher。只要一份 raw_meat（生肉（标准）），不是 small_raw_meat。未给出布歇与伦的私交、现场桥段或专属答谢。
- NetworkUpgrade.IsMarketplaceRequestsUnlocked 检查 MARKETPLACE_REQUESTS。解锁回调设置 marketplaceUnlockedDay，缺失负值时 HandleMinorScriptedRequest 用当日补锚。StartDay 正常未跳教程时要求日数 >8，市场委托已解锁；该脚本队列排除 endlessMode。令 U 为解锁锚点，D−U ≥31 才有资格。例如 U=10 则最早 D41，U=35 则最早 D66。没有本项独立随机抽签。每日调用扫描有序表，尚未到门槛即返回；已见或活跃则继续，遇首个可激活者即发一件并返回。积压会推迟。
- StoreRequest..cctor 中本项为第九项，前项 CrowbarSawyer +26，后项 LandlordSpecial3 +36、UpperCitizenPetMeat +42。直接把 31 调高可能阻塞后两项。CanActivateRequest 查 seenRequest 和同 ID 活跃项，ActivateRequest 生成即记已见。duration 初值 14，StoreStation.HandleStoreRequests 先减旧单，≤0 移除，再生成。正常连续处理下生成日 G 至 G+13 有效；不能无限保留，过期不会自然重发。调试生成与强制激活不视作自然样品。已有活跃单保留剩余天数，不补发、不撤销。
- StoreRequestElement.OnClick → FillRequest 按 ID 和锁定状态检查，CheckDeliveredItem 保留错标、赃物及违禁检查，扣物后 DispenseReward 支付 int(159×1.75×1)=278 信用点，治安部基础声望 +2，移除委托并刷新 PC。在该程序集内，unique_lun_retirement 字符串的直接引用仅见任务工厂。未见本委托专属完成对白或直接推进章节的调用，不能排除通用经济、声望和委托里程碑的间接影响。看见、点击、消失、过期、余额变化均不能单独认定完成。核目标实例成功履约后只记一次⑤，不能重复发原版奖励。正常入口外仍需防重复回调和旧档误判。
- **D-99 已定，待正式实现**：在原有资格之外只过滤目标 ID，未放行时继续扫描后项，保持每日一项与原优先次序。D62 起且解锁已满 31 日方可生成，正常最早 D68 播。无需先结清 D61。不可整体抬高共享门槛。
- **S-05 只读/测试槽验证**：早晚解锁、前项积压、同日竞争、旧档活跃/已见/已过期、存读档、锁定肉与小份、正确交付及到期对照。核其他委托次序、原版经济和主线影响，先证实成功回调能可靠区分，再接入⑤。只按 D-99 隔离目标，不重置 seenRequest。

下方保留前期审查与既有证据。新增结论以 D-96–104 为准。

这是实现与验收要求。未标为既有证据的项目均待验证。基线 main 570c98d，以下链接固定到所审提交，不要求合并探针。

| 来源 | 可复用 | 不足以证明 |
|---|---|---|
| [剧情 b244588](https://github.com/garsbary/Plot-Expansion/blob/b244588b1783d049284f215fd015433703715f60/docs/specs/len-dialogue.md) | 67 行、67 个唯一 ID。保留定稿、已选、候选层级 | 不授权把已选分句、候选或旧示例直接发版 |
| [M2](../../tests/reports/m2-interaction/live.md) | 同客购买、近况、演示交付、离场控制 | D1 注入不代表 D26 自然到店。白线取消回菜单旧演示失效 |
| [M3 60d8906](https://github.com/garsbary/Plot-Expansion/blob/60d89068e51f7b57f2cafa88c88ad8a4fb3d62fa/tests/reports/m3-schedule/live.md) | 分支报告 3731 核心检查、39 工具回归，分段实机与跳日样品 | 非连续自然跑。最终版拆分早期字段后跨进程仍待复核。周五临时购买池不作 M4 依据 |
| [S-07](https://github.com/garsbary/Plot-Expansion/blob/884bb410fbe59c154e6239f9c81f595029b5fde9/tests/reports/s07-s08/s07.md) | 空台、仅合法、混放、双标签、合法品保留、取消自动退回及双击样品。四类仅留内部诊断 | 容器连内容保留不证明能抽取内容物。主动取回、重排、满库存、清台、部分失败待补 |
| [S-08-A](https://github.com/garsbary/Plot-Expansion/blob/884bb410fbe59c154e6239f9c81f595029b5fde9/tests/reports/s07-s08/s08-a.md) | 原版入口、扣分、离场和日程副作用的静态证据 | 未实测同客盘查、结果回转、无重复处罚 |

## 第二轮复核

[剧情 8912160](https://github.com/garsbary/Plot-Expansion/blob/8912160922d4bae94f9a4241360dc674c8c73e75/docs/specs/len-dialogue.md) 相对 b244588 仅改台词页，94 个唯一表内 ID。两文档分支无同文件冲突。第三访开场为已选，部分药品拒句、低药效为候选。停用 ID 不复活。D-78–82 覆盖旧 U-10 初次定白致谢及 D-77 首摆即否认。养伤叙事可延至 D26，治疗是否致谢看正式分线。D-83/84 已定盘查出口和医疗品口径。上述待定已由 D-96–98 裁定。

### D21 队列与迁移（D-85，静态核对，102-REV2 同下方哈希）

- PlayerStore.GetRentDayCounter 在 D21 为 0。StoreClientManager.GenerateClient 在随机通缉犯、普通客之后执行 CheckRentDay、ClientGenCheck、约翰破坏事件及其他队列，再触发 VeryLate。未买断且无按揭有房东，按揭改催收，买断可补商人，资金不足还可能触发还贷或商人。HandleWantedClient 受当日标志、概率和有效人选约束。约翰周访依赖初见日、举报和通缉状态，破坏另看 pending。
- StorylineSchedule.StartDay 优先读存档锚点。Nellis 名义 D21，但本版未找到对 CheckStoryLineNellis 的直接调用，不能据日期表当成必到。乔治奥 +21 是相对起点，默认 D27。未证明 D21 无其他事件。AddClient 有资格过滤，入队不保证接待。M3 用 OnGenerateCustomerNormal，早于通缉与租金处理，必须同时查最终队列及真实到店。未来屠夫第二访保留独立标识与委托，先用替身同日排队，屠夫正式接入再复核。不得插队、清其他客或把 D23 当重试。
- D16、D21、D26 各隔五天。提取第三访日常量，检查 LunSchedule.Bit/Due/Split、LunScheduler、Medical 标识 plotlun_d23、调试和 P0Batch、ScheduleTests、日志匹配。事件 ID 与日期解耦，兼容旧 ID，第三位仍为 4。LunStateCodec 保留 lastEarlyDay=23，增白名单 21，旧档 post、已排第三访或已有成交位都不重排。旧 pre 已过新日期则补定不补访，回拨不重开。已入队未接待与已完成分开，关店兜底不得早于交易回调。覆盖 D20→21→22→23→24→26、跳日、切槽、旧档、强离、重入及默认构建读回。

### 越界起算（D-86，清查日推演）

已选 A，复用 post 和实际分线值。09fc704 的 Split 目前在关店或后日补定，ApplyDailyExposureTick 仅见核心和调试调用，尚缺正式日切接线。先读档校验并补定，再执行 D-54，再生成定访快照。日切不依赖开店接待。D1–25 合法日只推进水位，D26 按当时档位增，交易不回算。白线、冻结、封顶也推进。重复、回拨、非正日忽略，跳日只算目标日。旧水位缺失按 0，保留既有越界，不倒扣。水位单独变化必须持久化。ApplyDailyExposureTick 返回 false 也可能已推进水位，按前后差异标脏。不可只挂接现有 day < 12 即返回的顾客生成流程。保持 D-61 周界。只回归变动路径并同步 D5/D6 调试自检。

假定 D26 前越界 0、每天连续、无服务和冻结、档位恒定且每周五完成对话。D26/33/40/47/54 分别是第 1/8/15/22/29 次。按 D-25 周五结算后预测，固定一档 D54 触发、D56 纸条、D59 督察，二档 D40 恰达 30，三档 D40 达上限，后两者 D42 纸条、D45 督察。若原定 D23 后从 D24 开始，三档可早到 D33。实际升降档与服务需逐日算，不能写死日期。

### 举报与购买中断

CreateLunCriminel 设置 lunCriminel，SetWanted 在海报 ID 为空时取 identifier。OnCustomerReported 的正确通缉举报分支挂接奖励回调，GrantWantedCaptureReward 写 wantedStatus[海报 ID]=1。OnWantedClientShot 也写同一结果，onCaptureAction 也共用。不能仅看该字典、reported、当日标志或逮捕对白。优先验证目标实例成功举报奖励路径（非击毙）及跨日来源，无法区分则仅存本档成功举报事实。旧档未知不猜。连续测未报、成功、其他目标与模拟击毙反例，D16 两种开场、无成交、强离和跨进程。OnArrestDialoguePlayed 会遣散，不能挂 D16 致谢。CreateOfficerLunBackOnDuty 主对白尾不是购买结束，需在正常购买终止前接管一次，完成后只调用一次原离场。原黑针摆放否认与实售感谢、−10 回调独立，勿重复。

## 规则变更索引

- D-02–04、07–08、10、13、15–17、34–36、56–58 按 D-64–77 收窄或扩充。D-01、05、09、12、20–22、30、51–53、59–63 数值及日期保留，新增来源归属和出口。D-34 的一次指一次成功，禁用是另一状态。D-35/36 不再按整批排除芬太片。
- U-10 先按事件日，U-14/15 再按阶段与到店快照。U-20/26 按实际去向记账，U-21/29 只消费成功事实。不得由对白 ID、物品名、预算归零或点击推断成交。执法没收、灰线上缴私留、付费交易、主动上缴、越权分别记账。
- D26 无求助、报级、预警。错过晋升仍按实际等级。D29/36/41 不当成周五。D40 回白后 D41 白线专访不提前致谢，D47 先感谢再报级。M9 只读交公金额及已定机会，不因盘查重排。

## 原版复核与前期拦截

本机 Windows 102-REV2，Assembly-CSharp.dll SHA256 EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59。仅查原版 IL 和本地化表，未在本轮启动游戏。

- dialog_lun_visit_1…3 支持饭盒与巡逻。dialog_lun_shot_1…4 支持遭灰衣人袭击和求药。dialog_lun_crim_arrest_sec_1 与 CreateLunCriminel 的 stun_baton 商品线索不能证明夺棍或用棍打头。dialog_lun_duty_1…6 支持医疗舱与复职。记忆模糊演出已撤销，伤处、凶器均无定论。pink_alt 的说明支持不成瘾原型，发明人按创作者设定处理。
- CheckStoryLineOfficerLun 的 D16 日期不依赖 D12 成交。D12 接受 MEDICAL/NARCOTIC，原回调对麻醉品 +1。D16 有麻醉品 +2 与赛纳普斯 −10 分支，不推导为普通医疗全收。M3 D23 临时接收两标签，每件麻醉品 +1。D11 尚需额外监听摆放。保留其余真实成交回调，按实例去重，不把前期套进 D-61。
- PlayerStore.SellItem 在 OnItemBought 前已改预算，事后清标记太迟。先观察摆放和 StoreClient.IsClientBuyingThisItem / IsClientRefusingItem，再核 SellItemFromTable → TryReinspectBeforeSale 最后复检。不允许进入原成交及 M3 BindTrade 后才回滚。只作用于当前伦实例。D12 芬太片可成交，D12/16/21 各次有成交才 +10，每日一次，D11 不计。D21 结束按实际成瘾度定线，盘查中断不得漏定或重定。
- ClientCanExposeCigarette 的 CATEGORY_GENUINE_CIGARETTE 只能作为真伪线索，须比对标签改前后和实际属性。GetPurityGradeDifference 可比较显示与真实等级，GetPurity、GetEuphoriaLevel 与实际毒性数值分读。不能只信 WillAcceptNarcotic、IsToxic 或原版致死布尔。梦尘付费纯度门槛待定，不能借用 D-60 的 45%。水容器不检测。错标取下改正后重判，低纯度另反馈。

## 存档契约

| 生命周期 | 最小信息和理由 |
|---|---|
| 单存档跨日 | D12 按实售养伤药（含梦尘、芬太片）记录，旧专句位不再驱动剧情。earlyTradeMask 只表示当天有交易。首次有效上缴点击、依赖时首次实际否认、奥克莫吸介绍进度分开，不拿上缴次数或好感代替 |
| 周与后续 | 记录自然周标识和实际已增加量，复用 lowPotencyFeedbackPending、死亡及感谢状态。M1 的来源去重与 0–12 限幅不能单独证明周上限。有效来源即使额度用尽仍压制减量 |
| 来访与子菜单 | 绑定会话令牌、runId、访客、来访及操作序号。快照路线/警衔/档位，分开记录正常成交、执法移除实例、首次长句、上缴成功/禁用、取回提示、盘查已触发/已处罚、离场已结算。灰线取回提示每次进入重置 |

沿用 modData 和原版保存。M3 仅在日程变脏时提交，须覆盖首次点击后取消等单独变化。新布尔旧档缺省 false，不反推历史。核严格字段白名单、版本兼容、坏档拒写、同槽不同 runId、跨槽与跨进程。旧 DLL 不回写新档。先测活跃来访能否保存。若扣物与结算之间能落盘，必须持久化去重凭据或采用原子提交，禁止靠重播扣物恢复。

## 盘查隔离与声望

CreateOfficerLunInspection 只扫直接麻醉品。普通 HandleInspectionClient → CreateInspectionClient → SecurityDialogInspectionLastLine → ContrabandHelper.StartInspection 会另建访客、筛选、处罚、写统计并自动离场。仅复用有作用域的扫描和结果能力。比较 inspectionSeeded、dayUntilInspection、ResetInspection、替换资格、内部清查与例行评查前后值。单列 lastInspectionLossDay/Value、罚单、低危保留、罚款回调、宽免、逮捕及强制离场，不能全局禁用原版。

S-08-A 的普通查获基础扣分为 min(25, Σ(1+L+S))，按最终实例去重。违禁等级 L 为 0–4，赃物基础价值 ≤17、18–49、50–84、85–139、≥140 对应 S 为 0–4，缺标签对应项为 0。双标签只加一次基础分。UL_PETITION 负数先翻倍，再走实际损失倍率（舒适 0.5、普通 1、困难 1.25、挑战 2，自定义读配置），限幅 −200…200。只调用一次，日志分列基础与净值。

普通查无可能奖励，fromShowcase 可抑制清白 +3，不能凭此实现查无扣分。分测暗格、赃物概率、好运、假货、直接逮捕及梦尘倒回容器后的真实标签。D-96 只按查获扣分，查无零奖扣。测试先输出差额，禁写真实声望。声望集合不能扩张罚款或没收范围。

## 本轮增量验收

下列为待测要求。旧 D23 报告仅复用不受改期影响的证据。

| 决定 | 最小回归 |
|---|---|
| D-83 | 购买查无保留同客、剩余预算、成交与首次标志。重复回调不算新违规。查无后再违规仅结束一次，购买转上缴不重置。查获模拟强离核 D16 跳谢、D21 定线、周五保留结算。白 0/1/2 分测空台取消、违规手动取回、取消自动退回、合法移动。白 1 单纯反悔不查。无真实处罚。 |
| D-84/114 | 灰线普通药拒收、白线普通药可买。D12 仅展示、拒售、撤单、仅梦尘、仅芬太片、普通养伤药及旧记录跨进程。D16 只按实售谢药 |
| D-85 | D21 正常、强离、未营业、跳日、旧 23 和已成交位、回拨均只定一次。D23 无第二访。核 D21 租金与特殊队列最终到店，不挤掉原客。 |
| D-86 | D21–25 水位推进且零增长，D26 不接待仍增长。当日一档到二档先 +1，D27 +1.5。周五预测用结算后档位。验证缺字段、无增量保存、同日重入、回拨、冻结、跳日、跨槽。 |

## 编码顺序与验收矩阵

| 优先与负责人 | 验收要求 |
|---|---|
| P0 M3 收尾 | 最终默认构建验证 lastEarlyDay、earlyTradeMask、lastVisitDay 跨进程，普通药、拒绝、按铃、多件、D21 白灰与 D23 不再生成、D20/24 旧事件与冷却、D26 及普通客对照。区分自然到店、跳日、工厂回放 |
| P0 新 S-09-A 购买拦截 | D11/12/16/21 真摆放、撤回、重摆、双标签、同帧成交。禁售物无现金、预算、好感、原版成瘾或交易位变化。D12 养伤药实售及未成交跨日，D16 无重复开场。未接盘查时仅记录意图，不发布半成品 |
| P0 S-08-B 复用探查 | 同实例进入无处罚模拟，查无回近况只问一次并禁用上缴，查获模拟只结束一次，普通顾客不受影响。按 D-83 模拟购买查无恢复、查获强离、查无后再次明确违规强离。若无法隔离，停止接真实处罚，回报具体写入点 |
| 并行 M1 增量回归 | 三档边界 4/5、8/9，取消私人没收，上缴与越权独立。测欣快 749/750/999/1000、毒性 749/750、跨周、治疗去重、额度满仍压制减量。先记录实际取得和毒性，再汇总来源与治疗，最后统一结算一次。死亡与待反馈冲突只做模拟 |
| P1 S-09-B 与 M2/M4 | 同客连续交易、介绍选项、锁定后恢复、取消及异常释放、预算不足、折扣、亏本成交与归零同帧。先确认交易事实，再补句，再唯一过渡。对比烟草及化学假标。三档正常购买，不应锁台或吞物 |
| P1 S-07 增补与 M5 | 只补取回来源、台内重排、系统清理、满库存、嵌套和部分失败。核所有者、父容器、堆叠和移除后脱离，Destroy 标记不等于 Expel 成功。失败冻结该批并记录已移除实例，禁止整批重试或虚报成功。灰线混交各档均排除所有真实成瘾兼违禁的私留品，成功只播一次 |
| 后续 M5-C 及发布 | O 项确认、存档安全和隔离通过后才验证真实罚没与声望。保留既有购买，禁止重复处罚、死锁和跨档回调。正式包排除测试入口。独立归档证据，不把提案写成通过 |

逐字稿由剧情窗口维护。适用范围与去重按 D-81/82，白线高阶拒收、低药效等候选不直接接入。
