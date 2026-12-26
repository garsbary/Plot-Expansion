# M1-C-2「部署与真实游戏测试」实机测试准备报告（准备包 · 非执行授权）

> 编制日期：2026-12-26
> 编制人：小D（助手）
> 本报告性质：**仅为 M1-C-2 准备阶段交付物**。M1-C-2 **尚未获得创作者正式执行授权**；本报告不构成部署、启动游戏、真实存档备份/恢复、修改自动保存或 Steam 云同步设置、或执行任何实机测试的许可。
> 本轮实际发生：只读核对 Git 基线与游戏 `Mods` 目录哈希、以 `-p:SkipModInstall=true` 在本地构建候选 Release DLL 并生成部署包目录、编写备份/恢复脚本并在 `%TEMP%` 独立临时目录做模拟测试、编写测试手册与更新文档。**未部署 DLL 到游戏目录、未启动游戏、未访问/列出/打开/备份/恢复/修改真实存档目录、未修改游戏设置、未执行 `mod-scan` 或任何实机用例、未执行 M1-C-3 夜切探查、未修改任何已验收 C# 代码。**

---

## A. 当前代码与文档基线核对结果

### A.1 基线结论汇总

| 核对项 | 核对结果 | 证据与说明 |
|---|---|---|
| 分支与 HEAD（准备前） | `main` @ `3eddbe7d346ba1cf16295d5d48159eb3470980f5`（`3eddbe7`） | `git rev-parse HEAD`、`git branch --show-current`；本次准备包提交在其之上（完整 SHA 见 Git 历史与本报告 I 节说明/交付汇报） |
| M1-C-1 代码验收基线 | `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）仍为验收代码基线 | `4774775` 已通过 ChatGPT 代码审查与创作者正式验收（2026-12-26） |
| 验收基线之后是否有代码变更 | **无** | `git diff 4774775724aff32208444e90741e0cc4b456c8b6..HEAD -- src tests` 输出为空；`4774775` 之后仅 `3ea165a`（rev4/R5 文档同步）与 `3eddbe7`（rev5 文档同步）两个纯文档提交 |
| 准备前工作区 | 仅 3 份根目录未跟踪中文文档工作副本；无已跟踪文件改动 | `git status --porcelain`：3 个 untracked 文件（按约定不入库、不提交） |
| 本次准备包是否修改已验收代码 | **未修改** | `src/` 下所有 `.cs`、测试 `.cs`、`.csproj`、`manifest.xml` 零改动；新增内容仅在 `deploy/`、`scripts/`、`docs/`、`tests/reports/m1-c-2/`，仅文档改动另含方案 rev6、两份交接文档、`CHANGELOG.md`、`tests/test-log.md` 与旧报告顶部注释 |
| 当前游戏内已部署 DLL | 仍为 **M0 版**，未动 | `<GameDir>\Mods\PlotExpansion\PlotExpansion.dll` 7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`；`manifest.xml` SHA256 `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b`（只读查看，未覆盖） |
| MOD 版本号 | **`0.1.0`**，未改（符合 D-C-8） | `src/PlotExpansion/manifest.xml` 与 `deploy/m1-c-2/manifest.xml` 均为 `<ModVersion>0.1.0</ModVersion>`、`<ID>plot_expansion</ID>`、`<ModVersion>` 同版本、`<Author>garsbary</Author>`、`<GameVersions>` 含 `1.0.1`、`<Assemblies>` 仅 `PlotExpansion.dll`、`<Prerequisites />` 与 `<Capabilities />` 为空 |
| manifest 完整性与 SHA256 | XML 解析通过；637 字节；SHA256 `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b` | 与仓库 `src/PlotExpansion/manifest.xml` 逐字节一致 |
| 依赖文件 | **无需随包附带任何额外 DLL** | `.csproj` 对 `Assembly-CSharp`、`UnityEngine`、`UnityEngine.CoreModule`、`Newtonsoft.Json` 均设 `Private=false`；Release 输出目录仅 `PlotExpansion.dll` 为部署所需（`.pdb`/`.deps.json` 不部署）；源码未使用 `Harmony`/`Reflection.Emit`/`DynamicMethod` 等动态生成 |
| Release 构建与验收源码一致性 | 源码一致；产物哈希与构建时的 `SourceRevisionId` 参数有关，详见 A.2 | 本包以 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 固定验收提交重建，多次重建哈希完全一致 |
| 文档一致性 | 已在本次提交统一为：M1-C-1 已审查+已正式验收、未实机；M1-C-2 准备完成但未授权 | 更新了 `docs/plans/m1-c-implementation-plan.md`（rev6）、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`CHANGELOG.md`、`tests/test-log.md`；旧 `tests/reports/m1-c/report.md` 顶部加了历史报告说明。注意：`DebugPanel.cs` 内“打印模组信息”按钮有一条硬编码日志文字仍写“M1-C 尚未验收”，因**禁止修改已验收代码**而保留原样，已列入手册提示与 H 节风险 |

### A.2 Release 构建与验收代码一致性的关键发现（重要，请 ChatGPT 审查）

1. **源码树完全一致**：候选 DLL 编译自与 `4774775724aff32208444e90741e0cc4b456c8b6` 逐文件相同的 `src/`（`git diff 4774775 -- src` 为空）。
2. **SDK 默认把构建时 `git HEAD` 嵌入 DLL 版本元数据**：工程未设置 `IncludeSourceRevisionInInformationalVersion=false`，因此在文档提交 `3eddbe7`（HEAD）上直接构建时，`AssemblyInformationalVersion` 变为 `1.0.0+3eddbe7...`，得到的 DLL SHA256 为 `7dafbdd7f99aabd7f3607cdbf0f543b5a111e143609f519d5f510de79f25923f`（字节数同为 107,008）。这不是源码不同，而是构建元数据不同。
3. **候选包采用固定 `SourceRevisionId` 构建**：显式传入 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 后，程序集版本元数据为 `1.0.0+4774775724aff32208444e90741e0cc4b456c8b6`，连续多次 `-t:Rebuild` 得到的 DLL SHA256 均为 **`d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268`**，且与包内 `PlotExpansion.dll` 字节级 `cmp` 一致。
4. **历史报告哈希差异如实披露**：M1-C-1 报告 `tests/reports/m1-c/report.md` 曾记录当时构建产物 SHA256 为 `a7b8844115f27b2e93eebbb4120a0c8da33dafddead898e4f3536ee52d6c46b3`。本轮在验收源码树上分别尝试未固定 HEAD、`SourceRevisionId=4774775...`、`SourceRevisionId=5e102d0...`、`SourceRevisionId=3ea165a...` 均未复现 `a7b88441...`（原因无法从现有仓库证据确认，可能与其构建时 git 状态/MSBuild 缓存参数有关，属推测而非定论）。**因此本包以可重复验证的 `d0f8ec84...` 作为候选部署哈希，并请审查确认采用该哈希作为 M1-C-2 部署校验值。**
5. 详细机器记录见 `tests/reports/m1-c-2/baseline-check.txt`（SHA256 `da36f099f74ae15f5ba5568de30e8238f8928a116903adb139fb2c68663f74aa`）。

