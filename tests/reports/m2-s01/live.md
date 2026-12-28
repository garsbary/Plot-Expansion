# S-01 实机报告 · 同一访客的购买与近况

2026-12-27 · [规格 §9.1、F-18、F-19、F-27](../../../docs/specs/len-v0.1-implementation-spec.md) · [按进程摘录的日志](evidence.txt) · [验证代码](../../../src/PlotExpansion/S01Probe.cs)

**建议 M2 开始实现同一实例的访客外壳、两种购买结束入口、近况菜单与离场。交接采用 A 的同客流程加 C 的柜台直收。** 无需拆成两个伦。原版二次出售确实可用，但会向玩家付款，违反 F-27。直收仅证实单件样品的技术路径。完整上缴规则、正式台词、好感、周额度和保存接入均未实现，也不据此验收整个 M2 或 M4/M5。

## 条件与证据读法

- 起点 main `0874b1bc7714e6cc29b97d9049afeaccbd3fa95b`。Windows，Probably Stolen 1.0.2.2，Steam build 27617545，Assembly-CSharp.dll SHA256 为 `EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59`。仅 Plot Expansion 运行，dev.txt 已有。学徒、无附加特性、中间难度、跳过开场、D1，自动呼叫下一位关闭、立即遣散和自动打开议价开启。Steam 云全局禁用，游戏自动保存关闭。
- 第一轮新槽 16–20。槽 16 试载发现新游戏事件的槽号还是 -1，控件等待同一 PlayerStore 分配有效槽号才启用。槽 20 构建 SHA256 为 `ADC9FB9341ADF557C57D6A154F32872C035C2DCED967E787C0BFB7254158B1DE`。第一轮还原后重新备份，新建的第二轮槽 16 在日志中标为 slotC。最终源码重建 SHA256 与该轮一致，为 `E335FDA116C000B47A90EFC26AA0D8B13FC61690195CA30C7A9AB75445B004D6`。旧构建只留观察证据。
- 日志中 f 为进程内帧，n 为该次新局的访客序号。bound 时持有当前 StoreClientInstance。same 同时检查会话、槽、实例和 GetClientBlueprint() 引用。queued 尚未绑定，detached 已离场，二者为 False 符合预期。中途没有重新入队或更换实例。红铃指柜台红色遣散键，绿色呼叫键另用。交易及选项点击走游戏 UI，样品由测试按钮通过 AddDirectToWeightedTable 放入，直收确认用临时按钮。
- evidence.txt 从各次 Player.log 按 [S01]、版本、读档、相关警告筛选，去除 runId。读档现金、按钮状态及遮挡为界面观察。只提交摘录，不提交完整日志、存档、游戏程序集或截图。

## 实测结果

| 场景 | 观察和关键帧 | 判定 |
|---|---|---|
| 余款按铃 | slotC n=2，23064 开场结束，24721 买 17 剩 83，26511 红铃和菜单同帧。槽 20 n=1 也在 10330 转场 | 通过 |
| 预算耗尽 | slotC n=1，16104 成交后预算 0、done=True，16214 自然显示近况，未按铃。槽 20 n=4 在 35438 → 35549 重现 | 通过 |
| 近况按铃与选项离场 | 槽 17 连按 13075、14052 仍 same=True。槽 20 n=2 零预算 21098 按铃保留。slotC n=2 交接后 30317 按铃仍在，31188 点没事，31321 dismiss，31322 detached。下一位正常到达 | 通过 |
| 原版二次出售 | 槽 20 n=1、4 两入口都重新选中梦尘，canSell=True、contraband=True，13981 / 38864 成交。14310 / 39194 显式回菜单，16286 / 42122 离场。现金分别 567→600、651→684 | 柜台复用通过，纯上缴失败 |
| 对话中直收 | slotC n=1 / 2 保持 DIALOGUE。18721 / 28212 上柜，19898 / 28964 确认，下一帧重新读取 count=0 且 direct-return=True，21348 / 31322 离场。现金分别保持 567、584，预算保持 0、83 | 单件通过 |
| 普通顾客 | 原版 CreateSpacerClientFood 入队，无伦的回调。槽 20 n=3 现金 617→634、预算 38→21，31883 红铃解绑。slotC n=3 34086→36680 现金 584→601、预算 44→27，声望首项 0→0.0275，红铃直接离场 | 两轮通过 |
| 退出重进 | 两轮均在离场并关店后经原版手动保存、退出进程、重启读取。20-reload 和 reloadC 确认槽 20、16，现金 684、601。无访客、菜单或测试按钮残留，Esc 可用，无模组状态键 | 通过，仅覆盖离场后保存 |

