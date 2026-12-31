# 伦警官线 v0.1 实现规格与开发计划

> 最新规则 [D-96–105](../decisions/decisions.md)。D-100、104 是即时计级的明确例外。O-17 暂行，O-19 仅保留历史高值兼容。分支实现与验收差异见[专项复核](len-service-shutter-review.md)。
> **本轮实施入口**　[交互修订和验收矩阵](len-interaction-review.md) 对 U-10/14/15/20/21/26/29 及旧 Q/T 中的购买、没收、上缴和盘查规则优先适用。四种麻醉品是识别范围，付费池仅三种。历史问答不构成新机制实测证据。

> **历史快照**（进度以 [PROJECT-STATUS](../../PROJECT-STATUS.md) 为准）编写日期：2026-12-23　｜　状态：**已审核通过；M0 工程骨架已完成并验证通过（2026-12-23 晚）；M1-A rev2（`0b6ad2c`）已通过 ChatGPT 独立代码审查与创作者正式验收（离线测试 PASS 401 / FAIL 0，未实机验证）；M1-B 可进入准备与实施阶段（尚未开始）；M1-C 未开始**（工程骨架，不写剧情；统一越界变量命名 + S-01 方案保留）
> M0 实物：`Plot-Expansion/src/PlotExpansion/`；验证记录：`Plot-Expansion/tests/test-log.md` 的 M0-01–M0-08（游戏 1.0.1.5，编译 0 警告 0 错误，mod-scan 无问题，F9 面板与日志通过）
> 本轮更新（2026-12-23 下午）：§6.1 改为“已定 + 仍待补细节”；同步修订 §0、§1.1、§3、§4.3、§5.1、U-10/U-13/U-16/U-19/U-20/U-21/U-22/U-23/U-27/U-28/U-29、§6.2、§7、§9、§10.1、§11
> 2026-12-23 晚（M0）：§2/§5.1 统一 `addictionTier` 与 `dailyExposureRate`，公式统一 `E = V + 5 × dailyExposureRate`；§9.1 固化 Spike S-01 的验证安排与备用方案（M0 不实现）
> 2026-12-24（创作者补充确认，成瘾规则修订）：§5.1、F-16/F-17/F-29、U-14/U-20/U-21/U-22、§6.1（Q-12）；新增 `lastExposureTickDay`、`pendingAddictionReduction`、`visit.reductionItemIds`；奥克莫吸改为 −1；购买/上缴成瘾增加各自独立 +1 上限；成瘾减少按物品 ID 每次来访去重；增加优先于减少。**本节规则确认后先更新文档，代码在创作者确认最小改动方案后实施。**
> 2026-12-24 晚（追加核实）：奥克莫吸成瘾减少只认可交易物品 `pink_alt_injector`（奥克莫吸注射器），且实际纯度须达到掺兑级及以上（≥45%）；`liquid_nomore` 是瓶内液体/活性成分 ID，不是独立物品 ID，不单独触发。实际字段、枚举与判定依据见 §4.1 与 T-13；**代码仍未修改，等待创作者再次确认。**
> 2026-12-24 晚（创作者再次确认，增加优先适用于全部三源）：成瘾增加优先于减少适用于同一次来访的**所有成瘾增加来源（购买、上缴、越权支付成瘾品）**；三源各自独立 +1（**2026-12-25 由 D-61 修订：每周累计增加总量上限 +2，三源全有效仍只 +2，原「合计最多 +3」撤回**）；任一来源产生有效成瘾增加，本次**所有**成瘾减少物品均不生效，不抵消、不结转；下一次来访重新判断并清空临时状态。叙事依据：玩家一边给伦警官解毒药、一边又给他毒品并要求越权办事，等于一边帮助他戒断、一边利用他的依赖，两种行为不能同时获得收益。**代码仍未修改；D-61 尚未写入代码，当前 `0b6ad2c` 仍按旧 +3 模型。**
> 2026-12-24 晚（购买物品分类与成瘾度判定，创作者正式确认）：烟（白 / 灰线清单）是普通日用品、酒（仅灰线清单）是人物状态 / 剧情表现，均不增加成瘾度、不得归类为成瘾品；「止痛药」是伦与玩家之间的剧情暗语，不是独立游戏物品 ID，实际指成瘾品；程序 / 测试不得创建或检查虚构的「止痛药」物品 ID，必须按实际成交物品真实 ID / 标签 / 已确认规则判断；只有实际成交且符合成瘾品判定规则的物品触发购买环节 +1，烟、酒无论成交多少都不触发。完整规则见 §6.1 Q-13、D-56。本次仅同步文档，未修改代码。
> 2026-12-25（购买机制与药物检测规则，创作者正式确认）：麻醉品识别范围（D-73 排除芬太片付费） = 4 种带麻醉品标签物品（奥克西莫注射器 `pink_injector`、纳洛通注射器 `pure_white_injector`、一小瓶“梦尘” `dream_dust`、芬太片 `fanta_pill`）；梦尘/芬太片检测真实纯度、实际欣快度、实际毒性；特殊购买：奥克莫吸注射器 `pink_alt_injector`（真实纯度≥45%、实际欣快度=0、实际毒性=0 三项全满足才为有效治疗品 −1，否则无治疗效果）与赛纳普斯注射器 `black_injector`（无纯度/成分数据、不检测、−10）；化学成品检测固定范围 `dream_dust` / `fanta_pill` / `pink_alt_injector`；伦只测真实纯度、不信玩家修改的显示标签、不能识别具体成分；掺药水全部移出购买池（7 种储水容器一律拒收、不检测）；梦尘/芬太片按成品实际欣快度 ≥1000 才计有效成瘾增加（750–999 不增加但记录下一次来访低药效反馈）；实际毒性 ≥750 触发死亡结局（MOD 自定义门槛，不改回原版 1000）；**`item_` 前缀是本地化键/旧写法，游戏实际 `GameItem.identifier` 为裸 ID**（证据见 §4.1「物品 ID 命名核实」与 T-14–T-16）。完整规则见 §5.1、Q-14–Q-16、D-57–D-60。**本轮仅同步设计文档，未修改代码。**
> 2026-12-25（成瘾度每周总增加上限，创作者正式确认）：灰线伦警官每个自然周（周一–周日）成瘾度累计增加总量最多 **+2**（D-61）；购买 / 上缴 / 越权三个来源仍独立、各上限 +1，单源 +1、两源 +2、三源全有效仍只 +2，不得以来源触发顺序 / 数量 / 不同 ID 绕过；未使用额度不结转、不产生负额度、不影响下一周；**增加优先于减少不变**——即使前两个来源已达 +2，第三个来源的有效增加行为仍使本次所有成瘾减少不生效、不抵消、不结转；成瘾 0–12、分线、成瘾档、每日越界、越界阈值与清查、减少数值与去重规则均不变。测试用例见 §5.1。**本次仅同步设计文档，未修改代码/测试程序，未编译、测试、部署或实机验证。**
> 设计基准：Plot-Expansion 仓库 `docs/character/len.md`、`docs/systems/variables.md`、`docs/story/timeline.md`、`docs/decisions/decisions.md`（均对应 **v14**，2026-12-21）
> 技术核对：本机游戏程序集反编译（`<游戏安装目录>/Probably Stolen_Data/Managed/Assembly-CSharp.dll`）、官方 Mod 指南（`ModdingGuide.zh-CN.md`，本机参考副本，不随仓库分发）、CorpPresence 源码（上游仓库 `aamobe/corppresence`（本机参考副本，不随仓库分发））

**依据等级**（全文统一用法）：

- **【文档已确认】**：v14 文档明确写定，不当场改。
- **【源码已确认】**：反编译游戏程序集或官方指南/源码里直接读到的事实。
- **【尚未确认的假设】**：为写出规格先按此设计，需原型或实测确认。
- **【需要你决定】**：剧情/数值/体验取舍，我不替你定。

---

## 0. 先给结论（一页读完）

1. **技术上可行。** 官方 Mod 接口能加载代码、给顾客队列加自定义顾客、按局存数据、加 F9 调试按钮；不够的部分可以用 Harmony 补丁（游戏官方允许，但每次游戏更新要复查）。CorpPresence 已用同类方案实现过“6 个新人物 + 自定义对话/交易/日程/存档”，可借鉴它的结构。
2. **先做“可加载的骨架 + 存档 + 调试工具”，再碰剧情。** 这是为了后面每一步都能单独进游戏验收，而不是最后一次合体。
3. **最需要先做技术原型的一点**：v14 是一次到访里连续发生“购买 → 按铃/花完 → 近况三选一 → 交违禁品时再次打开柜台交易”。原版顾客通常一次只做“聊天”或“买卖”之一，CorpPresence 也没有这种“同一位顾客在一次到访里两段交易”的先例。**这一块要先做小型技术验证（能否一次到访内切换买卖/菜单，或退化为同一天连续的子来访），成功后再展开后续模块。**
4. **原版伦警官的旧日程要局部接管。** 原版 `CheckStoryLineOfficerLun` 固定生成 D11 首访、D12 遇袭、D13 某客户、D16 复职、D20 卖盈余物资（成瘾>0 时）、D24 突击盘查（成瘾>0 且未被捕时）。v14 要**保留 D11–D16，关闭 D20 与 D24 的旧生成**，再新增 D21 第三次机会、D26 起周五定访、D29 晋升①（咖啡因药片）及 D36 / D41 晋升②（D-62、D-63）。
5. **所有新数值必须存在 Mod 自己的存档里。** 游戏角色数据里与伦线有关的只有 `lunAddictionLevel`（成瘾）和 `officerLunArrested`；**没有**好感、越界、警衔、晋升次数、每周计数这些字段，不能直接往游戏字段里加。
6. **“证据消除”不是改一个“嫌疑值”。** 原版犯罪数据是 `SecData` 里按罪名分项的 `crimeAmount[]`、`evidenceLevel` 等；所谓“王尔德善后人 II 级”对应 `SecData.OnFixerUsed()` 在档位 2 的缩减算法。要让“证据消除”等同 II 级，应复用同一算法，不能自己造一个“嫌疑度 −30”。
7. **盘查替换只替换原版普通盘查**（`StoreClientManager.dayUntilInspection` 倒计时走完、真正要生成盘查员时），不替换我们自建的内部清查，也不替换例行评查。原版盘查还有一个前提：`SecData` 的贩运类犯罪值 ≥50 才会进入盘查流程——所以白线正常经营、几乎没有犯罪值时，未必有“下一次盘查”可替换——这与设计文档“到店好感≥30 播报 x 天 / 店铺干净说没事”的口径已按 Q-11 对齐：没有倒计时就说“最近你的店没什么问题”（见 §6.1）。
8. **⑦ 屠夫巡逻不加入 v0.1（你已定）**：留到屠夫剧情更新再制作；v0.1 只有**六个晋升机会 ①–⑥**，⑦ 不计机会、不计“错过”、不占任何日期、不出现（§7）。
9. **Q-01–Q-11 已全部落定（2026-12-23）**：初始好感 0、D12/D16/D21 完成交易各 +10；⑥ 日期以 D-92 为准；⑥ 禁售含武器与弹药、不含改装件、错过不补；内部清查与例行评查 v0.1 各只做“一题 + 结果反馈”的可行性实验；越权成瘾品按物品标签、价值 50×越级等级、当面给；交违禁品按标签收、不给钱；盘查预警只是台词。逐条见 §6.1。仍待补的只是文案、物品池与个别数值（不挡 M0–M8）。
10. **你这边要配合的事仍只有三件**：装一个 .NET SDK（目前本机只有运行时、没有 SDK，无法编译）；允许创建 `dev.txt` 开关以便进游戏测；以后分阶段按测试清单进游戏试玩并反馈。详见 §10。**在你说“开工”之前不会写代码。**

---

## 1. 范围与不做什么

### 1.1 本规格覆盖（v0.1）

- 伦警官线 v14 的全部主线：前期三次分线（完成交易各 +10 好感）、D26 起每周五定访、购买、近况三选一、交违禁品、好感/成瘾/越界、五个服务（含越权）、**六个晋升机会 ①–⑥（⑦ 屠夫巡逻不加入，留到屠夫线更新）**、内部清查与例行评查（v0.1 各为一题实验版）、误事致死触发占位（事件本体暂不制作）。
- 仅简体中文文案（先用现有中文写；多语言不做）。
- 仅官方 Mod 加载器；不替换游戏核心系统；不新增物品贴图、不改原版数值表。
- 目标：在一份**可丢弃的测试存档**上从 D11 走到至少 D68，关键分支都能通过调试工具复现。

### 1.2 明确不在 v0.1

- 屠夫线完整剧情、埃莉诺/索耶/乔治奥的独立新线（只读取它们已有的状态/事件，用于 ⑦ 或④⑤的识别）。
- 误事致死的剧情演出（先留触发标志位与占位）。
- ⑦ 屠夫巡逻的最终日期与完整演出（见 §7）。
- 新角色立绘（督察/政审干事先复用原版治安部立绘或文字说话人；伦警官立绘用原版 `officer_lun`）。
- 第二章、混乱值、多语言、手柄/键位适配、Mod 配置菜单界面（v0.1 不做设置页；数值按文档固定）。
- 不修改原版既有数值（如原版盘查、原版犯罪衰减、原版王尔德善后人升级）。

---

## 2. 给非程序同学的术语小抄

| 词 | 白话解释 | 在本项目里对应什么 |
|---|---|---|
| **Mod / 模组** | 不改游戏本体、额外加进去的内容包 | 最终交付物，放在游戏目录 `Mods/PlotExpansion/` |
| **DLL** | Windows 的动态链接库，可理解为“编译好的程序零件” | 我们写出的 `PlotExpansion.dll`，游戏加载它 |
| **C#** | 微软的一门编程语言 | 写 Mod 用的语言 |
| **.NET SDK** | 编译 C# 的工具包（像“翻译器 + 打包机”） | 你电脑现在只有运行环境、没有这个工具包，要装 |
| **Unity / Mono** | 游戏用的引擎和运行时 | 《深空当铺》用 Unity 2021.3.45f2 + Mono；所以 Mod 也用 C# 写，并引用游戏自带的 DLL |
| **Harmony** | 一个允许在游戏原方法前后插入自己代码的库，游戏已自带 | 当官方接口不够用时，用它在原版方法前后加逻辑（如拦按铃、拦盘查生成） |
| **补丁（Patch / Prefix / Postfix）** | 在原方法前/后插入逻辑 | 本规格写“用 Harmony 补丁”就是改原方法的运行顺序 |
| **钩子（Hook）** | 游戏官方提供的“到点了叫我一声”的入口 | 比如“生成顾客时”“开始新一天时”；比补丁更稳，优先用 |
| **modData** | 游戏给每个 Mod 的“随本局存档走的储物柜” | 好感和越界等新数值全存这里，不开新档不丢 |
| **标识符（identifier）** | 每个顾客工厂产出顾客的唯一名字前缀 | 比如我们的 `plotlun_fri`，用来判断“这是不是伦警官今天的到访” |
| **存档会话（session）** | 当前载入的是哪一局、哪一份存档 | 避免“回主菜单再读档，旧操作还在影响新存档” |
| **替身测试 / Spike** | 不写完整功能，只做最小实验确认可行 | 比如先验证“一次到访里能否二次开柜台交易” |
| **F8 / F9** | 游戏自带开发工具：F8 日志控制台，F9 调试菜单 | 装好 `dev.txt` 才启用，用于测试，不随 Mod 发给玩家 |
| **成瘾档 / 每日越界增量** | **两个不同的派生量**：成瘾档是“现在在第几档”（0–3）；每日越界增量是“这一档每天自动涨多少越界值”（0 / 1 / 1.5 / 2） | 代码变量名固定：`addictionTier`（成瘾档）、`dailyExposureRate`（每日越界增量）；周五判定 `E = V + 5 × dailyExposureRate` |

---

## 3. v14 功能盘点（把设计拆成可做的条目）

> 依据：`docs/character/len.md`（A1–A8、七机会、九种被查）、`docs/systems/variables.md`、`docs/decisions/decisions.md` D-01..D-50。数值与剧情保持 v14 原值；v0.1 的实现性调整（六机会、一题实验版、日期按 D-92）以 §6.1 的 2026-12-23 回复为准。

### 3.1 分线、来访与日程

| 编号 | 功能 | 触发 / 条件 | 关键规则 | 对应单元 |
|---|---|---|---|---|
| F-01 | 前期三次分线机会 | D12（周五）遇袭；D16（周二）复职；D21（周日）伤未好 | 按 D21 结算后实际成瘾定线。芬太片见 D-72。三次用完即止，之后不能转灰。**每次只要完成交易（按铃遣散不算）就好感 +10，三次最多 +30** | U-10 |
| F-02 | 关闭原版 D20/D24 | D20、D24 | 原版 `lunAddictionLevel>0` 才生成的“卖盈余物资”“突击盘查”不再出现（v14 A7） | U-10 |
| F-03 | 每周五固定到访 | D26 起每个周五（第 1 天=周一：D5/12/19/26…） | 一次访问三段：开场 → 购买 → 近况三选一。D26 为 0 级首访 | U-11 |
| F-04 | 晋升① 值夜班 | D29（周一） | 两线只认 caffeine_pill 实际成交，成功即完成，未交不补，直离 | U-24 |
| F-05 | 晋升② 换警棍电池 | 白线 D36（周一）/ 灰线 D41（周六） | 给 1 块 250 容量电池 → 完成；下周五报级 | U-25 |
| F-06 | 晋升③ 上交 500 违禁品 | 某个周五「交违禁品」里完成 | 累计 500 价值，对话结束结算完成；归下次实际开场，等级看完成数 | U-20、U-26 |
| F-07 | ④ 举报商人 / ⑤ 退休烧烤派对 | ④真实举报先登记，⑤最早 D62 且保留原门槛 | ④最早 D33 正常开场兑现，⑤仅认成功交付，受 D-104 约束 | U-26 |
| F-08 | 晋升⑥ 社区维稳 | D56 紧急专访，D57–59 执行，D61 反馈 | 武器与弹药实售违规，排除改装件，失败不补 | U-27 |
| F-09 | 晋升⑦ 屠夫巡逻 | **v0.1 不加入**（留到屠夫剧情更新） | 不生成、不占日期、不计错过；目前共六个机会 ①–⑥；`opps[7]` 留作将来 | —（U-28 仅保留说明） |

### 3.2 周五三段