---

## B. 候选部署包及其 SHA256 清单

目录：`deploy/m1-c-2/`（GitHub 路径前缀 `deploy/m1-c-2/`）。

- **对应源代码 commit**：`4774775724aff32208444e90741e0cc4b456c8b6`（验收代码基线）。
- **构建命令**（未安装到游戏目录）：

```powershell
dotnet build -c Release -t:Rebuild -p:SkipModInstall=true -p:Deterministic=true `
  -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6 `
  -v:m src/PlotExpansion/PlotExpansion.csproj
```

- **实际部署需要的文件**（仅 2 个，复制到游戏 `Mods\PlotExpansion\`）：`PlotExpansion.dll`、`manifest.xml`。
- **包内完整文件与 SHA256**（同时见 `deploy/m1-c-2/SHA256SUMS.txt` 与 `FILES.txt`；`sha256sum -c SHA256SUMS.txt` 全部 `OK`）：

| 文件 | 字节数 | SHA256 | 用途/是否随模组部署 |
|---|---:|---|---|
| `PlotExpansion.dll` | 107,008 | `d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268` | Release 模组程序集；**部署** |
| `manifest.xml` | 637 | `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b` | 模组清单 `0.1.0`；**部署** |
| `build-mod.txt` | 316 | `3d957fb7541fb829d129f4c33b965534ed273dff9fe6b78e86d15647f807113d` | 原始 Release 构建输出；审查证据，不部署 |
| `PACKAGE-INFO.md` | 3,673 | `7c3576c6a91f45c8e94696025d9a2c0c2b8a24b3d5da320225a05641d54c15c4` | 包说明、来源 commit 与构建说明；不部署 |
| `MOD-SCAN.md` | 2,832 | `6aeb464f3df67a7e1a1a1f25456b19be0842f00c49d8c128d02da62e1eb48fc7` | `mod-scan` 说明、未执行声明与静态预检结果；不部署 |
| `FILES.txt` | 450 | `b0af6c262c50076411f9a148eb41eecf93942d0b8409c1c47046bc42dbd28c7d` | 文件清单（相对路径、字节数、SHA256）；不部署 |
| `SHA256SUMS.txt` | 479 | `6314d4dc79133e9983c19b0611e960a1b032ba9e626f605f143401524ac22178` | 上述 6 项（含 `FILES.txt`，不含自身）的 sha256sum 格式清单 |

- **候选 DLL 对应的已验收源码关键 GitHub 链接**（固定到 `4774775`）：
  - 工程与清单：https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/PlotExpansion.csproj 、 https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/manifest.xml
  - 服务与门禁：https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/Core/TestModeGate.cs 、 https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/LunStateService.cs
  - 面板与入口：https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/DebugPanel.cs 、 https://github.com/garsbary/Plot-Expansion/blob/4774775724aff32208444e90741e0cc4b456c8b6/src/PlotExpansion/Main.cs

### mod-scan 检查说明及结果

- **本轮实机 `mod-scan` 结果：未执行（NOT RUN）**。原因：准备阶段禁止启动游戏，`mod-scan plot_expansion` 是游戏内命令。因此**不宣称 `mod-scan` 通过**。
- **已完成的静态预检**（详见 `deploy/m1-c-2/MOD-SCAN.md`）：manifest XML 合法、`ID=plot_expansion`、作者 `garsbary`、版本 `0.1.0`、游戏版本 `1.0.1`、`Assemblies` 仅 `PlotExpansion.dll`、`Prerequisites`/`Capabilities` 均为空、源码未发现直接 Harmony/Reflection.Emit 引用、包内无未声明 DLL。
- **正式授权后的执行方式与通过标准**：部署并启动游戏后，在游戏内控制台执行 `mod-scan plot_expansion`，核对 `author: "garsbary"`、`game versions` 覆盖当前游戏版本（如 `1.0.1 (covers 1.0.1.5)`，以实机输出为准）、`assemblies: PlotExpansion.dll`、`declared: none`、`detected: none` 与 `manifest covers everything detected`（对应 T-C-01）。

---

## C. Release 构建日志

原始日志文件：`tests/reports/m1-c-2/build-mod.txt`（与包内 `deploy/m1-c-2/build-mod.txt` 字节一致）。构建命令退出码 **0**。全文：

```text
  正在确定要还原的项目…
  所有项目均是最新的，无法还原。
  PlotExpansion -> C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\Plot-Expansion\src\PlotExpansion\bin\Release\netstandard2.1\PlotExpansion.dll

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:02.38
```

说明：本轮任务要求不修改代码，故**未重新运行离线测试套件**；M1-C-1 已提交的 1161 PASS / 0 FAIL 与测试构建日志仍在 `tests/reports/m1-c/`（历史自测证据，未实机）。

---

## D. 备份脚本及逐项安全说明

文件：`scripts/m1-c-2/Backup-SaveDirectory.ps1`（325 行，**纯 ASCII、UTF-8 无 BOM 兼容问题**，可在 Windows PowerShell 5.1 直接运行；SHA256 `af807a6ccdc9d1329de2a4c8a197ff8348b66e7437c2216c425e5bf4154cc3ca`）。

生产模式调用示例（**仅示意，本轮未执行；需 M1-C-2 正式授权后由创作者运行**）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Backup-SaveDirectory.ps1 `
  -BackupRoot "C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\probe\m1c\backups"
