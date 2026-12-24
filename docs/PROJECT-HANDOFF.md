# 项目交接文档（PROJECT-HANDOFF）

> 用途：供 ChatGPT 在每次开启新聊天时首先读取，用于恢复《深空当铺》剧情扩展 MOD「Plot Expansion」的项目背景、创作者已确认的决定、开发进度、当前代码基线、风险与下一步任务。
> 本文档不是 README，也不是开发计划书；它是跨聊天窗口的**权威上下文索引**。发生冲突时按本文档附录 B 标记的冲突处理，不自行选择一个版本。
> 最后更新：2026-12-25　｜　代码基线：`main` @ `0b6ad2c`（2026-12-25 仅设计文档同步，未改代码；见 §11）
> 快速阅读顺序：本文档 → [`README.md`](../README.md) → [`docs/plans/m1-implementation-plan.md`](plans/m1-implementation-plan.md) → [`docs/plans/m1-addiction-tick-revision-plan.md`](plans/m1-addiction-tick-revision-plan.md) → [`docs/specs/len-v0.1-implementation-spec.md`](specs/len-v0.1-implementation-spec.md) → [`docs/decisions/decisions.md`](decisions/decisions.md) → [`tests/test-log.md`](../tests/test-log.md)

---

## 1. 项目基本信息

| 项 | 内容 |
|---|---|
| 游戏 | 《深空当铺》（Probably Stolen），本地验证版本 1.0.1.5（Steam buildid 27316719） |
| MOD 名称 | **Plot Expansion**；manifest ID `plot_expansion`，版本 `0.1.0`，作者 `garsbary`，适用游戏 `1.0.1`，程序集 `PlotExpansion.dll`，无额外权限声明 |
| GitHub 仓库 | https://github.com/garsbary/Plot-Expansion （分支 `main`，公开仓库） |
| 仓库定位 | 正式版本管理、设计归档与备份中心；构建产物（DLL）、本机配置、测试存档、凭据不入库 |
| MOD 创作目标 | 给原版剧情较薄的角色（屠夫、伦警官、通缉犯等）补长期剧情与互动；用这些关系放慢买房前的节奏，并为买下店铺后的后期提供持续经营与剧情回报目标；不依赖原版未启用 / 半成品系统（如势力行动），新状态由 MOD 自己保存 |
| 当前阶段 | **M1「存档与规则内核」进行中**：M0 已完成并实机验证；M1-A rev2 已提交离线测试结果，待 ChatGPT 代码审查与创作者验收；M1-B、M1-C 未开始；M2 及后续未开始 |

### 分工

| 角色 | 职责 |
|---|---|
| **创作者（用户）** | 最终创作决定者；确认或修订剧情规则与数值；批准实现方案；最终游戏内验收者；决定是否接受代码审查结论与提交 |
| **ChatGPT** | 新聊天窗口的项目协作者：需求分析、剧情设计审查、实现方案审查、代码审查、测试设计、技术解释；其审查结论与建议**不等于**创作者确认，也不等于实机验证 |
| **当前助手（WorkBuddy）** | 实际编写与修改代码、编写文档、编译、运行离线测试、Git 提交与推送、在获准范围内的实机测试；每次提交提供修改的 `.cs`、GitHub commit、编译输出、测试输入与实际输出、游戏日志（如适用）、未验证事项 |

### 长期约束

- 不修改原版游戏文件；**绝对不污染正式存档**；测试必须使用独立测试存档（沿用完整备份 → 测试副本 → 还原并逐文件 SHA256 校验的流程）。
- 不擅自修改已定稿的剧情规则、数值与公式；规则变化必须先更新规格/决定记录，等待创作者确认。
- 不提前开发未获批准的里程碑；不制作顾客、对话、日程或剧情（M2 起）直到对应阶段获批。
- GitHub 使用普通提交与普通 push；不 force push、不改写已公开历史；提交说明用清晰的英文；不提交 `bin/`、`obj/`、`local.props`、DLL、存档、密钥等（见 `.gitignore`）。
- 状态口径必须诚实区分：助手自测通过、ChatGPT 审查、创作者验收、游戏实机验证是四个不同状态。

---

## 2. 核心创作理念与叙事原则

以下为创作者明确的创作方向（来源：创作者 2026-12-24 交接文档任务指令；与 `docs/project-plan.md` 的“买房前 / 买房后两条腿”一致）：

1. **玩家是下层区的小店经营者，不是企业巨头。** 不要让玩家成为企业权力斗争的中心人物。
2. **王尔德和霍尔特代表不同的经营逻辑，不是简单的善恶对立。** 后续剧情不应把两人写成脸谱化的好人 / 坏人。
3. **大人物决定风向，街区承受风浪，玩家负责把自己的船开下去。** 叙事重点是街区与小人物的承受、适应与选择，而不是玩家操盘大势力。
4. **买房后仍然保留长期经营和逐步发展的空间。** 第二章（霍尔特）不是简单终局清盘，玩家仍有经营节奏与成长余地。
5. **前期帮助 NPC，后期通过 NPC 关系形成剧情回报。** 前期的投入应在后期以人脉、帮助或立场反馈的形式回来。
6. **不要擅自把玩家推向企业权力斗争的中心。** 任何后续剧情提案若与此冲突，必须显式标出并等待创作者决定，不得自行改方向。

补充说明（来自 `docs/project-plan.md`，属于既定产品方向，非本次新规则）：原版买下店铺后缺少持续经营目标；MOD 反馈尽量走原版已有动作（盘查、举报、委托、夜报、新闻）；新状态由 MOD 自己保存；先写清玩家能看到什么，再进代码，进游戏后才记入验证日志。

---

## 3. 创作者已确认的规则

> 本节只记录创作者明确确认过的内容。ChatGPT 或助手的分析、建议、技术推断若未获创作者确认，不得写成已确认规则。
> 数值与规则的完整定义以 [`docs/systems/variables.md`](systems/variables.md)、[`docs/decisions/decisions.md`](decisions/decisions.md)、[`docs/character/len.md`](character/len.md) 与 [`docs/specs/len-v0.1-implementation-spec.md`](specs/len-v0.1-implementation-spec.md) 为准；本节高亮 2026-12-24 成瘾 / 物品分类规则与 2026-12-25 购买机制 / 药物检测规则及项目边界。

### 3.1 购买物品分类、化学成品检测与成瘾度判定（2026-12-24 初版；2026-12-25 修订）

**命名核实（2026-12-25，反编译 `Assembly-CSharp.dll`）**：游戏 `GameItem.identifier` 为目录注册键**裸 ID**：`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`、`pink_alt_injector`、`black_injector`、`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank`。`item_<id>_name/desc/flavor` 是**本地化键**，不是物品 ID；旧文档/旧代码里的 `item_dream_dust`、`item_fanta_pill`、`item_pink_alt_injector`、`item_black_injector` 等是旧写法/本地化键前缀。**风险**：现有 `LunRules.cs` 常量仍用 `item_black_injector` / `item_pink_alt_injector`，与真实 identifier 不一致；本次未改代码，M4 接入前必须修正（§8 #5、T-14）。

**烟 / 酒（D-56 继续有效）**：
- **烟**：白线和灰线购买清单都会购买；属于普通日用品；不增加成瘾度；不得被归类为成瘾品。
- **酒**：只有灰线购买清单中有酒；用于暗示伦警官已经逐渐沉溺于麻醉自己的快感——这是人物状态和剧情表现，不代表酒本身具有成瘾度增加效果；不增加成瘾度；不得被归类为成瘾品。

**常规「止痛药」购买池（灰线；2026-12-25 创作者确认，D-57）**：
- 「止痛药」仍是伦警官与玩家之间的**剧情暗语**（两人相识从止痛药开始），**不是游戏物品 ID，也不是程序中的物品分类**；程序不得创建或检查虚构的「止痛药」物品 ID。剧情文本可继续使用该称呼。
- 它实际指伦警官愿意购买的 4 种**带麻醉品标签（`NARCOTIC`）**物品：

| 物品 | 实际 identifier | 检测要求 |
|---|---|---|
| 奥克西莫注射器 | `pink_injector` | 不检测纯度 / 欣快度 / 毒性（无纯度及成分数据，无法自行制作） |
| 纳洛通注射器 | `pure_white_injector` | 不检测纯度 / 欣快度 / 毒性（同上） |
| 一小瓶“梦尘” | `dream_dust` | 检测真实纯度、实际欣快度、实际毒性（化学成品） |
| 芬太片 | `fanta_pill` | 检测真实纯度、实际欣快度、实际毒性（化学成品） |

- 白线仍只买食物 + 烟，不收常规「止痛药」池 / 任何麻醉品、不收赛纳普斯 / 奥克莫吸、不收任何水容器。

**特殊购买物品（灰线；D-57、D-60）**：

| 物品 | 实际 identifier | 标签 / 数据 | 判定 |
|---|---|---|---|
| 奥克莫吸注射器 | `pink_alt_injector` | 不带麻醉品标签（`MEDICAL` + `InitNarcoticRelief`）；有 `CHEMICAL_PRODUCT_TAG` 与真实纯度；检测真实纯度/欣快度/毒性 | 三项全满足才为有效治疗品：真实纯度 ≥45%（`cut_product` 及以上）且实际欣快度=0 且实际毒性=0 → 成瘾 −1；不合格不产生治疗效果；同次来访同 ID 最多一次 |
| 赛纳普斯注射器 | `black_injector` | 不带麻醉品标签（`MEDICAL` + `LUXURY_ITEM`）；无纯度及成分数据、不可自行制作 | 特殊允许购买；不需检测；−10 保留 |