| 编号 | 功能 | 触发 / 条件 | 关键规则 | 对应单元 |
|---|---|---|---|---|
| F-10 | 开场·戒瘾感谢 | 上次是灰线、本次成瘾已归 0 | 归零结算后即按白线走；感谢在下次周五晋升解释与购买前，回白后不再转灰 | U-12、U-21 |
| F-11 | 后续周五五模块 | 实际开场冻结本批 | D-88–90、93–94，1–3 件一主余短，4–6 件一主加概括；仅实际升级时报级及介绍所有新功能 | U-12 |
| F-12 | 开场·盘查预警 | 1 级起，且到店时好感 ≥30 | 自动播报剩余 x 天（读原版倒计时）；不在菜单、不占额度；<30 跳过不补报 | U-13 |
| F-13 | 购买 | 每次周五 | 预算 = 随机(10–50) + 2×天数 + 25×警衔；先执行 D-72–76，再按清单及预算正常交易；购买 +10 好感（每周上限内） | U-14 |
| F-14 | 购买清单·白线 | 白线 | 白线按 D-73 收食物、烟、普通医疗品及奥克莫吸。酒精、奥克西莫、纳洛通、赛纳普斯、水容器拒收。梦尘和芬太片 0–1 级查、≥2 级警告拒收。 | U-14 |
| F-15 | 购买清单·灰线 | 灰线 | 灰线付费购买食物、烟、酒、奥克西莫、纳洛通、梦尘、奥克莫吸及赛纳普斯。芬太片按 D-75/76 分档拒收或没收。灰线拒收普通医疗品，摆上时按 D-84 提示。 | U-14 |
| F-16 | 购买清单·灰线·其他、特殊购买与掺药水移除 | 灰线 | 食物、烟、酒（烟、酒不增加成瘾度、非成瘾品）；特殊购买：奥克莫吸注射器 `pink_alt_injector`（不带麻醉品标签；检测真实纯度/欣快度/毒性；真实纯度≥45% 掺兑级且实际欣快度=0 且实际毒性=0 才为有效治疗品 −1，不合格不产生治疗效果）与赛纳普斯注射器 `black_injector`（不带麻醉品标签、无纯度/成分数据、不可自制；特殊允许购买；不检测；−10 保留）；第一次摆上先吐槽；**掺药水全部移出购买池**：`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不检测（无论含多少欣快/毒性成分）；旧“我要的不是这种水”水检测规则删除 | U-14、Q-14 |
| F-17 | 购买阶段成瘾变化 | 灰线购买阶段成交或实际没收有效成瘾品 | 梦尘/芬太片按成品实际欣快度判定：≥1000 才属有效成瘾品；<1000 不增加成瘾度（750–999 另触发低药效反馈，见 F-17A）；奥克西莫/纳洛通注射器无成分数据、不检测，按常规池麻醉品计有效成瘾品（规则已明确，不列入待确认）；购买环节只要至少成交 1 种有效成瘾品，整环节合计最多 +1（不按数量/种类/不同 ID 累加）；烟、酒不是成瘾品；与上缴环节独立；三源独立但每周累计增加上限 +2（D-61） | U-14、U-21、Q-14、Q-15 |
| F-17A | 低药效反馈 | 灰线购买梦尘或没收芬太片且实际欣快度 750–999 | 本次不增加成瘾度；记录 `lowPotencyFeedbackPending=true`；下一次伦警官来访时用专门台词反馈上次药效太弱并清理该状态；不得靠当前成瘾度反推；不叠加连续低药效惩罚或其他数值 | U-14、U-21、Q-15 |
| F-17B | 毒性死亡判定（自定义门槛） | 灰线购买的药品实际毒性 ≥750 | 触发死亡结局；<750 暂不触发；不得改回原版 1000 致命门槛，不新增 750 以下中毒/不适等状态；欣快度与毒性相互独立，同一成品可同时达到两门槛；事件本体实现阶段见 Q-10/Q-16 | U-14、U-21、Q-16 |
| F-18 | 按铃/预算耗尽 | 购买阶段按铃，或预算花光 | 结束购买、进入近况；进入近况后按铃无效；只对伦本次定访生效，普通顾客与屠夫线照旧 | U-05 |
| F-19 | 近况三选一 | 进入近况时 | “需要帮助 / 交违禁品 / 没事”；用掉一项后回“还有事吗”，只给剩余项 + 常驻“算了 / 还帮不上忙”；点“没事”才结束访问 | U-15 |
| F-20 | 每次周五额度 | 每次周五 | 1 次服务 + 1 次交违禁品；每周好感封顶 +20（购买+10、交违禁品+10） | U-15、U-21 |

### 3.3 近况模块与服务

| 编号 | 功能 | 条件 / 代价 | 效果 | 对应单元 |
|---|---|---|---|---|
| F-21 | 服务菜单生成 | 到店快照：警衔 + 成瘾档 | 1 级盘查预警不在菜单；2 盘查替换；3 物资自取（收缴）；4 证据消除；5 物资自取（治安部）；灰线额外“越权”。好感不够置灰，已生效（盘查替换）置灰 | U-16 |
| F-22 | 盘查替换 | 2 级，−10 好感 / +1 越界 | 下一次原版普通盘查换成伦来转一圈，不翻店；演完回正常冷却；不替换内部清查/评查 | U-17 |
| F-23 | 物资自取·收缴物资 | 3 级，−20 好感 / +2 越界；需已发现垃圾场隐蔽储物格 | 下周一刷入储物格，不限期免费；L3 池不含食物；不走拾荒池；没发现储物格 → 提示并返回菜单、不扣费 | U-18 |
| F-24 | 物资自取·治安部物资 | 5 级，−40 好感 / +4 越界 | 同 3 级，池子价值更高 | U-18 |
| F-25 | 证据消除 | 4 级，−30 好感 / +3 越界；灰线另付价值 `50×越级等级`、带成瘾品标签的物品（**当面给**，Q-07），越级>0 才 +1 成瘾 | 次日夜间生效，等同王尔德善后人 II 级降罪幅度，夜报优先于善后人；没证据也能点；白线不付成瘾品；本职（越级 0）不收 | U-19 |
| F-26 | 越权 | 灰线专属；成瘾档 1/2/3 可越 1/2/3 级；目标等级好感 + 越界基础 +1；越级>0 **当面给价值 50×越级、带成瘾品标签的物品** | 例：2 级档 2 做 4 级证据消除 = −30 好感 / +4 越界 / 当面交 100 价值成瘾品 / +1 成瘾 | U-16、U-19 |
| F-27 | 主动上缴 | 周五最多成功一次 | D-65–71、75。确认收取、不给钱、成功 +10，一句反馈。灰线只排除私留的梦尘与二、三档芬太片，一档芬太片交公计入。 | U-20 |
| F-28 | 好感引擎 | 全程 | 0–100；购买+10、交违禁品+10（每周最多+20）；服务/越权说好当场扣；晋升各+20；评查最多±1；不够置灰 | U-21 |
| F-29 | 成瘾引擎 | 灰线涨、白线恒 0 | 0–12；购买/上缴两个环节各有独立 +1 上限（每环节不论物品数/ID 只 +1，两环节同时触发合计最多 +2），越权另按现有规则 +1；三源独立但**每个自然周累计增加总量最多 +2**（单源 +1、两源 +2、三源全有效仍只 +2，D-61；未用额度不结转）；对话结束统一结算；**增加优先于减少**（购买/上缴/越权任一来源产生有效增加成交，含每周额度已满后的第三来源，则本次所有成瘾减少均不生效、不抵消；无任何增加成交才结算减少）；治疗：赛纳普斯（`black_injector`）−10；奥克莫吸注射器（`pink_alt_injector`）须真实纯度≥45% 且实际欣快度=0 且实际毒性=0 才 −1（同次来访同 ID 只计一次；不同 ID 分别计；去重不跨来访；`liquid_nomore` 不是物品）；购买 +1 的有效成瘾品判定：梦尘/芬太片实际欣快度≥1000，烟酒不是；归 0 回白 | U-21、Q-14、Q-15 |
| F-30 | 越界引擎与内部清查 | 越界 0–30；每周五对话结束判 | `V ≥ 30` 或 `E = V + 5 × dailyExposureRate ≥ 30` → 清 0、冻结每日 tick 到周三清查结束；周日纸条 → 下周三督察；**v0.1 一题实验版**：「你觉得伦警官是什么样的人？」友善/一般/很差/我要举报 → 漂亮/勉强/翻车/卖人（举报伦入狱、赏金 250）；白线 `dailyExposureRate=0` | U-22 |

### 3.4 两种被查与致死占位

| 编号 | 功能 | 规则 | 对应单元 |
|---|---|---|---|
| F-31 | 例行评查 | 白线专属；首次白线报级达到或跨过 3 级的次日周六，一次；**v0.1 一题实验版**：沿用草稿第 1 题「办事怎么样？」→ 好评/合格/留察，最多 ±1 好感；不断线、不碰越界 | U-23 |
| F-32 | 同周撞车 | 周六评查 → 周日纸条 → 下周三清查，互不取消 | U-22、U-23 |
| F-33 | 毒性死亡判定（自定义门槛） | 灰线伦实际吃进去的药品**实际毒性 ≥750** → 触发死亡结局；<750 暂不触发；不改回原版 1000 致命门槛，不新增 750 以下中毒/不适状态；欣快度与毒性独立，同一成品可同时达到两个门槛；事件本体沿用 Q-10 暂不制作（占位 `deathPending`） | U-29、Q-16 |

---

## 4. 技术底座：游戏里已有什么、能怎么用

### 4.1 环境与工程形态

| 项目 | 现状 / 结论 | 依据等级 |
|---|---|---|
| 游戏 | Unity 2021.3.45f2（Mono 后端，非 IL2CPP），本机路径 `<游戏安装目录>/` | 本机核对＋既有记录 |
| 程序集 | `Assembly-CSharp.dll` 可被正常反编译读方法/字段；本机文件日期 2026-12-12；**具体版本号开工前用 `ModHelper.GetGameVersion()` 再确认**（此前记录过 1.0.1.5 / buildid 27316719） | 部分确认，需预检 |
| Mod 形式 | 官方 `IMod` 插件；清单 `manifest.xml`（新版模板根节点 `<Manifest>`，含 ID/Name/Author/ModVersion/GameVersions/Assemblies/Capabilities）；DLL 放到 `Mods/<文件夹>/` | 源码/官方指南 |
| 编译 | 目标 `netstandard2.1`；需要 **.NET 8 SDK 或更高**（本机 `dotnet --info` 只有 6.0 运行时，**没有 SDK**） | 本机核对 |
| Capabilities | 我们只用官方接口 + 对游戏自身类型的 Harmony 补丁，不需要声明 files/network/threads 等高危能力；不打包自有 Harmony，不用反射去碰系统库 | 官方指南（2026-12 规则） |
| 打包内容 | `PlotExpansion.dll` + `manifest.xml`（+ 可选中文文本表）；全部用游戏现有立绘/物品，不塞图片、exe、zip | 官方指南 |
| 当前 Mods 文件夹 | `<游戏安装目录>/Mods` 为空；无 `dev.txt` | 本机核对 |

### 4.2 官方接口 vs 需要补丁的地方

| 需求 | 首选途径 | 说明 / 风险 |
|---|---|---|
| 给顾客队列加人 | `ModHook.OnGenerateCustomerVeryLate`（或 Early）+ `StoreClientManager.AddClient/TryAddClient`；官方会自动把顾客标为“来自你的模组”，也可 `ModHelper.SetClientSource` | 最稳，优先用 |
| 拦按铃、拦原版伦日程、拦盘查生成 | Harmony 补丁（目标是游戏自己的类型，官方允许） | 需要精确目标方法；游戏更新后要重测 |
| 自定义多段对话和选项 | `Dialogue.SetText / NextDialogue / AddChoice / SetEndAction`；`AddChoice` 自带 `choiceEnabled` 可用于置灰 | 源码已确认签名；实际 UI 表现要实机看 |
| 让玩家在特殊模块里交东西 | 原版交易柜台流程（`StoreClient` 的买卖意向/标签清单）或从对话直接扫描柜台物品并结算 | 关键 Spike，见 §5 U-05/U-20 |
| 存档 | 官方 `ModHelper.SetModData/GetModData` 存一个 JSON 字符串；读档后可恢复；新游戏自动为空 | 官方推荐；比直接改 `PlayerStore.modData` 稳 |
| 日期 | `StoreStation.GetDayCounter()`（D1 起）；星期 = `(day-1)%7`（0=周一）；每日边界用官方 `OnWakingUp* / OnHandlingNightlyServices*` 或 Harmony `PlayerStore.BeginDay/EndDay` | 原版也按 dayCounter 排程 |
| 调试 | `ModHelper.AddDebugPanel/AddDebugFunction` 注册 F9 面板；日志用 `ModLog` 进 F8 | 官方支持；测试完可保留面板在开发版，不依赖它运行 |
| 文本 | 先直接写中文（`Dialogue.SetText`）或放 Mod 本地化表；建议先内部文本表，避免散落 | 未确认最优，实现时定 |

### 4.3 需要调用的原生系统清单（按系统归组）

| 系统 | 已确认的原生入口 / 数据 | 用于哪些单元 |
|---|---|---|
| 日期、日切 | `StoreStation.GetDayCounter()`；`PlayerStore.DAY_IN_WEEK`；`ModHook.OnWakingUp* / OnHandlingNightlyServices*`；`PlayerStore.BeginDay/EndDay` | U-02、U-10、U-11、U-21、U-22 |
| 原版伦日程 | `StoreClientManager.CheckStoryLineOfficerLun`（源码/IL：`StartDay("lun")=11`，偏移 +0 Visit / +1 Shot / +2 Criminel / +5 BackOnDuty / +9 Surplus（成瘾>0）/ +13 Inspection（成瘾>0 且未捕））；`StoreClientUniqueList.CreateOfficerLunVisit / Shot / BackOnDuty / Surplus / Inspection`；`StoreClientData.lunAddictionLevel`、`officerLunArrested` | U-10 |
| 顾客生成与队列 | `StoreClientManager.clientStack`、`AddClient`、`TryAddClient`、`AddNextClient`；`ModHook.OnGenerateCustomer*`；`StoreClient` 的 `identifier / displayName / spriteName / bubbleColor / clientFaction / clientIntent / dismissable` 等字段 | U-03、U-11、U-24、U-25、U-29 |
| 顾客外观 / 身份 | 原版已有 `spriteName = "officer_lun"`，`displayName` 台词键 `name_lun`，`bubbleColor = "sec"`，`StoreClientFactionSetup.InitSecurity` 先例 | U-03、U-22、U-23 |
| 对话 / 选项 | `Dialogue.SetText`、`NextDialogue`、`AddChoice(icon, 名称, 描述, 后续对话, 回调, 可用条件)`、`SetEndAction`；`DialogUIManager.CurrentClientLeave` | U-04、U-05、U-15 等全部对话 |
| 按铃 / 离店 | `PlayerStore.TryPlayerDismissCurrentClient` 会先调用 `StoreClient.tryInterceptDismiss`（一次性的 `Func<bool>`，返回 true 则拦下遣散并清空该字段）；`PlayerStore.CanDismissCurrentClient` 读 `dismissable`；`DialogUIManager.CurrentClientLeave` | U-05 |
| 购买与交易 | `StoreClient.SetBudget/GetBudget/OverrideBudget`、`clientBuyingTagList / clientBuyingIdList / clientBlackTagList / clientBlackIdList`、`willAcceptItem`、`IsClientBuyingThisItem`、`acceptDealDialogue / allDoneDialogue`、`OnArrival`、`OnItemSold / OnItemBought`、`StoreClientManager` 的买卖完成判断（`IsClientBusinessDone`，记忆记录源码有） | U-14、U-20 |
| 好感 / 成瘾 / 越界 | 游戏内**没有**这些字段（只有原版成瘾 `lunAddictionLevel`）；全部自建并存 modData | U-01、U-21 |
| 原版盘查 | `StoreClientManager.dayUntilInspection`、`inspectionSeeded`、`HandleInspectionClient`（内部要求 `SecData.GetTotalTraffickingCrimes() >= 50`）、`ComputeInspectionCooldownRange`、`ResetInspection`；`StoreClientList.CreateInspectionClient(int personality, bool fromShowcase)`；`PlayerStore.StartInspection` | U-13、U-17 |
| 犯罪数据 / 证据消除 | `SecData`（`crimeAmount[]`、`evidenceLevel`、`OnNewDay`、`OnFixerUsed`、`GetTotalCrimeValue` 等）；`NetworkUpgrade.GetWildFixerTier()` 返回 1/2/3；`WILD_FIXER_PERCENT`、`WILD_FIXER_FLAT` 按档位取值；`SecData.OnNewDay` 每天对 `evidenceLevel < 80` 的罪名扣 20 | U-19 |
| 垃圾场隐蔽储物格 | `PlayerStore.dumpingGroundStashFound`（是否已发现）；`HiddenStashHelper`：`Ground`、`Holder`、`PlaceOnGround`、`FindFreePlace`、`ParkForSave / RestoreAfterSave`、`IsStash`、`IsRepaired`、`OnOpened`、`Discover`；`HiddenStashHelper.FindIn`；`ScavHelper.SpawnDumpingGroundLoot` 是普通拾荒池（物资投放不走它） | U-18 |
| 化学成品检测与伤害数值（2026-12-25 核实） | **真实纯度**：`ChemicalProductHelper.GetPurity(GameItem)` 读取 `CHEMICAL_PRODUCT_PURITY_TAG`（double 0–100；缺失返回 0）；`HasChemicalPurity(item)` 查 `CHEMICAL_PRODUCT_TAG`；`GradeProduct` 按活性成分量/总液量×100 写入并设品级（阈值 99/90/80/60/45/30 → `lab_pure`/`pharma_grade`/`near_pharma`/`street_standard`/`cut_product`/`junk_grade`/`starch_grade`，等级 6..0）。**显示标签不可信**：`GetCurrentChemicalConditionId(item)` 读当前显示条件（可被标签器修改）；真实条件在 `ItemFeature.realCondition`；`ChemicalFeedbackHelper.GetPurityGradeDifference(item)` 比较显示与真实等级（原版 NPC 识破改标签的依据）→ 伦应使用真实纯度 `GetPurity`/`realCondition`。**欣快度**：`ChemicalFeedbackHelper.GetEuphoriaLevel(item)` 累加 `Σ(液体µL × Liquid.euphoria)` 后分级：<750→0、750–999→1 微弱、1000–1599→2 轻微、1600–2199→3 强烈、≥2200→4 极强；只返回等级，**不能判断“实际为 0”**（<750 全为 0）。**毒性**：`IsToxic(item)`=总量≥750、`IsLethal(item)`=总量≥1000、`GetLethalDose(item)`=floor(总量/1000)；`IsToxic` 恰合 MOD 死亡门槛 750；`IsLethal` 为原版致命门槛，不得用于 MOD 死亡判定；**精确“毒性=0”无公开取值方法**。**注意**：`ChemicalFeedbackHelper.IsNarcotic(item)` 实际判欣快度总量≥750，不是“麻醉品标签”检查；麻醉品为 `GameItem.IsGameItemType("NARCOTIC")`（对应 `SetGameItemType("NARCOTIC")`，非普通 Tag） | U-14、Q-14–Q-16、T-14–T-16 |
| 违禁品 / 赃物 / 物品分类与 ID | `ContrabandHelper.CONTRABAND_ITEM_TAG`、`ContrabandHelper.CONTRABAND_LEVEL_*`；`StolenHelper.STOLEN_TAG`。**命名核实（2026-12-25）**：游戏实际 `GameItem.identifier` 为注册键裸 ID（`dream_dust`、`fanta_pill`、`pink_injector`、`pure_white_injector`、`pink_alt_injector`、`black_injector`、`caffeine_pill`、`nightmare_dust`）；`item_<id>_name/desc/flavor` 是本地化键，不是物品 ID；旧文档/旧代码的 `item_xxx` 视为旧别名（见本表「物品 ID 命名核实」与 T-14）。**常规「止痛药」池（带 `NARCOTIC` 物品类型）**：`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`；**特殊购买**：`pink_alt_injector`（`MEDICAL` + `InitNarcoticRelief`，无 `NARCOTIC`，有化学成品标签与真实纯度）、`black_injector`（`MEDICAL` + `LUXURY_ITEM`，`InitSynaprest`，无 `NARCOTIC`、无纯度/成分数据）；`nightmare_dust` 不是成瘾品；烟、酒不是成瘾品；「止痛药」只是剧情暗语、不是物品 ID | U-14、U-16、U-19、U-20、Q-14 |
| 物品 ID 命名核实（2026-12-25） | 反编译 `Directory<T>.Create` / `DirectoryMaster.Item`：`Create(identifier)` 直接把传入的注册键写入 `GameItem.identifier`；`MedsItemDirectory.InitDirectory` 注册键为 `black_injector`、`pink_injector`、`pink_alt_injector`、`pure_white_injector`、`fanta_pill`、`dream_dust` 等；`FoodItemDirectory` 水容器键为 `mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_jug`（另有 `bottled_water_premium`）；`AmenitiesItemDirectory` 另有 `water_pitcher`；`WaterTankHelper.Create` 直接 `set_identifier("water_tank")`。本地化键为 `item_<id>_name`。**结论：实际物品 ID 不带 `item_` 前缀**；旧文档/旧代码里的 `item_dream_dust`、`item_fanta_pill`、`item_pink_alt_injector`、`item_black_injector` 等是本地化键前缀写法，不是 `GameItem.identifier`。 | 全局、T-14 |
| 化学制剂成型机与成品成分（2026-12-25 核实） | `ChemFinisherRecipe.InitRecipes`：`dream_dust`（requiredVolume 2000，activeIngredientId `dream_cap_extract`）、`fanta_pill`（500，`fanta`）、`pink_alt_injector`（4000，`nomore`）等；`CanOutput(container)` 只检查总液量 ≥ requiredVolume 与 isRequireDry（不检查活性成分是否存在）。配方只决定输出物品 ID；成品实际成分来自输入原液，`GradeProduct` 按“活性成分量 / 总液量 ×100”算真实纯度；同一输出 ID 可因原液不同而有完全不同的纯度/欣快度/毒性。示例：100% `liquid_nomore` 输出 `dream_dust` → 活性成分 `dream_cap_extract` 为 0 → 纯度 0（淀粉级）→ 拒收；45% `liquid_dream_cap_extract` + 55% `liquid_nightmare_extract` 输出 `dream_dust` → 纯度 45%（掺兑级）→ 通过纯度检测但无法识别 55% 梦魇萃取液，成品可能高毒致死。 | U-14、Q-14 |
| 奥克莫吸注射器（`pink_alt_injector`）纯度与治疗判定（2026-12-25 更新） | `MedsItemDirectory.Injector(11, ...)` 生成 `pink_alt_injector`（旧写法 `item_pink_alt_injector` 为本地化键）：`SetNomoreInjectorPurity(45, 60)` → `ChemFinisherRecipe.SetCompositionByPurity(item, 45, 60, 4000, "nomore")` → `GradeProduct(item)`；另 `InitNarcoticRelief(1)`、`InitChemicalProduct("nomore")`、`InitChemicalIntentItem(4)`。纯度读取同「化学成品检测」行；预置物品纯度默认 45–60（掺兑级/街头标准级），但成品可由成型机改变原液成分 → 实际欣快度/毒性可能非 0。**有效治疗品三条件：真实纯度 ≥45.0（`cut_product` 及以上）且实际欣快度=0 且实际毒性=0 → 成瘾 −1；任一不满足无治疗效果。** 同一次来访同一物品 ID 最多计一次；`liquid_nomore` 只是瓶内液体/活性成分 ID，不是物品。精确“欣快度=0/毒性=0”的读取 API 待 T-15 确认 | U-14、U-21、Q-14 |
| 市场委托 / 举报 | `StoreRequestList.LunRetirementParty`（原版“退休烧烤派对”委托存在）；举报事件走 `StoreClient` 的 `reportReward` 等字段与 `PlayerStore.OnCustomerReported`/`StoreClient.tryInterceptReport`（具体触发点需核对，见 U-26） | U-26 |
| 存档 / 读档 | 官方 `ModHelper` 的 Set/GetModData；日切/读档钩子 `ModHook.OnGameLoaded*`、`OnNewGameStarted`；`PlayerStore.runID` 可用于绑定校验 | U-01 |

---

## 5. 程序实现单元（每个单元写清八项）

> 说明：下面“读取 / 修改”里的 `lun.xxx` 是我们自己存在 modData JSON 里的状态名，**不是游戏字段名**。每个单元都标了设计依据（F 编号、D 编号）；“台词/选项”只引用文档里已写的原句，未写的标 `【文案待补】`，不擅自编剧情。完整状态表见 §5.1。

### 5.1 统一状态表（v0.1 初版，M1 落地；2026-12-24 成瘾与每日 tick 修订）

存于 `ModHelper.SetModData("plot_expansion_lun", "lun_state_v1", JSON)`；若以后加屠夫线，换 key 不影响旧档。字段可增，旧档缺失字段取默认值。

| 字段 | 类型 | 默认 | 含义 / 何时改 |
|---|---|---|---|
| `schema` | int | 1 | 状态版本；以后迁移用 |
| `phase` | 文本 | `pre` | `pre`（D11–D21，原版成瘾为准）/`post`（D21 后，本 mod 接管） |
| `line` | 文本 | 空 | `white` / `grey`；D21 结束时按成瘾是否 >0 定 |
| `favor` | int 0–100 | **0**（Q-01 已定） | 好感；D12/D16/D21 每次完成交易 +10（按铃遣散不算）；来源与扣减见 F-28 |
| `addiction` | int 0–12 | 0 | 本 mod 的成瘾值（D21 后接管；初始自 `lunAddictionLevel` 同步） |
| `exposure` | 数值（半点为最小步长） | 0 | 越界 0–30；允许 .5（档 2 每日 +1.5） |
| `frozenUntilDay` | int | 0 | 每日越界 tick 冻结到哪一天（清查周三结束日）；0=未冻结 |
| `lastExposureTickDay` | int | 0 | 每日越界 tick 的持久化去重水位：记录已执行每日越界处理的最高游戏日。仅 `day > lastExposureTickDay` 时执行当日 tick，且无论当天是否实际增长（白线/pre/冻结日/已达 30）都把 `lastExposureTickDay = day`；`day <= lastExposureTickDay` 直接忽略（同一游戏日重复调用或日期回拨不重复加）。默认 0 → D1 起可处理，D26 前只记日期；非正数日无效；跨过多个游戏日只按当天执行一次，不补算中间日。 |
| `rank` | int 0–5 | 0 | 当前警衔；= `min(5, 已兑现有效晋升数)`（Q-04 已定：只算机会 1–6，六个里做成 5 个到 5 级） |
| `opps[1..6]` | 每项 `{state, day}` | `locked`/0 | 机会状态：`locked`（未到/未开放）、`open`、`done`、`missed`；`day` 完成日（逻辑编号 1–6 映射数组下标 0–5，不分配第七项） |
| `pendingReport` | 旧对象/空 | 空 | 既有 oppId、weekday 只能指向单项。新语义为未播贡献集合及可恢复的播报进度，表示方式见 U-12。旧字段仅迁移，不能覆盖同批其他贡献 |
| 越级受理历史 | 四位及旧档来源信息 | 新档已知 0 | D-101。无字段旧档的零位不可推定从未办理。已证实的位可逐项覆盖未知 |
| 延期贡献 | 六机会的待兑现集合及来源日 | 空 | D-100/104。与已兑现、已播及原始交易事实分离，不计入 rank、好感、服务或可播批次 |
| 维稳及巡逻 | 请求、三日证据、违规、结果、短访进度及结算资格 | 未触发 | 不用 missed 代替已反馈，不以 lastVisitDay 推定已接待。具体编码由存档实现选定 |
| `lastVisitDay` | int | 0 | 上次周五定访日 |
| `visit` | 对象/空 | 空 | 当前进行中的到访快照：`day`、`kind`（`fri/第三访等，兼容历史 d23`）、`phase`、`rankAtArrival`、`tierAtArrival`、`favorAtArrival`、`serviceUsed`、`contrabandUsed`、`purchaseAddiction`（购买环节已记 +1；整个购买环节只记一次，不按物品 ID/件数累加）、`contrabandAddiction`（上缴环节已记 +1；整个上缴环节只记一次，不按物品 ID/件数累加）、`overturnAddiction`（越权来源已记 +1；整笔只记一次）、`reductionItemIds`（本次来访已计入成瘾减少的物品 ID 列表，按 ID 去重）、`weeklyFavorGained`；来访结束时整个对象清空，不跨来访 |
| `pendingAddictionDelta` | int | 0 | 本次对话中累计、等对话结束才并入 `addiction` 的**正向成瘾增加**（≥0；购买/上缴/越权各来源分别受 +1 上限约束；按 D-61，每个自然周实际并入 `addiction` 的增加总量最多 +2，未用额度不结转） |
| `pendingAddictionReduction` | int | 0 | 本次对话中累计、等对话结束才处理的**成瘾减少**总量（正数表示减多少；赛纳普斯 10、奥克莫吸 1）；同一来访同一物品 ID 只计一次；若本次有有效正向增加成交，结算时忽略并清零 |
| `thanksPending` | bool | false | 上次灰线已治好回白，下次正常周五开场补“戒瘾感谢” |
| `lowPotencyFeedbackPending` | bool | false | 低药效待反馈：上次购买 `dream_dust` / `fanta_pill` 且实际欣快度 750–999（微弱）时置 true；下一次伦到访播专门反馈台词后清 false；独立状态，不得用当前成瘾度反推；不叠加连续低药效惩罚；旧档缺字段默认 false |
| `inspectionReplaceArmed` | bool | false | 盘查替换已说好、尚未消耗 |
| `evidenceRemoveDay` | int | 0 | 证据消除生效日（次日）；0=无待生效 |
| `stashDeliveries` | 列表 | 空 | 待投递：`{kind: "L3"/"L5", deliverDay, poolVersion, seed}`；周一执行后移除 |
| `contrabandTotal` | int | 0 | 晋升③累计价值（灰线只排除私留的梦尘与二、三档芬太片，一档芬太片交公计入。）；只增不减、不过期、不设上限（Q-08） |
| `inspection` | 对象 | 无 | 内部清查：`triggeredDay`、`paperDay`（周日）、`auditorDay`（下周三）、`status`（none/paper/auditor/done）、`result`（`pretty`/`barely`/`fail`/`betray` = 漂亮/勉强/翻车/卖人）、`bountyPaid`（赏金 250 只发一次） |
| `routineReview` | 对象 | 无 | 例行评查：`scheduledDay`（D-91 首次跨线报级次日周六）、`done`、`result`（good/neutral/warn）、`applied` |
| `reviewFlags` | 对象 | 无 | 评查后的后续台词标记：`lunReviewGood`、`lunReviewWarn`、`lunReviewedAtRank` |
| `patrolOpp7` | 文本 | `disabled` | ⑦ 预留字段：v0.1 **不读写、不加入**（Q-04，留到屠夫线更新），不计错过 |
| `deathPending` / `lunDead` | bool | false | 误事致死触发占位：v0.1 只写 `deathPending` 与日志；事件本体暂不制作，不自动断线（Q-10） |

**派生值命名（M0 已统一，二者都不是新的存档字段）**

- `addictionTier`（**成瘾档**）：白线或 `addiction == 0` → `0`；灰线 `addiction 1–4 → 1`、`5–8 → 2`、`9–12 → 3`。它决定「选项：越权可越几级」「菜单档位」「每日增量取哪一档」。
- `dailyExposureRate`（**每日越界增量**）：由 `addictionTier` 查表得到：`0 → 0`、`1 → 1`、`2 → 1.5`、`3 → 2`。它只表示**一天**的越界增量；不要把它和成瘾档混写成同一个 `d` / `tier`。
- `V` = 当前 `exposure`（越界值，0–30，可 .5）；`E` = 本周五结算后的**预期越界值**：
  - **`E = V + 5 × dailyExposureRate`**（白线 `dailyExposureRate = 0`，所以 `E = V`）。
  - 周五对话结束判定：`V ≥ 30` 或 `E ≥ 30` → 触发内部清查（清 0、冻结每日 tick 到下周三清查结束）；否则下周五再判。
- 写法约定：规格、注释、测试名里一律用 `addictionTier` / `dailyExposureRate`，不再写含糊的 `d`、`5d` 或“成瘾档对应每日值”。

**购买物品分类、化学成品检测与成瘾结算规则（2026-12-24 初版；2026-12-25 购买/检测修订 D-57–D-60；2026-12-25 每周总增加上限 +2，D-61）**

- **命名核实（2026-12-25）**：游戏实际 `GameItem.identifier` 为裸 ID（`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`、`pink_alt_injector`、`black_injector` 等）；`item_<id>_name/desc/flavor` 是本地化键，不是物品 ID。旧文档/旧代码的 `item_xxx` 写法统一视为旧别名；详细证据见 §4.1「物品 ID 命名核实」与 T-14。
- **麻醉品识别范围（灰线）**：「止痛药」是伦警官与玩家之间的剧情暗语（相识从止痛药开始），不是游戏物品 ID，也不是程序中的物品分类；程序不得创建或检查虚构的「止痛药」物品 ID。付费排除芬太片，涉及 4 种**带麻醉品标签**（`SetGameItemType("NARCOTIC")`）的物品：

| 物品 | 实际 identifier | 检测要求 |
|---|---|---|
| 奥克西莫注射器 | `pink_injector` | 不检测纯度 / 欣快度 / 毒性（无纯度及成分数据，无法自行制作） |
| 纳洛通注射器 | `pure_white_injector` | 不检测纯度 / 欣快度 / 毒性（同上） |
| 一小瓶“梦尘” | `dream_dust` | 检测**真实纯度、实际欣快度、实际毒性**（化学成品，按成品实际数据判定） |
| 芬太片 | `fanta_pill` | 不付费购买，仅私留或三档没收时检测**真实纯度、实际欣快度、实际毒性**（同上） |

- **特殊购买物品（灰线）**：

| 物品 | 实际 identifier | 标签 / 数据 | 判定 |
|---|---|---|---|
| 奥克莫吸注射器 | `pink_alt_injector` | 不带麻醉品标签（`MEDICAL` + `InitNarcoticRelief`）；有 `CHEMICAL_PRODUCT_TAG` 与真实纯度；检测真实纯度/欣快度/毒性 | **三项全满足才为有效治疗品**：真实纯度 ≥45%（`cut_product` 及以上，掺兑级）且实际欣快度=0 且实际毒性=0 → 成瘾 −1；不合格不产生治疗效果；同一次来访同一物品 ID 最多计一次 |
| 赛纳普斯注射器 | `black_injector` | 不带麻醉品标签（`MEDICAL` + `LUXURY_ITEM`）；无纯度及成分数据、不可自行制作 | 特殊允许购买；不需要纯度/欣快度/毒性检测；保留 −10 成瘾 |

- **化学成品检测机制**：
  - 伦警官能检测指定化学成品的**真实纯度**（`ChemicalProductHelper.GetPurity` → `CHEMICAL_PRODUCT_PURITY_TAG`，0–100；或真实条件 `ItemFeature.realCondition`）；他**不相信玩家修改过的显示等级/标签**（显示条件 `GetCurrentChemicalConditionId` 可被改；原版 `GetPurityGradeDifference` 正是显示与真实差异的检测依据）；真实纯度不达购买要求时**拒绝购买**。
  - 检测纯度**不代表**他能检测具体化学成分：他无法识别成品中混入了什么其他成分；因此合格纯度的药品仍可能具有很高的实际欣快度或实际毒性。
  - **固定检测范围**（只限这三项）：`dream_dust`、`fanta_pill`、`pink_alt_injector`。不得扩大到其他物品，也不得把纯度检测写成成分识别。
  - 常规池两针剂（`pink_injector` / `pure_white_injector`）与赛纳普斯（`black_injector`）不检测纯度/欣快度/毒性。
- **化学制剂成型机原液与配方规则**：配方只决定成品物品 ID；成品是否具有实际药效只由**原液中的实际成分**决定；选择配方不会凭空生成配方所需有效成分（`ChemFinisherRecipe.CanOutput` 只查液量/干燥，不查活性成分）；同一成品 ID 可因原液不同而有完全不同的真实纯度、欣快度和毒性；程序不能仅凭成品 ID 判断药效。
  - **示例 1**：原液 100% `liquid_nomore`（奥克莫吸），选择输出一小瓶「梦尘」→ 输出 ID `dream_dust`；因原液无 `liquid_dream_cap_extract`（梦帽菇萃取液），真实纯度 0、真实品级淀粉级、实际欣快度 0；即使改标签伪装高品级，伦仍检测出真实纯度不足并拒收。
  - **示例 2**：原液 45% `liquid_dream_cap_extract` + 55% `liquid_nightmare_extract`，选择输出一小瓶「梦尘」→ 输出 ID 仍 `dream_dust`；梦帽菇萃取液 45% → 真实品级掺兑级，伦通过纯度检测、愿意购买；他无法识别其中 55% 梦魇菇萃取液；成品可能具有危险的实际毒性，甚至导致死亡。（必须保留此例，体现“能测纯度、不能测成分”。）
- **欣快度与成瘾度判定（D-58）**：
  - 同时具有**欣快感与毒性**（注意不是“成瘾性”）的 3 种液体：`liquid_fanta`（芬太：欣快 10.0、毒性 2.0）、`liquid_nightmare_extract`（梦魇菇萃取液：欣快 0.25、毒性 4.0）、`liquid_nightmare_cap_mush`（梦魇菇糊：欣快 0.1、毒性 0.6）。另有 `liquid_dream_cap_extract`（欣快 1.0、毒性 0）等；成瘾度不按液体/物品 ID 查表。
  - **梦尘 / 芬太片成瘾增加规则**：按成品**实际欣快度**判断，不按物品 ID 判断；实际欣快度 **≥1000** 才属于有效成瘾度增加物品；<1000 不增加成瘾度；**750–999** 属微弱药效区间，不增加成瘾度，但记录待反馈状态（见下）。技术读取：`ChemicalFeedbackHelper.GetEuphoriaLevel(item)` 返回 0:<750、1:750–999、2:1000–1599、3:1600–2199、4:≥2200 → 有效 ≥1000 ⇔ 等级 ≥2；微弱区间 ⇔ 等级 ==1。
  - 购买环节只要成交至少 1 种有效成瘾品，本环节最多 **+1**，不按成交数量、物品种类或不同 ID 数量累加。
  - 奥克西莫/纳洛通注射器无纯度及成分数据、不检测，属于带麻醉品标签的常规池，成交即按有效成瘾品计（规则已明确，不列入待确认）；赛纳普斯/奥克莫吸不带麻醉品标签，不作为常规成瘾品池。
- **低药效反馈（D-58）**：当 `dream_dust` 或 `fanta_pill` 被购买且实际欣快度 750–999：本次不增加成瘾度；记录 `lowPotencyFeedbackPending=true`（独立待反馈状态，不得用当前成瘾度反推）；下一次伦警官来访时通过专门台词反馈上次药效太弱，随后清理该状态；不增加连续低药效惩罚或其他数值效果。示例台词（不是最终逐字稿）：「你上次给我的那批货，质量倒是过了关……不过药劲太淡了，几乎跟没有一样。」「下次给我弄点像样的。」
- **毒性与死亡判定（D-59）**：实际毒性 **≥750** → 触发死亡结局；**<750** → 暂不触发死亡结局。此为 MOD 自定义门槛（原版 `IsLethal` 为 ≥1000，不得改回）；不新增 750 以下中毒/身体不适/其他结局（留待后续版本讨论）。技术读取：`ChemicalFeedbackHelper.IsToxic(item)` 恰为 ≥750；`GetLethalDose` 为 floor(总量/1000)。欣快度与毒性是两个独立维度：欣快度决定成瘾度增加，毒性决定是否触发死亡；同一成品可同时达到两个门槛。
- **移除掺药水购买**：掺药水完全移出伦警官购买池。以下储水容器一律直接排除、不购买、不做任何药效检测（无论容器内实际含多少欣快/毒性成分）：`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank`。旧文档中“检出芬太/梦帽菇且欣快感微弱以上才收、否则‘我要的不是这种水’”的水检测规则全部删除。游戏另有 `bottled_water_premium`（瓶装泉水）未列入创作者排除名单，待确认（T-16），不得自行扩大/缩小范围。
- **烟 / 酒（D-56 继续有效）**：烟（白/灰线清单）为普通日用品、酒（仅灰线清单）为人物状态/剧情表现，均不增加成瘾度、不得归类为成瘾品；「止痛药」只是剧情暗语、不是独立物品 ID。
- **正向增加（仅灰线；D-61 每周总增加上限 +2）**：
  - **购买环节**：本次来访只要成交至少一种有效成瘾品（判定见上；烟、酒不是成瘾品；「止痛药」只是剧情暗语），购买环节合计 **+1**；无论成交多少种/件/不同 ID 都不再多加，绝不按不同 ID 分别累加。
  - **上缴环节**：交违禁品里有成瘾品实际成交 → 上缴环节合计 **+1**；无论多少种/件/ID 都只 +1；绝不按不同 ID 分别累加。
  - 购买与上缴上限**相互独立**，同次来访两个环节都触发合计最多 **+2**。
  - **越权成瘾品**：越级 >0 整笔只 **+1**（每次来访一次，不按物品/ID 累加）；与购买/上缴分别记账。
  - **每周总增加上限（D-61）**：D21 分线完成后的灰线，每个**自然周（周一–周日）**成瘾度累计增加总量最多 **+2**。当前每周只有一次固定周五来访，因此同一次周五来访三源合计：仅一个来源有效 **+1**、两个来源有效 **+2**、三个来源全部有效仍只 **+2**（不得 +3）；不允许通过来源触发顺序、物品数量或不同物品 ID 绕过每周总上限。未使用的每周额度不结转；本周达到 +2 后不产生负额度，也不影响下一周；下一次周五来访重新判断。成瘾度最终仍夹 0–12。
  - 同一环节重复成交不重复加；白线成瘾恒 0、不记任何来源。
- **成瘾减少（仅灰线购买阶段照收；白线不收）**：
  - 赛纳普斯（`black_injector`）：成瘾减少 **−10**；特殊允许购买、不检测。
  - 奥克莫吸（`pink_alt_injector`）：有效治疗品须**同时**满足真实纯度 ≥45%（`cut_product` 及以上）且实际欣快度 =0 且实际毒性 =0，才产生 **−1**；任一不满足无治疗效果。`liquid_nomore` 只是瓶内液体/活性成分 ID，不是物品 ID。
  - 同一来访同一物品 ID 的成瘾减少最多计一次（多支合规奥克莫吸注射器仍只 −1 一次）；不同 ID 分别计（赛纳普斯 + 合规奥克莫吸 = −11）；去重记录 `visit.reductionItemIds` 只属当前来访，随 `visit` 清空，下一次来访同一 ID 可重新计。
  - 技术判定：真实纯度 `GetPurity(item)`；欣快度等级 `GetEuphoriaLevel(item)`；毒性 `IsToxic(item)`。**注意** `GetEuphoriaLevel==0` 只表示 <750、`IsToxic==false` 只表示 <750，不能证明“实际为 0”；精确等于 0 的读取方式见 T-15（待确认/由小D核对）。
- **增加优先于减少（对话结束统一结算）**：
  - 同一次来访中，成瘾增加三个来源**相互独立**、各自上限 **+1**：购买环节 +1、上缴环节 +1、越权支付成瘾品 +1（越级 >0 且当面收下合格成瘾品才记）；重复触发/多种多件多 ID 均不累加；三源合计受 D-61 每周总上限 **+2** 约束（单源 +1、两源 +2、三源全有效仍只 +2）。
  - **只要同一次来访中任一来源产生有效成瘾增加**，就只结算成瘾增加，本次**所有成瘾减少物品均不生效**：不参与结算、不与成瘾增加值相抵消、不结转到下一次来访；即使减少先记录、增加后记录，结果相同。
  - **每周额度用尽不改变优先判断**：即使本周已通过前两个来源达到 +2，第三个来源的有效增加行为虽然不能再增加数值，仍属于本次来访中发生的有效增加行为；不得因此允许本次任何成瘾减少生效，不得让赛纳普斯或合规奥克莫吸注射器抵消增加，也不得将未生效的减少结转到下一周。
  - 只有本次**没有任何来源**产生有效成瘾增加时，才结算已去重的成瘾减少。
  - 下一次来访（下一自然周）重新判断并重置每周额度：`visit`（含 `purchaseAddiction` / `contrabandAddiction` / `overturnAddiction` / `reductionItemIds`）、`pendingAddictionDelta`、`pendingAddictionReduction` 全部清空，上一次未生效的减少不结转、未使用的每周增加额度不结转、不影响下一次来访。
  - **叙事依据（创作者 2026-12-24 确认）**：玩家一边给伦警官解毒药、一边又给他毒品并要求他越权办事，实际上是一边帮助他戒断、一边利用他的依赖；两种行为不能同时获得收益。
  - 结算式（D-61 后）：`addiction = clamp(addiction + delta, 0, 12)`，其中 `delta = hasIncrease ? +min(pendingAddictionDelta, 2) : -pendingAddictionReduction`（每周未使用额度不跨周结转；`pendingAddictionDelta` 仍按来源累计记录，实际并入最多 +2）；`hasIncrease` = 本次来访购买 / 上缴 / 越权任一正向来源已成功记录（含额度已满后的第三来源）。
  - 灰线最终成瘾为 0 → `line=white`、`thanksPending=true`、`addiction=0`；白线恒 0；未定线（`line` 为空）只清 pending、不改 `addiction` / `line`。
  - 边界例：成瘾 12 时同场成交赛纳普斯与合规的 `pink_alt_injector`（无增加）→ 12 − 10 − 1 = **1**（仍灰线，不是 0）。
- **临时记录清理**：
  - 结算后 `pendingAddictionDelta` 与 `pendingAddictionReduction` 均清零。
  - `visit.reductionItemIds`、`visit.purchaseAddiction` / `contrabandAddiction` / `overturnAddiction` 等本次来访临时记录随来访结束（`visit` 清空为 `null`）一起清理，不得污染下一次来访。
  - 增加与减少的记录顺序不影响结算结果：减少即使先记录，只要本次最终存在有效增加成交，结算时也不参与。
  - `lowPotencyFeedbackPending` 属跨来访的待反馈标记（不是本次来访临时快照），在下次来访播完反馈后清理，不得随 `visit` 一起丢失。

**D-61 每周总增加上限：规则测试用例（2026-12-25 写入设计规格；仅设计，不代表已修改测试程序或代码）**

1. 购买有效成瘾品 +1，上缴有效成瘾品 +1，越权支付有效成瘾品 +1：最终只增加 **+2**。
2. 购买 +1、上缴 +1，之后发生有效越权支付：最终仍然只增加 **+2**。
3. 三个来源全部有效，同时成交赛纳普斯或合规奥克莫吸：所有减少均不生效，最终增加仍为 **+2**。
4. 只有购买来源有效：增加 **+1**。
5. 购买与上缴有效：增加 **+2**。
6. 下一周再次发生三个来源有效增加：仍可重新增加 **+2**，不受上一周额度影响。
7. 分支前 D12、D16、D21 三次机会的规则和初始成瘾度不受每周上限影响。
8. 成瘾度为 11 时，三个来源全部有效：最终成瘾度为 **12**，不得超过上限。
9. 成瘾度已经为 12 时，三个来源全部有效：仍保持 **12**；增加优先于减少规则仍然生效。

> 以上用例目前仅写入设计规格，**尚未写入任何测试程序，也未修改 C# 代码**；现有代码基线 `0b6ad2c` 的测试覆盖的是旧规则，不代表 D-61 已实现或验证。

### 5.2 基础单元

#### U-00 工程骨架与调试工装
- **触发 / 前置**：`IMod.Init(ModManifest)` → `OnEnable()`；需要 DLL 与清单被官方加载器接受。
- **原生依赖**：`IMod`、`ModManifest`、`ModLog`、`ModHelper.AddDebugPanel / AddDebugFunction`、Harmony（由加载器/自身 id 管理，`OnDisable` 用同一 id 撤销）。
- **读取数据**：`manifest.ID`、`ModHelper.GetGameVersion()`（写进日志）。
- **修改数据**：无游戏数据；注册 F9 面板“Plot Expansion”（按钮：打印当前状态、设好感、设成瘾、设越界、设天数、设警衔/机会状态、重置本模组数据）。
- **对话/选项**：无。
- **结束条件**：`OnDisable` 时释放。
- **保存状态**：无（不持久化）；`OnDisable` 释放按钮、撤销全部补丁与订阅；退出无残留。
- **游戏内测试**：① 放 DLL 后进游戏，F8 应见模组日志与版本号；② F9 出现“Plot Expansion”面板且按钮能改测试数值；③ 回主菜单再进档不报错、模组不重复加载；④ `mod-scan` 检查无被拒绝能力（只打游戏类型补丁 + 官方接口，预期通过，待实测）。

#### U-01 状态存储与读档防护
- **触发 / 前置**：首次访问某一局状态；换档/新游戏/读档事件。
- **原生依赖**：`ModHelper.SetModData/GetModData`（按局保存，新游戏清空）；`ModHook.OnGameLoaded*`、`OnNewGameStarted`；可参考 CorpPresence 的 `SaveBinding` 思路但**不**直接用它的强绑定实现（我们走官方接口）。
- **读取数据**：`lun_state_v1` JSON；`PlayerStore.runID`（用于日志/校验）。
- **修改数据**：写回 `lun_state_v1`；schema 缺省迁移；解析失败不覆盖原串并记日志（保留坏数据供排查）。
- **对话/选项**：无。
- **结束条件**：每次安全点写回后结束本次保存；读档/新游戏事件处理完毕即结束。
- **保存状态**：§5.1 全部；任何字段变化后标脏，在安全点（来访结束 / 对话结束 / 日切）写回；要求读档后状态与存档前一致。
- **游戏内测试**：① 改好感/越界/机会状态后存档、退主菜单、读档，数值不变；② 新建第二局，确认新局是默认值、不影响第一局；③ 人为把 JSON 改坏（测试存档）后读档，模组不崩、日志有记录、不覆盖原值。

#### U-02 日历、日切与统一调度器
- **触发 / 前置**：每日开始/结束；固定日期或条件事件。
- **原生依赖**：`StoreStation.GetDayCounter()`（1 起，D1=周一 → 星期 `(day-1)%7`，周五=4）；官方 `ModHook` 日切钩子；必要时 Harmony 补 `PlayerStore.BeginDay/EndDay`；`StoreClientManager.AddClient`。
- **读取数据**：`day`、`weekday`、`lun.phase/line/addiction/exposure/frozenUntilDay/lastExposureTickDay/opps/visit`。
- **修改数据**：调度表决定的 `lun.*`（见各单元）；每日 tick 的越界（U-21，受 `lastExposureTickDay` 持久化去重保护）；次日/周一投递标记。
- **对话/选项**：无。
- **结束条件**：每个日切/生成钩子执行完毕。
- **保存状态**：`lastVisitDay`、各事件日期、`frozenUntilDay`、`lastExposureTickDay`、待生效队列；处理失败只记日志不阻断原版日切，每个日切完成后落盘。
- **游戏内测试**：D19 不定访，D20/D24 旧事件不生成。D21 第三次机会，D26 起每周五定访，D29 两线生成①，② 仅在 D36 或 D41 生成一次（U-25）。在相邻日期和重复日切检查不误触、不重入。

#### U-03 伦警官顾客外壳与来访分发

- D-102 覆盖所有正式故事来访。仅在原 CanEndDay 为真且本档、当日、有实际可推进目标在队列或柜台时改为假。沿用提示，不置 dismissable=false。逐实例解除，不得绕过别人的锁。保留拒绝、柜铃和举报。生成失败、离场、被移除、跨日、切档、异常孤儿均清本实例，记录释放原因。验证原版与模组多客、未开店、重新开店和异常阻断。
- **触发 / 前置**：调度器决定“今天要生成一个伦的顾客”；只在生成顾客阶段加入队列。
- **原生依赖**：`StoreClientManager.AddClient`（或 `clientStack` 插入；优先官方 `OnGenerateCustomerVeryLate` 钩子）；`StoreClient` 字段；原版素材：`spriteName="officer_lun"`、`displayName` 用 `name_lun` 本地化或中文名“伦警官”、`bubbleColor="sec"` / 安全阵营；`dismissable=true`。`ModHelper.SetClientSource` 或官方钩子自动标记。
- **读取数据**：`lun.visit.kind`、`phase/line/rank` 等（决定用哪套对话）。
- **修改数据**：生成对应 `StoreClient`；设置 `identifier`（建议前缀 `plotlun_`，如 `plotlun_fri`、`plotlun_d29`、`plotlun_battery`…）；初始化 `mainDialogue`、`allDoneDialogue`、`tryInterceptDismiss`；写入 `lun.visit` 快照。
- **对话/选项**：按 `kind` 分发给 U-10/U-11/U-24/U-25 等；不在对话里写业务数值计算。
- **结束条件**：对话结束动作里统一调用“本次访问收尾”；到店顾客离开。
- **保存状态**：`lun.visit.*`、`lastVisitDay`；结束后 `lun.visit` 清空并落盘。
- **游戏内测试**：F9 触发“明天伦来访”，观察入口名字/立绘/气泡颜色正确；和他对话完确实离开；同一天普通顾客排队不受影响；确认顾客说话前有“来自 Plot Expansion…”的来源行（若官方钩子加入）。

#### U-04 对话构建与动态选项
- **触发 / 前置**：任何需要多句台词/菜单的节点。
- **原生依赖**：`Dialogue.SetText(title, text)`、`NextDialogue()`、`AddChoice(choiceItem, name, description, nextDialogue, action, choiceEnabled)`、`SetEndAction(action)`；选项图标沿用游戏已有做法（CorpPresence 的 `Compat.ChoiceIcon()` 思路，需核实用哪个物品图标）。
- **读取数据**：状态决定可选项与置灰。
- **修改数据**：无直接游戏数据；选项回调调用业务单元。
- **对话/选项**：所有“需要帮助/交违禁品/没事/还有事吗/算了/没事”循环由统一构建器生成；选项顺序固定：需要帮助、交违禁品、没事（用掉后移除已用项）。
- **结束条件**：点“没事”→ 收尾并让伦离开；子菜单“算了”→ 只返回上级，不扣额度。 上缴按 D-67、D-83 区分白 0 取消与白 1 目击退回。
- **保存状态**：`lun.visit.*`（已用额度/阶段）。
- **游戏内测试**：① 逐一点三个选项，确认进入对应模块且返回后只剩剩余项；② 0 级时“需要帮助”不出现在菜单或不可选（以文档为准：0 级菜单只有 交违禁品/没事）；③ 好感不足项显示禁用，点了没反应；④ 长对话滚动/多行不重叠（实机看 UI）。

#### U-05 按铃、预算耗尽与来访阶段机
- **触发 / 前置**：购买阶段结束；玩家按铃；预算用完。
- **原生依赖**：`StoreClient.tryInterceptDismiss`（`PlayerStore.TryPlayerDismissCurrentClient` 会清空并调用它；返回 true 即拦截本次遣散）；`dismissable`；`acceptDealDialogue/allDoneDialogue` 流程；`DialogUIManager.CurrentClientLeave`；原版预算耗尽自动收尾（记忆：`StoreClientInstance.IsClientBusinessDone` / `allDoneDialogue`）；具体“进入购买→进入近况”的切换方法仍需 Spike S-01 确认。
- **读取数据**：`visit.phase`（buy/nearness）、`client.GetBudget()`、`visit` 是否存在。
- **修改数据**：设置 `tryInterceptDismiss` 回调；购买结束置阶段；近况阶段按铃仅忽略、不离开。
- **对话/选项**：购买结束轮到伦说“最近怎么样”三选一（U-15）；按铃/花完都必须走同一入口。
- **结束条件**：只有选“没事”或对话结束动作才 `CurrentClientLeave`；普通顾客、屠夫线不受影响（仅对 `plotlun_` 前缀生效）。
- **保存状态**：`visit.phase`。
- **游戏内测试**：① 购买阶段按铃 → 人留、进近况（一件没卖也一样）；② 买满/花完预算 → 自动进近况；③ 近况阶段按铃 → 无反应，仍能选“没事”；④ 同一天普通顾客按铃仍正常离开；⑤ 中途退出游戏再读档不会卡在残留客户（至少不报错）。

### 5.3 剧情与周五主链

#### U-10 前期三次机会与分线（D12 / D16 / D21）

- D-105 约束每次养伤专访的累计正增量。只在满足原有条件且确实生效时消耗该访一次额度。D12 原生逐件 +1、D16 原生 +2 和 D21 自定义逐件 +1 都要在交易生效处受限。不得只在 D21 截总数，或把第一次普通交易、好感位、长对白位当成已增瘾。后续实售仍完整执行其他副作用，保留真实治疗。
- 保存与去重以本档、本访为界，反复回调、同访重入、查无返回和可恢复存读档不得重发；旧档保留既有数值，不能按新档上界强降。缺少当访历史不得仅凭已有成瘾或曾成交推断，单测迁移。
- 验收按旧样本 E 同等有效交易复现 0→1→2→3→4，D29 到店 4。D26 若另有合格私留上缴则 5。D16 单件只能 +1，单访多件只 +1，不能用其他访空额度。D21 强离及跳日补定取限额生效后的实际值。
- **触发 / 前置**：D12（周五）、D16（周二）沿用原版三/前段顾客；D21（周日）由本 mod 新增。D19 起关闭原版 D20/D24。 D11/12/16/21 摆芬太片先按 D-72 拦截。
- **原生依赖**：`StoreClientManager.CheckStoryLineOfficerLun`（保留 D11/D12/D13/D16。M3 只过滤两个旧事件并恢复既有追踪，不要求整体跳过原版函数）；原版 `CreateOfficerLunShot / CreateOfficerLunBackOnDuty` 提供 D12/D16（保留买药流程，成瘾正增量受 D-105 约束）；D21 用自定义 `StoreClient`（外壳 U-03，旧标识 plotlun_d23 兼容读取，调度按 D-85，标识与日期解耦）；商品/标签复用 `NARCOTIC`、`MEDICAL`、`black_injector`。
- **读取数据**：`StoreStation.GetDayCounter()`；`storeClientData.lunAddictionLevel`；玩家放上柜台的物品类型/标签；是否给过药。
- **修改数据**：
  - 好感（Q-01）：D12 / D16 / D21 三次中，每次**完成交易**（柜台交易结算完，不是按铃遣散、不是拒绝）→ `favor += 10`；按铃遣散/未成交不加。初始 0，D26 定访到店前仅计这三次成交，好感为 0、10、20 或 30。
  - 分线（D-78）：第三访正常结束或盘查强制终止时，在已生效原版交易回调之后、访客引用清理之前统一收尾。仅当前存档会话、当前访客且 phase=pre 可提交一次。取实际 lunAddictionLevel 夹至 0–12，写 addiction、line（0 白，否则灰）、phase=post、thanksPending=false。禁止从到店快照定线。归白感谢只适用于后续灰转白。
- **对话/选项**：D12/13/16 按 D-72、79，D16 与第三访按 D-80/81。普通药不抹除既有依赖。第三访未成瘾拒赛纳普斯，有依赖按否认历史分派。保留实际治疗效果与交易资格的区别。
- **结束条件**：D21 最终收尾定线，查无恢复时暂不定线。未接待则当天关店补定，跳日或读后续日仍为 pre 时在调度前补一次，不补访、不补交易；此后不可再改线（除灰→白后锁白）。
- **保存状态**：`phase`、`line`、`addiction`、`thanksPending`、原版 `lunAddictionLevel` 只读、不主动清零。
- **游戏内测试**：用新档或跳到 D12：① 三访只给普通药 → 最终白（成瘾=0）；② D12 给有效成瘾药且未治至 0 → 最终灰；③ D20/D24 不再出现原版卖盈余/原版突击盘查；④ D21 给成瘾药 → 下周五按灰线；⑤ D21 给普通药/什么都不给 → 保留已有成瘾，结算为 0 才锁白；⑥ D12/D16/D21 各完成一次交易 → 每次好感 +10（D26 到店前最多 30）；同一次改为按铃遣散 → 不加好感、也不成交。

**接入约束（D-78–86）**　D21 唯一第三访，D26 起每日越界。以下约束也适用于 U-11、U-12、购买和上缴，覆盖旧示例。

- 复用 d12RefusalSpoken 与 d12MedicalSold，前者由专句实际触发写入，后者扩为 D12 合格养伤药实售（含仅梦尘）。不得仅用 MEDICAL、摆放、付款意向或 earlyTradeMask 推断。两者独立保存。先按前者决定原版或记忆版，再由后者决定是否谢药。D13 举报致谢只在 D16 正常出口、遣散前串接 LEN-D16-REPORT-01/02 一次，不依赖这两个字段。旧档既有 true 保留，缺少证据不反推成交。
- 到店快照控制长短句，单访共享长句门禁。依赖时否认、奥克莫吸完整介绍各按存档记一次。只见过但未否认不得跳过首次，见过若无独立消费点可从会话观察，不新增独立布尔。同一事件的原版句与模组句择一，摆放否认和后续成交感谢各自去重，禁止吞原始成瘾回调或重复治疗。单独记忆变化也要触发保存。
- D26 按 D-82。正常成交选 LEN-D26-TRANS-01，否则 02，再接 03 一次，不叠加后续周五过渡。成功、查无、部分失败三条路径分开。接入仅取剧情分支已合入的定稿，未确认文字保留事件接口。
- [交互复核](len-interaction-review.md)列出原版证据、补测及 O 项条件。勿把前期标签直接用作正式购买池。

- D-83：购买及上缴共用来访级盘查记录。购买查无回原阶段，同一访客保留已成交、预算、反馈及结算进度。上缴查无回近况并禁用本访上缴。查获或再次明确违规统一收尾，后者不得重复处罚。先过滤重入、重放和同一次退回，再识别新的违规行为。无普通拒售自动升级，按 D-96 只以最终查获计算原版声望损失。查无零奖扣，不按目击或反悔另罚。
- D-84：剧情拦截 → 当前路线和阶段的具体物品 → 成品实值及标签 → 普通类别 → 未匹配拒收。灰线普通医疗品摆放触发 D-84 原句，无交易效果。不能覆盖前期养伤、白线医疗、奥克莫吸或赛纳普斯的独立规则。
- D-85/86：第三访成交位仍为 4，lastEarlyDay 兼容 21 与旧 23。验证日程只发一次、关店补定、跨日读回、旧档回拨。日切须独立于访客队列，先校验会话、必要时补定，再处理 D-54，最后取来访快照。即使增长函数返回 false 也要保存水位变化。不得新设待转正路线。

#### U-11 每周五定访调度
- **触发 / 前置**：D21 定线完成，D26 起逢周五，每天最多一次。D26 是 0 级首访，按实际路线购买，无报级、预警或服务，近况仅交违禁品 / 没事。 D-104 失败短访优先替换该日普通定访，不能同时排两人，短访不生成购买预算、不进常规开场。
- **原生依赖**：`OnGenerateCustomerVeryLate`（或 `GetNextClient` 补丁）→ `AddClient(LunVisit)`；用 `StoreStation.GetDayCounter()` 判定。
- **读取数据**：`day`、星期、`lastVisitDay`、死亡/被捕等终局标记（若 `lunDead`/`lunArrested` 则不再来；v0.1 仅在致死占位时用）。
- **修改数据**：生成 `plotlun_fri` 顾客；写入 `lun.visit`（`kind=fri`, `day`）和排队预览（实际开场复核）及到店快照（`rankAtArrival`、`tierAtArrival`、`favorAtArrival`）；`lastVisitDay=day`；重置本次 `serviceUsed/contrabandUsed/` 计数。
- **对话/选项**：开场走 U-12/U-13，购买走 U-14，进入近况 U-15。
- **结束条件**：本次对话“没事”结束 → 清 `visit`，落盘。
- **保存状态**：`lastVisitDay`、`visit`、每周计数。
- **游戏内测试**：D19 不生成定访。D26、D33、D40、D47 各一次，D26 好感 30 也无预警；杰克逊、塞尔皮科等同日顾客不被覆盖。非周五不生成定访，专访独立判定。

#### U-12 后续正常周五开场（D-88–91）

1. 实际进入开场时固定本次路线、rankAtArrival、tierAtArrival、favorAtArrival 和本批事件。生成排队只作预览。未接待、跳日、专访不得消费或清空。D26 仍用专用开场，不结④。D33 起先检查是否短访，正常开场先原子兑现到期贡献，再冻结等级、好感、预算与本批。延期不改变原版举报奖励。
2. 有 thanksPending 先谢，再按 ⑥社区维稳 ＞ ③累计上缴500 ＞ ②换电池 ＞ ①值夜班 ＞ ④举报商人 ＞ ⑤退休派对 描述贡献。取最高项主要版，2–3 件余项各用次要版，4–6 件直接接统一概括，确认整个冻结集合。⑥无次要版。失败只走 D-104 独立短访，不入集合。零项跳过描述。D47 遵循 D-63。
3. 与上次已播警衔比较，仅实升时报一次实际等级。普通单升按路线，实升 ≥2 共用集中表彰，4→5 直接回忆 D12，跨级到五只取集中表彰前两句接回忆，按等级依次口头覆盖全部新增功能（1 自动预警、2 盘查替换、3 收缴物资、4 证据消除、5 治安部物资）。已报五级后只述新贡献，无单独表彰，不报六级、不重复功能。功能介绍与实际可用资格分离。
4. U-13 独立判断预警，再发购买需求。没有晋升也可预警。已完成的开场模块不重复，常规播报不修改奖励或警衔。
5. 同访菜单按实际到店快照。开场前已完成的晋升本访可见；开场后③等通常即时兑现，D-100/104 除外，不刷新本访菜单或倒插报级，下次实际开场播。原版和模组同帧事件按提交先后分批。

**存档契约（建议实现，字段名未锁定）**　保留达成事实，已播 ⊆ 已兑现 ⊆ 有效达成。用已兑现减已播生成本批，未兑现不得伪装为可播 done。旧档已兑现事实不得再次入账。推荐以已播机会集合做差集，或持久化未播 ID 集合；六项只需六位。按冻结批次确认，不能清空后来新增的项。独立记录或可靠推导上次已播等级：整批原子确认且历史完整时可由已播有效项计数封顶 5 推导。若支持中途落盘，应保留冻结批次、目标与原报级、下一未完成模块/句位置，或证明该区间不能落盘。事件描述完成不等于等级已播。报级确认与 U-23 排程共同提交，重复回调不能再排。中断恢复原批，未确认不得吞掉；后续新增另批。跨槽、runId、访客及操作号隔离。严格字段白名单、取值、旧档和降级回归见交互审查。 读写须无条件核对 rank 与 min(5,done 数)，不能只在存在 earned 时核验。无法证明历史一致则保留原文并隔离，不自动追扣或补发。

**验收**　同日及跨日、逆完成顺序、周五开场前后、未接待积压、同访③、1–6 件、4→5 两贡献、5→5、一档预警好感 29/30、重载与多次回调。详见[晋升复核](len-interaction-review.md#晋升复核)。

#### U-13 盘查预警
- **触发 / 前置**：1 级起、每次周五到店时；**到店时好感 ≥30** 才播；自动、免费、不在菜单。
- **原生依赖**：`StoreClientManager.dayUntilInspection`（剩余天数）、`inspectionSeeded`（是否已登记盘查倒计时）；`SecData.GetTotalTraffickingCrimes()` 与盘查生成门槛（≥50）。**Q-11 已定：只是台词、不改盘查日期**；有倒计时就不带“保不准会提前”的唬人语气（按文档原句），没有倒计时/未激活就说“最近你的店没什么问题”。
- **读取数据**：`favorAtArrival`（到店快照，不是买完后的值）、`rankAtArrival`、`line`?（白线也播）、原版盘查倒计时状态。
- **修改数据**：无（纯信息）。不写 `dayUntilInspection`、不改盘查日期。
- **对话/选项**：无选项；两句之一：有风声报 `过 x 天`（x 取原版倒计时，需核对取整/口径；“保不准会提前”只是台词，**不修改** `dayUntilInspection`），没有倒计时/店里干净说“最近你的店没什么问题”；台词草稿【待定稿】。
- **结束条件**：播完或跳过（<30 或 0 级）→ 购买。
- **保存状态**：无（不改动）。
- **游戏内测试**：① 1 级、好感 30 → 开场有预警且 x 与 F8 打出的 `dayUntilInspection` 一致；② 好感 29 → 不播、之后买完到 40 也不当场补播；③ 0 级不出；④ 盘查倒计时未激活/无犯罪值时 → 说“最近你的店没什么问题”，不出现“过 0 天”怪句；⑤ 播报前后 `dayUntilInspection` 数值不变（Q-11 只是台词）。

#### U-14 购买阶段
- **触发 / 前置**：每周五、开场之后；`visit.phase=buy`。
- **原生依赖**：`StoreClient` 购买配置（`clientBuyingTagList / clientBuyingIdList / clientBlackTagList / willAcceptItem`、`clientIntent=BUY 或 SELLNBUY`）；`SetBudget`；`OnItemBought` 或 `OnItemSold` 钩子（取实际成交）；预算 `client.GetBudget() / GetBudget()<=0` / `IsClientBusinessDone`（Spike S-01）；化学成品检测用 `ChemicalProductHelper.GetPurity` / `HasChemicalPurity` / `GetCurrentChemicalConditionId` / `GetPurityGradeDifference`、`ChemicalFeedbackHelper.GetEuphoriaLevel` / `IsToxic` / `IsLethal` / `GetLethalDose`（见 §4.1）；物品类型用 `GameItem.IsGameItemType("NARCOTIC")`；`ChemicalFeedbackHelper.QueueFeedbackClient`（原版回访来源，需屏蔽伦的成交触发）。
- **读取数据**：`rankAtArrival`、`day`、`line`、`addiction`（成瘾档仅灰线）；D26 首访即按下列白 / 灰清单；不检测任何水容器；物品实际 identifier、物品类型/标签、化学成品真实纯度、实际欣快度、实际毒性；预算。
- **修改数据**：预算 = `随机(10–50) + 2*day + 25*rankAtArrival`（每次生成时随机一次，整场不变）；购买成功：`favor += 10`（受每周 +20 上限约束，见 U-21）。购买环节成瘾判定（仅灰线）：`dream_dust` / `fanta_pill` 按成品**实际欣快度**判定——≥1000 为有效成瘾品，<1000 不计；`pink_injector` / `pure_white_injector` 无纯度及成分数据、不检测，按常规麻醉品池计有效成瘾品（规则已明确，不列入待确认）；首次有效成交或实际没收时记 `pendingAddictionDelta += 1` 并置 `visit.purchaseAddiction=true`（整个购买环节只 +1，绝不按种类/件数/不同 ID 累加；最终实际并入受 D-61 每周总上限 +2 约束）；若 `dream_dust` / `fanta_pill` 实际欣快度 750–999 → 置 `lowPotencyFeedbackPending=true`（不 +1 成瘾；下一次来访播低药效反馈）；灰线购买阶段成交治疗药：赛纳普斯（`black_injector`）−10（不检测）；奥克莫吸注射器（`pink_alt_injector`）须同时满足真实纯度 ≥45%、实际欣快度=0、实际毒性=0 才 −1，否则无治疗效果；按物品 ID 去重记入 `pendingAddictionReduction`（同次来访同 ID 只计一次，不同 ID 分别计；仅在本次三源均无有效增加时结算）。真实纯度不达购买要求的梦尘拒收（具体纯度门槛未明确，待 Q-16 / T-16 确认；示例 45% 通过、0% 拒绝）。
- D-98 保留原版亏本提示、预算耗尽。先确认实际成交及适用感谢，再唯一转入近况，专访守原出口。低药效下次见面播一次，D29 请求前可播，纯失败短访不消费。
- D-97 烟草假标拒收。以真实上台动作和实例去重，重新取放算新动作。102-REV2 的 StoreClient.OnItemPlaced → ClientExposeFeature 对非 isAug 调用 ModReputation(clientFaction, -4, true)。以该路径为扣值来源，伦好感按同额映射，非原生好感。排除议价 OnFeatureExposed 的 −1。原版已揭示特征可能不再回调，重摆要重读实际标签；原生已扣或已播须避免双发。先做不落罚的对照。
- D-98 三档没收只收台上可验证的对应物件及数量，不付钱、不扣预算、不加购买好感、不计③，不按购买成交回放。先核实际收取，再判 D-59 致死，存活才按 D-58/76 处理有效药效或低药效。
  - 白线按 D-73 收食物、烟、普通医疗品及奥克莫吸。酒精、奥克西莫、纳洛通、赛纳普斯、水容器拒收。梦尘和芬太片 0–1 级查、≥2 级警告拒收。
  - 灰线付费购买食物、烟、酒、奥克西莫、纳洛通、梦尘、奥克莫吸及赛纳普斯。芬太片按 D-75/76 分档拒收或没收。灰线拒收普通医疗品，摆上时按 D-84 提示。
  - 烟、酒不是成瘾品、不涨成瘾；「止痛药」只是剧情暗语，不得创建或检查虚构物品 ID（常规池是 3 个实际物品 ID，不是虚构分类）。
  - **掺药水全部移出购买池**：`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不检测（无论含多少欣快/毒性成分）；不得再实现旧“检出芬太/梦帽菇且欣快感微弱以上才收 / 我要的不是这种水”逻辑。
  - 非清单物品原版不收。