# 省略 -SourceDir 时默认精确使用 %USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen
```

逐项安全设计（对应用户要求逐条核对）：

| 用户要求 | 脚本实现（行号为当前文件参考） | 防呆效果 |
|---|---|---|
| 明确显示源目录和目标目录 | `BACKUP START` 打印 `mode`、`source`、`backupRoot`、`expectedSave`、`repoRoot`，随后打印 `backupTarget`（L190–L239） | 执行前/执行中可肉眼核对方向，绝不写反 |
| 执行前检查游戏进程是否关闭 | `Get-Process -Name $ProcessName`（默认 `Probably Stolen`），发现进程即 `Fail` 退出码 1（L220–L225） | 游戏运行中不备份，避免半写文件 |
| 检查源目录确实是预期游戏存档目录 | 生产模式强制 `$sourceFull` 与 `$expectedSave` OrdinalIgnoreCase **完全相等**（L202–L206）；并要求源目录存在、含 `saves_index.es3` 且至少一个 `save_*.es3`（L197、L209–L213）；模拟模式 `-SimulationTest` 额外禁止源路径等于或位于真实存档目录之下（L199–L201） | 不能在生产模式用 `-SourceDir` 指向其他目录，也不会把测试模式指向真实存档 |
| 检查目标目录合法、防覆盖错误位置 | `BackupRoot` 规范化后必须在源目录之外、Git 仓库之外、真实存档目录之外，且源目录也不能位于 `BackupRoot` 之下（防止目标祖先包涵源目录）（L215–L218）；`targetDir` 再次校验不在源目录和仓库内（L237–L238） | 双向祖先/子目录关系均拦截，备份绝不会落进被备份目录或仓库 |
| 默认拒绝覆盖已有备份 | 若 `$targetDir` 已存在立即 `Fail`（L236）；内部复制 `Copy-TreeNoDelete` 对目标目录若存在即抛错，文件用 `[System.IO.File]::Copy($from, $to, $false)`（覆盖参数 `$false`）（L144、L159） | 任何已有目录/文件都不会被覆盖 |
| 不得删除源目录中的任何文件 | 脚本对源目录只有 `Get-ChildItem` 和只读 `Open(Read, FileShare.Read)` 计算哈希；没有任何 `Remove-Item`/`Delete`/`robocopy` | 源目录只读，逻辑上无删除路径 |
| 备份整个存档目录而非部分文件 | 递归枚举所有子目录与全部文件（含隐藏/系统属性文件 `-Force`），保留完整目录树复制到 `<targetDir>\payload\` | 包含 `saves_index.es3`、所有 `save_*.es3` 与历史轮转、`Player.log`、ModData、配置等全部内容 |
| 生成完整 SHA256 清单 | 备份完成后对 `payload\` 重新计算每文件相对路径、字节数、SHA256，写入 `SHA256SUMS.txt`（UTF-8 无 BOM，格式 `<sha256> *<相对路径>`） | 每文件独立哈希，可用于后续恢复核对 |
| 记录文件数量、目录结构与校验结果 | 写 `DIRECTORIES.txt`、`backup-info.json`（含 `fileCount`、`directoryCount`、`sourceDir`、`verification` 等），日志记录文件数、目录数、完整目录结构与清单路径（L282–L317） | 元数据齐全，便于审计 |
| 备份前后清晰日志 | 全程时间戳日志：开始时打印路径与进程检查；复制前生成 `sourceBefore` 清单；复制后生成 `sourceAfter` 与 `backupManifest` 清单；结束写 `<BackupRoot>\backup_<时间戳>.log`（L227–L320） | 控制台与落盘 `.log` 双份记录 |
| 校验失败必须明确报告失败，不宣称成功 | 同时比较三组关系：①源目录复制前 vs 复制后（检测备份过程中源被改动）；②源目录 vs 备份 `payload`（文件集合、字节数、SHA256）；③源目录 vs 备份目录结构列表。任一不一致打印具体差异、写 `BACKUP_FAILED` 并以退出码 **1** 结束；只有全部一致才写 `VERIFIED_IDENTICAL` 和 `BACKUP_SUCCESS`（退出码 0）（L262–L289、L317–L321） | 绝不会把不一致备份报告为成功 |
| 不使用危险 robocopy | **完全不调用 `robocopy`**，只用 .NET 逐文件复制 | 无 `/MIR` 删除风险 |

附加防护：所有子目录/文件若为重解析点（符号链接/交接点）会抛错拒绝（L80–L81、L99–L100、L148、L154），避免顺着链接越界复制；任何未捕获异常进入 `catch` → `Fail` 并保存已有日志（L323–L325）。

---

## E. 恢复脚本及逐项安全说明

文件：`scripts/m1-c-2/Restore-SaveDirectory.ps1`（462 行，**纯 ASCII**，兼容 Windows PowerShell 5.1；SHA256 `890aa85a7d8a9e9acbd8b677e4edc0a7afa5fada8d3eccbceff46f9472f21ace`）。

**默认是 dry-run**：不带 `-ExecuteRestore` 时只校验并打印恢复计划，绝不改动目标文件，也不创建安全目录。

正式恢复调用示例（**仅示意，本轮未执行；省略 `-TargetDir` 即使用默认精确路径，不要把占位符当参数传入**）：

```powershell
# 第一步：dry-run 查看计划（不写任何文件）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Restore-SaveDirectory.ps1 `
  -BackupDir "<P-04备份目录完整路径>" `
  -SafetyRoot "C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\probe\m1c\pre_restore_safety"

# 第二步：确认 dry-run 计划无误后执行恢复（清理测试新增测试槽等额外文件时需显式开关）
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\m1-c-2\Restore-SaveDirectory.ps1 `
  -BackupDir "<P-04备份目录完整路径>" `
  -SafetyRoot "C:\Users\garsbary\WorkBuddy\2026-12-25-20-18-12\probe\m1c\pre_restore_safety" `
  -ExecuteRestore -AllowRemoveExtraTargetFiles
