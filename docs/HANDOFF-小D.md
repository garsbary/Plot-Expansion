# 窗口交接文档 · HANDOFF-小D

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](../tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

> 生成日期：2026-12-25（Asia/Shanghai；验收后最终交接补全）；**2026-12-26 同步（rev8 · M1-C-1 正式验收与 M1-C-2 准备阶段 r3）：M1-C-1（`4774775724aff32208444e90741e0cc4b456c8b6`）已通过 ChatGPT 代码审查与创作者正式验收（2026-12-26；`3eddbe7` 文档同步早于验收，旧“验收待决定”已更正）；M1-C-1 尚未实机验证。M1-C-2 准备包已完成 r2 修订与 r3 子目录 Junction 递归加固（唯一候选 `033b4a72...`、脚本显式 `Get-SafeTree` 逐层遍历并在进入前拒绝子目录 Junction/任何重解析点、根目录重解析点拒绝、SafetyRoot 必填、手册去本机路径并新增 §0 第 10 条、模拟测试 73 PASS/0 FAIL/1 SKIP、方案 rev8、`ps51-subdir-junction-analysis.md`），**尚未获得正式执行授权**。**
> 仓库：<https://github.com/garsbary/Plot-Expansion>（默认分支 `main`；本机 remote = `ssh://git@ssh.github.com:443/garsbary/Plot-Expansion.git`）
> 对应文档基线：上轮文档提交 `3eddbe7d346ba1cf16295d5d48159eb3470980f5`（rev5，发生于创作者正式验收之前）；本次 rev6 准备阶段提交 SHA 见 Git 历史；**最新已验收代码提交 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，M1-C-1 已通过 ChatGPT 代码审查与创作者正式验收；未部署、未实机）**；初版 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，第一轮审查暂不通过）；前序代码基线 `fe04d4f`（M1-B-3 已审查+验收、未实机）。
> **2026-12-26 最新状态（rev8 / r3：M1-C-1 已正式验收 + M1-C-2 准备包 r3 子目录 Junction 递归加固，仍非执行授权）**：M1-C-1 代码 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）已通过 ChatGPT 代码审查（第二轮确认 R5 测试模式门禁代码审查通过；rev5 `3eddbe7` 补齐 R6 文档同步）与**创作者正式验收（2026-12-26）**；离线 1161 PASS / 0 FAIL、两工程 0 警告 0 错误为历史自测证据。**M1-C-1 尚未实机验证，也不代表 M1-C 整体完成**。`3eddbe7` 中“验收待决定”属验收前口径，已更正。**M1-C-2 当前完成准备包审查修订 r2 与 r3 子目录 Junction 递归加固**：唯一候选 `deploy/m1-c-2/`（`PlotExpansion.dll` 107,008 字节、SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`，固定 `SourceRevisionId=4774775...` + `EnableSourceLink=false`；旧 `d0f8ec84...`/`a7b88441...`/`fbb7d911...` 作废，详见 `tests/reports/m1-c-2/dll-hash-investigation.md`；`manifest.xml` `0.1.0`）；备份/恢复脚本 `scripts/m1-c-2/`（纯 ASCII PowerShell 5.1；r3 改为显式栈式 `Get-SafeTree` 逐层遍历、不使用 `Get-ChildItem -Recurse`，子目录 Junction 等树内任何重解析点在进入/读取/复制前拒绝；备份先完成源树遍历再创建备份目录；保留根目录重解析点拒绝、`SafetyRoot` 必填、EXTRA 删除警告）；PowerShell 5.1 探针实测（`5.1.26100.10248`）默认 `-Recurse` 未进入子目录 Junction，但脚本已显式拒绝；模拟测试 **73 PASS / 0 FAIL / 1 SKIP（T22 SymbolicLink 权限不足；T20/T21 根 Junction、T24/T25 子目录 Junction 已实测）**；实机手册 `docs/plans/m1-c-2-test-manual.md`（r3：占位符路径+路径核对规则+§0 第 10 条目录树重解析点拒绝+33 用例，不含 M1-C-3）、准备报告 `tests/reports/m1-c-2/preparation-report.md` r3、`ps51-subdir-junction-analysis.md` 与探针原始输出、方案 rev8。**M1-C-2 尚未获得正式执行授权；本轮未部署、未启动游戏、未访问/备份/恢复真实存档、未改自动保存或 Steam 云设置；`mod-scan` 未运行。自动保存仍未批准，M1-C-3 仍未执行。** 下文较早历史快照以本段、§3.6、§10.1 更新行与 `docs/PROJECT-HANDOFF.md` 为准。
>
> 文件职责：本文件是**小D的技术工作交接文档**，记录代码结构、提交历史、实际测试证据、技术调查、开发任务与待处理事项；可与 [`docs/PROJECT-HANDOFF.md`](PROJECT-HANDOFF.md)（**项目权威交接文档**，记录创作者确认的设计、项目阶段、正式规则与验收状态）配合阅读。两份文件互相链接；规则/项目状态以 `PROJECT-HANDOFF.md` 为准，代码事实以本文件与仓库为准。可记录尚未落盘的对话构想，但必须明确标记为未确认。
> 用途：供新对话窗口直接接手。先读本文（尤其本段与 §3.6/§5/§10.1/§14），再读 `docs/PROJECT-HANDOFF.md`、M1-C 方案 rev5 与代码。

**先纠正任务模板的前提**：本仓库是《深空当铺》（Probably Stolen）的 **C# / .NET（Unity）模组**，不是 Minecraft Java 模组。仓库里**没有** `gradle.properties`、`mods.toml`、`fabric.mod.json`、`build.gradle`、`build.gradle.kts`、任何 `.java` 文件；也没有 MC 版本 / 加载器 / 已注册物品、机器、菜单、BlockEntity / 网络包 / Java 配方这些对象（`git ls-files` 无匹配）。对应的东西是 `manifest.xml` + `IMod` / `ModHelper` / `ModLog`、`src/PlotExpansion/**/*.cs`、`PlotExpansion.csproj`。模板里的 MC 字段在本仓库一律**不适用**；这一假设与仓库事实的差异记入第 9 节（冲突第 1 条）。

---

## 0. 本次核对记录（按任务顺序）

> 口径说明：§0–§2 的核对记录与已完成清单为 2026-12-25 首次交接快照；M1-B-1/2/3 与 M1-C-1 的后续事实以 §2 追加行、§3.6、§5 更新行与 `docs/PROJECT-HANDOFF.md` §5/§11 为准。

### 0.1 仓库定位与 GitHub 同步

- 仓库地址来源：本机 `git remote -v`；网页地址 <https://github.com/garsbary/Plot-Expansion>。
- 默认分支：`main`（`origin/HEAD -> origin/main`）。
- 同步结果：`git fetch origin && git pull --ff-only origin main` → `Already up to date.`。
- 本次补全前最新提交：`1b17618`（完整 `1b17618b5b1062d2072a2587ee88a2262572b493`），2026-12-25 12:25:26 +0800，`docs: add cross-window handoff document (HANDOFF-小D)`；最新代码提交仍为 `0b6ad2c`（2026-12-24 21:17:56 +0800）。
- 提交总数 **18**（本次补全提交前；不足 20 条；以下 `git log --format="%h %ci %s"` 即全部历史，本次补全提交见 Git 历史）：

```text
1b17618 2026-12-25 12:25:26 +0800 docs: add cross-window handoff document (HANDOFF-小D)
b94c7c0 2026-12-25 12:10:02 +0800 docs(M1): add D-61 weekly addiction cap and clean up T-16
08ad0c6 2026-12-25 01:22:40 +0800 docs(M1): sync Len purchase pool and drug detection rules
03dcbbf 2026-12-24 22:33:02 +0800 docs(M1): clarify purchase item classification and addiction rules
bf8ddc7 2026-12-24 22:11:06 +0800 docs: add project handoff for cross-chat context
0b6ad2c 2026-12-24 21:17:56 +0800 feat(M1-A): implement addiction revisions and daily tick dedup
cd64ac4 2026-12-24 21:06:33 +0800 docs(M1): confirm increase-first priority applies to all three sources (code pending)
cd6e221 2026-12-24 20:46:15 +0800 docs(M1): clarify okomoxi injector ID and purity gate (code pending)
9707584 2026-12-24 12:46:23 +0800 docs(M1): revise addiction rules and tick dedup spec (code pending)
b41e492 2026-12-24 12:13:05 +0800 fix(M1-A): clarify tick and reduction contracts, update report counts
ae48df8 2026-12-24 00:37:44 +0800 feat(M1-A): add LunState model, pure rules, and offline tests
12323e5 2026-12-23 23:49:02 +0800 docs: add M1 implementation plan (pending confirmation)
fceace7 2026-12-23 21:21:31 +0800 Update spec status: M0 complete, M1 not yet started
d83dcce 2026-12-23 21:13:25 +0800 Record M0 rebuild deployment and deterministic build verification
9338c7a 2026-12-23 21:01:06 +0800 Archive v0.1 implementation spec and remove machine-specific paths
fc99068 2026-12-23 20:39:32 +0800 feat: M0 工程骨架（可加载、F8 日志、F9 面板、mod-scan 通过）
069511c 2026-12-22 22:31:21 +0800 docs: 精简 README 首页，移除重复内容
7f0340f 2026-12-22 22:18:39 +0800 docs: 初始化 Plot-Expansion 仓库，归档伦警官线 v14 与屠夫线设计
```

### 0.2 完整文件树（Git 跟踪的全部 42 个文件；已排除 `.git/`、`bin/`、`obj/`）

```text
.gitignore
CHANGELOG.md
README.md
docs/
  HANDOFF-小D.md
  PROJECT-HANDOFF.md
  project-plan.md
  character/
    butcher.md
    len.md
    others.md
  decisions/
    decisions.md
  plans/
    m1-addiction-tick-revision-plan.md
    m1-implementation-plan.md
  specs/
    len-v0.1-implementation-spec.md
  story/
    story-flow.html
    story-flow.md
    timeline.md
  systems/
    dependencies.md
    variables.md
src/
  .gitkeep
  PlotExpansion/
    Core/
      LunRules.cs
      LunState.cs
    DebugPanel.cs
    Main.cs
    PlotExpansion.csproj
    README.md
    local.props.example
    manifest.xml
tests/
  PlotExpansion.Tests/
    PlotExpansion.Tests.csproj
    Program.cs
  reports/
    m1-a/
      build-mod.txt
      build-tests.txt
      report.md
      test-output.txt
    m1-a-rev2/
      build-mod.txt
      build-tests.txt
      report.md
      test-output.txt
  screenshots/
    m0-f8-logs.png
    m0-f9-panel.png
    m0-mod-detail.png
    m0-mod-scan.png
  test-log.md
```

- 本机另有被 `.gitignore` 排除、**未入库**的文件：`src/PlotExpansion/local.props`、`src/PlotExpansion/bin/`、`src/PlotExpansion/obj/`、`tests/PlotExpansion.Tests/bin/`、`tests/PlotExpansion.Tests/obj/`；以及工作区根目录的 3 份工作副本、`.workbuddy/memory/2026-12-25.md`、`probe/`（见第 8 节）。

### 0.3 实际读取范围

- **已逐文件读**：`README.md`、`CHANGELOG.md`（含最新两条 2026-12-25 条目）、`docs/PROJECT-HANDOFF.md`、`docs/project-plan.md`、`docs/decisions/decisions.md`、`docs/systems/variables.md`、`docs/character/len.md`、`docs/character/butcher.md`（开头）、`docs/character/others.md`（开头）、`docs/story/story-flow.md`（开头）、`docs/story/timeline.md`（开头）、`docs/systems/dependencies.md`（开头）、`docs/plans/m1-implementation-plan.md`（头部）、`docs/plans/m1-addiction-tick-revision-plan.md`（头部）、`docs/specs/len-v0.1-implementation-spec.md`（头部、§4.1 关键行、§5.1 状态表与购买/成瘾规则、§6.1 Q-12–Q-16、§6.2 T-14–T-16、§7、§9–§10 的进度行）、`src/PlotExpansion/README.md`、`manifest.xml`、`PlotExpansion.csproj`、`local.props.example`、`.gitignore`、`Main.cs`、`DebugPanel.cs`、`Core/LunState.cs`、`Core/LunRules.cs`、`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`tests/PlotExpansion.Tests/Program.cs`、`tests/test-log.md`、`tests/reports/m1-a-rev2/report.md`、`tests/reports/m1-a-rev2/build-mod.txt`、`tests/reports/m1-a-rev2/build-tests.txt`、`tests/reports/m1-a-rev2/test-output.txt`（末尾统计）。
- **未逐行读**：`tests/reports/m1-a/*`（旧规则历史证据，`tests/reports/m1-a-rev2/report.md` 已说明其被保留不改）、`docs/story/story-flow.html` 内嵌的 182 个节点全文（只在项目交接文档中引用其规模与摘要）、`tests/screenshots/*.png` 图像内容（只按 `tests/test-log.md` 引用）。
- **任务模板要求但仓库不存在、无法读取的文件**：`gradle.properties`、`mods.toml`、`fabric.mod.json`、`src/main/resources/**`（配置 / `lang`）、所有 `*.java`；`src/` 下只有 C# 工程。

### 0.4 代码里真实存在的东西（摘要，详表见第 3 节）

- 只有：一个 `IMod` 入口（`Main.cs`，M0 骨架 + M1-B-3 状态服务/适配器/仅 2 个生命周期钩子订阅）+ 一个 F9 调试面板与 3 个只读/测试按钮（`DebugPanel.cs`，M1-C 才扩展）+ M1-A rev2 纯数据模型/规则（`Core/LunState.cs`、`Core/LunRules.cs`）+ M1-B 的 `Core/LunStateCodec.cs`、`Core/SaveSessionGuard.cs`、`LunStateService.cs` + 一个离线测试程序（`tests/PlotExpansion.Tests/Program.cs`，三次修订后 920 条断言通过）。
- **没有**：顾客、对话、日程、服务/交易菜单、自动保存、F9 扩展面板（查看/修改/存档/测试与坏档显示）、强制重置交互、物品/机器注册、网络包、配方注册、真实交易流程；`Main.cs` 仅订阅 `OnGameLoadedNormal` / `OnNewGameStarted`，**未订阅** `OnHandlingNightlyServicesLate` / `OnGameLoadedInit` / `Early` / `Late` 等钩子。游戏内实际部署的仍是 M0 版 DLL；M1-B 代码在仓库中，**未部署、未启动游戏、未接触存档**。
- **验收状态（2026-12-26）**：M1-A rev2（离线 401 PASS / 0 FAIL）、M1-B-1（687 PASS / 0 FAIL）、M1-B-2（789 PASS / 0 FAIL）、M1-B-3（最新 `fe04d4f`，离线 920 PASS / 0 FAIL）**均已通过 ChatGPT 代码审查与创作者正式验收**（M1-B-3 于 2026-12-26 验收）；**全部未进行游戏实机验证、未部署**。

---

## 1. 30 秒速览

| 项 | 内容 |
|---|---|
| 模组是什么 | 《深空当铺》（Probably Stolen）的非官方剧情扩展 MOD「**Plot Expansion**」：给原版剧情较薄的角色（屠夫、伦警官、通缉犯）补长期剧情与互动，并为买下店铺后的后期提供新目标（`README.md`、`docs/project-plan.md`） |
| 一句话玩法目标 | 原版买下店铺后缺少持续经营目标；用买房前的 NPC 长期关系放慢节奏，买房后以「霍尔特进场 → 守店与街区」作为第二章新目标，让前期人脉在后期给出反馈（`docs/project-plan.md` §0） |
| 游戏版本 | 本机实机验证版本 **1.0.1.5**（Steam buildid 27316719，`tests/test-log.md` 第 11 行）；`manifest.xml` 声明适用 **1.0.1** |
| 模组版本 / ID / 作者 | `0.1.0` / `plot_expansion` / `garsbary`（`src/PlotExpansion/manifest.xml`） |
| 技术栈 / 加载器 | C#（`netstandard2.1`）；游戏内置 Mod 加载器，入口接口 `IMod`（`Init` / `OnEnable` / `OnDisable`），使用 `ModHelper` / `ModLog` / `ModManifest`；程序集 `PlotExpansion.dll`；`<Prerequisites />` 空、`<Capabilities />` 空 |
| 关键依赖及版本号 | 引用游戏自带 DLL：`Assembly-CSharp.dll`、`UnityEngine.dll`、`UnityEngine.CoreModule.dll`、`Newtonsoft.Json.dll`（来自 `<GameDir>\Probably Stolen_Data\Managed`；MOD 工程均 `Private=false`，不打包；已核实本机 `Newtonsoft.Json.dll` 版本 `13.0.0.0`）；无 NuGet 包 |
| MC 版本 / 加载器 | **不适用**：本模组不是 Minecraft 模组；无 MC 版本，无 Forge/Fabric/NeoForge，无 `mods.toml` / `fabric.mod.json` / `gradle.properties` / Java 源码 |
| 仓库地址 | <https://github.com/garsbary/Plot-Expansion>（默认分支 `main`） |
| 最新文档 commit | 本次补全前为 `1b17618`（`docs: add cross-window handoff document (HANDOFF-小D)`，2026-12-25 12:25:26 +0800）；本次最终补全提交 SHA 见 Git 历史 |
| 最新代码 commit | `4774775`（`fix(M1-C-1): gate destructive F9 writes behind opt-in test mode and fixed payload`，2026-12-26；M1-C-1 第一轮审查修订 R5/R6；**ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机**）；初版 `5e102d0`（`feat(M1-C-1): add M1 F9 panel, controlled force reset, and dirty reread confirm with offline tests`，第一轮审查暂不通过）；前序 `fe04d4f`（M1-B-3 三次审查修订，2026-12-26 通过审查+验收）、`74598d3`、`d1a63bd`、`7611fc7`、`15056b7`（M1-B-2 已验收）、`1cfa80d`（M1-B-1 已验收）、`0b6ad2c`（M1-A rev2 已验收）；均已审查/（M1-C-1 除外）验收但未实机 |
| 当前真实可运行状态 | 游戏内实际部署的是 **M0 版 DLL**（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`，`tests/reports/m1-a-rev2/report.md` §3）；仓库里的 M1-A rev2 产物 23,040 字节，**未部署、未接入入口、未实机验证** |
| 当前阶段 | **M1「存档与规则内核」进行中：M1-A rev2 与 M1-B 已完成代码实现、ChatGPT 代码审查与创作者验收（尚未游戏实机验证）；M1-C 进行中：M1-C-1 初版 `5e102d0` 第一轮审查暂不通过（R5/R6），修订 `4774775` 已提交；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 纯文档修订补齐；小D报告/文档完成并提交，创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机**。M1-C-1 新增 `Core/TestModeGate.cs`（R5）、`Core/PanelActionConfirm.cs`、`LunStateService.RawTextPresence/TryForceReset/TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、M1 四分类 21 按钮 F9 面板、`Main` 接线与 `TryWriteRawForTest` 独立门禁/固定载荷复核、第 23–26 组 241 条（总 1161 PASS / 0 FAIL，两工程 0 警告 0 错误）；**M1-C-2 部署/实机尚未获授权**；M1-C-3 只读探查仅设计获准；**M2 及后续仍未开始、禁止提前开发**；真实存档、生命周期钩子、磁盘持久化与 `Main`/真实 F9 交互均尚未实机验证 |
| 状态口径提醒 | 「助手自测通过」「ChatGPT 审查」「创作者验收」「游戏内实机验证」是四个不同状态，不能互相替代（`docs/PROJECT-HANDOFF.md` §1、§5.2）；M1-A rev2 与 M1-B-1/2/3 均已通过 ChatGPT 审查和创作者验收，但**尚未实机验证、未部署** |
| 文档职责 | 本文件 = 小D技术交接（代码/提交/测试证据/技术调查/待办）；`docs/PROJECT-HANDOFF.md` = 项目权威交接（创作者确认的设计/阶段/规则/验收状态）；两者互链 |

---

## 2. 已完成清单（每条附证据）

> 口径：`完成` = 已有仓库内证据；M1-A rev2 已通过 ChatGPT 独立代码审查与创作者正式验收（小D报告：编译 0 警告 0 错误、离线 401 PASS / 0 FAIL），**但未实机验证**。

| # | 已完成事项 | 证据（路径 + commit 哈希） | 状态口径 |
|---|---|---|---|
| 1 | 仓库初始化，归档伦警官线 v14 与屠夫线设计 | `docs/character/`、`docs/decisions/decisions.md`、`docs/systems/`、`docs/story/`、`README.md`、`CHANGELOG.md`；`7f0340f`、`069511c` | 已提交 |
| 2 | 伦警官线 v0.1 实现规格（审核通过 + 多轮修订） | `docs/specs/len-v0.1-implementation-spec.md`；`9338c7a`、`9707584`、`cd6e221`、`cd64ac4`、`03dcbbf`、`08ad0c6`、`b94c7c0` | 规格已审；最新规则以 D-57–D-61 为准 |
| 3 | **M0 工程骨架**：`IMod` 入口、`manifest.xml`、F8 日志、F9 三按钮面板、`mod-scan` 通过 | `src/PlotExpansion/Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`；`fc99068`；`tests/test-log.md` M0-01–M0-06；`tests/screenshots/` | **游戏内实机验证通过**（1.0.1.5，2026-12-23） |
| 4 | M0 去本机路径重构、重新编译、确定性构建与重新部署 | `tests/test-log.md` M0-07–M0-08；`9338c7a`、`d83dcce`、`fceace7`、`src/PlotExpansion/local.props.example` | 实机验证通过（2026-12-23） |
| 5 | M1 实施计划（A/B/C 三批）与成瘾 / 每日 tick 最小改动方案，获创作者确认 / 批准 | `docs/plans/m1-implementation-plan.md`、`docs/plans/m1-addiction-tick-revision-plan.md`；`12323e5`、`9707584`、`cd64ac4` | 计划已确认 / 批准 |
| 6 | M1-A 初版（数据模型、规则、离线测试） | `tests/reports/m1-a/report.md`、`tests/reports/m1-a/test-output.txt`；`ae48df8`、`b41e492` | 历史证据；已被 rev2 取代，不作当前验收依据 |
| 7 | **M1-A rev2**：`lastExposureTickDay` 持久化去重；治疗药按物品 ID 去重与奥克莫吸 45% 纯度门槛；三源增加优先结算；扩离线测试 | `src/PlotExpansion/Core/LunState.cs`（216 行）、`src/PlotExpansion/Core/LunRules.cs`（635 行）、`tests/PlotExpansion.Tests/Program.cs`（1067 行）、`tests/reports/m1-a-rev2/{report.md,build-mod.txt,build-tests.txt,test-output.txt}`；`0b6ad2c` | 小D报告：编译 **0 警告 0 错误**、离线 **PASS 401 / FAIL 0**（退出码 0）；**ChatGPT 独立代码审查通过；创作者正式验收通过（2026-12-25）**；未部署、**未实机验证** |
| 8 | 跨聊天项目交接文档 | `docs/PROJECT-HANDOFF.md`；`bf8ddc7`（`08ad0c6`、`b94c7c0` 持续同步） | 已维护 |
| 9 | 2026-12-24 购买物品分类与成瘾度判定（D-56）文档同步 | `docs/decisions/decisions.md`、`docs/systems/variables.md`、`docs/character/len.md`、规格 §5.1 / Q-13、`docs/story/story-flow.html`；`03dcbbf` | 仅文档，未改代码 |
| 10 | 2026-12-25 购买机制与药物检测规则（D-57–D-60）文档同步 | `docs/decisions/decisions.md`、`docs/specs/len-v0.1-implementation-spec.md`（§4.1、§5.1、Q-14–Q-16、T-14–T-16）、`docs/systems/variables.md`、`docs/character/len.md`、`tests/test-log.md` T-14、`CHANGELOG.md`；`08ad0c6` | 仅文档；**未改任何 `.cs`、未编译 / 测试 / 部署 / 实机** |
| 11 | 2026-12-25 成瘾度每周总增加上限 +2（D-61）文档同步 + T-16 清单整理 + 附录 A 更正 | `docs/decisions/decisions.md`（D-61、撤回表）、规格 §5.1（含 9 条规则测试用例，仅设计）、`docs/systems/variables.md`、`docs/character/len.md`、`docs/PROJECT-HANDOFF.md`、`docs/story/story-flow.html`、`tests/test-log.md` T-17、`CHANGELOG.md`；`b94c7c0` | 仅文档；**未改 `.cs`、未编译 / 测试 / 部署 / 实机、未进 M1-B** |
| 12 | 本交接文档 | `docs/HANDOFF-小D.md`（首次提交 `1b17618`；本次最终补全） | 仅文档 |
| 13 | M1-A rev2 正式验收状态同步与最终交接文档补全（跨两文档 + 进度文档一致性） | `docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`README.md`、`docs/specs/len-v0.1-implementation-spec.md`、`docs/plans/m1-implementation-plan.md`、`docs/project-plan.md`、`src/PlotExpansion/README.md`、`CHANGELOG.md`；本次文档提交 | 仅文档；**未改 `.cs`、未编译/测试/部署/实机** |
| 14 | **M1-B-1**：`LunState` 补顶层 `lowPotencyFeedbackPending` 与全部 `[JsonProperty]`；`LunStateCodec` 三层严格解析/校验/序列化；测试 A 组 286 条 | `src/PlotExpansion/Core/LunState.cs`、`Core/LunStateCodec.cs`、`src/PlotExpansion/PlotExpansion.csproj`、`tests/PlotExpansion.Tests/Program.cs`、`tests/reports/m1-b-1/`；`1cfa80d` | 小D报告：编译 0 警告 0 错误、离线 PASS 687 / FAIL 0；**ChatGPT 代码审查通过；创作者验收通过**；未部署、未实机验证 |
| 15 | **M1-B-2**：`SaveSessionGuard` 会话令牌 / 防串档；测试 G 组 102 条 | `src/PlotExpansion/Core/SaveSessionGuard.cs`、`tests/PlotExpansion.Tests/Program.cs`、`tests/reports/m1-b-2/`；`15056b7` | 小D报告：编译 0 警告 0 错误、离线 PASS 789 / FAIL 0；**ChatGPT 代码审查通过；创作者验收通过**；未接线钩子、未部署、未实机验证 |
| 16 | **M1-B-3**：`LunStateService`（读档/坏档锁定/事务式 `TryMutate`/`TrySave`/`TryCopyState`/`Shutdown`）+ `Main.cs` 生命周期接线（仅 `OnGameLoadedNormal`/`OnNewGameStarted`）；测试第 16–22 组，最新 920 条 | `src/PlotExpansion/LunStateService.cs`、`Main.cs`、`tests/PlotExpansion.Tests/Program.cs`、`tests/reports/m1-b-3/`；初版 `7611fc7` + 修订 `d1a63bd`、`74598d3`、最新 `fe04d4f` | 小D报告：编译 0 警告 0 错误、离线 PASS 920 / FAIL 0；**2026-12-26 通过 ChatGPT 代码审查并由创作者正式验收通过**；未部署、未实机验证 |
| 17 | **M1-C-1 修订（4774775）+ rev5 纯文档同步**：新增 `Core/TestModeGate.cs`（默认关闭、仅内存不持久化、显式启用、绑定当前 store/runID/slotId/令牌引用与代次、固定非法载荷唯一、任一不一致自动关闭）；`LunStateService` 构造注入门禁并新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、`TryForceReset` 写前门禁复核（拒绝零后端调用）；`DebugPanel` 测试分类新增启用/关闭测试模式（共 21 按钮），强制重置/坏档注入武装前/执行前检查门禁；`Main.TryWriteRawForTest` 独立复核门禁+固定载荷；`PanelActionConfirm` 新增 `EnableTestMode`；第 26 组 `TestTestModeGate` 41 条 | `src/PlotExpansion/Core/TestModeGate.cs`（新）、`Core/PanelActionConfirm.cs`、`LunStateService.cs`、`DebugPanel.cs`、`Main.cs`、`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`Program.cs`、`tests/reports/m1-c/`；`5e102d0` + `4774775`；rev5 仅文档 | 小D报告：编译 0 警告 0 错误、离线 **PASS 1161 / FAIL 0**（原 1120 保留 + 新增 41）、退出码 0；**ChatGPT 第一轮审查 `5e102d0` 暂不通过（R5/R6）；第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机** |

---

## 3. 代码里真实存在的东西

### 3.1 Mod 入口、注册与 F9 面板

- **入口**：`PlotExpansion.Main : IMod`（`src/PlotExpansion/Main.cs`，63 行）；`ModId = "plot_expansion"`（第 13 行，与 `manifest.xml` 的 `<ID>` 一致）；静态 `Instance`；`ModManifest Manifest`；`ModLog Log`。
  - `Init(ModManifest)`：保存 `Instance` / `Manifest`，`Log = new ModLog(manifest)`，写两条日志（含 `manifest.ModVersion`）。
  - `OnEnable()`：写 `OnEnable：加载成功，游戏版本=` + `ModHelper.GetGameVersion()`；`new DebugPanel(ModId, Log)` 并 `Register()`；返回 false 时写警告日志（`F9 调试面板注册返回 false…`）。
  - `OnDisable()`：`debugPanel.Unregister()` 并置空，写 `OnDisable：已卸载，未改动任何游戏数据。`
  - M1-B-3 接线后：`OnEnable` 创建 `ModHelperSaveBackend` 与 `LunStateService`，订阅 `ModHook.OnGameLoadedNormal` / `ModHook.OnNewGameStarted`（防重复订阅）；`OnDisable` 先 `Shutdown()` 再退订并清空服务引用；**不订阅** `OnHandlingNightlyServicesLate`、`OnGameLoadedInit/Early/Late` 等钩子，不启用自动保存。
- **F9 调试面板**（`src/PlotExpansion/DebugPanel.cs`，84 行）：`PanelId = "m0"`，分类 `CategoryInfo = "状态"`、`CategoryTest = "测试"`。
  - `Register()` = `ModHelper.AddDebugPanel(modId, "m0", "Plot Expansion · M0", new[] { "状态", "测试" })`；再 `ModHelper.AddDebugFunction` 注册 3 个按钮：
    1. 「打印模组信息」→ `LogModInfo`（输出 manifest 的 ID / Name / ModVersion / `ModHelper.GetGameVersion()` / “当前阶段：M0 工程骨架…”；`tall: true`）；
    2. 「打印当前日期」→ `LogCurrentDay`（只读 `StoreStation.GetDayCounter()`；≤0 时提示没有进行中的存档；异常写入 `log.Warning`）；
    3. 「写一条测试日志」→ `LogTestLine`（输出 `F9 测试日志正常：yyyy-MM-dd HH:mm:ss`）。
  - `Unregister()` = `ModHelper.RemoveDebugFunctions(modId)`，并记录移除数量。
- **真实注册项仅此而已**：1 个 Mod 入口、1 个 F9 面板、3 个调试按钮。**没有**顾客、对话、交易/服务菜单、物品或机器注册、BlockEntity（游戏无此概念）、网络包、配方注册。
- **Manifest**（`src/PlotExpansion/manifest.xml`）：`<ID>plot_expansion</ID>`、`<Name>Plot Expansion</Name>`、`<Author>garsbary</Author>`、`<ModVersion>0.1.0</ModVersion>`、`<GameVersions><Version>1.0.1</Version></GameVersions>`、`<Prerequisites />`、`<Assemblies><Assembly>PlotExpansion.dll</Assembly></Assemblies>`、`<Capabilities />`。
- **工程配置**（`src/PlotExpansion/PlotExpansion.csproj`）：`TargetFramework netstandard2.1`、`LangVersion latest`、`AssemblyName PlotExpansion`、`RootNamespace PlotExpansion`、`Nullable disable`；`<Import Project="local.props" Condition="Exists('local.props')" />`；`CheckGameDir` 在缺少 `GameDir` 时构建报错；`ManagedDir = $(GameDir)\Probably Stolen_Data\Managed`；`ModInstallDir = $(GameDir)\Mods\PlotExpansion`；引用 `Assembly-CSharp`、`UnityEngine`、`UnityEngine.CoreModule`（均 `Private=false`）；`ModFile` 为 `manifest.xml`；构建后 `InstallMod` 把 `$(TargetPath)` 与 `manifest.xml` 复制到 `Mods\PlotExpansion\`（`-p:SkipModInstall=true` 可跳过）。

### 3.2 数据模型（`src/PlotExpansion/Core/LunState.cs`，216 行）

- `LunState` 常量：`CurrentSchema = 1`（第 13 行）、`OpportunityCount = 6`（第 16 行）、`DefaultPatrolOpp7 = "disabled"`（第 19 行）。
- `LunState` 字段与默认值（第 22–106 行）：`Schema = 1`；`Phase = "pre"`；`Line = ""`；`Favor = 0`；`Addiction = 0`；`Exposure = 0.0`；`FrozenUntilDay = 0`；`LastExposureTickDay = 0`；`Rank = 0`；`Opps = CreateDefaultOpps()`（6 项）；`PendingReport = null`；`LastVisitDay = 0`；`Visit = null`；`PendingAddictionDelta = 0`；`PendingAddictionReduction = 0`；`ThanksPending = false`；`InspectionReplaceArmed = false`；`EvidenceRemoveDay = 0`；`StashDeliveries = new List<StashDelivery>()`；`ContrabandTotal = 0`；`Inspection = null`；`RoutineReview = null`；`ReviewFlags = null`；`PatrolOpp7 = "disabled"`；`DeathPending = false`；`LunDead = false`。
- `Opportunity`：`State = "locked"`、`Day = 0`；`CreateDefaultOpps()` 建 6 个全新对象。
- `PendingReport`：`OppId = 0`、`Weekday = 0`。
- `VisitSnapshot`：`Day = 0`、`Kind = ""`、`Phase = ""`、`RankAtArrival = 0`、`TierAtArrival = 0`、`FavorAtArrival = 0`、`ServiceUsed = false`、`ContrabandUsed = false`、`PurchaseAddiction = false`、`ContrabandAddiction = false`、`OverturnAddiction = false`、`ReductionItemIds = new List<string>()`、`WeeklyFavorGained = 0`。
- `StashDelivery`：`Kind = ""`、`DeliverDay = 0`、`PoolVersion = 0`、`Seed = 0`。
- `InspectionState`：`TriggeredDay = 0`、`PaperDay = 0`、`AuditorDay = 0`、`Status = "none"`、`Result = ""`、`BountyPaid = false`。
- `RoutineReviewState`：`ScheduledDay = 0`、`Done = false`、`Result = ""`、`Applied = false`。
- `ReviewFlags`：`LunReviewGood = false`、`LunReviewWarn = false`、`LunReviewedAtRank = 0`。
- 取值静态类：`LunPhases` = `"pre"` / `"post"`；`LunLines` = `""`（未定线）/ `"white"` / `"grey"`；`OpportunityStates` = `"locked"` / `"open"` / `"done"` / `"missed"`。
- **`lowPotencyFeedbackPending` 归属**：M1-B-1（`1cfa80d`，已通过审查与验收）已将该字段作为**顶层状态字段**纳入 `LunState` 与 `LunStateCodec`（bool，默认 false；旧档缺字段取 false、不视坏档；不放进 `visit`）；购买触发与下次来访反馈/清理属 **M4 业务流程**，尚未实现。

### 3.3 规则层公开 API（`src/PlotExpansion/Core/LunRules.cs`，635 行）

#### 常量（逐字抄，含行号）

| 常量 | 值 | 行号 |
|---|---|---|
| `FavorMin` / `FavorMax` | `0` / `100` | 14 / 15 |
| `AddictionMin` / `AddictionMax` | `0` / `12` | 17 / 18 |
| `ExposureMin` / `ExposureMax` | `0.0` / `30.0` | 20 / 21 |
| `ExposureStep` | `0.5` | 22 |
| `InspectionThreshold` | `30.0` | 25 |
| `ExposureForecastDays` | `5.0` | 28 |
| `RankMax` | `5` | 30 |
| `AdvancementOpportunityCount` | `6` | 33 |
| `WeeklyFavorGainCap` | `20` | 36 |
| `AdvancementFavorGain` | `20` | 39 |
| `MaxAddictionGainPerVisit` | `3` | 42 |
| `SanapusItemId` | `"item_black_injector"` | 45 |
| `SanapusAddictionReduction` | `10` | 48 |
| `OkomoxiInjectorItemId` | `"item_pink_alt_injector"` | 51 |
| `OkomoxiAddictionReduction` | `1` | 54 |
| `OkomoxiMinPurityPercent` | `45.0` | 57 |
| `OverreachContrabandUnitValue` | `50` | 60 |

> `MaxAddictionGainPerVisit = 3` 与两个 `item_*` 常量是**旧代码事实**：与 2026-12-25 文档（D-61 每周上限 +2；真实裸 ID）不一致，见第 9 节。

#### 方法 / 行为摘要

| 方法 | 行为摘要 | 行号 |
|---|---|---|
| `GetAddictionTier(string line, int addiction)` / `GetAddictionTier(LunState)` | 非 `"grey"` 或 `addiction <= 0` → `0`；`1–4` → `1`、`5–8` → `2`、`9–12` → `3` | 68–97 |
| `GetDailyExposureRate(int addictionTier)` | `0` → `0.0`、`1` → `1.0`、`2` → `1.5`、`3` → `2.0`；其他默认 `0.0` | 103–116 |
| `ExpectedExposure(double exposure, int tier)` / `(LunState)` | `exposure + 5.0 × GetDailyExposureRate(tier)`，不封顶 | 121–135 |
| `IsInspectionTriggered(double, int)` / `(LunState)` | `exposure >= 30.0 \|\| ExpectedExposure(...) >= 30.0`（含等号） | 141–156 |
| `ClampExposure(double)` | 先夹到 `0–30`，再按 `0.5` 步长四舍五入（`AwayFromZero`），再夹一次 | 159–175 |
| `AddExposure(double current, double delta)` | `ClampExposure(current + delta)` | 178–181 |
| `ApplyDailyExposureTick(LunState, int day)` | `day < 1` 或 `day <= state.LastExposureTickDay` → `false`；否则**先写 `LastExposureTickDay = day`**；仅当 `Line == "grey"` 且 `Phase == "post"` 且 `day > FrozenUntilDay` 且 `rate > 0` 时 `AddExposure`；返回是否实际改动 exposure | 193–229 |
| `ApplyFavorDelta(int favor, int delta)` | `(long)favor + delta` 夹到 0–100 | 234–248 |
| `GainWeeklyFavor(int favor, int weeklyFavorGained, int amount)` | 先夹 `favor` 与 `weeklyFavorGained`；`amount <= 0` 返回；`applied = min(amount, min(20 − weekly, 100 − favor))`；返回 `FavorGainResult(Favor, WeeklyFavorGained, Applied)` | 255–268 |
| `TryAccrueAddiction(LunState, AddictionSource)` | 非灰线 / 无 `Visit` / 该来源已记 → `false`；三种来源 `Purchase` / `Contraband` / `Overreach` 各对应一个 `VisitSnapshot` 布尔；首次成功写标志并 `PendingAddictionDelta += 1`；**未限制每周上限** | 279–329 |
| `GetAddictionReductionAmount(string itemId, double purityPercent)` | `"item_black_injector"` → `10`（忽略纯度）；`"item_pink_alt_injector"` 且非 NaN 且 `>= 45.0` → `1`；其他（含 `liquid_nomore`、空、未知）→ `0` | 337–360 |
| `TryAddAddictionReduction(LunState, string itemId, double purityPercent)` | 非灰线 / 无 `Visit` / ID 空白 → `false`；查表 `amount <= 0` → `false` 且不占去重（不写入列表）；`Visit.ReductionItemIds` 按 `StringComparison.Ordinal` 查重；首次通过则入列并 `PendingAddictionReduction += amount` | 370–410 |
| `CommitPendingAddiction(LunState)` | 取出并清零两个 pending；`hasIncrease = gain > 0 \|\| (visit != null && (PurchaseAddiction \|\| ContrabandAddiction \|\| OverturnAddiction))`；灰线：`delta = hasIncrease ? gain : -reduction`，`next = clamp(addiction + delta, 0, 12)`；`next <= 0` → `Addiction=0, Line="white", ThanksPending=true`；白线：`Addiction=0`；未定线只清 pending；**不在此函数清空 `Visit`** | 420–469 |
| `CalculateRank(Opportunity[])` / `(LunState)` | 只统计 1..6 中 `State == "done"` 的数量，`min(5, done)` | 476–506 |
| `CompleteOpportunity(LunState, int oppId, int day)` | `oppId` 必须 1..6；该项必须为 `"open"`；置 `"done"`、记录 `Day`、`Favor = ApplyFavorDelta(Favor, 20)`、重算 `Rank` | 513–542 |
| `GetServiceFavorCost(int targetRank)` | 目标 2/3/4/5 级 → `10 / 20 / 30 / 40`；其他（含 1、6、0）→ `0` | 547–562 |
| `GetServiceExposureGain(int targetRank)` | 目标 2/3/4/5 级 → `1 / 2 / 3 / 4`；其他 → `0` | 565–580 |
| `GetOverreachLevel(int currentRank, int targetRank)` | `max(0, targetRank − currentRank)` | 583–587 |
| `GetOverreachExposureBonus(int currentRank, int targetRank)` | 越级 > 0 → `1`，否则 `0` | 590–593 |
| `GetTotalServiceExposureGain(int currentRank, int targetRank)` | `GetServiceExposureGain(target) + GetOverreachExposureBonus(current, target)` | 596–599 |
| `GetOverreachContrabandValue(int currentRank, int targetRank)` | `GetOverreachLevel(current, target) × 50` | 602–605 |
| `AddictionSource`（enum） | `Purchase = 0`、`Contraband = 1`、`Overreach = 2` | 609–614 |
| `FavorGainResult`（class） | 只读 `Favor`、`WeeklyFavorGained`、`Applied` | 617–634 |

### 3.4 离线测试（`tests/PlotExpansion.Tests/`）

- `PlotExpansion.Tests.csproj`：`OutputType Exe`、`TargetFramework net10.0`、`LangVersion latest`、`AssemblyName PlotExpansion.Tests`；通过 `<Compile Include="..\..\src\PlotExpansion\Core\LunState.cs" Link="Core\LunState.cs" />` 与 `LunRules.cs` **直接链接源码**编译，不依赖游戏 DLL、不读写存档。
- `Program.cs`（1067 行）共 10 组测试：`TestAddictionTierAndRate`、`TestExposureForecastAndTrigger`、`TestExposureOperationsAndDailyTick`、`TestFavor`、`TestAddictionAccrualSources`、`TestAddictionReductionPurityAndDedup`、`TestAddictionSettlementPriority`、`TestRankAndOpportunities`、`TestServiceAndOverreach`、`TestDefaultState`。每条断言输出输入 / 期望 / 实际；失败退出码 1。
- 结果（`tests/reports/m1-a-rev2/test-output.txt`，430 行）：末尾 `总计：PASS 401 / FAIL 0`、`结果：全部通过（退出码 0）`。
- 测试覆盖的规则为 **M1-A rev2 旧口径**：三源合计 +3、`item_*` 常量、赛纳普斯 −10、`item_pink_alt_injector` 纯度 ≥45 → −1、按 ID 去重、增加优先、tick 水位等；**不覆盖** D-61 每周 +2、`lowPotencyFeedbackPending`、真实 ID、购买/检测流程。

### 3.5 编译 / 部署 / 验证证据（来自 `tests/reports/m1-a-rev2/report.md`，本次未重跑）

- MOD 工程：`dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true --nologo` → 0 个警告、0 个错误；产物 `src/PlotExpansion/bin/Release/netstandard2.1/PlotExpansion.dll`，**23,040 字节**，SHA256 `5f690115a931380907d017954139b127bc8f84780a8686e1d173b648df8a8144`；**未部署**。
- 测试工程：`dotnet build tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj -c Release --nologo` → 0 个警告、0 个错误。
- 测试运行：`dotnet run -c Release --no-build --nologo`（工作目录 `tests/PlotExpansion.Tests`）→ 退出码 0，PASS 401 / FAIL 0。
- 游戏 `Mods/PlotExpansion/PlotExpansion.dll` 仍为 M0 版：**7,680 字节**，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`。
- 该批未部署、未启动游戏、未接触存档；以上是 2026-12-24 小D的自测结果（编译/测试原始证据见 `tests/reports/m1-a-rev2/`）。2026-12-25 **ChatGPT 独立代码审查通过、创作者正式验收通过**；本次交接未重新编译 / 测试 / 实机，**游戏实机验证仍未进行**。

---

### 3.6 M1-C-1 实际代码结构（2026-12-26，初版 `5e102d0` + R5/R6 修订 `4774775`；第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署、未实机）

#### 3.6.1 `src/PlotExpansion/Core/PanelActionConfirm.cs`（新增，纯 C#，无游戏依赖）

- `enum F9ConfirmAction { None, ForceReset, InjectBad, ReRead, EnableTestMode }`（`EnableTestMode=4` 为 R5 新增）。
- `static class F9EntryToken`：`TryResolveEntryToken(bool isActive, SaveSessionToken currentToken, out SaveSessionToken token, out string error)` —— 服务未活动或当前令牌 null 返回 false、不输出令牌，原因含“当前无活动会话令牌；请先进入存档”；成功输出同一令牌引用。
- `sealed class F9ConfirmState`：`ConfirmWindowSeconds=15`（D-C-3）、`ConfirmWindow=15s`；只读 `IsArmed/ArmedAction/ArmedToken/ArmedRunId/ArmedSlotId/ArmedGeneration/ArmedStore/ArmedAtUtc`；`TryArm(action, token, armedAtUtc, out error)`（已武装时拒绝覆盖；`None`/null 令牌拒绝；绑定令牌引用、代次、runID、slotId、store 引用、武装 UTC 时间）；`TryConfirm(action, nowUtc, currentToken, isTokenStillCurrent, out confirmedToken, out error)`（校验已武装/动作匹配/时间不倒退且 `<=15s`/武装令牌谓词有效/当前令牌非空且 store 引用、代次、runID（Ordinal）、slotId 与绑定记录一致；任一失败立即解除武装、不输出令牌、给出原因；成功输出武装令牌并一次性解除，不缓存复用）；`Cancel()` 清空全部绑定字段。

#### 3.6.1a `src/PlotExpansion/Core/TestModeGate.cs`（R5 新增，纯 C#，无游戏依赖）

- `const string ApprovedBadPayload = "{\"schema\":1,\"favor\":-1}"`（唯一批准固定载荷，D-C-7）；`static bool IsApprovedPayload(string rawPayload)` 逐字符 Ordinal 相等，null/空串/空白/其他合法 JSON/改序/前后缀/追加均拒绝。
- 原因常量：`ReasonDisabled`（测试模式未启用…）、`ReasonInvalidTarget`、`ReasonSessionChanged`（…自动关闭…）、`ReasonPayloadRejected`。
- 只读属性：`IsEnabled`（默认 false）、`BoundSlotId`、`BoundRunId`、`BoundGeneration`、`EnableCount`。
- `TryEnable(object store, string runId, int slotId, SaveSessionToken token, out string error)`：store/token 非 null 且令牌 Store 引用、RunId、SlotId 与传入身份一致才启用；仅记录内存绑定（store 引用、runID、slotId、令牌引用、代次），不读写存储/服务状态。
- `TryAuthorize(object store, string runId, int slotId, SaveSessionToken token, out string error)`：未启用返回 `ReasonDisabled`；store 引用/runID/slotId/令牌代次/令牌引用/令牌自身字段任一不一致即 `Disable()` 并返回 `ReasonSessionChanged`；不访问存储、不抛异常。
- `TryAuthorizeTestWrite(object store, string runId, int slotId, SaveSessionToken token, string rawPayload, out string error)`：先 `TryAuthorize`，再校验 `IsApprovedPayload`（拒绝原因含“载荷被拒绝”/“固定非法”）；默认关闭时任何载荷均先被门禁拒绝。
- `Disable()` 清空全部绑定字段（幂等），不触碰存储/服务状态/令牌。
- 设计要点（R5）：默认关闭、仅内存不持久化、每次 `Main.OnEnable` 重建；会话变化/重新读取/新游戏/重置成功换发令牌/停用自动关闭；作为 `LunStateService` 构造必填依赖（null 抛 `ArgumentNullException`）；`TryForceReset` 与 `Main.TryWriteRawForTest` 各自在写入前独立复核；F9 仅通过服务方法与 `IsTestModeEnabled` 查询操作。


#### 3.6.2 `LunStateService` 新增成员与契约（`src/PlotExpansion/LunStateService.cs`）

- 构造：`LunStateService(..., TestModeGate testModeGate)`（新增必填参数，null 抛 `ArgumentNullException`）。
- 常量：`PreResetSnapshotKey="lun_state_v1_pre_reset_snapshot"`、`PreResetSnapshotPrefix="M1C_PRE_RESET_SNAPSHOT_V1"`。
- 门禁方法（R5 新增）：`TryEnableTestMode(SaveSessionToken token, out string error)`（活动/当前有效令牌/Loaded 或 BadLocked 下绑定当前 store/runID/slotId/令牌引用与代次；失败不改原状态）、`DisableTestMode()`（幂等，返回是否原本启用，不改状态/令牌/存储）、`IsTestModeEnabled(SaveSessionToken token)`（只读查询，要求 `token == guard.Current` 且 `testModeGate.TryAuthorize` 通过）。`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功换发令牌/`Shutdown` 调用 `DisableTestModeOnSessionChange` / `Disable` 关闭门禁并记 warning。
- `enum LunRawTextPresence { Unknown=0, KeyAbsent=1, ValueNull=2, ValueString=3 }`；只读属性 `RawTextPresence` 在构造、`OnGameLoadedNormal`、`OnNewGameStarted`、`TrySave`、`TryForceReset`、`Shutdown` 全路径维护：
  - 构造/重置读取前/`Shutdown`/外层 catch → `Unknown`；`Has` 抛异常或 `Get` 抛异常 → `Unknown`（`RawText=null`，不得当作键不存在/值 null）；`Has=false` → `KeyAbsent`；`Get` 成功返回 null → `ValueNull`；`Get` 成功返回具体字符串（含空串）→ `ValueString`；`OnNewGameStarted` 正常/异常 → `Unknown`；`TrySave`/`TryForceReset` 成功 → `ValueString`；`BadLocked` 保留原文时 `ValueString`（或 `Unknown`/`ValueNull` 按确认结果）。
- `TryForceReset(SaveSessionToken token, out string replacedRawText, out string error)`（受控强制重置，调试/测试用途）：
- 入口前置与 `TrySave` 相同（`TryPrepareWriteAccess`：活跃 → store 非 null → 空 runID 过渡刷新令牌 → `guard.TryValidate`）；`NotLoaded`/未活动/`Shutdown` 后/过期令牌/旧 store/旧 runID/错误代次全部拒绝且无任何后端调用。**R5：入口前置通过后、任何读写前立即 `testModeGate.TryAuthorize(store, runId, slotId, token, out gateError)`；默认关闭/失效返回 false、错误含“测试模式门禁拒绝”+原因、`Set/Get/Has=0`、字段/令牌不变。**
  - 仅允许 `Loaded` 与 `BadLocked`；校验 presence 与 `RawText` 一致、`Loaded` 必有 state、`BadLocked` 必无 state（不变量异常 fail-closed 拒绝）。
  - 默认目标：`LunStateCodec.TrySerialize(new LunState())` 后 `TryDeserialize` 生成**独立提交对象**。
  - 内存状态段（R2 正式采纳）：`Loaded` 时 `LunStateCodec.TrySerialize(state)`，失败立即拒绝（发生在任何存储调用之前）；`BadLocked` 记 `not_applicable`。
  - 原始存储内容确认（R1）：已确认三态直接映射 `absent`/`value_null`/`value_string`；`Unknown` 必须先只读重试 `backend.Has`/`backend.Get`（异常即拒绝，保留锁定/原文信息/`LoadError`/`Dirty`/令牌，不写状态键；重试仅局部证据，成功也只在整次重置成功后才统一更新字段）。
  - 快照（强制前置）：写入 `PreResetSnapshotKey` 后 `Get` 读回逐字符比对，失败即拒绝（不写状态键）；payload 固定前缀信封（`
` 分隔、原文/内存 JSON UTF-8 Base64），字段：`capturedUtc`（UTC ISO-8601）、`statusBefore`、`dirtyBefore`、`slotId`、`runId`、`tokenGeneration`、`storagePresence`、`storageRawLength`、`storageRawBase64`、`memoryStatePresence`、`memoryStateLength`、`memoryStateBase64`。日志含 `[存储原文段]` 与 `[内存状态段]`、原文/内存 JSON 全文与长度、元数据及快照校验结果。
- 写前再次校验令牌/身份；写状态键默认 JSON（异常不改字段/令牌，快照保留作证据）；成功才 `guard.BeginSession` 换发新令牌、**关闭测试模式门禁（`testModeGate.Disable()`，日志注明自动关闭）**并设置 `Status=Loaded`、`RawText=defaultJson`、`RawTextPresence=ValueString`、`Dirty=false`、`LoadError=null`；`replacedRawText` 为 `value_string` 原文字符串（空串保留），否则 null。
  - 失败不变量：任一失败/异常时内部 `state`/`Status`/`RawText`/`RawTextPresence`/`LoadError`/`Dirty`/当前令牌保持调用前值；不抛异常。成功只表示写入当前存档对象内存 `modData`（快照另读回校验），待游戏保存流程落盘（未验证磁盘持久化）。

#### 3.6.3 `DebugPanel.cs` M1 面板（`src/PlotExpansion/DebugPanel.cs`，依赖游戏 `ModHelper`）

- 面板 id `m1`、标题 `Plot Expansion · M1`、分类 `状态/修改/存档/测试`；`Register()` 仅在 `ModHelper.AddDebugPanel` 返回 true 后注册按钮（返回 false 只记 warning 且不注册任何按钮）；`Unregister()` 取消确认并 `RemoveDebugFunctions`。`DebugPanel(string modId, ModLog log, LunStateService service, RawTestWriter rawWriter)`（`RawTestWriter` 委托由 `Main.TryWriteRawForTest` 提供）。
- 按钮（共 21 个）：状态——打印模组信息（tall）、打印当前日期、打印服务状态与完整状态（tall；服务字段含 `IsTestModeEnabled(token)`、`TryCopyState` 全部字段与派生值）；修改——好感 ±10、成瘾 ±1、越界 +0.5/-1、切换白线/灰线、推进一个晋升机会；存档——保存状态（固定“写入当前存档对象内存 modData、待游戏保存流程落盘、未验证磁盘持久化”口径）、从当前存档对象内存重新读取（不重读磁盘；`Dirty=false` 直接调无参 `OnGameLoadedNormal()`；`Dirty=true` 同按钮限时两次点击确认）、打印存储原文与长度（按 `RawTextPresence` 四态分述）、**强制重置本模组数据（需先启用测试模式；tall；武装前与执行前检查 `IsTestModeEnabled`，默认拒绝）**；测试——写一条测试日志、运行规则自检（30 项纯函数断言，首行注明 M1-A rev2 口径不含 D-61/真实 ID）、旧会话令牌写入测试、**启用测试模式（仅测试副本，默认关闭；两击确认，`F9ConfirmAction.EnableTestMode` + `TryEnableTestMode`）**、**关闭测试模式（立即生效，`DisableTestMode`）**、**注入坏档并重新读取（仅测试副本，需先启用测试模式；tall；武装前/执行前检查门禁 + 固定载荷 `{"schema":1,"favor":-1}` + 两击确认 + 写后立即无参 `OnGameLoadedNormal()` 并验证 `BadLocked`/原文一致，重新读取后门禁自动关闭）**。
- 所有按钮经 `Wrap` try/catch（异常记 `Error` 并取消确认）、每次点击重读 `CurrentToken` 并经 `F9EntryToken` 入口校验；点击其他按钮取消旧武装；四个两击动作（强制重置/Dirty 重读/坏档注入/启用测试模式）各自独立武装共用同一 `F9ConfirmState`；面板不直接访问后端、`TestModeGate` 或 `PlayerStore.modData`（仅通过服务门禁方法）。

#### 3.6.4 `Main.cs` 接线（`src/PlotExpansion/Main.cs`）

- `OnEnable`：先 `EnsureStateService()`（创建 `ModHelperSaveBackend` + 默认关闭 `TestModeGate` + `LunStateService`，门禁为构造必填依赖并记录默认关闭日志），再 `new DebugPanel(ModId, Log, stateService, TryWriteRawForTest)` → `Register()`（成功记 `OnEnable：F9 调试面板已注册（Special → Plot Expansion · M1）。`），最后 `SubscribeLifecycleHooks()`（仍仅 `OnGameLoadedNormal`/`OnNewGameStarted`；不订阅夜切钩子、无自动保存）。
- `TryWriteRawForTest(string raw, out string error)`（R5 独立复核）：服务/门禁存在且 `IsActive` → `PlayerStore.HasInstance` → 后端可用 → `store=PlayerStore.Instance` 与 `token=stateService.CurrentToken` 均非 null → `testModeGate.TryAuthorizeTestWrite(store, GetRunId(store), GetSlotId(store), token, raw, out gateError)`（门禁默认关闭/失效、载荷非唯一固定载荷均拒绝）→ `Status==Loaded`；任一失败直接拒绝并 warning、**不调用后端 `Set`**；全部通过才以同一 `ModHelperSaveBackend.Set(ns, StateKey, TestModeGate.ApprovedBadPayload)` 写常量并 warning；不修改服务状态；仅测试注入使用。
- `OnDisable`：`Shutdown()`（含关闭测试模式门禁）→ 退订两钩子 → 清空服务/后端/门禁引用 → `Unregister()` → 日志；不写存储。

#### 3.6.5 M1-C-1 构建/测试证据与限制

- 构建：MOD 工程与测试工程均 **0 警告 0 错误**（原始输出 `tests/reports/m1-c/build-mod.txt`、`build-tests.txt`）；MOD 用 `-p:SkipModInstall=true` 未部署；构建产物 DLL 107,008 字节 SHA256 `a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3` 是历史报告记录（旧产物缺失、不可复现，已作废，详见 `tests/reports/m1-c-2/dll-hash-investigation.md`；r2 唯一候选为 `033b4a72...`）。
- 离线测试：**PASS 1161 / FAIL 0**、退出码 0（`tests/reports/m1-c/test-output.txt`）：原 1120 全部保留（920 + 第 23 组 140 + 第 24 组 30 + 第 25 组 30）；R5 新增第 26 组 `TestTestModeGate` S-110–S-121 **41 条**（默认关闭拒绝、显式启用、身份/令牌/会话变化拒绝并自动关闭、固定载荷唯一性、服务启用/重置/重读/新游戏/Shutdown 自动关闭、拒绝零后端调用、构造 null 门禁 fail-closed）。S-70–S-89 共 37 处通过 `EnableTestModeForFixture` 显式启用门禁（夹具准备，未改断言）。
- 兼容性说明：原 920 条中仅 **S-06** 因 M1-C-1 经批准新增唯一受控入口 `TryForceReset`，由“无公开 Reset/Clear/Force/Delete/Overwrite 入口”更新为“唯一 reset/force 类公开入口为 `TryForceReset(SaveSessionToken, out string replacedRawText, out string error)` 且签名精确、无其他重置类入口”（未删除、未弱化防护意图）；其余 919 条未改。
- 已知限制：`DebugPanel` / `Main` 依赖游戏 `ModHelper`/`StoreStation`/`PlayerStore`，离线测试工程不链接，面板交互（含启用/关闭测试模式、默认拒绝与自动关闭）与 `Main.TryWriteRawForTest` 独立复核仅编译检查 + 纯类/服务语义覆盖，真实 F9 交互待 M1-C-2；S-73 的 `Status=NotLoaded` 防御分支与 S-89 的内存序列化失败分支由测试程序反射注入覆盖（不暴露生产接口）；`Has/Get` 读取异常与成功读到 null 的 `BadLocked` 仅离线 Fake 覆盖；**未部署、未启动游戏、未接触真实存档、未订阅 `OnHandlingNightlyServicesLate`、未实现自动保存**。

## 4. 数值表

> 「是否已落盘」定义：**是（代码）** = 已写入仓库代码常量或实现；**仅文档** = 只写入 `docs/`（含规格），代码没有；**仅对话** = 仅对话记忆、仓库无记录；**待确认** = 文档明确列为未定。出处给到文件路径（有行号时给行号）；数值逐字抄自该处。

### 4.1 工程 / 环境

| 参数名 | 值 | 单位 | 出处 | 是否已落盘 |
|---|---|---|---|---|
| 模组 ID | `plot_expansion` | — | `src/PlotExpansion/manifest.xml` 第 3 行；`src/PlotExpansion/Main.cs` 第 13 行 | 是（代码 + manifest） |
| 模组版本 | `0.1.0` | — | `manifest.xml` 第 6 行 | 是（manifest） |
| 适用游戏版本 | `1.0.1` | — | `manifest.xml` 第 9 行 | 是（manifest） |
| 实机验证游戏版本 | `1.0.1.5`（Steam buildid `27316719`） | — | `tests/test-log.md` 第 11 行 | 仅文档（验证记录） |
| 目标框架 | `netstandard2.1` | — | `src/PlotExpansion/PlotExpansion.csproj` 第 15 行 | 是（工程） |
| 离线测试目标框架 | `net10.0` | — | `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` 第 11 行 | 是（工程） |
| 本机 .NET SDK | `10.0.405` | — | `docs/specs/len-v0.1-implementation-spec.md` 第 778 行；`tests/test-log.md` M0-01 | 仅文档（环境记录）；SDK 安装具体路径不在仓库（见第 8 节） |
| 存档键（计划） | `plot_expansion_lun` / `lun_state_v1` | — | `docs/PROJECT-HANDOFF.md` §3.7；`docs/plans/m1-implementation-plan.md` | 仅文档（M1-B 尚未实现） |

### 4.2 已在代码中固化的规则数值（`src/PlotExpansion/Core/`）

| 参数名 | 值 | 单位 | 出处 | 是否已落盘 |
|---|---|---|---|---|
| `FavorMin` / `FavorMax` | `0` / `100` | 点 | `LunRules.cs` 14–15 | 是（代码） |
| `AddictionMin` / `AddictionMax` | `0` / `12` | 点 | `LunRules.cs` 17–18 | 是（代码） |
| `ExposureMin` / `ExposureMax` | `0.0` / `30.0` | 越界值 | `LunRules.cs` 20–21 | 是（代码） |
| `ExposureStep` | `0.5` | 越界值 | `LunRules.cs` 22 | 是（代码） |
| `InspectionThreshold` | `30.0` | 越界值 | `LunRules.cs` 25 | 是（代码） |
| `ExposureForecastDays` | `5.0` | 天 | `LunRules.cs` 28 | 是（代码） |
| `RankMax` | `5` | 警衔等级 | `LunRules.cs` 30 | 是（代码） |
| `AdvancementOpportunityCount` / `LunState.OpportunityCount` | `6` / `6` | 个（机会①–⑥） | `LunRules.cs` 33；`LunState.cs` 16 | 是（代码；⑦ 不加入 v0.1） |
| `DefaultPatrolOpp7` | `"disabled"` | — | `LunState.cs` 19 | 是（代码） |
| `WeeklyFavorGainCap` | `20` | 好感 / 周 | `LunRules.cs` 36 | 是（代码） |
| `AdvancementFavorGain` | `20` | 好感 / 次晋升 | `LunRules.cs` 39 | 是（代码） |
| `MaxAddictionGainPerVisit` | `3` | 成瘾 / 次来访 | `LunRules.cs` 42 | 是（代码，**旧规则**；现行 D-61 为每周 +2，见 4.3） |
| `SanapusItemId` | `"item_black_injector"` | 字符串 | `LunRules.cs` 45 | 是（代码，**与真实 ID 冲突**；真实 `black_injector`） |
| `SanapusAddictionReduction` | `10` | 成瘾 | `LunRules.cs` 48 | 是（代码） |
| `OkomoxiInjectorItemId` | `"item_pink_alt_injector"` | 字符串 | `LunRules.cs` 51 | 是（代码，**与真实 ID 冲突**；真实 `pink_alt_injector`） |
| `OkomoxiAddictionReduction` | `1` | 成瘾 | `LunRules.cs` 54 | 是（代码） |
| `OkomoxiMinPurityPercent` | `45.0` | % 实际纯度 | `LunRules.cs` 57 | 是（代码；仅代码判据，未实机核对） |
| `OverreachContrabandUnitValue` | `50` | 价值 / 越级等级 | `LunRules.cs` 60 | 是（代码） |
| 成瘾档 `addictionTier` | 0 → 0；灰线 1–4 → 1；5–8 → 2；9–12 → 3 | 档 | `LunRules.cs` 68–97；`docs/decisions/decisions.md` D-21 | 是（代码） |
| 每日越界增量 `dailyExposureRate` | 档 0 → `0.0`；档 1 → `1.0`；档 2 → `1.5`；档 3 → `2.0` | 越界值 / 天 | `LunRules.cs` 103–116 | 是（代码） |
| 周五外推公式 | `E = V + 5 × dailyExposureRate`；`V ≥ 30` 或 `E ≥ 30`（含等号）触发 | — | `LunRules.cs` 121–156；D-25 | 是（代码） |
| 服务扣好感（目标 2/3/4/5 级） | `10 / 20 / 30 / 40`（负向） | 好感 | `LunRules.cs` 547–562；D-28 | 是（代码） |
| 服务加越界（目标 2/3/4/5 级） | `1 / 2 / 3 / 4` | 越界值 | `LunRules.cs` 565–580；D-28 | 是（代码） |
| 越权额外越界 | 越级 > 0 → `+1`（不按越几级叠加） | 越界值 | `LunRules.cs` 590–599；D-28 / D-29 | 是（代码） |
| 越权成瘾品价值 | `50 × 越级等级` | 价值 | `LunRules.cs` 602–605；D-29 | 是（代码） |
| 警衔公式 | `min(5, 机会 1..6 中 done 的数量)` | 级 | `LunRules.cs` 476–506；D-37 | 是（代码） |
| 晋升好感奖励 | `+20` / 个（不受每周 +20 上限约束） | 好感 | `LunRules.cs` 513–542；D-09、D-37 | 是（代码） |
| 每日 tick 去重水位 `lastExposureTickDay` | 默认 `0`；仅 `day > 该值` 且 `day >= 1` 执行并写回 `day` | 游戏日 | `LunState.cs` 46；`LunRules.cs` 193–229；D-54 | 是（代码） |
| 白线 / `pre` / 冻结日 / 已达 30 的 tick | 不涨越界，但仍推进水位 | — | `LunRules.cs` 193–229 | 是（代码） |

### 4.3 仅在文档 / 待确认的规则数值

| 参数名 | 值 | 单位 | 出处 | 是否已落盘 |
|---|---|---|---|---|
| 成瘾每周总增加上限（D-61） | `+2` / 自然周（周一–周日） | 成瘾 | `docs/decisions/decisions.md` D-61；规格 §5.1 第 281 行；`docs/systems/variables.md` §1.3 | 仅文档（代码仍为旧 +3） |
| 三源各自上限 | 购买 `+1`、上缴 `+1`、越权 `+1`；单源 +1、两源 +2、三源全有效仍只 +2 | 成瘾 | D-51、D-61；规格 §5.1 第 276–289 行 | 仅文档（代码按来源各 +1，但无每周 +2 夹取） |
| 成瘾增加优先于减少 | 任一来源有效增加（含额度已满后的第三来源）则本次所有减少不生效、不抵消、不结转 | — | D-53、D-61 | 部分（代码已实现“任一来源增加优先”，未实现 D-61 的每周上限与“第三来源”新语义） |
| 成瘾减少：赛纳普斯 | `−10` | 成瘾 | D-52、D-55；规格 Q-12 | 是（代码 10，但常量 ID 为旧写法） |
| 成瘾减少：奥克莫吸注射器 | `−1`，须同时真实纯度 `≥45%`、实际欣快度 `=0`、实际毒性 `=0` | 成瘾 / 条件 | D-55、D-60；规格 Q-14 | 部分（代码只判纯度 ≥45 与 ID；无欣快/毒性条件） |
| 成瘾减少去重 | 同一来访同一物品 ID 最多计一次；不同 ID 分别计；不跨来访 | — | D-52、D-55；`LunRules.cs` 370–410 | 是（代码，`Visit.ReductionItemIds`） |
| 低药效阈值 | 实际欣快度 `≥1000` 有效；`<1000` 不增加；`750–999` 记录 `lowPotencyFeedbackPending=true`，下次来访专门台词反馈后清理 | 欣快度 | D-58、Q-15；规格 §5.1 第 220 / 272 / 302 行 | 设计已定；字段属 M1-B 状态模型/编解码（尚未落盘，仅数据，无业务逻辑）；触发/反馈/清理属 M4；当前代码均无 |
| 欣快度等级阈值 | `GetEuphoriaLevel`：0 = `<750`、1 = `750–999`、2 = `1000–1599`、3 = `1600–2199`、4 = `≥2200` | 等级 | 规格 §4.1 第 184 行；`docs/systems/variables.md` 第 83 行 | 仅文档（反编译结论） |
| 毒性死亡阈值（MOD 自定义） | 实际毒性 `≥750` 触发死亡结局；`<750` 暂不触发 | 毒性 | D-59、Q-16；规格 §5.1 F-17B、F-33 | 仅文档（M11 / M4 实现；事件本体留空） |
| 原版毒性 API | `ChemicalFeedbackHelper.IsToxic(item)` = 总量 `≥750`；`IsLethal(item)` = 总量 `≥1000`（**不得用于 MOD 死亡判定**）；`GetLethalDose` = `floor(总量 / 1000)` | — | 规格 §4.1 第 184 行 | 仅文档（反编译核实） |
| 梦尘 / 芬太片购买纯度门槛 | 具体数值未确认（仅示例：45% 通过、0% 拒绝） | % 真实纯度 | 规格 Q-16 / T-16 | 【不确定】（T-16 待确认；不得擅自设为 45%） |
| 化学成品纯度品级阈值 | 99 / 90 / 80 / 60 / 45 / 30 → `lab_pure` / `pharma_grade` / `near_pharma` / `street_standard` / `cut_product` / `junk_grade` / `starch_grade` | % | 规格 §4.1 第 184 行 | 仅文档（反编译核实） |
| 化学成品检测固定范围 | 仅 `dream_dust`、`fanta_pill`、`pink_alt_injector` | — | D-57；规格 §5.1 | 仅文档 |
| 移除的储水容器（7 种） | `mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` | — | D-57；规格 §5.1 第 274 行 | 仅文档 |
| `bottled_water_premium` | 是否也排除未确认 | — | Q-16 / T-16 | 【不确定】（T-16 待确认） |
| 购买预算公式 | `随机(10–50) + 2 × 天数 + 25 × 警衔` | 信用点 | D-14；`docs/systems/variables.md` §1.6 | 仅文档（代码未实现购买流程） |
| 购买 / 交违禁品好感 | 购买 `+10`、交违禁品 `+10`；每周上限 `+20` | 好感 | D-09、D-15、D-34；`variables.md` §1.1 | 部分（`WeeklyFavorGainCap=20` 常量在；流程未实现） |
| 交违禁品累计 500 | 500 价值结算；白线全部违禁品、灰线不含 `dream_dust` 与 `fanta_pill` | 价值 | D-34–D-36；`variables.md` §1.7 | 仅文档 |
| 盘查预警门槛 | 到店好感 `≥30` 自动播报；不占额度、不在菜单 | 好感 | D-19 | 仅文档（条件判断未实现） |
| ⑦ 屠夫巡逻 | v0.1 不加入；`patrolOpp7` 预留 `"disabled"` | — | Q-04；`LunState.cs` 16–19 | 是（代码预留字段）；巡逻日待定 |
| 设计文档列出的“7 个晋升机会” | 设计表列 7 个；v0.1 只实现 6 个机会（①–⑥） | 个 | `docs/character/len.md` §八；`docs/decisions/decisions.md` D-37；规格 Q-04 | 范围差异（见第 9 节末尾说明，不按冲突计） |
| 成瘾液体的欣快 / 毒性 | `liquid_fanta`：欣快 10.0 / 毒性 2.0；`liquid_nightmare_extract`：欣快 0.25 / 毒性 4.0；`liquid_nightmare_cap_mush`：欣快 0.1 / 毒性 0.6 | 原版液体数值 | `docs/systems/variables.md` 第 81 行；规格 Q-15 | 仅文档（游戏反编译数据） |
| 奥克莫吸默认纯度（预置） | `45–60`（`SetNomoreInjectorPurity(45, 60)`） | % | 规格 §4.1「奥克莫吸注射器」行 | 仅文档（反编译核实） |
| 例行评查 ±1 | 最多 `±1` 好感；白线报 3 级后周六一次 | 好感 | D-41–D-43 | 仅文档 |
| 错过的晋升 | 最多允许错过 `2` 个；错过 `≥3` 个最高只能到 `4` 级 | 个 / 级 | D-37；`variables.md` §1.7 | 仅文档 |
| R-01–R-07 具体数值 | 未补全 | — | 规格 §6.1 / §3.8、`docs/PROJECT-HANDOFF.md` §3.8 | 【不确定】（待创作者确认） |
| 精确“实际欣快度=0 / 实际毒性=0”的读取 API | 公开 API 只给阈值化等级（`<750`）；精确 0 的读取方式未定 | — | T-15；规格 §4.1 第 184 行 | 【不确定】（待小D核实；确认前不得把等级 0 / `IsToxic` false 当 0） |
| T-16 其余未决项：不合格 `pink_alt_injector` 处理、低药效反馈同场组合边界、死亡事件本体阶段 | 未确认 | — | Q-16 / T-16 | 【不确定】（待创作者确认；死亡事件本体沿用 Q-10 留空） |

---

## 5. 代码文件地图

| 路径 | 职责 | 状态 | 备注 |
|---|---|---|---|
| `src/PlotExpansion/Main.cs` | `IMod` 入口：日志、F9 面板注册/注销、M1-B 状态服务与适配器、2 个生命周期钩子订阅/退订、R5 默认关闭测试模式门禁、受控测试写入委托 `TryWriteRawForTest` | 已更新（M0 + M1-B-3 + M1-C-1 `5e102d0` + R5/R6 修订 `4774775`；ChatGPT 第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未实机） | `OnEnable` 先 `EnsureStateService()`（后端 + 默认关闭 `TestModeGate` + 服务）再创建/注册 `DebugPanel(ModId, Log, stateService, TryWriteRawForTest)`，仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`；`OnDisable` 先 `Shutdown`（含关闭门禁）再退订、最后卸载面板；`TryWriteRawForTest` 独立复核活动/存档对象/当前令牌/门禁/固定载荷/`Loaded` 后写常量；无夜切/自动保存/剧情逻辑 |
| `src/PlotExpansion/DebugPanel.cs` | M1 F9 面板（四分类：状态/修改/存档/测试，**21 按钮**，含启用/关闭测试模式；两击确认、`Dirty` 重读确认、门禁检查、日志与异常捕获） | 已重写（M1-C-1 `5e102d0` + R5 修订 `4774775`；ChatGPT 第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未实机） | 面板 id `m1`、标题 `Plot Expansion · M1`；注册失败不注册按钮；所有按钮入口校验/异常捕获；`Dirty=false` 重读直接执行、`Dirty=true` 限时两次点击确认；“启用测试模式（两击确认）/关闭测试模式（立即生效）”；强制重置/坏档注入武装前与执行前检查 `IsTestModeEnabled`（默认拒绝）；依赖 `ModHelper` 无法离线实例化 |
| `src/PlotExpansion/Core/LunState.cs` | `LunState` 及子对象的纯数据模型 | 已完成（M1-B-1，创作者验收通过；未实机） | 新增顶层 `LowPotencyFeedbackPending` 与全部 `[JsonProperty]`；仅修两处旧注释；常量/逻辑同 M1-A rev2 |
| `src/PlotExpansion/Core/LunRules.cs` | 纯函数规则层（成瘾 / 越界 / tick / 好感 / 服务 / 晋升） | 已完成（M1-A rev2，已审查+验收；未实机） | 635 行；`MaxAddictionGainPerVisit=3`、无 D-61 每周 +2 夹取、治疗常量 `item_*` 为旧写法；未接入 `Main.cs` |
| `src/PlotExpansion/PlotExpansion.csproj` | MOD 工程配置与构建后自动安装 | 已完成（M0 + M1-B-1 依赖引用） | netstandard2.1；引用 3 个游戏 DLL + `Newtonsoft.Json.dll`（均 `Private=false`，不打包）；`InstallMod`；`SkipModInstall` 开关 |
| `src/PlotExpansion/manifest.xml` | 模组清单 | 完成（M0） | `plot_expansion` / `Plot Expansion` / `garsbary` / `0.1.0` / 适用 `1.0.1` / 程序集 `PlotExpansion.dll` |
| `src/PlotExpansion/local.props.example` | 本机 `GameDir` 配置模板 | 完成 | `local.props` 不入库（`.gitignore`） |
| `src/PlotExpansion/README.md` | 工程说明 / 构建 / 进游戏验证 / 测试纪律 | 进行中 | 已更新为 M0 工程骨架 + M1-A rev2 规则内核（未接入、未实机）；旧“仅 M0”冲突已消解 |
| `src/.gitkeep` | 占位 | 完成 | — |
| `tests/PlotExpansion.Tests/Program.cs` | 离线单元测试（规则 + JSON 编解码 + 会话守卫 + 状态服务 + M1-C-1 强制重置/确认状态机/Dirty 重读语义 + R5 测试模式门禁） | 已更新（M1-C-1 `5e102d0` + R5 修订 `4774775`；ChatGPT 第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；未实机） | 约 5000 行；**1161 条**（原 920 保留：401 + A 286 + G 102 + S 131；第 23 组 140 + 第 24 组 30 + 第 25 组 30 + R5 第 26 组 41）；`ServiceContext` 注入 `TestModeGate`；S-70–S-89 共 37 处夹具显式启用门禁；S-06 适配唯一受控 `TryForceReset`；**未覆盖 D-61 结算 / 购买检测 / M4 反馈业务 / 真实 F9 面板** |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 测试工程 | 已更新（M1-C-1 链接 `PanelActionConfirm.cs` + R5 链接 `TestModeGate.cs`） | net10.0；链接 `LunState.cs`、`LunRules.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`PanelActionConfirm.cs`、`TestModeGate.cs`、`LunStateService.cs`；引用游戏 `Newtonsoft.Json.dll`（`Private=true` 仅复制到被忽略的测试 bin） |
| `tests/reports/m1-c/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt` | M1-C-1 修订报告与原始构建/测试输出 | 完成（小D报告；第一轮审查暂不通过已修订；第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未实机） | `5e102d0` + `4774775`；编译 0 警告 0 错误；离线 **1161 PASS / FAIL 0**（原 1120 保留 + 第 26 组 41）；`test-output.txt` 1376 行 |
| `tests/reports/m1-a-rev2/report.md` | M1-A rev2 批次报告（行为、编译、测试、风险） | 完成（ChatGPT 审查通过、创作者验收通过；未实机） | 2026-12-25 验收；`0b6ad2c`；报告原文不改 |
| `src/PlotExpansion/Core/PanelActionConfirm.cs` | M1-C-1 纯确认状态机与入口令牌解析 helper（无游戏依赖） | 新增（`5e102d0`；R5 修订 `4774775` 新增 `F9ConfirmAction.EnableTestMode`；第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未实机） | `F9ConfirmAction`、`F9EntryToken`（`TryResolveEntryToken`）、`F9ConfirmState`（15 秒窗口、绑定令牌引用/代次/runID/slot/store 引用、`TryArm/TryConfirm/Cancel`、一次性消费、只读绑定属性）；不触碰服务或存储 |
| `src/PlotExpansion/Core/TestModeGate.cs` | R5 测试模式门禁（纯 C#，无游戏依赖） | 新增（`4774775`；小D报告完成并提交；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未实机） | 默认关闭、仅内存不持久化；`ApprovedBadPayload={"schema":1,"favor":-1}`、`IsApprovedPayload`、`TryEnable`（绑定 store 引用/runID/slotId/令牌引用与代次）、`TryAuthorize`（不一致自动关闭）、`TryAuthorizeTestWrite`（先门禁后固定载荷）、`Disable` |
| `tests/reports/m1-a-rev2/build-mod.txt`、`build-tests.txt` | 原始编译输出 | 完成 | 各 9 行；0 警告 0 错误 |
| `tests/reports/m1-a-rev2/test-output.txt` | 离线测试原始输出 | 完成 | 430 行；PASS 401 / FAIL 0 |
| `tests/reports/m1-a/report.md` 等 4 个文件 | M1-A 初版旧规则报告 | 完成（历史） | 顶注已说明被 `m1-a-rev2` 取代；不回改 |
| `tests/test-log.md` | 游戏内验证记录（只记实际游戏内看到的结果） | 进行中 | M0-01–M0-08 通过；T-02 起全部“未验证”；T-14 / T-17 已于 2026-12-25 同步文字 |
| `tests/screenshots/m0-*.png` | M0 实机验证截图 4 张 | 完成 | `m0-f8-logs.png`、`m0-f9-panel.png`、`m0-mod-detail.png`、`m0-mod-scan.png` |
| `docs/specs/len-v0.1-implementation-spec.md` | 伦警官线 v0.1 实现规格（825 行） | 进行中 | 状态行已同步 M1-A rev2 审查+验收通过；正文 §4.1 / §5.1 / Q / T 已到 D-61 |
| `docs/decisions/decisions.md` | 已定决定 D-01–D-61、待定 O-01–O-08、撤回表 | 进行中 | 头部已更新到 D-61；O 列表与 Q 答复有重叠（冲突第 4 条） |
| `docs/systems/variables.md` | 全局变量与数值说明（219 行） | 进行中 | 已同步 D-61、购买分类、检测、阈值、死亡判定 |
| `docs/character/len.md` | 伦警官线规则与台词设计（181 行） | 进行中 | 已同步 2026-12-25 规则；7 个晋升机会为设计全貌，v0.1 代码只 6 个 |
| `docs/character/butcher.md` | 屠夫线设计定稿 | 完成（设计） | 代码未开始；不在 M1 |
| `docs/character/others.md` | 乔治奥 / 索耶 / 埃莉诺 / 杰克逊资料 | 完成（设计） | 按需引用 |
| `docs/story/timeline.md` | 剧情时间线与固定日程 | 完成（设计） | 伦 v14 口径；屠夫首访 D14 起每 7 天 |
| `docs/systems/dependencies.md` | 角色 / 剧情依赖关系 | 完成（设计） | 设计层面，不含接口 |
| `docs/story/story-flow.html` | 单文件离线可视化流程图（v14） | 进行中 | 21 泳道 / 182 节点 / 165 边；2026-12-25 只同步规则摘要文字；seed JSON 结构未变；历史节点文本可能仍有旧表述（见第 11 节） |
| `docs/story/story-flow.md` | 流程图说明 / 打开方式 | 完成（设计） | — |
| `docs/plans/m1-implementation-plan.md` | M1 三批（A/B/C）实施计划（193 行） | 进行中 | 顶部状态已同步验收；文末 §五已加 2026-12-25 历史注记（旧规则仅作历史） |
| `docs/plans/m1-addiction-tick-revision-plan.md` | M1-A rev2 最小改动方案（147 行） | 完成（已批准、已实施记录） | 顶部有 D-61 历史注记；正文旧 `item_*` / +3 为当时记录，不回改 |
| `docs/project-plan.md` | 项目目标、优先级、阶段路线图（162 行） | 进行中 | 顶部更新 2026-12-25；§1 现状表已同步 M0 完成 + M1-A rev2 验收通过 |
| `docs/PROJECT-HANDOFF.md` | **项目权威交接文档**（11 章 + 附录 A/B） | 进行中 | 最后更新 2026-12-26（rev5 纯文档修订）；已同步 M1-C-1 第二轮审查结果（R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未部署/未实机）、M1-C 方案 rev6（D-C-1～D-C-8 决定、R2 采纳、R5 门禁）、前序 M1-A rev2 与 M1-B 审查+验收通过、D-61/购买检测规则未进代码、未确认构想；与本文件互链 |
| `docs/HANDOFF-小D.md` | **小D技术工作交接文档**（本文件） | 进行中 | 代码结构、提交历史、测试证据、技术调查、待办、未确认构想标记、冲突清单、新窗口启动清单 |
| `README.md`（仓库根） | 项目首页与快速入口 | 进行中 | 首屏状态已同步 M1-A rev2 审查+验收通过；已加入两份交接文档入口 |
| `CHANGELOG.md` | 更新日志（270 行） | 进行中 | 最新两条 2026-12-25：购买/检测规则、D-61；均注明“代码未修改” |
| `.gitignore` | 排除构建产物、本机配置、反编译转储等 | 完成 | 排除了 `bin/`、`obj/`、`local.props`、`*.dll`、`probe/`、`*.il` 等 |
| `src/PlotExpansion/Core/LunStateCodec.cs` | M1-B-1 JSON 编解码与严格校验 | 已完成（创作者验收通过） | `1cfa80d`；M1-B-1 报告 `tests/reports/m1-b-1/`；未实机验证 |
| `src/PlotExpansion/Core/SaveSessionGuard.cs` | M1-B-2 会话令牌 / 防串档 | 已完成编码，创作者验收通过 | `15056b7`；M1-B-2 报告 `tests/reports/m1-b-2/`；未实机验证 |
| `src/PlotExpansion/LunStateService.cs` | 存档服务：读档/坏档锁定/事务式 `TryMutate`/`TrySave`/`TryCopyState`/`Shutdown` + **M1-C-1 只读 `RawTextPresence`、`TryForceReset`、`PreResetSnapshotKey`/`PreResetSnapshotPrefix`、R5 门禁方法** | M1-B-3 已通过审查+验收（`fe04d4f`）；**M1-C-1 初版 `5e102d0` + 修订 `4774775` 小D报告完成并提交；ChatGPT 第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；未实机** | 约 1360 行；构造强制注入 `TestModeGate`（null 抛异常）；`TryForceReset` 仅 `Loaded`/`BadLocked`、写前 `TryAuthorize`（默认关闭/失效拒绝零后端调用）；三态确认+`Unknown` 重试；双段快照写入+读回逐字符校验；内存状态序列化失败拒绝；成功换发新令牌并关闭门禁；`TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；仍未暴露公开 `LunState` 状态属性/字段 |

---

## 6. 已确定的设计决定及理由

> 完整条文见 `docs/decisions/decisions.md` 与 `docs/PROJECT-HANDOFF.md` §3 / §9；这里只列骨架与文档写明的理由。**文档只写规则、未写取舍理由的，已如实标注**。

### 6.1 分线与前期（D-01–D-05）

- 分线只看成瘾：D23 之后成瘾 0 = 白线，≥1 = 灰线（D-01）。
- 只有 D12 遇袭、D16 复职、D23 伤没好全三次机会；三次都给普通药或拒绝 → 永远白线；给过成瘾药 → 灰线（D-02）。
- 灰线治到 0 回白线，下次周五先补「戒瘾感谢」，回白后不再转灰；白线成瘾恒 0、只把成瘾品当业绩上缴（D-03、D-05）。
- v14 规则只作用于分线后周五到访；D12 / D16 / D23 与更早的事不变（D-04）。
- 理由：`docs/decisions/decisions.md` 与 `docs/character/len.md` 直接写为规则；“三次机会用完即止”“回白不再转灰”用于避免无限转线。文档未另写更长的取舍论证。

### 6.2 周五到访（D-06–D-13）

- D16 复职后的第一个周五 D19 起每周五一次、雷打不动；D19 首访 0 级（D-06）。
- 三段式：开场（戒瘾感谢 → 解释晋升 + 报级 + 口头提功能 → 盘查预警）→ 购买 → 近况三选一（需要帮助 / 交违禁品 / 没事）（D-07）。
- 每次周五 1 次服务 + 1 次交违禁品；用掉一项后回「还有事吗」，只给剩余项 + 常驻「算了 / 还帮不上忙」；点「没事」伦才走（D-08）。
- 每周好感上限 +20（购买 +10、交违禁品 +10）；晋升事件各 +20 另计（D-09）。
- 购买阶段按铃 = 结束购买、进入近况；进入近况后按铃失效，只能选「没事」；普通顾客与屠夫线不变（D-10）。
- 晋升演示全部删除，白 / 灰线都只在报级时口头提新功能，不占额度、不扣好感、不涨越界（D-11）。
- 结算时点：好感 / 越界当场；成瘾对话结束；500 累计与越界判定在对话结束（D-12）。
- 菜单按到店快照（警衔 + 成瘾档）生成，好感不够的项置灰（D-13）。

### 6.3 购买与预算（D-14–D-19；D-56–D-61）

- 预算 `随机(10–50) + 2 × 天数 + 25 × 警衔`；预算内、清单上的都收、照价付钱；购买 +10 好感（D-14、D-15）。
- 白线清单：食物 + 烟；不收赛纳普斯 / 奥克莫吸、常规「止痛药」池 / 任何麻醉品、任何水容器（D-16）。
- 灰线清单（2026-12-25 修订）：食物、烟、酒 + 常规「止痛药」池 4 件 + 特殊 2 件（D-17）：
  - 常规池 = 带麻醉品标签（`NARCOTIC`）的 `pink_injector`（不检测）、`pure_white_injector`（不检测）、`dream_dust`（检测真实纯度 / 实际欣快度 / 实际毒性）、`fanta_pill`（同前）；
  - 特殊 = `pink_alt_injector`（检测三项；真实纯度 ≥45% 且实际欣快度=0 且实际毒性=0 才 −1，否则无治疗效果）与 `black_injector`（−10，不检测）；
  - 7 种储水容器一律拒收、不检测；旧水检测规则删除。
- **烟 / 酒不是成瘾品**、不增加成瘾度：烟是白 / 灰线都含的普通日用品；酒只在灰线，用于人物状态 / 剧情表现（D-18、D-56）。**「止痛药」只是剧情暗语，不是游戏物品 ID / 分类**，程序不得创建或检查虚构的「止痛药」物品 ID（D-56）。
- **化学成品检测**：伦只测真实纯度、不相信玩家改过的显示等级 / 标签（原版 `GetPurityGradeDifference` 就是识破改标签的依据），真实纯度不达购买要求则拒收；但检测纯度不代表能识别具体成分（D-57）。
- **成型机原液规则**：配方只决定成品物品 ID，药效只由原液实际成分决定；`ChemFinisherRecipe.CanOutput` 只查液量与干燥、不查活性成分；同一成品 ID 可因原液不同而有完全不同的真实纯度 / 欣快度 / 毒性，不能凭成品 ID 判药效（D-57，保留 100% `liquid_nomore` → `dream_dust` 纯度 0 拒收；45% `liquid_dream_cap_extract` + 55% `liquid_nightmare_extract` → `dream_dust` 纯度 45% 通过但可能高毒致死两个示例）。
- **欣快度 → 成瘾增加与低药效反馈**：`dream_dust` / `fanta_pill` 按成品实际欣快度：≥1000 才有效；<1000 不增加；750–999 不增加但置 `lowPotencyFeedbackPending=true`，下次来访专门台词反馈后清理；不得靠当前成瘾度反推；不叠加连续低药效惩罚（D-58）。
- **毒性死亡判定**：实际毒性 ≥750 触发死亡结局，<750 暂不触发；这是 MOD 自定义门槛，不得改回原版 1000（`IsLethal`），不新增 750 以下中毒 / 不适状态；欣快度与毒性独立（D-59）。
- **奥克莫吸三条件**：`pink_alt_injector` 只有在真实纯度 ≥45% 且实际欣快度=0 且实际毒性=0 时才 −1，否则无治疗效果；`liquid_nomore` 只是瓶内液体 / 活性成分，不是独立物品（D-60）。
- **成瘾每周总增加上限 +2（D-61）**：D23 分线后的灰线每个自然周（周一–周日）成瘾度累计增加最多 +2；当前每周只有一次周五来访，因此限制同次三源合计；三源仍独立各 +1，单源 +1、两源 +2、三源全有效仍只 +2；未使用额度不结转、不产生负额度、不影响下一周，下一周重新计算；不得通过来源顺序 / 数量 / 不同 ID 绕过；分支前 D12、D16、D23 规则不受影响；成瘾度仍限制在 0–12。**该规则仅文档确认，尚未进入 C# 代码，也无针对 D-61 的离线测试**。
- **增加优先于减少**：任一来源产生有效增加，本次所有成瘾减少不生效、不抵消、不结转；即使前两个来源已达 +2，第三个来源的有效增加行为仍属有效增加，不得因此允许减少生效。**文档写明的叙事依据**：玩家一边给伦警官解毒药、一边又给他毒品并要求越权办事，等于一边帮助他戒断、一边利用他的依赖，两种行为不能同时获得收益（D-53，创作者 2026-12-24 确认）。
- 盘查预警：1 级解锁、不在菜单、不占额度；每次周五到店好感 ≥30 才自动播报 `x 天`；<30 跳过、不补报；白线也播（D-19）。

### 6.4 成瘾（D-20–D-23、D-51–D-55）

- 成瘾 0–12，只有灰线会涨；到 12 再给仍为 12（D-20）。
- 成瘾档 1（1–4）、2（5–8）、3（9–12）；决定每日越界 +1 / +1.5 / +2 与可越权级数 1 / 2 / 3（D-21）。
- 治疗：赛纳普斯 `black_injector` −10；奥克莫吸注射器 `pink_alt_injector` −1（原 −2 已撤回）；归 0 回白；**治瘾不清越界，清查不清成瘾**（D-22）。
- 成瘾减少按物品 ID 每次来访去重；同次来访同 ID 只计一次、不同 ID 分别计；去重记录 `visit.reductionItemIds` 只属当前来访（D-52）。
- 每日越界 tick 持久化去重 `lastExposureTickDay`；未达门槛、`liquid_nomore` 或未知 ID 不记减少也不占去重名额（D-54、D-55）。
- D-23 旧“致死看实际成分（芬太片纯度 ≥75% / 梦尘掺梦魇菇萃取液）”已被 D-59 的“实际毒性 ≥750”取代（见第 7 节）。

### 6.5 越界与内部清查（D-24–D-27）

- 越界来源：服务按目标等级 2/3/4/5 级 +1/+2/+3/+4；越权再 +1；灰线每日按 `dailyExposureRate` +1/+1.5/+2（由 `addictionTier` 查表）；白线 `dailyExposureRate = 0`（D-24）。
- 周五对话结束取结算后的 `V`：`V ≥ 30` 或 `E = V + 5 × dailyExposureRate ≥ 30`（含等号）→ 触发（D-25）。
- 触发后 `V` 清零，每日增长冻结到下周三清查结束（周四恢复）；周日伦递纸条 → 下周三督察上门，只看柜台、4 题对账、D+4 结算（D-26）。
- 结果：漂亮过关 / 勉强过关 / 翻车（伦被捕、线断）/ 卖人拿赏金；越界只与清查有关（D-27）。
- 理由：`V ≥ 30` 或外推到下周三会到 30 都触发，避免“周五刚好差一点、下周继续涨”的漏洞；`E` 公式与冻结时点是 `docs/decisions/decisions.md` / 规格明确写定的数值规则。

### 6.6 服务与越权（D-28–D-33）

- 服务数值：盘查预警免费；盘查替换 −10 / +1；物资自取（收缴）−20 / +2；证据消除 −30 / +3；物资自取（治安部）−40 / +4。越权：好感按目标等级扣，越界目标等级基础 +1（D-28）。
- 越权（灰线）：按成瘾档可越 1 / 2 / 3 级；每超一级付 `50 × 越级等级` 成瘾品、整笔只 +1 成瘾；越级 0（本职）不收、不 +1；白线不能越权（D-29）。
- 盘查替换由伦亲自来，只转一圈、不翻店；不替换内部清查 / 例行评查；已生效时置灰（D-30）。
- 物资自取：前置 = 已翻出垃圾场隐蔽储物格（没翻出 → 返回重选、不扣）；下周一刷入；不限期；免费；L3 池不含食物；不走拾荒刷新池（D-31）。
- 证据消除：当场扣 −30 / +3（灰线另按越级收成瘾品）；次日夜间生效，按「王尔德善后人 II 级」幅度降低犯罪嫌疑度；夜报排在王尔德善后人之前；没证据也能点（D-32）。
- 服务费用不退：说好即定，好感 / 越界当场扣，事件必然发生（D-33）。
- 理由：文档只写规则，未展开取舍论证（见各自条目）。

### 6.7 交违禁品（D-34–D-36）

- 每次周五 1 次；点一次交易收走柜台 / 交易池里所有违禁品与赃物，+10 好感；「算了」返回、不算次数（D-34）。
- 白线收所有违禁品；灰线收所有违禁品，但 `dream_dust`（一小瓶梦尘）与 `fanta_pill`（芬太片）他留着自己用（仍算成瘾品，交 → 成瘾 +1）（D-35）。
- 累计 500（晋升③）：白线按全部违禁品价值；灰线按全部但不含 `dream_dust` 与 `fanta_pill`；对话结束结算；够了记完成、下周五报 3 级；不够下次继续累计（D-36）。

### 6.8 晋升与例行评查（D-37–D-43）

- 设计有 7 个晋升机会（① 值夜班、② 换警棍电池、③ 上交累计 500 违禁品、④ 举报卖违禁品的商人、⑤ 退休派对、⑥ 社区维稳、⑦ 屠夫巡逻），每个 +20 好感；错过不补；最多允许错过 2 个；错过 ≥3 个最高只能到 4 级（D-37）。
- v0.1 **只实现六个机会（①–⑥）**；⑦ 不加入、不计数、不计错过（Q-04；`LunState.OpportunityCount = 6`、`DefaultPatrolOpp7 = "disabled"`）。
- ① D20（周六）；② 周二（灰线 D30 / 白线 D44）；③ 周五交违禁品时做成、下周五报；④⑤ 玩家触发、不锁日、下周五报；⑥ 固定周六–周日–周一，与电池错开几周；⑦ 待定（D-38）。
- 报级规则：上次上门后完成过晋升 → 下个周五开场解释（一周多件只讲最后一件）+ 报目前最高等级 + 口头提新功能（D-39）。
- ① 错过：D20 没给咖啡因药片 → 直接错过、不补（D-40）。
- 例行评查：只做方案 1；白线报 3 级的那个周五后的周六做一次（`lun_s4`），全流程只一次；不绑 2/4 级、无评查二、无冷却；灰线没有评查（D-41）。
- 评查结果：好评 / 合格 / 留察，最多 ±1 好感；不断线、不碰越界；3 题“你怎么评价伦警官”（D-42）。
- 同周撞车：周六评查 → 周日纸条 → 下周三清查，互不取消（D-43）。

### 6.9 屠夫线（D-44–D-50，仅设计定稿，代码未开始）

- 第 14 天起每 7 天一次；带失窃标记的肉；好感是隐藏的“可靠度”（D-44）。
- 好感账本：买肉 +10（5 次封顶 +50）+ 7 件委托 5/6/7/8/8/8/8（+50）+ 杂活 +2（5 次封顶 +10），硬封顶 100；举报 −100；和解 +100 回 0（D-45）。
- 举报：赏金 450；通缉令打叉；不能重复举报；三阶段从举报日 D0 起算（D-46）。
- 三阶段关键日期：D2 断电 + 纸条；D5 收账（125 为档位分界，250 为结清）；D6 收余额；D7 砸店 + 夜禁；D9 卖枪（240 → 180）；D10 可疑盘查员；D12 阶段三；D13 伦上门；D14 乔治奥；D16 索耶 500；D17 索耶二次上门 / 香水（D-47）。
- 收账规则：放货时屠夫不出声，点确认才按总价值说话；不到一半（1–117）退回；118–124 再问一次；D6 只要余额；D5 付够 250 当场和解、后续砸店不发生（D-48）。
- 埃莉诺：D12–D15 窗口内符合条件（进垃圾区 + 存款 <800 + 未被告知）→ 永久死亡，九章停摆；索耶 D17 递香水（D-49）。
- 断电：照原版断电结算（只断玩家店铺、夜报 + 变暗 + 充电器 / 供电积木停摆）；简易反应堆玩家免疫（D-50）。

### 6.10 M0 / M1 技术决定

- 不改原版游戏文件；模组安装到 `<GameDir>\Mods\PlotExpansion\`，只复制 `PlotExpansion.dll` 与 `manifest.xml`（`PlotExpansion.csproj`）。
- 游戏内验证用 `dev.txt` 启用 F8 / F9；测试前备份整个存档目录、退出后还原并逐文件 SHA256 校验（`tests/test-log.md` 第 11、20 行；`src/PlotExpansion/README.md`）。
- 禁止把本机路径 / 游戏 DLL 入库：`local.props`、`bin/`、`obj/`、`*.dll` 均在 `.gitignore`；移除本机路径见 `9338c7a`。
- M1 存档键 `plot_expansion_lun` / `lun_state_v1`（方案建议快照键 `lun_state_v1_pre_reset_snapshot`）；保存：F9 显式（日切自动保存未获批，创作者决定 D-C-1=B：先只读探查 `OnHandlingNightlyServicesLate`，暂不实现自动保存；探查报告后另行决定）；`OnDisable` 不写档；坏档锁定不覆盖、保留原文；创作者决定 D-C-2=B：`Loaded`+`BadLocked` 均可强制重置为默认状态 JSON（两次确认 + 重置前快照/原文/日志）；Dirty 重读按决定：仅读内存 `modData`，`Dirty=true` 需同按钮限时两次点击确认放弃未保存修改；会话令牌 = 代次 + `runID` + `PlayerStore` 引用；方案 rev3 按审查修订：R1 `BadLocked` 读取异常先只读重试确认存储三态（键不存在/成功读到 null/具体字符串；建议只读 `RawTextPresence` 全路径维护），失败拒绝并保持锁定/原文信息/`LoadError`/`Dirty`/令牌、不写状态键，快照三态区分；R2（小D建议，非创作者决定）`Dirty=true` 重置前双段快照（存储原文段 + 内存状态段，分段标记；内存序列化失败拒绝）；R3 `OnGameLoadedNormal()` 无参，S-105 改测无 store/`Shutdown` 后/无有效令牌入口拒绝（`docs/plans/m1-c-implementation-plan.md`、`docs/PROJECT-HANDOFF.md` §3.7）。
- M1-A 命名：`addictionTier`（成瘾档 0–3）与 `dailyExposureRate`（每日越界增量 0 / 1 / 1.5 / 2）分开，不得混写成 `d`（规格 §2 / §5.1）。
- 状态口径：助手自测、ChatGPT 审查、创作者验收、游戏内实机验证四者分开记录（`docs/PROJECT-HANDOFF.md` §1 / §5.2）。
- 作者分工（`docs/PROJECT-HANDOFF.md` §1）：创作者是最终决定者与验收者；ChatGPT 做需求分析、审查；助手写代码、文档、编译、测试、Git 提交与获准的实机测试。

---

## 7. 作废 / 被推翻的方案（防止新窗口重走弯路）

| 旧方案 / 旧口径 | 现状 | 依据 |
|---|---|---|
| 灰线晋升要「做演示」 | v14 全部删除；功能改由「需要帮助」实际请求 | `decisions.md` 撤回表 |
| 盘查预警是 1 级服务、占额度 | 自动播、不在菜单、不占额度；好感 ≥30 才播 | 同上 |
| 按铃永远 = 遣散伦 | 购买阶段按铃进近况；近况里按铃无效 | 同上 |
| 服务当场结算成瘾 | 成瘾对话结束结算，菜单按到店快照 | 同上 |
| 每周可多笔上交 / 分次累计 | 每次周五 1 次交违禁品，点一次收全部 | 同上 |
| 成瘾每次访问可多次 +1 | v14 改为每次最多 +3；**2026-12-25 D-61 再改为每个自然周累计最多 +2**（三源全有效仍只 +2） | 同上、D-61 |
| 每次来访三源合计最多 +3 | **已撤回**：D-61 改为每周累计最多 +2（三源仍独立各 +1，单源 +1、两源 +2、三源全有效仍只 +2）；未使用额度不结转；增加优先于减少不变 | D-61、规格 §5.1、Q-12 |
| 奥克莫吸 −2 | 已撤回，改为 −1（2026-12-24） | D-22 / D-52 / D-55 |
| 成瘾减少可随成交次数重复累计 | 已撤回；同一来访同一物品 ID 最多计一次，不同 ID 分别计，不跨来访 | D-52 |
| 把 `liquid_nomore` 当作可交易 / 独立减量物品 ID | 已撤回；`liquid_nomore` 仅为瓶内液体 / 活性成分，只认 `pink_alt_injector` | D-55 |
| 把烟、酒列为成瘾品或按烟、酒成交触发成瘾增加 | 已撤回；烟为普通日用品、酒为剧情表现，均不增加成瘾度、不是成瘾品 | D-56、Q-13 |
| 把「止痛药」当作独立游戏物品或检查虚构的「止痛药」物品 ID | 已撤回；「止痛药」只是剧情暗语，实际指常规池 4 件，按真实 ID / 标签 / 规则判断 | D-56、Q-13 |
| 灰线水检测 / 买掺药水（“检出芬太或梦帽菇且欣快微弱以上才收”“我要的不是这种水”） | 已撤回；掺药水全部移出购买池，7 种储水容器一律拒收、不检测 | D-57、Q-14 |
| 致死看「芬太片纯度 ≥75% / 梦尘掺梦魇菇萃取液」 | 已撤回 / 被取代；改看实际毒性 ≥750 | D-59、Q-16 |
| 奥克莫吸只要纯度 ≥45% 即 −1 | 已撤回 / 补充；还须实际欣快度=0 且实际毒性=0，三项全满足才 −1 | D-60、Q-14 |
| 把旧写法 `item_dream_dust` / `item_pink_alt_injector` 等当成游戏物品 ID | 已核实为旧写法；真实 `GameItem.identifier` 为裸 ID，`item_*` 是本地化键前缀；**代码常量尚待修正** | T-14、规格 §4.1、D-57 |
| 每日越界 tick 只靠调用方保证每天一次 | 已撤回；`lastExposureTickDay` 持久化去重 | D-54、`b41e492`、`9707584` |
| 越界到 30 才触发、没有外推 | v14 改为 `V ≥ 30` 或 `E = V + 5 × dailyExposureRate ≥ 30` | D-25 |
| 越权成瘾品 +1 是否属于“有效增加成交”曾待确认 | 已确认属于有效增加，增加优先适用于全部三源 | `cd64ac4`、D-53 |
| ⑦ 屠夫巡逻进入 v0.1 晋升机会 | v0.1 不加入；只保留六个机会与占位字段 `patrolOpp7 = "disabled"` | Q-04、规格 §7 |
| 白线只口头提盘查预警、不报数 | v12 起白线也报 x 天 | 撤回表 |
| 灰线酒 / 止痛药单独一句 | v12 并入购买句 | 撤回表 |
| 「白说灰做」演示 | v14 已删 | 撤回表 |
| 势力系统 / 原版声望阈值改造 | 冻结，只读不改 | 撤回表 |
| 例行评查在晋升③次日 | v14 改为报 3 级的周五后的周六 | 撤回表 |
| ② 放周五 / ⑥⑦ 放机动位 | v14：② 挪周二，⑥ 固定周六–周一，⑦ 待定 | 撤回表 |

---

## 8. 仅对话、未落盘（GitHub 看不到的内容）

> 以下内容只在对话记忆 / 本机工作区出现，仓库无记录；新窗口不要当作用户已确认的仓库事实。

- 【仅对话，未落盘】工作区根目录（`C:/Users/garsbary/WorkBuddy/2026-11-19-23-31-47/`）另有 3 份文档工作副本，不随仓库提交：`伦警官线 v0.1 实现规格与开发计划.md`（与 `Plot-Expansion/docs/specs/len-v0.1-implementation-spec.md` 逐字节一致，已 `cmp` 确认）、`深空当铺-伦警官线·设定与数值表.md`、`深空当铺-伦警官线·剧情总览.md`。
- 【仅对话，未落盘】本机工作记忆文件 `.workbuddy/memory/2026-12-25.md`（本轮与前一日的操作日志、提交记录、待确认清单；仓库无此文件）。
- 【仅对话，未落盘】本工作室 `probe/` 目录下的反编译转储与临时分析文件（如 `_il_liquid_init.txt`、`_il_tox_helpers.txt` 等）；被 `.gitignore` 的 `probe/`、`*.il` 排除，未入库；其**结论**已写入规格 §4.1 与 T-14–T-16，但原始转储不在仓库。
- 【仅对话，未落盘】本机环境细节：`src/PlotExpansion/local.props` 中的真实 `GameDir`、`.NET SDK 10.0.405` 的安装位置（用户目录 `C:/Users/garsbary/.dotnet`）、SSH 走 `ssh.github.com:443` 的本机配置；这些按项目纪律不入库（`.gitignore` 排除 `local.props`）。
- 【仅对话，未落盘】本对话的完整历史（含此前长期设计讨论与每次任务指令原文）只在本机会话记录中；本文档、`docs/PROJECT-HANDOFF.md`、`CHANGELOG.md`、`docs/decisions/decisions.md` 只保存结论与摘要。
- 【仅对话，未落盘】此前 ChatGPT 对 M1-A 初版 `ae48df8` 的三条复核意见原文不在仓库；仓库只有归纳（tick 重复保护、成瘾减量重复调用、报告行数；`docs/PROJECT-HANDOFF.md` §5.3；`b41e492` 的提交信息），逐字原文【不确定】。
- 【仅对话，未落盘】“后期要申请 M1-B / M1-C / M2 时逐批获准”“每次提交把实际 `.cs`、测试工程、原始编译 / 测试输出、报告一起推送”“汇报固定六项”等协作口径：大部份已写入 `docs/PROJECT-HANDOFF.md` §1 / §10，但“六项格式”的原始约定只在对话里出现，仓库没有逐项清单模板。
- 【仅对话，未落盘】【未确认构想】**内部清查的经营惩罚构想**（2026-12-25 创作者提出）：在治安部内部清查当天，让来店顾客额外减少 1 人，直接影响玩家当天潜在现金流。设计目的：让灰线获取超过当前游戏阶段正常水平的物资时承担真实经营风险；避免玩家只付出价格较低的成瘾品却获得过于丰厚的便利；让内部清查不仅是成瘾度增长冻结机制，也真正影响玩家经营。**当前状态：未正式确认、未写入规格、未实现。** 尚待核实：游戏顾客生成机制；顾客数量是否能安全减少 1 人；特殊顾客、事件顾客及其他生成条件是否受影响；是否只影响清查当天、避免扩大为持续惩罚。
- 【仅对话，未落盘】【未确认构想】**购房前后灰线体验节奏构想**（2026-12-25 创作者提出）：参考玩家普遍约 60–70 天的通关时间，希望灰线玩家在购房前约 1–2 周有机会通过越级体验伦警官五级服务；购房后约 1–2 周，为玩家提供帮助伦警官戒断、回归白线的机会；玩家不应被强迫戒断，但应有机会重新思考与伦警官的关系。**当前状态：剧情节奏构想，尚未形成正式时间表和触发规格。**
- 【仅对话，未落盘】【叙事设计原则】**MOD 的叙事目标**（2026-12-25 创作者明确）：本 MOD 不只是增加任务、交易和奖励，也希望让原版 NPC 获得反复出场和关系发展的机会；玩家应有机会逐渐了解 NPC，并思考自己与他们之间的关系；即使玩家已经不再需要 NPC 提供的功能，也可能愿意继续关心对方。这是项目叙事设计原则，**不是要求立即实现的具体剧情**。

---

## 9. 冲突清单（对话 / 文档说法与代码、仓库记录对不上）

> 以下每条都是**现在仓库里同时存在两种不一致说法**，未自行裁决；新窗口按本文档的“当前以哪边为准”备注处理，但要先请创作者确认。

1. 【冲突】**任务模板假设 vs 仓库事实**：模板要求 MC 版本 / 加载器 / `gradle.properties` / `mods.toml` 或 `fabric.mod.json` / Java 源码 / 已注册物品、机器、菜单、BlockEntity、网络包、配方；本仓库实际是《深空当铺》C# / `netstandard2.1` 模组，`git ls-files` 无任何 Java / Gradle / `mods.toml` / `fabric.mod.json` 文件，游戏内只注册了 1 个 `IMod` 入口 + 1 个 F9 面板 + 3 个按钮。**以仓库为准**：模板字段不适用。
2. 【冲突】**治疗药物品 ID（代码 vs 文档 / 记忆）**：`LunRules.cs:45` `SanapusItemId = "item_black_injector"`、`LunRules.cs:51` `OkomoxiInjectorItemId = "item_pink_alt_injector"`，`LunState.cs:71` 注释也写 `item_pink_alt_injector`；测试 `Program.cs:18-19` 同样用 `item_*`。仓库文档（规格 §4.1 / T-14、D-57、`variables.md` 第 58 行）与记忆均说已反编译核实真实 `GameItem.identifier` 是裸 ID `black_injector` / `pink_alt_injector`，`item_*` 只是本地化键前缀。当前代码若直接用于真实游戏，查表将永不命中。**文档为准；代码待 M4 前修正**（`docs/PROJECT-HANDOFF.md` §8 #5）。
3. 【冲突】**成瘾每周总增加上限（代码 vs 现行规则）**：`LunRules.cs:42` `MaxAddictionGainPerVisit = 3`；`TryAccrueAddiction` 允许三源各 +1、合计 +3；`CommitPendingAddiction` 直接 `gain`（可到 +3），没有每周 +2 夹取，也没有 D-61 的“前两来源达 +2 后第三来源仍属有效增加”的语义；`LunState.cs:63-66` 注释仍写“合计最多 +3”。现行文档（D-61、规格 §5.1 第 281 / 295 行、`variables.md` §1.3）明确每周累计最多 +2、原 +3 撤回。`docs/PROJECT-HANDOFF.md` §5.1 / §8 #12 已注明“未进入代码”。**文档为准；代码仍是旧 +3 模型，待另行获准修订**。
4. 【冲突】**`decisions.md` 的 O-01–O-08 待定列表 vs 规格 Q 答复**：`docs/decisions/decisions.md` 第 136–147 行仍列 O-01–O-08 为“待定”，但其中 O-02（不卖武器判定）、O-03（盘查预警是否提前）、O-04（越权成瘾品口径）等已被规格 §6.1 Q-03 / Q-07 / Q-11 等答复覆盖；`docs/PROJECT-HANDOFF.md` 附录 B 明确说“不要直接把 O 列表当作全部未决问题，也不要未经确认删除旧 O 条目”。**需创作者确认统一清理；未确认前不要据 O 列表重开讨论**。

### 9.1 本次已消解的状态冲突（2026-12-25 一致性收尾）

以下原有状态冲突已在本次文档同步中处理，不再计为当前冲突：

- ~~`README.md` 当前阶段行过期~~ → 已更新为 M0 实机通过、M1-A rev2 与 M1-B-1/2/3 审查+验收通过、M1-B 未实机、M1-C 尚未开始，并加入两份交接文档入口（2026-12-26 再次同步 M1-B 验收状态）。
- ~~规格头部 / §9 / §10.1 进度行过期~~ → 已统一为 M1-A rev2（`0b6ad2c`）与 M1-B-1/2/3（`1cfa80d`/`15056b7`/`fe04d4f`）审查通过、创作者验收通过、未实机；M1-B 尚未游戏实机验证、M1-C 尚未开始。
- ~~`docs/project-plan.md` 现状表过期~~ → 已更新 Mod 工程与伦警官线资产状态。
- ~~`src/PlotExpansion/README.md` 仅描述 M0~~ → 已补充 M1-A rev2 `Core/` 规则内核（未接入、未实机）。
- ~~`docs/plans/m1-implementation-plan.md` 文末旧段~~ → 顶部状态已同步 M1-A rev2 与 M1-B 验收状态（2026-12-26）；§五保留 2026-12-25 历史注记，旧规则仅作历史记录，不回改。

### 9.2 已澄清（非冲突）：`lowPotencyFeedbackPending` 的 M1-B 归属（2026-12-25）

先前把“规格有字段、`LunState.cs` 无字段”列为冲突、把“M1-B 是否同步加入”列为待确认，属表述过度。核对正式规格与 M1-B 计划后，**现有正式规格已足以得出结论，无需创作者再决定**：

- **M1-B 应在状态模型与 JSON 编解码中纳入该字段（仅数据结构）**：
  - 规格 §5.1 状态表第 220 行将 `lowPotencyFeedbackPending` 列为顶层状态字段：bool、默认 false、“旧档缺字段默认 false”；§5.1 第 302 / 436 / 511 行明确它跨来访持久化、不是 `visit` 临时快照（不得随 `visit` 清空）。
  - 规格 §9 M1 行（第 732 行）把 M1 范围定为“状态表 §5.1（JSON 序列化）”；`docs/plans/m1-implementation-plan.md` 第 62 行规划 `LunStateCodec.cs`，第 83 行写明“数据结构（严格按 §5.1）”，第 109 行规定缺失字段用默认值、不视为坏档。
  - 该计划正文的字段枚举写于 2026-12-23，早于 `lowPotencyFeedbackPending` 于 2026-12-25 加入规格 §5.1；其“严格按 §5.1”与现行规格优先，故 M1-B 的 `LunState.cs`、`LunStateCodec.cs` 应包含：顶层 `bool lowPotencyFeedbackPending`（默认 false）；旧档缺字段取 false 不视坏档；序列化 / 反序列化 / 校验 / 往返测试覆盖；不放入 `visit`。
- **M1-B 不实现低药效反馈的实际业务逻辑**：
  - 购买 `dream_dust` / `fanta_pill` 且实际欣快度 750–999 时置 `true`、下一次伦警官来访播专门台词后清 `false`，属于购买流程 / 来访对话；规格 §9 M4 行（第 735 行）明确把“梦尘-芬太片实际欣快度成瘾 +1 与低药效反馈”列在 **M4**。
  - M1-B 范围仅状态持久化、JSON 编解码、坏档保护与会话防串档骨架，不做顾客、对话、菜单、剧情数值变动（M1-B 计划“本阶段明确不做”）；因此 M1-B 不写欣快度读取、不写购买触发、不写反馈台词与清理逻辑，只提供字段与持久化。

> 范围差异说明（不按冲突计）：`docs/character/len.md` / `docs/decisions/decisions.md` §八 的设计表列 **7 个晋升机会**（含 ⑦ 屠夫巡逻），而 v0.1 代码 `OpportunityCount = 6`、`AdvancementOpportunityCount = 6`、`DefaultPatrolOpp7 = "disabled"`，规格 Q-04 明确 v0.1 不加入 ⑦；这是 v0.1 范围裁剪，非矛盾。

---

## 10. 未完成事项 & 下一步优先级

### 10.1 M1-B 已完成记录与后续边界（M1-B-1/2/3 已通过 ChatGPT 审查与创作者验收但未实机；M1-C-1 初版 `5e102d0` 第一轮审查暂不通过（R5/R6），修订 `4774775` 经第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）、未部署、未实机；M1-C-2 尚未获授权）

M1-B 是**状态持久化、JSON 编解码和会话防串档骨架**，不是 M2。具体范围与边界：

1. 规划文件（均已实现）：`src/PlotExpansion/Core/LunStateCodec.cs`、`src/PlotExpansion/Core/SaveSessionGuard.cs`、`src/PlotExpansion/LunStateService.cs`，已接线 `Main.cs` 仅订阅 `OnGameLoadedNormal` / `OnNewGameStarted` 两个生命周期钩子，并引用游戏目录 `Newtonsoft.Json.dll`（MOD `Private=false`，不打包；测试 `Private=true` 仅复制到被忽略的 bin）。M1-B-1/2/3 均已通过 ChatGPT 代码审查与创作者验收（M1-B-3 最新 `fe04d4f` 于 2026-12-26 验收）；**M1-B 尚未游戏实机验证；M1-C 尚未开始（下一阶段 F9 调试面板完善、部署、独立测试存档实机验证）；M2 及后续未开始、禁止提前开发**。
2. **缺失字段默认值**：旧档缺少字段时按规格默认值补齐，不视为坏档；`LunStateCodec` 须覆盖 §5.1 全部字段。其中 `lowPotencyFeedbackPending` 为顶层 bool（默认 false，旧档缺省 false），仅纳入模型与编解码；**不实现**购买触发、下次来访反馈/清理等业务逻辑（属 M4，见第 9 节 9.2）。
3. **非法输入处理**：非法 JSON、超范围、非法枚举、未知 schema（以及非法越界步长等）必须明确返回失败且**不修改输入 / 原文**。
4. **坏档保护**：读档失败必须**保留原文、禁止自动覆盖**；锁定后禁止保存与修改，等待 F9 显示“坏档锁定”（F9 面板扩展属 M1-C）。
5. **强制重置**：**只有用户二次确认强制重置，才允许覆盖坏档**；并记录重置前存储原文与操作日志（F9 交互属 M1-C）。
6. **会话防串档**：令牌绑定代次 + `runID` + `PlayerStore` 引用；**旧存档回调不能写入新存档**；新游戏 / 读档 / 停用使旧令牌失效。
7. **`OnDisable` 不自动写档**。
8. **保存时机须谨慎**：M1-C 实机验证前**不得贸然启用自动保存**；`OnHandlingNightlyServicesLate` 若不能证明可靠，只保留 F9 手动保存。
9. **禁止范围**：M1-B 不得提前实现 M2 的顾客、对话、日程和剧情功能；不得提前进入 M1-C 的 F9 面板改造、部署、`mod-scan` 或游戏内验证。

> 以上为已有正式规格 / `docs/PROJECT-HANDOFF.md` §7.2、§10.2 的要求汇总；具体实现步骤仍须先向创作者汇报并获准。
>
> **2026-12-25 晚（M1-B 准备，仅文档）**：小D已提交 [`docs/plans/m1-b-pre-implementation-review.md`](plans/m1-b-pre-implementation-review.md)（M1-B 实施前技术核查与详细实施方案，**待创作者审查批准；M1-B 尚未开始、未编码**）。核查要点（均为只读反汇编，未启动游戏）：`LunState` 缺顶层 `lowPotencyFeedbackPending`；`PlayerStore.Instance` 会懒创建（必须用 `HasInstance`/`IsInstanceExist()`）；`OnNewGameStarted` 在 `InitialSave` 生成 `runID` 之前触发；`OnGameLoadedNormal` 时 `modData/runID` 是否已恢复仍需 M1-C 实测；`OnHandlingNightlyServicesLate` 在 M1-B 不订阅、不启用自动保存。方案中的 Q1–Q7（未知字段、校验边界、映射方式、旧注释、服务分层、预留入口、测试 DLL 引用）均为**待确认技术建议**，不构成已确认规则；实现步骤未获批准前不编码。
>
> **同日 rev2（按审查意见修订，仅文档）**：已覆盖 Q1–Q7 处理结论；新增 `ModHelper` 存档隔离取证（`modId + ":" + key`，共享 `PlayerStore.modData` 字典、无访问控制、按前缀枚举/清理；不建议新增 JSON `modId` 字段，待审查确认）与 ES3 读档取证（`WriteSlotFile` 保存 `"playerStore"`；`LoadInto("playerStore")` 在 `OnGameLoadedInit` 之后、`OnGameLoadedEarly` 之前；故 M1-B 不订阅 Init、采用 `OnGameLoadedNormal`；ES3 默认成员序列化行为与实机时点仍待 M1-C 验证）；Q6 服务改为事务式 `TryMutate(token, ...)`（克隆→副本修改→校验→替换）+ `TrySave(token, ...)`；新增逐字段 A/B/C 校验表与离线测试计划表；未改代码。
>
> **同日 rev3（第三轮定点修订，仅文档）**：按对 `4f2a344` 的审查只改三处：① `pendingAddictionDelta` 校验 `0–3`（B）；② §4.1.1 JSON 严格解析技术保证（`Newtonsoft.Json 13.0.0.0` 证据 + 三层防线 + 测试 A-09a–e）；③ `visit.reductionItemIds` 重复 ID 直接拒绝（B）；审查接受 `patrolOpp7` 仅 `"disabled"` 与不新增 JSON `modId`。**仍未改代码、未编译/测试/部署/实机；M1-B 待批准**。
>
> **同日 rev4（第四轮文档澄清，仅文档）**：R1–R3 已通过审查；① 方案基线更新为 `6f84724`（代码基线仍 `0b6ad2c`）；② 明确 `TrySave` 只把 JSON 写入当前 `PlayerStore.modData` 内存对象（`ModHelper.SetModData` 为 void），落盘归游戏 `PlayerStore.SaveGame()`/`WriteSlotFile`；`TrySave=true`/`Dirty=false` 不代表磁盘已写入，日志/报告不得写成保存成功；M1-C 实机按“保存→退出→重新加载”验证；新增测试 C-14；不新增自动保存/不改保存钩子。**未改代码；M1-B 待批准**。
>
> **2026-12-26（M1-C 准备，仅文档）**：小D已提交 [`docs/plans/m1-c-implementation-plan.md`](plans/m1-c-implementation-plan.md)（M1-C 实施前技术调查与详细实施方案，**仅文档、待 ChatGPT 审查与创作者批准；M1-C 尚未开始、未获编码/部署/实机批准**）。要点：F9 仅支持无参 `Action` 按钮/静态文字/最多 6 自定义分类、模组面板挂 Special 列、`RemoveDebugFunctions` 一并清面板；当前 M1-B 仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`，无夜切钩子/自动保存/重置入口；`TrySave` 仅写内存 `modData`；`OnHandlingNightlyServicesLate` 只在结束一天时 `EndNight()` 内、`BeginDay()` 的 `dayCounter++` 之前触发，随后正常分支 `SaveGame()`、game over 分支不保存（静态推断待实机，建议 M1-C 首批不启用自动保存、另列可选 M1-C-3）；方案含 F9 四类按钮、受控 `TryForceReset`、两击确认、备份/还原/SHA256 测试流程、分批 M1-C-1～M1-C-4 与验收、场景 T-C-01～T-C-23、8 项待创作者决定（D-C-1～D-C-8）。**未改任何 `.cs`/测试/工程配置/游戏文件，未编译/部署/启动游戏/接触存档。**（该记录中的建议已由同日 rev2 记录的三项创作者决定更新，见下；以 rev2 段为准）
> **2026-12-26 同日 rev2（记录创作者三项决定并修订 M1-C 方案，仅文档）**：创作者正式确定：**D-C-1：B**——先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存；探查结束后另行提交结果，由创作者决定是否加入自动保存。**D-C-2：B**——`Loaded` 和 `BadLocked` 两种状态均允许强制重置，重置目标为默认状态 JSON。**Dirty 状态下重新读取：B**——允许重新读取，但必须经过同一按钮限时连续两次点击确认，明确放弃未保存修改。方案 rev2 已更新 `docs/plans/m1-c-implementation-plan.md`：新增 M1-C-3 只读探查设计（§3.8：只记触发时间/日期/服务状态/Dirty/生命周期，不调用 `TrySave`、不写 `modData`、不改原版保存流程、无自动保存；探查结束交独立报告，由创作者决定；**仅设计获准，不批准现在订阅钩子/编码**）；`TryForceReset` 修订（§3.3：`Loaded`/`BadLocked` 均可、默认 JSON 目标、重置前强制快照且快照记录失败即拒绝重置、日志含 UTC 时间/原状态/存档身份/原文/结果、成功后换发新令牌、`Dirty=false` 内存提交语义、失败不变量）；Dirty 重读（§3.4：仅读内存 `modData` 不读磁盘；`Dirty=false` 直接读取；`Dirty=true` 首次仅确认并警告放弃未保存修改，限时内同按钮二次点击且令牌/存档对象/runID 复核通过才执行；超时/其他按钮/令牌失效/换档/新游戏/重新加载/Shutdown 取消且不改状态/Dirty/存储）；风险 R-16–R-22、分批 M1-C-1~M1-C-4、离线 S-70–S-105、实机 T-C-01～T-C-34、待定 D-C-3～D-C-8 均已同步。**本轮纯文档：未改 `.cs`/测试/工程配置/游戏文件；未编译/测试/部署/启动游戏/接触存档；M1-C 尚未开始、未获编码/部署/实机批准；未订阅夜切钩子、未实现自动保存**；待 ChatGPT 审查与创作者批准。
> **2026-12-26 同日 rev3（按对 rev2 的审查意见 R1–R4 修订 M1-C 方案，仅文档）**：R1 修复 `BadLocked` 原始 JSON 未必可用问题——`Has/Get` 抛异常导致 `BadLocked` 须先只读重试读取当前状态键，成功确认键不存在或成功取得原值（含成功读到 `null`）才继续快照/重置，重试仍失败拒绝并保持 `BadLocked`/`RawText`/`RawTextPresence`/`LoadError`/`Dirty`/令牌不变、不写状态键；快照 payload 区分键不存在/值 null/具体字符串三态；R2（小D技术建议，非创作者决定）`Loaded+Dirty=true` 重置前双段快照（存储原文段 + 内存状态序列化 JSON，分段标记；序列化失败拒绝）；R3 修正 S-105：`OnGameLoadedNormal()` 无参，分别测试无存档对象、`Shutdown` 后、F9 重读入口无有效令牌拒绝；R4 同步 §0、§2.4/§2.8–§2.10、§3.3/§3.7、§4、§5.1（S-70–S-89、S-90–S-97、S-100–S-105）、§5.3（T-C-23～T-C-28 等）、§6.2、风险 R-23–R-26 与文档状态；三项创作者决定原样不变。**本轮纯文档：未改 `.cs`/测试/工程配置/游戏文件；未编译/测试/部署/启动游戏/接触存档；M1-C 尚未开始、未获编码/部署/实机批准；未订阅夜切钩子、未实现自动保存**；待 ChatGPT 审查与创作者批准。
> **2026-12-26 M1-C-1 实施、第一轮审查 R5/R6 修订与第二轮审查**：创作者 2026-12-26 批准 M1-C-1 编码并裁定 D-C-3～D-C-8、正式采纳 R2。初版提交 `5e102d0`（新增 `Core/PanelActionConfirm.cs`、`RawTextPresence`/`TryForceReset`、M1 四分类面板、`Main` 测试写入委托、第 23–25 组 200 条；离线 1120 PASS / 0 FAIL）。ChatGPT 第一轮审查结论“暂不通过”：**R5** 破坏性 F9 操作缺真正测试模式门禁；**R6** 方案/交接文档状态未统一。修订提交 `4774775`：新增 `Core/TestModeGate.cs`（默认关闭、仅内存不持久化、显式启用、绑定当前 store/runID/slotId/令牌引用与代次、固定载荷唯一、自动失效）；`LunStateService` 构造注入门禁并新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`、`TryForceReset` 写前门禁复核（拒绝零后端调用，未改既有状态/R1/R2 语义）；`DebugPanel` 测试分类新增启用/关闭测试模式（共 21 按钮）并在强制重置/坏档注入武装前与执行前检查门禁；`Main.TryWriteRawForTest` 独立复核门禁+固定载荷；`PanelActionConfirm` 新增 `EnableTestMode`；测试链接 `TestModeGate.cs`、`ServiceContext` 注入门禁、37 处夹具显式启用（未改断言）、新增第 26 组 41 条（总 **1161 PASS / 0 FAIL**、两工程 0 警告 0 错误）；方案/交接/CHANGELOG 统一 rev4。**第二轮审查（2026-12-26）**：**确认 R5 测试模式门禁代码审查通过**（已独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径；默认关闭/仅内存/15 秒双击人工启用/绑定当前存档对象、runID、slotId、令牌引用与代次/实际写入路径独立复核/固定非法载荷唯一/新增 41 条门禁测试/原 1120 条保留且总计 1161 PASS / 0 FAIL/两工程 0 警告 0 错误）；但指出上次报告声称完成 R6 文档同步，实际文件未同步到最新提交。本次 rev5 纯文档修订补齐 R6 文档同步（未改代码/未编译/未测试/未部署/未实机）。未改 `LunRules.cs`/`LunState.cs`/`LunStateCodec.cs`/`SaveSessionGuard.cs`/`PlotExpansion.csproj`/`manifest.xml`/游戏文件/存档；未部署、未启动游戏、未订阅夜切钩子、未实现自动保存。**状态：小D报告/文档完成并提交（修订）；第一轮审查暂不通过已修订；第二轮审查确认 R5 代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26）；实机验证否（`Main`/真实 F9 交互尚未实机验证）；M1-C-2 尚未获部署/实机授权；M1-C-3 仅设计获准、执行须另行批准。**

> **2026-12-25 晚（M1-B-1/2/3 实施 + M1-B-3 三轮审查修订）**：M1-B-1（`1cfa80d`，离线 687）、M1-B-2（`15056b7`，离线 789）已由创作者验收。M1-B-3 初版 `7611fc7`（`LunStateService` + `Main.cs` 接线，离线 899）经审查发现公开 `State` 属性可绕过事务式修改；修订 1 `d1a63bd` 删除该属性，正式状态仅私有字段，只读经 `TryCopyState` 独立副本、修改必须经 `TryMutate`，新增第 20 组 S-40–S-42 10 条（总 909）；二次修订 `74598d3` 修复 `TryMutate` 直接 `state = working` 的引用泄漏，改为校验通过后以已校验 JSON 重建独立提交对象再赋给正式状态，新增第 21 组 S-50–S-53 5 条（总 914）；三次修订 `fe04d4f` 增加 `TryMutate` 提交前会话/状态复核（active、原令牌有效、store 引用与 runID 不变、Loaded 非坏档、正式状态对象引用未被替换），拒绝委托内 `OnNewGameStarted`/`OnGameLoadedNormal`/`Shutdown`/嵌套 `TryMutate` 覆盖当前有效状态，新增第 22 组 S-60–S-65 6 条（总 920 PASS / 0 FAIL）。**2026-12-26：M1-B-3 最新 `fe04d4f` 通过 ChatGPT 代码审查并由创作者正式验收通过；M1-B 整体已完成代码实现、审查和创作者验收，尚未游戏实机验证；M1-C 尚未开始。未改业务规则/钩子设计/自动保存；未部署、未启动游戏、未接触存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。**
>
> **2026-12-25 M1-B-1 实施（离线；已由创作者验收）**：批准后完成第一批：`LunState.cs` 加 `LowPotencyFeedbackPending` 与全部 `[JsonProperty]`、仅修两处旧注释；新增 `Core/LunStateCodec.cs`；两工程引用游戏 `Managed\Newtonsoft.Json.dll`（MOD `Private=false`，测试 `Private=true` 仅入忽略的 bin）；测试原 401 条 + 新 A 组 286 条。**编译 0 警告 0 错误；离线测试 PASS 687 / FAIL 0**（报告 `tests/reports/m1-b-1/`）。未改 `LunRules.cs`/`Main.cs`/`DebugPanel.cs`/`manifest.xml`；未部署、未启动、未接触存档；无真实存档/落盘验证；`TrySave`/服务/守卫属 M1-B-2/3 未开始。

> **2026-12-25 M1-B-2 实施（离线；已由创作者验收）**：M1-B-1 已获创作者验收后开始第二批：新增 `Core/SaveSessionGuard.cs`（`SaveSessionToken` 不可变；`SaveSessionGuard` 代次单调 +1；`IsCurrent`/`TryValidate` 校验令牌非空、活动会话、代次、令牌 store/runID 与当前会话及传入值一致，`Ordinal`）；测试工程链接，保留原 401 + A 组 286，新增 G 组 102 条。**编译 0 警告 0 错误；离线测试 PASS 789 / FAIL 0**（报告 `tests/reports/m1-b-2/`）。未改 `Main.cs`/`LunRules.cs`/`DebugPanel.cs`/`LunState.cs`/`LunStateCodec.cs`/`manifest.xml`；未接生命周期钩子；`LunStateService`/事务式 `TryMutate`/`TrySave` 属 M1-B-3 未开始；未部署、未启动、未接触存档；无真实存档/落盘/钩子验证。

| 优先级 | 事项 | 状态 / 门禁 | 依据 / 下一步 |
|---|---|---|---|
| 已完成 | **M1-B：状态持久化、JSON 编解码、坏档保护、会话防串档骨架** | **已完成编码、ChatGPT 代码审查与创作者验收**（M1-B-1 `1cfa80d`、M1-B-2 `15056b7`、M1-B-3 最新 `fe04d4f`，2026-12-26 验收；离线 920 PASS / 0 FAIL，编译 0 警告 0 错误）；**尚未游戏实机验证** | `Core/LunStateCodec.cs`、`Core/SaveSessionGuard.cs`、`LunStateService.cs`、`Main.cs` 接线、`tests/reports/m1-b-1/`、`m1-b-2/`、`m1-b-3/`；`docs/PROJECT-HANDOFF.md` §5、§6 |
| 已完成（代码审查+创作者验收通过，未实机） | **M1-C-1：F9 M1 四分类 21 按钮面板（含测试模式门禁）、受控 `TryForceReset` + 只读 `RawTextPresence`、`Core/TestModeGate.cs` 默认关闭门禁与固定载荷、纯确认状态机/入口令牌、`Dirty` 重读确认、`Main` 接线与受控测试写入委托** | **已通过 ChatGPT 代码审查与创作者正式验收（2026-12-26）**（MOD 与测试工程 0 警告 0 错误；离线 1161 PASS / FAIL 0：原 1120 保留 + 新增第 26 组 41；报告 `tests/reports/m1-c/`）；**游戏实机：否（未部署、未接触存档；`Main`/真实 F9 交互待实机验证）** | `src/PlotExpansion/Core/TestModeGate.cs`、`Core/PanelActionConfirm.cs`、`LunStateService.cs`、`DebugPanel.cs`、`Main.cs`、`tests/PlotExpansion.Tests/Program.cs`、`tests/reports/m1-c/`；`docs/PROJECT-HANDOFF.md`；`docs/plans/m1-c-implementation-plan.md` rev6 |
| **P0（下一步）** | **M1-C-2 正式执行（须另行授权）**：当前准备包 r3 已完成（`deploy/m1-c-2/` 候选包、`scripts/m1-c-2/` 备份恢复/模拟测试/PS 5.1 探针脚本、`docs/plans/m1-c-2-test-manual.md` r3 33 用例手册、`tests/reports/m1-c-2/preparation-report.md` r3、`ps51-subdir-junction-analysis.md` 与探针输出）；r2 审查主要事项已通过，r3 补齐子目录 Junction 递归枚举核查与显式拒绝（73 PASS / 0 FAIL / 1 SKIP）。待 ChatGPT 最终审查与创作者确认后，由创作者另行决定是否正式批准 M1-C-2 部署/实机执行 | **M1-C-1 已正式验收（未实机）；M1-C-2 处于准备阶段、尚未获得正式执行授权、正式测试未开始**；M1-C-3 只读探查未执行、执行须另行批准；M1-C-4 未开始 | `docs/plans/m1-c-implementation-plan.md` rev8；`docs/plans/m1-c-2-test-manual.md`；`docs/PROJECT-HANDOFF.md`；**完成本轮准备后立即停止，不得自行部署、启动游戏、访问/备份/恢复真实存档或修改自动保存/云同步设置** |
| P2 | 修正 `LunRules.cs` 的 `item_*` 常量为真实裸 ID `black_injector` / `pink_alt_injector` 并补测试 | 未获准、未开始（文档已标 T-14） | “M4 前必须修正”（`docs/PROJECT-HANDOFF.md` §8 #5）；下一次 `.cs` 改动前需确认 |
| P2 | D-61 规则层修订（结算正向增加每周最多 +2，并保留第三来源有效增加优先语义） | 未获准、未开始 | `docs/PROJECT-HANDOFF.md` §8 #12；与 M1-B 分开还是合并需确认 |
| P2 | 2026-12-25 购买 / 检测 / 低药效 / 毒性死亡规则进入代码 | 未开始（属 M4 / M11） | 规格 Q-14–Q-16、F-17 / F-17A / F-17B / F-33、T-14–T-16；`lowPotencyFeedbackPending` 字段按 M1-B 纳入模型/编解码（仅数据），购买触发与下次来访反馈/清理属 M4 |
| P2 | 文档状态统一清理：M1-A 相关状态行已在本轮统一；剩余 `decisions.md` O 列表需创作者确认 | 部分完成 | `docs/PROJECT-HANDOFF.md` 附录 B；O 列表不擅自删改 |
| P3 | 未确认构想（内部清查当天额外减少 1 顾客；购房前后 1–2 周灰线节奏；MOD 叙事目标） | 仅对话构想/原则，未确认、未入规格、未实现 | 见第 8 节；待创作者确认并写入规格后再开发；不得自行实现 |
| P3 | R-01–R-07 细节（内部清查三档好感、评查题目版本、L3/L5 物品池与周一刷入时点、文案、第八周折算、D23 物品集合、未取物资叠加规则）、⑦ 屠夫巡逻日、死亡事件本体实现阶段 | 待确认 | 规格 §6.1 / §6.2、`docs/PROJECT-HANDOFF.md` §3.8；不阻断 M0–M8 |
| — | **M2 及后续**（顾客、对话、日程、服务、剧情实现、屠夫线、通缉犯扩展、混乱值、第二章） | 未开始；**禁止提前** | 需 M1 验收后再申请 |

---

## 11. 已知风险与踩过的坑

| # | 风险 / 坑 | 当前情况 | 建议 / 应对 |
|---|---|---|---|
| 1 | **存档隔离与防串档**：换档 / 读档后旧会话延迟回调可能写入新档 | 设计已定（令牌 = 代次 + `runID` + `PlayerStore` 引用）；`SaveSessionGuard`（M1-B-2，已验收）与 `LunStateService`/`Main.cs`（M1-B-3，三次修订 `fe04d4f`，已审查+验收 2026-12-26）已实现并有离线断言；M1-C-1（初版 `5e102d0` + 修订 `4774775`，第二轮审查确认 R5 测试模式门禁代码审查通过；R6 文档同步由 rev5 补齐；创作者已正式验收（2026-12-26））新增 F9 面板入口统一令牌校验、`Dirty` 重读确认绑定令牌/store/runID/slot/代次、`TryForceReset` 成功换发新令牌、R5 测试模式门禁绑定当前会话并自动失效；**未实机验证** | 等待准备包审查与创作者对 M1-C-2 的正式执行授权；M1-C-2（另行授权）在新游戏/换档/旧令牌场景实机验证 |
| 2 | **坏档保护**：读档失败若误覆盖会永久丢数据 | 规则已定（锁定、保留原文、禁止写、二次确认重置并记录原文）；`LunStateService`（M1-B-3 `fe04d4f` 解析失败锁定、拒绝修改/保存；M1-C-1 `5e102d0`/`4774775` 新增只读 `RawTextPresence` 与受控 `TryForceReset`：仅 `Loaded`/`BadLocked`、**R5 默认关闭门禁写前复核**、`Unknown` 只读重试三态确认失败即拒绝、双段快照写入+读回校验、内存序列化失败拒绝、成功换发新令牌并关闭门禁、失败不变量；离线 S-70–S-89 + S-110–S-121；R5 代码审查通过） | 等待准备包审查与创作者对 M1-C-2 的正式执行授权；M1-C-2 在测试副档写入坏 JSON 验证 F9 显示/拒绝/强制重置（需先显式启用测试模式；`Has/Get` 异常/成功读到 null 的分支仅离线覆盖） |
| 3 | **旧 / 新存档兼容**：新增字段缺省与版本升级 | `schema = 1`；旧档缺 `lastExposureTickDay` / `pendingAddictionReduction` / `reductionItemIds` / `lowPotencyFeedbackPending` 按默认 `0 / 0 / [] / false`；M1-B-1 严格解析/默认值已实现并有离线覆盖；**无实机旧档样本验证** | M1-C 用独立测试存档验证旧档读取与默认补齐 |
| 4 | **游戏生命周期钩子未实测**：`OnGameLoadedNormal` / `OnNewGameStarted` / `OnHandlingNightlyServicesLate` 的时机、次数、与主菜单 / 读档的先后 | 接口存在性已核对；实机行为未验证；`OnHandlingNightlyServicesLate` 能否安全用于自动保存未确认 | M1-C 逐项打日志实测；**若不能可靠验证自动保存，先只保留 F9 手动保存**；`OnDisable` 不写档 |
| 5 | **物品 ID 与化学检测 API 陷阱**：旧 `item_*` 写法、多重含义 API、显示标签可伪造、精确“=0”无公开 API | 已核实：真实 ID 为裸 ID；`GetPurity(item)` 读真实纯度；`GetCurrentChemicalConditionId` 可被改标签；`IsNarcotic(item)` 实为欣快度 ≥750 判定、不是标签检查；`IsToxic` = ≥750、`IsLethal` = ≥1000（禁用）；`GetEuphoriaLevel==0` / `IsToxic==false` 都不能证明“实际为 0”（T-15）。**现有 `LunRules.cs` 常量仍写 `item_*`** | M4 前修正常量；M4 用 `IsGameItemType("NARCOTIC")` 核对标签/类型；精确 0 读取方式等小D / T-15 确认；实机核对真实成交成品 |
| 6 | **来访状态生命周期**：`CommitPendingAddiction` 不主动清空 `Visit`；若调用方忘记清空，`purchaseAddiction` / `contrabandAddiction` / `overturnAddiction` / `reductionItemIds` 会残留，影响下一次结算 | 规则与代码契约已明确；尚无游戏调用方 | M2 / M4 接入时：每次来访新建 `VisitSnapshot`，结束统一置空；仅实际成交才调用增减；越级 0 不得记录越权来源；测试覆盖跨来访残留 |
| 7 | **离线测试 ≠ 真实游戏**：M1-C-1 修订最新离线 **1161 条**覆盖规则、JSON 编解码、会话守卫、状态服务、强制重置、测试模式门禁、确认状态机与内存重读语义；但 `DebugPanel`/`Main` 依赖游戏 `ModHelper` 无法离线实例化，F9 真实面板交互（含启用/关闭测试模式、默认拒绝与自动关闭）、`Main.TryWriteRawForTest` 独立复核、真实钩子、物品实例与存档恢复未覆盖 | 仅离线通过（`tests/reports/m1-c/`）；游戏内部署仍是 M0 版 DLL；M1-C-1 未部署、未实机 | M1-C-2（须另行授权）独立测试档部署并实机验证、更新 `test-log.md`；不得把离线通过写成实机通过 |
| 8 | **每日 tick 时序与水位**：需要 `dayCounter` 已是新一天且 ≥1；重复回调 / 读档重入 / 跨日 | 规则已离线实现（401 条通过）；日切调用路径未接入、未实测 | M1-C 实机观察同日多次回调、跨天、读档重入时水位与 exposure；M2 调度器保证“周五先 tick 后判定” |
| 9 | **文档状态不一致**：M1-A 验收相关状态行已在本轮统一（README / 规格 / `project-plan` / 计划文末 / `src/PlotExpansion/README.md`）；`decisions.md` O 列表与规格 Q 答复仍重叠 | 主要状态行已一致；O 列表待创作者确认清理（第 9 节冲突第 4 条） | 不擅自删旧决定；以 `0b6ad2c`、rev2 报告、规格 §5.1、D-61 为准 |
| 20 | **R5/R6 审查修订新增的测试与断言适配**：S-06 原称“无公开重置入口”，M1-C-1 经批准新增唯一受控 `TryForceReset` 后更新为“唯一 reset/force 公开入口为 `TryForceReset` 且签名精确、无其他重置类入口”；R5 后 S-70–S-89 共 37 处在夹具准备阶段显式启用测试模式（未改断言）；S-73 防御分支与 S-89 内存序列化失败分支由测试程序反射注入；确认状态机/门禁/入口 helper 为离线纯类覆盖，面板真实按钮与 `Main.TryWriteRawForTest` 未离线实例化 | 已在 `tests/reports/m1-c/report.md` 与 §3.6.5 如实标注；除 S-06 外原 919 条未改；新增第 26 组 41 条 | 供 ChatGPT 复审核对 R5 门禁默认关闭/固定载荷/写入前复核与夹具显式启用是否可接受；不得删除防御检查或弱化断言 |
| 10 | **构建 / 环境约束**：游戏运行中无法覆盖已部署 DLL；依赖本机 `local.props` 的 `GameDir`；SDK 在用户目录 | M0 已验证 `-p:SkipModInstall=true` 可只编译不部署、`-p:Deterministic=true` 可复现；`local.props` 已忽略 | 部署前确保游戏关闭；不强杀；不提交 `local.props` / DLL / `bin/` / `obj/`；离线测试不依赖游戏进程 |
| 11 | **Git / 推送**：仓库为公开；直连 github 可能超时；使用 SSH over 443 | 已配置 `ssh.github.com:443` 与专用 key；此前推送正常 | 继续普通 commit + push；不 force push、不提交凭据或本机路径；每次提交附实际 `.cs`、测试原始输出与报告 |
| 12 | **2026-12-25 规则与 D-61 未进代码** | 仅设计文档同步；`LunRules.cs` 为旧 +3 模型；无购买流程（M4） | M4 按规格 Q-14–Q-16、T-14–T-16 实现；D-61 需另行获准修订规则层并补测试；T-16 未确认项先等创作者答复 |
| 13 | **T-16 5 项未确认**（纯度门槛数值、`bottled_water_premium`、不合格 `pink_alt_injector` 处理、低药效反馈组合边界、死亡事件本体阶段） | 文档已显式标记待确认，不擅自决定 | 等创作者 / 小D 回复后更新规格、变量与代码；未确认前实现保持保守 |
| 14 | **历史文档 / 流程图残旧文本**：`docs/plans/m1-*`、`tests/reports/m1-a*` 保留旧 `item_*`、旧水检测 / 治疗 / 致死写法；`story-flow.html` 只同步了摘要文字，历史节点可能仍留旧表述 | `docs/PROJECT-HANDOFF.md` §8 #14、附录 B #8/#9 已记录 | 执行时以现行规格 §5.1 / Q-14–Q-16 与 D-57–D-61 为准；不在历史报告中倒改记录 |
| 15 | **文档编辑踩过的坑**：精确文本锚点常因引号 / 全角符号不一致匹配失败；Windows 下写文件曾出现 CRLF 扩增（`story-flow.html`）；根目录副本与仓库需 `cmp` 同步 | 2026-12-25 已多次修正并做 `git diff --check`、`cmp`、LF 归一 | 改文档用唯一锚点 + 断言计数；写后检查 `git diff --check`、行尾与副本一致性；不要把本机路径写进仓库 |
| 16 | **角色设定与 v0.1 实现范围差异**：设计文档列 7 个晋升机会，v0.1 代码只 6 个（⑦ 禁用） | Q-04 已明确；`LunState` 用 `OpportunityCount = 6` 且 `patrolOpp7 = "disabled"` | 不要在新窗口里把 ⑦ 加进 v0.1；保持 6 机会与既定报级 / 容错规则 |
| 17 | **失败教训：不要把“文档同步”写成“已实现 / 已验证”** | `CHANGELOG` / `PROJECT-HANDOFF` 反复强调四个状态口径；D-61 与购买/检测规则目前仅文档，M1-A rev2 离线通过不等于实机通过 | 新窗口汇报时继续区分小D自测、ChatGPT 审查、创作者验收、实机验证；未实机就写未实机 |
| 18 | **未确认构想被当成需求实现**：内部清查当天额外减少 1 顾客的经营惩罚、购房前后 1–2 周灰线节奏、MOD 叙事目标 | 仅对话构想 / 设计原则，未确认、未入规格、未实现；顾客生成机制与减员安全性尚未核实 | 记录在第 8 节并明确标记未确认；不得直接据此改代码、改数值或改规格；待创作者确认并写入规格后再实施 |
| 19 | **前序批次已通过审查/验收但未实机；M1-C-1 R5 代码审查通过、创作者已正式验收（2026-12-26）** | M1-A rev2、M1-B-1/2/3 均已通过 ChatGPT 审查与创作者验收，但仍未实机（部署仍是 M0 版 DLL）；M1-C-1 初版 `5e102d0` 第一轮 ChatGPT 审查暂不通过（R5/R6），修订 `4774775` 经第二轮审查确认 **R5 测试模式门禁代码审查通过**；R6 文档同步由 rev5 补齐；离线 1161 PASS / 0 FAIL、编译 0 警告 0 错误；**R6 文档同步=已补齐；创作者验收=已通过（2026-12-26）；实机=否（`Main`/真实 F9 交互尚未实机验证）** | 等待准备包审查与创作者对 M1-C-2 的正式执行授权；不得自行部署或启动游戏；M1-C-2 须另行授权 |

---

## 12. 需要我拍板的问题

1. **M1-C-1 R5 测试模式门禁代码审查通过，R6 文档同步由 rev5 补齐；创作者已正式验收 M1-C-1（2026-12-26）；下一步 M1-C-2 待授权**：M1-B-1/2/3 均已通过 ChatGPT 审查与创作者验收（`fe04d4f` 2026-12-26），但**尚未游戏实机验证**。创作者 2026-12-26 批准 M1-C-1 编码并裁定 D-C-3～D-C-8、正式采纳 R2；M1-C-1 初版 `5e102d0` 第一轮审查指出 R5（测试模式门禁）/R6（文档状态），小D修订并提交 `4774775`（编译 0 警告 0 错误、离线 1161 PASS / FAIL 0）；第二轮审查确认 **R5 测试模式门禁代码审查通过**，指出 R6 文档同步未实际落库，本次 rev5 纯文档修订已补齐；**创作者已正式验收 M1-C-1（2026-12-26）**；未部署、未实机，`Main`/真实 F9 交互尚待实机验证。**M1-C-2 部署/实机与 M1-C-3 只读探查执行须另行批准**；M2 及后续未开始、禁止提前开发；真实存档、生命周期钩子与磁盘持久化尚未实机验证。
2. **T-16 五项待确认**（规格 §6.2 T-16）：
   1. 梦尘 / 芬太片“真实纯度不达购买要求”的具体门槛数值（示例 45% 通过、0% 拒绝；**当前未确认，未擅自设为 45%**）；
   2. `bottled_water_premium`（瓶装泉水）是否也移出购买池；
   3. `pink_alt_injector` 纯度 / 欣快 / 毒性任一不合格时：是否仍收购？是否计购买成瘾增加？若实际毒性 ≥750 是否也触发死亡结局；
   4. 低药效反馈组合边界：同场同时有有效成瘾品（≥1000）与低药效品（750–999）时，低药效反馈是否仍记录；
   5. 死亡结局事件本体实现阶段（沿用 Q-10 暂留空，还是以后某批一起做）。
3. **T-15（技术待核实）**：精确“实际欣快度 = 0 / 实际毒性 = 0”的读取 API 或安全算法，是否由小D反编译 / 实测确认？确认前代码不得把“等级 0 / `IsToxic` false”当 0。
4. **T-14 / 旧 ID 修复时机**：M1-B 已完成且未改动规则层；是否另行批准 `M1-A rev3`（或后续批次）把 `LunRules.cs` 常量改成裸 ID `black_injector` / `pink_alt_injector` 并更新 `Program.cs` 测试，还是留到 M4 前？
5. **D-61 规则层修订**：M1-B 已完成且未改动规则层；是否批准作为单独 `M1-A rev3` 批次修订 `LunRules.CommitPendingAddiction` / 相关常量，把每周正向增加夹到 +2 并保留“前两来源已满、第三来源仍属有效增加”的语义？
6. **剩余文档冲突**：M1-A 相关状态行已在本次清理；`decisions.md` 的 O-01–O-08 列表是否按规格 Q 答复统一清理（保留 O-01/O-05 等仍暂缓项）？未确认前不改 O 条目。
7. **自动保存方案（已由创作者决定 D-C-1=B）**：先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存；探查结束后另行提交结果，由创作者决定是否加入自动保存（探查设计见 M1-C 方案 §3.8；执行须另行批准；不调用 `TrySave`、不写 `modData`）。
8. **R-01–R-07 细节**（内部清查三档好感数值、例行评查一题版本、L3 / L5 物品池与周一刷入时点、服务 / 纸条 / 夜报文案、第八周 D55–D57 折算、D23 物品集合、未取物资叠加规则）是否现在补全，还是等对应批次前再定？
9. **D-61 / T-14 修订安排**：M1-B 已完成，D-61 每周 +2 上限与 `item_*` 真实 ID 修正均未进入代码；是否单独作为 `M1-A rev3` 批次，或留到 M4 前再处理？
10. **内部清查经营惩罚构想**：是否要正式立项确认“清查当天额外减少 1 名顾客”？若要做，需先核实顾客生成机制、特殊/事件顾客影响与仅限清查当天的范围。
11. **购房前后灰线节奏构想**：是否要把“购房前约 1–2 周五级服务机会、购房后约 1–2 周帮助戒断回白机会”落成正式时间表和触发规格？
12. **MOD 叙事目标**：是否将“让原版 NPC 反复出场、关系发展，即使玩家不再需要其功能也可能继续关心”作为正式叙事设计原则写入规格/原则文档？

---

## 13. 统计与核对方法

- 标签体系：本文用三种方括号标签（不确定 / 冲突 / 仅对话，未落盘）标注信息可靠性；“不确定”用于仓库 / 对话都没有答案、只能标未知的事项（如 `Newtonsoft.Json` 具体版本、T-15 精确 API、T-16 未决数值、R-01–R-07、ChatGPT 审查原文/复核意见逐字原文）；“冲突”用于同一事项在仓库不同位置或对话与仓库之间存在两种对不上的说法（第 9 节 4 条）；“仅对话，未落盘”用于第 8 节列出的本机 / 会话侧信息与未确认构想。
- 标注数量（正文条目，不含本统计段）：不确定 7 处；冲突 4 处；仅对话，未落盘 10 处（含 3 项未确认构想/叙事原则）。`lowPotencyFeedbackPending` 原列为冲突第 4 条，2026-12-25 已按正式规格澄清并移入第 9.2 节（非冲突）。
- 验证方式：`git fetch && git pull --ff-only origin main`、`git ls-files`、`git log`、全文读取上述源码与文档、`cmp` 根目录规格副本、核对 `tests/reports/m1-a-rev2/test-output.txt` 末尾统计。2026-12-25 本次补全由创作者提供 M1-A rev2 正式验收结论（ChatGPT 独立代码审查通过、创作者验收通过），已写入 `docs/PROJECT-HANDOFF.md` 与本文件；仓库内无独立审查原文。
- （历史记录，2026-12-25 一致性收尾轮次）本次**未**改动任何 `.cs`、测试程序、工程配置或 `manifest.xml`；**未**编译、运行测试、部署、启动游戏、接触存档。仅修改文档。
- **2026-12-26 M1-C-1 实施与 R5/R6 修订轮次**：修改 `src/PlotExpansion/Core/TestModeGate.cs`（新）、`Core/PanelActionConfirm.cs`、`LunStateService.cs`、`DebugPanel.cs`、`Main.cs`、`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`Program.cs`，更新 `tests/reports/m1-c/{report.md,build-mod.txt,build-tests.txt,test-output.txt}`；**编译两工程 0 警告 0 错误；离线测试 1161 PASS / 0 FAIL、退出码 0**（`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`）；**未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存**。文档同步：方案 rev4、`PROJECT-HANDOFF.md`、本文件、`CHANGELOG.md`。
- **2026-12-26 M1-C-1 第二轮审查后 rev5 纯文档修订轮次**：仅修改 `docs/plans/m1-c-implementation-plan.md`（rev5）、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`CHANGELOG.md`；记录 ChatGPT 第二轮审查确认 **R5 测试模式门禁代码审查通过**、指出上次报告声称 R6 文档同步已实际未落库、由本次 rev5 补齐文档同步；**未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件；未编译、未运行测试、未部署、未启动游戏、未接触存档**；状态：R5 代码审查通过、R6 文档同步已补齐、创作者已正式验收（2026-12-26）、实机未验证、M1-C-2 未授权。
- **2026-12-26 M1-C-1 正式验收确认与 M1-C-2 准备包轮次（rev6）**：未修改任何已验收 `.cs`/测试/工程/manifest 或游戏文件；新增 `deploy/m1-c-2/` 候选部署包与说明/哈希清单（DLL SHA256 `d0f8ec84...`，固定 `SourceRevisionId=4774775...` 构建；历史报告中的 `a7b88441...` 未复现，已在准备报告 H 列出待确认）、`scripts/m1-c-2/` 三个纯 ASCII 脚本（备份/恢复/模拟测试）与 50 断言 PASS 日志（只在 `%TEMP%` 独立目录测试并清理，未接触真实存档）、`docs/plans/m1-c-2-test-manual.md`（33 用例 8 要素）、准备报告；更新方案 rev6、两份交接文档、`CHANGELOG.md` 与 `tests/test-log.md`（仅准备记录，实机项仍“未验证”）。状态：M1-C-1 代码审查+创作者验收通过、未实机；M1-C-2 准备完成但未获正式执行授权；自动保存未批准；M1-C-3 未执行。
- **2026-12-26 M1-C-2 准备包审查修订 r2 轮次（rev7）**：未修改任何已验收 `.cs`/测试 C#/工程/manifest；唯一候选改定 `033b4a72...`（`SourceRevisionId=4774775...` + `EnableSourceLink=false`，重复构建一致；旧 `d0f8ec84...`/`a7b88441...`/`fbb7d911...` 作废，证据缺口见 `dll-hash-investigation.md`）；`Backup-SaveDirectory.ps1`/`Restore-SaveDirectory.ps1` 增加根目录重解析点默认拒绝、`SafetyRoot` 必填、EXTRA 总数与 `WILL BE DELETED` 警告、删除前再警告（脚本纯 ASCII）；`Test-Scripts-Simulation.ps1` 新增 T20/T21 Junction 源根/目标根拒绝与 T23 缺 SafetyRoot 拒绝、T22 SymbolicLink 因权限 SKIP，重跑 **60 PASS / 0 FAIL / 1 SKIP**，清理记录入日志；手册去除本机路径改占位符、加路径核对规则、更新恢复两步流程与候选哈希；准备报告 r2、调查记录、方案 rev7、两份交接、CHANGELOG、test-log 与旧报告注记同步。**M1-C-1 已审查+创作者验收未实机；M1-C-2 仍未获正式执行授权；自动保存未批准；M1-C-3 未执行。**
- **2026-12-26 M1-C-2 准备包子目录 Junction 递归加固 r3 轮次（rev8）**：未修改任何已验收 `.cs`/测试 C#/工程/manifest；新增 `Probe-PS51-JunctionBehavior.ps1` 并在 `%TEMP%` 实测 PowerShell 5.1.26100.10248 默认 `-Recurse` 不进入子目录 Junction 目标（`-Directory` 仅返回 Junction 自身、`-File` 仅源文件；显式传 Junction 路径可访问目标），原始输出 `tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`；备份/恢复脚本 `Backup-SaveDirectory.ps1`（379 行，SHA256 `84fc16da...`）/`Restore-SaveDirectory.ps1`（542 行，SHA256 `8ad32fe8...`）改用显式栈式 `Get-SafeTree` 逐层遍历（不使用 `Get-ChildItem -Recurse`），每子项进入/读取/复制前检查 `ReparsePoint` 即拒绝；`Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 全部改用；备份先源树校验再创建备份目录；`Test-Scripts-Simulation.ps1`（449 行，SHA256 `a41297bc...`）新增 T24（源树子目录 Junction 拒绝，8 断言）与 T25（恢复目标树子目录 Junction 拒绝，5 断言），全量重跑 **73 PASS / 0 FAIL / 1 SKIP（T22 SymbolicLink 权限不足）**，日志 `script-simulation-log.txt`（253 行，SHA256 `88b9b257...`）；手册 r3 新增 §0 第 10 条（仍无本机路径，454 行，SHA256 `e8c26981...`）；准备报告 r3、分析报告 `ps51-subdir-junction-analysis.md`、方案 rev8、两份交接、CHANGELOG、test-log、baseline-check 同步。**M1-C-1 已审查+创作者正式验收未实机；M1-C-2 仍未获正式执行授权；自动保存未批准；M1-C-3 未执行；未部署/未启动游戏/未接触真实存档。**

---

## 14. 新窗口启动指引（按顺序）

1. 阅读本文件 `docs/HANDOFF-小D.md`（技术交接、代码结构、测试证据与待办）。
2. 阅读 `docs/PROJECT-HANDOFF.md`（项目权威交接：创作者确认的设计、规则、阶段与验收状态）。
3. 阅读 M1-B 正式实现规格（`docs/specs/len-v0.1-implementation-spec.md` §5.1、§10–§11 与 `docs/plans/m1-implementation-plan.md` 的 M1-B 范围）。
4. 检查当前 Git 分支、HEAD commit 与工作区状态（`git status`、`git log -1`）。
5. 确认 **M1-A rev2（`0b6ad2c`）与 M1-B-1/2/3（`1cfa80d`、`15056b7`、`fe04d4f`）均已通过 ChatGPT 代码审查与创作者验收**，但均**尚未游戏实机验证**；**当前代码基线为 M1-C-1 R5/R6 修订 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）**，初版 `5e102d0` 第一轮审查暂不通过，修订后 ChatGPT 第二轮审查确认 **R5 测试模式门禁代码审查通过**，但指出 R6 文档同步未实际落库；本次 rev5 纯文档修订已补齐方案/交接/CHANGELOG 文档同步；**创作者已正式验收 M1-C-1（2026-12-26）；未部署、未实机；`Main`/真实 F9 交互尚未实机验证**。
6. 确认 **D-61 是创作者确认的设计规则但尚未进入 C# 代码**，也没有针对 D-61 的离线测试；`LunRules.cs` 仍为旧 +3 / `item_*` 口径；不要当作已实现或已验证。
7. 确认 **M1-C-1 仅覆盖 F9 四分类 21 按钮面板/受控强制重置/默认关闭测试模式门禁（R5）/`RawTextPresence`/确认状态机/`Dirty` 重读确认与离线测试**；**M1-C-2（部署/`mod-scan`/独立测试存档实机）尚未获授权，M1-C-3 只读探查仅设计获准、执行须另行批准，M2 及后续未开始、禁止提前开发**；**真实存档读写、生命周期钩子、磁盘持久化与 F9 真实面板交互（含测试模式启用/关闭）均尚未实机验证**。
8. 先读取 **M1-C 方案 rev8** 与 `docs/PROJECT-HANDOFF.md` §5/§10/§11，向创作者/ChatGPT 汇报当前状态；**M1-C-1 已通过代码审查与创作者正式验收（未实机）；M1-C-2 准备包完成 r2 修订与 r3 子目录 Junction 递归加固（唯一候选 033b4a72...、`Get-SafeTree` 显式逐层遍历拒绝子目录重解析点、SafetyRoot 必填、73 PASS / 0 FAIL / 1 SKIP），但仍未获正式执行授权**。**未获创作者正式批准 M1-C-2 执行前，不进入 M1-C-2、不部署、不启动游戏、不接触真实存档、不订阅夜切钩子、不实现自动保存，也不直接从 M2 开始。**