- **结束条件**：预算耗尽 / 玩家按铃 / 玩家不再放东西由按铃结束；进入 U-15；对话结束结算成瘾。
- **保存状态**：`visit.purchaseAddiction`、`pendingAddictionDelta`、`pendingAddictionReduction`、`visit.reductionItemIds`、`weeklyFavorGained`、`purchase flag`、`lowPotencyFeedbackPending`。
- **游戏内测试**：按[交互修订和验收矩阵](len-interaction-review.md)执行。覆盖七种水容器、灰线两种免检针剂、真实纯度与毒性、治疗三条件、预算、按铃和异常恢复。

#### U-15 近况三选一与循环菜单
- **触发 / 前置**：购买结束，伦问“最近怎么样？”。
- **原生依赖**：`Dialogue.AddChoice` + `choiceEnabled`；选项循环（返回/刷新下一句菜单）；不需要交易。
- **读取数据**：`visit.serviceUsed`、`visit.contrabandUsed`、`rankAtArrival`、`line`、`favor`、`tier`。
- **修改数据**：更新 `visit.phase=nearness`；用掉服务/交违禁品后相应计数 =1；选择“没事”设置结束。
- **对话/选项**：已有原句：“……行，先这些。对了，最近怎么样？”选项：**需要帮助 / 交违禁品 / 没事**。用掉一个后显示“还有事吗”，只列剩余未用项 + 常驻“算了 / 还帮不上忙”（不算用掉、不占名额）。0 级：无“需要帮助”或该项隐藏（只能交违禁品/没事）。白 1 只有自动预警，无可请求服务，建议隐藏空入口，旧菜单误入提供免费返回。灰 1 按 D-29 实际越权资格判定。已有服务但好感不足沿 D-13 置灰。
- **结束条件**：点“没事” → 结束访问；子模块返回 → 回本菜单重新计算。
- **保存状态**：`visit.serviceUsed/contrabandUsed`、`visit.phase`（若中途存档）。
- **游戏内测试**：① 三个选项依次点，确认用掉后消失、未用项保留；② “算了”不消耗次数；③ 0 级菜单只显示交违禁品/没事；④ 额度用尽只剩“没事”；⑤ 全部菜单文字无截断。