```

逐项安全设计：

| 用户要求 | 脚本实现 | 说明 |
|---|---|---|
| 明确显示备份来源和恢复目标 | 开头日志打印 `mode`、`executeRestore`、`allowRemoveExtraTargetFiles`、`backupDir`、`targetDir`、`safetyRoot`；随后打印目标当前文件数、备份文件数及 `overwriteOrCreate / missingInTarget / changedInTarget / extraInTarget` 计划，逐条列出 `EXTRA:`、`CHANGED:`、`MISSING:` 文件（L258–L345） | 恢复前先展示“会覆盖哪些、补回哪些、多出哪些”，方向清晰 |
| 检查游戏进程是否关闭 | `Get-Process` 检查（默认 `Probably Stolen`），运行中即退出码 1（L286–L291） | 防止游戏边运行边覆盖存档 |
| 检查备份目录和 SHA256 清单存在且完整 | 校验 `BackupDir`、`payload\`、`SHA256SUMS.txt` 存在（L266、L293–L296）；`Read-ManifestFile` 严格逐行解析（禁止空行、非 `<64hex> *<path>` 格式、重复路径；路径拒绝以 `/` 或 `\` 开头、盘符 `C:`、`.`/`..` 段——L126–L145）；随后对 `payload\` 实际计算 SHA256 与清单比对（L298–L305），并要求备份含 `saves_index.es3`（L307） | **在触碰目标之前**拦截篡改过的备份、坏清单、路径穿越项 |
| 恢复前先对当前目标额外保护 | 只有 `-ExecuteRestore` 且通过全部检查后才执行；先把当前目标整目录复制到 `$SafetyRoot\pre_restore_<yyyyMMdd-HHmmss>\payload` 并生成 `SHA256SUMS.txt`/`DIRECTORIES.txt`/`backup-info.json`；验证“目标备份前后未变化”且“安全包与目标原内容逐文件一致”后才进入恢复阶段（L219–L248、L362–L375）。安全包校验失败立即 `Fail` 退出，目标零改动 | 防止恢复本身造成不可逆损失；安全包目录若重名也拒绝覆盖 |
| 明确路径校验与危险操作保护 | 生产模式 `TargetDir` 必须与精确预期存档路径完全相等（L271–L275）；`SimulationTest` 模式禁止 `TargetDir` 等于或位于真实存档目录下（L268–L270）；目标、备份、SafetyRoot 两两互不包含；**目标和备份和 SafetyRoot 均不得位于 Git 仓库内，SafetyRoot 不得位于真实存档目录内**（L276–L284）；所有待删/待写路径再次经过 `Test-SafeRelativePath` 和 `Test-SameOrUnder $p $targetFull` 双重校验（L380–L417） | 路径写反、逃逸、写进仓库或覆盖错误目录均被拒绝 |
| 不允许静默删除或覆盖不明文件 | 默认 dry-run 不改文件；正式执行必须显式 `-ExecuteRestore`；目标中不在备份内的 `extra` 文件**默认拒绝恢复**（报错退出），只有显式提供 `-AllowRemoveExtraTargetFiles` 才会逐个删除并打印 `[REMOVE_EXTRA]` 日志（L358–L360、L378–L388）。额外空目录只在其内部已无子项时用 `Directory.Delete($dp, $false)`（非递归）清理并打 `[REMOVE_EXTRA_DIR]` 日志；若仍非空则报错中止（L393–L407）。覆盖已有文件仅在通过上述所有确认后按备份版本复制并打印计划 | 没有静默删除、没有递归清空目录 |
| 恢复完成后重新生成 SHA256 清单 | 恢复完成后对目标目录重新执行 `Get-Manifest` 计算每文件大小与 SHA256，并将实测清单写入 `$SafetyRoot\restore_<时间戳>_verified_SHA256SUMS.txt`（**有意写在目标目录之外**，避免该清单自身成为目标目录的额外文件）（L432、L448–L455） | 生成独立可复核的恢复后清单文件 |
| 与原始备份清单逐文件比对、完全一致才报告通过 | 将目标实测清单与已验证的备份 `payload` 清单逐文件比对（文件集合、字节数 `Length`、SHA256 三重比对，L433 调用 `Compare-Manifests`），并比对备份与目标恢复后的目录集合 `DIRECTORIES`（L434–L436）。**文件集合、目录集合、字节数、SHA256 全部一致且无任何多余/缺失项**才输出 `RESTORE_VERIFIED_IDENTICAL` 并退出码 0（L437–L451） | 部分一致/多出测试文件/少了文件都不会判通过 |
| 备份/目标完整性不受损 | 原备份包全程只读；不会修改或覆盖 `$BackupDir` | 恢复后仍可用同一备份再次恢复 |

**恢复失败时如何处理（也是手册 P-08 / T-C-35 的标准处置）**：
1. 只要退出码非 0、出现 `RESTORE_FAILED` 或未出现 `RESTORE_VERIFIED_IDENTICAL`，**一律视为恢复未通过/失败**，绝不能描述为“基本恢复成功”或继续启动游戏测试。
2. 脚本在复制或删除阶段发生异常、或恢复后校验不一致时，会打印失败详情、`RESTORE_FAILED`，以及指向 **pre-restore 安全包**的回滚命令模板（L423–L429、L440–L444）。
3. 正确处置步骤：
   - 立即停止测试与游戏启动，保留原备份 `$BackupDir`、pre-restore 安全包 `$SafetyRoot\pre_restore_<时间戳>` 和 `restore_<时间戳>.log`，不要手动删改其中任何文件；
   - 排查失败原因（如文件被占用/权限/杀毒软件锁定）并确保游戏进程关闭；
   - 若需要回到恢复前的状态，使用脚本输出的 `RECOVERY:` 命令：把 `-BackupDir` 指向该 **pre-restore 安全包目录**，指定新的 `-SafetyRoot`（不要与刚才的相同导致同名冲突，且遵守路径隔离），加 `-ExecuteRestore -AllowRemoveExtraTargetFiles` 执行；
   - 若目标是直接回到测试前的原始备份状态，则用**原始备份目录**作为 `-BackupDir` 重新执行恢复（重试前同样会再生成新的 pre-restore 安全包）；
   - **只有某次恢复最终输出 `RESTORE_VERIFIED_IDENTICAL`（退出码 0）且逐文件清单比对完全一致，才能报告恢复验证通过**；否则如实报告失败并等待创作者/审查决定。
4. 残余风险如实说明：恢复过程是按文件逐个覆盖/复制的**非原子**过程，若中途被外部强杀或断电，目标目录可能处于部分恢复状态；此时不要启动游戏，应按上述安全包/原备份恢复流程重新执行直到完整校验通过。脚本本身对常见 I/O 异常已捕获并给出回滚指引，但无法对抗机器掉电级别的中断。

---

## F. 脚本模拟测试结果

### F.1 测试范围与隔离保证

- 测试脚本：`scripts/m1-c-2/Test-Scripts-Simulation.ps1`（310 行，纯 ASCII；SHA256 `fe7a39ed9f841121f4809ae4281936a07ad8a61ec881fd5f9ef5354046ceb9a2`）。
- 运行环境：Windows PowerShell 5.1（子进程显式调用 `%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -ExecutionPolicy Bypass -File ...` 测试真实脚本退出码和输出）。
- 隔离方式：每次运行新建唯一目录 `C:\Users\garsbary\AppData\Local\Temp\PlotExpansion-M1C2-ScriptTest-<32位GUID>`，并在测试开始断言它位于系统 `%TEMP%` 内且不在 Git 仓库内。所有模拟源目录、备份目录、篡改备份、safety 目录均位于该临时根下；`-SimulationTest` 传入被测脚本，使被测脚本允许临时源/目标，同时禁止真实存档路径。
- 模拟存档内容（虚构数据）：`saves_index.es3`、`save_1.es3`、`save_2.es3`、`Player.log`、`ModData\plot_expansion_lun.dat`、`ModConfigs\cfg.json`、`Unity\cache\state.txt` 共 7 个文件、4 个子目录。
- **真实存档目录从未被打开、列出、读取、写入、备份或恢复**；游戏从未启动；测试结束 `finally` 中对临时根做前缀+固定名称前缀双重校验后删除整个临时根，并打印 `[cleanup] removed temp test root: ...`（已在日志确认清理成功）。
- 完整原始输出日志：`tests/reports/m1-c-2/script-simulation-log.txt`（SHA256 `09bf6793d2cac509aac6673bc2028a245fc52e6396cb5cf1995dcaa3e3dc443c`）。

### F.2 测试结果汇总

- **总结果：`SIMULATION_TEST_PASS count=50`（50 条断言 PASS，0 FAIL，测试脚本退出码 0）**。
- 覆盖场景 T1–T19 明细：

| 场景 | 断言数 | 测试内容 | 结果 |
|---|---:|---|---|
| 初始化 | 4 | 备份/恢复脚本存在、临时根在仓库外、临时根在系统 `%TEMP%` 下 | 全 PASS |
| T1 | 2 | 非 `-SimulationTest` 生产模式拒绝非标准源目录；拒绝时不创建备份根目录 | 全 PASS |
| T2 | 1 | 备份根目录位于源目录内部时拒绝 | PASS |
| T3 | 1 | 备份根目录位于 Git 仓库内时拒绝 | PASS |
| T4 | 1 | 源目录缺少 `saves_index.es3` 标记时拒绝 | PASS |
| T5 | 1 | 配置的进程名正在运行时拒绝备份（用测试宿主进程名模拟运行中进程） | PASS |
| T6 | 8 | 模拟备份成功、仅建 1 个备份目录、`SHA256SUMS.txt`/`backup-info.json`/`DIRECTORIES.txt`/日志文件齐全、备份内容等于源、源目录未被改动 | 全 PASS |
| T7 | 2 | 已存在的同名备份目标拒绝覆盖；原有标记文件内容原样保留 | 全 PASS |
| T8 | 2 | 生产模式恢复拒绝非标准目标目录；目标未被改动 | 全 PASS |
| T9 | 3 | 默认 dry-run 成功且不修改目标、不创建安全目录 | 全 PASS |
| T10 | 1 | 人为改变目标（改 `save_1`、增 `save_16`、增 `NewDir\extra.txt`、删 ModData 文件）模拟测试期间变化 | PASS |
| T11 | 2 | 含额外文件时 dry-run 正确报告 `extraInTarget=2` 且目标保持未变 | 全 PASS |
| T12 | 3 | `-ExecuteRestore` 但未加 `-AllowRemoveExtraTargetFiles` 时拒绝删除额外文件；目标不变、未建安全目录 | 全 PASS |
| T13 | 7 | 显式允许后恢复成功并输出 `RESTORE_VERIFIED_IDENTICAL`；目标完全回到原始备份；额外文件与空目录被清理；pre-restore 安全包已建且内容等于恢复前的被改状态；恢复日志落盘 | 全 PASS |
| T14 | 3 | 篡改备份 payload 后恢复被拒绝（哈希校验失败）；目标不变；不创建安全目录 | 全 PASS |
| T15 | 2 | 恢复时检测到配置的进程运行而拒绝；目标不变 | 全 PASS |
| T16 | 2 | 把 T13 的 pre-restore 安全包作为备份源执行回滚恢复成功（`RESTORE_VERIFIED_IDENTICAL`），目标回到 T10 被改状态 | 全 PASS |
| T17 | 2 | 再次用原始备份恢复成功且目标回到原始备份（可重复性验证） | 全 PASS |
| T18 | 1 | 恢复时拒绝把仓库内已存在目录作为备份源（仓库路径保护加固项） | PASS |
| T19 | 2 | `SHA256SUMS.txt` 含 `../escape.txt` 路径穿越条目时被拒绝；目标保持不变 | 全 PASS |
| **合计** | **50** | **50 PASS / 0 FAIL** | **全部通过** |

补充审查说明（诚实记录开发过程）：首轮模拟测试曾发现 PowerShell 管道单元素解包/数组语义与嵌套日志导致的两个问题（单文件/特定返回数组在调用处标量化导致属性访问异常，以及 `exit 1` 导致外层日志未落盘），已通过显式 `@(...)` 数组包装与统一 `Fail` 失败落盘辅助函数修复；随后进行了安全加固（恢复脚本拒绝仓库内备份源、恢复后写出实测 SHA256 清单文件），最终 50 条断言一次性全部通过并清理了全部临时目录。

---

## G. M1-C-2 完整实机测试操作手册

完整手册文件：`docs/plans/m1-c-2-test-manual.md`（450 行；SHA256 `0f2f43481488494c5fdb7decf5695a2c413bbb2b2a17016c1a1ad4d96f713260`）。

手册结构：
1. **§0 安全边界与口径 + §0.1 精确按钮地图**：列出 4 个分类（状态 3 / 修改 8 / 存档 4 / 测试 6）共 21 个按钮的精确标签与顺序（与 `DebugPanel.Register` 逐行核对一致），并说明两处固定文案细节（“打印模组信息”硬编码旧验收文字、强制重置界面长标签与内部日志短名不同），防止实机误判 FAIL。
2. **§1 P-01～P-09 实机会话前置与收尾步骤**：进程检查 → 记录原 M0 部署哈希与 `dev.txt` → 创作者按 D-C-4 关闭自动保存并暂停 Steam 云同步 → 运行 `Backup-SaveDirectory.ps1` 整目录备份并校验 → 复制候选包两文件并核对 SHA256 → 新建专用测试槽（绝不开正式槽）→ 按需建第二测试槽 → 结束后恢复脚本先 dry-run 后 `-ExecuteRestore` 并核验 `RESTORE_VERIFIED_IDENTICAL` → 归档证据。
3. **§2 33 个测试用例**（T-C-01～T-C-31 共 31 个 + 可选 T-C-34 + 收尾 T-C-35；**不含 M1-C-3 的 T-C-32/T-C-33**），每个用例都完整写出 8 项：**编号、前提、操作步骤、预期结果、PASS 条件、FAIL 条件、对存档的影响、失败后的安全处置**。经脚本校验，33 个 `### T-C-` 唯一用例标题对应 33 组 `1. 编号` 到 `8. 失败后的安全处置`。
4. **§3 用户要求覆盖项对照表**：

