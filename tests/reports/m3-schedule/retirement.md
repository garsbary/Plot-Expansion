# S-05 退休烧烤派对及 O-20 早期商人调查

2026-12-30，102-REV2，Assembly-CSharp.dll SHA-256 为 EF911B18E4A8E918078A73750544035380C96FAF4BAC3D828C209FCCC89CDE59。使用随游戏提供的 DseCecil 只读核对。[测试档日志 B–D](night.txt)来自独立探针，未启用、交付或删除任何委托，未举报、逮捕或修改声望。

## S-05

原版 StoreRequestList.LunRetirementParty 工厂返回 unique_lun_retirement，raw_meat ×1，14 天、278 信用点、治安部基础声望 +2。B DE7C0B227160、C ADAFCA7E0CCB、D 28F39705D597 三次调用后均未见该实例进入活跃表，目标未登记已见。

| 入口 | 能得出的结论 |
|---|---|
| CanActivateRequest、ActivateRequest | 解锁、唯一委托已见及活跃检查。生成登记 seenRequest。旧档仍在活跃表就沿用剩余天数，未见不补发。 |
| StoreRequestElement.OnClick → StoreRequest.FillRequest | 0022 逐件核对 CanThisItemFillRequest，0031 CheckDeliveredItem，003D Destroy，足量后 0050 DispenseReward，0060 移除实例。未凑足也能返回，单看点击或函数返回不可靠。 |
| DispenseReward | 000D ModReputation、001E ModCash，核对到的本版调用者仅 FillRequest。未见本委托专用成功历史字段或 ModHook 履约事件。 |
| StoreStation.HandleStoreRequests | 0025 扣天数，到期 003B RemoveAt，随后 0048 StartDay。过期绕开支付，正常连续日为生成日到第 13 个后续日。 |

建议在能够观察原版方法的适配层，用当前存档会话、目标 ID、活跃实例和单次调用关联。先证实目标履约路径中支付正常返回，再确认同一实例已移出，最后只走一次⑤完成入口。没有可靠回调时不自动记功。既有存档仅已见且不活跃，无法区分过期与成功，不能通过现金反推、重置已见或补发。无专属主线调用证据，通用信用点、阵营及里程碑影响仍保留。未实测真实交付、过期及第三方冲突。

**隔离模拟**　HandleMinorScriptedRequest 的阈值按距市场解锁日的差值判断，0065 未到即返回，0071 判断能否激活，007B 发一件后结束。静态表相邻项为 +26、+31、+36、+42。离线 TestRetirementIsolation 重现直接提升第九项阈值会挡后项。保留原阈值，在候选资格判断仅跳过目标、继续扫描，可选出房东和宠物两项。验证了锁定、无尽、已见、活跃及放开后的选择。此为模型，不证明已有可安装钩子。未改静态表、共享日期、奖励或旧档。O-18 未决，未写入 D62 开放规则。

## O-20

- 普通剧情模式存在 D26 前的商品路径。PlayerStore 构造默认 enableStoryClient=true，HandleSkipIntro 可关闭。HandleClientFromIntro 在 023C 判断 D9，先加入通缉教学第二项，再于 024D 调用 CreateLowerLevelChemist(true)。其摆货回调 carryContraband 成立时调用 RNG.Roll(50)，命中会加入 dream_dust。50 是该分支参数，不是成功举报率。
- StoreClient.IsSellingContraband 检查非自有商品及库存分页中的物品。IsSeriousContraband 接受 MID、HIGH、CRITICAL，排除 LOW。OnCustomerReported 在 016D、0218 调用前述判断，022C 有售卖违禁品或赃物成功分支。④仍须区分纯赃物及通缉身份，不能只依赖举报按钮。
- 跳日槽 story=False。B 的 D13 未生成目标，C 的 D13 药商工厂回放未达条件。D 的 D9 工厂回放可逮捕、非通缉、无拦截，抽到药膏和咖啡因片，serious=False。另取独立梦尘样品实际为 MID 且 serious=True。没有把样品放到商人台面。
- 因此不能假设 D26 前必无合格卖家。自然命中、实际举报成功及④是否追认初识前行为未证实。请总控裁定④开始计入的日期及与 D26 固定零级的冲突。本分支没有自动授予④或⑤。