#### U-16 服务菜单与越权

- D-101 目标级 2/3/4/5 对应位 1/2/4/8。按实际越级受理原子提交后置位，不能用菜单、资格、扣费尝试或待执行标志替代。失败回滚不留位，重复回调不重扣。普通办理不写。跨级逐项读历史，已知未办用常规版，办过仍灰用转正式版，办过已白用回顾版，未知用通用版。不宣称执行，收缴池与治安部池独立。白名单、范围 0–15、跨槽和旧档迁移须复测。
- **触发 / 前置**：近况点“需要帮助”；按到店快照 `rankAtArrival` + `tierAtArrival`（成瘾档）出菜单。
- **原生依赖**：`Dialogue.AddChoice`（置灰用 `choiceEnabled`）。
- **读取数据**：`rankAtArrival`、`tierAtArrival`、`line`、`favor`、`inspectionReplaceArmed`、`visit.serviceUsed`、是否已有储物格（`dumpingGroundStashFound`，L3/L5 前置只决定是否给出提示，不到扣费时）。
- **修改数据**：选中项时：检查好感是否足够（不够该选项禁用）；够 → 立即扣好感、加越界（`exposure += 基础值`，越权再 +1），置 `visit.serviceUsed=1`；灰线越权额外记 `pendingAddictionDelta += 1`（越级>0）并**当面收下价值 ≥ 50×越级等级、带成瘾品标签的物品**（Q-07；不足/不带标签不成交，该项置灰或返回重选）。免费项不进菜单。
- **对话/选项**：服务名称/代价以文档 A1/H 为准；越权子菜单按档位列可越目标（档1越1级、档2越2级、档3越3级），每项显示目标等级与消耗（价值 = `50×越级等级`，按带成瘾品标签的物品）；0 级没有“需要帮助”；服务菜单里“盘查替换”已生效时置灰；“越权”放最后。若越级 0（本职）不出现越权项。所有“好感不足/成瘾品不够”置灰用 `choiceEnabled=false`。
- **结束条件**：选定一项且付费成功后 → 进入对应服务（U-17/18/19）；点“算了/返回” → 回近况，`serviceUsed` 不变；若服务前置失败（如无储物格）→ 不扣费并返回菜单。
- **保存状态**：好感/越界当天写状态；`visit.serviceUsed`、`addiction delta` 等结束统一结算。
- **游戏内测试**：① 各级别菜单项是否正确（1–5 级、白/灰、各成瘾档）；② 好感不够项灰掉；③ 扣费当场生效（F8 看状态）；④ 越权 2 级档 2 做 4 级：−30 好感、+4 越界、当面交价值 100 带成瘾品标签的物品、对话结束 +1 成瘾；⑤ 已放盘查替换再请求 → 该项灰；⑥ 0 级帮助点不到；⑦ 成瘾品不带标签或价值不足 → 不能成交（不扣好感/越界，或仅返回提示，按交互定）。

