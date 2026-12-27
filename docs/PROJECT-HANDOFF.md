# 项目交接文档（PROJECT-HANDOFF）

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](../tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

> **2026-12-27 最新进度**　当前实机候选为 retest1（源码 2c8c584）。第一轮复测 T-C-01、03、35 通过，T-C-02 因主菜单无法打开 F9 未执行。原存档已验证恢复。当前进度与后续用例见[实机报告](../tests/reports/m1-c-2-retest1/live-report.md)、[第二轮准备](plans/m1-c-2-retest2-plan.md)及[工作记录](CODEX-WORKLOG.md)。下文原准备包与接管基线为历史记录。

> 用途：供 ChatGPT 在每次开启新聊天时首先读取，用于恢复《深空当铺》剧情扩展 MOD「Plot Expansion」的项目背景、创作者已确认的决定、开发进度、当前代码基线、风险与下一步任务。
> 本文档是**项目权威交接文档**：记录创作者确认的设计、项目阶段、正式规则与验收状态。本文档不是 README，也不是开发计划书；它是跨聊天窗口的**权威上下文索引**。技术实现细节、提交历史、实际测试证据与代码结构见 [`docs/HANDOFF-小D.md`](HANDOFF-小D.md)（小D技术工作交接文档）；两份文档互相链接，项目状态以本文档为准。
> 最后更新：2026-12-26（**M1-C-1 已正式验收 + M1-C-2 准备包审查修订 r2 → r3 子目录 Junction 递归加固（仍非执行授权）**：已验收代码基线仍为 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，ChatGPT 代码审查通过、创作者 2026-12-26 正式验收、**未实机**）。**M1-C-1 未实机验证，不代表 M1-C 整体完成**。M1-C-2 准备包 r3 已完成：唯一候选 `deploy/m1-c-2/PlotExpansion.dll` SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（固定 `SourceRevisionId=4774775...` + `EnableSourceLink=false`，旧候选 `d0f8ec84...`、旧报告 `a7b88441...`/`fbb7d911...` 作废，见 `tests/reports/m1-c-2/dll-hash-investigation.md`）；备份/恢复脚本 r3 改为显式栈式遍历 `Get-SafeTree`（不使用 `Get-ChildItem -Recurse`，子目录 Junction 等树内任何重解析点在进入/读取/复制前拒绝，不再仅依赖 PowerShell 默认行为；并保留根目录重解析点拒绝、`SafetyRoot` 必填、`EXTRA` 删除警告）；PowerShell 5.1 探针实证（`PSVersion 5.1.26100.10248`）默认 `-Recurse` 未进入子目录 Junction 目标，但脚本已显式拒绝；模拟测试 **73 PASS / 0 FAIL / 1 SKIP（SymbolicLink 权限不足）**；手册去本机路径改占位符并新增 §0 第 10 条；方案 rev8 与准备报告 r3、`ps51-subdir-junction-analysis.md` 已同步。**M1-C-2 尚未获正式执行授权，未部署、未启动游戏、未访问/备份/恢复真实存档、未执行 `mod-scan`；自动保存未批准，M1-C-3 未执行**）　｜　代码基线：`main` @ `4774775`（M1-C-1 已审查+已正式验收、未实机）；M1-C 方案 rev8
> 快速阅读顺序：本文档 → [`docs/HANDOFF-小D.md`](HANDOFF-小D.md) → [`README.md`](../README.md) → [`docs/plans/m1-implementation-plan.md`](plans/m1-implementation-plan.md) → [`docs/specs/len-v0.1-implementation-spec.md`](specs/len-v0.1-implementation-spec.md) → [`docs/decisions/decisions.md`](decisions/decisions.md) → [`tests/test-log.md`](../tests/test-log.md)
> **当前状态（2026-12-26，M1-C-1 正式验收与 M1-C-2 准备包 r3 子目录 Junction 递归加固 / 方案 rev8）**：M1-C-1 初版 `5e102d0` 第一轮审查暂不通过（R5/R6）后，小D提交修订 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）：默认关闭 `Core/TestModeGate.cs`（仅内存不持久化、15 秒双击显式启用、绑定 store/runID/slotId/令牌引用与代次、固定载荷 `{"schema":1,"favor":-1}`）、`LunStateService` 写前门禁复核、`Main.TryWriteRawForTest` 独立复核、`DebugPanel` 启用/关闭测试模式（21 按钮），离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误。ChatGPT 第二轮审查确认 R5 代码审查通过；rev5（`3eddbe7`）补齐 R6 文档同步；**创作者随后正式验收通过 M1-C-1**（故 `3eddbe7` 中“验收待决定”为验收前口径）。**四态口径**：小D报告/准备材料完成并提交=是（本轮为准备包 r3 核查修订，接 r2）；ChatGPT 代码审查=通过（针对 M1-C-1 代码）；**创作者对 M1-C 正式验收仅 M1-C-1 已通过（不等于 M1-C 整体完成或实机通过）**；**游戏实机验证=否**（未部署、未启动游戏、未访问/备份/恢复/修改真实存档、未订阅夜切钩子、未实现自动保存；`Main`/真实 F9 交互、真实持久化未验证）。**M1-C-2 处于准备与审查阶段（r3：唯一候选 `033b4a72...`；根与树内重解析点含子目录 Junction 显式拒绝、SafetyRoot 必填；模拟 73 PASS / 0 FAIL / 1 SKIP；仍非执行授权、未实机）且尚未获得创作者正式执行授权**；自动保存未获批准；M1-C-3 只读探查未执行且执行须另行批准；`LunRules.cs` 仍为旧 +3 / `item_*` 口径，D-61 与 2026-12-25 购买/检测规则未进入代码；M2 及后续禁止提前开发。

---

## 1. 项目基本信息

| 项 | 内容 |
|---|---|
| 游戏 | 《深空当铺》（Probably Stolen），本地验证版本 1.0.1.5（Steam buildid 27316719） |
| MOD 名称 | **Plot Expansion**；manifest ID `plot_expansion`，版本 `0.1.0`，作者 `garsbary`，适用游戏 `1.0.1`，程序集 `PlotExpansion.dll`，无额外权限声明 |
| GitHub 仓库 | https://github.com/garsbary/Plot-Expansion （分支 `main`，公开仓库） |
| 仓库定位 | 正式版本管理、设计归档与备份中心；构建产物（DLL）、本机配置、测试存档、凭据不入库 |
| MOD 创作目标 | 给原版剧情较薄的角色（屠夫、伦警官、通缉犯等）补长期剧情与互动；用这些关系放慢买房前的节奏，并为买下店铺后的后期提供持续经营与剧情回报目标；不依赖原版未启用 / 半成品系统（如势力行动），新状态由 MOD 自己保存 |
| 当前阶段 | **M1「存档与规则内核」进行中**：M0 已完成并实机验证；M1-A rev2（`0b6ad2c`）与 M1-B-1/2/3（`1cfa80d`、`15056b7`、`fe04d4f`）均已通过代码审查与创作者验收但未实机。**M1-C-1 已通过 ChatGPT 代码审查与创作者正式验收（2026-12-26，代码 `4774775724aff32208444e90741e0cc4b456c8b6`；离线 1161 PASS / 0 FAIL、0 警告 0 错误），但尚未游戏实机验证，也不代表 M1-C 整体完成**。**当前处于 M1-C-2 准备阶段**：候选部署包 `deploy/m1-c-2/`、备份/恢复脚本 `scripts/m1-c-2/`（r3 显式 `Get-SafeTree` 逐层遍历，子目录 Junction 等重解析点进入前拒绝）、实机手册 `docs/plans/m1-c-2-test-manual.md` 与准备报告 r3 已提交供审查（模拟 73 PASS / 0 FAIL / 1 SKIP，PS 5.1 探针与 T24/T25 子目录 Junction 拒绝已实测），**尚未获得 M1-C-2 正式执行授权（未部署、未启动游戏、未接触/备份/恢复真实存档）**；`mod-scan` 未运行。M1-C-3 夜切只读探查未执行且须另行批准；自动保存未获批准；D-61 与购买/检测新规则未进代码；**M2 及后续禁止提前开发**。 |

### 文档职责

| 文档 | 定位 |
|---|---|
| [`docs/PROJECT-HANDOFF.md`](PROJECT-HANDOFF.md)（本文档） | **项目权威交接文档**：创作者确认的设计、项目阶段、正式规则与验收状态 |
| [`docs/HANDOFF-小D.md`](HANDOFF-小D.md) | **小D技术工作交接文档**：代码结构、提交历史、实际测试证据、技术调查、开发任务与待处理事项；可记录尚未落盘的对话构想，但必须明确标记为未确认 |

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
- 购买环节只要成交至少 1 种有效成瘾品，本环节最多 **+1**，不按成交数量、物品种类或不同 ID 累加。`pink_injector` / `pure_white_injector` 无成分数据、不检测，按常规池麻醉品计有效成瘾品（规则已明确，**不再列为待确认**）；对照旧规则，烟、酒不是成瘾品。
- 技术读取：`ChemicalFeedbackHelper.GetEuphoriaLevel(item)`：0=<750、1=750–999、2=1000–1599、3=1600–2199、4=≥2200 → ≥1000 ⇔ 等级≥2；微弱 ⇔ 等级=1；**等级 0 不等于“实际为 0”**（T-15）。

**毒性 → 死亡判定（D-59）**：
- 实际毒性 **≥750** → 触发死亡结局；**<750** → 暂不触发死亡结局。这是 MOD 自定义门槛，**不得改回原版 1000 致命门槛**（`IsLethal`），也不新增 750 以下中毒 / 身体不适 / 其他结局（留待后续版本）。
- 欣快度与毒性是两个独立维度：欣快度决定成瘾度增加，毒性决定是否触发死亡；同一成品可同时达到两门槛。
- 技术读取：`ChemicalFeedbackHelper.IsToxic(item)` 恰为总量 ≥750；`GetLethalDose` 仅 floor(总量/1000)；精确毒性=0 的读取待 T-15。
- 事件本体制作阶段沿用 Q-10 留空安排（本次未收到变更，T-16 待确认）。

**移除掺药水购买（D-57）**：
- 掺药水完全移出购买池。`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不购买、不做任何药效检测（无论容器中实际含多少欣快/毒性成分）。
- 旧“检出芬太/梦帽菇且欣快感微弱以上才收 / 我要的不是这种水”规则全部删除。`bottled_water_premium`（瓶装泉水）不在名单，待确认（T-16）。

**其余已确认规则**：购买 / 上缴 / 越权三源独立、各自 +1；按自然周累计增加总量最多 **+2**（D-61，原三源合计最多 +3 已撤回；单源 +1、两源 +2、三源全有效仍只 +2；未使用额度不结转）；任一来源有效增加（含额度已满后的第三来源）则本次所有成瘾减少均不生效、不抵消、不结转；成瘾减少按物品 ID 每次来访去重；每日越界 tick 持久化去重（D-51–D-54、D-61、§3.2–§3.5）。

**代码现状（静态检查，未实机验证）**：`LunRules.cs` 只按来源记录正向增加、只做治疗药 ID 查表，没有实现购买物品分类/纯度/欣快度/毒性/低药效反馈逻辑，也无虚构「止痛药」ID；这些属 M4 购买流程。**现有治疗常量 `item_*` 与真实 identifier 不一致**（§8 #5）。本次 2026-12-25 仅同步文档，**未修改任何 `.cs`**。

### 3.2 伦警官线：成瘾增加（2026-12-24 创作者确认）

- **购买环节**：只有实际成交的有效成瘾品才触发：`dream_dust`/`fanta_pill` 按成品实际欣快度 ≥1000 判定（750–999 不增加但记录低药效反馈；<1000 不计）；`pink_injector`/`pure_white_injector` 按常规池计有效成瘾品（规则已明确，不列入待确认）；烟、酒不是成瘾品；「止痛药」只是剧情暗语、不是物品 ID。无论成交多少种、多少件、多少种不同有效成瘾品 ID，整个购买环节合计最多 **+1**；绝不按不同物品 ID 分别累加（D-57、D-58、§3.1）。
- **上缴环节（交违禁品）**：无论上缴多少种、多少件、多少种不同物品 ID 的成瘾品，整个上缴环节合计最多 **+1**；**绝不按不同物品 ID 分别累加**。
- **越权支付成瘾品**：越级 >0（本职越级 0 不收、不 +1）且当面收下合格成瘾品时，整笔最多 **+1**。
- **三个来源独立计算 + 每周总上限（D-61）**：购买 +1、上缴 +1、越权 +1，三源各自独立判定、不合并，不按物品数量或不同 ID 累加；购买与上缴是两个独立 +1 上限，两环节同时触发合计最多 +2。D23 分线后的灰线每个**自然周（周一–周日）成瘾度累计增加总量最多 +2**：仅单源有效 +1、两源有效 +2、三源全部有效仍只 +2（**原同一次来访合计最多 +3 已撤回**）；当前每周只有一次周五来访，下一次周五重新判断；未使用额度不结转，达到 +2 后不产生负额度、也不影响下一周；不得通过来源触发顺序、物品数量或不同 ID 绕过每周总上限。
- **增加优先于减少（适用于全部三源）**：
  - 同一次来访中，购买、上缴、越权**任意一个来源**产生有效成瘾增加成交，本次**所有**成瘾减少物品均不生效；**即使本周前两个来源已达 +2，第三个来源的有效增加行为仍属有效增加**：不得因每周额度已用完就允许本次减少生效，不得让赛纳普斯或合规奥克莫吸抵消增加，也不得把未生效的减少结转到下一周；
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
- **购买（2026-12-25 修订）**：预算 = 随机(10–50) + 2×天数 + 25×警衔；预算内清单上的都收；白线食物 + 烟；灰线食物、烟、酒 + 常规「止痛药」池 4 件（`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`）+ 特殊 2 件（`pink_alt_injector`、`black_injector`）；化学成品检测固定范围 `dream_dust`/`fanta_pill`/`pink_alt_injector`；**所有掺药水/储水容器一律拒收、不检测**；烟、酒不增加成瘾度、不是成瘾品；购买 +10 好感（D-14–D-18、D-56–D-61、Q-13–Q-16、§3.1）。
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
- 保存策略：F9 显式保存（M1-C 实现）；日切安全点自动保存**尚未获批实现**——创作者已决定 **D-C-1=B**：先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存，探查结束后另行提交结果再由创作者决定是否加入自动保存（见 `docs/plans/m1-c-implementation-plan.md` §3.8/§6.1）；`OnDisable` 不自动写档。
- F9 强制重置必须连续点击两次确认，并记录重置前存储原文/快照与操作日志；按创作者决定 **D-C-2=B**：`Loaded` 与 `BadLocked` 均允许强制重置，重置目标为默认状态 JSON。
- 读档失败（坏档）必须锁定：保留原文、禁止修改与保存、F9 明确显示；只有二次确认强制重置才覆盖。
- F9“从当前存档对象重新读取”仅读当前内存 `modData`（不重读磁盘）；按创作者决定：`Dirty=false` 直接读取；`Dirty=true` 必须经同一按钮限时连续两次点击确认，明确放弃未保存修改。
- 新游戏 / 换档必须隔离会话，使用会话令牌（代次 + `runID` + `PlayerStore` 引用校验）防止旧回调写入新档。

### 3.8 仍待创作者补充 / 确认的细节

- 规格 §6.1 的 **R-01–R-07**（不阻断 M0–M8，对应验收前需确认）：内部清查漂亮/勉强/翻车三档好感数值；例行评查一题版本；L3/L5 物品池与周一刷入时点；服务/纸条/夜报等文案；第八周 D55–D57 折算；D23 物品集合；未取物资叠加规则。
- ⑨ **2026-12-25 待确认（规格 T-16，5 项，未猜测）**：① 梦尘/芬太片购买的真实纯度门槛具体数值（示例 45% 通过、0% 拒绝；**尚未确认，不得擅自设为 45%**）；② `bottled_water_premium`（瓶装泉水）是否也排除；③ 不合格 `pink_alt_injector` 是否仍收购 / 是否计成瘾增加 / 是否按实际毒性触发死亡；④ 低药效反馈**组合边界**（基本规则已由 D-58 确认：750–999 不增加成瘾并记录反馈；仅“同场还有有效成瘾品 ≥1000 时低药效反馈是否仍记录”待定）；⑤ 死亡事件本体实现阶段（沿用 Q-10 暂留空，不擅自提前制作）。
- **已明确、不再列入 T-16**：`pink_injector` / `pure_white_injector` 按常规池有效成瘾品计购买 +1（规格 §5.1 / F-17 已明确）。**仍属 T-15 技术待核实**：精确“实际欣快度=0 / 实际毒性=0”的读取 API。
- ⑦ 屠夫巡逻日（O-01）与误事致死事件本体（O-05）暂不制作，留待后续。
- `docs/decisions/decisions.md` 的 O-01–O-08 列表与规格 Q-01–Q-12 存在重叠 / 过时（见附录 B），在创作者确认统一清理前，不得把 O 列表当作新的未决问题，也不得自行删除旧记录。

### 3.9 尚未确认的构想（仅对话记录，不构成规则）

以下为创作者提出、**尚未正式确认、未写入正式规格、未实现**的构想；详见 `docs/HANDOFF-小D.md` §8：

1. **内部清查的经营惩罚构想**：考虑在治安部内部清查当天，让来店顾客额外减少 1 人，直接影响玩家当天潜在现金流；目的是让灰线获取超过当前游戏阶段正常水平的物资时承担真实经营风险，避免只付出价格较低的成瘾品却获得过于丰厚的便利，让内部清查不仅是成瘾度增长冻结机制，也真正影响经营。尚待核实顾客生成机制、顾客数量能否安全减少 1 人、特殊/事件顾客及其他生成条件是否受影响、是否只影响清查当天。
2. **购房前后灰线体验节奏构想**：参考玩家普遍约 60–70 天的通关时间，希望灰线玩家在购房前约 1–2 周有机会通过越级体验伦警官五级服务；购房后约 1–2 周提供帮助伦警官戒断、回归白线的机会；玩家不应被强迫戒断，但应有机会重新思考与伦警官的关系。当前为剧情节奏构想，尚未形成正式时间表和触发规格。
3. **MOD 的叙事目标（设计原则）**：本 MOD 不只是增加任务、交易和奖励，也希望让原版 NPC 获得反复出场和关系发展的机会；玩家应有机会逐渐了解 NPC，并思考自己与他们之间的关系；即使玩家已经不再需要 NPC 提供的功能，也可能愿意继续关心对方。这是项目叙事设计原则，不是要求立即实现的具体剧情。

---

## 4. 当前开发阶段

| 阶段 / 批次 | 范围与目标 | 状态（截至 2026-12-26；代码基线 `4774775`） | 证据 |
|---|---|---|---|
| **M0 工程骨架** | 可编译可加载 MOD；manifest；日志；F9 最小面板（3 按钮）；`mod-scan`；部署验证 | **已完成并通过游戏实机验证** | 提交 `fc99068`、`d83dcce` 等；`tests/test-log.md` M0-01–M0-08；截图 `tests/screenshots/` |
| **M1-A 初版** | 数据模型 `LunState.cs`、纯规则 `LunRules.cs`、离线测试 | 已完成初版并在审查后修正；**因成瘾 / tick 规则修订，已被 rev2 取代**（保留为历史证据） | `ae48df8`、`b41e492`；`tests/reports/m1-a/`（旧规则历史） |
| **M1-A rev2** | 按当时修订规则实现：每日 tick 持久化去重；成瘾减少按物品 ID 去重与奥克莫吸 45% 纯度；三源增加优先结算（**三源合计仍为旧 +3，不含 D-61 每周上限 +2**）；扩离线测试 | **已实施并提交；ChatGPT 独立代码审查通过；创作者正式验收通过；小D报告编译 0 警告 0 错误、离线测试 PASS 401 / FAIL 0；未进行游戏实机验证** | `0b6ad2c`；`tests/reports/m1-a-rev2/report.md` 与原始输出 |
| **M1-B-1 模型与 JSON 编解码** | `LunState.cs` 补顶层 `lowPotencyFeedbackPending` 与 `[JsonProperty]`；`LunStateCodec.cs` 三层严格解析/校验/序列化；工程引用游戏 `Newtonsoft.Json.dll`（MOD `Private=false`）；离线 A 组测试 | **已完成编码、ChatGPT 代码审查通过、创作者验收通过**（编译 0 警告 0 错误、离线 PASS 687 / FAIL 0；未接线 `Main.cs`、未部署、未实机验证） | `1cfa80d`；`tests/reports/m1-b-1/` |
| **M1-B-2 会话守卫** | `Core/SaveSessionGuard.cs`（代次 + `runID` + store 引用令牌；`IsCurrent`/`TryValidate`）；离线 G 组测试 | **已完成编码、ChatGPT 代码审查通过、创作者验收通过**（离线 PASS 789 / FAIL 0；未接线钩子、未部署、未实机验证） | `15056b7`；`tests/reports/m1-b-2/` |
| **M1-B-3 服务与接线** | `LunStateService.cs`（坏档锁定、事务式 `TryMutate`、`TrySave`、`TryCopyState`、`Shutdown`、空 `runID` 刷新；**审查修订 1：删除公开 `State` 属性，正式状态仅私有字段，只读经 `TryCopyState` 副本、修改经 `TryMutate`；审查修订 2：`TryMutate` 校验后重建独立提交对象，隔离委托保存的 working 引用；审查修订 3：`TryMutate` 提交前复核活跃/令牌/store 引用/runID/加载状态/正式状态对象引用，拒绝委托内生命周期变化与嵌套重入覆盖**）+ `Main.cs` 适配器、2 个钩子订阅/退订、B/C/D 服务级离线测试 | **已完成编码；ChatGPT 代码审查通过（2026-12-26）；创作者正式验收通过（2026-12-26）**（编译 0 警告 0 错误、离线 PASS 920 / FAIL 0；仅离线，未部署、未实机验证） | `7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 三次修订 `fe04d4f`；`tests/reports/m1-b-3/` |
| **M1-C-1 面板、受控强制重置、测试模式门禁与离线测试** | F9 M1 四分类 21 按钮面板（状态/修改/存档/测试，含启用/关闭测试模式）；`TryForceReset`（`Loaded`/`BadLocked`、原始存储三态确认 + `Unknown` 只读重试、双段快照 + 读回校验、成功换发新令牌并关闭门禁）；只读 `RawTextPresence`；默认关闭的 `TestModeGate`（仅内存不持久化、显式启用、绑定当前会话、固定载荷 `{"schema":1,"favor":-1}`、写前双层复核）；确认状态机/入口令牌 `Core/PanelActionConfirm.cs`（统一 15 秒窗口）；`Dirty` 重读确认；`Main` 接线与 `TryWriteRawForTest`；离线测试第 23–26 组 | **小D报告/文档完成并提交（修订 `4774775` + rev5 纯文档同步，2026-12-26；初版 `5e102d0`）；ChatGPT 第二轮审查：R5 测试模式门禁代码审查通过；R6 文档同步已由 rev5 补齐；创作者验收：已通过（2026-12-26）；游戏实机：否**（编译 0 警告 0 错误；离线 PASS 1161 / FAIL 0：原 1120 保留 + 新增第 26 组 41；报告 `tests/reports/m1-c/`；未部署、未实机） | `4774775724aff32208444e90741e0cc4b456c8b6`（初版 `5e102d0`）；`tests/reports/m1-c/`；`docs/plans/m1-c-implementation-plan.md` rev5 |
| **M1-C-2 部署、`mod-scan` 与实机核心验证** | 部署候选包、执行 `mod-scan plot_expansion`、独立测试存档执行 T-C-01～T-C-31（可选 T-C-34）与收尾 T-C-35、整目录脚本备份/恢复与 SHA256 校验、`tests/test-log.md`、实机报告 | **准备包 r3 已完成（rev8：显式 `Get-SafeTree` 拒绝根与树内重解析点含子目录 Junction；模拟 73 PASS / 0 FAIL / 1 SKIP）；正式执行尚未开始且未获授权**（M1-C-1 已通过代码审查与创作者正式验收；仍须 ChatGPT 最终审查准备包、创作者确认候选 DLL 哈希并另行明确批准 M1-C-2 执行及 D-C-4/D-C-5 操作） | 方案 rev8 §4/§5；手册 `docs/plans/m1-c-2-test-manual.md` r3；候选包 `deploy/m1-c-2/`；`tests/reports/m1-c-2/ps51-subdir-junction-analysis.md`；M1-C-3 未执行 |
| **M2 及后续里程碑** | 伦警官线顾客外壳、对话、日程、周五流程等剧情实现；屠夫线、通缉犯扩展、混乱值、第二章 | **未开始；禁止提前开发** | 规格 §9；`docs/project-plan.md` |

**当前真实可运行状态**：游戏内实际部署的仍是 **M0 版 DLL**（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`），只提供日志和 3 个只读 / 日志按钮，**没有存档读写、没有规则接入、没有顾客或剧情**。M1-A rev2 与 M1-B-1/2/3 代码（`0b6ad2c`、`1cfa80d`、`15056b7`、`fe04d4f`）及 **M1-C-1** 代码（初版 `5e102d0` + R5/R6 修订 `4774775`：F9 M1 21 按钮面板、受控 `TryForceReset`、默认关闭测试模式门禁、`RawTextPresence`、确认状态机、`Dirty` 重读确认、`Main` 接线）均在仓库中；M1-C-1 **第二轮 ChatGPT 审查确认 R5 测试模式门禁代码审查通过；R6 文档同步缺口已由 rev5 补齐；创作者已正式验收（2026-12-26）**，**未部署、未启动游戏、未接触存档**；`OnGameLoadedNormal`/`OnNewGameStarted` 实际触发与 `modData`/`runID` 恢复、`TrySave`/`TryForceReset` 后游戏保存落盘与重读、F9 真实面板交互（含启用/关闭测试模式与默认拒绝）、`Main.TryWriteRawForTest` 独立复核、多 MOD 真实隔离均**未实机验证（归 M1-C-2，须另行授权）**；离线 1161 PASS 不等于实机通过。2026-12-25 的购买/检测规则与 D-61 每周总上限 +2 仍为设计文档，未写入任何代码；现有 `LunRules.cs` 仍按旧 +3 模型。

---

## 5. 最新有效代码基线

### 5.1 当前代码基线

| 项 | 内容 |
|---|---|
| 最新代码提交 SHA | `4774775724aff32208444e90741e0cc4b456c8b6`（短 SHA `4774775`，M1-C-1 第一轮审查修订 R5/R6：新增 `Core/TestModeGate.cs` 默认关闭门禁 + 构造注入；`LunStateService` 新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled` 与 `TryForceReset` 写前门禁复核；`Main.TryWriteRawForTest` 独立门禁/固定载荷复核；`DebugPanel` 测试分类新增启用/关闭测试模式（共 21 按钮）；`PanelActionConfirm` 新增 `EnableTestMode`；测试新增第 26 组 41 条；离线 1161 PASS / 0 FAIL；**ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）**）；初版 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，1120 PASS / 0 FAIL，第一轮审查暂不通过） |
| 前序代码提交 | `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，M1-C-1 初版，第一轮审查暂不通过）；`fe04d4fc2d88f1966a800daee67aedbab427b8f7`（`fe04d4f`，M1-B-3 三次审查修订，2026-12-26 通过审查与创作者验收）；`74598d395473bdd510a175efc38d2cc74b027afd`（`74598d3`）；`d1a63bd4315defd29638299b3d1c71d4da0ccf6c`（`d1a63bd`）；`7611fc788128a35ed153d12f0caf00b80232bef0`（`7611fc7`，M1-B-3 初版）；`15056b79a40918d6eebef85bec9b19e806363348`（`15056b7`，M1-B-2，已验收）；`1cfa80df252b02ce83fa01eabb43e1f2cd06da9c`（`1cfa80d`，M1-B-1，已验收）；`0b6ad2c`（M1-A rev2，已验收） |
| Commit 日期 | 2026-12-26 |
| Commit 标题 | `fix(M1-C-1): gate destructive F9 writes behind opt-in test mode and fixed payload`（初版 `feat(M1-C-1): add M1 F9 panel, controlled force reset, and dirty reread confirm with offline tests`） |
| 修改的主要文件 | 修订 `4774775`：新增 `src/PlotExpansion/Core/TestModeGate.cs`（`ApprovedBadPayload`/`IsApprovedPayload`/`TryEnable`/`TryAuthorize`/`TryAuthorizeTestWrite`/`Disable`；默认关闭、仅内存不持久化、绑定 store 引用/runID/slotId/令牌引用与代次、任一不一致自动关闭）；`Core/PanelActionConfirm.cs` 新增 `F9ConfirmAction.EnableTestMode`；`LunStateService.cs` 构造强制注入 `TestModeGate`（null 抛异常）、新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功后/`Shutdown` 自动关闭门禁、`TryForceReset` 写前 `TryAuthorize`（拒绝零后端调用）；`DebugPanel.cs` 测试分类新增“启用测试模式（两击确认）”“关闭测试模式（立即生效）”（共 21 按钮），强制重置/坏档注入武装前与执行前检查门禁，状态打印测试模式；`Main.cs` 创建默认关闭门禁传入服务、`TryWriteRawForTest` 独立复核活动/`PlayerStore.HasInstance`/当前令牌/门禁/固定载荷/`Loaded` 后写常量；`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` 链接 `TestModeGate.cs`；`tests/PlotExpansion.Tests/Program.cs` 注入 `Gate`、37 处夹具显式启用门禁（未改断言）、新增第 26 组 `TestTestModeGate` 41 条（S-110–S-121）；`tests/reports/m1-c/` 更新报告与原始输出。初版 `5e102d0` 另含 `PanelActionConfirm.cs` 新增、第 23–25 组 200 条等。**未修改** `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`manifest.xml`（仍 `0.1.0`）/游戏文件/存档 |
| 构建结果（助手自测） | MOD 工程与测试工程均 **0 警告 0 错误**（`dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj`；`dotnet build -c Release -v:m tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`）；**未部署**（MOD 构建使用 `-p:SkipModInstall=true`；构建产物 DLL 107,008 字节，SHA256 `a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3` 是历史报告记录（旧产物缺失、不可复现，已作废，详见 `tests/reports/m1-c-2/dll-hash-investigation.md`）） |
| 离线测试（助手自测） | **M1-C-1 修订：PASS 1161 / FAIL 0**（退出码 0；原 1120 全部保留：920 + 第 23 组 `TestServiceForceReset` S-70–S-89 = 140 + 第 24 组 `TestPanelActionConfirmState` S-90–S-97 = 30 + 第 25 组 `TestDirtyRereadMemorySemantics` S-100–S-105 = 30；R5 新增第 26 组 `TestTestModeGate` S-110–S-121 = 41），见 `tests/reports/m1-c/test-output.txt`；M1-B-3 基线 920 见 `tests/reports/m1-b-3/` |
| **ChatGPT 是否已审查** | M1-A rev2、M1-B-1/2/3（`fe04d4f`）**均已审查通过**；**M1-C-1：第一轮审查 `5e102d0` 结论“暂不通过”（R5/R6）；第二轮审查 `4774775` 确认 R5 测试模式门禁代码审查通过（独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径），但指出上次报告声称 R6 文档已同步而实际未落库；R6 文档同步已由本次 rev5 纯文档修订补齐** |
| **创作者正式验收** | M1-A rev2、M1-B-1/2/3（`fe04d4f`）与 **M1-C-1（`4774775724aff32208444e90741e0cc4b456c8b6`）均已通过创作者正式验收（2026-12-26）**；M1-C 整体尚未验收，M1-C-1 尚未实机验证 |
| 是否经过游戏实机验证 | **否**（M1-A rev2、M1-B、M1-C-1 均未实机验证；M1-C-1 未部署、未启动游戏、未接触存档；真实存档读写、生命周期钩子、磁盘持久化与 F9 真实面板交互均未实机验证；离线测试通过不等于实机验证） |

> 2026-12-26 状态：**M1-C-1 第一轮审查暂不通过（R5/R6）；小D完成修订 `4774775`（离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误；未部署、未实机）；第二轮审查确认 R5 测试模式门禁代码审查通过，并指出上次报告声称 R6 文档已同步而实际未落库；本次 rev5 纯文档修订已补齐文档同步；创作者已正式验收 M1-C-1（2026-12-26）**。`0b6ad2c`（M1-A rev2）为已验收规则基线；`LunRules.cs` 仍为旧 +3 / `item_*` 口径，D-61 每周上限 +2 与 2026-12-25 购买/检测规则仍未进入代码。**M1-C-2 部署/实机尚未授权；M1-C-3 只读探查仅设计获准、执行须另行批准；M2 及后续未开始、禁止提前开发。** 最新文档同步记录见 §11。


### 5.2 状态口径（必须逐项区分）

截至 2026-12-26，M1-C-1（初版 `5e102d0`；R5/R6 修订 `4774775`）与已通过审查/验收的前序批次状态：

| 状态层级 | M1-A rev2（`0b6ad2c`） | M1-B-1/2/3（`1cfa80d`/`15056b7`/`fe04d4f`） | **M1-C-1（`5e102d0` → 修订 `4774775`）** |
|---|---|---|---|
| 1. 小D报告完成并提交 | 是 | 是 | **是（2026-12-26）** |
| 2. 小D提交了测试报告 | 是（`tests/reports/m1-a-rev2/`） | 是（`m1-b-1/`、`m1-b-2/`、`m1-b-3/`） | **是（`tests/reports/m1-c/`）** |
| 3. ChatGPT 实际检查了代码 | 是 | 是 | **是（第一轮审查 `5e102d0` 结论暂不通过：R5/R6；第二轮审查 `4774775`：检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径，确认 R5 代码审查通过；发现 R6 文档未实际同步）** |
| 4. ChatGPT 审查通过 | **是** | **是** | **是（针对 M1-C-1 代码审查通过：第二轮确认 R5 测试模式门禁代码审查通过，R6 文档已由 rev5 补齐；不等于创作者验收或实机通过）** |
| 5. 创作者验收通过 | **是** | **是** | **是（M1-C-1 于 2026-12-26 由创作者正式验收；仅限 M1-C-1，不代表 M1-C 整体或实机通过）** |
| 6. 游戏实机验证通过 | **否** | **否** | **否（未部署、未启动游戏、未接触存档）** |
| 7. 生产可运行（已部署） | **否** | **否** | **否** |

M1-C-1 的离线 1161 PASS / 0 FAIL 与编译 0 警告 0 错误属于助手自测证据；**创作者已于 2026-12-26 对 M1-C-1 正式验收，但游戏实机验证仍为否**。M1-C-2 准备包完成不等于测试执行完成，部署/启动游戏/真实存档备份恢复/实机用例须待创作者另行正式授权 M1-C-2 执行后进行。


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
| `0b6ad2c` | 2026-12-24 | `feat(M1-A): implement addiction revisions and daily tick dedup` | M1-A rev2 规则基线；ChatGPT 审查通过；创作者验收通过；未实机验证 |
| `1cfa80d` | 2026-12-25 | `feat(M1-B-1): add strict LunState codec and JSON mapping with offline tests` | M1-B-1 模型与 JSON 编解码；**创作者验收通过**（ChatGPT 审查通过）；离线 687 PASS / 0 FAIL；未实机验证 |
| `15056b7` | 2026-12-25 | `feat(M1-B-2): add SaveSessionGuard with token validation and offline tests` | M1-B-2 会话守卫；**已完成编码并通过创作者验收**；离线 789 PASS / 0 FAIL；未实机验证 |
| `7611fc7` | 2026-12-25 | `feat(M1-B-3): add LunStateService, wire lifecycle hooks in Main with offline tests` | M1-B-3 状态服务与 `Main.cs` 生命周期接线初版；审查发现公开 `State` 属性暴露可修改正式状态的问题，已由 `d1a63bd` 与 `fe04d4f` 修订；离线 899 PASS / 0 FAIL；未部署、未实机验证 |
| `d1a63bd` | 2026-12-25 | `fix(M1-B-3): remove public State property and enforce copy-only state reads` | 审查修订 1：删除公开 `State` 属性，正式状态仅私有字段，只读经 `TryCopyState` 副本、修改经 `TryMutate`；该封装修订通过审查，但进一步审查发现 `TryMutate` 校验后直接 `state = working` 的引用泄漏，已由 `fe04d4f` 修复；离线 909 PASS / 0 FAIL；未部署、未实机验证 |
| `74598d3` | 2026-12-25 | `fix(M1-B-3): isolate committed state from mutate delegate references` | 审查修订 2：`TryMutate` 校验通过后经 `LunStateCodec.TryDeserialize` 重建独立提交对象再赋给正式 `state`，委托保存的 `working` 及嵌套对象/集合引用无法影响正式状态；该修订通过审查，但进一步发现委托内 `OnNewGameStarted`/`OnGameLoadedNormal`/`Shutdown`/嵌套 `TryMutate` 可在提交时覆盖新会话/新状态；离线 914 PASS / 0 FAIL |
| `fe04d4f` | 2026-12-25 | `fix(M1-B-3): revalidate session and state before TryMutate commit` | M1-B-3 最终修订；`TryMutate` 提交前复核 active/store 引用/runID/原令牌/Loaded 非坏档/正式状态对象引用，拒绝委托内生命周期变化与嵌套重入覆盖；新增第 22 组 6 条（总 920）；**2026-12-26 通过 ChatGPT 代码审查并由创作者正式验收通过**；离线 920 PASS / 0 FAIL；未部署、未实机验证 |
| `5e102d0` | 2026-12-26 | `feat(M1-C-1): add M1 F9 panel, controlled force reset, and dirty reread confirm with offline tests` | M1-C-1 初版；F9 M1 四分类面板、受控 `TryForceReset`（三态确认+`Unknown` 重试、双段快照+读回校验、内存序列化失败拒绝、成功换发新令牌）、只读 `RawTextPresence`、纯确认状态机/入口令牌 `Core/PanelActionConfirm.cs`（统一 15 秒窗口）、`Dirty` 重读确认、`Main` 接线与受控测试写入委托；离线 **1120 PASS / 0 FAIL**（原 920 保留 + 新增 200）；**第一轮 ChatGPT 代码审查暂不通过（R5/R6）；已被 `4774775` 修订取代；未部署、未实机验证** |
| `4774775` | 2026-12-26 | `fix(M1-C-1): gate destructive F9 writes behind opt-in test mode and fixed payload` | **当前代码基线**；R5 新增默认关闭 `Core/TestModeGate.cs`（仅内存不持久化、绑定当前 store/runID/slotId/令牌引用与代次、固定载荷 `{"schema":1,"favor":-1}`）、`LunStateService` 构造注入并在 `TryForceReset` 写前复核（拒绝零后端调用）、`Main.TryWriteRawForTest` 独立复核门禁+固定载荷、`DebugPanel` 新增启用/关闭测试模式（21 按钮）；离线 **1161 PASS / 0 FAIL**（原 1120 保留 + 第 26 组 41）；**ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过（2026-12-26）；R6 文档同步缺口已由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机验证** |

---

## 6. 已完成事项

| 事项 | Commit / 证据 | 证据路径 | 验收状态 |
|---|---|---|---|
| 仓库初始化、归档伦警官线 v14 与屠夫线设计 | `7f0340f`、`069511c` | `docs/`、`README.md`、`CHANGELOG.md` | 文档已归档；非实机验收 |
| 伦警官线 v0.1 实现规格（审核通过，含 2026-12-24 修订） | 规格文档多轮提交（`9707584` 等） | `docs/specs/len-v0.1-implementation-spec.md` | 规格 / 规则修订经创作者确认；实现分批验收 |
| M1 实施计划（三批 A/B/C）及成瘾 / tick 修订方案 | `12323e5`、`9707584`、`cd6e221`、`cd64ac4` | `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-addiction-tick-revision-plan.md` | 计划已获创作者确认 / 批准 |
| **M0 工程骨架**（编译、加载、F8 日志、F9 三按钮、`mod-scan`、独立测试存档保护、确定性构建与部署） | `fc99068`、`d83dcce`、`9338c7a`、`fceace7` | `tests/test-log.md` M0-01–M0-08；`tests/screenshots/`；`src/PlotExpansion/` | **游戏内验证通过（1.0.1.5，测试存档已还原并哈希校验）**；当前部署仍为 M0 版 DLL |
| M1-A 初版（旧规则数据模型、规则、离线测试） | `ae48df8`、`b41e492` | `tests/reports/m1-a/` | 历史记录；初版经 ChatGPT 检查并提出复核意见；旧规则已被修订取代，不作为当前规则验收依据 |
| **M1-A rev2**（tick 去重、成瘾减少纯度 / ID 去重、三源增加优先、401 条离线断言） | `0b6ad2c` | `tests/reports/m1-a-rev2/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt` | **ChatGPT 独立代码审查通过；创作者正式验收通过（2026-12-25）**；小D报告编译 0 警告 0 错误、PASS 401 / FAIL 0；**未实机验证** |
| **M1-B-1**（`LunState` 补字段与 `[JsonProperty]`、`LunStateCodec` 严格解析、工程引用、A 组 286 条） | `1cfa80d` | `tests/reports/m1-b-1/` | **ChatGPT 代码审查通过；创作者验收通过**；离线 687 PASS / 0 FAIL；**未实机验证** |
| **M1-B-2**（`SaveSessionGuard` 会话守卫、G 组 102 条） | `15056b7` | `tests/reports/m1-b-2/` | **ChatGPT 代码审查通过；创作者验收通过**；离线 789 PASS / 0 FAIL；**未实机验证** |
| **M1-B-3**（`LunStateService`、`Main.cs` 适配与 2 钩子、S 组 110 条；修订 1 删除公开 `State` 属性并新增第 20 组 10 条；修订 2 隔离 `TryMutate` 提交引用并新增第 21 组 5 条；修订 3 提交前复核会话/状态并新增第 22 组 6 条） | `7611fc7` + `d1a63bd` + `74598d3` + `fe04d4f` | `tests/reports/m1-b-3/` | **ChatGPT 代码审查通过（2026-12-26）；创作者正式验收通过（2026-12-26）**；离线 920 PASS / 0 FAIL；**未部署、未实机验证** |
| **M1-C-1**（初版 `5e102d0` + R5/R6 修订 `4774775`：F9 M1 四分类 21 按钮面板、受控 `TryForceReset` + `RawTextPresence`、默认关闭 `TestModeGate` 测试模式门禁与固定载荷、纯确认状态机/入口令牌、`Dirty` 重读确认、`Main` 接线与受控测试写入委托、第 23–26 组 241 条） | `5e102d0` + `4774775` | `tests/reports/m1-c/` | **第一轮暂不通过（R5/R6）→ 已修订提交 `4774775` → 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐**；离线 1161 PASS / 0 FAIL、编译 0 警告 0 错误；**R6 文档同步：已补齐；创作者验收：已通过（2026-12-26）；未部署、未实机验证** |

---

## 7. 当前未完成事项

### 7.1 已解除的门禁与下一步

- **M1-A rev2 代码审查（ChatGPT）**：**已通过**。
- **M1-A rev2 创作者验收**：**已正式通过**（2026-12-25）。
- **M1-B-1（模型与 JSON 编解码，`1cfa80d`）**：已完成编码；ChatGPT 代码审查通过；**创作者验收通过**；离线测试 PASS 687 / FAIL 0；未实机验证。
- **M1-B-2（会话守卫，`15056b7`）**：已完成编码；ChatGPT 代码审查通过；**创作者验收通过**；编译 0 警告 0 错误、离线测试 PASS 789 / FAIL 0；未接线钩子、未部署、未实机验证。
- **M1-B-3（状态服务与 `Main.cs` 接线，最新提交 `fe04d4f`；初版 `7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 三次修订 `fe04d4f`）**：已完成编码与三次审查修订（删除公开 `State` 属性；`TryMutate` 校验后重建独立提交对象并提交前复核会话/状态；只读经 `TryCopyState` 副本、修改经 `TryMutate`）；**ChatGPT 代码审查通过（2026-12-26）；创作者正式验收通过（2026-12-26）**；编译 0 警告 0 错误、离线测试 PASS 920 / FAIL 0；未部署、未实机验证。
- **M1-B 整体**：M1-B-1/2/3 均已完成编码、ChatGPT 代码审查和创作者验收（M1-B-3 于 2026-12-26 验收）；**M1-B 尚未进行游戏实机验证**；真实存档、生命周期钩子与磁盘持久化均尚未实机验证。
- **M1-C-1（F9 M1 面板、受控强制重置、测试模式门禁与离线测试，初版 `5e102d0` → 修订 `4774775`）**：2026-12-26 获创作者明确批准编码（同一日裁定 D-C-3～D-C-8、正式采纳 R2）；初版提交 `5e102d0`（离线 1120 PASS / 0 FAIL）；ChatGPT 第一轮代码审查结论**暂不通过**（R5 破坏性 F9 操作缺真正测试模式门禁；R6 方案状态未统一）；小D完成修订并提交 `4774775`：新增默认关闭 `Core/TestModeGate.cs`（仅内存不持久化、显式启用、绑定 store/runID/slotId/令牌引用与代次、固定非法载荷唯一、拒绝零后端 `Set`）；`LunStateService` 构造强制注入门禁并在 `TryForceReset` 写前复核；`Main.TryWriteRawForTest` 独立复核门禁+固定载荷；`DebugPanel` 新增启用/关闭测试模式（共 21 按钮）；测试新增第 26 组 41 条（原 1120 保留，修订后 **1161 PASS / 0 FAIL**、编译 0 警告 0 错误）；报告 `tests/reports/m1-c/`。**第二轮审查（2026-12-26）：R5 测试模式门禁代码审查通过；指出上次报告声称 R6 文档已同步而实际未落库；本次 rev5 纯文档修订已补齐文档同步；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机验证**；未修改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`manifest.xml`（仍 `0.1.0`）/游戏文件/存档。
- **M1-C-2 / M1-C-3 / M1-C-4**：**M1-C-2 已完成准备包（rev6），正式执行尚未开始且未获创作者授权**（准备材料：`deploy/m1-c-2/`、`scripts/m1-c-2/`、`docs/plans/m1-c-2-test-manual.md`、`tests/reports/m1-c-2/preparation-report.md`）；M1-C-3 `OnHandlingNightlyServicesLate` 只读探查未执行、执行须另行批准；M1-C-4 收尾与 M1 整体验收未开始。**M2 及后续**：未开始，禁止提前开发。

### 7.2 后续尚未开始的任务

> M1-B（M1-B-1/2/3）已完成代码实现、ChatGPT 代码审查与创作者验收；其实现摘要与测试证据见 §6 与 `docs/HANDOFF-小D.md`，但尚未游戏实机验证。以下为尚未开始的阶段。

- **M1-C（F9 调试面板完善、部署与独立测试存档实机验证）**：**进行中（仅 M1-C-1 初版 `5e102d0` 与 R5/R6 修订 `4774775` 已提交）**。M1-C 方案已更新为 **rev5**（`docs/plans/m1-c-implementation-plan.md`）：记录 D-C-1～D-C-8 全部创作者决定（D-C-1=B 夜切只读探查、暂不实现自动保存；D-C-2=B `Loaded`/`BadLocked` 均可强制重置为默认状态 JSON；Dirty 重读=B 同按钮限时两次点击确认放弃未保存修改；D-C-3 统一 15 秒窗口；D-C-4 实机前关闭自动保存并暂停 Steam 云同步；D-C-5 创作者亲自操作实机、ChatGPT 给逐步清单、小D负责代码与报告；D-C-6 规则自检仅当前已验收规则不含 D-61；D-C-7 坏档注入仅一个固定非法载荷按钮；D-C-8 版本保持 `0.1.0`），正式采纳 R2 双段快照，落实 R1–R4 与第一轮审查 R5/R6（默认关闭测试模式门禁、写入前双层复核、固定载荷、拒绝零后端调用、文档状态统一）。**当前状态：M1-C-1 初版 `5e102d0` 第一轮审查暂不通过；修订 `4774775` 已提交（离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误），小D报告完成并提交；第二轮审查确认 R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机。** M1-C-2 部署/`mod-scan`/独立测试存档实机验证**尚未获得授权**；M1-C-3 只读探查仅设计获准、执行须另行批准；M1-C-4 文档收尾与 M1 整体验收未开始。M2 及后续禁止提前开发。
- **M2 及后续**：未开始，禁止提前开发；不做顾客、对话、日程、伦警官剧情，直到 M1 完成并获批准。

### 7.3 等待创作者确认 / 补充

- 规格 R-01–R-07 细节（见 §3.8）；以及 2026-12-25 T-16 待确认 **5 项**（梦尘/芬太片纯度门槛具体数值——未确认、不得擅自设为 45%；`bottled_water_premium`；不合格 `pink_alt_injector` 处理；低药效反馈组合边界（基本规则 D-58 已确认）；死亡事件本体阶段）。两针剂按常规池计购买 +1 已明确，不在待确认列表；精确“欣快/毒性=0”读取仍属 T-15。
- 附录 B 列出的剩余文档问题如何统一：`decisions.md` 的 O-01–O-08 待定列表与规格 Q 答复重叠；历史计划 / 报告与流程图历史文本不回改。
- M1-C 前：`OnHandlingNightlyServicesLate` 已按创作者决定 D-C-1=B 先做只读日志探查（M1-C-3 设计已纳入方案，执行须另行批准；不调用 `TrySave`、不写 `modData`、不实现自动保存）；由创作者依据探查结果另行决定是否加入自动保存，未决定前只保留 F9 手动保存。

### 7.4 尚未经过游戏实机验证的事项

- M1-A rev2 的全部规则改动目前只有离线单测，**未在游戏内验证**：日切钩子调用时 `dayCounter` 与 tick 水位实际行为、新游戏 / 读档后状态与 `runID` 生命周期、真实成交物品的 `ChemicalProductHelper.GetPurity(item)` 返回值、F9 面板保存 / 读取 / 坏档锁定 / 强制重置。
- **2026-12-25 新规则全部未进入代码、未编译、未测试、未实机验证**：常规止痛药池/特殊购买判定、化学成品检测（真实纯度/不信标签/不可识别成分）、成型机示例、欣快度 ≥1000 与低药效反馈的业务判定、毒性 ≥750 死亡判定、移除掺药水、真实物品 identifier 修正均属 M4 及后续；`lowPotencyFeedbackPending` 字段本身归 M1-B 的状态模型与编解码（M1-B-1 已实现并验收；仅数据，不含业务逻辑），其购买触发与来访反馈 / 清理属 M4；当前规则层只有旧的治疗药查表与三源成瘾计数。
- `tests/test-log.md` 中 T-02 起（事件拦截、存档写入、伦警官线全部 T-11–T-25、屠夫线 T-31–T-38、跨线 T-41–T-44）均仍为“未验证”。

---

## 8. 已知问题与技术风险

| # | 风险 / 问题 | 当前状态 | 下一步处理 |
|---|---|---|---|
| 1 | **存档隔离与防串档**：换档 / 读档后旧会话延迟回调可能写入新档（T-06） | 设计已定（会话令牌 = 代次 + `runID` + store 引用）；`SaveSessionGuard`（M1-B-2，`15056b7`，创作者验收通过）与 `LunStateService` 全入口令牌校验、`Main.cs` 接线（M1-B-3，初版 `7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 三次修订 `fe04d4f`）均已实现并有离线断言；M1-B-3 已通过代码审查与创作者验收（2026-12-26）；真实生命周期-会话交互未实机验证 | **M1-C 在新游戏 / 换档 / 旧令牌场景实机验证**；所有写操作前校验令牌 |
| 2 | **坏档保护**：读档失败若误覆盖会永久丢数据 | 规则已定（锁定、保留原文、禁止写、二次确认重置并记录原文）；`LunStateCodec` 严格拒绝坏 JSON（M1-B-1，已验收）；`LunStateService` 解析/读取失败即锁定、保留原文、拒绝修改与保存、M1-B 无重置入口（M1-B-3，`7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 三次修订 `fe04d4f`，已通过代码审查与创作者验收）；公开 `State` 属性已删除，坏档后 `TryCopyState`/`TryMutate`/`TrySave` 全拒；离线验证通过，未实机 | M1-C 在测试副档写入坏 JSON 验证 F9 显示与保存拒绝；强制重置记日志 | **2026-12-26 M1-C-1（初版 `5e102d0` + 第一轮审查修订 `4774775`；第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机）已新增受控 `TryForceReset`（仅 `Loaded`/`BadLocked`；R5 写前门禁复核，默认关闭测试模式、拒绝零后端调用；三态确认+`Unknown` 只读重试；双段快照写入+读回校验失败即拒绝；内存状态序列化失败拒绝；成功换发新令牌并自动关闭门禁；失败保持原状态/原文信息/锁定/`Dirty`/令牌）与离线 S-70–S-89 + 门禁 S-110–S-121；尚未实机。** |
| 3 | **旧 / 新存档兼容**：新增字段缺省与版本升级 | `schema=1`；旧档缺 `lastExposureTickDay` / `pendingAddictionReduction` / `reductionItemIds` / `lowPotencyFeedbackPending` 按默认 0 / 0 / 空列表 / false；**编解码（M1-B-1 已验收）与服务读取（M1-B-3，`7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 三次修订 `fe04d4f`，已通过代码审查与创作者验收）已实现并有离线覆盖**；无实机旧档样本验证 | M1-C 用独立测试存档验证旧档读取与默认补齐 |
| 4 | **游戏生命周期钩子未实测**：`OnGameLoadedNormal`、`OnNewGameStarted`、`OnHandlingNightlyServicesLate` 的时机、触发次数、与主菜单 / 读档的先后关系 | 接口存在性已核对；**实机行为未验证**；`OnHandlingNightlyServicesLate` 是否可安全用于自动保存未确认 | M1-C 在测试档逐项打日志实测；**若不能可靠验证自动保存，先只保留 F9 手动保存，不启用自动保存**；`OnDisable` 不写档 |
| 5 | **物品 ID / 化学成品检测**：旧写法 `item_*` 与真实 identifier 不一致；纯度/欣快/毒性读取；显示标签可伪造 | 已核实：真实 identifier 为裸 ID（`pink_injector` 等）；真实纯度 `ChemicalProductHelper.GetPurity(item)`（`CHEMICAL_PRODUCT_PURITY_TAG`）可用；显示条件 `GetCurrentChemicalConditionId` 可被改，原版 `GetPurityGradeDifference` 比较显示/真实；`GetEuphoriaLevel` 只给等级（0=<750），`IsToxic` 是 ≥750、`IsLethal` 是 ≥1000（不可用于 MOD 死亡）；`ChemicalFeedbackHelper.IsNarcotic` 只是欣快≥750，不是标签检查；**现有 `LunRules.cs` 常量 `item_black_injector` / `item_pink_alt_injector` 与真实 ID 不一致；精确“欣快度=0/毒性=0”无公开 API**（T-14/T-15） | M4 前修正代码常量为实际裸 ID 并补测试；由小D确认精确欣快/毒性读取方式（T-15）；M4 用 `IsGameItemType("NARCOTIC")` 核对标签/类型；实机核对真实成交成品纯度/欣快/毒性 |
| 6 | **来访状态生命周期与清理**：`CommitPendingAddiction` 不主动清空 `Visit`，由调用方在来访结束时清空；若忘记清空，`purchaseAddiction / contrabandAddiction / overturnAddiction` 与 `reductionItemIds` 残留会导致下一次结算仍触发增加优先或沿用去重 | 规则与代码契约已明确；**尚无游戏调用方**（M2/M4 接入） | M2/M4 接入时：每次来访新建 `VisitSnapshot`，来访结束统一置空；仅实际成交才调用增减；越级 0 不得记录越权来源；并在测试中覆盖跨来访残留检查 |
| 7 | **测试环境 ≠ 真实游戏环境**：离线断言不覆盖真实游戏钩子、实际物品实例、F9 真实面板与存档恢复 | M1-C-1 修订最新离线 **1161 PASS / 0 FAIL**（规则、JSON 编解码、会话守卫、状态服务、强制重置、测试模式门禁、确认状态机、内存重读语义）；但 `DebugPanel`/`Main` 依赖游戏 `ModHelper` 无法离线实例化，真实面板交互/门禁启用/关闭与 `Main.TryWriteRawForTest` 独立复核仅编译/代码审查覆盖；游戏内部署仍为 M0 版 DLL，M1-C-1 **未部署、未实机** | M1-C-2（须另行授权）使用独立测试存档部署并实机验证 T-C-01～T-C-31，更新 `test-log.md`；不把离线通过写成实机通过 |
| 8 | **每日 tick 时序与水位**：需要确保日切调用时 `dayCounter` 已是新一天且为真实非零天数；测试了同日重复、跳日、回拨、冻结、白线、pre、已 30 | 规则已在 M1-A rev2 离线实现（401 条通过）；**日切调用路径未接入、未实测** | M1-C 实机观察同一游戏日多次回调、跨天、读档重入时水位与 exposure；M2 调度器接入时保证顺序（周五先 tick 后判定） |
| 9 | **文档状态不一致**：README、规格进度行、M1 计划文末、`project-plan.md` 现状表、`src/PlotExpansion/README.md` 的 M1-A 状态已于 2026-12-25 统一为“M1-A rev2 审查通过、创作者验收通过、未实机”；`decisions.md` O 列表与规格 Q 确认仍重叠（附录 B） | 主要状态行已统一；O 列表仍待创作者确认清理 | 不擅自删旧决定；O 列表在清理前不得当作全部未决问题 |
| 10 | **构建 / 环境约束**：游戏运行时无法覆盖已部署 DLL；依赖本机 `local.props` 的 `GameDir`；SDK 安装在用户目录 | M0 已验证 `-p:SkipModInstall=true` 可编译不部署、`-p:Deterministic=true` 可复现；`local.props` 已忽略 | M1-C 部署前确保游戏关闭；不要在游戏运行时强杀；不提交 `local.props`、DLL、`bin/`、`obj/`；离线测试不依赖游戏进程 |
| 11 | **Git / 推送**：仓库为公开；直连 github 可能超时；使用 SSH over 443 | 已配置 `ssh.github.com:443` 与专用 key；此前推送正常 | 继续普通 commit + push；不 force push、不提交凭据或本机路径；每次提交附实际 `.cs`、测试原始输出与报告 |
| 12 | **2026-12-25 购买/检测规则与 D-61 未进代码**：常规止痛药池/特殊物品、化学成品检测、成型机原液效果、欣快度≥1000 成瘾增加与低药效反馈、毒性≥750 死亡判定、移除掺药水；**D-61 每周总增加上限 +2** | 仅设计文档同步；`LunRules.cs` 只有旧规则（三源计数按旧 +3 + 治疗药查表，`CommitPendingAddiction` 未按每周 +2 夹取）；无购买流程（M4） | M4 按规格 Q-14–Q-16、T-14–T-16 实现并补离线测试；D-61 需另行获准后修订规则层（计划将结算正向增加限制为每周最多 +2，并保留第三来源有效增加优先语义）；T-16 未确认项先等创作者答复，不猜测 |
| 13 | **待确认项（T-16，5 项）**：梦尘/芬太片纯度门槛数值（未确认、不得擅自设为 45%）；`bottled_water_premium` 是否排除；不合格 `pink_alt_injector` 是否收购/计成瘾/致死；低药效反馈与有效成瘾品同场是否仍记录（基本规则 D-58 已确认，仅组合边界待定）；死亡结局事件本体阶段 | 文档已显式标记为待确认，不擅自决定；两针剂按常规池计购买 +1 已明确（不在 T-16）；精确“欣快/毒性=0”仍属 T-15 技术待核实 | 等创作者 / 小D回复后更新规格、变量与代码；未确认前实现保持保守 |
| 14 | **文档历史与现行规则差异**：`docs/plans/m1-*.md`、`tests/reports/m1-a*` 为历史计划/报告，含旧 `item_*` 写法、旧水检测/死亡阈值/治疗条件；`story-flow.html` 为设计视觉稿（2026-12-25 摘要同步后仍有历史节点文字） | 历史文件保留不改写；现行规则以规格、variables、decisions、len.md、本文档为准 | 需执行时以现行规格 §5.1 / Q-14–Q-16 与 D-57–D-61 为准；不在历史报告中倒改记录 |
| 15 | **未确认构想不得当作规则实现**：内部清查当天额外减少 1 名顾客的经营惩罚构想、购房前后 1–2 周灰线体验节奏、MOD 叙事目标 | 仅对话构想 / 叙事原则，未正式确认、未写入规格、未实现（§3.9；`HANDOFF-小D.md` §8） | 待创作者确认并写入规格后再开发；新窗口不得自行实现或改变已有规则 |
| 16 | **M1-C-1 已验收但未实机、M1-C-2 待授权**：`4774775` 的默认关闭测试模式门禁、固定载荷、`TryForceReset` 三态重试/双段快照、确认状态机与 `Dirty` 重读语义仅有离线断言；`Has/Get` 抛异常与成功读到 null 的 `BadLocked`、内存序列化失败分支由离线 Fake/反射覆盖，实机无法安全构造；面板真实按钮交互（含启用/关闭测试模式、默认拒绝）与 `Main.TryWriteRawForTest` 独立复核未实机 | ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步已补齐；创作者验收=已通过（2026-12-26）；实机=否 | M1-C-1 已验收；等待准备包审查与 M1-C-2 正式执行授权；创作者正式验收并另行授权前不得部署/启动游戏/接触存档（M1-C-2 未授权） |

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
| **D-51** | 成瘾增加：购买环节整环节最多 +1、上缴环节整环节最多 +1；两环节独立，两环节合计最多 +2；绝不按不同物品 ID 累加；越权 +1 另计（**原「三源合计最多 +3」已由 D-61 撤回，现为每周累计最多 +2**） | 2026-12-24 / 创作者；D-61 2026-12-25 修订 | `9707584`（规格 / 决定）；`cd64ac4` 再确认三源优先；D-61 本次同步 | 已在 M1-A rev2 实现旧 +3（`TryAccrueAddiction` 三源标记）；**不含 D-61 +2 上限，待后续获准修订** |
| **D-52** | 成瘾减少：赛纳普斯 −10、奥克莫吸 −1；同一来访同一物品 ID 只计一次，不同 ID 分别计；去重记录只属当前来访，不跨来访 | 2026-12-24 / 创作者 | `9707584`、`cd6e221`、`cd64ac4` | 已在 M1-A rev2 实现（`TryAddAddictionReduction` + `ReductionItemIds`） |
| **D-53** | 增加优先于减少：适用于购买 / 上缴 / 越权全部三源；任一来源产生有效增加，本次所有成瘾减少均不生效、不抵消、不结转；三源都无增加才结算减少；下一次来访重新判断并清空临时记录。D-61 补：即使前两来源已达每周 +2，第三来源的有效增加行为仍属有效增加，不得因此允许减少生效。叙事依据：一边给解毒药一边给毒品要求越权 = 一边助戒断一边利用依赖，不能同时获益 | 2026-12-24 / 创作者（`cd64ac4` 再确认适用于全部三源）；D-61 2026-12-25 补充额度用尽语义 | `cd64ac4`、`decisions.md`、规格 Q-12 / U-21、D-61 | 已在 M1-A rev2 实现；**D-61 每周上限语义尚未进代码，当前代码仍按旧 +3 模型** |
| **D-54** | 每日越界 tick 持久化去重：`lastExposureTickDay`（int 默认 0）；`day > lastExposureTickDay` 才执行并无条件写回当日；白线 / pre / 冻结日 / 已达 30 也推进水位；同日重复、回拨不执行；跨多日只执行一次不补算；`day < 1` 无效 | 2026-12-24 / 创作者 | `9707584`、`cd64ac4` | 已在 M1-A rev2 实现（`LunState.LastExposureTickDay` + `ApplyDailyExposureTick`） |
| **D-55** | 奥克莫吸只认可交易注射器 `pink_alt_injector` 且实际纯度 ≥45%（掺兑级 `cut_product` 及以上）才 −1；`liquid_nomore` 是瓶内液体成分、不是独立物品 ID；同次来访合规注射器多支只 −1 一次；未达门槛不占去重名额 | 2026-12-24 / 创作者 | `cd6e221`（核实）、`decisions.md` D-55 | 已在 M1-A rev2 按 purity 参数实现；游戏侧真实物品接入未做（M4） |
| **D-57** | 购买机制与化学成品检测：常规「止痛药」池 4 件（`pink_injector`、`pure_white_injector`、`dream_dust`、`fanta_pill`）；特殊 `pink_alt_injector`、`black_injector`；检测固定范围 `dream_dust`/`fanta_pill`/`pink_alt_injector`，只测真实纯度、不信改标签、不识别成分；成型机配方只定 ID、药效由原液成分决定；移除掺药水 7 容器 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-57、规格 Q-14 | 未进入代码（M4） |
| **D-58** | 欣快度成瘾与低药效反馈：梦尘/芬太片按实际欣快度，≥1000 有效、<1000 不增加、750–999 记录 `lowPotencyFeedbackPending` 下次来访反馈并清理；购买环节最多 +1 不按数量/ID 累加；三源独立与增加优先不变 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-58、规格 Q-15 | `lowPotencyFeedbackPending` 字段与编解码已在 M1-B-1（`1cfa80d`）纳入 `LunState`/`LunStateCodec`（默认 false，旧档缺省 false；仅数据，已通过审查与验收）；购买触发、来访反馈与清理属 M4，尚未进入代码 |
| **D-59** | 毒性死亡阈值：实际毒性 ≥750 触发死亡结局、<750 暂不触发；不得改回原版 1000；不新增 750 以下中毒/不适状态；欣快度与毒性独立；事件本体沿用 Q-10 暂留空（待确认） | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-59、规格 Q-16 | 未进入代码（M11/M4；`IsToxic` 恰为 ≥750） |
| **D-60** | 奥克莫吸治疗三条件：真实纯度≥45% 且实际欣快度=0 且实际毒性=0 才 −1；否则无治疗效果；同次来访同 ID 最多一次；`black_injector` 特殊允许购买、不检测、−10 保留 | 2026-12-25 / 创作者 | 本次文档提交、`decisions.md` D-60、规格 Q-14 | 部分：现有规则层只判 purity≥45 的离线模型；三项条件与真实 ID 待 M4 修正 |
| **D-61** | 成瘾度每周总增加上限 +2：D23 分线后灰线每个自然周（周一–周日）累计增加最多 +2；购买/上缴/越权三源仍独立、各上限 +1，单源 +1、两源 +2、三源全有效仍只 +2；未用额度不结转、不产生负额度、不影响下周；不得以来源顺序/数量/ID 绕过；增加优先于减少不变——额度已满后第三来源的有效增加行为仍使本次所有减少不生效、不抵消、不结转，下一次周五重新判断；分线/成瘾档/每日越界/清查/减少数值与去重不变 | 2026-12-25 / 创作者 | 本次文档同步、`decisions.md` D-61、规格 §5.1 / Q-12 | **未进入代码**（当前代码 `fe04d4f` 的 `LunRules.cs` 仍为旧 +3；仅文档同步，未编译/测试/部署/实机验证） |
| **D-56** | 购买物品分类与成瘾度判定：烟（白/灰线清单）为普通日用品、酒（仅灰线清单）为人物状态 / 剧情表现，均不增加成瘾度、不得归类为成瘾品；「止痛药」是剧情暗语、不是独立游戏物品 ID，程序不得创建或检查虚构 ID，按实际成交物品真实 ID / 标签 / 已确认规则判断；只有实际成交且符合成瘾品判定规则的物品触发购买环节 +1，整环节最多 +1、不按数量或不同 ID 累加；其余三源 / 增加优先规则不变 | 2026-12-24 / 创作者 | 本次文档提交、`decisions.md` D-56、规格 Q-13、§3.1 | 未进入代码（实际成交过滤属 M4 购买流程）；现有规则层无冲突（静态检查） |
| 技术约定 | 存储键 `plot_expansion_lun` / `lun_state_v1`；M1-C-1 新增快照键 `lun_state_v1_pre_reset_snapshot`（同命名空间，状态读取不读取）；保存 = F9 显式（日切自动保存未获批，按 D-C-1=B 先只读探查）；坏档锁定不覆盖；F9 强制重置两次确认并记录原文/双段快照与日志，按 D-C-2=B 允许 `Loaded`+`BadLocked`、目标默认状态 JSON；`Dirty` 重读限时两次点击确认（D-C-3 统一 15 秒窗口）；**R5 测试模式门禁默认关闭（仅内存不持久化、人工两击显式启用并绑定当前 store/runID/slotId/令牌引用与代次、会话变化/重置成功/停用自动关闭；强制重置与坏档注入实际写入路径各自复核，坏档注入仅唯一固定载荷 `{"schema":1,"favor":-1}`，拒绝零后端 `Set`）**；会话令牌防串档 | 2026-12-23 计划确认 / 2026-12-24 批次要求 / 2026-12-26 创作者决定（D-C-1～D-C-8）与 R2 正式采纳 / 2026-12-26 第一轮审查 R5/R6 修订 / 第二轮审查 R5 代码审查通过与 rev5 文档同步 | `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-c-implementation-plan.md` rev5、`4774775` | M1-B 已实现存储/坏档锁定/会话令牌（`fe04d4f`，审查+验收通过，未实机）；M1-C-1（初版 `5e102d0` + 修订 `4774775`）已实现 F9 M1 四分类 21 按钮面板、受控 `TryForceReset`（三态确认+`Unknown` 重试、双段快照、成功换发新令牌）、只读 `RawTextPresence`、确认状态机/入口令牌、`Dirty` 重读确认，及 R5 默认关闭测试模式门禁（`Core/TestModeGate.cs`、`TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、`Main.TryWriteRawForTest` 独立复核）；小D报告/文档完成并提交（离线 1161 PASS / 0 FAIL），**第一轮审查暂不通过已修订；第二轮审查确认 R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐，创作者已正式验收 M1-C-1（2026-12-26），未部署、未实机**；夜切只读探查（M1-C-3）仅设计获准、执行须另行批准；自动保存未实现 |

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
| “成瘾每次访问可多次 +1”等旧 v13 口径 | v14 改为三源合计最多 +3，每源整次来访一次；**2026-12-25 D-61 再修订为每个自然周累计最多 +2，原 +3 撤回** | 撤回表（`decisions.md` §三）、D-61 |
| 灰线晋升「做演示」、盘查预警占额度、按铃即遣散、服务当场结算成瘾、每周多笔上交等 | v14 全部撤回 / 改为现规则 | 撤回表（`decisions.md` §三） |
| ⑦ 屠夫巡逻进入 v0.1 晋升机会 | v0.1 不加入；只保留六个机会与占位字段 `patrolOpp7="disabled"` | Q-04、规格 §7、`decisions.md` |
| 灰线水检测 / 买掺药水（检出芬太或梦帽菇且欣快感微弱以上才收；我要的不是这种水） | **已撤回**：掺药水全部移出购买池；7 种储水容器一律拒收、不检测（`bottled_water_premium` 待确认） | D-57、Q-14 |
| 致死看「芬太片纯度≥75% / 梦尘掺梦魇菇萃取液」 | **已撤回 / 被取代**：改看实际毒性 ≥750；<750 暂不触发；不按物品 ID/特定配方 | D-59、Q-16 |
| 奥克莫吸注射器只要纯度≥45% 即 −1 | **已撤回 / 补充**：还须实际欣快度=0 且实际毒性=0，三项全满足才 −1 | D-60、Q-14 |
| 把旧写法 `item_dream_dust` / `item_pink_alt_injector` 等当作游戏物品 ID；旧代码常量沿用 `item_` 前缀 | **已核实为旧写法**：实际 `GameItem.identifier` 为裸 ID；本地化键才是 `item_<id>_name`；代码常量待 M4 前修正 | T-14、§3.1、规格 §4.1 |
| 同一次来访三源合计最多 +3（v14 / D-20 / D-51 / D-53 旧口径） | **已撤回**：D-61 改为每个自然周累计增加最多 +2（三源仍独立各 +1，三源全有效仍只 +2；未用额度不结转）；增加优先于减少不变 | D-61、规格 §5.1、Q-12 |

---

## 10. 下一步工作与验收标准

### 10.1 当前唯一优先事项

**当前里程碑：M1「存档与规则内核」。M1-A rev2、M1-B 与 M1-C-1 均已通过代码审查与创作者正式验收（均未游戏实机验证）。M1-C 整体仍在进行中：M1-C-1 已验收（代码 `4774775`，未实机）；当前处于 **M1-C-2 准备阶段**（准备包已完成，正式执行未获授权）；M1-C-3 只读探查未执行，M1-C-4 未开始。下一阶段不是 M2，不做顾客、对话、日程或伦警官剧情。**

**门禁状态（2026-12-26，M1-C-1 第二轮审查与纯文档修订后）**：
- **M1-A rev2（`0b6ad2c`）**：ChatGPT 代码审查通过、创作者验收通过；离线 401 PASS / 0 FAIL；未实机。
- **M1-B-1（`1cfa80d`）/ M1-B-2（`15056b7`）/ M1-B-3（`fe04d4f`）**：均已通过 ChatGPT 代码审查与创作者正式验收（M1-B-3 验收日期 2026-12-26）；最新 M1-B 离线 920 PASS / 0 FAIL、编译 0 警告 0 错误；未部署、未实机。
- **M1-C-1（初版 `5e102d0` → 修订 `4774775`）**：创作者 2026-12-26 明确批准 M1-C-1 开始编码并裁定 D-C-3～D-C-8、正式采纳 R2；初版 `5e102d0` 已提交（1120 PASS / 0 FAIL）；**ChatGPT 第一轮代码审查结论“暂不通过”（R5 测试模式门禁、R6 文档状态统一）**；小D完成 R5/R6 修订并提交 `4774775`：MOD 与测试工程 0 警告 0 错误、离线 **1161 PASS / FAIL 0**（原 1120 保留 + 第 26 组 41）、报告 `tests/reports/m1-c/`。**第二轮审查（2026-12-26）：R5 测试模式门禁代码审查通过；指出上次报告声称 R6 文档已同步而实际未落库，本次 rev5 纯文档修订已补齐文档同步；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未启动游戏、未接触存档；游戏实机验证：否；部署：否。** 材料：代码提交 `4774775724aff32208444e90741e0cc4b456c8b6`、`tests/reports/m1-c/`、方案 rev5 同步记录。
- **M1-C-2**：尚未开始，**未获部署/实机授权**，须 M1-C-1 通过审查与验收后由创作者另行批准，并按 D-C-4 关闭自动保存/暂停 Steam 云同步、按 D-C-5 由创作者亲自操作实机（ChatGPT 提供逐步清单，小D负责代码与报告）。
- **M1-C-3**：`OnHandlingNightlyServicesLate` 只读探查仅设计获准，**执行须另行批准**；不调用 `TrySave`、不写 `modData`、不实现自动保存。
- **M2 及后续**：未开始，禁止提前开发。
- **未验证事项**：真实存档读写、生命周期钩子实机时序、磁盘持久化（保存→退出→重启→重载）、F9 真实面板交互（含 21 按钮、启用/关闭测试模式、默认拒绝与自动关闭）、`Main.TryWriteRawForTest` 独立门禁/固定载荷复核、多 MOD 实机隔离（D-04）、`Has/Get` 抛异常与成功读到 null 的 `BadLocked`（实机不可安全构造，仅离线覆盖）均**尚未实机验证**；离线测试通过不等于实机验证。


### 10.2 M1-B 任务范围（三批均已完成编码、ChatGPT 代码审查与创作者验收；M1-B-3 最新 `fe04d4f` 于 2026-12-26 验收；M1-C 尚未开始）

- **任务目标**：
  1. 实现 `LunStateCodec`：§5.1 全部字段 JSON 序列化 / 反序列化；默认值完整；缺失字段取默认（不视坏档）；非法 JSON / 超范围 / 非法枚举 / 未知 schema / 越界步长非法等返回失败且不修改输入；包含 M1-A rev2 新字段校验（`lastExposureTickDay >= 0`、`pendingAddictionReduction >= 0`、`visit.reductionItemIds` 非 null、元素非空）以及顶层 `lowPotencyFeedbackPending`（bool，默认 false；旧档缺省 false；**仅字段与编解码，不实现购买触发 / 来访反馈 / 清理逻辑，属 M4**）。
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
  - 不启用未经实机验证的自动保存；`OnHandlingNightlyServicesLate` 自动保存若无法证明安全，只保留 F9 手动保存；**M1-C 实机验证前不得贸然启用自动保存**。
  - `OnDisable` 不自动写档；**旧存档回调不能写入新存档**；坏档必须保留原文、禁止自动覆盖，只有用户二次确认强制重置才允许覆盖。
  - M1-B 不得提前实现 M2 的顾客、对话、日程和剧情功能。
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
  - M1-A rev2：**已完成**——ChatGPT 独立代码审查通过；创作者正式验收通过；离线测试 401 PASS / 0 FAIL；未实机验证；未扩大到 M2。
  - M1-B：**已完成（2026-12-26）**——M1-B-1/2/3 均通过 ChatGPT 代码审查与创作者验收；最新 M1-B-3 `fe04d4f` 离线 920 PASS / 0 FAIL、编译 0 警告 0 错误；未接触正式存档、未提前部署；**尚未实机验证**。
  - M1-C（之后）：独立测试档实机验证保存 / 读取 / 新游戏 / 换档 / 坏档 / F9 面板 / 强制重置日志 / `mod-scan` 全部通过，更新 `tests/test-log.md`，才可标记 M1 完成并申请进入下一阶段。

---

## 11. 文档更新记录

| 日期 | 更新原因 | 更新内容 | 对应 commit |
|---|---|---|---|
| 2026-12-24 | 创作者要求建立长期项目交接文档，作为 ChatGPT 每次新聊天恢复上下文的权威入口 | 首次创建 `docs/PROJECT-HANDOFF.md`：记录项目基本信息、创作理念、2026-12-24 已确认的成瘾 / 奥克莫吸 / tick 规则、当前阶段（M1-A rev2 待审查验收、M1-B 为下一实施批次）、代码基线 `0b6ad2c` 的真实审查状态、已完成 / 未完成、风险、决定历史、下一步 M1-B 范围与验收、文档冲突标记 | 本文件首次提交（文档单独提交；代码基线 `0b6ad2c`；提交 SHA 见 Git 历史对 `docs/PROJECT-HANDOFF.md` 的首次提交） |
| 2026-12-24 | 创作者正式确认购买物品分类与成瘾度判定规则（烟、酒非成瘾品；「止痛药」为剧情暗语、非独立物品 ID；仅实际成交且符合成瘾品判定规则的物品触发购买 +1） | 新增 §3.1 并顺延旧 §3.1–§3.7 为 §3.2–§3.8；在 §3.2 购买环节、§3.6 购买摘要、§9.2（新增 D-56）、§9.3（撤回记录）同步；同步仓库规格（F-14/F-16/F-17、§4.1、§5.1、U-14/U-21、Q-13、T-12）、`variables.md`、`decisions.md`（D-16/D-17/D-18/D-56、撤回表）、`len.md`、`story-flow.html` 相关文字、根目录副本；附录 B 第 4 条冲突已随 `decisions.md` 头部更新消解；**仅文档，未改 `.cs`、未部署、未实机验证** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | 创作者正式确认购买机制与药物检测规则（常规止痛药池 4 件、特殊购买 2 件、化学成品真实纯度检测与固定范围、成型机原液规则、欣快度≥1000 成瘾与低药效反馈、毒性≥750 死亡、奥克莫吸三条件、移除掺药水）；并要求检查现有资料/技术 API | 重写 §3.1，更新 §3.2–§3.4、§3.6、§3.8、§4 现状备注、§5.1 基线备注、§7.2–§7.4、§8（#5、#12–#14）、§9.2（新增 D-57–D-60）、§9.3（新增撤回 4 条）、§11；同步规格（F-14–F-17B、§4.1、§5.1、U-14、U-19/U-20/U-21、Q-13–Q-16、T-12–T-16、M4/M11）、variables.md、decisions.md（D-57–D-60）、len.md、story-flow.html 规则摘要、test-log T-14、CHANGELOG；根目录副本同步。**仅文档：未改 `.cs`、未编译/测试/部署/实机、未接触存档；M1-A rev2 仍待审查验收，M1-B 未开始** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | 创作者正式确认成瘾度每周总增加上限 +2（D-61），并整理 T-16 待确认清单、修正附录 A 过时表述 | 新增 D-61；更新 §3.1、§3.2、§3.8、§4 现状备注、§5.1 备注、§7.3、§8（#12–#13）、§9.2（D-51/D-53 注记、新增 D-61）、§9.3（撤回 +3）、§11；同步规格（顶部注记、F-17/F-29、§5.1 规则与 9 条测试用例、U-14/U-20/U-21、Q-12/Q-13/Q-16、T-16、M1 表）、`variables.md`、`decisions.md`（D-20/D-51/D-53/D-56/D-58 注记、新增 D-61、撤回表）、`len.md`、`story-flow.html`、`tests/test-log.md` T-17、`CHANGELOG.md`、两份 M1 计划加 D-61 历史注记（不改旧记录）；根目录工作副本同步。**仅文档：未改 `.cs`、未编译/测试/部署/实机、未接触存档；M1-A rev2 仍待审查验收，M1-B 未开始** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | 创作者正式验收 M1-A rev2；最终交接文档补全与一致性检查（新窗口交接准备） | 同步 M1-A rev2 正式验收状态（ChatGPT 独立代码审查通过、创作者验收通过、小D报告编译 0 警告 0 错误与离线 401 PASS / 0 FAIL、未实机验证）；新增 §3.9 未确认构想；更新 §1、§4、§5.1–§5.3、§6、§7.1–§7.2、§8（#9、#15）、§10.1–§10.2、§11、附录 A/B；同步 `README.md`、规格状态行、`m1-implementation-plan.md` 状态、`project-plan.md` 现状表、`src/PlotExpansion/README.md`、`CHANGELOG.md`；补全 `docs/HANDOFF-小D.md`（验收状态、M1-B 边界、未确认构想、互相链接、新窗口启动清单）。**仅文档：未改任何 `.cs`、未编译/测试/部署/启动游戏/接触存档；M1-B 尚未开始** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | 澄清 `lowPotencyFeedbackPending` 的 M1-B 数据结构归属（核对正式规格 / M1-B 计划 / 变量表；仅文档） | 在 §7.2、§7.4、§8 D-58、§10.2、附录 B 明确：M1-B 仅将该顶层 bool 字段纳入 `LunState` / `LunStateCodec`（默认 false，旧档缺省 false，仅字段与编解码），**不实现**购买触发、下次来访反馈台词与清理（属 M4）；同步 `docs/HANDOFF-小D.md`（§3.2、§4.3、§9 已澄清非冲突、§10.1、§12、§13）。**未改 `.cs` / 测试 / 规格正文，未编译 / 测试 / 部署 / 实机；无待创作者决定的冲突** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B 实施前技术核查与详细实施方案（仅文档，待审查；未改代码） | 新增 `docs/plans/m1-b-pre-implementation-review.md`：当前代码/环境与规格 §5.1 差异（缺顶层 `lowPotencyFeedbackPending`）；`Assembly-CSharp.dll` 反汇编证据（ModHelper 存档 API、`PlayerStore.Instance` 懒创建与 `HasInstance`/`ResetData`、`runID` 于 `InitialSave` 才生成、`OnNewGameStarted` 早于 `InitialSave`、LoadGame/EndNight 钩子顺序、`SafeInvoke` 逐处理器捕获）；模块设计 A–E、文件清单、离线测试组 1–21、风险与分批建议；Q1–Q7 列为待创作者确认。同步 §10.1 提示、本文档 §11、`docs/HANDOFF-小D.md` §10.1、`docs/plans/m1-implementation-plan.md` 顶部、`CHANGELOG.md`。**仅文档：未改 `.cs`/测试/工程配置，未编译/测试/部署/启动游戏/接触存档；M1-B 尚未开始、未获编码批准** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B 方案第二轮修订（按 Q1–Q7 审查意见 + MOD 存档隔离 / ES3 读档取证；仅文档） | 重写 `docs/plans/m1-b-pre-implementation-review.md`（rev2）：Q1 未知字段/未知 schema fail-closed；Q2 逐字段 A/B/C 校验表（`pendingAddictionDelta` ≥0 不设 2 上限、`contrabandTotal` 无上限、`visit.phase` 依 U-05 为 `buy`/`nearness`+空串、`pendingReport.weekday` 仅整数待定）；`ModHelper` 隔离取证（`modId + ":" + key`、共享 `PlayerStore.modData` 字典、按前缀枚举/清理、无访问控制；建议不加 JSON `modId` 字段）；ES3 读档取证（`WriteSlotFile` 存 `"playerStore"`；`LoadInto` 在 Init 后、Early 前；采用 `OnGameLoadedNormal`，M1-C 仍需实测；不得以 `HasModData==false` 判新档）；Q6 事务式 `TryMutate(token, ...)`；Q7 测试工程引用本机 DLL 方案；同步 §10.1 提示、本文档 §11、`docs/HANDOFF-小D.md` §10.1、`CHANGELOG.md`。**仅文档：未改 `.cs`/测试/工程配置，未编译/测试/部署/启动游戏/接触存档；M1-B 尚未开始、未获编码批准** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B 方案第三轮定点修订（按 `4f2a344` 审查 R1–R3；仅文档） | `pendingAddictionDelta` 校验改 `0–3`（B：三源各 +1，单次来访临时记录最多 3；不限 2 不允许 99；D-61 周 ≤+2 归结算层）；新增 §4.1.1 `Newtonsoft.Json 13.0.0.0` 严格解析保证（元数据证据：`DuplicatePropertyNameHandling.Error`、`CommentHandling` 仅 Ignore/Load、`JsonToken.Comment=5`；`StrictJsonText` 严文法 + `JsonTextReader`/`JsonLoadSettings` 纵深防御 + 字段校验；重复键/注释/尾随逗号/根后内容独立测试 A-09a–e）；`visit.reductionItemIds` 重复 ID 直接拒绝（B，D-52/D-55，测试 A-17）；审查接受 `patrolOpp7` 仅 `"disabled"`、不新增 JSON `modId`；`pendingReport.weekday` 仍仅整数待定等项保留；同步 `CHANGELOG.md`、`docs/HANDOFF-小D.md`。**仅文档：未改 `.cs`/测试/工程配置，未编译/测试/部署/启动游戏/接触存档；M1-B 尚未开始、未获编码批准** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B 方案第四轮文档澄清（基线更新 + `TrySave` 持久化语义；仅文档） | 方案头部/§0 基线更新为 `6f84724`（代码基线仍 `0b6ad2c`）；§5.3 明确 `ModHelper.SetModData` 仅写 `PlayerStore.modData` 内存（void）、落盘归游戏 `PlayerStore.SaveGame()`/`WriteSlotFile`；`TrySave=true`/`Dirty=false` 不证明磁盘写入；M1-C 实机验证“保存→退出→重加载”；新增测试 C-14、更新 §7/§8/§9/§10 报告口径（不得把内存写入写成磁盘保存成功）；R1–R3 未改；同步 `CHANGELOG.md`、`docs/HANDOFF-小D.md`。**仅文档：未改 `.cs`/测试/工程配置，未编译/测试/部署/启动游戏/接触存档；M1-B 尚未开始、未获编码批准** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B-1 编码（模型 + JSON 编解码 + 工程引用 + A 组离线测试） | 创作者/ChatGPT 批准进入 M1-B 后完成第一批：`LunState.cs` 新增 `LowPotencyFeedbackPending`、全属性 `[JsonProperty]`、仅修两处旧注释；新增 `Core/LunStateCodec.cs`（`StrictJsonText` 严文法 + `JsonTextReader`/`JsonLoadSettings{CommentHandling=Load,DuplicatePropertyNameHandling=Error}` + 字段校验；缺失取默认、显式 null 仅 5 个可空对象、未知字段/未知 schema 拒绝；`pendingAddictionDelta` 0–3；`reductionItemIds` 重复拒绝）；两工程引用游戏 `Managed\Newtonsoft.Json.dll`（MOD `Private=false`，测试 `Private=true` 仅复制到忽略的 bin）；测试保留原 401 条 + 新增 A 组 286 条。**结果：MOD/测试工程编译 0 警告 0 错误；离线测试 PASS 687 / FAIL 0**；报告 `tests/reports/m1-b-1/`。未改 `LunRules.cs`/`Main.cs`/`DebugPanel.cs`/`manifest.xml`；未部署、未启动游戏、未接触存档；**无真实存档/落盘验证**；M1-B-2/3 未开始；待审查验收 | 本次代码提交（SHA 见 Git 历史） |
| 2026-12-25 | M1-B-2 编码（会话守卫 `SaveSessionGuard` + G 组纯守卫离线测试） | 创作者验收 M1-B-1 后批准进入 M1-B-2：新增 `Core/SaveSessionGuard.cs`（`SaveSessionToken` 不可变；`SaveSessionGuard` 代次单调 +1，`IsCurrent`/`TryValidate` 校验令牌非空/活动会话/代次/令牌 store 与当前会话/令牌 runID 与当前会话/传入 store 引用/传入 runID（Ordinal，null 按空串），拒绝原因固定常量）；测试工程链接该文件，保留原 401 + A 组 286，新增守卫 G 组 102 条（签发、失效、重复事件、空 runID 过渡、换档、回主菜单、延迟旧回调拒绝、七类原因）。**结果：MOD/测试工程编译 0 警告 0 错误；离线测试 PASS 789 / FAIL 0**；报告 `tests/reports/m1-b-2/`。未改 `Main.cs`/`LunRules.cs`/`DebugPanel.cs`/`LunState.cs`/`LunStateCodec.cs`/`manifest.xml`；未接生命周期钩子、未实现 `LunStateService`（M1-B-3 未开始）；未部署、未启动游戏、未接触存档；**无真实存档/落盘/钩子验证（M1-C）**；待审查验收 | 本次代码提交（SHA 见 Git 历史） |
| 2026-12-25 晚 | 交接文档状态同步（仅文档，未改代码） | 代码基线更新为 `15056b7`（M1-B-2）；阶段改为 **M1-B 进行中**；明确 **M1-B-1（`1cfa80d`）创作者验收通过**、**M1-B-2（`15056b7`）编码完成待 ChatGPT 审查和创作者验收**、**M1-B-3 尚未开始、M1-C 尚未开始**；保留真实存档、生命周期钩子与磁盘持久化尚未实机验证说明；更新 §1、§4、§5.1–§5.3、§7.1–§7.2、§8、§10.1–§10.2、附录 A/B；同步 `docs/HANDOFF-小D.md`、`CHANGELOG.md`。**仅文档：未改任何 `.cs`/测试/工程配置，未编译/测试/部署/实机** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-25 晚 | M1-B-3 编码（`LunStateService`、`Main.cs` 适配与 2 钩子接线、S 组 110 条离线测试） | 新增 `src/PlotExpansion/LunStateService.cs`（`ISaveBackend`、`LunStateLoadStatus`、`LunStateService`：读档/坏档锁定保留原文、新游戏默认状态、空 `runID` 自动重签、令牌校验、只读副本、事务式 `TryMutate`、`TrySave` 仅写内存 `modData` 口径、`Shutdown` 不写档；公开入口不抛异常、无强制重置入口）；修改 `Main.cs`（`ModHelperSaveBackend`、服务创建、仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`（`OnEnable` 防重复、`OnDisable` 先 `Shutdown` 再退订）、`HasInstance` 取 store、处理器内部 try/catch）；测试工程链接服务源码并新增 `FakeSaveBackend`/`ServiceContext` 与第 16–19 组共 110 条（B/C/D 服务级、C-14 持久化口径、D-01–D-03 命名空间隔离模拟）。**结果：MOD/测试工程编译 0 警告 0 错误；离线测试 PASS 899 / FAIL 0**；报告 `tests/reports/m1-b-3/`。未改 `LunRules.cs`/`DebugPanel.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`PlotExpansion.csproj`/`manifest.xml`；未部署、未启动游戏、未接触存档；**真实存档、生命周期钩子与磁盘持久化未实机验证（M1-C）；D-04 多 MOD 实机隔离未验证**；待 ChatGPT 审查和创作者验收 | 本次代码提交（`7611fc7`） |
| 2026-12-25 晚 | M1-B-3 审查修订（删除公开 `State` 属性；同步交接状态） | 按对 `7611fc7` 的审查意见：`LunStateService` 删除公开 `State` 属性（正式状态 `state` 仅私有字段），外部读取只能经 `TryCopyState` 取得独立副本、修改必须经 `TryMutate`；`tests/Program.cs` 原 38 处服务 `State` 读取改走 `ReadServiceState`→`TryCopyState` 副本，新增第 20 组 S-40–S-42 共 10 条（反射核查公开属性/字段/方法不暴露 `LunState`、`TryCopyState` 为 out 副本受控读取、`SaveSessionToken`/`LunStateCodec` 不携带正式状态、改副本不影响正式状态、无令牌/坏档锁定拒绝）；同步更新 `tests/reports/m1-b-3/`、`CHANGELOG.md`。**结果：MOD/测试工程 0 警告 0 错误；离线测试 PASS 909 / FAIL 0**；未改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`Main.cs`/`DebugPanel.cs`/工程配置/`manifest.xml`；未部署、未启动游戏、未接触存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。同步记录：M1-B-1、M1-B-2 创作者验收通过；M1-B-3 修订后等待代码审查和创作者验收 | 代码修订 `d1a63bd`；文档同步见 Git 历史 |
| 2026-12-25 晚 | M1-B-3 二次审查修订（`TryMutate` 提交对象引用泄漏；同步交接状态） | 按对 `d1a63bd` 的审查意见：`LunStateService.TryMutate` 保留克隆→委托修改→完整校验流程；校验通过后经 `LunStateCodec.TryDeserialize(validatedJson, ...)` 再创建独立提交对象赋给正式 `state`，不再直接赋值传入外部委托的 `working` 引用，外部保存的 `working` 及其 `Visit`/`Opps`/`Opp`/`StashDeliveries`/`PendingReport` 引用后续修改不影响正式状态；失败回滚、`Dirty`、日志口径不变。`Program.cs` 保留原 909 条，新增第 21 组 `TestServiceMutateReferenceLeak` S-50–S-53 共 5 条。**结果：MOD/测试工程 0 警告 0 错误；离线测试 PASS 914 / FAIL 0**；未改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`Main.cs`/`DebugPanel.cs`/工程配置/`manifest.xml`；未部署、未启动游戏、未接触存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。同步更新 `tests/reports/m1-b-3/`、`CHANGELOG.md`；M1-B-1、M1-B-2 验收状态不变；M1-B-3 二次修订后等待代码审查和创作者验收 | 代码修订 `74598d3`；文档同步见 Git 历史 |
| 2026-12-25 晚 | M1-B-3 三次审查修订（`TryMutate` 提交前复核会话/状态，防委托内生命周期变化与重入；同步交接状态） | 按对 `74598d3` 的审查意见：`LunStateService.TryMutate` 保留克隆→委托修改→完整校验→独立提交对象流程，新增 `TryVerifyCommitPreconditions` 提交前复核：服务仍 active、当前 store 引用与开始时一致、当前 runID 与开始时一致、原令牌 `guard.TryValidate` 仍有效、状态仍 Loaded 且非 BadLocked、内部正式 state 仍与开始时捕获的对象引用相同；任一失败返回 false、不提交外层 working、不修改当前状态/Dirty、不写存储并返回明确原因。重入语义：内层 `TryMutate` 可正常提交，内层成功后外层因状态引用变化被拒；内层失败未替换状态时外层可继续提交。`Program.cs` 保留原 914 条，新增第 22 组 `TestServiceMutateReentrancyAndLifecycleGuards` S-60–S-65 共 6 条。**结果：MOD/测试工程 0 警告 0 错误；离线测试 PASS 920 / FAIL 0**；未改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`Main.cs`/`DebugPanel.cs`/工程配置/`manifest.xml`；未部署、未启动游戏、未接触存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。同步更新 `tests/reports/m1-b-3/`、`CHANGELOG.md`；M1-B-1、M1-B-2 验收状态不变；M1-B-3 三次修订后等待代码审查和创作者验收 | 代码修订 `fe04d4f`；文档同步见 Git 历史 |
| 2026-12-26 凌晨 | M1-B-3 通过 ChatGPT 代码审查并由创作者正式验收；纯文档同步（为 M1-C 做准备） | 记录 M1-A rev2、M1-B-1（`1cfa80d`）、M1-B-2（`15056b7`）均 ChatGPT 代码审查通过并创作者验收通过；M1-B-3 最新提交 `fe04d4f` 于 2026-12-26 通过 ChatGPT 代码审查并由创作者正式验收（离线 920 PASS / 0 FAIL，MOD 与测试工程 0 警告 0 错误）；**M1-B 已完成代码实现、审查和创作者验收，但尚未游戏实机验证**；**M1-C 尚未开始（下一阶段 F9 调试面板完善、部署、独立测试存档实机验证）**；**M2 及后续未开始、禁止提前开发**；代码基线 `fe04d4f`；更新 §1、§4、§5.1–§5.3、§6、§7.1–§7.2、§8、§9.2、§10.1–§10.2、§11、附录 A，并同步 `docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md` 状态注记与 `CHANGELOG.md`；**仅文档：未改任何 `.cs`/测试/工程配置，未编译/部署/启动游戏/接触存档** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-26 | M1-C 实施前技术调查与详细实施方案（仅文档，待审查；未改代码） | 新增 `docs/plans/m1-c-implementation-plan.md`：只读反编译核查 F9 官方 API（`ModHelper.AddDebugPanel/AddDebugFunction/RemoveDebugFunctions`、`CustomUIDebugPanel` 分类/面板/回调异常/卸载、`DevTools`/`dev.txt`）；核对现状 `DebugPanel.cs`（M0 三按钮）、`Main.cs`（仅两钩子、无自动保存/无重置入口）、`LunStateService.cs`、`ModHelperSaveBackend`（内存 `modData`、void、落盘靠 `SaveGame`）、生命周期（读档/新游戏/结束一天/停用）；`OnHandlingNightlyServicesLate` 专项调查（仅 `EndNight` 内、早于 `BeginDay` 的 `dayCounter++` 与 `SaveGame`；game over 不保存；静态推断待实机，建议首批不启用自动保存、另列可选 M1-C-3）；独立测试存档目录 `AppData\LocalLow\Questing Goose Studio\Probably Stolen` 与整目录备份/还原/SHA256 流程；设计（F9 4 分类、`TryForceReset` 契约、两击确认、日志口径、不得绕过服务）；分批 M1-C-1～M1-C-4 与验收标准；场景 T-C-01～T-C-23；8 项待创作者决定项。**仅文档：未改 `.cs`/测试/工程配置/`manifest.xml`/游戏文件，未编译/测试/部署/启动游戏/接触存档；M1-C 尚未开始、未获编码批准**；同步 `CHANGELOG.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md` 提示 | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-26 | M1-C 方案 rev2：记录创作者三项决定并修订方案（仅文档，待审查；未改代码） | 按创作者决定修订 `docs/plans/m1-c-implementation-plan.md`：**D-C-1=B** 只读探查 `OnHandlingNightlyServicesLate`（新增 M1-C-3 设计；只记录触发日期/服务状态/Dirty/生命周期，不调用 `TrySave`、不写 `modData`、不改原版保存流程、无自动保存；探查后独立报告，自动保存待创作者另行决定；仅批准设计不批准订阅/编码）；**D-C-2=B** `TryForceReset` 允许 `Loaded`+`BadLocked`、目标默认状态 JSON（经 `LunStateCodec`）、重置前强制快照（建议快照键写入+读回校验，快照失败即拒绝重置）、日志记录时间/原状态/存档身份/原文/结果、成功换发新令牌且 `Dirty=false`（内存提交语义）、`NotLoaded`/未活动/Shutdown/旧令牌/旧 store/旧 runID 拒绝；**Dirty 重读=B** 仅读当前内存 `modData`（不读磁盘），`Dirty=false` 直接读取、`Dirty=true` 同按钮限时两次点击确认并绑定令牌/存档对象/runID，超时/其他按钮/换档/新游戏/重新加载/Shutdown 取消且不改状态/Dirty/存储；同步 §0–§9、风险 R-16–R-22、分批 M1-C-1~M1-C-4、离线 S-70–S-105、实机 T-C-01～T-C-34、待定 D-C-3～D-C-8。**结果：仅文档更新；未改任何 `.cs`/测试/工程配置/`manifest.xml`/游戏文件；未编译/测试/部署/启动游戏/读取或修改存档；M1-C 尚未开始、未获编码/部署/实机批准；未订阅夜切钩子、未实现自动保存** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-26 | M1-C 方案 rev3：按审查意见 R1–R4 修订（仅文档，待审查；未改代码） | 按对 rev2 的审查意见修订 `docs/plans/m1-c-implementation-plan.md`：**R1** `BadLocked` 原始 JSON 未必可用——`Has/Get` 异常导致 `BadLocked` 须先只读重试读取确认三态（键不存在/成功读到 null/具体字符串；建议只读 `RawTextPresence` 全路径维护），重试失败拒绝、保持 `BadLocked`/原文信息/`LoadError`/`Dirty`/令牌且不写状态键；快照三态明确区分；**R2（小D建议、非创作者决定）** `Loaded+Dirty=true` 强制重置双段快照（存储原文段 + 内存状态序列化段，分段标记；内存序列化失败拒绝）；**R3** 修正 S-105：`OnGameLoadedNormal()` 无参，分别测试无存档对象/`Shutdown` 后/无有效令牌入口拒绝；**R4** 同步 §0、§2.4/§2.8–§2.10、§3.3/§3.7、§4、§5.1（S-70–S-89、S-90–S-97、S-100–S-105）、§5.3（T-C-23～T-C-28 等）、§6.2（S-C-7–S-C-9）、风险 R-23–R-26 与文档状态；三项创作者决定原样保留。**结果：仅文档更新；未改任何 `.cs`/测试/工程配置/`manifest.xml`/游戏文件；未编译/测试/部署/启动游戏/读取或修改存档；M1-C 尚未开始、未获编码/部署/实机批准；未订阅夜切钩子、未实现自动保存** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-26 | M1-C-1 获创作者批准并实施：记录 D-C-3～D-C-8 裁定与 R2 正式采纳；M1-C-1 代码/测试/报告提交并同步交接文档 | 创作者 2026-12-26 明确批准 M1-C-1 开始编码，并裁定 D-C-3（确认窗口统一 15 秒）、D-C-4（实机前关闭自动保存并暂停 Steam 云同步）、D-C-5（创作者亲自操作实机、ChatGPT 给逐步清单、小D负责代码与报告）、D-C-6（规则自检仅当前已验收规则、不含 D-61）、D-C-7（坏档注入仅一个固定非法载荷按钮）、D-C-8（版本保持 `0.1.0`）；正式采纳 R2 双段快照。`docs/plans/m1-c-implementation-plan.md` 更新为 rev4。**M1-C-1 实施（代码提交 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`；小D报告完成并提交；未部署、未实机）**：新增 `Core/PanelActionConfirm.cs`；`LunStateService.cs` 新增 `PreResetSnapshotKey`/`PreResetSnapshotPrefix`/`LunRawTextPresence`/只读 `RawTextPresence` 与受控 `TryForceReset`；`DebugPanel.cs` 重写为 M1 四分类面板；`Main.cs` 先建服务再建面板并新增受控测试写入委托；测试工程链接新文件并新增第 23–25 组 200 条，原 920 条保留 PASS（S-06 适配唯一受控 `TryForceReset`）；**编译 0 警告 0 错误；离线 1120 PASS / FAIL 0、退出码 0；报告 `tests/reports/m1-c/`**。未修改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`manifest.xml`（仍 `0.1.0`）/游戏文件/存档；未部署、未启动游戏、未订阅夜切钩子、未实现自动保存。**状态：小D报告完成并提交；ChatGPT 代码审查未（待审查）；创作者验收未；实机验证否；M1-C-2 尚未获部署/实机授权。** | 代码提交 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`；文档同步提交见 Git 历史 |
| 2026-12-26 | M1-C-1 第一轮审查修订 R5/R6（代码 + 测试 + 报告 + 文档同步） | ChatGPT 第一轮审查 `5e102d0` 结论“暂不通过”：R5 破坏性 F9 操作缺真正测试模式门禁；R6 方案文档状态未统一。修订：新增 `src/PlotExpansion/Core/TestModeGate.cs`（默认关闭、仅内存不持久化、`TryEnable/TryAuthorize/TryAuthorizeTestWrite/Disable`、`ApprovedBadPayload={"schema":1,"favor":-1}`、`IsApprovedPayload`；绑定 store 引用/runID/slotId/令牌引用与代次；任一不一致自动关闭）；`PanelActionConfirm` 新增 `EnableTestMode`；`LunStateService` 构造强制注入门禁（null 抛异常）、新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功后/`Shutdown` 自动关闭门禁、`TryForceReset` 写前门禁复核（拒绝零后端调用、既有状态/R1/R2 快照语义未改）；`DebugPanel` 测试分类新增“启用测试模式（两击确认）”“关闭测试模式（立即生效）”（共 21 按钮），强制重置/坏档注入武装前与执行前检查门禁；`Main.TryWriteRawForTest` 独立复核活动/存档对象/当前令牌/门禁/固定载荷/`Loaded` 后写常量；测试链接 `TestModeGate.cs`、`ServiceContext` 注入门禁、S-70–S-89 共 37 处夹具显式启用门禁（未改断言）、新增第 26 组 `TestTestModeGate` 41 条（S-110–S-121）；**两工程编译 0 警告 0 错误、离线 1161 PASS / 0 FAIL、退出码 0**；报告与原始输出更新于 `tests/reports/m1-c/`；方案统一 rev4 并清理矛盾旧状态，同步本文件、`HANDOFF-小D.md`、`CHANGELOG.md`。未改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`PlotExpansion.csproj`/`manifest.xml`（仍 `0.1.0`）/游戏文件/存档；未部署、未启动游戏、未订阅夜切钩子、未实现自动保存。**当轮状态：小D报告完成并提交（修订）；ChatGPT 第一轮审查暂不通过（当轮记录；后续第二轮审查确认 R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐）；创作者验收：已通过（2026-12-26）；实机验证：否；M1-C-2 尚未获部署/实机授权；M1-C-3 仅设计获准、执行须另行批准。**（后续第二轮审查：R5 代码审查通过；R6 文档同步由 rev5 补齐，见下一行） | 代码提交 `4774775724aff32208444e90741e0cc4b456c8b6`；文档同步提交见 Git 历史 |
| 2026-12-26 | M1-C-1 第二轮审查与 R6 文档同步纯文档修订（rev5；仅文档，未改代码） | ChatGPT 第二轮审查 `4774775`：确认 **R5 测试模式门禁代码审查通过**（已检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径；默认关闭、仅内存、15 秒双击人工启用、绑定 store/runID/slotId/令牌引用与代次、写入路径独立复核、固定载荷 `{"schema":1,"favor":-1}`、41 条门禁测试、原 1120 条保留且总计 1161 PASS / 0 FAIL、两工程 0 警告 0 错误）；指出上次报告声称 R6 文档已同步但实际文件未落库。本次纯文档修订：`docs/plans/m1-c-implementation-plan.md` 更新为 **rev5**（记录 R5 通过、默认关闭门禁/人工启用/固定载荷、1161 PASS/0 FAIL、两工程 0 警告 0 错误、`Main`/真实 F9 交互待实机验证）；同步 `docs/PROJECT-HANDOFF.md`（代码基线完整 SHA `4774775724aff32208444e90741e0cc4b456c8b6`、1161 PASS、R5 代码审查通过、创作者已正式验收（2026-12-26）、M1-C-2 仍未获部署/实机授权）、`docs/HANDOFF-小D.md`、`CHANGELOG.md`。**仅文档：未改任何 `.cs`/测试/工程配置/游戏文件；未编译、未运行测试、未部署、未启动游戏、未接触存档** | 本次文档提交（SHA 见 Git 历史） |
| 2026-12-26 | M1-C-1 创作者正式验收确认与 M1-C-2 准备包（仅准备材料与文档；未改代码/未部署/未实机） | 确认 M1-C-1（`4774775724aff32208444e90741e0cc4b456c8b6`）已通过 ChatGPT 代码审查与创作者正式验收（`3eddbe7` 验收前文档口径已更正）；M1-C-2 准备包：候选部署包 `deploy/m1-c-2/`（固定 `SourceRevisionId` 重建，SHA256 `d0f8ec84...`、manifest `0.1.0`）、`scripts/m1-c-2/` 备份/恢复/模拟测试脚本（T1–T19、50 断言在 `%TEMP%` 独立临时目录通过，未碰真实存档）、33 用例手册 `docs/plans/m1-c-2-test-manual.md`、方案 rev6、两份交接与 CHANGELOG。**未部署、未启动游戏、未访问/备份/恢复真实存档；M1-C-2 未获正式执行授权；自动保存未批准；M1-C-3 未执行** | 本次准备提交（SHA 见 Git 历史） | **（历史：r1 准备包，候选 d0f8ec84/50 断言已被 r2 取代，见下行）**
| 2026-12-26 | M1-C-2 准备包审查修订 r2（仅脚本/候选包/手册/报告/文档；未改 `.cs`/未部署/未实机/未授权） | ① 候选 DLL 哈希调查：旧报告 `fbb7d911...`/`a7b88441...` 构建早于提交、未固定元数据、旧产物缺失（证据缺口如实记录）；r1 `d0f8ec84...` 依赖文档 HEAD 作废；唯一候选改定 `033b4a72...`（固定 SourceRevisionId + `EnableSourceLink=false`，`033b4a72` 重复构建一致，元数据 1.0.0.0 / 1.0.0+4774775...，无文档 HEAD/SourceLink 残留）；② 备份/恢复脚本根目录重解析点默认拒绝，`SafetyRoot` 必填；恢复 EXTRA 总数/WILL BE DELETED 警告/删除前再警告；③ 手册去除本机绝对路径改占位符、加路径核对规则；④ 模拟测试 60 PASS / 0 FAIL / 1 SKIP（T20/T21 Junction 源根/目标根拒绝各 4 断言、T23 缺 SafetyRoot 拒绝 2 断言；T22 SymbolicLink 因权限 SKIP）；⑤ 方案 rev7、准备报告 r2、调查记录、手册、交接文档、CHANGELOG、test-log 同步。**M1-C-1 验收事实不变；M1-C-2 仍未获正式执行授权；自动保存未批准；M1-C-3 未执行** | 本次 r2 修订提交（SHA 见 Git 历史与交付汇报） |
| 2026-12-26 | M1-C-2 准备包 r3（子目录 Junction 递归枚举核查与脚本加固；仅准备脚本/测试/文档；未改代码/未部署/未实机/未授权） | ① PS 5.1 探针实测（`5.1.26100.10248`）：`Get-ChildItem -Recurse -Force -Directory/-File` 遇子目录 Junction 仅返回 Junction 自身/源文件，未进入外部目标；显式传入 Junction 路径可访问目标（原始输出 `tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`、分析 `ps51-subdir-junction-analysis.md`）；② 原 `Get-Manifest` 不检查子目录重解析点且备份先建目录后读清单，不算显式保证；两脚本新增 `Get-SafeTree` 显式栈式逐层遍历（不用 `-Recurse`），子项进入/读取/复制前检查 `ReparsePoint` 即拒绝，`Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 全部改用；备份先完成源树遍历再创建备份目录；③ 模拟新增 T24（备份源树子目录 Junction 拒绝，8 断言）与 T25（恢复目标树子目录 Junction 拒绝，5 断言），全量 **73 PASS / 0 FAIL / 1 SKIP（T22 SymbolicLink 权限不足）**；临时根与测试 Junction 非递归清理；④ 手册 r3 新增目录树内部重解析点拒绝条款；准备报告 r3、方案 rev8、`CHANGELOG.md`、`tests/test-log.md`、`baseline-check.txt` 同步。**M1-C-1 已正式验收事实不变；M1-C-2 仍未获正式执行授权；未部署/未启动游戏/未接触真实存档；自动保存未批准；M1-C-3 未执行** | 本次 r3 修订提交（SHA 见 Git 历史与交付汇报） |
| 2026-12-27 | M1-C-2 第一轮复测验收 | T-C-01、03、35 通过，T-C-02 未执行。存档已恢复，进入第二轮准备。 | [实机报告](../tests/reports/m1-c-2-retest1/live-report.md) |

> 维护规则：以后每次完成开发批次、创作者确认新规则 / 修改规则、开发阶段变化、新 commit 被审查、测试结果变化、发现新风险、下一步变化时，都必须检查并更新本文件。更新时在 §11 追加一行，保留旧决定与撤回记录，不得把“助手自测”写成“ChatGPT 审查通过”或“实机验证通过”，不得删除未验证事项。

---

## 附录 A：本文档信息来源

本文档内容核对自以下实际仓库文件与代码（**状态：2026-12-26，M1-C-1 第二轮审查后纯文档修订（rev5）：代码基线 `4774775`（`4774775724aff32208444e90741e0cc4b456c8b6`），初版 `5e102d0`，前序已审查+验收代码基线 `fe04d4f`（M1-B-3）与 `0b6ad2c`（M1-A rev2）；M1-C-1 离线 1161 PASS / 0 FAIL、编译 0 警告 0 错误；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过，R6 文档同步由本次 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机；M2 未开始禁止提前开发；`LunRules.cs` 仍为旧规则模型，D-61 与 2026-12-25 购买/检测规则未进入代码；真实存档、生命周期钩子、磁盘持久化与 `Main`/真实 F9 交互未实机验证**；交接同步见 §11）：

- [`README.md`](../README.md)、[`CHANGELOG.md`](../CHANGELOG.md)、[`docs/HANDOFF-小D.md`](HANDOFF-小D.md)（技术实现、提交历史、测试证据、M1-C-1 状态、未确认构想与新窗口启动清单）
- [`docs/project-plan.md`](project-plan.md)（项目目标、阶段路线图、当前阶段表述）
- [`docs/specs/len-v0.1-implementation-spec.md`](specs/len-v0.1-implementation-spec.md)（§4.1 技术底座、§5.1 统一状态表与购买/成瘾规则及 D-61 测试用例、§6.1 Q-01–Q-16、§6.2 T-01–T-16、§7、§9–§11）
- [`docs/plans/m1-implementation-plan.md`](plans/m1-implementation-plan.md)（M0 现状、M1 数据结构、API、读档 / 坏档 / 会话、F9 与验收、M1-A/B/C 分批范围）
- [`docs/plans/m1-b-pre-implementation-review.md`](plans/m1-b-pre-implementation-review.md)（M1-B 实施前核查与方案）
- [`docs/plans/m1-c-implementation-plan.md`](plans/m1-c-implementation-plan.md)（M1-C 实施前调查与方案 **rev5**：D-C-1～D-C-8 决定原样记录、R2 正式采纳、R5 门禁设计与第二轮代码审查通过记录、R6 文档同步补齐、M1-C-1 实施与验收标准、离线/实机场景、备份/SHA256 流程、M1-C-2～M1-C-4 分批）
- [`docs/plans/m1-addiction-tick-revision-plan.md`](plans/m1-addiction-tick-revision-plan.md)（成瘾 / 纯度 / tick 最小改动方案、游戏数据核实记录、测试清单）
- [`docs/systems/variables.md`](systems/variables.md)、[`docs/decisions/decisions.md`](decisions/decisions.md)（D-01–D-61、O-01–O-08、撤回表）、角色与剧情背景文档
- [`tests/test-log.md`](../tests/test-log.md)（M0-01–M0-08 实机记录；T-02 起未验证；M1-C-1 未实机，不新增实机条目）
- [`tests/reports/m1-a-rev2/`](../tests/reports/m1-a-rev2/)、[`tests/reports/m1-b-1/`](../tests/reports/m1-b-1/)、[`tests/reports/m1-b-2/`](../tests/reports/m1-b-2/)、[`tests/reports/m1-b-3/`](../tests/reports/m1-b-3/)（前序批次报告与原始输出）
- [`tests/reports/m1-c/`](../tests/reports/m1-c/)（M1-C-1 修订报告与原始输出：`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`；离线 1161 PASS / 0 FAIL）
- 源码：`src/PlotExpansion/Main.cs`（创建默认关闭测试模式门禁与服务后再建 F9 M1 面板；`TryWriteRawForTest` 独立复核门禁/固定载荷；仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`）、`src/PlotExpansion/DebugPanel.cs`（M1 四分类 21 按钮面板，含启用/关闭测试模式与门禁检查）、`src/PlotExpansion/LunStateService.cs`（读档/锁定/`TryMutate`/`TrySave`/`TryCopyState`/`Shutdown`/`RawTextPresence`/`TryForceReset`/门禁方法）、`src/PlotExpansion/Core/PanelActionConfirm.cs`、`src/PlotExpansion/Core/TestModeGate.cs`（R5 新增）、`Core/LunState.cs`、`Core/LunRules.cs`、`Core/LunStateCodec.cs`、`Core/SaveSessionGuard.cs`；测试 `tests/PlotExpansion.Tests/Program.cs`（1161 条断言）
- Git 历史：`git log --date=short`（代码基线 `7f0340f → 0b6ad2c → 1cfa80d → 15056b7 → 7611fc7 → d1a63bd → 74598d3 → fe04d4f → 5e102d0 → 4774775`；后续文档同步提交见 §11 与 Git 历史）
- 创作者 2026-12-24–2026-12-26 历次决定 / 规则同步 / 审查要求与 2026-12-26 M1-C-1 开工批准、D-C-3～D-C-8 裁定与 R2 正式采纳记录；ChatGPT 对 M1-C-1 第一轮代码审查意见 R5/R6、第二轮审查结果（R5 代码审查通过；R6 文档同步未落库，rev5 补齐）（见 §11 与 `docs/plans/m1-c-implementation-plan.md` §0.2/§6.1）
- 构建/测试原始输出（`tests/reports/m1-b-3/*.txt`、`tests/reports/m1-c/*.txt`）

无法从仓库独立确认、已标记为待确认或仍需实机核对的信息：

- 前序批次的 ChatGPT 审查与创作者验收：**已由创作者明确告知**（仓库内无独立审查原文，仅记录结论与离线数字）。
- `OnHandlingNightlyServicesLate` / `OnGameLoadedNormal` / `OnNewGameStarted` 的实机行为：**未实测**，仅接口存在性 / 静态取证。
- 真实成交物品实例上 `ChemicalProductHelper.GetPurity(item)` 的实际返回值与 45% 门槛边界：**未实机核对**（M4 计划）。
- R-01–R-07 及 ⑦ 巡逻日：**创作者尚未补全**；死亡事件本体仍按 Q-10 暂留空（T-16 待确认）；T-16 其余未决项与 T-15 精确“欣快度=0/毒性=0”API 读取仍未确认。
- M1-C-1（初版 `5e102d0` → 修订 `4774775`）：小D自测（编译 0 警告 0 错误、离线 1161 PASS / 0 FAIL、未实机）+ ChatGPT 代码审查通过（第一轮暂不通过 R5/R6 已修订，第二轮 R5 代码审查通过）+ **创作者正式验收通过（2026-12-26）**；**游戏实机验证仍未发生**（未部署、未启动游戏、未接触真实存档）
- 真实存档、生命周期钩子与磁盘持久化、多 MOD 实机隔离（D-04）：**尚未实机验证**（M1-C-2 须另行授权）。
- 2026-12-25 新增三项仅对话构想（内部清查额外减少 1 顾客、购房前后 1–2 周节奏、MOD 叙事目标）：**未确认、未入规格、未实现**；详见 §3.9 与 `HANDOFF-小D.md` §8。


## 附录 B：当前文档状态说明（2026-12-25 一致性收尾后）

本次已同步 `README.md`、规格头部与进度行、`docs/plans/m1-implementation-plan.md` 头部与文末、`docs/project-plan.md` 现状表、`src/PlotExpansion/README.md` 的 M1-A rev2 状态，使“ChatGPT 审查通过、创作者验收通过、离线 401 PASS / 0 FAIL、未实机验证”在各文档一致。仍保留以下说明：

1. **`docs/decisions/decisions.md` 的 O-01–O-08“待定”列表**与规格 §6.1 的 Q-01–Q-16 已有确认重叠（如 O-03 已由 Q-11 确认、O-04 已由 Q-07 确认等）。**不要直接把 O 列表当作全部未决问题，也不要在未经创作者确认时删除旧 O 条目**；O-01（⑦ 巡逻日）、O-05（死亡事件本体）确实仍暂缓。
2. **历史计划与报告**（`docs/plans/m1-addiction-tick-revision-plan.md`、`docs/plans/m1-implementation-plan.md` §五当时规则文本、`tests/reports/m1-a*`）保留旧 `item_*` 写法、旧水检测 / +3 口径 / 治疗条件 / 死亡判定等历史记录，不回改；现行规范为规格 §5.1 / Q-13–Q-16、`variables.md`、`decisions.md` D-56–D-61 与本文档。
3. **`docs/story/story-flow.html`** 为设计视觉稿，2026-12-24 / 2026-12-25 仅同步规则摘要文字，seed JSON 结构仍为 21 泳道 / 182 节点 / 165 边；部分历史节点文字可能仍含旧表述，不作为实现状态来源。
4. **`tests/test-log.md`** 只记录游戏内实际观察结果；M1-A rev2 仅离线测试通过，未实机验证，故 T-02 起仍为“未验证”，M1-C 实机验收后才新增 / 更新条目。
5. **代码与现行规则的差异**（`LunRules.cs` 常量仍为 `item_*`、仍为旧 +3 模型）已在 §8 与 `HANDOFF-小D.md` §9 标记，待后续代码修订或确认。`lowPotencyFeedbackPending` 已在 `LunState.cs` 与 `LunStateCodec.cs` 中纳入（M1-B-1，`1cfa80d`，已验收）；购买触发与下次来访反馈 / 清理仍属 M4，未实现。

> 维护规则：以后每次完成开发批次、创作者确认新规则 / 修改规则、开发阶段变化、新 commit 被审查、测试结果变化、发现新风险、下一步变化时，都必须检查并更新本文件（并在 §11 追加一行）；与 `docs/HANDOFF-小D.md` 保持互链和不矛盾的状态口径。


**2026-12-26 补充（rev8 / r3：M1-C-2 准备包子目录 Junction 递归加固，仍非执行授权）**：M1-C-1（`4774775`）已通过 ChatGPT 代码审查与创作者正式验收，但尚未实机验证；r2 修订已提交（`b703668` + 提交后复核 `03be8a0`）。本轮 r3 仅修订准备包：PS 5.1 行为探针实测子目录 Junction 默认递归未进入目标（原始输出+分析报告）；备份/恢复脚本改为显式 `Get-SafeTree` 栈式逐层遍历（不再依赖 `Get-ChildItem -Recurse`，任何子目录重解析点在进入/读取/复制前拒绝；备份先校验源树再创建备份目录）；新增 T24/T25 子目录 Junction 模拟测试；重跑 **73 PASS / 0 FAIL / 1 SKIP（T22 SymbolicLink 权限不足）**；手册 r3（§0 第 10 条）、方案 rev8、准备报告 r3、`CHANGELOG.md`、`tests/test-log.md`、`baseline-check.txt` 同步。唯一候选仍 `033b4a72...`（旧 `d0f8ec84...`/`a7b88441...`/`fbb7d911...` 作废，详见调查记录）。未改任何已验收 `.cs` 代码/测试 C#/工程/manifest、未编译部署、未启动游戏、未访问/备份/恢复真实存档；`LunRules.cs` 仍为旧 +3 / `item_*` 口径；**M1-C-2 尚未获得正式执行授权，自动保存未批准，M1-C-3 未执行，M2 禁止提前开发**；完成后停止等待最终审查与创作者另行授权。