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