#### U-17 服务·盘查替换
- **触发 / 前置**：2 级服务，在 U-16 选定并付出 −10 好感 / +1 越界。
- **原生依赖**：原版盘查倒计时 `StoreClientManager.dayUntilInspection`、`HandleInspectionClient`、`ResetInspection`；`StoreClientList.CreateInspectionClient(int personality, bool fromShowcase)`（Harmony 前缀拦截并替换为自定义“伦盘查”客户）；或等效的生成拦截办法（Spike S-02 确认）。自定义伦盘查只做对话+离开，不调用 `PlayerStore.StartInspection`（也就是不翻店）。
- **读取数据**：`inspectionReplaceArmed`、`dayUntilInspection`、`inspectionSeeded`、`SecData.GetTotalTraffickingCrimes()`、`StoreClientManager.clientStack`（确认没有重复）。
- **修改数据**：选定即 `inspectionReplaceArmed=true`；到原版真正要生成盘查员时消费该标志、加入“伦盘查”客户，**不生成原版盘查员**；原版 `ResetInspection` 仍执行（或由我们调用等效重置）使盘查回正常冷却；结束后 `inspectionReplaceArmed=false`。不改变 `SecData`、不触发原版盘查结算/没收/罚款。
- **对话/选项**：简短转一圈（“听说你们这儿有人乱翻东西？……行，没事了。”之类）【台词待补】；无选项。
- **结束条件**：对话播完离开；若生成当天玩家错过了，则保持已生效状态直到下一次真正盘查（文档：有效期到下次玩家触发盘查）。
- **保存状态**：`inspectionReplaceArmed`。
- **游戏内测试**：① 先让原版盘查倒计时到 1 天，再挂替换，次日照常发生“伦来转一圈”，无原版盘查 UI、无没收；② 之后 `daySinceInspection` 等进入正常冷却；③ 未挂替换时原版盘查正常；④ 内部清查/例行评查不受影响；⑤ 重复请求只提示“下次”不叠加。

#### U-18 服务·物资自取（3 级 / 5 级）
- **触发 / 前置**：3 级 −20/+2、5 级 −40/+4；前置 `PlayerStore.dumpingGroundStashFound == true`（已发现隐蔽储物格）；未发现 → 台词说明“得有个更隐蔽的地方”，返回菜单不扣费。
- **原生依赖**：`HiddenStashHelper`（`Holder`、`IsAtDumpingGround`、`PlaceOnGround`、`ParkForSave/RestoreAfterSave`）；物品用原版目录生成（`DirectoryMaster.Item`/`ItemRegistry`，实现时确认）；**不要打进 `ScavHelper.SpawnDumpingGroundLoot` 的拾荒池**。若玩家不在垃圾场时把物品放入 `Holder`，需验证是否能正常保存并让玩家在垃圾场打开储物格看到/拿走。
- **读取数据**：`itemPoolL3 / L5`（Q-09 按默认：我按原版物品目录草拟、L3 不含食物，清单送审 R-03）、`day`（下周一日期）、`stashDeliveries` 中是否已有未取的同类投递（**重复投递叠加规则待定 R-07**；默认允许每次新的一天投递一批，最多可叠着，领走存档即可）。
- **修改数据**：说好当场扣好感/越界；`stashDeliveries += {kind, deliverDay=下周一日期}`；移除 `visit.serviceUsed` 阻止重复；周一执行时生成物品（建议带“已拥有/非赃物”标记，免费）放进储物格容器；成功后移除投递记录；不限期直到玩家取走（记录无需跟踪拿走与否）。好感不够选项置灰。
- **对话/选项**：服务卡说明与“没储物格”的提示【文案待补】；无选择。
- **结束条件**：说好即完成服务流程；周一投递由调度器执行并落日志。
- **保存状态**：`stashDeliveries`、好感/越界、`visit.serviceUsed`。
- **游戏内测试**：① 未发现储物格时选 L3 → 不扣好感、返回重选；② 已发现 → 扣费、下周一垃圾场储物格里出现物品，可拿走且存档读档不丢、不消失；③ 不去取，过 2 周后东西还在（不限期）；④ L3 池中没有食物、不混进普通拾荒池；⑤ 与塞尔皮科食物窗口不冲突（D48–51 期间测试）；⑥ 5 级同样流程换池子；⑦ 星期天说好，周一就出现（“下周一”取最近的下周一）。

#### U-19 服务·证据消除
- **触发 / 前置**：4 级服务；−30 好感 / +3 越界；灰线额外要求**价值 `50×越级等级`、带成瘾品标签的物品**（Q-07；越级=目标等级−当前等级；本职 4 级越级 0 → 不收成瘾品、不 +1 成瘾）；白线不付成瘾品。
- **原生依赖**：`SecData.crimeAmount`、`SecData.evidenceLevel`、`SecData.OnFixerUsed` 的算法（`NetworkUpgrade.GetWildFixerTier` 档位 2 的 `WILD_FIXER_PERCENT[1]` / `WILD_FIXER_FLAT[1]`）；`NightLog.FixerUsed`（用于次日夜间播报文案）；不修改 `networkUpgrade`（不送给玩家善后人升级）。
- **读取数据**：`line`、`rankAtArrival`、`exposure`、目标等级/越级、灰线成瘾品是否收到/价值；`SecData.crimeAmount[]`。
- **修改数据**：说好当场扣好感/越界；灰线记录成瘾品成交（`pendingAddictionDelta += 1`）；写 `evidenceRemoveDay = 次日开始日`；到次日夜间（`OnHandlingNightlyServices` 或次日日切后）按善后人 II 级算法逐项减少 `crimeAmount`，并把 `evidenceLevel` 等由原版逻辑自行重算（不要手写 evidenceLevel）；播报“证据消除”夜报，位置排在原版王尔德善后人播报之前（需验证与 `NightLog.FixerUsed` 的先后/同夜显示策略）。
- **对话/选项**：灰线额外成瘾品**当面给**（Q-07：在说好那一刻/对话中当面交付，判断 `带成瘾品标签` 且价值 ≥`50×越级等级`）；没证据也能点（此时降罪算法无事发生，仍扣好感/越界，按文档照常收费）。
- **结束条件**：次日降罪完成；无逾期。
- **保存状态**：`evidenceRemoveDay`、`pendingAddictionDelta`、灰线成瘾品成交记录。
- **游戏内测试**：① 存一个有多项犯罪的档，点 4 级证据消除 → 次日夜间对应 `crimeAmount` 按 II 级系数减少、夜报在善后人之前；② 再等一天 `SecData.OnNewDay` 仍按原版扣 20（evidenceLevel<80）；③ 白线点：不扣成瘾品/不涨成瘾，仍 −30/+3；④ 灰线 2 级档 2 越权做 4 级：−30/+4、当面交价值 100 带成瘾品标签的物品、对话结束 +1 成瘾；⑤ 4 级本职无成瘾品；⑥ 没犯罪值时点：无报错，正常扣费；⑦ 交的成瘾品不带标签/价值不足 → 不能成交。

#### U-20 交违禁品与 500 累计
- **触发 / 前置**：近况点“交违禁品”（每次周五 1 次）；点一次交易：收走柜台上所有带 `CONTRABAND_ITEM_TAG` 或 `STOLEN_TAG` 的物品；点“算了”返回不占次数。**赛纳普斯/奥克莫吸不是违禁品**（Q-08：不带违禁品标签，不在交违禁品范围）。
- **原生依赖**：交易结算（Spike S-01：要么用临时购买型顾客/交易阶段，要么对话回调里遍历玩家放上的物品并直接结算，需确认不会触发原版犯罪/声望/证据）；标签 `ContrabandHelper.CONTRABAND_ITEM_TAG`、`StolenHelper.STOLEN_TAG`；价值 `GameItem.GetCurrentValue`（取值口径需核对）。
- **读取数据**：柜台上物品标签/价值/ID（区分芬太片、梦尘等）；`line`、`favor`、`contrabandTotal`、`pendingAddictionDelta`、`pendingAddictionReduction`、`visit.contrabandUsed`。`pendingAddictionReduction` 仅用于检查；上缴只影响正向 `pendingAddictionDelta`。
- **修改数据**：按 D-66 收取，成功 +10 好感且不付款。仅交公合格价值进入③。灰线只排除私留的梦尘与二、三档芬太片，一档芬太片交公计入。私留按实际属性判定，同批上缴来源最多 +1。盘查和没收不得复用主动上缴奖励。
- **对话/选项**：确认上缴或算了，成功统一一句。首次进入即记，取消和取回按 D-67–71、83。白 0 取消或违规退回查，白 1 仅目击违规退回查，白 ≥2 取消此机制。自动退回与主动取回按实际物品去向判断。
- **结束条件**：实际成功收取一次后本次不可再交；对话结束统一结算成瘾和 500 累计。若累计达到 500 → 标记机会③完成（U-26），下周五报级；否则下次周五继续累计（**只增不减、不过期、不设上限**，Q-08）。
- **保存状态**：`contrabandTotal`、`visit.contrabandUsed`、`visit.contrabandAddiction`、`pendingAddictionDelta`、`pendingAddictionReduction`；好感、机会③状态。
- **游戏内测试**：按[交互修订和验收矩阵](len-interaction-review.md)覆盖混交、合法品保留、空台、取消、撤回和失败。梦魇尘不等于梦尘，仍按实际违禁/赃物资格判断。

### 5.4 数值与两套被查

#### U-21 好感 / 成瘾结算引擎
- **触发 / 前置**：每次好感/成瘾变化；每次周五对话结束统一结算成瘾。
- **原生依赖**：无游戏原生数值（自建状态）；只读原版 `lunAddictionLevel` 于前期迁移。
- **读取数据**：`favor`、`addiction`、`pendingAddictionDelta`、`pendingAddictionReduction`、`line`、`visit`（含 `purchaseAddiction` / `contrabandAddiction` / `overturnAddiction` / `reductionItemIds`）、`rank`、机会完成。
- **修改数据**：
  - 好感：初始 0（Q-01）；D12/D16/D21 每次完成交易 +10（按铃遣散不算）；D26 起购买 +10、交违禁品 +10（每周累计上限 +20）；晋升各 +20；服务/越权当场扣；夹在 0–100。
  - 成瘾（详见 §5.1「购买物品分类、化学成品检测与成瘾结算规则」）：仅灰线；**购买环节**按实际成交判定有效成瘾品：`dream_dust`/`fanta_pill` 实际欣快度 ≥1000 才计（<1000 不计；750–999 记录 `lowPotencyFeedbackPending=true`，下一次来访播低药效反馈后清零）；`pink_injector`/`pure_white_injector` 按常规麻醉品池计有效成瘾品（规则已明确，不列入待确认）；只要成交至少 1 种有效成瘾品，购买环节合计最多 +1（不按种类/件数/ID 累加；烟、酒不是成瘾品；「止痛药」只是剧情暗语、不是物品 ID）。**上缴环节**所有成瘾品成交合计最多 +1（不按 ID/件数累加）；两环节上限独立、同时触发合计最多 +2；越权付成瘾品按现有规则 +1（越级 >0、整笔一次）；三源独立但**每个自然周累计增加总量最多 +2**（D-61：单源 +1、两源 +2、三源全有效仍只 +2；未使用额度不结转；不产生负额度、不影响下一周）。治疗药按物品 ID 记入减少：赛纳普斯（`black_injector`）−10；奥克莫吸注射器（`pink_alt_injector`）须真实纯度 ≥45% 且实际欣快度=0 且实际毒性=0 才 −1，否则无治疗效果（`liquid_nomore` 只是液体成分、不是物品）；同一来访同一物品 ID 只计一次，不同 ID 分别计；去重记录仅属当前来访（`visit.reductionItemIds`），来访结束清空。**增加优先于减少**：本次来访只要有任一有效正向增加成交（购买/上缴/越权，**含每周额度已达 +2 后第三来源的有效增加行为**），只结算正向增加，所有成瘾减少不参与、不抵消、不结转；没有增加成交时才结算减少。对话结束 `addiction = clamp(addiction + delta, 0, 12)`，实际正向增加最多 +2；灰线结果 0 → `line=white`、`thanksPending=true`、`addiction=0`（白线此后恒 0、不再转灰）；灰线 `addictionTier`：`1–4→1 / 5–8→2 / 9–12→3`；对应 `dailyExposureRate`：`1 / 1.5 / 2`（白线两者恒 0）。结算后 `pendingAddictionDelta` 与 `pendingAddictionReduction` 清零；`visit` 结束时清空全部临时记录；`lowPotencyFeedbackPending` 跨来访保留至下次反馈播完后清除。
  - 治瘾/扣药在菜单按到店快照计算，不中途改档。
- **对话/选项**：无直接对话（由各模块调用）。
- **结束条件**：每次对话结束调用 `SettleAtDialogueEnd()`；若玩家中途退出/关游戏未结算，下次应按存档时状态（见技术风险：存档点只在夜间，需测试）。
- **保存状态**：`favor`、`addiction`、`line`、`thanksPending`、`pendingAddictionDelta`、`pendingAddictionReduction`、`lowPotencyFeedbackPending`。
- **游戏内测试**：① 同次来袭购买多种不同 ID / 同 ID 多件的有效成瘾品 → 购买环节只 +1；上缴多种/多件/不同 ID 成瘾品 → 上缴环节只 +1；两环节都触发 → 合计 +2；再加越权（三源全有效）→ 仍只 +2（D-61 每周总上限，原 +3 撤回）；② 烟、酒都不涨成瘾（无论成交多少）；梦尘/芬太片按成品实际欣快度：≥1000 才 +1，750–999 不 +1 且下次来访有低药效反馈，<750 不 +1；同一场多件/多 ID 仍只 +1；③ 成瘾 1 → 合规奥克莫吸注射器（`pink_alt_injector`：真实纯度≥45%、实际欣快度=0、实际毒性=0）−1 后归 0 回白/感谢；四项任一不满足无治疗效果；④ 成瘾 12 时同场赛纳普斯 + 合规注射器 → 12−10−1=1（仍灰线，不是 0）；⑤ 同一次来访赛纳普斯多次成交 → 只减 10 一次；不同 ID 的赛纳普斯与合规注射器分别计（−11）；下次来访相同 ID 可重新计；同一来访多支合规注射器仍只 −1 一次；⑥ 奥克莫吸边界：真实纯度 44.9 不计、45.0 计但还需实际欣快度=0 且实际毒性=0；`liquid_nomore` 不按物品计；实际欣快度 1–749 虽显示等级 0 也不满足“=0”（待 T-15 精确读取）；⑦ 同场有任一来源有效成瘾增加 + 治疗药 → 只结算增加、所有减少不生效、不抵消；即使前两来源已达 +2 后第三来源才有效，本次所有减少仍不生效、不抵消、不结转；下一次来访（下一周）无增加时同 ID 减少可重新计、上次未生效的减少不结转；⑧ 每周买+交最多 +20，服务扣费可使净减少但不会突破 100；⑨ 灰线归 0 后立即回白、拒赛纳普斯、可买奥克莫吸、不能越权、没有每日越界；⑩ 新档初始好感 0；D12/D16/D21 各完成交易后到店为 10/20/30，按铃遣散的那次不加；⑪ 烟、酒成交不触发购买环节 +1；静态确认代码/测试中无虚构「止痛药」物品 ID；⑫ 100% `liquid_nomore` 制梦尘纯度 0 拒收、45% 梦帽菇+55% 梦魇菇制梦尘通过纯度检测但实际毒性≥750 触发死亡结局（按 Q-16）；⑬ 每周总增加上限的 9 条边界用例见 §5.1「D-61 每周总增加上限：规则测试用例」（**仅设计，尚未写入测试程序**）。