| 用户要求覆盖项 | 手册对应用例 |
|---|---|
| 部署与 MOD 加载（含 `mod-scan`） | T-C-01、P-01～P-06 |
| F9 面板显示（4 分类 21 按钮） | T-C-01、T-C-02、T-C-06、§0.1 |
| 状态读取和修改（含边界与机会推进） | T-C-03～T-C-07 |
| `TrySave` 写入内存 `modData` 的行为 | T-C-08（哈希不变 + 固定口径日志） |
| 游戏自身正常保存后的真实持久化 | T-C-09（ESC 保存 → 退出 → 重启 → 重载） |
| 仅调用 MOD 保存、不调用游戏保存的未落盘负向测试 | T-C-10（F9 保存后强杀测试进程 → 重启读旧值） |
| `Dirty` 状态下重新读取的双击确认 | T-C-11～T-C-18（覆盖 false 直读、首次仅警告、限时二次成功、超时、点其他按钮取消、换档、新游戏、退出停用） |
| 测试模式门禁启用和自动关闭 | T-C-01、T-C-20、T-C-23～T-C-28（默认关闭拒绝、15 秒两击启用、重置/重读后自动关闭） |
| 强制重置及双段快照保护 | T-C-23～T-C-28（`Loaded`/`BadLocked`/`Loaded+Dirty=true`/无键槽、存储段与内存段分开、读回校验、新令牌） |
| 固定非法载荷的坏档注入 | T-C-20（仅 `{"schema":1,"favor":-1}`，不可任意字符串） |
| `BadLocked` 保护 | T-C-21、T-C-22（拒改/拒存/拒注入/拒未授权重置、原文保留、落盘与不落盘分支） |
| 强制重置恢复 | T-C-23、T-C-24、T-C-28（重置后回到 `Loaded`、可继续修改与再次重置） |
| 测试结束后的存档恢复和 SHA256 验证 | T-C-35、P-08、P-09（安全包 + `RESTORE_VERIFIED_IDENTICAL`） |
| 可选：多 MOD 真实隔离 | T-C-34（无第二测试模组时明确标“未验证”，不写通过） |