**副作用范围。** 逐次比对交接前、菜单重现、离场后的 SecData.crimeAmount / crimeAmountTotal（均为空列表）、evidenceLevel（0）、五项 GetReputationExact（保持交接前值）、futurStoreClientIdQueue（空）、chemicalFeedbackStack.Count（0）和 clientStack.Count（2）。两种交接均未观察到上述值变化。普通顾客对照能测到声望变化。槽 20 关店后 46767 普通队列清空。没有观察到即时回访入队，未跑跨日、跨周或全量追踪器，不能排除延迟结算。原版出售仍会经过交易统计，不能只看购买回调时的现金，到账晚于回调。

## 接口限制与实现建议

1. 仅测试伦设置来源、立绘 officer_lun 和安全部门身份。TryPlayerDismissCurrentClient 调用前清空 tryInterceptDismiss，每次匹配当前实例后重新挂接并返回 true。仅购买时启动近况，近况吞掉红铃。用 onItemBought 观察扣款后的 IsClientBusinessDone，用 allDoneDialogue 接首次预算归零。菜单显示时切 DIALOGUE。自动议价窗会遮挡菜单一部分，测试时手动关闭，正式版应协调收窗与菜单展示。
2. 槽 17 把动作放在选项文本的结束回调，点击后选项消失，18450 仍停在 menu。改用 AddChoice 的 action。SelectChoice 在动作返回后还会读取 currentDialog，离场需延后并复核实例。本探针等待 0.8 秒，正式版应按对话完成状态调度。
3. 安全部门顾客创建时设 noAcceptingContraband。槽 18 只在创建后改 AcceptingContrabandOverride，13350 调用出售仍剩 33，未触发购买。槽 19 调整该实例拒收标记后成交，但 17500 仍在 handoff。ReopenBusiness 只清完成标记。槽 20 在成交 2 秒后若仍在交接则显式开菜单，能返回。该延时是实验条件。原版 PerformOnSoldCheck 早于 onItemBought，无法靠成交后回调阻止前置检查。测试伦设 isNoContributeToEvidence、零交易声望倍率、关闭 CanReturn 和 CanReturnAsBuyer，不能外推为所有原版系统无副作用。
4. 槽 20 n=2 直收后同帧旧列表仍为 1，空台再按铃才返回。最终 slotC 保持对话意向，不启动二次买卖。只允许确认本次生成、引用相符且有违禁标签的唯一测试物，下一帧重取柜台列表后自动回近况。建议正式交互为「摆放 → 确认上缴 → 还有事吗」，保留取消和空台提示，避免再写一段入场台词。不要把实验用 Destroy 直接推广到玩家物品。方案 B 未试，当前无拆访需求。
5. **仍需验证** 玩家手动拖放、多件及混放、赃物、容器归属、撤销不耗次数、重复点击、物品移除失败回滚、不同对话速度和长按模式、访客中途退出、跨日回访及多模组。槽 20 离场至关店快照间出现一次空标识 dummy GameItem 警告，未确定来源，最终 slotC 未复现。调试控件可能同时点到底层界面，关店时曾打开背包选择，正式版应隔离输入。未修改顾客核心、未打全局补丁。

## 复现与恢复

