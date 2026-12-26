# M1-C-2 候选 DLL 哈希差异调查与唯一候选确定（2026-12-26 审查修订）

> 性质：准备阶段调查记录，不是 M1-C-2 执行授权。本轮未修改任何已验收 `.cs` 代码，未部署 DLL，未启动游戏，未访问/备份/恢复真实存档。
> 结论先行：**唯一候选部署版本改定为 `deploy/m1-c-2/PlotExpansion.dll`，107,008 字节，SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`。** 旧记录 `fbb7d911...`（初版报告）、`a7b88441...`（R5 报告）与上一版候选 `d0f8ec84...` 均不再作为部署校验值，仅作为历史调查证据保留。

## 1. 调查对象

- 上一版候选 DLL：`d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268`（已提交于 `c46159c` 的 `deploy/m1-c-2/PlotExpansion.dll`）。
- M1-C-1 报告记录的旧哈希：
  - 初版报告（commit `5e102d0` 中 `tests/reports/m1-c/report.md` 第 73 行）：`fbb7d911628d2520ba44eca5164e2b4979ccad4d5650efc1f73cab24037c9079`（107,008 字节，未部署）。
  - R5 修订报告（commit `4774775` 中同文件第 68 行）：`a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3`（107,008 字节，未部署）。
- 已验收源码代码基线：`4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，M1-C-1 已通过 ChatGPT 代码审查与创作者 2026-12-26 正式验收；尚未实机）。

## 2. 已核实的事实（证据）

### 2.1 旧构建记录、命令与时间线

| 项目 | 已核实内容 | 证据 |
|---|---|---|
| 初版构建日志 | 时间 `2026-12-26 13:02:35 +0800`，316 字节，输出 `PlotExpansion.dll`，0 警告 0 错误，未安装 | `/tmp/m1c-build-mod.txt`（stat 时间与内容）；对应初版报告命令 `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj`（**未指定 `SourceRevisionId`，未禁用 SourceLink**） |
| 初版代码提交时间 | `5e102d0` 提交于 `2026-12-26 13:04:14 +0800`，**晚于初版构建约 1 分 39 秒** | `git show -s --format='%H %ci' 5e102d0` |
| R5 修订构建日志 | 时间 `2026-12-26 13:30:13 +0800`，316 字节，0 警告 0 错误，未安装 | `/tmp/m1c-r5-build-mod.txt` |
| R5 代码提交时间 | `4774775` 提交于 `2026-12-26 13:32:29 +0800`，**晚于 R5 构建约 2 分 16 秒** | `git show -s --format='%H %ci' 4774775` |
| R5 构建时的 git HEAD | 在 R5 构建时点（13:30），最近提交为 `712dac4`（13:09:49），直到 13:32:29 才提交 `4774775`；即构建发生在 R5 修改仍在工作区未提交的状态 | `git log --format='%H %ci %s'` |
| R5 报告命令 | `dotnet build -c Release -p:SkipModInstall=true -v:m src/PlotExpansion/PlotExpansion.csproj`，**无 `SourceRevisionId` 固定、无 `EnableSourceLink=false`**，却记录了哈希 `a7b88441...` | `git show 4774775:tests/reports/m1-c/report.md` 第 68 行 |
| 初版报告哈希 | 同一文件在 `5e102d0` 记录的是**另一个哈希 `fbb7d911...`**；在 R5 修订报告中被替换为 `a7b88441...` | 分别 `git show 5e102d0:tests/reports/m1-c/report.md` 与 `git show 4774775:...` |

### 2.2 旧产物与历史文件是否存在