- **内存与磁盘严格区分**：手册在总则、T-C-08/09/10/11/13、T-C-20/23/24/26/27/28 中反复明确：F9 的 `TrySave`、强制重置、双段快照、坏档注入、`Main` 写入只改当前存档对象内存 `modData`；只有游戏自身 `SaveGame()`（ESC 手动保存/保存热键或结束一天触发的原版保存）才把数据写入磁盘 `save_<测试槽>.es3`。“从当前存档对象内存重新读取”也只读内存 `modData` 不读磁盘。
- 手册还写明不可实机安全构造的分支（`Has/Get` 抛异常或成功返回 null 导致的 `BadLocked`、内存序列化失败）仅由离线 S-86–S-89 覆盖，不得在实机报告中写成实机通过。

---

## H. 风险清单与尚未解决的问题

| # | 风险 / 未解决问题 | 影响 | 建议处置（需谁决定） |
|---|---|---|---|
| H-1 | **候选 DLL 哈希与 M1-C-1 历史报告记录不一致**：本轮固定 `SourceRevisionId=4774775...` 可重复得到 `d0f8ec84...`；直接在当前 HEAD 构建得 `7dafbdd7...`；历史报告曾记 `a7b88441...` 未复现 | 若执行者现场用普通 `dotnet build` 自动安装，会得到与候选包哈希不同的 DLL，导致部署哈希核对混乱 | **请创作者/ChatGPT 审查确认采用本包 `d0f8ec84...` 作为唯一候选部署哈希**，且正式执行时只从 `deploy/m1-c-2/` 复制（已写入手册 P-05 与方案 §5.2），不用无 `SkipModInstall`/固定参数的现场编译 |
| H-2 | **已验收代码中的固定提示文案与最新状态有字面差异**：`DebugPanel.PrintModInfo` 硬编码打印 `M1-C 尚未验收`（编码时点文案，且句中写“本‘测试’分类”，而它在「状态」列、指代「测试」列按钮）；`ButtonForceReset` 内部日志名与注册长名略不同 | 实机日志里会看到旧文案，若不知情可能误判文档/代码状态矛盾或 FAIL | 本轮**严格未改已验收代码**；已在手册 §0.1 明确告知为已知固定文案、不作 FAIL。是否在 M1-C-2 验收后另起小批次清理文案，由创作者决定 |
| H-3 | **`mod-scan` 未运行**：因禁止启动游戏，只做了静态预检 | 能力/程序集声明是否完全满足游戏加载器检查尚无 M1-C-1 实机证据 | 正式授权后首个场景 T-C-01 立即执行 `mod-scan plot_expansion` 并留档；未通过则停止后续测试并恢复备份 |
| H-4 | **备份/恢复脚本尚未在真实存档目录上实战验证**：本轮只在 `%TEMP%` 虚构目录模拟；真实存档包含的 `Player.log` 等文件虽然数量/结构已在此前调查核对，但真实运行时的权限、杀毒/云同步锁定、目录大小与耗时未实测 | 首次真实备份耗时或文件锁定可能导致校验失败（脚本会正确报 `BACKUP_FAILED` 而不是假成功）；若恢复中途失败目标需回滚 | 脚本已具备失败拦截与安全包回滚；正式执行第一步只做备份不做恢复，先确认 `BACKUP_SUCCESS` 再部署；D-C-4 要求暂停 Steam 云同步以降低锁文件风险。由创作者决定是否接受该流程 |
| H-5 | **恢复为非原子逐文件操作 + 额外文件清理开关的风险**：若误加 `-AllowRemoveExtraTargetFiles`，脚本会删除当前目标中所有不在备份里的文件（包括测试期间新建的正式外测试槽；也会删除目标里任何其他新增文件） | 如果备份后、恢复前目标目录里出现了想保留的新文件，会被删掉 | 脚本已先建完整 pre-restore 安全包（所以可回滚），且要求先 dry-run 查看 `EXTRA:` 清单；执行恢复前由创作者/操作者逐项核对 dry-run 列出的 `EXTRA` 是否全部为本次测试新增文件 |
| H-6 | **重解析点（Junction/Symlink）根路径限制**：脚本拒绝枚举树内部的重解析点文件/目录，并做规范化路径前缀检查，但未拒绝或解析 `SourceDir`/`TargetDir` 根目录自身的 reparse target | 若存档目录根路径本身被改成了联接点，纯字符串路径校验不能识别真实物理目标 | 本轮遵守禁令未读取真实存档目录属性；正式执行备份前由操作者只读确认源目录根属性不含 `ReparsePoint`（或后续如需再给脚本加一行根目录属性检查，须先报创作者同意改脚本）。属低概率残余风险 |
| H-7 | **失败即停的中途日志落盘边界**：脚本在建立正式 `LogFilePath` 之前的早期参数/路径拒绝，只向控制台输出带时间戳的 `[FAIL]` 行（不会往目标或未创建的目录强写日志文件） | 早期拒绝时若没有重定向控制台输出，磁盘上没有该次早期失败的 `.log` | 操作手册 P-04/P-08 建议用 `Tee-Object` 或终端保存完整控制台输出；建立目标/安全目录后的所有执行与失败均写 `.log` 文件 |
| H-8 | **强杀进程测试（T-C-10/T-C-27）与游戏自存档**：强杀只针对正在运行测试槽的进程，但如果自动保存或云同步未按 D-C-4 关闭，可能干扰未落盘负向测试或文件哈希断言 | T-C-08/T-C-10/T-C-27 结果误判 | 严格按 D-C-4 由创作者在测试前关闭自动保存、暂停 Steam 云同步；按 D-C-5 由创作者亲自操作实机 |
| H-9 | **离线覆盖与实机可构造性差异**：`Has/Get` 抛异常或读到 `null` 的 `BadLocked`、内存序列化失败无法在不改游戏文件的前提下安全实机构造 | 不能把离线 S-86–S-89 覆盖写成实机通过 | 手册已明确区分，实机报告只能写这些分支“离线已覆盖、实机未构造” |
| H-10 | **授权与范围边界**：M1-C-1 正式验收 ≠ M1-C 整体验收 ≠ 实机通过；准备包完成 ≠ 执行授权 | 若误把准备材料当作已测通过或进入 M1-C-3 | 所有文档已统一口径；自动保存仍未批准、M1-C-3 夜切探查未执行且须另行批准；M2 禁止提前开发 |