**化学成品检测机制（D-57）**：
- 伦警官能检测指定化学成品的**真实纯度**（`ChemicalProductHelper.GetPurity(item)` → `CHEMICAL_PRODUCT_PURITY_TAG`，0–100；真实条件在 `ItemFeature.realCondition`）；他**不相信玩家修改过的显示等级/标签**（`GetCurrentChemicalConditionId` 读显示条件，可被标签器改；原版 `ChemicalFeedbackHelper.GetPurityGradeDifference` 正比较显示与真实等级）；真实纯度不达购买要求时**拒绝购买**。
- 检测纯度**不代表**他能检测具体化学成分：无法识别成品混入了什么其他成分；合格纯度的药品仍可能具有很高实际欣快度或实际毒性。
- **固定检测范围**仅 `dream_dust`、`fanta_pill`、`pink_alt_injector`；不得扩大到其他物品，不得把纯度检测写成成分识别。
- 常规池两针剂（`pink_injector` / `pure_white_injector`）与赛纳普斯（`black_injector`）不检测纯度/欣快度/毒性。

**化学制剂成型机原液与配方规则（D-57）**：
- 配方只决定成品物品 ID；成品是否具有实际药效只由**原液中的实际成分**决定；选择配方不会凭空生成配方所需有效成分（`ChemFinisherRecipe.CanOutput` 只查液量与干燥，不查活性成分）；同一成品 ID 可因原液不同而有完全不同的真实纯度、欣快度和毒性；程序不能仅凭成品 ID 判断药效。
- **示例 1**：100% `liquid_nomore` → 输出 `dream_dust`：原液无 `liquid_dream_cap_extract` → 真实纯度 0、品级淀粉级、欣快度 0；改标签伪装高品级仍被伦识破拒收。
- **示例 2**：45% `liquid_dream_cap_extract` + 55% `liquid_nightmare_extract` → 输出 `dream_dust`：纯度 45%（掺兑级）→ 通过纯度检测、愿买；他无法识别 55% 梦魇菇萃取液，成品可能高毒致死。（必须保留此例，体现“能测纯度、不能测成分”。）

**欣快度 → 成瘾度增加与低药效反馈（D-58）**：
- 同时具有**欣快感与毒性**（不是“成瘾性”）的液体：`liquid_fanta`（芬太：欣快 10.0 / 毒性 2.0）、`liquid_nightmare_extract`（梦魇菇萃取液：欣快 0.25 / 毒性 4.0）、`liquid_nightmare_cap_mush`（梦魇菇糊：欣快 0.1 / 毒性 0.6）。
- `dream_dust` / `fanta_pill` 按成品**实际欣快度**判断（不按物品 ID）：**≥1000** 才是有效成瘾度增加物品；**<1000** 不增加成瘾度；**750–999** 属微弱区间，不增加成瘾度但记录独立待反馈状态 `lowPotencyFeedbackPending=true`，下一次伦来访用专门台词反馈上次药效太弱后清理（示例台词非最终逐字稿；不得靠当前成瘾度反推；不增加连续低药效惩罚或其他数值）。
- 购买环节只要成交至少 1 种有效成瘾品，本环节最多 **+1**，不按成交数量、物品种类或不同 ID 累加。`pink_injector` / `pure_white_injector` 无成分数据、不检测，按常规池麻醉品计有效成瘾品（T-16 确认）；对照旧规则，烟、酒不是成瘾品。
- 技术读取：`ChemicalFeedbackHelper.GetEuphoriaLevel(item)`：0=<750、1=750–999、2=1000–1599、3=1600–2199、4=≥2200 → ≥1000 ⇔ 等级≥2；微弱 ⇔ 等级=1；**等级 0 不等于“实际为 0”**（T-15）。

**毒性 → 死亡判定（D-59）**：
- 实际毒性 **≥750** → 触发死亡结局；**<750** → 暂不触发死亡结局。这是 MOD 自定义门槛，**不得改回原版 1000 致命门槛**（`IsLethal`），也不新增 750 以下中毒 / 身体不适 / 其他结局（留待后续版本）。
- 欣快度与毒性是两个独立维度：欣快度决定成瘾度增加，毒性决定是否触发死亡；同一成品可同时达到两门槛。
- 技术读取：`ChemicalFeedbackHelper.IsToxic(item)` 恰为总量 ≥750；`GetLethalDose` 仅 floor(总量/1000)；精确毒性=0 的读取待 T-15。
- 事件本体制作阶段沿用 Q-10 留空安排（本次未收到变更，T-16 待确认）。