1. 游戏退出，暂停云和自动保存，备份原 DLL。按 [备份脚本](../../../scripts/m1-c-2/Backup-SaveDirectory.ps1) 在仓库外生成整目录备份，见 VERIFIED_IDENTICAL 后继续。只用新档。
2. 配置 local.props，执行 `dotnet build src/PlotExpansion -c Release -p:S01=true -p:SkipModInstall=true`，关游戏后仅把输出 DLL 放入已安装且有 manifest 的 Mods/PlotExpansion。默认构建不编入探针。两种构建均 0 警告、0 错误，现有离线测试 1187/1187 通过。
3. 新局开门，空台点 Len C (no sale)，开场结束后点 Food 或 Exact budget，原版出售、收窗。Food 再按红铃，Exact budget 等自动转场。近况再按铃，选交违禁品 → Dust → Confirm sample → 没事。换 Len 可对比付款路径，Dust 后原版出售并收窗。换 Normal → Food → 出售 → 收窗 → 红铃。左上首键打印快照。读档清除探针。用 `Select-String -SimpleMatch '[S01]' -Path $log` 提取各进程日志，重启前留副本。
4. 游戏退出后用 [恢复脚本](../../../scripts/m1-c-2/Restore-SaveDirectory.ps1) 预检，逐一确认新增项，仅对测试差异执行恢复。两轮均先验证恢复前安全副本，分别移除 16、8 个新文件。22:34:30 和 22:42:08 均 RESTORE_VERIFIED_IDENTICAL，42 文件、11 目录，清单 SHA256 均为 `C992C4A3539CD5AE7BF6B977F27B6D2CE564D31C1B68C03D47BE2109B0138C34`。原 DLL 恢复后 SHA256 为 `5363BDD4E2BB00E1C8AF9C6732CDE1694575DD542067F9845AF1CC5495B851D3`。

## M2 离线回归与只读工具

以下为 S-01 提交 49ede76 之后的本地回归。上文构建哈希、截图观察和实机结论只适用于当时的版本。本轮未安装 DLL、未启动游戏、未读写玩家存档。

在仓库根目录使用 PowerShell 7。第一条检查一个进程的完整日志副本，第二条回放归档片段，第三条同时自测脚本和 C# 核心。第三条需要 .NET 10 SDK 在 PATH 中，按现有工程配置 local.props 的 GameDir 或环境变量 GAME_DIR。去掉 -WithCore 可仅回放仓库证据。

~~~powershell
pwsh -NoProfile -File scripts/Test-VisitLog.ps1 -Log 'D:\Logs\Player.log'
pwsh -NoProfile -File scripts/Test-VisitLog.ps1 tests/reports/m2-s01/evidence.txt -Section slotC -VisitsOnly
pwsh -NoProfile -File tests/Test-VisitLogCases.ps1 -WithCore
~~~

[日志检查器](../../../scripts/Test-VisitLog.ps1) 只读 UTF-8 文件。完整模式要求五条加载标记各一次、伦的两条购买结束路径、至少一次近况铃和普通买家。每次伦来访按单件食品、一次直收、选项离场检查。按进程分段后按 n 和帧核对引用、顺序、成交差额和重复回调。从首次近况至解绑对比现金、预算、犯罪及累计值、证据、声望、回访队列、反馈及顾客队列快照。不能排除两次采样间的变化或跨日副作用。此配置不用于多件、取消重试或纯聊天验收。

- 新探针复测普通顾客时，原版出售收窗后点探针 Bell，记录 normal bell 并调用原版按钮 OnClick。手点红铃仍需人工确认输入来源。程序调用不能证明鼠标命中或窗口无遮挡。
- 归档的 ## 标题用 -Section 选择，如 'slot 20'。-VisitsOnly 跳过初始化和整批场景要求，仍检查异常和已有来访。不要把不同新局拼在一起。检查完整日志时保留未筛选副本，避免仅筛选 S01 遗漏错误。
- 退出码 0 表示所选检查通过，1 表示至少一项失败，2 表示无明确失败但证据不足或读取失败。看分项及行号定位。两条历史重复提示（retired_farmer、Invalid sprite entry）仅汇总，不断言来源。明确模组错误判失败，模组警告、来源不明异常列为无法判定。
- [回放自测](../../Test-VisitLogCases.ps1) 28 项通过，包含 M1 历史模拟失败、S-01 旧失败及内存构造的缺项、重复、样品异常和完整模拟对照。原始摘录不变。模拟通过不替代实机。

| 历史输入 | 通过 / 失败 / 无法判定 | 解释 |
|---|---|---|
| slotC 摘录，VisitsOnly | 3 / 0 / 1 | 两条直收链路、近况铃时仍同客。普通成交可核，缺按铃来源 |
| slotC 原始日志，完整模式 | 4 / 0 / 2 | 另确认初始化，Curl error 42 未归因 |
| slot 20 摘录，VisitsOnly | 1 / 3 / 2 | n=1、4 违反 F-27，n=2 直收计数非零且预算改变。普通铃来源、dummy GameItem 未定 |
| reloadC 摘录，VisitsOnly | 0 / 0 / 2 | 无来访，读档标记不足以核对跨进程状态 |