---

## I. 文档更新 commit 及变更说明

### I.1 提交结构说明

本次 M1-C-2 准备包（候选包、脚本、模拟测试日志、测试手册、本准备报告、基线核对与构建日志）与所有文档更新在**同一个纯准备提交**中提交并推送到 `origin/main`（其直接父提交为 `3eddbe7d346ba1cf16295d5d48159eb3470980f5`）。**该提交的完整 commit ID 以 `git rev-parse HEAD` 及交付汇报为准**（为避免在提交内部自引用不存在的提交哈希，报告内使用仓库相对路径与固定代码基线 `4774775...` 链接；交付汇报会给出本提交的完整 40 位 SHA 与按该 SHA 固定的全部 GitHub 链接）。

代码基线提交（未改动，供对照）：
- 已验收代码提交：https://github.com/garsbary/Plot-Expansion/commit/4774775724aff32208444e90741e0cc4b456c8b6
- 上一轮文档同步提交（验收前）：https://github.com/garsbary/Plot-Expansion/commit/3eddbe7d346ba1cf16295d5d48159eb3470980f5

### I.2 本次提交文件清单与变更说明（无任何 `.cs` 改动）

**新增 — 候选部署包（7 个文件，`deploy/m1-c-2/`）**：
- `PlotExpansion.dll`（二进制，SHA256 `d0f8ec84...`）、`manifest.xml`（与 `src` 逐字节一致）、`build-mod.txt`、`PACKAGE-INFO.md`（构建/哈希说明）、`MOD-SCAN.md`（未执行声明 + 静态预检 + 后续步骤）、`FILES.txt`、`SHA256SUMS.txt`。

**新增 — 脚本（3 个纯 ASCII 文件，`scripts/m1-c-2/`）**：
- `Backup-SaveDirectory.ps1`：整目录安全备份（设计见 D 节）。
- `Restore-SaveDirectory.ps1`：dry-run 默认 + 安全包保护 + 显式开关 + 三重校验恢复（设计见 E 节）。相比最初草稿的两处加固 diff 要点：
  - 在目标/备份路径隔离检查处新增一行：`if (Test-SameOrUnder $backupFull $repoFull) { Fail 'backup directory must not be inside the repository' }`
  - 在校验通过后新增把恢复后实测 `$after` 清单按 `Sort-Object RelativePath` 写入 `$SafetyRoot\restore_<时间戳>_verified_SHA256SUMS.txt` 并输出路径日志（不写进目标目录以免产生额外文件）。
- `Test-Scripts-Simulation.ps1`：临时目录隔离模拟测试（T1–T19，50 断言；含 T18 仓库内备份源拒绝、T19 清单路径穿越拒绝）。

**新增 — 手册、报告与记录**：
- `docs/plans/m1-c-2-test-manual.md`：33 个用例 8 要素实机手册 + P-01～P-09 + 21 按钮精确地图。
- `tests/reports/m1-c-2/preparation-report.md`：本报告（A–J）。
- `tests/reports/m1-c-2/build-mod.txt`：候选 Release 构建日志副本（同包内 `build-mod.txt`）。
- `tests/reports/m1-c-2/baseline-check.txt`：基线核对与哈希实验原始记录。
- `tests/reports/m1-c-2/script-simulation-log.txt`：50 断言全 PASS 原始模拟测试日志。

**修改 — 纯文档状态同步与流程更新（5 个文件）**：
- `docs/plans/m1-c-implementation-plan.md`：rev5 → **rev6**；新增 §0.3 记录 M1-C-1 正式验收、M1-C-2 准备包与授权边界；改写 §2.7 为脚本备份恢复流程并停用裸 `robocopy`/`/MIR` 示例；§5.2 P-04 改为备份脚本、P-05 改为只从候选包复制并写明部署哈希（去掉不带固定参数的 `dotnet build` 自动安装建议）、P-08 改为恢复脚本 dry-run + 执行流程；更新头部状态与批次前置口径。
- `docs/PROJECT-HANDOFF.md`：将 M1-C-1 更新为“ChatGPT 代码审查通过 + 创作者 2026-12-26 正式验收通过 + 游戏实机验证否”，更正 `3eddbe7` 的“验收待决定”历史口径；M1-C-2 更新为“准备包已完成、正式执行未获授权”；四态对照表第 4/5 行、阶段表、风险表、§11 历史记录同步更新。
- `docs/HANDOFF-小D.md`：同步最新状态段、代码 commit 与验收状态、§5 文件地图、§10.1 进度表、§13 历史轮次与 §14 启动指引（新窗口先读 rev6 方案与手册，未获 M1-C-2 正式执行授权不得部署/启动游戏/碰存档）。
- `CHANGELOG.md`：顶部新增 `m1-c-2-preparation` 完整条目；旧 `m1-c-1-review-r5-docs-rev5` 条目标注为“rev5 文档同步时点，早于创作者正式验收”的历史条目。
- `tests/test-log.md`：新增“五、M1-C 状态服务与 F9 面板”小节：M1-C-1 仅标离线自测通过（注明已审查+已验收、未实机），新增 `M1-C-2-PREP` 准备记录，所有 T-C 实机用例行状态保持 **`未验证`**。
- `tests/reports/m1-c/report.md`：仅在标题下新增一段历史报告注释（说明 `/MIR` 已由脚本替代、旧哈希 `a7b88441...` 与候选哈希关系及 M1-C-1 后续已正式验收），不改历史数据正文。

