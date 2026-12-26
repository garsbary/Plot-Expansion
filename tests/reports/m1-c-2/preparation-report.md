# M1-C-2「部署与真实游戏测试」准备报告（审查修订版 r3 · 非执行授权）

> 编制日期：2026-12-26（审查修订 r2；同日 r3 补充核查子目录 Junction 递归枚举并加固脚本）
> 编制人：小D（助手）
> 本报告性质：**仅为 M1-C-2 准备阶段交付物**。M1-C-2 **尚未获得创作者正式执行授权**；本报告不构成部署、启动游戏、真实存档备份/恢复、修改自动保存或 Steam 云同步设置、或执行任何实机测试的许可。
> 本轮实际发生：只读核对 Git 基线、只读查询历史构建记录与程序集元数据、在本机仓库以 `-p:SkipModInstall=true` 重建规范候选 Release DLL 并重生成部署包、r2 修订备份/恢复脚本与模拟测试并在 `%TEMP%` 独立临时目录重跑（60 断言全 PASS、1 SKIP）、修正测试手册与文档；r3 新增 PS 5.1 探针、将脚本树遍历改为显式 `Get-SafeTree` 并重跑全量模拟（73 PASS / 0 FAIL / 1 SKIP）。**未修改任何已验收 `.cs` 代码/测试 C#/工程配置/manifest；未部署 DLL 到游戏目录、未启动游戏、未访问/列出/打开/备份/恢复/修改真实存档目录、未修改自动保存或 Steam 云同步设置、未执行 `mod-scan` 或任何实机用例、未执行 M1-C-3 夜切探查。**
> **r3 补充（2026-12-26，审查唯一补充项“递归枚举是否可能进入子目录 Junction”）：** 新增 PowerShell 5.1 行为探针并在 `%TEMP%` 实测；将两个准备脚本的树遍历改为显式栈式逐层 `Get-SafeTree`（不使用 `Get-ChildItem -Recurse`，每子项进入/读取/复制前检查 `ReparsePoint` 即拒绝）；新增 T24/T25 子目录 Junction 模拟测试并全量重跑，结果 **73 PASS / 0 FAIL / 1 SKIP**；同步手册、方案 rev8、交接、日志与报告。详见 §0.1 与 `tests/reports/m1-c-2/ps51-subdir-junction-analysis.md`。

## 0. 本轮审查修订总览（对应审查意见一至七）

| 审查要求 | 本轮处理 | 结果/证据 |
|---|---|---|
| 一、解决候选 DLL 历史哈希差异 | 调查 `fbb7d911...`（初版报告）、`a7b88441...`（R5 报告）与上一版候选 `d0f8ec84...`；确认默认构建的双 HEAD 嵌入通道（InfoVersion + SourceLink），按固定 `SourceRevisionId=4774775...` 且 `EnableSourceLink=false` 重建唯一规范候选 | 新唯一候选 **`033b4a72...`**（见 A.2、B 与 `dll-hash-investigation.md`）；旧哈希退出部署校验；旧产物缺失的证据缺口如实列出 |
| 二、加固备份/恢复脚本根目录重解析点检查 | 备份脚本在读取源目录前检查 `SourceDir` 根及已存在 `BackupRoot` 根；恢复脚本在读取/改动前检查 `BackupDir`、`TargetDir`、`SafetyRoot`（若存在）、`payload` 根；遇 Junction/SymbolicLink/其他 ReparsePoint 默认 `Fail` 拒绝且不跟随/修改/删除 | 模拟新增 T20/T21 Junction 源根与目标根拒绝（目标内容不变、链接本身保留、未创建备份/安全目录）；T22 SymbolicLink 因本机权限无法创建而 `TEST_SKIP` 如实记录；备份/恢复脚本保持纯 ASCII |
| 三、修正手册绝对路径 | 测试手册命令示例全部改为 `<你电脑上选择的...>` 通用占位符，移除本机具体路径；新增路径选择/逐字核对提醒；恢复脚本 `SafetyRoot` 改为 **Mandatory 必填**（无默认目录） | 手册中 `garsbary` 与 `C:\Users\` 出现次数均为 **0**；占位符+提醒见手册 §0.8/§0.9、P-04/P-08、T-C-35 |
| 四、重新检查恢复流程 | 增加 `EXTRA` 总数与明确删除警告（启用 `-AllowRemoveExtraTargetFiles` 时输出 `WILL BE DELETED` 提示，dry-run 时也提示），删除前再次输出删除警告；保持 dry-run、安全包先行、回滚指令、恢复后实测清单与完全一致才报成功 | 见 E 节逐项核对表（7 项全部满足；dry-run 清单/安全包/删除警告/回滚/清单已由模拟日志覆盖） |
| 五、更新文档和状态 | 更新准备报告、手册、方案 rev7（r3 已升级 rev8）、`PROJECT-HANDOFF.md`、`HANDOFF-小D.md`、`tests/test-log.md`、`CHANGELOG.md`、旧报告注释；保留 M1-C-1 已正式验收事实与 M1-C-2 未授权边界 | 见 I 节；M1-C-2 仍为准备/审查阶段，未写实机通过或已授权 |
| 六、禁止事项 | 全程未部署、未启动游戏、未访问/操作真实存档、未真实备份/恢复、未改自动保存/云同步、未执行 `mod-scan`/实机用例/M1-C-3、未改已验收业务代码 | `git diff 4774775 -- src tests/PlotExpansion.Tests` 为空 |

### 0.1 r3 补充修订（子目录 Junction 递归枚举核查，仍非执行授权）

| 审查关注点 | 本轮处理与结论 | 证据 |
|---|---|---|
| PowerShell 5.1 对子目录 Junction 的 `Get-ChildItem -Recurse` 行为 | 新增探针 `scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1` 在 `%TEMP%` 独立目录实测：**PS 5.1.26100.10248（Desktop）** 下 `-Recurse -Force -Directory` 仅返回 Junction 自身（`Directory, ReparsePoint`），`-File` 仅返回源目录自身文件，均未进入外部目标；显式传入 Junction 路径才访问到目标内文件 | `tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`（原始输出，SHA256 `d2edd09e23e69f9a38878575a59235b6388b53bea4ab3c13dc9528b1f124feac`）；`tests/reports/m1-c-2/ps51-subdir-junction-analysis.md`（结论/依据/边界，SHA256 `25e6ff3fc46e49e70a9376fd4367ee761199207145083b378f7e3ecba506420c`）；探针脚本 SHA256 `456bb1b6100327f9db1fab0552059680f1d4f21dcd4d0118ef5c71288043a751` |
| 原 `Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 检查顺序是否足够 | 结论：**不够作为显式保证**——原实现依赖 `-Recurse` 默认行为，`Get-Manifest` 只检查枚举到的文件而未检查子目录重解析点（本机 5.1 下会静默跳过 Junction 而非 fail-closed）；备份先创建备份目录再读源清单；`Copy-TreeNoDelete` 先创建目标目录再枚举 | 已改为显式 `Get-SafeTree` 栈式逐层遍历并前置检查；三个函数全部改用；备份在创建备份根/目标目录前完成源树遍历；`Copy-TreeNoDelete` 在创建目标前完成整树校验 |
| 增加独立临时目录子目录 Junction 测试 | **T24（8 断言）**：备份源树内子目录 Junction 指向独立外部目录 → 拒绝（退出码非 0，输出 `reparse point ... encountered in directory tree; refusing to follow` 与 `linked_external`）、未列出/复制外部文件名、未创建备份根/目标、外部与源内容哈希/数量不变、Junction 链接保留且仍可解析、外部文件未进入备份目标。**T25（5 断言）**：恢复目标树内子目录 Junction → 拒绝、目标内容/外部不变、链接保留、未创建安全目录 | 完整模拟测试 **`SIMULATION_TEST_PASS count=73`（73 PASS / 0 FAIL / 1 SKIP；退出码 0）**；唯一 SKIP 仍为 T22 SymbolicLink 创建权限不足；日志 `tests/reports/m1-c-2/script-simulation-log.txt`（253 行，SHA256 `88b9b257b3163291ec3ae7646b0cb2a829349b29791446d64cbebb9472b00049`）；仅在 `%TEMP%` 独立临时根运行并清理，真实存档未访问 |
| 禁止事项（r3） | 仅改准备脚本、模拟测试、探针与文档；**未改任何已验收 `.cs`/测试 C#/工程/manifest；未编译/部署、未启动游戏、未访问/操作真实存档、未真实备份/恢复、未改自动保存/云同步、未运行 `mod-scan`/实机用例/M1-C-3** | `git diff 4774775 -- src tests/PlotExpansion.Tests` 为空；M1-C-2 仍非执行授权 |