- 对工作区 `C:/Users/garsbary/WorkBuddy/2026-12-25-20-18-12` 与 `%TEMP%` 递归清点所有名为 `PlotExpansion.dll` 的文件，仅找到 3 个：上一版候选 `d0f8ec84...`、构建目录当前 DLL、`obj` 中间 DLL（后两者现已被规范重建覆盖为 `033b4a72...`）；**没有任何文件哈希等于 `a7b88441...` 或 `fbb7d911...`**（搜索范围仅上述两处，不含真实存档/未全盘搜索）。
- 已部署游戏目录 `Mods\PlotExpansion\PlotExpansion.dll` 为 M0 版（7,680 字节，SHA256 `81e6524e...`，`InformationalVersion=1.0.0+9338c7a7ec0da3646d87f3dfe3e0578c973323a9`），本轮未改动。
- `/tmp` 保留的两次 M1-C-1 构建日志只有编译摘要（不打印产物哈希、`SourceRevisionId` 或源文件状态）；初版/旧版 `PlotExpansion.dll`、对应 `PlotExpansion.pdb`、`obj/.../PlotExpansion.AssemblyInfo.cs`、`sourcelink.json` 已被后续构建覆盖，未在仓库或临时目录找到可验证副本。
- 结论：**旧哈希对应的 DLL 实体与当时完整元数据已不可恢复/核验**，不能通过直接读取旧产物来证明 `fbb7d911...`/`a7b88441...` 的逐字节生成条件。

### 2.3 当前规范候选的元数据（直接读取 `deploy/m1-c-2/PlotExpansion.dll`）

| 属性 | 值 | 读取方式 |
|---|---|---|
| 大小 | 107,008 字节 | 文件长度 |
| SHA256 | `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6` | `sha256sum` |
| AssemblyVersion | `1.0.0.0` | `[System.Reflection.AssemblyName]::GetAssemblyName(...).Version` |
| FileVersion | `1.0.0.0` | `FileVersionInfo.FileVersion` |
| ProductVersion / InformationalVersion | `1.0.0+4774775724aff32208444e90741e0cc4b456c8b6` | `FileVersionInfo.ProductVersion`；`obj/.../PlotExpansion.AssemblyInfo.cs` 的 `AssemblyInformationalVersionAttribute` |
| 构建时 SourceLink | **未启用**（`obj/.../PlotExpansion.sourcelink.json` 不存在；DLL/PDB 字符串中 `sourcelink`、`githubusercontent`、构建时任一文档提交 `3eddbe7`/`c46159c` 均 0 命中） | 文件检索 |
| PDB 内嵌路径 | `C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\Plot-Expansion\src\PlotExpansion\obj\Release\netstandard2.1\PlotExpansion.pdb`（本机构建路径；该路径是 DLL 哈希的一部分，导致不同目录重建哈希不同） | 二进制字符串提取 |

### 2.4 固定 `SourceRevisionId` 的产物是否确实来自已验收代码

- **工作区已验收源码零差异**：`git diff 4774775724aff32208444e90741e0cc4b456c8b6 -- src tests/PlotExpansion.Tests` 输出为空；`manifest.xml` 与验收提交逐字节一致（SHA256 `43eb9c42...`）。
- **纯净归档可编译**：将 `git archive 4774775724aff32208444e90741e0cc4b456c8b6 src` 解压到独立临时目录（不触碰仓库工作树），用同样构建属性成功编译（退出码 0、0 错误）。
- 归档目录产物哈希为 `d5086002f7a6cd344729b6b6f84f739f1546da6ff2804666c6bf2044beddc3bd`，与规范候选 `033b4a72...` 不同；**唯一已定位差异**是 DLL 内嵌 PDB 绝对路径变为临时解压目录 `C:\Users\garsbary\AppData\Local\Temp\m1c-verify-4774775\src\PlotExpansion\obj\Release\netstandard2.1\PlotExpansion.pdb`（通过提取二进制字符串确认；InfoVersion 同为 `1.0.0+4774775...`）。这属于“同源码、不同绝对构建路径”的确定性路径差异，不是源码差异；本机无法在保持验收工作区不变的前提下用“不同源码目录 + 同一 PDB 绝对路径”复现逐字节一致。
- 因此：可以核实**规范候选是在与已验收提交源码逐文件一致的工作树上、用固定验收提交号的属性编译得到**；同一工作区两次 `-t:Rebuild` 产物哈希完全一致（`033b4a72...` 两次），且 `-p:EnableSourceLink=false` 产物中无任何文档 HEAD 标识。

### 2.5 对照重建实验（全部在本机同仓库路径、只改 MSBuild 参数；未改源码）