### I.3 已验收代码零改动核验方式

审查者可在拉取本提交后运行：

```bash
git diff 4774775724aff32208444e90741e0cc4b456c8b6 -- src tests/PlotExpansion.Tests
```

预期输出为**空**（证明从验收代码基线到本准备提交，`src/` 与离线测试源码一行未改）。也可用 `git diff 3eddbe7d346ba1cf16295d5d48159eb3470980f5 -- src tests/PlotExpansion.Tests` 核对本次准备提交相对上一轮文档基线同样未改源码。

---

## J. 明确的结论

### J.1 哪些准备工作已经完成（仅准备层面）

1. **基线核对完成**：确认 `main` 分支在准备前为 `3eddbe7`；已验收代码 `4774775724aff32208444e90741e0cc4b456c8b6` 之后无任何源码/测试代码变更；版本号仍 `0.1.0`；游戏内仍部署 M0 DLL 未被触碰；文档中“验收待决定”的旧口径已全部更正为创作者已正式验收（仅限 M1-C-1）。
2. **候选部署包完成**：`deploy/m1-c-2/` 已生成固定验收提交号构建的 Release DLL（`d0f8ec84...`，0 警告 0 错误、重复构建一致）、`manifest.xml`、清单、`SHA256SUMS.txt`、构建日志与说明文件；确认无需额外随包依赖 DLL；`mod-scan` 静态预检完成并如实记录实机 `mod-scan` 未执行。
3. **备份与恢复脚本完成**：安全备份脚本与默认 dry-run、前置安全包、严格清单与路径校验、非递归安全清理、三重比对的恢复脚本已完成并静态审查；完全不使用 `robocopy` 或 `/MIR`；纯 ASCII 兼容 Windows PowerShell 5.1。
4. **脚本模拟测试完成**：在 `%TEMP%` 独立临时目录完成 T1–T19 共 **50 条断言**全部 PASS，涵盖正常备份/恢复、篡改拦截、路径/越界拒绝、进程占用拒绝、拒绝覆盖、额外文件保护开关、安全包回滚、重复恢复和路径穿越防护；临时目录已自动清理，**未接触真实存档**。
5. **实机测试操作手册完成**：33 个用例覆盖全部指定范围（含内存 `modData` 与游戏落盘的区分、测试模式门禁、双段快照、BadLocked 与恢复校验），每例 8 要素齐备；明确排除 M1-C-3 探查。
6. **项目文档同步完成**：方案 rev6、两份交接文档、`CHANGELOG.md`、`tests/test-log.md`（实机项仍 `未验证`）与准备报告已整理，准备提交到 GitHub。

### J.2 哪些准备工作尚未完成（或尚未验证）

1. **实机 `mod-scan`** 未执行（必须启动游戏后才能运行，准备阶段禁止）。
2. **真实存档的首次实际整目录备份与恢复**未执行（禁止接触真实存档；只在临时目录模拟过）。真实环境下的文件占用、耗时、杀毒/同步干扰尚未实测。
3. **候选包在实际游戏 Mods 目录中的部署**未执行（游戏内仍为 M0 DLL）。
4. **D-C-4 实机前置环境设置**（关闭游戏内自动保存、暂停 Steam 云同步）未执行——属于正式执行阶段的创作者操作，本轮不触碰设置。
5. **全部 T-C-01～T-C-31、可选 T-C-34 与 T-C-35 实机测试**均未执行，结果一律为“未验证”。
6. **离线测试套件本轮未重跑**（因任务禁止改代码且无需改代码编译验证逻辑；候选 DLL 构建本身为 0 警告 0 错误，历史 1161 PASS 证据在 `tests/reports/m1-c/`）。

### J.3 是否存在需要创作者决定的事项

**存在，以下事项需要创作者（可结合 ChatGPT 独立审查意见）明确决定：**

1. **确认候选 DLL 部署哈希**：是否认可本包可重复构建的候选 DLL SHA256 `d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268`（固定 `SourceRevisionId=4774775...`）作为 M1-C-2 部署与验收核对值，而不采用历史报告未复现的 `a7b88441...`（H-1）。
2. **确认已验收代码中的固定提示文案暂不修改**：是否同意保留 `PrintModInfo` 中“M1-C 尚未验收”等编码时点硬编码文字到本轮实机测试之后（手册已标注不误判 FAIL），不在本轮为文案改动已验收代码（H-2）。
3. **确认脚本安全参数与恢复策略**：特别是正式恢复时是否需要 `-AllowRemoveExtraTargetFiles`（推荐先 dry-run 核对 `EXTRA:` 全部为测试新增项后再显式加上）、`BackupRoot` 与 `SafetyRoot` 的具体存放位置（默认建议在仓库外 `probe\m1c\` 下），以及是否接受脚本在非原子复制中断时的安全包回滚流程（H-4～H-6）。
4. **是否正式授权进入 M1-C-2 执行阶段**：包括对部署、启动游戏、真实存档整目录备份/恢复、D-C-4 关闭自动保存与暂停 Steam 云同步、D-C-5 创作者亲自操作实机方式的正式批准。**本准备包不构成该项授权。**

### J.4 是否建议进入 M1-C-2 正式执行阶段

- **准备层面建议**：本准备包的物料（候选包、脚本、手册、风险说明）已具备提交 ChatGPT 独立审查的条件；**建议先由 ChatGPT 对本准备包做一次纯审查（重点审查 H-1 哈希口径与备份/恢复脚本逻辑、T-C-08/09/10/27 的磁盘哈希取证步骤），审查通过后，再由创作者决定是否正式批准 M1-C-2 执行。**
- **执行层面结论**：**当前不建议、也不允许立即开始 M1-C-2 正式执行。** 只有在创作者明确作出“批准 M1-C-2 正式执行”的决定（并确认上述 H-1～H-3 决定项、按 D-C-4/D-C-5 落实操作人与云同步/自动保存设置）之后，才可按手册 P-01～P-09 开始备份与部署。在此之前，小D不会自行部署、启动游戏或触碰真实存档。