#### U-22 越界引擎与内部清查（v0.1 一题实验版）
- **触发 / 前置**：服务/越权当场加越界；灰线每日 tick；每周五对话结束判定；触发后周日纸条 → 下周三督察。**Q-05 已定：v0.1 先只做一个问题的可行性实验，不做“4 题对账/补口/错 2”那套计分。**
- **原生依赖**：无原版系统（自建客户 `secAuditor`）；可用 `OnWakingUp`/日切钩子+`StoreStation.GetDayCounter()`；`Dialogue`；`StoreClient` 自定义顾客外壳；结局对伦线状态写入我们自己的状态（`lunArrested`）；**核对 T-11**：原版 `CheckStoryLineOfficerLun` 的 D24 已用前缀关闭，`officerLunArrested` 是否还影响原版结局需查调用者；卖人赏金走原版发钱接口（不足时用原版加钱方法，需确认不触发原版通缉逻辑）。
- **读取数据**：`exposure`（`V`）、`addiction` → `addictionTier` / `dailyExposureRate`、`frozenUntilDay`、`lastExposureTickDay`、`day`、`inspection`、`line`、`rank`、`favor`。
- **修改数据**：
  - 灰线每日越界处理（每日开始时调用，含周五当天；**持久化去重**）：仅当 `day > lastExposureTickDay` 时执行该日处理；处理时若 `day >= 26` 且 `line=grey` 且 `phase=post` 且 `day > frozenUntilDay` → `exposure += dailyExposureRate`（按当天 `addictionTier` 查表），夹 0–30；白线 `dailyExposureRate = 0` 不加；冻结日（含冻结结束的周三）不加。**无论当天是否实际加值（白线/pre/冻结/已到 30），处理后都写 `lastExposureTickDay = day`**；`day <= lastExposureTickDay` 直接忽略（同一游戏日多次触发、日期回拨都不会重复执行）。跨过多个游戏日只按传入当天执行一次、不补算中间日；非正数日无效。字段缺失的旧档默认 0。
  - 每周五对话结束：日切在交易前完成，不用成交后档位回算；按结算后的档位预测，取 `V = exposure`；`tier = addictionTier`；`dailyExposureRate` 按 `tier` 查表；`E = V + 5 × dailyExposureRate`；若 `V >= 30` 或 `E >= 30` → 触发：`exposure = 0`；`frozenUntilDay = 下周三`；`inspection={paperDay=本周日, auditorDay=下周三, status=paper}`。未触发 → 不处理，下周五再判。
  - 周日纸条 → 下周三生成 `secAuditor` 客户，**只问 1 题**；按玩家选项直接落结果（Q-05 实验表）：
    | 选项 | 结果 | v0.1 后果 |
    |---|---|---|
    | **友善** | 漂亮 | 过关；线继续，周四恢复 tick |
    | **一般** | 勉强 | 过关（轻）；线继续，周四恢复 tick |
    | **很差** | 翻车 | 伦被捕、线断（沿用 v14）；不再有周五定访与后续伦事件 |
    | **我要举报** | 卖人 | 举报伦警官 → **伦入狱、线断；玩家得赏金 250**（只发一次）；不再有周五定访 |
    - 结果名：**漂亮 / 勉强 / 翻车 / 卖人**。**“三个好感反馈”的具体数值你这次未给**：v0.1 实验版先只展示结果反馈、记录 `inspection.result`，**不擅自改好感**；等你补（漂亮/勉强/翻车各 ±？）后加一行配置即可。原文档“最多 ±1”是例行评查的规则，不是清查。
  - 同周与评查撞车：周六评查 → 周日纸条 → 下周三清查（顺序不改）。
- **对话/选项**：督察 1 题：**“你觉得伦警官是什么样的人？”** 选项：**友善 / 一般 / 很差 / 我要举报**。纸条文字、督察台词【待补】。
- **结束条件**：周三督察问完并结算，清理 `inspection`，`frozenUntilDay=0`（周四恢复 tick）；翻车/卖人 → 线断（`lunArrested=true`，不再生成周五定访与伦的其他事件）；漂亮/勉强 → 线继续。
- **保存状态**：`exposure`、`frozenUntilDay`、`lastExposureTickDay`、`inspection`（`result`=pretty/barely/fail/betray、`bountyPaid`）、`lunArrested`。
- **游戏内测试**：① 灰线 V=20、`addictionTier=3`（`dailyExposureRate=2`）：周五对话结束触发（E=30，等号）；② V=19、档 3：E=29 不触发，下周继续；③ 白线 V=30 触发（`dailyExposureRate=0`，E=V）；④ 触发后 tick 停止，周日有纸条，下周三有督察；⑤ 四个选项分别得到 漂亮/勉强/翻车/卖人；⑥ “我要举报” → 伦入狱、赏金 250 只发一次、之后无周五定访；⑦ “很差” → 翻车、线断、无赏金；⑧ 友善/一般 → 继续正常到访、实验版不改好感；⑨ 同周有评查时顺序正确；⑩ 同一游戏日重复触发日切/读档重入不重复加越界（`lastExposureTickDay` 同日不再处理）；白线/pre/冻结日处理后也写入当日水位；解冻后周四恢复加值。

#### U-23 例行评查（v0.1 一题实验版）
- **触发 / 前置**：白线专属；首次实际报级由低于 3 升至 ≥3 的次日周六（D-91，O-17 暂行补充：灰线达标后回白，首次正常周五感谢后检查，已报与未报均覆盖，未排未办才排次日，与正常跨级共用去重）；全流程一次（`routineReview.done` 防重）。**Q-06 已定：与内部清查同样先做一题版，验证玩法可行性；后续再补题与计算方式。**
- **原生依赖**：自定义顾客（`secReviewer` 或同款立绘/文字说话人）+ `Dialogue`；无原版犯罪/盘查系统。
- **读取数据**：报级时路线、上次已报与本次实报等级、routineReview.scheduledDay/done、reviewFlags。禁止使用完成后的实时 rank 冒充旧报级。
- **修改数据**：满足 D-91 且尚未排程、未完成，报级确认时安排 `routineReview.scheduledDay=次日周六`；周六生成 1 题对话；按选项直接落结果：好评 → `favor += 1`、合格 → 不变、留察 → `favor -= 1`（夹 0–100）；写 `routineReview.result`、`reviewFlags`（`lunReviewGood` / `lunReviewWarn`）；下周五开场追加一句反应后清除一次性提示。
- **对话/选项**：**1 题**沿用草稿第 1 题「**办事怎么样？**」三选项：①“这条街安稳多了，多亏他。”→ 好评；②“还行吧，警察嘛。”→ 合格；③“……他有时候不太守规矩。”→ 留察。结果反馈文案【待补】。若你更想换别的题面，告诉我就行（实验版先按这题）。
- **结束条件**：三选一答完即走；结果即时写入（评查本身不拖到对话结束）；灰线不会触发（无评查）。
- **保存状态**：`routineReview`（`result`=good/neutral/warn、`done`）、`reviewFlags`。
- **游戏内测试**：① 白线报 0/1/2→3、2→4/5 后的周六出现政审干事，只有 1 题 3 选项；② 三个选项分别得到 好评(+1)/合格(0)/留察(−1)；③ 下周五开场伦有对应反应，且只 ±1、只一次；④ 同周越界：周六评查、周日纸条、下周三清查都在；⑤ 灰线从不出现评查；⑥ 不重复第二次。