| 实验 | 构建时 HEAD / SourceLink | 关键参数 | InfoVersion | 产物 SHA256 | 结论 |
|---|---|---|---|---|---|
| 17:14 上一版候选 | HEAD=`3eddbe7`；SourceLink 开启（PDB 写 `3eddbe7`） | `-p:SourceRevisionId=4774775...` | `1.0.0+4774775...` | `d0f8ec84...`（两次一致） | 上一版候选把文档提交 `3eddbe7` 的 SourceLink 写进 PDB，**依赖 HEAD** |
| 本轮复现上一版命令 | HEAD=`c46159c`；SourceLink 开启（PDB 写 `c46159c`） | `-p:SourceRevisionId=4774775...` | `1.0.0+4774775...` | `3fd10ad8...` | 同一命令同源码，仅 HEAD 变了就产生不同哈希；生成的 `sourcelink.json` 指向 `c46159c` |
| 尝试固定 RepositoryCommit | HEAD=`c46159c`；SourceLink 仍写 `c46159c` | 加 `-p:RepositoryCommit=4774775...` 或 `3eddbe7...` | `1.0.0+4774775...` | 仍 `3fd10ad8...` | 命令行 `RepositoryCommit` 未能覆盖 SourceLink 目标从 git 读取的提交 |
| 当前 HEAD 不固定 | HEAD=`c46159c`；SourceLink 开启 | 无 `SourceRevisionId` | `1.0.0+c46159c...` | `21ebe32b...` | 默认构建把当前 HEAD 同时嵌入 InfoVersion 与 SourceLink |
| 关 SourceLink 但不固定 RevisionId | HEAD=`c46159c`；无 SourceLink | `-p:EnableSourceLink=false` | `1.0.0+c46159c...` | `36ff60bc...` | SourceLink 是独立哈希变量 |
| **规范候选** | HEAD=`c46159c`；**无 SourceLink** | `-p:EnableSourceLink=false -p:SourceRevisionId=4774775...` | `1.0.0+4774775...` | **`033b4a72...`**（连续两次一致） | 元数据固定、无文档 HEAD 泄漏，确定为唯一候选 |
| 不同 SourceRevisionId（SourceLink 均固定 `c46159c`，不关 SourceLink） | HEAD=`c46159c` | `SourceRevisionId`=`0687572`/`5e102d0`/`712dac4`/`3ea165a`/`3eddbe7`/`c46159c` | 对应各提交 | 分别 `14a096a1...`/`5e0c7a82...`/`17e1aeb9...`/`e0ce9e7f...`/`8f2594f4...`/`21ebe32b...` | InfoVersion 与 SourceLink 是两组独立变量；再次说明旧哈希不可由单变量对照直接归因 |

补充：直接使用 `-o <临时输出目录>` 构建时，产物 DLL 内嵌 PDB 路径变为该临时目录，哈希也随路径变化（`-o` 对照实验不可用于比较部署哈希）。

### 2.6 SDK 嵌入 HEAD 的事实证据（不是推测）

- 已部署 M0 DLL 的 `InformationalVersion=1.0.0+9338c7a7ec0da3646d87f3dfe3e0578c973323a9`，表明该工程自 M0 起就由 SDK 自动嵌入构建时 git 提交。
- 当前开启 SourceLink 时 `obj/Release/netstandard2.1/PlotExpansion.sourcelink.json` 明确包含 `https://raw.githubusercontent.com/garsbary/PlotExpansion/<构建时HEAD>/*`；关闭后该文件不再生成，且产物中 `sourcelink`/文档 HEAD 字符串 0 命中。
- 上一版 `d0f8ec84...` 与当前同命令 `3fd10ad8...` 的对照（2.5 表）直接证明 SourceLink/HEAD 是实际影响哈希的变量。

## 3. 对旧哈希不一致的解释（严格区分事实与推测）

### 3.1 已证实的事实