---

## A. 当前代码与文档基线核对结果

### A.1 基线与范围

| 核对项 | 结果 | 依据/说明 |
|---|---|---|
| 仓库分支 / 上轮准备提交 | `main` @ `03be8a0a1fe309f7954deb73e32b06cd08d3cedb`（`03be8a0`，r2 提交后复核；r2 主修订提交 `b703668932bbb434801424be878220d66ad97278`；本次 r3 修订提交 SHA 见交付） | `git rev-parse HEAD` |
| 已验收 M1-C-1 代码基线 | `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，ChatGPT 代码审查通过、创作者 2026-12-26 正式验收；**尚未实机**） | Git 历史与验收口径不变 |
| 验收代码后是否有代码变化 | **无** | `git diff 4774775..HEAD -- src tests/PlotExpansion.Tests` 输出为空；`4774775` 后提交均为文档/准备材料（`3ea165a`、`3eddbe7`、`c46159c`、`b703668`、`03be8a0` 与本次 r3 修订） |
| 已验收业务代码是否改动 | **未改动** | r2 改 `.md`/`.txt`/两份脚本、重建候选 DLL/manifest 并更新包内文档/清单；r3 追加探针脚本、模拟测试与文档/证据，**未再重建/替换候选 DLL**；`src/`、`tests/PlotExpansion.Tests/*.cs`、`*.csproj`、`src/PlotExpansion/manifest.xml` 全程零改动 |
| 游戏当前已部署 DLL | 仍为 M0，未动 | 只读查询：7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`，`InformationalVersion=1.0.0+9338c7a7...`；manifest SHA256 `43eb9c42...` |
| manifest 版本 | 仍 `0.1.0`（未改） | `manifest.xml` 637 字节，SHA256 `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b`，与 `src/PlotExpansion/manifest.xml` 逐字节一致 |
| 依赖 | 无需额外随包 DLL | 工程引用游戏自带程序集均 `Private=false` |
| 文档口径 | 已同步 r3（方案 rev8） | M1-C-1 已审查+创作者正式验收+未实机；M1-C-2 准备包 r3 修订完成、**尚未获正式执行授权**；自动保存未批准；M1-C-3 未执行 |

### A.2 候选 DLL 历史哈希差异调查结论（摘要；详见 `tests/reports/m1-c-2/dll-hash-investigation.md`）

**调查对象与结论**：唯一候选 DLL 改定为 **`deploy/m1-c-2/PlotExpansion.dll`，107,008 字节，SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`**；初版报告 `fbb7d911...`、R5 报告 `a7b88441...`、r1 候选 `d0f8ec84...` **全部退出部署校验值口径**。

**已证实的事实**：
1. **旧报告有多个不同哈希**：commit `5e102d0` 中 `tests/reports/m1-c/report.md` 第 73 行记 `fbb7d911628d2520ba44eca5164e2b4979ccad4d5650efc1f73cab24037c9079`；commit `4774775` 中同文件第 68 行改为 `a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3`（均为 107,008 字节，未部署）。两次报告的命令均为 `dotnet build -c Release -p:SkipModInstall=true -v:m ...`，**未固定 `SourceRevisionId`、未关闭 SourceLink**。
2. **两次构建都发生在代码提交之前**：`/tmp/m1c-build-mod.txt` mtime 为 13:02:35，早于 `5e102d0` 提交时间 13:04:14；`/tmp/m1c-r5-build-mod.txt` mtime 为 13:30:13，早于 `4774775` 提交时间 13:32:29。R5 构建时最近提交为 `712dac4`（13:09:49）。日志只有 316 字节的编译摘要，不含 DLL 哈希/完整属性/工作树状态。
3. **旧产物与旧元数据不存在可验证副本**：在本工作区与 `%TEMP%` 范围查找名为 `PlotExpansion.dll` 的文件，r1 时仅有 `deploy/m1-c-2/PlotExpansion.dll`（旧 `d0f8ec84`）、`bin`/`obj` 构建输出；旧 `fbb7d911`/`a7b88441` 的 DLL、PDB、`AssemblyInfo.cs`、`sourcelink.json` 已被后续构建覆盖，未找到副本。游戏 `Mods` 只是 M0 DLL。
4. **SDK 默认把构建时 HEAD 同时写入两处（实际验证）**：工程未禁用默认行为时，`AssemblyInformationalVersion` = `1.0.0+<当前 git HEAD>`，`obj/.../PlotExpansion.sourcelink.json` 指向 `https://raw.githubusercontent.com/garsbary/PlotExpansion/<当前 git HEAD>/*`。已部署 M0 DLL 也带 `1.0.0+9338c7a7...`，印证该行为长期存在。
5. **上一版 `d0f8ec84...` 依赖文档 HEAD，不是稳定候选**：r1 构建时 HEAD=`3eddbe7`（文档提交）、SourceLink 开启、`SourceRevisionId=4774775...` 固定，两次得到 `d0f8ec84...`；本次在同一验收源码树（HEAD=`c46159c`）用完全相同命令得到 `3fd10ad8...`（SourceLink 变为 `c46159c`，但 `InformationalVersion` 仍为 `1.0.0+4774775...`）。仅增加 `-p:RepositoryCommit=4774775...` 或 `3eddbe7...` 未能覆盖 SourceLink 从 git 读取的提交，结果仍 `3fd10ad8...`。
6. **规范候选（关闭 SourceLink + 固定 SourceRevisionId）**：在同一工作区连续两次 `-t:Rebuild` 均得 `033b4a72...`（详情见 A.3）。
7. **固定 `SourceRevisionId` 的产物确实基于已验收源码树**：已验收提交 `4774775` 到当前工作树 `src/` 与 `tests/PlotExpansion.Tests/` 零差异；用 `git archive 4774775 src` 解压到独立临时目录也能成功编译（0 错误），产物 `InformationalVersion` 同为 `1.0.0+4774775...`，但其哈希为 `d5086002...`，唯一已定位差异是 DLL 内嵌 PDB 绝对路径变为临时目录（二进制字符串提取确认；PathMap 实验未能改写该 DebugDirectory 路径）。本机无法在保持验收工作区不变的前提下用“另一个源码目录 + 原 PDB 绝对路径”复现字节相同，因此以 Git 源码树零差异 + 同路径重复构建一致作为可核实依据，如实说明边界。

**合理推测（未经逐字节证实，不得当作旧哈希的已证明来源）**：
- 旧 `fbb7d911...` / `a7b88441...` 很可能分别来自 13:02 / 13:30 未提交或未固定 HEAD 元数据时的构建（当时 HEAD 约为 `0687572` / `712dac4`，且 InfoVersion/SourceLink/工作树未提交内容与后来提交存在差异）；`fbb7d911...` 与 `a7b88441...` 无法复现/核验，明确保留**证据缺口**，不编造具体字节原因。

### A.3 规范候选 DLL 元数据与构建验证

| 项目 | 值 | 验证方式 |
|---|---|---|
| 大小 / SHA256 | 107,008 字节 / `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6` | `sha256sum`、连续两次 `-t:Rebuild` 一致 |
| AssemblyVersion / FileVersion | `1.0.0.0` / `1.0.0.0` | `AssemblyName.GetAssemblyName` / `FileVersionInfo` |
| ProductVersion / InformationalVersion | `1.0.0+4774775724aff32208444e90741e0cc4b456c8b6` | `FileVersionInfo.ProductVersion`、`obj/.../PlotExpansion.AssemblyInfo.cs` |
| SourceLink / 文档 HEAD 泄漏 | 无 `PlotExpansion.sourcelink.json`；DLL/PDB 中 `c46159c`、`3eddbe7`、`sourcelink`、`githubusercontent` 检索均为 0 命中 | 生成文件检查 + 二进制字符串检索 |
| 构建命令（固定全部元数据） | `dotnet build -c Release -t:Rebuild -p:SkipModInstall=true -p:Deterministic=true -p:EnableSourceLink=false -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6 -v:m src/PlotExpansion/PlotExpansion.csproj` | 退出码 0、**0 警告 0 错误** |

**旧哈希调查的对照实验表**（同一仓库路径、不同 MSBuild 参数）：

| 场景 | HEAD / SourceLink | 关键参数 | InfoVersion | DLL SHA256 |
|---|---|---|---|---|
| r1 旧候选（当时） | HEAD=`3eddbe7` / SourceLink 写 `3eddbe7` | 固定 `SourceRevisionId=4774775...` | `1.0.0+4774775...` | `d0f8ec84...`（依赖 HEAD） |
| 本轮同命令 | HEAD=`c46159c` / SourceLink 写 `c46159c` | 固定 `SourceRevisionId=4774775...` | `1.0.0+4774775...` | `3fd10ad8...` |
| 加 `RepositoryCommit` | HEAD=`c46159c` / SourceLink 仍写 `c46159c` | 加 `-p:RepositoryCommit=4774775...`/`3eddbe7...` | `1.0.0+4774775...` | 仍 `3fd10ad8...` |
| 默认不固定 | HEAD=`c46159c` / SourceLink 写 `c46159c` | 无固定 | `1.0.0+c46159c...` | `21ebe32b...` |
| 仅关 SourceLink 不固定 | HEAD=`c46159c` / 无 SourceLink | `-p:EnableSourceLink=false` | `1.0.0+c46159c...` | `36ff60bc...` |
| **规范候选** | HEAD=`c46159c` / **无 SourceLink** | `-p:EnableSourceLink=false` + 固定 `SourceRevisionId=4774775...` | `1.0.0+4774775...` | **`033b4a72...`（两次一致）** |
| 纯归档临时目录 | 无 .git / 无 SourceLink | 固定 `SourceRevisionId=4774775...` | `1.0.0+4774775...` | `d5086002...`（仅内嵌 PDB 路径为临时目录） |

**为什么可采用 `033b4a72...` 作为唯一候选**：源码与验收提交逐文件一致；元数据仅指向验收提交、无任何文档 HEAD 泄漏；构建结果可重复；不需要为旧哈希改任何已验收代码。**警告：DLL 内嵌绝对 PDB 路径，且工程无跨机复现路径配置；因此部署必须使用 Git 中提交的 `deploy/m1-c-2/PlotExpansion.dll`，不得现场重新编译替代，不得使用旧哈希。**

**提交后 HEAD 无关性复核（2026-12-26，r2 修订提交 `b703668932bbb434801424be878220d66ad97278` 之后）**：在同一工作区（此时 HEAD 已从 `c46159c` 前进到 `b703668`）用完全相同的规范命令再执行一次 `-t:Rebuild`，产物 SHA256 仍为 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`，与 `deploy/m1-c-2/PlotExpansion.dll` 逐字节一致（`cmp` 无差异），且 `PlotExpansion.sourcelink.json` 不存在——实证关闭 SourceLink 并固定 `SourceRevisionId` 后构建不依赖 git HEAD。

---

## B. 候选部署包及 SHA256 清单（规范候选 r2）

目录 `deploy/m1-c-2/`；对应源代码 commit `4774775724aff32208444e90741e0cc4b456c8b6`。`sha256sum -c SHA256SUMS.txt` 全部 `OK`。

| 文件 | 字节数 | SHA256 | 用途 |
|---|---:|---|---|
| `PlotExpansion.dll` | 107,008 | `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6` | **唯一候选 Release DLL**；部署 |
| `manifest.xml` | 637 | `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b` | 模组清单 `0.1.0`；部署 |
| `build-mod.txt` | 307 | `0005780290a33bb80ba074407c82101b3c72d000dc35c7683fb41a3a2c02b487` | 规范 Release 构建原始日志；不部署 |
| `PACKAGE-INFO.md` | 5,287 | `80c08b3788d69e0d6b7929449ff6f0f4394b4f30e14bf711a2b6fb7553f6b525` | 包说明/构建说明/哈希；不部署 |
| `MOD-SCAN.md` | 2,982 | `fda47eace8fc2f47fedaba849b991bee54642038f2d3e51fbd157759119593b1` | `mod-scan` 说明与静态预检；不部署 |
| `FILES.txt` | 450 | `2e8dadbd773eacac36b70a3f18a6a65305d9815f7d5ef57b748e2cb9dc7d821a` | 文件清单（路径/长度/SHA256）；不部署 |
| `SHA256SUMS.txt` | 479 | `7263e10b1eabafa3759490eadb43fcbb97a1bc621f434890b2404fc90cf4d474` | 上述 6 项校验清单（不含自身） |

**`mod-scan`**：本轮仍 **未执行（NOT RUN）**（准备阶段禁止启动游戏）。`MOD-SCAN.md` 已更新为规范候选 DLL 哈希；静态预检结果不变（manifest XML 可解析、ID/版本/作者/游戏版本/Assemblies 合法、Prerequisites/Capabilities 为空、无未声明 DLL、源码无直接 Harmony/Reflection.Emit 引用）。正式 `mod-scan plot_expansion` 须在 M1-C-2 获正式授权并部署启动后作为 T-C-01 执行，不得提前宣称通过。

---

## C. Release 构建日志（规范候选）

命令同 A.3。原始日志 `tests/reports/m1-c-2/build-mod.txt`（与包内 `build-mod.txt` 逐字节一致）：

```text
  正在确定要还原的项目…
  所有项目均是最新的，无法还原。
  PlotExpansion -> C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\Plot-Expansion\src\PlotExpansion\bin\Release\netstandard2.1\PlotExpansion.dll

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:02.25
```

说明：日志中的绝对路径仅为本机构建机证据；**本报告/手册中的执行命令与示例不使用该路径**。本轮未重新运行离线 C# 测试套件（未改已验收 C# 代码）；M1-C-1 历史离线结果 1161 PASS / 0 FAIL 仍见 `tests/reports/m1-c/`（未实机）。

---

## D. 备份脚本及逐项安全说明

文件：`scripts/m1-c-2/Backup-SaveDirectory.ps1`（**379 行，纯 ASCII（0 个非 ASCII 字节）、无 BOM，兼容 Windows PowerShell 5.1**；SHA256 `84fc16da85111c3cd6fc39a5a5131624e7217c52230cd48e312195e3e662f5e1`）。

生产调用示例（**仅示意，需授权后由创作者在自己电脑上选择路径并替换占位符**）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Backup-SaveDirectory.ps1 `
  -BackupRoot "<你电脑上位于游戏存档目录之外、且在 Git 仓库之外的备份根目录>"
# 省略 -SourceDir 时默认动态使用 %USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen
```

| 安全要求 | 实现（与行号） | 避免的问题 |
|---|---|---|
| 根目录自身重解析点拒绝（本轮新增） | 源目录存在性检查后、枚举/读取任何内容前：`Test-IsReparsePoint $sourceFull`（`[IO.File]::GetAttributes` 与 `FileAttributes.ReparsePoint` 按位与，L240–L244）；读取失败或命中即 `Fail` 输出 `source root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it` | Junction/SymbolicLink 作为 `SourceDir` 根时不跟随、不读、不改、不删；返回退出码 1 |
| 备份根已有路径也是重解析点时拒绝 | `Test-Path $backupRootFull` 为真时检查其根属性，命中 `Fail ('backup root directory is a reparse point ... refusing to write through or modify it')` | 不从联接点目录向外写出备份 |
| 枚举树内部重解析点拒绝（r3 加固） | 新增 `Get-SafeTree`（L85–L120）：**不使用 `Get-ChildItem -Recurse`**，显式栈式逐层遍历；对每个子项在加入列表/压栈/读取/复制**之前**检查 `ReparsePoint`，命中即抛错 `reparse point ... encountered in directory tree; refusing to follow, read, copy, modify, or delete it: <path>`。`Get-Manifest`、`Get-DirectoryList`、`Copy-TreeNoDelete` 全部改用；备份 L296–L299 在创建任何备份目录前完成源树遍历与校验；`Copy-TreeNoDelete` 在创建目标目录前完成整树校验 | 不沿内部子目录 Junction/SymbolicLink 越界读取或复制；即使在假设 `-Recurse` 会跟随的版本，也不会进入目标；T24 验证子目录 Junction 拒绝且外部文件未读取/复制（8 断言 PASS） |
| 明确打印源/目标 | `source=`、`backupRoot=`、`backupTarget=`、`expectedSave=`、`repoRoot=` 开头日志 | 方向可肉眼看错；操作者仍须逐字核对 |
| 进程关闭检查 | `Get-Process -Name Probably Stolen` 存在即 `Fail` | 游戏运行中不备份 |
| 源目录确认为预期存档目录 | 生产模式 OrdinalIgnoreCase 精确等于 `expectedSave`；要求存在 `saves_index.es3` 且至少一个 `save_*.es3`；`-SimulationTest` 禁止指向真实存档路径；拒绝源在仓库内、拒绝源为 `BackupRoot` 祖先等 | 不把错误目录当存档备份 |
| 拒绝覆盖已有备份、不删除源 | 目标 `backup_<时间戳>` 已存在立即 `Fail`；`Copy-TreeNoDelete` 目标存在即抛错，`File.Copy(..., $false)` 不覆盖；源只读 `Open(Read)`+哈希，无任何删除代码 | 不覆盖旧备份、不改源文件 |
| 整目录 + 完整清单 + 失败不报成功 | 逐文件复制全部子目录/文件（含隐藏/系统）；写 `SHA256SUMS.txt`、`DIRECTORIES.txt`、`backup-info.json`；比对源复制前/后、源与 payload、目录列表，任一不一致 `BACKUP_FAILED` 退出码 1，全部一致才 `BACKUP_SUCCESS`/`VERIFIED_IDENTICAL` | 不把半截或变化中的备份当成功 |

**Windows 链接类型兼容性说明（不夸大覆盖）**：脚本使用 `[IO.File]::GetAttributes()` 的 `FileAttributes.ReparsePoint` 位判定（理论上覆盖所有重解析标签），本机模拟仅实际创建并验证了 **Junction**（作为源根 T20、作为源树内子目录 T24）。**SymbolicLink 创建在本机被拒绝（`Administrator privilege required for this operation`，缺少 `SeCreateSymbolicLinkPrivilege`/开发者模式）**，故未实测 SymbolicLink；其他重解析类型（如挂载点等）未构造实测。代码对任何带 `ReparsePoint` 属性的根都会拒绝，但报告只声明“Junction 已实测；其他类型未实测，依赖操作系统属性位判定”，不宣称已覆盖未经测试的类型。

---

## E. 恢复脚本及逐项安全说明（含审查意见四的 7 点复核）

文件：`scripts/m1-c-2/Restore-SaveDirectory.ps1`（**542 行，纯 ASCII、无 BOM**；SHA256 `8ad32fe8e84084b803c560bccdc23a944c6f1126f64c060ecc66d4b987bbb9db`）。**默认 dry-run，只有显式 `-ExecuteRestore` 才改动目标**。`-SafetyRoot` 已改为 **Mandatory 必填，无任何默认目录**；`-TargetDir` 默认按 `%USERPROFILE%` 动态解析（不是某个人的机器绝对路径），通常省略。

两步调用示例（**仅示意，需授权后由创作者自行替换占位符，禁止照抄小D机器路径**）：

```powershell
# 1) dry-run：只校验+打印计划，不改任何文件/不创建安全目录
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Restore-SaveDirectory.ps1 `
  -BackupDir "<P-04备份目录完整路径>" `
  -SafetyRoot "<你电脑上选择的安全根目录：在存档目标、备份目录、Git仓库之外>"

# 2) 核对 dry-run 的 EXTRA 清单后再执行（需要清理 EXTRA 时显式追加 -AllowRemoveExtraTargetFiles）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Restore-SaveDirectory.ps1 `
  -BackupDir "<P-04备份目录完整路径>" `
  -SafetyRoot "<你电脑上选择的安全根目录：在存档目标、备份目录、Git仓库之外>" `
  -ExecuteRestore -AllowRemoveExtraTargetFiles
```

| 审查核查点 | 脚本当前实现与位置 | 模拟证据 |
|---|---|---|
| 1. dry-run 完全不修改目标 | 未传 `-ExecuteRestore` 时，所有校验/路径隔离/进程检查后打印计划与 `DRY_RUN: ... no changes made.` 和 `RESTORE_DRY_RUN_OK`，不创建 `SafetyRoot`、不写任何目标文件 | T9（无额外文件）与 T11（含 2 个额外文件）dry-run 后目标内容哈希不变、安全目录未创建 |
| 2. `EXTRA` 清单完整显示所有不在备份中的目标文件 | `Get-Manifest $targetFull` 全量扫描后与备份清单集合差计算，逐项打印 `EXTRA: <相对路径>` 及总数 `count=N`、以及 `CHANGED:`/`MISSING:` 列表 | T11/T13 日志显示 `EXTRA: NewDir/extra.txt`、`EXTRA: save_16.es3` 共 2 项；T16 显示 `EXTRA: ModData/plot_expansion_lun.dat` 共 1 项 |
| 3. 启用 `-AllowRemoveExtraTargetFiles` 前明确提示可能删除 | 只要 `extraFiles.Count > 0`，先打印 `WARNING: the N EXTRA target file(s) listed above are not present in the backup.`；若已设置 `-AllowRemoveExtraTargetFiles`，再打印 `WARNING: -AllowRemoveExtraTargetFiles is set: those EXTRA target files WILL BE DELETED from the target if -ExecuteRestore runs ... Review every EXTRA entry before executing.`；未设置时打印 NOT set 将拒绝删除说明；真正删除前再次打印 `WARNING: deleting N extra target file(s) ...` | T12（未加开关）拒绝且零改动；T13/T16 日志有全部 WARNING 与逐文件 `[REMOVE_EXTRA]` |
| 4. pre-restore 安全包在任何目标修改前创建并验证 | 先校验备份根/目标根/payload 根非重解析点、清单合法、备份 payload 哈希一致、目标/备份/SafetyRoot/仓库路径隔离、进程关闭；通过后在 `SafetyRoot\pre_restore_<时间戳>\` 复制目标当前全部文件/目录并生成清单，验证“目标前后未变 + 安全包与目标原内容一致”后才开始删改 | T13/T16 日志顺序：WARNING/计划 → `creating pre-restore safety package` → `pre-restore safety package verified` → 才出现 `[REMOVE_EXTRA]`/复制；T13 断言安全包内容等于恢复前被改目标；T14（篡改备份）在创建安全包前失败且目标不变，T8/T12/T15/T21 拒绝时无安全目录 |
| 5. 恢复中途失败有明确回滚指令 | 删除/复制或最终校验抛错时写 `[FAIL]`、`target may be partially restored`、`RESTORE_FAILED`，并打印 `RECOVERY: run Restore-SaveDirectory.ps1 -BackupDir "<该 pre-restore 安全包实际路径>" -TargetDir "<目标实际路径>" -SafetyRoot "<新的安全目录>" -ExecuteRestore -AllowRemoveExtraTargetFiles` | 回滚路径由 T16 实证：以 T13 的 pre-restore 安全包为 `-BackupDir` 成功恢复（`RESTORE_VERIFIED_IDENTICAL`）回到被改状态；T17 可再次用原始备份恢复。实机中断回滚未实际测试（残余风险见 H） |
| 6. 恢复后重新生成实际 SHA256 清单 | 恢复完成后重新 `Get-Manifest $targetFull` 实测每文件长度/哈希，写入 `SafetyRoot\restore_<时间戳>_verified_SHA256SUMS.txt`（写在目标之外避免自身成为 EXTRA 文件），日志打印路径 | T13/T16 日志出现 `post-restore SHA256 manifest written: ...\restore_..._verified_SHA256SUMS.txt`；断言安全包/目标一致 |
| 7. 只有完全一致才报 `RESTORE_VERIFIED_IDENTICAL` | 实测定量比对备份 payload 与恢复后目标：文件集合、每文件 `Length` 与 `SHA256`（`Compare-Manifests`）、目录集合（`Compare-Object` 排序列表）；任一差异打印 `DIR_DIFF`/差异并 `RESTORE_FAILED` 退出码 1。全部一致后才输出唯一成功标识 `RESTORE_VERIFIED_IDENTICAL` 并退出 0 | T14 篡改备份被拒、T19 路径穿越被拒；T13/T16/T17 返回码 0 且标识一致；未出现成功标识的拒绝场景全部非零退出 |

**根目录重解析点加固（审查意见二）**：
- 恢复脚本在 `Test-Path` 存在性检查后、读取备份/枚举目标/创建安全目录之前，对 `BackupDir` 根、`TargetDir` 根执行 `Test-IsReparsePoint`；命中时分别输出 `backup source root directory is a reparse point ...` / `restore target root directory is a reparse point ... refusing to follow, read, modify, or delete it` 并退出 1。
- 对已存在的 `SafetyRoot` 根及备份 `payload` 根同样检查（`safety root directory is a reparse point` / `backup payload root directory is a reparse point`）。
- **r3 树内部加固**：新增 `Get-SafeTree`（L99–L134）显式栈式逐层遍历，不使用 `Get-ChildItem -Recurse`；`Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 全部改用；在进入任何子目录、读取/复制任何文件前检查 `ReparsePoint`，命中立即拒绝（含子目录 Junction）；恢复目标树/备份 payload 树内出现链接时在改动目标或创建安全目录前失败。T25 验证目标树内子目录 Junction 拒绝且目标/外部内容不变、链接保留、未创建安全目录（5 断言 PASS）。
- 不调用任何 `Remove-Item`/递归删除链接，不尝试解析或跟随链接目标。
- **同样如实说明**：本机实测覆盖 `TargetDir` 根为 **Junction** 的拒绝（T21）与目标树内子目录 Junction 的拒绝（T25）；SymbolicLink 因系统权限无法创建而未实测；其他 reparse 类型未构造。

---

## F. 脚本模拟测试结果（改后全部重跑）

- 测试脚本：`scripts/m1-c-2/Test-Scripts-Simulation.ps1`（449 行、纯 ASCII；SHA256 `a41297bc3de85919997bf2583139ca0c2a77a9a7980fe1d2661060d41916cc7b`）。
- 运行环境：Windows PowerShell 5.1；子脚本以 `-NoProfile -NonInteractive -ExecutionPolicy Bypass -File` 独立进程执行并校验真实退出码/输出。
- 隔离：仅使用 `%TEMP%\PlotExpansion-M1C2-ScriptTest-<32位GUID>` 新建临时根；所有虚构存档、Junction、安全包均在其中；**真实存档目录从未被打开/列出/读取/备份/恢复**。
- 清理：`finally` 中先对测试创建的 Junction **非递归删除链接本身**（`[IO.Directory]::Delete($link, $false)`），再删除整个临时根；日志记录了每条清理动作。
- **最终结果：`SIMULATION_TEST_PASS count=73`（73 条断言 PASS、0 FAIL；退出码 0），另有 1 条 `TEST_SKIP`（SymbolicLink 创建权限不足）。**
- 与 r2（60 断言）相比新增 13 条：T24 备份源树内子目录 Junction 拒绝 8 条、T25 恢复目标树内子目录 Junction 拒绝 5 条；r2 的 T20/T21/T23 与 T1–T19 全部保留 PASS；T22 SymbolicLink 仍因无法创建而跳过并留下明确日志，不计入 PASS。
- 完整日志：`tests/reports/m1-c-2/script-simulation-log.txt`（253 行；SHA256 `88b9b257b3163291ec3ae7646b0cb2a829349b29791446d64cbebb9472b00049`）。

**新增用例结果详情**：

| 用例 | 断言数 | 验证内容 | 结果 |
|---|---:|---|---|
| T20 | 4 | 创建 Junction `junction_backup_link -> junction_backup_real`，以其作为 `-SourceDir` 备份：退出码非 0 且输出 `source root directory is a reparse point`；real 目标全部文件哈希/大小未变；Junction 链接本身仍存在且仍具 `ReparsePoint` 属性；未创建备份目录 | **PASS** |
| T21 | 4 | 创建 Junction `junction_restore_link -> junction_restore_real`，以其作为 `-TargetDir` 执行恢复：退出码非 0 且输出 `restore target root directory is a reparse point`；real 目标全部文件未变；Junction 链接本身保留；未创建安全目录 | **PASS** |
| T22 | 0（SKIP） | 尝试在临时根创建 SymbolicLink 以同样验证备份源/恢复目标拒绝：`New-Item -ItemType SymbolicLink` 失败（`Administrator privilege required for this operation`），日志 `TEST_SKIP: SymbolicLink root rejection not exercised on this machine ...`；未将其计为通过 | **未实测（SKIP）** |
| T23 | 2 | 不传 `-SafetyRoot` 调用恢复（`-ExecuteRestore -AllowRemoveExtraTargetFiles`）：PowerShell 以缺少强制参数 `SafetyRoot` 非 0 退出；目标目录内容哈希/大小未变 | **PASS** |
| T24（r3 新增） | 8 | 源目录 `subdir_junction_source` 内含合法标记文件与子目录 Junction `linked_external` 指向外部目录 `subdir_junction_external`（内含 `external_secret.txt`）；运行备份模拟：退出码非 0 且输出目录树重解析点拒绝与 `linked_external`；输出未列出外部文件名；未创建备份根/目标；外部目录（1 文件）、源目录（3 文件）内容哈希/数量均未变；Junction 链接保留且仍为 `ReparsePoint` 并能解析到外部目录；外部文件未出现在备份目标 | **PASS** |
| T25（r3 新增） | 5 | 恢复目标目录内创建同类子目录 Junction `linked_external` 指向同一外部目录；运行恢复模拟（`-ExecuteRestore -AllowRemoveExtraTargetFiles`）：退出码非 0 且输出目录树重解析点拒绝与 `linked_external`；恢复目标内容哈希/文件数未变；外部目录内容未变；Junction 链接保留且仍为 `ReparsePoint`；未创建安全目录 | **PASS** |

**原有 T1–T19 回归**：全部保持 PASS（非标准源/目标拒绝、路径在源/仓库内拒绝、缺标记拒绝、进程占用拒绝、备份成功且源不变、拒绝覆盖已有备份、dry-run 零改动、篡改备份拦截、额外文件无开关拒绝、安全包恢复+逐文件清理、安全包回滚恢复、重复恢复、仓库内备份源拒绝、清单路径穿越拒绝），并保留 `EXTRA` 计数和 `WILL BE DELETED` 警告日志。T24/T25 的清理记录显示 4 条测试 Junction 均先非递归删除再删临时根（日志 `[cleanup]` 行），目标外部目录全程未受遍历清理影响。

**兼容性限制（如实报告）**：Windows PowerShell 5.1 在本机非管理员环境无法创建 SymbolicLink，因此 **SymbolicLink 根目录及子目录拒绝未实机模拟验证**；仅验证了 Junction（源/目标根 T20/T21、源树/目标树内部子目录 T24/T25）。其他 reparse 类型未构造。脚本判定路径对所有带 `ReparsePoint` 属性的项生效，但本报告不宣称已测试未验证类型。PowerShell 5.1 行为探针仅在 `PS 5.1.26100.10248` 上实测（见 `ps51-subdir-junction-analysis.md`）；脚本已改为显式检查，不依赖该默认行为。

---

## G. 修订后的实机测试操作手册

`docs/plans/m1-c-2-test-manual.md`（63,676 字节，454 行，SHA256 `e8c2698155c1f1317fd7d2353972721f2bf19b93678172ae4914ca240e3415ea`），仍为 **33 个用例**（T-C-01～T-C-31、可选 T-C-34、收尾 T-C-35；**不含 M1-C-3 的 T-C-32/T-C-33**），每例 8 项要素完整。

本轮修订：
1. **路径去本机化**：P-04/P-08/T-C-35 示例全部改为通用占位符（`<你电脑上位于游戏存档目录之外、且在 Git 仓库之外的备份根目录>`、`<你在自己电脑上选择的安全根目录：必须在存档目标目录之外、备份目录之外、Git 仓库之外>`、`<P-04备份目录完整路径>`）；手册全文 `garsbary` 出现次数 = **0**、`C:\Users\` 出现次数 = **0**。
2. **新增 §0.8 路径填写规则**：`-BackupRoot`/`-BackupDir`/`-SafetyRoot` 由创作者按自己电脑实际目录填写；不得照抄小D机器路径；`-TargetDir` 默认动态解析 `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen`；正式执行前必须逐字核对脚本输出的 `source=`、`backupRoot=`、`backupTarget=`、`backupDir=`、`targetDir=`、`safetyRoot=` 和方向。
3. **新增 §0.9 根目录重解析点拒绝说明**：Junction/SymbolicLink/其他 ReparsePoint 根默认拒绝，不跟随/不改/不删链接。
4. **恢复流程改两步**：P-08 与 T-C-35 明确要求先运行 dry-run（需传必填 `-SafetyRoot`）确认 `RESTORE_DRY_RUN_OK` 并逐项核对 `EXTRA:`，再显式 `-ExecuteRestore`，确认仅删除测试新增文件后才加 `-AllowRemoveExtraTargetFiles`；PASS 条件加入 dry-run 证据、删除警告、pre-restore 安全包、恢复后实测清单。
5. **候选哈希统一**：P-05、T-C-01、记录模板均改为规范候选 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（107,008 字节）；并注明不得使用现场重新编译的 DLL 替代。
6. 保留 r1 的按钮精确地图/固定文案提示、内存与磁盘落盘区分、R5 测试模式门禁说明、失败安全处置与不可安全构造项说明。
7. **r3 新增 §0 第 10 条**：目录树内部任何重解析点（含子目录 Junction）立即拒绝、不跟随/不读取/不复制/不修改/不删除；说明脚本不使用 `Get-ChildItem -Recurse`、备份在创建备份目录前完成源树校验；遇到拒绝时停止排查链接来源。手册仍无本机路径（`garsbary`/`C:\Users\` 0 命中），33 用例保持。

---

## H. 风险清单与尚未解决的问题

| # | 风险 / 未决事项 | 影响 | 处置/谁决定 |
|---|---|---|---|
| H-1 | **旧哈希来源只能部分解释**：`fbb7d911...`/`a7b88441...` 旧 DLL/PDB/元数据缺失，旧构建时间早于提交且命令未固定 HEAD 元数据（事实）；具体生成条件无法逐字节验证（证据缺口）。`d0f8ec84...` 已证实依赖构建时文档 HEAD，被规范候选取代 | 旧哈希不能再作部署校验；按旧报告核对会误判不一致 | 采用唯一候选 `033b4a72...`；所有文档已切换，旧哈希仅在调查记录中保留并标明作废；无需改已验收代码 |
| H-2 | **DLL 内嵌本机 PDB 绝对路径**：构建路径不同会改变哈希（归档重建 `d5086002...` 已实证） | 现场重新编译的 DLL 哈希不会等于候选包，若误用无法核对 | 必须部署 Git 中保存的 `deploy/m1-c-2/PlotExpansion.dll`；手册 P-05 与 PACKAGE-INFO 已写明不得现场重编译替代；由创作者/审查确认该包为唯一种子 |
| H-3 | **SymbolicLink 与其他 reparse 类型未实际测试**：本机非管理员环境无法创建 SymbolicLink；Junction 已实测源/目标根（T20/T21）及源树/目标树内部子目录（T24/T25）；备份根/SafetyRoot/payload 根（作为根）的符号链接未单独模拟；PS 5.1 递归枚举探针仅覆盖本机 `5.1.26100.10248` | 未实测类型可能存在 OS/PowerShell 5.1 行为差异（实现已改为显式栈式检查并依据 `FileAttributes.ReparsePoint`，不再依赖 `-Recurse` 默认行为） | 已在 D/E/F 明确未覆盖范围；正式执行使用普通目录（由操作者/创作者确认非链接）；如要提升覆盖，可在有权限环境补测后另行提交（不改已验收 C#） |
| H-4 | **脚本仍未在真实存档目录实战**：仅 `%TEMP%` 虚构数据模拟；真实存档文件占用、权限、体积、Steam 同步/自动保存干扰未验证 | 首次真实备份可能因锁文件/权限失败（脚本会正确报错，不会假成功）；耗时未知 | 正式授权后按手册先备份并核对 `BACKUP_SUCCESS`；D-C-4 由创作者关闭自动保存并暂停云同步；不得本轮提前执行 |
| H-5 | **恢复非原子与 EXTRA 删除风险**：按文件复制，进程被强杀/断电可致部分恢复；`-AllowRemoveExtraTargetFiles` 会删除目标中所有不在备份内的文件（包含任何备份后新增文件） | 若误删非测试文件，虽有 pre-restore 安全包可回滚但增加恢复复杂度 | 手册要求先 dry-run 逐项核对 `EXTRA:`，确认全部为测试新增文件后才在第二步加开关；恢复失败禁止启动游戏，按安全包回滚；需创作者理解并接受流程 |
| H-6 | **早期失败的落盘日志限制**：在尚未确定日志文件路径前的参数/路径/重解析点拒绝（如 T20/T21/T23）只输出带时间戳到控制台的日志，不会在未创建安全目录前强写文件 | 若未重定向控制台输出，早期失败仅存在终端滚动记录 | 手册要求保存完整控制台输出；正式执行建议 `Tee-Object` 或终端记录（残余小风险） |
| H-7 | **已验收代码固定提示文案**：`DebugPanel.PrintModInfo` 仍含编码时点“M1-C 尚未验收”等硬编码文字、按钮内部日志短名与界面长名略不同 | 实机日志出现旧文字可能造成困惑 | 已验收代码本轮未改；手册 §0.1 明确不误判 FAIL；是否另行清理由创作者决定 |
| H-8 | **`mod-scan` 未执行、全部实机用例未执行**：准备阶段禁止启动游戏/部署/接触存档 | 实机加载、持久化、落盘边界、坏档与门禁交互仍无实机证据 | 保持“未验证”；须待准备包审查与另行执行授权后按手册 P-01～P-09 执行 |
| H-9 | **离线可构造性边界**：`Has/Get` 抛异常/成功读 null 的 `BadLocked`、内存序列化失败仅离线覆盖（S-86–S-89） | 不能写成实机通过 | 手册与报告保持区分；实机只记录可构造场景 |
| H-10 | **授权边界**：M1-C-1 已正式验收≠M1-C 整体验收≠实机通过；准备包 r2 完成≠M1-C-2 执行授权 | 误操作会改变游戏/真实存档 | 本轮仅修订准备包并停止；M1-C-2 未授权；自动保存未批准；M1-C-3 未执行；M2 禁止开发 |

---

## I. 变更文件列表、关键差异与提交

**本次 r3 修订提交**（在 r2 提交 `b703668932bbb434801424be878220d66ad97278` 与提交后复核 `03be8a0a1fe309f7954deb73e32b06cd08d3cedb` 之后；纯准备脚本/测试/文档，未触碰 `src/` 代码）：完整 SHA 以本次提交后的 Git 历史与交付汇报为准（父提交 `03be8a0a1fe309f7954deb73e32b06cd08d3cedb`）。已验收 M1-C-1 代码基线仍 `4774775724aff32208444e90741e0cc4b456c8b6`（提交链接：https://github.com/garsbary/Plot-Expansion/commit/4774775724aff32208444e90741e0cc4b456c8b6 ）。

| 变更类型 | 文件 | 关键差异摘要 |
|---|---|---|
| 修改脚本（r2） | `scripts/m1-c-2/Backup-SaveDirectory.ps1` | 增加 `Test-IsReparsePoint`；读取源前检查 `SourceDir` 根为 reparse 即拒绝，已有 `BackupRoot` 根为 reparse 即拒绝；**r3 追加**：`Get-SafeTree` 显式栈式遍历并前置 `ReparsePoint` 拒绝，三个树函数改用，源树遍历提前到创建备份目录前；现 379 行、SHA256 `84fc16da...` |
| 修改脚本（r2） | `scripts/m1-c-2/Restore-SaveDirectory.ps1` | `SafetyRoot` 改为 **Mandatory 必填**；增加根重解析点拒绝；`EXTRA` 总数+WARNING+`WILL BE DELETED` 提示+删除前再警告；**r3 追加**：`Get-SafeTree` 显式栈式遍历（前置 `ReparsePoint` 拒绝，三个树函数改用，整树校验先于创建目标）；现 542 行、SHA256 `8ad32fe8...` |
| 修改测试（r2+r3） | `scripts/m1-c-2/Test-Scripts-Simulation.ps1` | r2 新增 Junction 创建/非递归清理、`-NonInteractive`、T20/T21/T22(SKIP)/T23；**r3 追加 T24（源树子目录 Junction 拒绝，8 断言）、T25（恢复目标树子目录 Junction 拒绝，5 断言）**；总断言 50→60→**73**（449 行，SHA256 `a41297bc...`） |
| 更新部署包 | `deploy/m1-c-2/PlotExpansion.dll` | 按规范固定元数据重建：`033b4a72...`（原 `d0f8ec84...` 因依赖文档 HEAD 作废） |
| 更新部署包 | `deploy/m1-c-2/build-mod.txt`、`PACKAGE-INFO.md`、`MOD-SCAN.md`、`FILES.txt`、`SHA256SUMS.txt` | 构建日志更新为规范构建输出；包说明记录替换原因与新哈希；静态预检哈希更新；清单重算并验证 `sha256sum -c` 全 OK |
| 更新手册 | `docs/plans/m1-c-2-test-manual.md` | r2 去本机路径、§0.8/§0.9、占位符两步恢复+EXTRA 警告、候选哈希 `033b4a72...`；**r3 新增 §0 第 10 条目录树内部重解析点拒绝说明**；现 454 行、SHA256 `e8c26981...` |
| 新增探针/证据 | `scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1`、`tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`、`tests/reports/m1-c-2/ps51-subdir-junction-analysis.md` | r3 新增：PS 5.1 子目录 Junction 递归枚举行为实测脚本与原始输出（PSVersion 5.1.26100.10248；-Directory 仅返回 Junction、-File 仅返回源文件、均未进入外部目标）、核查分析报告（结论/依据/边界/加固 diff/T24-T25 结果）；探针仅在 `%TEMP%` 独立目录运行并清理 |
| 更新报告 | `tests/reports/m1-c-2/preparation-report.md` | r2 重写记录调查结论/唯一候选/根重解析点/60 断言/去本机化/恢复复核；**r3 增补 §0.1 子目录 Junction 核查、Get-SafeTree 加固、73 PASS 与探针证据** |
| 新增调查记录 | `tests/reports/m1-c-2/dll-hash-investigation.md` | 旧哈希时间线/产物查找/元数据/重建实验/事实与推测/证据缺口/唯一候选理由（SHA256 `15ddcfac...`） |
| 更新记录 | `tests/reports/m1-c-2/baseline-check.txt`、`tests/reports/m1-c-2/build-mod.txt`、`tests/reports/m1-c-2/script-simulation-log.txt` | 基线记录更新为 r3（73 PASS/子目录 Junction 已测）；构建日志保持规范构建；模拟日志更新为 73 PASS / 0 FAIL / 1 SKIP + T24/T25 与清理记录（253 行，日志 SHA256 `88b9b257...`） |
| 更新文档 | `docs/plans/m1-c-implementation-plan.md`（**rev8**）、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`CHANGELOG.md`、`tests/test-log.md`、`tests/reports/m1-c/report.md`（历史注记） | r2 记录候选哈希改定/根重解析点/60 断言/旧哈希调查；**r3 同步子目录 Junction 显式遍历加固、探针证据、73 PASS/0 FAIL/1 SKIP、方案 rev8 与报告 r3**；M1-C-1 已验收事实不变，M1-C-2 仍未获授权；实机项仍“未验证” |

关键 diff（脚本核心；完整 diff 以 Git 提交为准）：

```diff
# Backup-SaveDirectory.ps1（核心新增）
+function Test-IsReparsePoint {
+  param([string]$Path)
+  $attrs = [System.IO.File]::GetAttributes($Path)
+  return (($attrs -band [System.IO.FileAttributes]::ReparsePoint) -ne 0)
+}
+  if ($sourceIsReparse) {
+    Fail ('source root directory is a reparse point (Junction/SymbolicLink or other reparse type); refusing to follow, read, modify, or delete it: ' + $sourceFull)
+  }
+# 已有 BackupRoot 根命中 ReparsePoint 同样 Fail 拒绝

# Restore-SaveDirectory.ps1（核心新增）
-  [string]$SafetyRoot = (Join-Path $env:USERPROFILE 'WorkBuddy\m1-c-2-pre-restore'),
+  [Parameter(Mandatory = $true)][string]$SafetyRoot,
+  # BackupDir / TargetDir / 已存在 SafetyRoot / payload 根各自检查 Test-IsReparsePoint，命中即 Fail
+  Write-Log ('WARNING: the ' + $extraFiles.Count + ' EXTRA target file(s) listed above are not present in the backup.')
+  if ($AllowRemoveExtraTargetFiles) {
+    Write-Log 'WARNING: -AllowRemoveExtraTargetFiles is set: those EXTRA target files WILL BE DELETED ...'
+  }
+  Write-Log ('WARNING: deleting ' + $extraFiles.Count + ' extra target file(s) ... pre-restore safety package: ' + $safetyDir)
```

**r3 追加关键 diff（两脚本核心）**：

```diff
+function Get-SafeTree {
+  param([string]$Root)
+  $rootFull = Get-NormPath $Root
+  ... # 根自身 ReparsePoint 也拒绝
+  $stack = New-Object System.Collections.Stack
+  $stack.Push($rootFull)
+  while ($stack.Count -gt 0) {
+    $current = [string]$stack.Pop()
+    $entries = @(Get-ChildItem -LiteralPath $current -Force)   # 非递归
+    foreach ($entry in $entries) {
+      $attrs = $entry.Attributes
+      if (($attrs -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
+        throw ('reparse point (Junction/SymbolicLink or other reparse type) encountered in directory tree; refusing to follow, read, copy, modify, or delete it: ' + $entry.FullName)
+      }
+      if (($attrs -band [System.IO.FileAttributes]::Directory) -ne 0) {
+        [void]$dirList.Add($entry.FullName); $stack.Push($entry.FullName)
+      } else { [void]$fileList.Add($entry) }
+    }
+  }
+  return [pscustomobject]@{ Root = $rootFull; Directories = @($dirList | Sort-Object); Files = @($fileList | Sort-Object FullName) }
+}
# Get-Manifest / Get-DirectoryList / Copy-TreeNoDelete 全部改用 Get-SafeTree
# Backup: 先 Get-Manifest + Get-DirectoryList 校验源树，再 CreateDirectory(backupRoot/targetDir)
```

---

## J. 明确的结论

### J.1 已完成的准备工作（准备/审查层面）
1. **DLL 哈希调查与唯一候选确定**：查清历史报告两个旧哈希及 r1 候选差异的来源线索与证据边界；改定唯一规范候选 `033b4a72...`，关闭 SourceLink 并固定验收提交号，无文档 HEAD 泄漏，同路径重复构建一致，元数据/源码来源核验完成，部署包清单重新生成且 `sha256sum -c` 全部通过。
2. **重解析点加固（根 + 树内部）**：备份源根、恢复目标根等默认拒绝 Junction/SymbolicLink/其他 reparse；Junction 根拒绝已由 T20/T21 实证；**r3 进一步**将树遍历改为显式 `Get-SafeTree` 并前置拒绝树内部任何重解析点（含子目录 Junction），T24/T25 实证拒绝、外部目标未读取/复制且源/目标/链接均不变；SymbolicLink 因系统权限未实测并如实声明。
3. **恢复流程复核与加固**：dry-run 零修改、EXTRA 完整列表+明确 `WILL BE DELETED` 警告、pre-restore 安全包先行、失败回滚指令、恢复后实测 SHA256 清单+全一致才报成功，7 点逐项确认；`SafetyRoot` 必填。
4. **手册去本机路径**：全部示例改通用占位符、删除具体机器路径、加填写与核对提醒；33 个用例 8 要素保持完整。
5. **模拟测试重跑**：最终脚本在 `%TEMP%` 独立目录 **73 PASS / 0 FAIL / 1 SKIP**（r2 60 + r3 T24 8 + T25 5）；临时根及 4 条测试 Junction 先非递归删链再删根并记录清理；真实存档全程未接触。
6. **文档同步**：准备报告 r3（保留 r2 内容并追加 §0.1）、调查记录、PS 5.1 探针输出与分析报告、方案 rev8、两份交接文档、`CHANGELOG.md`、`test-log.md`、`baseline-check.txt` 与旧报告注记全部更新并保持一致；M1-C-1 正式验收事实未改写，M1-C-2 未写成已授权/已实机。

### J.2 尚未完成/未验证
- `mod-scan` 仍未运行；未部署 DLL、未启动游戏、未访问/备份/恢复真实存档、未修改自动保存/Steam 云同步设置、未执行任何 T-C 实机用例或 M1-C-3 探查。
- 真实存档首次备份/恢复实战、D-C-4 设置、实际游戏加载与持久化均未验证。
- SymbolicLink/其他 ReparsePoint 类型拒绝未实测（仅 Junction 实测：源/目标根 T20/T21、源/目标树子目录 T24/T25 + `ReparsePoint` 属性通用检查）；PS 5.1 递归行为探针仅本机 `5.1.26100.10248` 实测（脚本已不依赖该行为）；真实恢复中途故障回滚仅离线路径验证（T16 安全包恢复），未制造真实中断。
- 离线 C# 测试本轮未重跑（未改 C# 源码，M1-C-1 历史 1161 PASS / 0 FAIL 未实机）。

### J.3 需创作者决定/确认的事项
1. **确认唯一候选部署哈希**：`033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（仅允许部署 `deploy/m1-c-2/` 中的该二进制，不采用旧 `fbb7d911`/`a7b88441`/`d0f8ec84`，不现场重编译替代）。
2. **确认脚本与恢复策略**：`SafetyRoot` 必填、`-AllowRemoveExtraTargetFiles` 仅基于 dry-run 的 `EXTRA` 核对后显式使用、接受非原子恢复时用 pre-restore 安全包回滚的流程；并确认接受“SymbolicLink 等未实测类型依赖 OS 属性位拒绝”的残余风险。
3. **确认已验收代码固定旧文案暂不清理**（是否留待以后另行处理）。
4. **是否正式授权 M1-C-2 执行**（含 D-C-4 关闭自动保存/暂停 Steam 云同步、D-C-5 创作者亲自操作）：**尚未授权，本轮不自行进入 M1-C-2。**

### J.4 是否建议进入 M1-C-2 正式执行
**建议先由 ChatGPT 重新审查本 r3 修订包（r2 已通过主要审查事项 + r3 子目录 Junction 递归枚举实测与 `Get-SafeTree` 显式拒绝、T24/T25、73 PASS/0 FAIL/1 SKIP）；审查通过后再由创作者决定是否正式授权 M1-C-2 执行。** 在此之前，**不建议也不允许开始 M1-C-2 执行**；本轮完成后立即停止，等待最终审查。自动保存仍未批准，M1-C-3 未执行，M2 及后续禁止提前开发。