**移除掺药水购买（D-57）**：
- 掺药水完全移出购买池。`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不购买、不做任何药效检测（无论容器中实际含多少欣快/毒性成分）。
- 旧“检出芬太/梦帽菇且欣快感微弱以上才收 / 我要的不是这种水”规则全部删除。`bottled_water_premium`（瓶装泉水）不在名单，待确认（T-16）。

**其余已确认规则不变**：购买 / 上缴 / 越权三源独立 +1、合计最多 +3；任一来源有效增加则本次所有成瘾减少均不生效、不抵消、不结转；成瘾减少按物品 ID 每次来访去重；每日越界 tick 持久化去重（D-51–D-54、§3.2–§3.5）。

**代码现状（静态检查，未实机验证）**：`LunRules.cs` 只按来源记录正向增加、只做治疗药 ID 查表，没有实现购买物品分类/纯度/欣快度/毒性/低药效反馈逻辑，也无虚构「止痛药」ID；这些属 M4 购买流程。**现有治疗常量 `item_*` 与真实 identifier 不一致**（§8 #5）。本次 2026-12-25 仅同步文档，**未修改任何 `.cs`**。

### 3.2 伦警官线：成瘾增加（2026-12-24 创作者确认）

- **购买环节**：只有实际成交的有效成瘾品才触发：`dream_dust`/`fanta_pill` 按成品实际欣快度 ≥1000 判定（750–999 不增加但记录低药效反馈；<1000 不计）；`pink_injector`/`pure_white_injector` 按常规池（T-16 确认）；烟、酒不是成瘾品；「止痛药」只是剧情暗语、不是物品 ID。无论成交多少种、多少件、多少种不同有效成瘾品 ID，整个购买环节合计最多 **+1**；绝不按不同物品 ID 分别累加（D-57、D-58、§3.1）。
- **上缴环节（交违禁品）**：无论上缴多少种、多少件、多少种不同物品 ID 的成瘾品，整个上缴环节合计最多 **+1**；**绝不按不同物品 ID 分别累加**。
- **越权支付成瘾品**：越级 >0（本职越级 0 不收、不 +1）且当面收下合格成瘾品时，整笔最多 **+1**。
- **三个来源独立计算**：购买 +1、上缴 +1、越权 +1，同一次来访合计最多 **+3**；购买与上缴是两个独立 +1 上限，两环节同时触发合计最多 +2，不合并成一个上限。
- **增加优先于减少（适用于全部三源）**：
  - 同一次来访中，购买、上缴、越权**任意一个来源**产生有效成瘾增加成交，本次**所有**成瘾减少物品均不生效；
  - 不参与结算、不与成瘾增加值相抵消、不结转到下一次来访；即使减少先记录、增加后记录，结果相同；
  - 只有三个来源都没有产生有效成瘾增加时，才结算成瘾减少；
  - 下一次来访重新判断，并清空本次临时状态（`visit`、两个 pending 记录、去重记录等）；
  - **叙事依据（创作者确认）**：玩家一边给伦警官解毒药、一边又给他毒品并要求他越权办事，等于一边帮助他戒断、一边利用他的依赖；两种行为不能同时获得收益。
- 越权成瘾品本身按“有效正向增加成交”处理（2026-12-24 创作者已确认其触发增加优先）。

### 3.3 伦警官线：成瘾减少（2026-12-24 初版；2026-12-25 更新）

- **赛纳普斯**（`black_injector`）：特殊允许购买、不检测、成瘾减少 **−10**。
- **奥克莫吸**（仅可交易注射器 `pink_alt_injector`）：成瘾减少 **−1**（原方案 −2 已撤回，见 §9），**且必须同时满足三项**：真实纯度 ≥45%（掺兑级及以上）、实际欣快度 =0、实际毒性 =0；任一不满足**不产生治疗效果**（D-60）。
- **按物品 ID 去重**：同一次来访中，**同一个减少物品 ID 最多计算一次**；同一 ID 即使多次成交也只产生一次减少效果；不同有效物品 ID 可以分别计算（例：赛纳普斯 −10 与合规奥克莫吸注射器 −1 同场，合计 −11）。
- **不跨来访**：去重记录只属于当前来访，来访结束清空；下一次来访同一物品 ID 可重新计一次。
- **结算时点**：所有成瘾加减效果在**来访结束（周五对话结束）**统一结算；最终成瘾度夹在 0–12，并遵守既有白线 / 灰线转换规则（灰线归 0 → 下次周五回白线并补「戒瘾感谢」，回白后不再转灰）。
- 未达门槛、三条件不全或 `liquid_nomore` 等无效物品不产生减少，也**不占用去重名额**（待 T-16 确认不合格奥克莫吸是否仍收购）。

### 3.4 奥克莫吸物品识别、纯度与治疗三条件

- `liquid_nomore` 是**瓶内液体 / 活性成分 ID**，不能独立售卖，**不是独立可交易物品 ID**，不产生成瘾减少、也不写入去重列表。
- `pink_alt_injector` 是实际可售卖的**奥克莫吸注射器**（由化学制剂成型机用瓶中液体制成，原版目录由 `MedsItemDirectory.Injector` 生成）；它不带麻醉品标签，是特殊允许购买物品。
- **有效治疗品三条件（D-60，创作者 2026-12-25 确认）**：① 真实纯度 ≥45%（`cut_product` 掺兑级及以上）；② 实际欣快度 = 0；③ 实际毒性 = 0。三项全满足才 −1；任一不满足无治疗效果。同一次来访中符合条件者无论成交多少件只计一次 −1（按物品 ID 去重，不跨来访）。
- 技术核实（反编译 `Assembly-CSharp.dll`，记录于规格 §4.1、T-13–T-15）：
  - 真实纯度存于 `GameItem` 标签 `CHEMICAL_PRODUCT_PURITY_TAG`（double，0–100），公开读取 `ChemicalProductHelper.GetPurity(GameItem)`，缺失标签返回 0；真实品级可用真实条件 `ItemFeature.realCondition` + `GetGradeNumber`（`cut_product`=2，≥45）。**不要用 `GetCurrentChemicalConditionId` 判真实品级**（读显示条件、可被改标签）。
  - 预置 `pink_alt_injector` 默认通过 `SetNomoreInjectorPurity(45,60)` / `InitChemicalProduct("nomore")` 生成（纯度 45–60）；但成型机产物成分由原液决定，实际欣快度/毒性可能非 0。
  - **待 T-15**：游戏公开 API 的 `GetEuphoriaLevel(item)==0` 仅表示欣快度总量<750，`IsToxic(item)==false` 仅表示毒性总量<750，**不能证明“实际为 0”**；精确 0 的读取方式（是否有精确取值方法或需按 `Liquid.Liquids` 逐项累加）需小D确认，确认前不得把等级 0 / IsToxic false 当作 0。
  - 当前 `LunRules.cs` 常量仍写 `item_pink_alt_injector`（旧写法），真实 identifier 为 `pink_alt_injector`；且规则层仅实现“纯度≥45 时 −1”的离线模型，尚未纳入实际欣快度/毒性=0 与真实 ID 修正（M4 前必须处理，§8 #5）。

### 3.5 每日越界 tick（2026-12-24 创作者确认）

- 同一个游戏日最多执行一次每日越界 tick，**不能只依赖调用方保证只调用一次**。
- 持久化记录“已执行每日越界处理的最高游戏日”，字段为 `lastExposureTickDay`（int，默认 0 = 尚未处理）。
- 仅当 `day > lastExposureTickDay` 且 `day >= 1` 时执行当日处理，并**无条件写回 `lastExposureTickDay = day`**（白线、`phase=pre`、冻结日、已达 30 均视为当日已处理；不涨也要推进水位）。
- 同一游戏日重复调用、日期回拨不再执行；跨多日只按传入当天执行一次，不补算中间日；旧档缺字段默认 0。
- 每日增长只在灰线、`phase=post`、`day > frozenUntilDay`、`dailyExposureRate > 0` 时加当天 `dailyExposureRate`。周五时序：周五当天先每日 tick 更新 V，对话结束再用更新后的 V 判 `E = V + 5 × dailyExposureRate`。

### 3.6 伦警官线既有已确认规则（v14，摘要）

> 以下均为此前已写入 `decisions.md` / 规格的创作者确认内容，非 2026-12-24 新提出；完整清单与细节见对应文档。

- **分线**：初始好感 0；D12 / D16 / D23 三次前期机会，只要完成交易（含给普通药；按铃遣散不算）各 +10 好感；三次都给普通药 / 拒绝则永为白线；任一给成瘾药则灰线；白 / 灰只看 D23 后成瘾是否 ≥1（D-01、D-02、Q-01）。
- **周五到访**：D16 复职后第一个周五 D19 起每周五一次；每次三段：开场（戒瘾感谢 → 报级/解释晋升 → 盘查预警）→ 购买 → 近况三选一（需要帮助 / 交违禁品 / 没事）；每次 1 次服务 + 1 次交违禁品；用掉一项后只给剩余项；每周购买 + 交违禁品好感合计上限 +20；晋升各 +20 不受周上限（D-06–D-13）。
- **购买（2026-12-25 修订）**：预算 = 随机(10–50) + 2×天数 + 25×警衔；预算内清单上的都收；白线食物 + 烟；灰线食物、烟、酒 + 常规「止痛药」池 4 件（`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`）+ 特殊 2 件（`pink_alt_injector`、`black_injector`）；化学成品检测固定范围 `dream_dust`/`fanta_pill`/`pink_alt_injector`；**所有掺药水/储水容器一律拒收、不检测**；烟、酒不增加成瘾度、不是成瘾品；购买 +10 好感（D-14–D-18、D-56–D-60、Q-13–Q-16、§3.1）。
- **服务与越权**：服务按到店时警衔 + 成瘾档生成，好感不足置灰；2 级盘查替换 −10/+1；3 级物资自取（收缴）−20/+2；4 级证据消除 −30/+3；5 级物资自取（治安部）−40/+4；灰线越权按档可越 1/2/3 级，按目标等级扣好感、越界目标等级基础 +1、每超一级当面付价值 `50 × 越级等级` 的带成瘾品标签物品并整笔 +1 成瘾；越级 0 不收 / 不 +1（D-28–D-33、D-29、Q-07）。
- **越界与清查**：越界 0–30；`addictionTier`：白线或 0 → 0；灰线 1–4→1、5–8→2、9–12→3；`dailyExposureRate` 由档查表 0→0、1→1、2→1.5、3→2；周五对话结束取结算后 `V`，`V ≥ 30` 或 `E = V + 5 × dailyExposureRate ≥ 30` 触发（含等号）；触发后 V=0、每日 tick 冻结到周三清查结束（周四恢复）；周日纸条 → 下周三督察（D-24–D-27、D-54）。
- **交违禁品**：每次周五 1 次，点一次收走所有带违禁品或赃物标签物品，+10 好感，纯上缴不给钱；灰线留下 `dream_dust`（一小瓶“梦尘”）与 `fanta_pill`（芬太片）自用；累计 500（晋升③，白线全部、灰线不含留用两样）对话结束结算（D-34–D-36、Q-08）。
- **晋升与警衔**：警衔 = `min(5, 1..6 中 done 数量)`；v0.1 只有六个晋升机会（①–⑥），⑦ 屠夫巡逻不加入、不计数、不计错过；晋升事件不排周五、错过不补、最多允许错过 2 个；报级规则见 D-37–D-40、Q-02/Q-03/Q-04。
- **例行评查**：v0.1 只做方案 1 一次；白线报 3 级后的周六做例行评查，一题三选一，最多 ±1 好感，不断线、不碰越界，灰线没有评查（D-41–D-43、Q-06）。
- **毒性死亡判定**：实际毒性 **≥750** → 触发死亡结局；<750 暂不触发（D-59、Q-16；不改回原版 1000，不新增 750 以下中毒/不适状态）；事件本体制作阶段沿用 Q-10 暂留空。
- **屠夫线**：设计定稿（D-44–D-50），但尚未进入代码开发；不在当前 M1 范围内。

### 3.7 已批准的 M1 技术约定（不是剧情规则）

- 存档命名：`ModHelper.SetModData("plot_expansion_lun", "lun_state_v1", json)`（完整键为 `plot_expansion_lun:lun_state_v1`，存于当前局 `PlayerStore.modData`）。
- 状态字段严格按规格 §5.1；M1-A rev2 已新增 `lastExposureTickDay`、`pendingAddictionReduction`、`visit.reductionItemIds`。
- 保存策略（需在 M1-C 验证）：F9 显式保存 + 日切安全点保存（`OnHandlingNightlyServicesLate`）；`OnDisable` 不自动写档。**前置条件**：必须实机验证 `OnHandlingNightlyServicesLate` 的触发时机与安全性；若不能可靠验证，先只实现 F9 手动保存，不贸然启用自动保存。
- F9 强制重置必须二次确认，并记录重置前存储原文与操作日志。
- 读档失败（坏档）必须锁定：保留原文、禁止修改与保存、F9 明确显示；只有二次确认强制重置才覆盖。
- 新游戏 / 换档必须隔离会话，使用会话令牌（代次 + `runID` + `PlayerStore` 引用校验）防止旧回调写入新档。

### 3.8 仍待创作者补充 / 确认的细节

- 规格 §6.1 的 **R-01–R-07**（不阻断 M0–M8，对应验收前需确认）：内部清查漂亮/勉强/翻车三档好感数值；例行评查一题版本；L3/L5 物品池与周一刷入时点；服务/纸条/夜报等文案；第八周 D55–D57 折算；D23 物品集合；未取物资叠加规则。
- ⑨ **2026-12-25 新增待确认（规格 T-16）**：梦尘/芬太片购买的真实纯度门槛具体数值（示例 45% 通过、0% 拒绝）；`bottled_water_premium` 是否也排除；`pink_alt_injector` 不合格时是否仍收购/是否计成瘾增加/是否按实际毒性触发死亡；`pink_injector`/`pure_white_injector` 是否固定计购买 +1；同场有效成瘾品+低药效品时低药效反馈是否仍记录；死亡事件本体实现阶段。
- ⑦ 屠夫巡逻日（O-01）与误事致死事件本体（O-05）暂不制作，留待后续。
- `docs/decisions/decisions.md` 的 O-01–O-08 列表与规格 Q-01–Q-12 存在重叠 / 过时（见附录 B），在创作者确认统一清理前，不得把 O 列表当作新的未决问题，也不得自行删除旧记录。

---

## 4. 当前开发阶段

| 阶段 / 批次 | 范围与目标 | 状态（截至 2026-12-25；代码基线未变） | 证据 |
|---|---|---|---|
| **M0 工程骨架** | 可编译可加载 MOD；manifest；日志；F9 最小面板（3 按钮）；`mod-scan`；部署验证 | **已完成并通过游戏实机验证** | 提交 `fc99068`、`d83dcce` 等；`tests/test-log.md` M0-01–M0-08；截图 `tests/screenshots/` |
| **M1-A 初版** | 数据模型 `LunState.cs`、纯规则 `LunRules.cs`、离线测试 | 已完成初版并在审查后修正；**因成瘾 / tick 规则修订，已被 rev2 取代**（保留为历史证据） | `ae48df8`、`b41e492`；`tests/reports/m1-a/`（旧规则历史） |
| **M1-A rev2** | 按修订规则实现：每日 tick 持久化去重；成瘾减少按物品 ID 去重与奥克莫吸 45% 纯度；三源增加优先结算；扩离线测试 | **已实施并提交；编译 0 警告 0 错误；离线测试 PASS 401 / FAIL 0；待 ChatGPT 代码审查与创作者验收；未实机验证** | `0b6ad2c`；`tests/reports/m1-a-rev2/report.md` 与原始输出 |
| **M1-B 存档系统** | JSON 编解码与校验；坏档保护；会话防串档骨架（`LunStateCodec.cs`、`SaveSessionGuard.cs`、`LunStateService.cs` 等） | **未开始**（当前下一步开发工作；须在 M1-A rev2 验收后进行） | 计划见 `docs/plans/m1-implementation-plan.md` |
| **M1-C 调试面板与实机验收** | F9 扩展面板（查看/修改/保存读取/坏档与测试）；部署；`mod-scan`；独立测试存档实机验证；`tests/test-log.md`；M1 整体验收 | **未开始** | 计划见 `docs/plans/m1-implementation-plan.md` |
| **M2 及后续里程碑** | 伦警官线顾客外壳、对话、日程、周五流程等剧情实现；屠夫线、通缉犯扩展、混乱值、第二章 | **未开始；禁止提前开发** | 规格 §9；`docs/project-plan.md` |

**当前真实可运行状态**：游戏内实际部署的仍是 **M0 版 DLL**（7,680 字节，`81e6524e…793260c46`），只提供日志和 3 个只读 / 日志按钮，**没有存档读写、没有规则接入、没有顾客或剧情**。M1-A rev2 的 `Core/` 代码只存在于仓库并通过离线测试，尚未接入 `Main.cs` / `DebugPanel.cs`，也尚未部署。2026-12-25 的购买/检测规则仅为设计文档同步，未写入任何代码。

---

## 5. 最新有效代码基线

### 5.1 当前代码基线

| 项 | 内容 |
|---|---|
| 最新代码提交 SHA | `0b6ad2cf4e0596c4e938b0c66e99f63c6cff67a9`（短 SHA `0b6ad2c`） |
| Commit 日期 | 2026-12-24 |
| Commit 标题 | `feat(M1-A): implement addiction revisions and daily tick dedup` |
| 修改的主要文件 | `src/PlotExpansion/Core/LunState.cs`（216 行）、`src/PlotExpansion/Core/LunRules.cs`（635 行）、`tests/PlotExpansion.Tests/Program.cs`（1067 行）；新增 `tests/reports/m1-a-rev2/` 四份报告；更新 `CHANGELOG.md`、`README.md`（入口标签）、两份 M1 计划文档、旧 M1-A 报告后注 |
| 构建结果（助手自测） | MOD 工程与测试工程均 0 警告 0 错误；产物 `PlotExpansion.dll` 23,040 字节，SHA256 `5f690115a931380907d017954139b127bc8f84780a8686e1d173b648df8a8144`；**未部署** |
| 离线测试（助手自测） | PASS 401 / FAIL 0，退出码 0；原始输出 430 行，见 `tests/reports/m1-a-rev2/test-output.txt` |
| **ChatGPT 是否已审查** | **无记录**（截至本文档创建，尚未见到 ChatGPT 对 `0b6ad2c` 的审查结论；此前 ChatGPT 审查的是 M1-A 初版 `ae48df8`） |
| 审查结论 | **待审查** |
| 是否经过游戏实机验证 | **否**（M1-A rev2 未部署、未启动游戏、未接触存档） |

> 2026-12-25 仅同步设计文档（购买机制与药物检测规则），未改 `.cs`、未编译、未跑测试、未部署、未启动游戏；代码基线仍为 `0b6ad2c`。最新文档提交见 §11。

### 5.2 状态口径（必须逐项区分）

截至 2026-12-24，`0b6ad2c` 的状态：

| 状态层级 | 是否成立 | 说明 |
|---|---|---|
| 1. 助手声称完成 | 是 | 已提交 M1-A rev2 代码与测试报告 |
| 2. 助手提交了测试报告 | 是 | `tests/reports/m1-a-rev2/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt` |
| 3. ChatGPT 实际检查了代码 | **否 / 无记录** | 尚未见到对 `0b6ad2c` 的独立代码检查 |
| 4. ChatGPT 审查通过 | **否** | 待审查 |
| 5. 创作者验收通过 | **否** | 待验收 |
| 6. 游戏实机验证通过 | **否** | 未部署、未进游戏验证 |

### 5.3 此前重要基线（历史）

| Commit | 日期 | 标题 | 说明与状态 |
|---|---|---|---|
| `fc99068` | 2026-12-23 | `feat: M0 工程骨架（可加载、F8 日志、F9 面板、mod-scan 通过）` | M0 工程骨架；游戏内验证 M0-01–M0-06 通过 |
| `9338c7a` | 2026-12-23 | `Archive v0.1 implementation spec and remove machine-specific paths` | 归档规格、移除本机路径 |
| `d83dcce` | 2026-12-23 | `Record M0 rebuild deployment and deterministic build verification` | M0 重部署与确定性构建验证（M0-07/08） |
| `fceace7` | 2026-12-23 | `Update spec status: M0 complete, M1 not yet started` | M0 文档收尾 |
| `12323e5` | 2026-12-23 | `docs: add M1 implementation plan (pending confirmation)` | M1 计划归档（随后 2026-12-24 确认） |
| `ae48df8` | 2026-12-24 | `feat(M1-A): add LunState model, pure rules, and offline tests` | M1-A 初版；ChatGPT 已检查并提出 3 条复核意见（tick 去重、减量语义、报告行数） |
| `b41e492` | 2026-12-24 | `fix(M1-A): clarify tick and reduction contracts, update report counts` | 处理初版复核意见（注释 + 测试 + 报告行数）；随后规则被创作者修订取代 |
| `9707584` / `cd6e221` / `cd64ac4` | 2026-12-24 | 成瘾与 tick 修订文档、奥克莫吸纯度核实、三源增加优先确认 | 仅文档；`cd64ac4` 中的最小代码改动方案获创作者批准，直接引出 `0b6ad2c` |
| `0b6ad2c` | 2026-12-24 | `feat(M1-A): implement addiction revisions and daily tick dedup` | 当前代码基线；待审查 / 验收 / 实机验证 |

---

## 6. 已完成事项

| 事项 | Commit / 证据 | 证据路径 | 验收状态 |
|---|---|---|---|
| 仓库初始化、归档伦警官线 v14 与屠夫线设计 | `7f0340f`、`069511c` | `docs/`、`README.md`、`CHANGELOG.md` | 文档已归档；非实机验收 |
| 伦警官线 v0.1 实现规格（审核通过，含 2026-12-24 修订） | 规格文档多轮提交（`9707584` 等） | `docs/specs/len-v0.1-implementation-spec.md` | 规格 / 规则修订经创作者确认；实现分批验收 |
| M1 实施计划（三批 A/B/C）及成瘾 / tick 修订方案 | `12323e5`、`9707584`、`cd6e221`、`cd64ac4` | `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-addiction-tick-revision-plan.md` | 计划已获创作者确认 / 批准 |
| **M0 工程骨架**（编译、加载、F8 日志、F9 三按钮、`mod-scan`、独立测试存档保护、确定性构建与部署） | `fc99068`、`d83dcce`、`9338c7a`、`fceace7` | `tests/test-log.md` M0-01–M0-08；`tests/screenshots/`；`src/PlotExpansion/` | **游戏内验证通过（1.0.1.5，测试存档已还原并哈希校验）**；当前部署仍为 M0 版 DLL |
| M1-A 初版（旧规则数据模型、规则、离线测试） | `ae48df8`、`b41e492` | `tests/reports/m1-a/` | 历史记录；初版经 ChatGPT 检查并提出复核意见；旧规则已被修订取代，不作为当前规则验收依据 |
| **M1-A rev2**（tick 去重、成瘾减少纯度 / ID 去重、三源增加优先、401 条离线断言） | `0b6ad2c` | `tests/reports/m1-a-rev2/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt` | 助手自测：编译 0 警告 0 错误、PASS 401 / FAIL 0；**待 ChatGPT 代码审查与创作者验收；未实机验证** |

---

## 7. 当前未完成事项

### 7.1 正在等待的事项（阻塞下一步）

- **M1-A rev2 代码审查（ChatGPT）**：对 `0b6ad2c` 的 `LunState.cs`、`LunRules.cs`、`Program.cs` 与报告进行独立审查；关注 tick 去重、纯度门槛、按 ID 去重、三源增加优先、临时记录清理与边界。当前无审查结论。
- **M1-A rev2 创作者验收**：创作者审阅实现与测试结果后决定是否验收；验收前不进入 M1-B。

### 7.2 尚未开始的任务

- **M1-B（存档系统）**：未开始。计划包含：
  - `src/PlotExpansion/Core/LunStateCodec.cs`：JSON 序列化 / 反序列化与严格校验（含 M1-A rev2 新增字段：`lastExposureTickDay >= 0`、`pendingAddictionReduction >= 0`、`visit.reductionItemIds` 非 null 且元素非空；以及 2026-12-25 §5.1 新增 `lowPotencyFeedbackPending`（bool 默认 false）；缺失字段取默认不视坏档；非法 JSON / 超范围 / 非法枚举 / 未知 schema 返回失败且不修改输入）；
  - `src/PlotExpansion/Core/SaveSessionGuard.cs`：会话令牌与代次 / `runID` / store 引用校验；
  - `src/PlotExpansion/LunStateService.cs`：游戏侧读写档、坏档锁定、会话绑定、`ModHelper` 调用；
  - 接线 `Main.cs` 生命周期钩子（`OnGameLoadedNormal`、`OnNewGameStarted` 等）；工程引用游戏目录 `Newtonsoft.Json.dll`（`Private=false`，不打包）；
  - 坏档保护：读失败保留原文、禁止修改与保存、F9 显示“坏档锁定”（F9 面板扩展属 M1-C）；
  - 在线/离线测试：JSON 往返、缺字段默认、坏数据、会话令牌失效等；报告拟存 `tests/reports/m1-b/`。
- **M1-C（调试面板与游戏内验证）**：未开始。计划包含 F9 面板改为 M1 版（状态 / 修改 / 存档 / 测试四类功能）、强制重置二次确认并记录重置前原文与操作日志、部署、`mod-scan`、独立测试存档实机验收、更新 `tests/test-log.md`、M1 整体验收。
- **M2 及后续**：未开始，禁止提前开发；不做顾客、对话、日程、伦警官剧情，直到 M1 完成并获批准。

### 7.3 等待创作者确认 / 补充

- 规格 R-01–R-07 细节（见 §3.8）；以及 2026-12-25 新增 T-16 待确认项（纯度门槛、瓶装泉水、奥克莫吸不合格处理、两针剂成瘾增加、低药效反馈组合、死亡事件本体阶段）。
- 附录 B 列出的文档冲突如何统一（README / 规格进度行 / M1 计划旧尾注 / `decisions.md` O 列表与版本号）。
- M1-C 前需确认或实测 `OnHandlingNightlyServicesLate` 的时机与安全性；若不可靠，按约定只保留 F9 手动保存，不启用自动保存。

### 7.4 尚未经过游戏实机验证的事项

- M1-A rev2 的全部规则改动目前只有离线单测，**未在游戏内验证**：日切钩子调用时 `dayCounter` 与 tick 水位实际行为、新游戏 / 读档后状态与 `runID` 生命周期、真实成交物品的 `ChemicalProductHelper.GetPurity(item)` 返回值、F9 面板保存 / 读取 / 坏档锁定 / 强制重置。
- **2026-12-25 新规则全部未进入代码、未编译、未测试、未实机验证**：常规止痛药池/特殊购买判定、化学成品检测（真实纯度/不信标签/不可识别成分）、成型机示例、欣快度 ≥1000 与低药效反馈、毒性 ≥750 死亡判定、移除掺药水、`lowPotencyFeedbackPending` 字段、真实物品 identifier 修正均属 M4 及后续；当前规则层只有旧的治疗药查表与三源成瘾计数。
- `tests/test-log.md` 中 T-02 起（事件拦截、存档写入、伦警官线全部 T-11–T-25、屠夫线 T-31–T-38、跨线 T-41–T-44）均仍为“未验证”。

---

## 8. 已知问题与技术风险

| # | 风险 / 问题 | 当前状态 | 下一步处理 |
|---|---|---|---|
| 1 | **存档隔离与防串档**：换档 / 读档后旧会话延迟回调可能写入新档（T-06） | 设计已定（会话令牌 = 代次 + `runID` + store 引用）；**代码未实现**（M1-B） | M1-B 实现 `SaveSessionGuard` / `LunStateService`；M1-C 在新游戏 / 换档 / 旧令牌场景实机验证；所有写操作前校验令牌 |
| 2 | **坏档保护**：读档失败若误覆盖会永久丢数据 | 规则已定（锁定、保留原文、禁止写、二次确认重置并记录原文）；**代码未实现**（M1-B/M1-C） | M1-B 实现解析校验失败即锁定且不改原文；M1-C 在测试副档写入坏 JSON 验证 F9 显示与保存拒绝；强制重置记日志 |
| 3 | **旧 / 新存档兼容**：新增字段缺省与版本升级 | `schema=1`；旧档缺 `lastExposureTickDay` / `pendingAddictionReduction` / `reductionItemIds` 应按默认 0 / 0 / 空列表；**尚未进入 JSON 编解码实现** | M1-B 编解码对三字段做默认值与严格校验（负数、null、空元素拒绝或按规则标坏档）；增加离线单测与旧档样本（M1-C 测试档验证） |
| 4 | **游戏生命周期钩子未实测**：`OnGameLoadedNormal`、`OnNewGameStarted`、`OnHandlingNightlyServicesLate` 的时机、触发次数、与主菜单 / 读档的先后关系 | 接口存在性已核对；**实机行为未验证**；`OnHandlingNightlyServicesLate` 是否可安全用于自动保存未确认 | M1-C 在测试档逐项打日志实测；**若不能可靠验证自动保存，先只保留 F9 手动保存，不启用自动保存**；`OnDisable` 不写档 |
| 5 | **物品 ID / 化学成品检测**：旧写法 `item_*` 与真实 identifier 不一致；纯度/欣快/毒性读取；显示标签可伪造 | 已核实：真实 identifier 为裸 ID（`pink_injector` 等）；真实纯度 `ChemicalProductHelper.GetPurity(item)`（`CHEMICAL_PRODUCT_PURITY_TAG`）可用；显示条件 `GetCurrentChemicalConditionId` 可被改，原版 `GetPurityGradeDifference` 比较显示/真实；`GetEuphoriaLevel` 只给等级（0=<750），`IsToxic` 是 ≥750、`IsLethal` 是 ≥1000（不可用于 MOD 死亡）；`ChemicalFeedbackHelper.IsNarcotic` 只是欣快≥750，不是标签检查；**现有 `LunRules.cs` 常量 `item_black_injector` / `item_pink_alt_injector` 与真实 ID 不一致；精确“欣快度=0/毒性=0”无公开 API**（T-14/T-15） | M4 前修正代码常量为实际裸 ID 并补测试；由小D确认精确欣快/毒性读取方式（T-15）；M4 用 `IsGameItemType("NARCOTIC")` 核对标签/类型；实机核对真实成交成品纯度/欣快/毒性 |
| 6 | **来访状态生命周期与清理**：`CommitPendingAddiction` 不主动清空 `Visit`，由调用方在来访结束时清空；若忘记清空，`purchaseAddiction / contrabandAddiction / overturnAddiction` 与 `reductionItemIds` 残留会导致下一次结算仍触发增加优先或沿用去重 | 规则与代码契约已明确；**尚无游戏调用方**（M2/M4 接入） | M2/M4 接入时：每次来访新建 `VisitSnapshot`，来访结束统一置空；仅实际成交才调用增减；越级 0 不得记录越权来源；并在测试中覆盖跨来访残留检查 |
| 7 | **测试环境 ≠ 真实游戏环境**：401 条离线断言是纯规则测试，不覆盖 JSON、钩子、实际物品实例、F9、存档恢复 | 仅离线通过；游戏内部署仍为 M0 版 DLL | M1-B 增加 codec / guard 单测；M1-C 使用独立测试存档实机验证并更新 `test-log.md`；不把离线通过写成实机通过 |
| 8 | **每日 tick 时序与水位**：需要确保日切调用时 `dayCounter` 已是新一天且为真实非零天数；测试了同日重复、跳日、回拨、冻结、白线、pre、已 30 | 规则已在 M1-A rev2 离线实现（401 条通过）；**日切调用路径未接入、未实测** | M1-C 实机观察同一游戏日多次回调、跨天、读档重入时水位与 exposure；M2 调度器接入时保证顺序（周五先 tick 后判定） |
| 9 | **文档状态不一致**（见附录 B）：README / 规格进度行 / M1 计划底部仍有旧描述；`decisions.md` O 列表与规格 Q 确认重叠；`decisions.md` 头部未列 D-55 | 已知；本次仅新增交接文档，未改其他文档 | 等创作者确认后统一做一次文档状态收尾提交；在此之前以 `0b6ad2c` 与 rev2 报告记录事实，并显式标记冲突，不擅自删旧决定 |
| 10 | **构建 / 环境约束**：游戏运行时无法覆盖已部署 DLL；依赖本机 `local.props` 的 `GameDir`；SDK 安装在用户目录 | M0 已验证 `-p:SkipModInstall=true` 可编译不部署、`-p:Deterministic=true` 可复现；`local.props` 已忽略 | M1-C 部署前确保游戏关闭；不要在游戏运行时强杀；不提交 `local.props`、DLL、`bin/`、`obj/`；离线测试不依赖游戏进程 |
| 11 | **Git / 推送**：仓库为公开；直连 github 可能超时；使用 SSH over 443 | 已配置 `ssh.github.com:443` 与专用 key；此前推送正常 | 继续普通 commit + push；不 force push、不提交凭据或本机路径；每次提交附实际 `.cs`、测试原始输出与报告 |
| 12 | **2026-12-25 购买/检测规则未进代码**：常规止痛药池/特殊物品、化学成品检测、成型机原液效果、欣快度≥1000 成瘾增加与低药效反馈、毒性≥750 死亡判定、移除掺药水 | 仅设计文档同步；`LunRules.cs` 只有旧规则（三源计数 + 治疗药查表）；无购买流程（M4） | M4 按规格 Q-14–Q-16、T-14–T-16 实现并补离线测试；T-16 未确认项先等创作者答复，不猜测 |
| 13 | **待确认项（T-16）**：梦尘/芬太片纯度门槛数值；`bottled_water_premium` 是否排除；不合格 `pink_alt_injector` 是否收购/计成瘾/致死；两针剂是否固定购买 +1；低药效反馈与有效成瘾品同场是否仍记录；死亡结局事件阶段 | 文档已显式标记为待确认，不擅自决定 | 等创作者 / 小D回复后更新规格、变量与代码；未确认前实现保持保守 |
| 14 | **文档历史与现行规则差异**：`docs/plans/m1-*.md`、`tests/reports/m1-a*` 为历史计划/报告，含旧 `item_*` 写法、旧水检测/死亡阈值/治疗条件；`story-flow.html` 为设计视觉稿（2026-12-25 摘要同步后仍有历史节点文字） | 历史文件保留不改写；现行规则以规格、variables、decisions、len.md、本文档为准 | 需执行时以现行规格 §5.1 / Q-14–Q-16 与 D-57–D-60 为准；不在历史报告中倒改记录 |

---

## 9. 重要设计决定记录

> 完整决定文本见 [`docs/decisions/decisions.md`](decisions/decisions.md) 与规格 §6.1 Q-01–Q-16。下表只列影响后续开发与交接的关键决定；每条保留旧方案撤回记录，防止重复讨论或错误恢复。

### 9.1 剧情 / 数值核心决定

| 编号 | 决定内容 | 日期 / 决定者 | 文档 / Commit | 是否进入代码 |
|---|---|---|---|---|
| D-01–D-05 | 白 / 灰分线只看成瘾；白→灰三次机会（D12/D16/D23）；灰线治到 0 回白并置感谢、不再转灰；v14 规则只作用于分线后周五到访；白线成瘾恒 0 | 2026-12-21 v14 定稿 / 创作者；Q-01 2026-12-23 | `decisions.md`、规格 §5.1、`len.md` | 规则函数部分实现（tier / 归 0 回白），事件/调度未实现 |
| D-06–D-13 | 周五固定三段：开场 → 购买 → 近况三选一；1 次服务 + 1 次交违禁品；每周好感 +20 上限；菜单按到店快照；成瘾对话结束结算 | v14 / 创作者 | `decisions.md`、规格 U-11–U-16、U-21 | 仅好感周上限、结算基础函数在 M1-A；流程/菜单未实现 |
| D-14–D-19 | 购买预算公式 `随机(10–50)+2×天数+25×警衔`；白 / 灰清单；酒不是成瘾品；盘查预警好感 ≥30 自动播 | v14 / 创作者；Q-09/Q-11 | `decisions.md`、规格 U-13/U-14 | 未实现（M2+） |
| D-20–D-23 | 成瘾 0–12 仅灰线涨；成瘾档与每日越界档位；赛纳普斯 −10 / 奥克莫吸 −1、归 0 回白；致死看实际成分 | v14 后经 2026-12-24 修订 / 创作者 | `decisions.md` D-20/D-22、D-51–D-55 | 成瘾档/rate/归白/减少函数已在 M1-A rev2；致死未实现 |
| D-24–D-27 | 越界来源与 `E = V + 5 × dailyExposureRate`；`V≥30` 或 `E≥30`（含等号）触发；清零并冻结到周三，周日纸条、周三督察 | v14 / 创作者 | `decisions.md`、规格 U-22、T-08 | 纯函数判定/越界操作/tick 已在 M1-A rev2；事件流未实现 |
| D-28–D-33 | 服务费用表（−10/+1 至 −40/+4）；越权按档越 1–3 级、按目标等级扣好感 / 加越界、越级 >0 付 `50×越级等级` 成瘾品整笔 +1；证据消除次日夜间生效 | v14 / 创作者；Q-07 2026-12-23 | `decisions.md`、规格 U-16–U-19 | 扣费/越级/越权价值纯函数已实现；实际服务流程未实现 |
| D-34–D-40 | 交违禁品 1 次收全部、+10、灰线留梦尘与芬太片；累计 500 晋升③；六个机会（⑦ 不加入）及排期、报级规则 | v14 / 创作者；Q-02/Q-03/Q-04/Q-08 | `decisions.md`、规格 Q-04、§7 | 警衔与机会完成纯函数已实现；交违禁品 / 排期未实现 |
| D-41–D-43 | 例行评查 v0.1 仅白线报 3 级后一次、一题、最多 ±1、灰线无评查；同周撞车顺序 | v14 / 创作者；Q-06 | `decisions.md`、规格 U-23 | 未实现（M10+） |
| D-44–D-50 | 屠夫线：D14 起每 7 天、7 委托、好感账本、举报赏金 450、三阶段日期、收账、断电口径 | 屠夫线定稿 / 创作者 | `docs/character/butcher.md`、`decisions.md` | 未实现（后续阶段；不在 M1） |

### 9.2 2026-12-24 成瘾与每日 tick 修订（创作者确认）

| 决定 | 内容 | 确认日期 / 决定者 | 文档 / Commit | 代码状态 |
|---|---|---|---|---|
| **D-51** | 成瘾增加：购买环节整环节最多 +1、上缴环节整环节最多 +1；两环节独立，两环节合计最多 +2；绝不按不同物品 ID 累加；越权 +1 另计，三源合计最多 +3 | 2026-12-24 / 创作者 | `9707584`（规格 / 决定）；`cd64ac4` 再确认三源优先 | 已在 M1-A rev2 实现（`TryAccrueAddiction` 三源标记） |
| **D-52** | 成瘾减少：赛纳普斯 −10、奥克莫吸 −1；同一来访同一物品 ID 只计一次，不同 ID 分别计；去重记录只属当前来访，不跨来访 | 2026-12-24 / 创作者 | `9707584`、`cd6e221`、`cd64ac4` | 已在 M1-A rev2 实现（`TryAddAddictionReduction` + `ReductionItemIds`） |
| **D-53** | 增加优先于减少：适用于购买 / 上缴 / 越权全部三源；任一来源产生有效增加，本次所有成瘾减少均不生效、不抵消、不结转；三源都无增加才结算减少；下一次来访重新判断并清空临时记录。叙事依据：一边给解毒药一边给毒品要求越权 = 一边助戒断一边利用依赖，不能同时获益 | 2026-12-24 / 创作者（`cd64ac4` 再确认适用于全部三源） | `cd64ac4`、`decisions.md`、规格 Q-12 / U-21 | 已在 M1-A rev2 实现（`CommitPendingAddiction`） |
| **D-54** | 每日越界 tick 持久化去重：`lastExposureTickDay`（int 默认 0）；`day > lastExposureTickDay` 才执行并无条件写回当日；白线 / pre / 冻结日 / 已达 30 也推进水位；同日重复、回拨不执行；跨多日只执行一次不补算；`day < 1` 无效 | 2026-12-24 / 创作者 | `9707584`、`cd64ac4` | 已在 M1-A rev2 实现（`LunState.LastExposureTickDay` + `ApplyDailyExposureTick`） |
| **D-55** | 奥克莫吸只认可交易注射器 `pink_alt_injector` 且实际纯度 ≥45%（掺兑级 `cut_product` 及以上）才 −1；`liquid_nomore` 是瓶内液体成分、不是独立物品 ID；同次来访合规注射器多支只 −1 一次；未达门槛不占去重名额 | 2026-12-24 / 创作者 | `cd6e221`（核实）、`decisions.md` D-55 | 已在 M1-A rev2 按 purity 参数实现；游戏侧真实物品接入未做（M4） |
| **D-57** | 购买机制与化学成品检测：常规「止痛药」池 4 件（`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`）；特殊 `pink_alt_injector`、`black_injector`；检测固定范围 `dream_dust`/`fanta_pill`/`pink_alt_injector`，只测真实纯度、不信改标签、不识别成分；成型机配方只定 ID、药效由原液成分决定；移除掺药水 7 容器 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-57、规格 Q-14 | 未进入代码（M4） |
| **D-58** | 欣快度成瘾与低药效反馈：梦尘/芬太片按实际欣快度，≥1000 有效、<1000 不增加、750–999 记录 `lowPotencyFeedbackPending` 下次来访反馈并清理；购买环节最多 +1 不按数量/ID 累加；三源独立与增加优先不变 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-58、规格 Q-15 | 未进入代码（M4）；`LunState` 尚无 `lowPotencyFeedbackPending`（M1-B 编解码计划纳入） |
| **D-59** | 毒性死亡阈值：实际毒性 ≥750 触发死亡结局、<750 暂不触发；不得改回原版 1000；不新增 750 以下中毒/不适状态；欣快度与毒性独立；事件本体沿用 Q-10 暂留空（待确认） | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-59、规格 Q-16 | 未进入代码（M11/M4；`IsToxic` 恰为 ≥750） |
| **D-60** | 奥克莫吸治疗三条件：真实纯度≥45% 且实际欣快度=0 且实际毒性=0 才 −1；否则无治疗效果；同次来访同 ID 最多一次；`black_injector` 特殊允许购买、不检测、−10 保留 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-60、规格 Q-14 | 部分：现有规则层只判 purity≥45 的离线模型；三项条件与真实 ID 待 M4 修正 |
| **D-56** | 购买物品分类与成瘾度判定：烟（白/灰线清单）为普通日用品、酒（仅灰线清单）为人物状态 / 剧情表现，均不增加成瘾度、不得归类为成瘾品；「止痛药」是剧情暗语、不是独立游戏物品 ID，程序不得创建或检查虚构 ID，按实际成交物品真实 ID / 标签 / 已确认规则判断；只有实际成交且符合成瘾品判定规则的物品触发购买环节 +1，整环节最多 +1、不按数量或不同 ID 累加；其余三源 / 增加优先规则不变 | 2026-12-24 / 创作者 | 本次文档提交、`decisions.md` D-56、规格 Q-13、§3.1 | 未进入代码（实际成交过滤属 M4 购买流程）；现有规则层无冲突（静态检查） |
| 技术约定 | 存储键 `plot_expansion_lun` / `lun_state_v1`；保存 = F9 显式 + 日切安全点（若验证不可靠则仅 F9 手动）；坏档锁定不覆盖；F9 强制重置二次确认并记录原文与日志；会话令牌防串档 | 2026-12-23 计划确认 / 2026-12-24 批次要求 / 创作者 | `docs/plans/m1-implementation-plan.md`、`cd64ac4` | 未实现（M1-B / M1-C） |

### 9.3 已撤回 / 被修订的旧方案（保留防重复讨论）

| 旧方案 / 旧口径 | 现状态 | 依据 |
|---|---|---|
| 奥克莫吸成瘾减少 −2 | **已撤回**，改为 **−1** | D-22 / D-52 / D-55，2026-12-24 |
| 成瘾减少可随每次成交重复累计（同一治疗品多次成交可累计） | **已撤回**，改为同一来访同一物品 ID 最多计一次 | D-52；旧测试报告 `tests/reports/m1-a/` 仅作历史 |
| 把 `liquid_nomore` 当作可交易 / 独立减量物品 ID | **已撤回**，仅 `pink_alt_injector` 有效且纯度 ≥45% | D-55、`cd6e221` |
| 把烟、酒列为成瘾品，或按烟、酒成交触发成瘾增加 | **已撤回**：烟为普通日用品、酒为剧情表现，均不增加成瘾度、不是成瘾品 | D-56、Q-13、§3.1 |
| 把「止痛药」当作独立游戏物品 / 检查虚构的「止痛药」物品 ID | **已撤回**：「止痛药」只是剧情暗语，实际指成瘾品，按真实物品 ID / 标签 / 已确认规则判断 | D-56、Q-13、§3.1 |
| 每日越界 tick 只靠调用方保证每天一次（函数不记录当日是否已执行） | **已撤回**，改为 `lastExposureTickDay` 持久化去重 | D-54、`b41e492` 复核意见、`9707584` |
| 越权成瘾品 +1 是否属于“有效增加成交”触发增加优先曾待确认 | **已确认属于有效增加**，增加优先适用于全部三源 | `cd64ac4`、D-53 |
| “成瘾每次访问可多次 +1”等旧 v13 口径 | v14 已改为三源合计最多 +3，每源整次来访一次 | 撤回表（`decisions.md` §三） |
| 灰线晋升「做演示」、盘查预警占额度、按铃即遣散、服务当场结算成瘾、每周多笔上交等 | v14 全部撤回 / 改为现规则 | 撤回表（`decisions.md` §三） |
| ⑦ 屠夫巡逻进入 v0.1 晋升机会 | v0.1 不加入；只保留六个机会与占位字段 `patrolOpp7="disabled"` | Q-04、规格 §7、`decisions.md` |
| 灰线水检测 / 买掺药水（检出芬太或梦帽菇且欣快感微弱以上才收；我要的不是这种水） | **已撤回**：掺药水全部移出购买池；7 种储水容器一律拒收、不检测（`bottled_water_premium` 待确认） | D-57、Q-14 |
| 致死看「芬太片纯度≥75% / 梦尘掺梦魇菇萃取液」 | **已撤回 / 被取代**：改看实际毒性 ≥750；<750 暂不触发；不按物品 ID/特定配方 | D-59、Q-16 |
| 奥克莫吸注射器只要纯度≥45% 即 −1 | **已撤回 / 补充**：还须实际欣快度=0 且实际毒性=0，三项全满足才 −1 | D-60、Q-14 |
| 把旧写法 `item_dream_dust` / `item_pink_alt_injector` 等当作游戏物品 ID；旧代码常量沿用 `item_` 前缀 | **已核实为旧写法**：实际 `GameItem.identifier` 为裸 ID；本地化键才是 `item_<id>_name`；代码常量待 M4 前修正 | T-14、§3.1、规格 §4.1 |

---

## 10. 下一步工作与验收标准

### 10.1 当前唯一优先事项

**当前里程碑：M1「存档与规则内核」。下一实施批次：M1-B「JSON 存档、坏档保护、会话防串档」——不是 M2，不做顾客、对话、日程或伦警官剧情。**

**前置门禁**：在 M1-B 开始编码前，`0b6ad2c`（M1-A rev2）必须先完成 ChatGPT 代码审查并获创作者验收（按批次推进约定：每批编译、测试、汇报，验收后再进入下一批）。若审查提出问题，先按审查意见修正 M1-A rev2 并复测，不跳批。

### 10.2 M1-B 任务范围（获准并验收 M1-A rev2 后执行）

- **任务目标**：
  1. 实现 `LunStateCodec`：§5.1 全部字段 JSON 序列化 / 反序列化；默认值完整；缺失字段取默认（不视坏档）；非法 JSON / 超范围 / 非法枚举 / 未知 schema / 越界步长非法等返回失败且不修改输入；包含 M1-A rev2 新字段校验（`lastExposureTickDay >= 0`、`pendingAddictionReduction >= 0`、`visit.reductionItemIds` 非 null、元素非空）。
  2. 实现 `SaveSessionGuard`：会话令牌（代次 + `runID` + `PlayerStore` 引用）；新游戏 / 读档 / 停用使旧令牌失效。
  3. 实现 `LunStateService`：使用 `ModHelper.SetModData("plot_expansion_lun", "lun_state_v1", json)` / `GetModData` / `HasModData`；接入 `OnGameLoadedNormal`、`OnNewGameStarted` 等生命周期；坏档锁定（保留原文、禁止保存、等待 F9 提示）；主菜单或未进档调用时安全返回 / 日志，不写入。
  4. 更新工程引用游戏目录 `Newtonsoft.Json.dll`（`Private=false`，不打包、不入库），补充离线测试与 `tests/reports/m1-b/` 原始输出及报告。
- **允许修改的范围（预计）**：
  - 新增：`src/PlotExpansion/Core/LunStateCodec.cs`、`src/PlotExpansion/Core/SaveSessionGuard.cs`、`src/PlotExpansion/LunStateService.cs`
  - 修改：`src/PlotExpansion/Main.cs`（服务初始化与钩子订阅 / 退订、日志）、`src/PlotExpansion/PlotExpansion.csproj`（Newtonsoft.Json 引用）、`tests/PlotExpansion.Tests/Program.cs`（/`.csproj` 若需要）、`.gitignore`（补 `tests/**/bin/`、`tests/**/obj/`）；报告目录 `tests/reports/m1-b/`、`CHANGELOG.md`、相关计划 / 报告状态。
  - **M1-C 才做**：`DebugPanel.cs` 的 M1 四类按钮与坏档显示、强制重置二次确认界面、部署、`mod-scan`、游戏内验证、`tests/test-log.md`。M1-B 不提前改 F9 面板，不提前部署、不启动游戏。
- **禁止提前进行的工作**：
  - 不进入 M1-C 的实机验收 / 部署，不进入 M2；不做顾客、对话、菜单、日程、伦警官剧情、屠夫线。
  - 不改任何剧情规则、数值、公式；不修改 `manifest.xml`（仍 `0.1.0`）；不改正式存档；不在游戏运行时强行覆盖 DLL。
  - 不启用未经实机验证的自动保存；`OnHandlingNightlyServicesLate` 自动保存若无法证明安全，只保留 F9 手动保存。
  - 不提前把 README / 规格 / `test-log.md` 标为 M1 完成，直到 M1-C 验收通过。
- **必须提交的测试证据**：
  1. 修改的 `.cs` 文件清单（实际文件随提交入库）；
  2. 对应 GitHub commit；
  3. MOD 工程与测试工程编译原始输出（要求 0 警告 0 错误；建议 `-p:SkipModInstall=true` 不部署）；
  4. 全部离线测试原始输出（逐条输入 / 期望 / 实际，至少覆盖：默认值完整、往返一致、缺失字段默认、坏 JSON / 乱字段 / 超范围 / 非法枚举 / 未知 schema 拒绝且不改输入、0.5 越界步长、新字段校验、会话令牌失效与 `runID` 不同拒绝等）及 PASS/FAIL 总数；
  5. 游戏运行日志（M1-B 如未启动游戏则明确写“不适用”，不得伪造；实机留 M1-C）；
  6. 尚未验证事项、已知风险、下一步。
- **ChatGPT 审查重点（M1-A rev2 与后续 M1-B）**：
  - M1-A rev2：`ApplyDailyExposureTick` 水位是否无条件推进且 `day>=1`；`TryAddAddictionReduction` 是否按 Ordinal ID 去重、低纯度 / `liquid_nomore` 是否不占名额、`pendingAddictionReduction` 是否只是减少总量；`CommitPendingAddiction` 三源任一增加优先、不抵消、不结转、灰线 0 回白 / 白线 / 未定线行为；`Visit` 生命周期契约是否明确。
  - M1-B：坏档解析失败是否绝不回写原文；缺字段是否默认而非误判坏档；新字段校验是否严格；序列化失败是否不改变原字符串；会话令牌校验顺序与不依赖过期 `PlayerStore`；`OnDisable` 不写档；未进档调用安全；离线测试是否真正调用 codec / guard 而非只测模拟。
- **创作者最终验收条件**：
  - M1-A rev2：ChatGPT 审查问题（如有）处理完毕；创作者确认规则数值与代码一致；离线测试全过；不扩大到 M2。
  - M1-B：上述测试证据齐全、代码审查通过、创作者确认；离线单测覆盖 §5.1 全部字段与坏档 / 会话边界；无正式存档接触；未提前部署。
  - M1-C（之后）：独立测试档实机验证保存 / 读取 / 新游戏 / 换档 / 坏档 / F9 面板 / 强制重置日志 / `mod-scan` 全部通过，更新 `tests/test-log.md`，才可标记 M1 完成并申请进入下一阶段。

---

## 11. 文档更新记录

| 日期 | 更新原因 | 更新内容 | 对应 commit |
|---|---|---|---|
| 2026-12-24 | 创作者要求建立长期项目交接文档，作为 ChatGPT 每次新聊天恢复上下文的权威入口 | 首次创建 `docs/PROJECT-HANDOFF.md`：记录项目基本信息、创作理念、2026-12-24 已确认的成瘾 / 奥克莫吸 / tick 规则、当前阶段（M1-A rev2 待审查验收、M1-B 为下一实施批次）、代码基线 `0b6ad2c` 的真实审查状态、已完成 / 未完成、风险、决定历史、下一步 M1-B 范围与验收、文档冲突标记 | 本文件首次提交（文档单独提交；代码基线 `0b6ad2c`；提交 SHA 见 Git 历史对 `docs/PROJECT-HANDOFF.md` 的首次提交） |
| 2026-12-24 | 创作者正式确认购买物品分类与成瘾度判定规则（烟、酒非成瘾品；「止痛药」为剧情暗语、非独立物品 ID；仅实际成交且符合成瘾品判定规则的物品触发购买 +1） | 新增 §3.1 并顺延旧 §3.1–§3.7 为 §3.2–§3.8；在 §3.2 购买环节、§3.6 购买摘要、§9.2（新增 D-56）、§9.3（撤回记录）同步；同步仓库规格（F-14/F-16/F-17、§4.1、§5.1、U-14/U-21、Q-13、T-12）、`variables.md`、`decisions.md`（D-16/D-17/D-18/D-56、撤回表）、`len.md`、`story-flow.html` 相关文字、根目录副本；附录 B 第 4 条冲突已随 `decisions.md` 头部更新消解；**仅文档，未改 `.cs`、未部署、未实机验证** | 本次文档提交（SHA 见 Git 历史） |

| 2026-12-25 | 创作者正式确认购买机制与药物检测规则（常规止痛药池 4 件、特殊购买 2 件、化学成品真实纯度检测与固定范围、成型机原液规则、欣快度≥1000 成瘾与低药效反馈、毒性≥750 死亡、奥克莫吸三条件、移除掺药水）；并要求检查现有资料/技术 API | 重写 §3.1，更新 §3.2–§3.4、§3.6、§3.8、§4 现状备注、§5.1 基线备注、§7.2–§7.4、§8（#5、#12–#14）、§9.2（新增 D-57–D-60）、§9.3（新增撤回 4 条）、§11；同步规格（F-14–F-17B、§4.1、§5.1、U-14、U-19/U-20/U-21、Q-13–Q-16、T-12–T-16、M4/M11）、variables.md、decisions.md（D-57–D-60）、len.md、story-flow.html 规则摘要、test-log T-14、CHANGELOG；根目录副本同步。**仅文档：未改 `.cs`、未编译/测试/部署/实机、未接触存档；M1-A rev2 仍待审查验收，M1-B 未开始** | 本次文档提交（SHA 见 Git 历史） |
> 维护规则：以后每次完成开发批次、创作者确认新规则 / 修改规则、开发阶段变化、新 commit 被审查、测试结果变化、发现新风险、下一步变化时，都必须检查并更新本文件。更新时在 §11 追加一行，保留旧决定与撤回记录，不得把“助手自测”写成“ChatGPT 审查通过”或“实机验证通过”，不得删除未验证事项。

---

## 附录 A：本文档信息来源

本文档内容核对自以下实际仓库文件与代码（均为 2026-12-24 当前 `main` @ `0b6ad2c` 状态）：

- [`README.md`](../README.md)、[`CHANGELOG.md`](../CHANGELOG.md)（含 M0、M1-A 初版 / 复核、修订文档、M1-A rev2 条目）
- [`docs/project-plan.md`](project-plan.md)（项目目标、阶段路线图、当前阶段表述）
- [`docs/specs/len-v0.1-implementation-spec.md`](specs/len-v0.1-implementation-spec.md)（§4.1 技术底座、§5.1 统一状态表与购买/成瘾规则、§6.1 Q-01–Q-16、§6.2 T-01–T-16、§7、§9–§11）
- [`docs/plans/m1-implementation-plan.md`](plans/m1-implementation-plan.md)（M0 现状、M1 数据结构、API、读档 / 坏档 / 会话、F9 与验收、M1-A/B/C 分批范围）
- [`docs/plans/m1-addiction-tick-revision-plan.md`](plans/m1-addiction-tick-revision-plan.md)（成瘾 / 纯度 / tick 最小改动方案、游戏数据核实记录、测试清单）
- [`docs/systems/variables.md`](systems/variables.md)（好感、警衔、成瘾增加 / 减少、购买分类与检测、纯度/欣快/毒性、越界与 tick、生成 / 结算时点）
- [`docs/decisions/decisions.md`](decisions/decisions.md)（D-01–D-60、O-01–O-08、撤回表）
- [`docs/character/len.md`](character/len.md)、[`docs/character/butcher.md`](character/butcher.md)、[`docs/story/timeline.md`](story/timeline.md)（角色与剧情背景）
- [`tests/test-log.md`](../tests/test-log.md)（M0-01–M0-08 实机记录；T-02 起未验证）
- [`tests/reports/m1-a-rev2/report.md`](../tests/reports/m1-a-rev2/report.md)、`build-mod.txt`、`build-tests.txt`、`test-output.txt`（M1-A rev2 编译与 401 条测试）
- [`tests/reports/m1-a/report.md`](../tests/reports/m1-a/report.md)（旧规则历史证据，含初版复核与后注）
- 源码：`src/PlotExpansion/Main.cs`（M0 日志 + 面板注册）、`src/PlotExpansion/DebugPanel.cs`（M0 三按钮）、`src/PlotExpansion/Core/LunState.cs`（216 行）、`src/PlotExpansion/Core/LunRules.cs`（635 行）；测试 `tests/PlotExpansion.Tests/Program.cs`（1067 行）
- Git 历史：`git log --date=short`（7f0340f → 0b6ad2c）
- 创作者 2026-12-24 交接文档任务指令：核心创作理念六条、成瘾规则摘要、当前下一步为 M1-B、文档维护规则与汇报要求
- 创作者 2026-12-25 购买机制与药物检测规则同步指令（常规止痛药池/特殊物品、化学成品检测机制与固定范围、成型机原液规则与两个示例、欣快度阈值与低药效反馈、毒性 750 死亡阈值、奥克莫吸三条件、移除掺药水 7 容器、技术核实与待确认要求）
- `docs/plans/`、报告中的构建 / 测试原始输出（`tests/reports/m1-a-rev2/*.txt`）

无法从仓库独立确认、已标记为待确认 / 待审查的信息：

- `0b6ad2c` 是否经过 ChatGPT 实际代码审查、审查结论、创作者是否验收通过：**均无记录，§5 / §7 / §10 标为待审查 / 待验收**。
- `OnHandlingNightlyServicesLate` / `OnGameLoadedNormal` / `OnNewGameStarted` 的实机行为：**未实测**，仅接口存在性 / 规格记录。
- 真实成交物品实例上 `ChemicalProductHelper.GetPurity(item)` 的实际返回值与 45% 门槛边界：**未实机核对**（M4 计划）。
- R-01–R-07 及 ⑦ 巡逻日：**创作者尚未补全**；死亡事件本体仍按 Q-10 暂留空（T-16 待确认）；T-16 六项待确认。
- 2026-12-25 新购买/检测规则的纯度门槛（梦尘/芬太片）、`bottled_water_premium`、不合格 `pink_alt_injector` 处理、两针剂成瘾增加、精确“欣快/毒性=0”API 读取等：**待创作者 / 小D确认**，未写成已定。
- M1-B 的 `Newtonsoft.Json` 引用与 `LunStateService` 具体实现尚未存在：**仅计划**，不是已完成事实。

## 附录 B：当前文档状态冲突 / 过时表述（待创作者确认，不在本次修改）

以下为 2026-12-24 核对时发现的仓库内不一致。本次任务只新增本交接文档，**未改动这些文件，也未自行判断哪一版有效**；后续由创作者确认后统一做文档收尾提交：

1. **`README.md` 顶部状态行**仍写“M1-A 初版待按成瘾/每日 tick 修订更新并重新验收，M1-B/M1-C 未开始”，并称 `src/PlotExpansion/` 仅日志 + F9 面板。实际已有 `0b6ad2c` M1-A rev2 代码与 401 条离线测试（但尚未接入 `Main.cs` / `DebugPanel.cs`、游戏内仍部署 M0 版）。该行是旧状态。
2. **`docs/specs/len-v0.1-implementation-spec.md`** 顶部状态行、§9 进度说明（第 659 行附近）、§10.1 注记（第 710 行附近）、§11（第 753 行附近）仍写 M1-A 初版待按修订更新 / 重新验收，未反映 `0b6ad2c` 已实施 rev2 并待审查 / 验收；另 Q-12 已记修订但部分正文是 2026-12-24 修订后的口径。与 `0b6ad2c` 报告 / `m1-implementation-plan.md` 顶部状态不一致。
3. **`docs/plans/m1-implementation-plan.md`** 顶部状态已更新为 M1-A rev2 待验收，但文末 §五旧段落仍写“代码待创作者确认后实施”“未经确认不修改代码”；该句为旧状态。
4. ~~**`docs/decisions/decisions.md`** 头部写“最新版本：v14（2026-12-21）；2026-12-24 成瘾规则补充修订（D-51–D-54）”，实际已有 **D-55**（奥克莫吸纯度 / 物品 ID），头部未列 D-55。~~ **已消解（2026-12-24 物品分类同步）**：头部已更新为 D-51–D-55 与 D-56，并补记 D-56。
5. **`docs/decisions/decisions.md` 的 O-01–O-08“待定”列表**与规格 §6.1 的 Q-01–Q-12 已有确认重叠：例如 O-04（越权成瘾品口径）已被 Q-07 确认“按价值 `50×越级等级`、按标签、当面给”；O-03（盘查预警是否提前）已由 Q-11 确认“只是台词”；O-06（服务细节 / 文案）部分已被 Q-09 确认默认；O-02（不卖武器 / 改装件）已由 Q-03 确认“武器 + 弹药；改装件不算；违规或超期永久错过”。O-01（⑦ 巡逻日）、O-05（致亡事件本体）确实仍暂缓；O-07/O-08 与 Q 答复存在部分对应但未整理。**不要直接把 O 列表当作全部未决问题，也不要在未经确认时删除旧 O 条目。**
6. **`docs/project-plan.md`**（2026-12-22 更新）仍写“Mod 工程 src/ 为空、未开始”“伦警官线未写代码”等，是 M0 前的状态；其阶段优先级中列出的部分待定项已被 2026-12-23 Q 答复与 2026-12-24 规则修订覆盖。该文档作为长期路线图仍有参考价值，但顶部现状表已过时。
7. **`tests/test-log.md`** 顶部写“剧情功能尚未开始实现与验证”，与当前一致（M1-A rev2 尚未实机），但 M1-A / M1-B 相关条目尚未新增；M1-C 实机验收时才写入 `M1-01` 起记录。目前所有 T-02 起条目仍“未验证”。
8. **`docs/story/story-flow.html`** 的 2026-12-24 / 2026-12-25 修订仅同步规则摘要文字，其 seed JSON 仍为 21 泳道 / 182 节点 / 165 边，结构未变；部分历史节点文字可能仍保留旧水检测/旧致死表述，属设计视觉稿历史文本；实现规则以规格为准，流程图不是实现状态来源。
9. **历史计划与报告**（`docs/plans/m1-implementation-plan.md`、`docs/plans/m1-addiction-tick-revision-plan.md`、`tests/reports/m1-a*`）保留旧 `item_*` 写法、旧水检测/治疗条件/死亡判定的历史记录，不回改；现行规范为规格 §5.1 / Q-13–Q-16、`variables.md`、`decisions.md` D-56–D-60 与本文档。

**处理建议**：先请创作者确认上述状态收尾范围；在确认前，本交接文档以代码实际提交 `0b6ad2c`、rev2 报告 `tests/reports/m1-a-rev2/report.md`、已批准规则文档（规格 §5.1 / Q-12–Q-16、D-51–D-60、`variables.md`）为准，同时保留所有冲突标记供核对。