1. 初版与 R5 两次 M1-C-1 构建记录的命令**都没有固定 `SourceRevisionId`、也没有禁用 SourceLink**，且两次构建日志时间都**早于对应代码提交时间**（13:02:35 < 13:04:14；13:30:13 < 13:32:29）。
2. 因此这两次构建时产出的是“当时 git HEAD + 未提交工作树源码”的组合，而不是“明确指向验收提交 `4774775` 的确定性构建”；初版报告与 R5 报告先后记录了 `fbb7d911...` 与 `a7b88441...` 两个不同哈希，也与重新构建后哈希发生变化的事实一致。
3. 本工程默认构建会自动嵌入构建时 HEAD（InfoVersion 与 SourceLink 双通道），且我们已经实际验证：同一源码 + 固定 `SourceRevisionId`，仅改变 HEAD（`3eddbe7`→`c46159c`）就会使产物从 `d0f8ec84...` 变为 `3fd10ad8...`。
4. 旧 DLL/PDB/`AssemblyInfo.cs`/`sourcelink.json` 未留存，`fbb7d911...`、`a7b88441...` 无法在本轮恢复或逐字节核验；仅从仓库文本与 `/tmp` 摘要日志无法还原当时的完整 MSBuild 环境与工作树字节。

### 3.2 合理推测（未经逐字节复现，不等于已证实）

- 推测旧 `a7b88441...` 与 `fbb7d911...` 分别来自 13:30 与 13:02 当时**未提交/未固定元数据**的构建（InfoVersion/SourceLink 指向当时 HEAD `712dac4` / `0687572`，或其中部分变量），且工作区内容与随后提交可能存在细微差异（未保存证据，无法断言完全等同）。这些推测解释了“为何每次构建哈希不同”，但不能作为旧哈希的已验证来源；**不要在任何报告或部署核对中把旧哈希当作可复现校验值**。
- 不能确认旧哈希是否还受当时 `obj` 状态、源文件时间戳、命令行未记录属性等影响；证据缺口明确保留。

## 4. 唯一候选部署版本与理由

**唯一候选：`033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（`deploy/m1-c-2/PlotExpansion.dll`，107,008 字节）。**

理由：
1. **源码来源明确**：`git diff 4774775 -- src tests/PlotExpansion.Tests` 为空；`manifest.xml` 与验收提交逐字节相同；构建属性把 `InformationalVersion` 固定为验收提交完整 SHA `4774775724aff32208444e90741e0cc4b456c8b6`。
2. **去掉全部文档 HEAD 变量**：`-p:EnableSourceLink=false`，产物无 SourceLink 文件/字符串，也不含构建时文档提交 `c46159c`；元数据仅含固定的验收提交号。相比 `d0f8ec84...`（暗含 `3eddbe7` SourceLink），它不随文档提交或准备提交前进而改变，是“唯一、可重复”的候选。
3. **可重复**：同一工作区连续两次 `-t:Rebuild` 得到完全相同的 `033b4a72...`；构建 0 警告 0 错误；DLL 大小 107,008 字节、`AssemblyVersion/FileVersion=1.0.0.0`。
4. **不再追求旧哈希**：不为复现旧哈希修改已验收代码、csproj 或 manifest；旧 `fbb7d911...`/`a7b88441...`/`d0f8ec84...` 全部退出部署校验口径，旧记录保留在 Git 历史与调查报告中。
5. **部署校验唯一值**：后续如创作者正式授权 M1-C-2 执行，部署后必须核对 DLL SHA256 = `033b4a72...`、manifest SHA256 = `43eb9c42...`；出现任何其他值即视为部署不符合本准备包，停止并排查，绝不按“差不多”放行。

## 5. 残余风险

- 本机调试 PDB 绝对路径仍是 DLL 哈希的一部分：在其他目录重新构建即使源码/参数相同也可能得到不同哈希。**因此本包只认可 `deploy/m1-c-2/` 中这个已记录哈希的二进制文件作为部署候选，不认可现场重新编译替代品**（现场重新编译属未审查产物）。制品经 Git 提交保存，可用 `git show <本次修订提交>:deploy/m1-c-2/PlotExpansion.dll | sha256sum` 与 `SHA256SUMS.txt` 复核。
- 推论“旧哈希来自未固定构建时元数据/未提交状态”是对现象的最合理说明，但旧产物字节不可验证，本报告已明确列为证据缺口，不编造更具体原因。
- 未运行 `mod-scan`、未部署、未启动游戏、未接触真实存档；本轮结论仅覆盖构建/准备材料，不构成实机验证或执行授权。