[来访状态](../../../src/PlotExpansion/Core/LunVisit.cs) 按访客隔离，保护菜单轮次、重复确认、空台取消和延迟离场。新增 36 项断言，离线共 1223 项通过。默认和 S01 两种构建均使用 SkipModInstall=true，零警告、零错误。当前仅接入可选探针，新回调与清台等待仍待实机。默认版未启用正式来访。数值继续使用 M1 离线测试，等正式结算与保存接入后再核对逐次变更和跨进程成对快照。存档哈希、恢复预检和审批仍按上文执行。

## 新版探针复测 2026-12-28

基线 361ee4d 合入 2fbe963 后为 5c017ec。游戏 1.0.2.2、模组 0.1.0、Steam 云关闭，沿用上文新局条件。[脱敏摘录](recheck.txt) 按 runD、runE、reloadE 分段。完整 Player.log 在退出后分进程检查，未上传原件。以下取代上节的待复测状态。

| 构建 | DLL SHA256 |
|---|---|
| runD 槽 16 | 39852CBF9A708E0CABAACF7FF18CFBACEB4067B8A133F003340DF94445985DD5 |
| runE 槽 17 及重读 | C7265ADA7F2CDEB66F1A7116FBEEFD21496C307D577594FA8E12FB14246B1460 |
| 默认 Release | DB85787FD3EB66125FF995515DC3A97FCAACA467393584315045F31BA6B4EB2C |

- runD 双击确认只收一次，但 f22112 第二击触发 menu after-sell。判失败。限制测试出售入口后，runE f12070 记录 sell-blocked。
- runE n=1 开场后成交 17，余 83，红铃 f8682 开近况，f8705 再按未遣散。f10074 空台取消，f10690 再进交接，双击仅一次直收，f12047→12048 清台。现金 567。f12804 没事，12930 遣散，12931 解绑。
- n=2 f17115 预算归零，17226 自动进近况，无购买铃。20121→20122 清台，现金 584。再点已用交接无反应，21558 点没事，21690 遣散，21691 解绑。两次来访绑定至遣散 same=True，直收前后现金、预算、犯罪、累计、证据、声望、回访及队列快照未变。
- n=3 原版星际客成交 17，44→27，现金 601，26443 探针 Bell 调原版按钮后解绑。再用绿色按钮呼叫自然队列拾荒者，实点红铃正常离场（界面观察）。
- 关店存档、退出、重启、读取槽 17，现金仍为 601，无访客或探针控件，Esc 正常响应。重读前后 save_17.es3 哈希均为 A2F99AD3E436E70380B90DF3C8161F8C0F537D979A3D79A70472596CC09B90BD。未证明完整模组数值一致性。
- 完整日志通过/失败/无法判定依次为 runD 2/1/3，runE 5/0/1，reloadE 1/0/5。每进程历史提示 retired_farmer ×2、Invalid sprite ×6。D/E 退出时 Curl error 42 待归因，未观察到功能影响。重读进程没有三组来访及成对状态，另按上述界面和哈希核验。脚本仅识别一次有完整证据的空台取消再试。复现用 pwsh -NoProfile -File scripts/Test-VisitLog.ps1 tests/reports/m2-s01/recheck.txt -Section runE，预期退出 2。
- 离线 1223 项、脚本 34 项通过。重复回调和旧菜单重放由离线覆盖，实机验证重复输入，未直接注入重复引擎回调。实机观察正常下一帧清台，未强制造成持续非空。仍需处理议价窗遮挡。正式多件、结算及中途读档不在本次结论内。两种构建均零警告零错误，默认 DLL 不含 S01Probe 类型。
- 04:47:52 整目录备份并校验。经批准复核预检、安全副本后移除 10 个测试新增文件，12:25:33 RESTORE_VERIFIED_IDENTICAL，42 文件、11 目录，清单哈希和还原 DLL 均与上文原值相同。