#### U-24 晋升机会① 值夜班
- **触发**：D29 两线各自请求，共用 LEN-D29-OPEN、LEN-D29-NIGHT，选 LEN-D29-W-ASK 或 LEN-D29-G-ASK 后直接进入柜台。见[剧情 01d527a](https://github.com/garsbary/Plot-Expansion/blob/01d527af488678b671250e3538b327d5ca0a1c63/docs/specs/len-dialogue.md)。无额外菜单。不消费周五感谢、播报或服务。
- **购买**：锁定 D29 会话，成交前白名单只有 caffeine_pill。独立于周五购买池。普通错物用 LEN-D29-WRONG，可更换；灰线普通医疗品不走周五专句。违禁品优先匹配适用的执法规则，普通拒句不得覆盖。D-73 白 0–1 梦尘/芬太片按 D-83，白 ≥2 警告拒收。灰线特殊药物不能付费或替代目标，历史三档芬太片私留待 O-19，不先接真实没收。查无恢复本专访，强离不接普通未交句。 D-105 新档到店最多 5。样本 E 为旧规则对照。
- **结算**：仅当前 open 的①首次真实成交走 U-26，当场 +20、重算等级、纳入未播集，LEN-D29-OK 后离场。禁止额外发周五购买好感。仅摆放、取消、错物均不成功。正常未成交 LEN-D29-LEAVE-NONE 直离，未接待无对白，日终仍未完成记 missed，不补。不进近况、上缴或现场报级。
- **验收**：错物换正品、混放、同帧双回调、成交后强离、查无恢复、未接待、存读档。D33 仅①时描述主要版，积压时按 D-89；错过不得虚构事迹。

#### U-25 晋升机会② 换警棍电池
- **触发 / 前置**（D-63）：D36（周一）调度前先结清已生效的回白。白线当天专访，灰线保留 D41（周六）专访。只收 1 块 250 容量电池。
- **原生依赖**：自定义伦顾客；需核对“250 容量电池”对应的原版物品 ID/属性（**技术核对项 T-07**，可能不止一种电池；先用同容量物品清单确认）；成交回调。
- **读取数据**：日程日、有效路线、机会②（文档 `opps[2]`，代码数组下标 1）、当前来访、物品容量/类型、好感。
- **修改数据**：D36 白线将②从 locked 转 open，灰线维持 locked。D41 只对仍 locked 的②开放，不再按路线筛选。open 时恢复同一来访，不重复排队。仅 open 首次成功成交才转 done，记录完成日、好感 +20、按 U-26 即时重算 rank 并登记一次未播贡献。到对应开放日结束仍未完成则转 missed。先结清上一日再调度，done / missed 均不可重开。
- **对话/选项**：按当天实际路线，D40 戒瘾回白后 D41 使用白线台词，不开放越权，不消耗 thanksPending。D47 周五先感谢，再按 U-12 汇总播报。
- **结束条件**：D36 成功则 D40 报，D41 成功则 D47 报。按实际完成数报级，未完成①时不得固定报 2 级。
- **保存状态**：沿用机会②状态、visit、pendingReport、thanksPending 和 favor。day 只存完成日。D36 灰线未开放与白线已办或错过由状态区分，读档不按当前路线重排。
- **游戏内测试**：D36 前回白与原白线均只来 D36；灰线持续及 D40 回白均只来 D41。分别覆盖给对、错误电池、未给、跨日读档、重复回调与错过①。核对只结算一次、感谢顺序、无旧日期补发。见 T-24。

#### U-26 晋升登记、报级队列；机会③④⑤
- **触发 / 前置**：机会③（交违禁品累计 500 对话结束）、④（举报卖违禁品商人）、⑤（完成市场委托“退休派对”）任一完成；报级在**下一个周五开场**。
- **原生依赖**：
  - 统一：①–⑥共用完成入口，按 U-12 取未播集合。合法触发适配不同机会，不能只记录末件。
  - ③：来自 U-20 的 `contrabandTotal >= 500`（对话结束结算）。
  - ④：监听/拦截举报（`PlayerStore.OnCustomerReported`、`StoreClient.tryInterceptReport`、`reportReward` 等，需 Spike S-04 确认识别“被举报者在卖中级或更高级别违禁品”）。 有效举报后只保留一次调查事实，原版照常。D33 起首个正常周五冻结前才记④并兑现 +20、计级和报级资格。冻结后举报等下一批，D26 不计功。
  - ⑤：只认 unique_lun_retirement 成功交付，不以出现、到期、从列表消失或 seenRequest 为完成。按 D-99，只对新生成目标要求 day ≥ max(62, marketplaceUnlockedDay + 31)，保留其余原条件。未到日期跳过并续扫，不阻塞后项，不改共享锚点或每日一项。活跃旧单保留剩余期限和履约资格，已见/过期不重发。新排程最早 D68 播，交付提交与冻结按先后归批。
- **读取数据**：`opps[3..5]`、`contrabandTotal`、举报对象信息、委托完成状态、`favor`、`day`。
- 分离达成、兑现与播报。通常首次有效完成即兑现 +20、更新 rank=min(5, 已兑现有效数) 及未播事实。满级照发原奖励。③按交公实收于对话结束达标，④按 D-100，延期按 D-104。已达成不可重复获取，已兑现不得再发，只按已兑现开放服务。
- **对话/选项**：无直接对话；开场报级文案按 U-12 与 A8。
- **结束条件**：完成与播报分离。下次实际周五开场只确认已播批次，不清除完成事实或新贡献。
- 保存达成日、待兑现、已兑现和已播事实，延期原因、有效日和已消费短访须可恢复。重入、中断和同帧新贡献不丢不重。
- **游戏内测试**：③第一个完成也只升 1 级。④⑤同日跨日均各一次，⑤过期不计。跨档、读档、已满级和临界报级按 U-12、U-23 回归。

#### U-27 晋升机会⑥ 社区维稳（D-92）
- D54 照常。D56 两线紧急专访一次，分路线请求后离场，无菜单，不切周五窗口。D56 自由售武。正常接待后 D57–59 开放，未送达则不成立、无奖罚、不反馈、不补发。暴乱联动目标 D56–58，任务日历独立，实际重叠两天。
- **原生依赖**：日程安排（U-02）；成交/出售监听（`OnItemSold` / `PlayerStore.OnItemsSold` 或 `RunStats` 类钩子，需 Spike S-06）；武器判定 = 带 `WEAPON` 标签的成品 **+ 弹药**（Q-03；实现时核对弹药标签/分类，T-05）；**改装件不算**。
- **读取数据**：`day`、窗口起止（D57/D58/D59）、窗口内是否卖出武器/弹药、成交物品标签、`opps[6]`。
- D57–59 按实售记录，排除改装件、展示、撤单及没收。D59 日终一次封账。确证违规即永久失败，无附罚；三天均可证明正常营业或合法休业且无违规才成功，按 D-90 兑现⑥。仅缺证据且无确证违规时标异常，不自动判成败。
- D52 仅在模组存档记计划，不写原版预排或提前占用冷却。D56 原版日切后复核并只尝试一次，目标单实例 D56–58 激活、D59 恢复。错过 D56 不补起。检查同 ID、冷却、封锁、旧档和冲突，激活前复核。不强占、不重复触发数值，不改工厂全局默认。无法激活仍按期请求及考核，避免声称已发生暴乱。
- 成功 D61 正常开场，失败走 D-104。只有两句巡逻反馈，播完直接离场。短访独立消费一次，不碰已播集合、感谢、低药效、服务、报级或评查排程。保留非互动日切及 D-25 周五清查检查。D61 漏接先在 D68 补短访，D75 正常结算；再漏继续顺延。
- D54 正常开场冻结后暂存本轮新贡献，含当次上缴达标的③。冻结前已兑现的不追回。D56 确认未送达或 D59 判成功时释放原应即时兑现项，④仍等正常周五。失败则持续暂存至短访后的首个正常周五冻结前（含期间新达成项）。延期只影响晋升好感、等级和叙述，不延迟实际交易、上缴本身好感、原版委托收入或举报奖励。短访后的首个正常周五先发到期奖励再冻结，同批跨级执行 D-91/93/94 和 O-17。
- 重入须复用原冻结边界。若 D54 整访漏接，建议以当日正常开场应发生的调度点作为兼容边界，仅暂存其后新贡献，不消费既有待播。缺经营证据的异常应保留可恢复记录并告警，不得猜测成功、失败或无限重复发奖。 当前分支漏接时到请求送达才冻结，差异与缺证恢复见 O-23。不得因⑥未决永久锁住无关贡献。
- **游戏内测试**：① D57–D59 窗口内卖带 `WEAPON` 标签的枪 → 违规、机会⑥ missed、以后不补；② 窗口内卖弹药 → 同样违规；③ 窗口内卖改装件/食物/其他 → 不算违规，三天结束 → done、+20、下周五报级；④ 窗口外卖武器不影响；⑤ 日期正确（D54 周五正常定访、D56 专访、D57–D59 窗口），不与②冲突。

#### U-28 晋升机会⑦ 屠夫巡逻（v0.1 不加入）
- **状态**：**Q-04 已定：v0.1 不加入屠夫巡逻事件**，留到屠夫剧情更新后再制作。v0.1 只有六个晋升机会（①–⑥）。
- **实现**：不生成任何 ⑦ 的顾客/窗口/台词/奖励；`opps` 只读写 1..6；`patrolOpp7` 字段保留但保持 `disabled`、不参与任何计算；不记 `missed`。
- **对话/选项**：无。
- **结束条件**：无（未启用）。
- **保存状态**：无（字段预留不写）。
- **游戏内测试**：回归确认——面板/文案只写“6 个晋升机会”；六个里做成 5 个可到 5 级；游戏里不出现任何 ⑦ 日期、顾客、奖励或“错过”提示；以后接屠夫线时再恢复第 7 项。

#### U-29 毒性死亡判定占位（自定义门槛 750）
- **触发 / 前置**：灰线伦实际吃进去的药品（购买/交违禁品中实际成交的成瘾品）**实际毒性 ≥750** → 触发死亡结局；<750 → 暂不触发（Q-16 / D-59 创作者 2026-12-25 确认）。阈值与原版不同：**不得改回原版 1000 致命门槛**；不新增 750 以下中毒/身体不适/其他结局（留待后续版本）。欣快度与毒性相互独立：欣快度决定成瘾度增加，毒性决定是否死亡；同一成品可同时达到两个门槛。检测的是药品实际毒性，不是看物品 ID/成分名称，也不受纯度标签影响。**事件本体制作阶段沿用 Q-10 原安排（暂不制作、后续补充），本次未收到变更；见 T-16。**
- **原生依赖**：`ChemicalFeedbackHelper.IsToxic(GameItem)`（原版实现：Σ 液体µL×液体毒性 ≥750 即 true，恰合 MOD 阈值 750；**不要用 `IsLethal`（≥1000）**）；`GetLethalDose` 仅 floor(总量/1000)，不可用于 750 判定；`lunDead`/`deathPending` 自建字段。
- **读取数据**：灰线购买/收下的药品的实际毒性（`IsToxic(item)`）、`lun.addiction`；不看物品 ID 推定毒性，也不看玩家显示标签。
- **修改数据**：v0.1 只写 `deathPending=true` 并记日志（占位）；**不做**死后剧情、不自动断线、不写原版字段（Q-10：后续补充）。
- **对话/选项**：无（事件本体暂不制作）。
- **结束条件**：触发即保持标志；是否停止访问/断线待事件本体设计后再接，v0.1 不自动断线（仅在测试工具里可手动模拟 `lunDead`）。
- **保存状态**：`deathPending`、`lunDead`（占位）。
- **游戏内测试**：① 实际毒性恰 750（如 375 µL 芬太：2.0×375=750）→ 触发、标志 true、日志有记录；② 实际毒性 749.9 → 不触发；③ 45% 梦帽菇+55% 梦魇菇制成的梦尘（实际毒性 0.25×55% 比例）→ 按实际毒性判定；④ 小瓶梦魇尘（`nightmare_dust`）若实际毒性 ≥750 也按实际毒性判定，不按“是否成瘾品”豁免（原按 ID/成分的旧判法已由 Q-16 取代）；⑤ 白线不触发；⑥ 普通未掺假梦尘（毒性 0）不触发；⑦ 不得因 `IsLethal` false（1000 门槛）而不触发。

---

## 6. 已定事项与仍待补细节

> 2026-12-23 更新：原 Q-01–Q-11 已全部答复并落定（§6.1 上表）；仍待补的 R-01–R-07 不阻断 M0–M8，进入对应验收前给一句即可；技术待验证见 §6.2。

### 6.1 已定事项（2026-12-23 回复）与仍待补细节

> 原 Q-01–Q-11 已全部有你的答复，下表左两列是问题与你的决定；实现一律以这里为准。

| 编号 | 问题 | **你的决定（2026-12-23）** | 落入单元 |
|---|---|---|---|
| **Q-01** | 初始好感；D12/D16/D21 的给/不给药是否改好感？ | **初始好感 = 0**。**D12 / D16 / D21 只要完成过交易就 +10 好感**（反之被按铃遣散就不加）；三次各算一次，最多 +30 | U-01、U-10、U-21 |
| **Q-02** | ⑥ 排期 | D-92 取代旧周次换算，以 D56 请求、D57–59 执行、D61 反馈为准 | U-27 |
| **Q-03** | ⑥「不卖武器」怎么判？违规/超期后果？ | **武器 + 弹药**都算；**改装件不算**；违规或超期 → **永久错过、不补** | U-27 |
| **Q-04** | ⑦ 屠夫巡逻独立版怎么处理？ | **目前不加入屠夫巡逻事件**，留到屠夫剧情更新再制作；**v0.1 只有六次晋升机会（①–⑥）** | 全局、§7、U-28 |
| **Q-05** | 内部清查的题目与结果？ | **先只做 1 题实验可行性**：问「**你觉得伦警官是什么样的人？**」；选项 **友善 / 一般 / 很差 / 我要举报**；结果反馈 **漂亮 / 勉强 / 翻车 / 卖人**（按语义对应：友善→漂亮、一般→勉强、很差→翻车、我要举报→卖人；卖人 = **举报伦警官入狱、赏金 250**；若对应关系有出入请说）。后续再补题与计算方式 | U-22 |
| **Q-06** | 例行评查的题与映射？ | **同理先做 1 题实验版**：沿用草稿第 1 题「办事怎么样？」三选项 → 好评 / 合格 / 留察；后续再补题 | U-23 |
| **Q-07** | 越权成瘾品口径、判定与交付时点？ | **按价值 `50×越级等级`**；**按物品标签认定成瘾品，带标签的才行**；**当面给** | U-16、U-19、U-21 |
| **Q-08** | 交违禁品细则、白线例外、梦尘 ID、给不给钱？ | ① 累计 **默认**（只增不减、不过期）；② **赛纳普斯 / 奥克莫吸不是违禁品**（不在交违禁品范围）；③ **以原版为准**（实际 identifier：`dream_dust` = 一小瓶“梦尘”；`nightmare_dust` = 一小瓶“梦魇尘”；旧写法 `item_*` 为本地化键，见 2026-12-25 命名核实）；④ **不给钱** | U-20、U-14、U-29 |
| **Q-09** | 三项服务与文案细节？ | **按默认**：周一开门前投递；L3 低价值非食物杂货 / L5 高价值治安部物资（我草拟清单后送审）；文本先用占位 | U-17、U-18、U-19、U-27 |
| **Q-10** | 致死事件本体与阈值？ | 事件本体制作阶段沿用原安排（“暂不制作、后续补充”，本次未收到变更）；**死亡判定阈值已由创作者 2026-12-25 明确为实际毒性 ≥750 触发死亡结局、<750 暂不触发（见 Q-16、D-59）**；不新增 750 以下中毒/不适等状态 | U-29、M11 |
| **Q-11** | 盘查预警“保不准会提前”与无倒计时时说什么？ | **只是台词**（不改盘查日期）；**没有倒计时（店里干净）时说“最近你的店没什么问题”** | U-13 |
| **Q-12** | 成瘾规则补充修订（2026-12-24 创作者确认；2026-12-25 由 Q-14/Q-15 细化） | **成瘾增加**：购买与上缴为两个独立 +1 上限（每环节不论种/件/ID 只 +1；同时触发合计最多 +2；绝不按 ID 分别累加；越权 +1 仍另计）；三源独立但**每个自然周累计增加总量最多 +2**（D-61：单源 +1、两源 +2、三源全有效仍只 +2；原三源最多 +3 撤回；未使用额度不结转）。**成瘾减少**：赛纳普斯 −10；奥克莫吸只认可交易物品 `pink_alt_injector`，且须同时真实纯度 ≥45%、实际欣快度=0、实际毒性=0 才 −1（Q-14 补充三条件；`liquid_nomore` 是液体成分、不是物品 ID）；同一来访同一物品 ID 只计一次，不同 ID 分别计，去重记录不跨来访。**增加优先（适用于三源）**：购买/上缴/越权任一来源有效增加即只结算增加、本次所有减少不生效、不抵消、不结转；即使每周额度已达 +2，第三来源的有效增加行为仍视为有效增加、不得因此让减少生效；无任何增加才结算减少；下一次来访清空临时记录；对话结束结算夹 0–12，回白规则不变。**每日越界 tick**：`lastExposureTickDay` 持久化去重（同一游戏日最多执行一次）。 | §5.1、U-14、U-20、U-21、U-22 |
| **Q-13** | 购买物品分类与成瘾度判定（2026-12-24 创作者正式确认；2026-12-25 由 Q-14/Q-15 细化） | **烟**：白线、灰线购买清单均含；普通日用品，不增加成瘾度，不得归类为成瘾品。**酒**：仅灰线购买清单含；用于暗示伦逐渐沉溺于麻醉自己的快感（人物状态 / 剧情表现），不代表酒本身成瘾度增加；不增加成瘾度，不得归类为成瘾品。**「止痛药」**：不是独立游戏物品 ID，而是伦与玩家之间的剧情暗语（相识从止痛药开始）；程序不得创建或检查虚构的「止痛药」物品 ID。**真正来源**：只有实际成交且符合成瘾品判定规则的物品才触发购买环节成瘾增加；烟、酒无论成交多少都不触发；一次购买环节无论成交多少种/件/不同有效成瘾品 ID，合计最多 +1，不按数量或 ID 累加。具体购买池、检测与阈值见 Q-14–Q-16；其余三源独立 +1、每周总增加上限 +2（D-61）与增加优先规则不变。 | U-14、U-21 |
| **Q-14** | 购买物品分类、检测范围与掺药水移除（2026-12-25 创作者正式确认） | **识别范围（付费排除芬太片）（灰线，4 种带麻醉品标签 `NARCOTIC` 物品）**：奥克西莫注射器 `pink_injector`（不检测纯度/欣快度/毒性；无纯度及成分数据、不可自制）、纳洛通注射器 `pure_white_injector`（不检测；同上）、一小瓶“梦尘” `dream_dust`（化学成品；检测真实纯度、实际欣快度、实际毒性）、芬太片 `fanta_pill`（化学成品；检测真实纯度、实际欣快度、实际毒性）。**特殊购买（灰线）**：奥克莫吸注射器 `pink_alt_injector`（不带麻醉品标签；检测真实纯度/欣快度/毒性；真实纯度≥45% 掺兑级且实际欣快度=0 且实际毒性=0 三项全满足才为有效治疗品 −1，否则无治疗效果）；赛纳普斯注射器 `black_injector`（不带麻醉品标签、无纯度及成分数据、不可自制；特殊允许购买；不需检测；−10 保留）。**化学成品检测**：伦能检测指定成品真实纯度、不相信玩家改过的显示等级/标签、不达购买要求拒收；检测纯度不代表能检测具体化学成分、无法识别混入的其他成分，合格纯度仍可能高欣快/高毒性。**固定检测范围**仅 `dream_dust`、`fanta_pill`、`pink_alt_injector`，不得扩大，不得写成成分识别。**成型机**：配方决定成品 ID，药效由原液实际成分决定，选配方不生成有效成分；同一成品 ID 可因原液不同有完全不同的纯度/欣快度/毒性；不能凭 ID 判药效（保留 100% `liquid_nomore` → 梦尘 纯度 0 拒收；45% `liquid_dream_cap_extract`+55% `liquid_nightmare_extract` → 梦尘 纯度 45% 通过但可能高毒致死两个示例）。**掺药水全部移出购买池**：`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不药效检测；旧水检测规则删除。 | U-14、U-21、§4.1、§5.1 |
| **Q-15** | 欣快度—成瘾度—低药效反馈（2026-12-25 创作者确认） | 同时具有**欣快感与毒性**（不是“成瘾性”）的液体：`liquid_fanta`（芬太）、`liquid_nightmare_extract`（梦魇菇萃取液）、`liquid_nightmare_cap_mush`（梦魇菇糊）。梦尘/芬太片按成品**实际欣快度**判定（不按物品 ID）：实际欣快度 **≥1000** 才属有效成瘾度增加物品；**<1000** 不增加成瘾度；**750–999** 属微弱区间，不增加但记录独立待反馈状态（`lowPotencyFeedbackPending`），下一次伦来访用专门台词反馈上次药效太弱后清理（示例台词：「你上次给我的那批货，质量倒是过了关……不过药劲太淡了，几乎跟没有一样。」「下次给我弄点像样的。」；非最终逐字稿）；不得靠当前成瘾度反推；不增加连续低药效惩罚或其他数值。购买环节至少成交一种有效成瘾品，本环节最多 +1，不按数量/种类/不同 ID 累加。 | U-14、U-21 |
| **Q-16** | 毒性死亡阈值与待确认项（2026-12-25） | **MOD 自定义门槛：实际毒性 ≥750 → 触发死亡结局；<750 → 暂不触发死亡结局**；不得改回原版 1000 致命门槛（原版 `IsLethal`），不得新增 750 以下中毒/身体不适/其他结局（留待后续版本）。欣快度与毒性独立：欣快度决定成瘾增加，毒性决定死亡；同一成品可同时达到两门槛。**待确认（不猜测，见 T-16）**：① 梦尘“真实纯度不达购买要求”的具体纯度门槛未明（示例 45% 通过、0% 拒绝；**尚未确认统一 45%，不得擅自设为 45%**）；② `bottled_water_premium`（瓶装泉水）未列入 7 种排除名单，是否也排除？③ `pink_alt_injector` 不合格时是否仍收购、是否可能触发成瘾增加或死亡？④ 同场同时有有效成瘾品（≥1000）与低药效品（750–999）时，低药效反馈是否仍记录（基本规则已由 D-58 确认，仅此组合边界待定）？⑤ 死亡结局事件本体实现阶段。**已明确不再列入待确认**：`pink_injector`/`pure_white_injector` 按常规池有效成瘾品计购买环节 +1（见 §5.1 / F-17）。 | U-14、U-21、M4 |

**仍待你补的细节（不阻断 M0–M8；进入对应验收前给我一句即可）**

| 编号 | 待补细节 | 当前临时处理 | 影响 |
|---|---|---|---|
| **R-01** | 内部清查 漂亮/勉强/翻车 三档的**好感反馈数值**（卖人赏金 250 已定） | 实验版只展示结果、记录状态，**不改好感** | U-22 / M10 |
| **R-02** | 例行评查一题版：是否就用草稿第 1 题「办事怎么样？」；结果 ±1 是否按原“最多 ±1” | 按草稿第 1 题 + 好评 +1 / 合格 0 / 留察 −1 做 | U-23 / M10 |
| **R-03** | L3 / L5 物品池草拟清单、周一刷入时点（默认开门前） | 我按原版物品价值草拟，列清单报你；时点默认周一开门前 | U-18 / M8 |
| **R-04** | 各服务台词、纸条/夜报/督察/评查/“没储物格”提示等**文案** | 全部 `【待补】` 占位 | 各卡定稿 |
| **R-05 已结** | ⑥ 日期 | D-92，联动见 D-103/104 | U-27 / M9 |
| **R-06** | D21 第三访 | 购买依 D-72、80、81、84，日期按 D-85。开场已选分句待剧情窗口定稿 | U-10 / M4 |
| **R-07** | 多次请求 L3/L5 时，未取走的存货是否允许**叠加** | 默认允许叠加（每批独立，直到取走；不设上限） | U-18 / M8 |

### 6.2 不阻断、可以后处理的技术问题

| 编号 | 技术问题 | 处理策略 |
|---|---|---|
| T-01 | 一次到访内“购买 → 按铃/花完 → 近况 → 交违禁品再打开柜台”的切换方式（Spike S-01） | 先原型验证；若不能同客户切换交易，退化为“同一天连续子来访/由对话回调直接收货”，需你接受体验折中 |
| T-02 | 原版盘查生成拦截点与替换后的冷却（Spike S-02） | 先核对 `HandleInspectionClient` 与 `CreateInspectionClient`；可能只需替换生成出的客户 |
| T-03 | 物资放入 `HiddenStashHelper.Holder` 的保存/读档/拾取表现（Spike S-03） | 做最小实验：放入→存档→读档→进垃圾场→取出；注意 `ParkForSave/RestoreAfterSave` 与 `OnOpened` 的交互 |
| T-04 | 举报商人（④）与退休派对（⑤）完成事件如何识别（Spike S-04/S-05） | 查 `PlayerStore.OnCustomerReported`、`StoreClient.tryInterceptReport`、委托状态；⑤见交互审查 S-05 已核静态链路，仍需成功交付与过期对照。先用调试按钮模拟完成，不阻塞主线 |
| T-05 | 武器判定（`WEAPON` 标签 vs 物品分类）与 250 电池的物品识别（Spike S-06/T-07） | 查物品标签/容量字段；做判别函数后列出实际命中的物品清单给策划确认 |
| T-06 | 存档/读档导致的“会话串档”：加载另一个存档后，旧对话结束回调仍执行 | 参考 CorpPresence 的 `CharacterVisitSession`（捕获当次来访/store 引用，结束时核对是否仍是同一个 store/run）；所有结束动作前校验 |
| T-07 | 当前游戏精确版本与 `mod-scan` 能力核对 | 第一次构建后用 F8 / `mod-scan` 自检；只用游戏类型补丁与官方接口，预期无 capabilities |
| T-08 | 成瘾“每日 tick”在一天中的时点（建议每日开始时）与周五判定的一致性；同一游戏日重复回调/读档重入 | 固定为每日开始加一次（含周五当天，周五结束用 `E = V + 5 × dailyExposureRate`）；**用 `lastExposureTickDay` 持久化去重**：仅 `day > lastExposureTickDay` 执行并写回当日（无论是否实际增长）；用数轴单测＋游戏内跳周/重载验证（断言 `addictionTier` 与 `dailyExposureRate` 分开取值、同日不重复加） |
| T-09 | 中文文本/立绘复用 `officer_lun` 之外，督察/政审干事用哪张原版立绘与名字 | 先文字说话人 + 通用治安部立绘；不新增美术（Q-09 定稿后再调） |
| T-10 | 多周事件叠加（④/⑤与报级、⑥窗口、评查、清查同周） | 用状态表单测“周历组合”；所有日切/开场逻辑先后顺序在 M1/M2 固化为优先级表 |
| T-11 | 卖人分支的**赏金 250 发放**与“伦入狱”状态（Q-05） | M10 前核对原版发钱/入狱/通缉相关接口；优先调用原版只加钱，避免触发通缉或原版伦线残留；`lunArrested` 自建并防重复发赏金 |
| T-12 | **成瘾品标签/类型与残余物品核实**（Q-07、Q-14） | 2026-12-25 已核实：麻醉品识别范围 4 件通过 `SetGameItemType("NARCOTIC")`（`ItemFeature`/标签系统区分见 T-14）；`ChemicalFeedbackHelper.IsNarcotic(item)` 实际是欣快度≥750 判定，**不是**麻醉品标签检查，禁止用作标签判定；烟、酒不是成瘾品；「止痛药」无虚构物品 ID。仍待：越权成瘾品“带成瘾品标签”的标签常量/命中清单（M6 前列出给策划）；`nightmare_dust` 非成瘾品；`caffeine_pill` 成瘾品身份未在本轮确认（沿用 T-12 旧项/待核对） |
| T-13 | 奥克莫吸注射器纯度与治疗判定（2026-12-25 更新） | **已确认**：`pink_alt_injector` 的纯度由 `ChemicalProductHelper.GradeProduct` 写入 `CHEMICAL_PRODUCT_PURITY_TAG`，公开读取 `ChemicalProductHelper.GetPurity(GameItem)`（0–100 double，缺失返回 0）；等级 id 可由真实条件 `ItemFeature.realCondition` + `GetGradeNumber` 得到（`cut_product`=2，≥45）；**不要用 `GetCurrentChemicalConditionId` 判断真实品级（它读显示条件，可被改标签）**。`liquid_nomore` 仅为液体/活性成分 ID。治疗 −1 还须实际欣快度=0 且实际毒性=0（Q-14）；其精确值读取方式见 T-15；M4 实机再核对真实成交物品实例 |
| T-14 | 物品 identifier 与旧 `item_` 前缀写法（2026-12-25 已核实，需后续代码修正） | 反编译 `Directory<T>.Create` / `DirectoryMaster.Item` 确认 `GameItem.identifier` 是目录注册键裸 ID：`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`、`pink_alt_injector`、`black_injector`、`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank`；`item_<id>_name/desc/flavor` 是本地化键。**风险**：现有 `LunRules.cs` 治疗常量仍写 `item_black_injector` / `item_pink_alt_injector`，与真实 identifier 不一致；本轮未改代码，M4 接入前必须统一修正（并补测试）。需小D/后续核实 `NARCOTIC` 在 `IsGameItemType` 与普通 Tag 两套接口中的准确调用方式。 |
| T-15 | 精确“实际欣快度=0 / 实际毒性=0”的读取 API（需小D反编译/查 DLL） | 现有公开 API 只有阈值化结果：`GetEuphoriaLevel(item)==0` 仅表示欣快度总量 <750；`IsToxic(item)==false` 仅表示毒性总量 <750；`GetLethalDose(item)` 仅返回 floor(总量/1000)。**无法据此证明“实际为 0”**（例如 50 µL 芬太：欣快 500→等级 0、毒性 100→IsToxic false，但均非 0）。需要小D确认：① 是否存在直接返回实际欣快度/毒性总值的公开方法；② 若无，是否可安全遍历公开的 `Liquid.Liquids`，对每个 `liquid.currentPart` 读取物品上的体积 tag（`GetInt`）并乘 `liquid.euphoria` / `liquid.lethality` 得到精确总量；③ 该读取对化学成品（`dream_dust` / `fanta_pill` / `pink_alt_injector`）在预置与成型机产物上都可靠。确认前不得把“等级 0 / IsToxic false”当作“=0”。 |
| T-16 | 本轮待创作者/小D确认项（2026-12-25，不猜测、不擅自补机制） | **真正待确认（5 项）**：① 梦尘购买要求的真实纯度门槛具体数值（示例 45% 通过、0% 拒绝；**尚未确认，不得擅自设为 45%**）；② `bottled_water_premium`（瓶装泉水）存在但不在 7 种排除名单，是否也移出购买池？③ `pink_alt_injector` 纯度/欣快/毒性任一不合格时：是否仍收购？是否计购买成瘾增加？若实际毒性≥750 是否也触发死亡结局？④ 低药效反馈组合边界：同场同时有有效成瘾品（≥1000）与低药效品（750–999）时，低药效反馈是否仍记录？（**基本规则已由 D-58 确认**：750–999 不增加成瘾度并记录反馈；仅“同场还有有效成瘾品时的组合”待定）；⑤ 死亡结局事件本体实现阶段（沿用 Q-10 暂留空，不擅自提前制作）。**已明确、不再列入待确认**：`pink_injector`/`pure_white_injector` 按常规池有效成瘾品计购买环节 +1（见 F-17、§5.1）。**仍属 T-15 技术待核实**：精确“实际欣快度=0 / 实际毒性=0”的读取方式。 |

---

## 7. ⑦「屠夫巡逻」的处理（已定：v0.1 不加入）

### 7.1 决定（2026-12-23，Q-04）
- **v0.1 不加入屠夫巡逻事件**，留到屠夫剧情更新后再制作。
- 因此 **v0.1 只有六个晋升机会：① 值夜班、② 换警棍电池、③ 上交累计 500 违禁品、④ 举报卖违禁品的商人、⑤ 退休派对、⑥ 社区维稳**。
- ⑦ 不计机会、不计“错过”、不占任何日期、不生成任何内容；`opps` 只读写 1–6，`patrolOpp7` 留作空字段。
- 5 级可达：六个机会里做成 5 个即到 5 级；若错过 2 个则只到 4 级（“最高 4 级”的容错按六机会自然成立）。进度/文案写“六个晋升机会”，不要写“7 个缺 1 个”。

### 7.2 保留的记录：为什么当时要特别检查
- 原 v14 的 7 个机会含 ⑦，且 ⑦ 没有日期、又绑在屠夫线第三阶段（举报日 D+12 阶段三、D+13 伦上门要违禁品）；如果按原表实现，独立版玩家会天然少一个机会，还会被算成“错过”占掉 2 次容错。
- 现在按“**不加入**”处理：不伪造巡逻剧情、不绑定未定日期、不占周历；等屠夫线更新后再恢复第 7 项（届时再定日期与容错规则）。
- **将来接回的接口**：状态里保留 `opps[7]` / `patrolOpp7` 的空位；`rank = min(5, 已兑现数)` 只统计 1–6；接回时增加第 7 个触发源并把上限计数扩到 7 即可，主循环不用改。

---

## 8. CorpPresence 源码核对：能借什么、兼容性依据

> 核对对象：本机 `probe/_cp/CorpPresence-main/`（aamobe/CorpPresence，版本 1.3.4）。仅做**源码阅读**，未编译、未进游戏运行；不复制其代码或图片美术（其 README 有“公开源码 ≠ 授权再分发”的说明，若未来要直接用代码或素材需联系作者；方法/架构参考可以）。

### 8.1 它是什么（源码确认）

- 官方 Mod：`src/CorpPresence/Main.cs` 实现 `IMod`（`Init(ModManifest)`、`OnEnable`、`OnDisable`），用 Harmony 和 Unity `GameObject` Host；目标 `netstandard2.1`，需要 .NET 8 SDK 或更高（`docs/mod-development-guide.md`）。
- 体量：`src/CorpPresence` 下约 200 个 C# 文件，覆盖 6 个新人物（`Engine.All`：Isa、Milo、Seline、Rosen、Doreen、Mentor）、公司/订单/配送、物品、存档、UI、美术等。不是一个小 mod，**只借结构，不整体移植**。
- 自定义人物体系：
  - `Characters/Character.cs`：人物抽象（Id、Name、Faction、好感阈值 Thresholds、CashNeeded、Portrait、买卖判定 Accepts/PriceMultiplier、每日间隔等）。
  - `Characters/Engine.Scheduling.cs`：用自建状态 `CharacterState` 记录 `PendingDay/PendingKind/QueuedDay/LastVisitDay/NextDailyDay`；每天结束排下一批；在顾客生成阶段（`OnGenerateCustomerVeryLate` → `Engine.Schedule(manager)`，及 `GetNextClient` 补丁）把顾客插进 `clientStack`（插入位置用随机数决定，避开队首），有 `ServiceRetry` 失败重试。
  - `Characters/Engine.Dialogues.cs`：工厂 `Create(Character, kind)` 构造 `StoreClient`：设 `identifier / displayName / spriteName / clientIntent / dismissable`，`AddBasicDialog()`，标签清单，`CompleteClientCreation()`，`SetBudget(...)`、`willAcceptItem`、`placedWrongItemWhenSellingToDialogue`；用 `Dialogue.SetText().NextDialogue().AddChoice(...)` 组对话；有 `OnArrival`、`OnIntroduced`、`allDoneDialogue`；结束时 `CurrentClientLeave()` + 把未买货物收回。
  - `Characters/CharacterVisitSession.cs`：捕获 `StoreSession`、存档状态、`StoreClient`；`IsCurrent` 防串档（换档/重载后旧会话失效），`TryFinish()` 防重复结束。
  - `Characters/Engine.Trading.cs`：特殊摆放/赠品/预算补齐等。
  - `Persistence/`：`SaveSlot` 直接读写 `PlayerStore.modData` 字典（键 `"CorpPresence"`）；`SaveBinding` 绑定 `PlayerStore` 实例与 `runID`；`CorpState` 读失败不覆盖（`ProtectUnreadable`）；`StoreSession` 会话版本号。**这是它能撑过读档/换档/重载的根基。**
- 官方 Mod 能力（指南）也支持：`IMod`/`ModHook`/`ModHelper.SetModData`、`OnGenerateCustomer*`、F8/F9、无新顾客立绘注册 API、修 UI/核心循环不支持 → 需要 Harmony。CorpPresence 的做法与官方指南一致：官方入口优先，其余 Harmony。

### 8.2 可借鉴 / 不可照搬

| 做法 | 是否借鉴 | 理由 |
|---|---|---|
| 自定义人物 + 每日调度 + 插入顾客队列 | ✅ 借鉴结构 | 与伦线“周五定访/特别上门”同类；但我们固定日，不需要它的随机间隔/好感阈值决策 |
| `StoreClient` 工厂字段用法、对话链、选项、`OnIntroduced`、`allDoneDialogue`、离开清理 | ✅ 借鉴 | 官方 API 之上的成熟组合；能少踩坑 |
| `CharacterVisitSession`/`StoreSession` 的“当前会话是否还是原会话”守卫 | ✅ 必须借鉴思路 | 我们所有对话结束回调、延迟到账/次日效果都要防串档 |
| 存档绑定/坏档保护 | ✅ 借鉴原则；**实现用官方 `ModHelper.SetModData`** | 官方已提供按局 JSON；不必直接用 `modData` 字典；官方接口更符合 2026-12 能力规则 |
| `ServiceRetry` 失败重试、预算/物资摆放、`HiddenStashHelper` 等 | ⚠️ 只参考场景 | 它的赠品/公司配送跟我们储物格/交易不同，不能照抄 |
| 大量 Harmony 钩子（`Hooks.cs` 几十处，覆盖机器、农业、电话、UI、库存恢复…） | ❌ 不照搬 | 我们只需要 6–8 个目标补丁；补丁越多越容易与更新或其他 mod 冲突 |
| 直接反射/字符串查方法/自建大量 Unity 组件 | ❌ 避免 | 2026-12-10 后游戏扫描器收紧 `reflection-external`/`dynamic-code`；我们只用 `typeof(游戏类型)` + `AccessTools.Method` 的合法写法，必要时 `ModReflect`，并跑 `mod-scan` 自检 |
| 美术资源/完整代码 | ❌ 不搬 | 版权与兼容性；我们零新美术 |

### 8.3 兼容性依据

- 我们的目标游戏与 CorpPresence 1.3.4 同为官方 `Probably Stolen`（其 csproj 同样以本机游戏安装目录下的 `Probably Stolen_Data\Managed` 引用游戏程序集；本机已确认 DLL 存在）。
- CorpPresence 使用官方 `IMod` 与游戏自带的 `0Harmony`，在它的 csproj 里用 `$(GameManaged)\Unity*.dll;Assembly-CSharp.dll;0Harmony.dll;Newtonsoft.Json.dll` 引用且 `Private=false`（不把自己不需要的库打进包）。这是我们编译工程的模板依据。
- 它用 `netstandard2.1` 与 .NET 8 SDK，和官方指南一致；本机缺 SDK，需先安装。
- **不确定/需实测**：本机当前 DLL 文件日期为 2026-12-12，游戏版本号需 `ModHelper.GetGameVersion()` 确认；CorpPresence 的最新版是否针对该版本更新未知；其使用 Harmony 与直接字段访问在本机 `mod-scan` 下是否全通过也未测。我们只借“结构+官方入口”，并且第一个可编译包就要跑 `mod-scan` 与进游戏验加载。

---

## 9. 开发顺序（可独立编译、测试、验收的小模块）

> 原则：每个里程碑都产出一个能进游戏的 DLL（不是半截源码）；每个里程碑只依赖前一里程碑已验证的接口；验收在测试存档做，并更新 `tests/test-log.md` 的对应条目。**当前进度（2026-12-25）：M0 工程骨架已完成并验证通过（见 `tests/test-log.md` 的 M0-01–M0-08）；M1 分三批推进，M1-A 初版（`ae48df8`、`b41e492`）为历史证据，M1-A rev2（`0b6ad2c`）已通过 ChatGPT 独立代码审查与创作者正式验收（离线测试 PASS 401 / FAIL 0；未实机验证）；M1-B（状态持久化/JSON 编解码/会话防串档）可进入准备与实施阶段、尚未开始；M1-C（F9 面板/游戏内验收）未开始；M2 及后续里程碑尚未完成、尚未验证。D-61 与 2026-12-25 购买/检测规则仅文档同步、尚未进代码。**

| 里程碑 | 内容（模块） | 依赖 | 验收标准（游戏内可观察） | 这一阶段不碰 |
|---|---|---|---|---|
| **M0 预检 + 工程骨架** | 官方模板建工程（`manifest.xml`、`PlotExpansion.csproj`、`Main.cs` 入口）；引用游戏 DLL；F9 调试面板（查看状态/设天数/设数值/设置机会）；`ModLog`；`mod-scan` 自检 | 先装 .NET SDK、建 `dev.txt` | 进游戏 F8 有模组版本与日志；F9 有面板可改调试状态；退出/重进不报错；`mod-scan` 无拒绝项 | 任何剧情逻辑 |
| **M1 存档与规则内核** | 状态表 §5.1（JSON 序列化）；纯函数规则层（好感/`addictionTier` 与 `dailyExposureRate`/越界 `E = V + 5 × dailyExposureRate`/成瘾增加两环节独立 +1 上限与增加优先/成瘾减少按物品 ID 每次来访去重/每日 tick `lastExposureTickDay` 持久化去重/服务价格/阵营与机会计数）＋离线单测；坏档保护；`CharacterVisitSession` 式会话防护骨架 | M0 | 调试面板改数值→保存→读档保持；新游戏是默认值；第二局不串第一局；单测边界（E=30 触发、成瘾每周总增加上限 +2（D-61，三源全有效仍只 +2；当前 `0b6ad2c` 代码仍为旧 +3，尚未按 D-61 改码）与两环节 +2 封顶、成瘾 12 时赛纳普斯+奥克莫吸=1、增加优先于减少含额度已满后的第三来源、同 ID 减少每次来访只一次、好感 +20 周限、同日 tick 只执行一次）全通过 | 顾客/对话 |
| **M2 访客外壳 + 对话菜单 + 按铃** | 自定义伦 `StoreClient` 工厂（立绘/名字/气泡/来源标记）；`Dialogue` 菜单构建器（动态选项、置灰）；**Spike S-01：购买→按铃/花完→近况的切换方案**；普通顾客按铃回归 | M1 | 调试按钮“生成测试伦”能进店说话、出三选项菜单（内容先占位）；按铃行为符合设计；普通顾客仍正常离开 | 真实剧情数值 |
| **M3 日程 + 分线（D12/D16/D21 + 关闭 D20/D24）** | 日历调度器；原版 `CheckStoryLineOfficerLun` 启动关闭 D20/D24；D21 新顾客；D26 起周五调度；初始好感 0 + 三次完成交易各 +10；`phase/line/addiction` 迁移；调试跳天 | M2（Q-01 已定） | D12/D16/D21 每次完成交易 +10、按铃遣散不加；D19 无定访、D26 首次定访；D20/D24 原版盈余/盘查不再出现；D21 给/不给成瘾品正确分线；之后每周五出现；D12/D16 原版事件仍正常 | 完整开场/购买清单/服务 |
| **M4 周五三段之一：开场 + 购买** | 戒瘾感谢、报级逐字（待报队列可先用调试模拟完成）、盘查预警（≥1 级且到店好感 ≥30；只是台词；没倒计时说“没什么问题”）；购买预算/两线清单/常规止痛药池 3 件及三档没收与特殊 2 件/真实纯度检测（辨伪标签）/成型机原液规则/移除掺药水 7 容器/赛纳普斯吐槽/梦尘-芬太片实际欣快度成瘾 +1 与低药效反馈/毒性 ≥750 死亡判定接入/按铃或预算完进近况/对话结束结算；屏蔽原版掺药回访（Q-14–Q-16、T-14–T-16 待确认项确认后定稿） | M3（Q-01、Q-11 已定） | 白线按 D-73 收食物、烟、普通医疗和奥克莫吸；灰线常规付费池 3 件/特殊 2 件、7 种水容器全拒收、改标签被识破、两个成型机示例正确、纯度/欣快/毒性边界与低药效反馈正确；预算公式与日志一致；购买/对话结束成瘾结算正确；按铃/花完进近况；预警播报不改 `dayUntilInspection` | 近况三选一/服务/交违禁品 |
| **M5 近况三选一 + 交违禁品 + 周额度** | 菜单循环（需要帮助/交违禁品/没事、还有事吗、算了）；按 S-07 补测及 S-08 隔离结果实现交违禁品收货/标签/灰线例外/价值累计/500 达成；纯上缴不给钱；梦尘按 `dream_dust`；周好感+20 上限；成瘾/好感结算接入 | M4（Q-07、Q-08 已定） | 三选一循环符合；交违禁品白/灰差异正确（一档芬太片计入，梦尘与二三档芬太片不计）；赛纳普斯/奥克莫吸不是违禁品；+10 只一次、不给钱；累计 500 对话结束触发③；只增不减不过期；取消不算成功，白 0 另查；主动上缴本身不改 SecData | 各服务效果、晋升报级 |
| **M6 服务菜单 + 越权 + 数值引擎** | 按到店快照出菜单；好感不足置灰；服务扣费/越界当场；越权按档出击（当面收价值 50×越级、带成瘾品标签的物品）；灰线每日越界 tick（含冻结字段）；服务使用额度 | M5（Q-07 已定） | 1–5 级菜单正确；好感不够/成瘾品不足或不对置灰；越权数值、标签与价值门槛正确；灰线每天 tick 正确；白线不 tick；菜单只出剩余项 | 三个具体服务效果（M7/M8） |
| **M7 服务·盘查替换** | **Spike S-02**；`CreateInspectionClient` 拦截/替换；自定义伦盘查对话；已生效置灰；冷却正常 | M6；原版盘查门槛核对 | 设置替换后下一次原版盘查变成伦转一圈：无盘查 UI/无没收；之后正常冷却；不替换清查/评查；未设置时原版盘查照常 | 物资自取、证据消除 |
| **M8 服务·物资自取 + 证据消除** | **Spike S-03/T-08/T-12**；储物格前置与周一投递；L3/L5 物品池（Q-09 默认；清单送审 R-03）；证据消除次日夜里按 II 级算法降 `SecData` + 夜报顺序；灰线当面收成瘾品与 +1 成瘾；4 级本职/白线例外 | M6（Q-07 已定、Q-09 按默认） | 没储物格不扣费；周一储物格出现、可拿、读档保持、不混拾荒池；证据消除后次日 crimeAmount 按 II 级下降、夜报在善后人前；当面成人品（带标签/价值达标）；白/灰/本职/越权各分支正确 | 内部清查演出、例行评查 |
| **M9 晋升事件与报级（①–⑥，没有 ⑦）** | ① D29 咖啡因；② 白 D36/灰 D41 电池（回白遵循 D-63）；③ 承接 M5；④ 举报商人（**Spike S-04**）；⑤ 退休派对（**Spike S-05**）；⑥ 维稳D56 请求、D57–59 执行（武器+弹药，改装件不算）；按 D-88–94、99–104 分批叙述、统一报实际等级和新增功能；**⑦ 不加入** | M4/M5/M8（Q-02、Q-03、Q-04 已定） | 各事件只在指定日期/条件生成，给对物品完成 +20；错过不补；⑥ 窗口内卖武器/弹药 → 违规永久错过，卖改装件/其他不算；报级话术与 rank 正确（六机会）；积压、跨级、满级按 U-12；无任何 ⑦ 内容 | 内部清查、评查 |
| **M10 内部清查 + 例行评查（各一题实验版）** | 周五判定 `V` / `E = V + 5 × dailyExposureRate`；清零冻结；周日纸条；下周三 `secAuditor` **1 题**（友善/一般/很差/我要举报 → 漂亮/勉强/翻车/卖人，卖人 = 伦入狱 + 赏金 250，T-11）；同周评查顺序；白线首次报至 ≥3 的次日周六 `secReviewer` **1 题**（草稿第 1 题 → 好评/合格/留察 ±1）；结果旗标与下周五反应 | M6/M9（Q-05、Q-06 已定一题版） | 公式边界（E=30 等号）正确；触发后 tick 冻结到周三；周日纸条、周三督察；四个选项对应四种结果，卖人赏金 250 只发一次、线断；评查 ±1 且仅一次；两套被查不同人/台词；同周顺序正确；实验版清查不改好感 | 致亡完整事件 |
| **M11 致死占位 + 收口回归** | 灰线实际毒性 ≥750 死亡判定（Q-16/D-59；`IsToxic` 恰为 750 阈值）→ `deathPending` 占位（事件本体是否暂不制作沿用 Q-10，待确认，T-16）；全流程跑 D11→D68；存档/重开/换档/禁用恢复；更新 `tests/test-log.md`、`CHANGELOG.md`、准备 v0.1 包 | M1–M10（Q-10/T-16） | 上述各里程碑测试全部回归通过；致死标志只在实际毒性 ≥750 时触发、不自动断线；旧版存档/坏档不崩；禁用 mod 后存档可正常载入；游戏内记录写入 test-log | 屠夫线接入、致死事件本体（若仍留空）、Chapter 2 |

### 9.1 Spike S-01 技术验证安排（M2 执行；M0 不实现剧情交互）

> 结论先行：S-01 验证的是“**同一位伦警官在一次到访里连续走三段**（开场 → 购买 → 近况三选一，且交违禁品时要再次触碰柜台）在游戏里能不能做”。它是 M2 的准入测试；**M0 阶段不写任何顾客、对话、菜单或交易交互**，只保留以下安排与备用方案。

**要验证的最小范围（M2 的 Spike 只做一次性临时测试代码，不进正式剧情）**
1. 同一个自定义 `StoreClient` 实例：生成 → 玩家买卖（或按铃/预算耗尽的结束回调）→ 切到对话选项菜单（占位文字即可）→ 再返回。
2. 交接点的行为：购买阶段按铃/预算花光**不遣散**该顾客而是进入下一段；进入近况后按铃**不能再走**，只能点占位“没事”离开（`tryInterceptDismiss` 的单次语义 + 我们自己的阶段判断）。
3. 第二段“交违禁品”的收货：优先复用原版柜台/交易流程（临时购买意向、回调后结束），或在对话回调里扫描柜台物品并直接结算；确认不会误触原版犯罪/声望/证据/回访。

**主方案（A：同客户切换）**
- 用 `StoreClient.SetBudget` / `OnItemBought` / `IsClientBusinessDone` 等确认购买结束点；用 `tryInterceptDismiss` 拦第一次按铃；在结束动作里切换 `Dialogue` 到占位三选一；交违禁品用一次性回调收货。若成功，M4–M5 按此实现，体验最顺。

**备用方案（B / C，任一失败时启用，不阻断开发）**
- **B · 同日连续子来访**：一次到访拆成同一天、相邻生成的第二个伦（或同一场景里重新调用顾客队列）来承载“近况/交违禁品”；玩家需要点一次离开/继续，台词里用一句“对了”衔接。代价：多一次顾客进入/界面切换，需要验收按铃归属与存档安全。
- **C · 对话回调直收**：不做第二次原版柜台界面。购买结束后进三选一点“交违禁品”，由对话选项回调直接遍历玩家**已摆上柜台**且带标签的物品并结算（或让玩家把东西摆好再点确认）；交完立刻回“还有事吗”。代价：没有原版交易动画/音效，操作性稍弱，但实现最稳、对原版系统侵入最小。
- **保底原则**：A 不通就走 B；B 也受界面/顾客队列限制就走 C。三条都不碰原版犯罪/盘查结算；若某条需要修改原版顾客核心逻辑，立即停止并回报，不自行扩大补丁范围。

**S-01 验收标准（M2 通过才开 M4/M5 完整剧情）**
1. 一次到访可连续完成：进入 → 购买阶段 → 按铃或预算耗尽 → 占位三选一 → 占位交违禁品（或备用方案 B/C 的等价步骤）→ “没事”离开。
2. 同一天普通顾客按铃正常离开；伦在近况阶段按铃不走；退出重进/读档不残留坏顾客或卡死。
3. 记录所选方案、失败原因与最小复现步骤到 `tests/test-log.md`；在 M0–M1 仍只写“计划/待验证”。

---

**为什么这样排而不是直接从“初始三次”开始写**：M0–M2 是所有剧情单元的承重墙（尤其自定义顾客/菜单/按铃和存档守卫）；没有它们，后面的每一步都会返工。原任务建议的“工程加载 → 数据保存 → 日期触发 → 三次分线…”顺序，本质一致，只是把“访客外壳 + Spike S-01”提前成 M2，因为不先确认一次到访内怎么切换购买/菜单，M4–M5 的实现方式可能整块改。

---

## 10. 需要你配合的事情（按时间顺序，尽量少占你时间）

> 你不需要学编程；下面每项都写清“要你做什么、为什么、大概怎么做”。能由我在终端/文件里代办的（如建 `dev.txt`、备份存档、装 SDK 后验证），我会先问你再办。

### 10.1 开工前准备（留档：2026-12-23 已全部完成）

> 本节原为 M0 开工前需你配合的事项。截至 2026-12-23 晚：.NET SDK 10.0.405 已装到用户目录、`dev.txt` 已创建、游戏路径与版本已确认，M0 工程骨架已完成、验证通过并部署。下表保留作历史记录；**2026-12-25 进度：M1-A rev2 已通过 ChatGPT 独立代码审查与创作者正式验收（离线测试 PASS 401 / FAIL 0，未实机验证）；M1-B 可进入准备与实施阶段（尚未开始）；M1-C 未开始；M1 整体及后续里程碑尚未完成、尚未实机验证。**

| # | 要你做什么 | 为什么需要 | 怎么操作 |
|---|---|---|---|
| 1 | **安装 .NET 8 SDK（或更高）** | 现在电脑只有 .NET 运行时（能玩某些程序），没有编译工具包，**无法把 C# 代码变成 Mod 的 DLL**。CorpPresence 与官方指南要求 .NET 8 SDK 以上 | 打开 https://dotnet.microsoft.com/download → 下载 **.NET SDK 8.0（或更高）Windows x64 安装包** → 下一步安装（可能要管理员权限）→ 装完告诉我。我会在终端跑 `dotnet --list-sdks` 验证。**不需要装 Visual Studio** |
| 2 | **允许我创建 `dev.txt` 并确认 Mods 文件夹** | `dev.txt` 是游戏的“开发者模式”开关：没有它，F8 日志和 F9 调试按钮不出来，我们就很难看报错、跳天数测试。它只在本地测试，不会随 Mod 发给玩家 | 位置 `<游戏安装目录>\dev.txt`（空文件，名字必须正好是 `dev.txt`，不是 `dev.txt.txt`）。也可让我来创建；若你没装好 .NET 也没关系，这步可先做 |
| 3 | **确认游戏路径/版本没有变动** | 编译要引用 `<游戏安装目录>\Probably Stolen_Data\Managed\Assembly-CSharp.dll`；版本不对可能接口不一致 | 打开 Steam → 库 → 右键 Probably Stolen → 管理 → 浏览本地文件，确认还是 E 盘这个目录。不用改任何东西 |
| 4 | **确认规格并开工**（已有 Q-01–Q-11 及 Q-12 答复已全部写入 §6.1） | **已完成**：规格已审核通过、M0 已完成；M1 已开工，M1-A rev2 已通过审查与创作者验收（离线 401 PASS / 0 FAIL；未实机验证），M1-B 待按既定规格推进 | 历史记录，无需再次确认；仍待补的 R-01–R-07 不阻断 M1 |

### 10.2 每个里程碑之后（M1 起，大约每次 10–30 分钟）

| # | 要你做什么 | 说明 |
|---|---|---|
| 5 | **进游戏跑测试清单并反馈结果** | 每次我会准备一份简短清单：进哪个存档（我会先备份到安全文件夹）、按 F9 点哪个按钮、做什么操作、应该看到什么；你只需照做并告诉我“第几条通过/不通过、屏幕上是什么”，不通过就把 F8 红色报错截图或告诉我文字。 |
| 6 | **使用一个专门的测试存档** | 不动你的正式存档。我会先把 `<存档目录>` 下的存档文件复制备份（或由你复制到别处），每次测试前确认。 |
| 7 | **如果游戏更新了，先等等再测** | 游戏更新可能改变原版方法与接口；若 Steam 自动更新了 Probably Stolen，启动游戏前先告诉我（或看游戏版本），我先核对兼容再发测试包。 |
| 8 | **安装后如遇杀毒/权限拦截** | 安装 SDK 或写入游戏文件夹时 Windows 可能询问管理员权限；选择“是”。如果杀毒软件拦截，告诉我截图，不要自己关闭防护。 |

### 10.3 不需要你做的

- 不需要写代码、不需要看懂 C#、不需要学 Unity/.NET 命令、不需要手动复制 DLL 到 Mods（我来构建部署）、不需要处理 GitHub（SSH 已配好）、不需要装 Visual Studio、不需要注册其他账号。
- 如果 .NET 安装或创建 `dev.txt` 你不方便做，直接告诉我，我可以远程一步步指导或代做能做的部分。

---

## 11. 审核回执与下一步

**已收到的回复（2026-12-23）已全部写入 §6.1、对应单元与 §9：**

1. 初始好感 **0**；D12/D16/D21 每次**完成交易** +10 好感（按铃遣散不算）。
2. ⑥ 社区维稳按 D-92 执行。
3. ⑥ 禁售含**武器 + 弹药**，**不含改装件**；违规/超期 → 永久错过、不补。
4. ⑦ 屠夫巡逻**不加入 v0.1**（留到屠夫剧情更新）；v0.1 共**六个晋升机会 ①–⑥**。
5. 内部清查 **v0.1 一题实验版**：「你觉得伦警官是什么样的人？」→ 友善/一般/很差/我要举报 → 漂亮/勉强/翻车/卖人；卖人 = 举报伦警官入狱、**赏金 250**；好感数值暂未给 → 实验版先不改好感。
6. 例行评查 **v0.1 一题实验版**：沿用草稿第 1 题「办事怎么样？」→ 好评/合格/留察（±1 好感）。
7. 越权成瘾品：**按价值 `50×越级等级`**、**按物品标签**（带标签的才行）、**当面给**。
8. 交违禁品：累计只增不减不过期；赛纳普斯/奥克莫吸**不是违禁品**；梦尘 ID **以原版为准**（`dream_dust`）；**不给钱**。
9. 三项服务细节按**默认**：周一开门前投递；L3/L5 物品池由我草拟后送审；文案占位。
10. 致死事件**暂不制作**，后续补充；触发条件不变（纯度数据游戏已有）。
11. 盘查预警**只是台词**；没有倒计时说“最近你的店没什么问题”。

**仍待你补的细节（不挡 M0–M8，见 §6.1 R-01–R-07）**：清查三档好感数值；评查一题版确认；L3/L5 物品池与刷入时点；服务/纸条/夜报等文案；D21 开场定稿；未取物资叠加默认。

**下一步**：M0 工程骨架已完成并验证通过（见仓库 `tests/test-log.md` 的 M0-01–M0-08 与 `CHANGELOG.md`）；**M1 及后续里程碑尚未完成、尚未验证**。后续按 §9 顺序推进 M1（存档字段与纯规则内核）。仍待你补的细节（R-01–R-07）不阻断 M1。

---

*（本文件为规格与计划，不包含实现代码；已按 2026-12-23 的 11 条回复更新并审核通过；M0 工程骨架已完成并验证，M1 及后续里程碑尚未完成、尚未验证。归档：`docs/specs/len-v0.1-implementation-spec.md`。）*
