# 更新日志（CHANGELOG）

> 当前开发进度见[项目状态](PROJECT-STATUS.md)。

## 伦警官排期修订（D-62、D-63，仅设计）

D23 定线，D26 首次定访，D29 值夜班。白线 D36 先换电池，灰线 D41，排期后回白仍保留单次机会。同步流程图、规格和待验收用例。历史版本日期保留。

版本约定：
- `vN` = 设计版本号（与剧情流程图版本一致），跟 `docs/` 变更；
- `0.x` = 代码版本号，等 `src/` 有可运行内容后另起；
- 最新在上。改动要写清「改了什么、为什么、影响哪些文档 / 文件」。

---

## [0.1.0 · M1-C-2] · 2026-12-27 · 首轮复测准备

- 新增[独立复测候选包](deploy/m1-c-2-retest1/PACKAGE-INFO.md)与[复测手册](docs/plans/m1-c-2-retest1-manual.md)。原包和旧手册仍可追溯。候选 DLL 为 107520 字节，哈希以 5363bdd4 开头。
- [准备记录](tests/reports/m1-c-2-retest1/report.md)保留两次模拟中断及最终结果。代码测试 1187 通过，脚本模拟 73 通过、0 失败、1 跳过。更新 README 和 Codex 工作记录。未改源码、备份恢复脚本、部署目录或存档，实机结果仍待复测。

## [0.1.0 · M1-C-2] · 2026-12-27 · F9 新游戏首次读取修复

- 2c8c584 调整 DebugPanel 与 LunStateService。每次 F9 操作开始时先核对存档身份，处理同一对象首次生成 runID，保留旧请求拒绝和二次确认保护。
- 测试工程接入实际 F9 回调，新增 26 项断言。旧版加新测试 12 项失败，修复后 1187 通过、0 失败。编译和离线复核完成，未部署、未实机复测。
- 更新 README、[Codex 工作记录](docs/CODEX-WORKLOG.md) 与 [首轮实机结果](tests/test-log.md)。原 T-C-03 失败与 T-C-35 恢复通过均保留。详见[报告和输出](tests/reports/m1-c-2-f9/report.md)。

## [0.1.0 · M1 · docs + tools · m1-c-2-prep-review-r3] · 2026-12-26 · M1-C-2 准备包子目录 Junction 递归枚举核查与显式遍历加固（r3）：PS 5.1 探针实测、Get-SafeTree 逐层拒绝、T24/T25、73 PASS / 0 FAIL / 1 SKIP（仅准备脚本/测试/文档；未改代码；未部署；未获执行授权）

> 状态：**M1-C-1 已通过 ChatGPT 代码审查与创作者正式验收（未实机）**；M1-C-2 准备包 r2 主要审查事项已通过，本条 r3 处理唯一补充审查项“递归枚举是否可能进入子目录 Junction”；**仍处于准备/审查阶段且未获正式执行授权**；本条目不构成执行授权。

- **PowerShell 5.1 行为实测（探针）**：新增 `scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1`（73 行，SHA256 `456bb1b6100327f9db1fab0552059680f1d4f21dcd4d0118ef5c71288043a751`），在 `%TEMP%` 独立目录创建源目录、独立外部目录与指向外部的子目录 Junction `sub_junction`，实测 **PSVersion 5.1.26100.10248（Desktop）**：`Get-ChildItem -LiteralPath <src> -Recurse -Force -Directory` 仅返回 Junction 自身（`Directory, ReparsePoint`），`-File` 仅返回 `src\src_file.txt`，均未进入外部目标；显式传入 Junction 路径时可见目标内 1 个文件。原始输出 `tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`（21 行，SHA256 `d2edd09e23e69f9a38878575a59235b6388b53bea4ab3c13dc9528b1f124feac`）；分析报告 `tests/reports/m1-c-2/ps51-subdir-junction-analysis.md`（SHA256 `25e6ff3fc46e49e70a9376fd4367ee761199207145083b378f7e3ecba506420c`）。边界：仅本机该 PS 5.1 版本/Junction 实测；SymbolicLink 仍因权限 SKIP，其他 reparse 类型未实测。
- **原检查顺序不算显式保证 → 脚本显式遍历加固**：原 `Get-Manifest` 只检查枚举到的文件、不检查子目录重解析点（本机 5.1 下会静默跳过 Junction 而非 fail-closed）；备份先创建备份目录/目标目录再读源清单；`Copy-TreeNoDelete` 先建目标目录再枚举。修订：
  - `Backup-SaveDirectory.ps1`（379 行、纯 ASCII、SHA256 `84fc16da85111c3cd6fc39a5a5131624e7217c52230cd48e312195e3e662f5e1`）与 `Restore-SaveDirectory.ps1`（542 行、纯 ASCII、SHA256 `8ad32fe8e84084b803c560bccdc23a944c6f1126f64c060ecc66d4b987bbb9db`）均新增 `Get-SafeTree`：**不使用 `Get-ChildItem -Recurse`**，改用 `Stack` 显式逐层遍历；对每个子项在压栈/读取/复制**之前**检查 `ReparsePoint`，命中立即抛错 `reparse point ... encountered in directory tree; refusing to follow, read, copy, modify, or delete it: <path>`；`Get-Manifest`、`Get-DirectoryList`、`Copy-TreeNoDelete` 全部改用。
  - 备份在创建任何备份根/目标目录之前先完成 `Get-Manifest`+`Get-DirectoryList` 源树遍历校验；`Copy-TreeNoDelete` 在创建目标目录前先完成整树校验；恢复目标/备份 payload/安全包前置校验与恢复后校验全部复用该遍历；`SafetyRoot` 必填、dry-run 零修改、EXTRA 警告、pre-restore 安全包、回滚指令、恢复后实测 SHA256 清单与全一致才报 `RESTORE_VERIFIED_IDENTICAL` 均保留。
- **新增子目录 Junction 模拟测试**：`Test-Scripts-Simulation.ps1`（449 行、纯 ASCII、SHA256 `a41297bc3de85919997bf2583139ca0c2a77a9a7980fe1d2661060d41916cc7b`）新增 T24（备份源树内子目录 Junction 拒绝，8 断言）与 T25（恢复目标树内子目录 Junction 拒绝，5 断言）；验证拒绝输出含 `linked_external`、未列出/复制外部文件名、未创建备份根/目标目录或安全目录、外部与源/目标内容哈希/数量不变、Junction 链接保留且仍为 `ReparsePoint`、T24 链接仍可解析到外部目录；清理先非递归删除 4 条测试链接再删临时根并写日志。
- **模拟测试最终结果**：`SIMULATION_TEST_PASS count=73`（**73 PASS / 0 FAIL / 1 SKIP**，退出码 0）；唯一 SKIP 仍为 T22 SymbolicLink（本机权限不足未实测），不计 PASS；日志 `tests/reports/m1-c-2/script-simulation-log.txt`（253 行，SHA256 `88b9b257b3163291ec3ae7646b0cb2a829349b29791446d64cbebb9472b00049`）；仅在 `%TEMP%\PlotExpansion-M1C2-ScriptTest-<GUID>` 独立目录运行并清理，**真实存档从未访问/备份/恢复**。
- **手册 r3**：`docs/plans/m1-c-2-test-manual.md`（454 行，SHA256 `e8c2698155c1f1317fd7d2353972721f2bf19b93678172ae4914ca240e3415ea`；仍 33 用例×8 要素、不含 M1-C-3；`garsbary`/`C:\Users\` 0 命中）。新增 §0 第 10 条：目录树内部任何重解析点（含子目录 Junction）立即拒绝、不跟随/不读取/不复制/不修改/不删除；脚本不用 `Get-ChildItem -Recurse`；备份先源树校验再创建备份目录；遇拒绝停查链接来源，不手动删/跟随。头部状态同步 rev8。
- **文档与记录同步**：`docs/plans/m1-c-implementation-plan.md` 更新 **rev8**（新增 §0.5，更新头部/§2.7/§5.3 当前状态）；`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`tests/test-log.md`、`tests/reports/m1-c-2/{preparation-report.md,baseline-check.txt}` 同步 r3；准备报告新增 §0.1，更新脚本/测试数字、哈希、T24/T25、r3 diff 与结论。
- **明确未做**：未修改任何已验收 `.cs`、测试 C#、工程配置或 `src/.../manifest.xml`（`git diff 4774775 -- src tests/PlotExpansion.Tests` 为空）；未部署、未启动游戏、未访问/备份/恢复/修改真实存档、未修改自动保存/Steam 云同步设置、未运行 `mod-scan`、未执行任何实机用例、未执行 M1-C-3、未进入 M2。
- **四态口径**：小D准备包 r3 修订完成并提交=**是**；ChatGPT 对 r3 的审查=**待审查**；创作者对 M1-C-1 正式验收=**已通过（2026-12-26，未实机）**，对 M1-C-2 执行授权=**未授权**；游戏实机验证=**否**。

---

## [0.1.0 · M1 · docs + tools · m1-c-2-prep-review-r2] · 2026-12-26 · M1-C-2 准备包审查修订 r2：唯一候选 DLL、根重解析点拒绝、SafetyRoot 必填、手册去本机路径、60 PASS/1 SKIP（仅脚本/候选包/文档；未改代码；未部署；未获执行授权）

> 状态：**M1-C-1 已通过 ChatGPT 代码审查与创作者正式验收（未实机）**；M1-C-2 准备包完成审查修订 r2，**仍处于准备/审查阶段且未获正式执行授权**；本条目不构成执行授权。

- **候选 DLL 哈希调查与唯一候选**：旧报告 `fbb7d911...`（`5e102d0` 报告）与 `a7b88441...`（`4774775` 报告）的构建日志时间均早于对应提交（13:02:35 < 13:04:14；13:30:13 < 13:32:29），命令未固定 `SourceRevisionId`/未关闭 SourceLink，旧 DLL/PDB/元数据缺失无法复现（证据缺口明确记录）；r1 候选 `d0f8ec84...` 实测依赖构建时文档 HEAD（SourceLink 写 `3eddbe7`，HEAD 变 `c46159c` 后同命令得 `3fd10ad8...`），作废。**唯一候选改定 `deploy/m1-c-2/PlotExpansion.dll` 107,008 字节 SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`**：构建命令 `-p:SkipModInstall=true -p:Deterministic=true -p:EnableSourceLink=false -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6`；`AssemblyVersion/FileVersion=1.0.0.0`、`InformationalVersion=1.0.0+4774775...`，DLL/PDB 无文档 HEAD/SourceLink 残留，同路径连续两次重建哈希一致，0 警告 0 错误；`git diff 4774775 -- src tests/PlotExpansion.Tests` 为空。DLL 内嵌本机 PDB 路径，必须使用 Git 提交的候选二进制，不得现场重编译替代。调查详见 `tests/reports/m1-c-2/dll-hash-investigation.md`；更新包内 `PlotExpansion.dll`/`build-mod.txt`/`PACKAGE-INFO.md`/`MOD-SCAN.md`/`FILES.txt`/`SHA256SUMS.txt` 并 `sha256sum -c` 全 OK。
- **备份/恢复脚本加固（纯 ASCII，兼容 Windows PowerShell 5.1；仍完全不使用 `robocopy`/`/MIR`）**：
  - `Backup-SaveDirectory.ps1`（348 行，SHA256 `9235d910...`）：读取源前检查 `SourceDir` 根属性及已有 `BackupRoot` 根属性，若为 Junction/SymbolicLink/其他 ReparsePoint 即 `Fail` 并明确输出 `source/backup root directory is a reparse point ... refusing to follow, read, modify, or delete it`，不跟随/不修改/不删除链接；树内部重解析点拒绝保留。
  - `Restore-SaveDirectory.ps1`（509 行，SHA256 `15400c9e...`）：`-SafetyRoot` 改为 **Mandatory 必填**（无默认目录）；读取/改动前拒绝 `BackupDir`、`TargetDir`、已有 `SafetyRoot`、`payload` 根重解析点；`EXTRA` 清单输出总数并新增 `WARNING: ... not present in the backup.` 与设置 `-AllowRemoveExtraTargetFiles` 时 `WILL BE DELETED` 明确警告，实际删除前再次警告；dry-run 零修改、pre-restore 安全包在任何目标修改前创建并校验、失败输出 `RESTORE_FAILED` 与 `RECOVERY:` 回滚命令、恢复后重新生成实测 `restore_<时间戳>_verified_SHA256SUMS.txt` 并逐文件/大小/SHA256/目录集合比对，只有完全一致才输出 `RESTORE_VERIFIED_IDENTICAL`；审查意见四 7 点逐项复核见准备报告 E 节。
  - `Test-Scripts-Simulation.ps1`（401 行，SHA256 `3ec43e5a...`）：新增 `-NonInteractive`、T20（Junction 备份源根拒绝，4 断言）、T21（Junction 恢复目标根拒绝，4 断言）、T22（SymbolicLink 条件测试：本机因 `Administrator privilege required` 无法创建而 `TEST_SKIP`，不计 PASS）、T23（省略必填 SafetyRoot 拒绝，2 断言）；清理先非递归删除测试 Junction 再删临时根并写入日志。
- **模拟测试最终结果**：`SIMULATION_TEST_PASS count=60`（**60 PASS / 0 FAIL**，退出码 0）+ **1 SKIP（T22 SymbolicLink）**；T20/T21 验证拒绝后真实目标目录全部文件哈希/大小未变、Junction 链接本身保留 `ReparsePoint`、未创建备份/安全目录；仅在 `%TEMP%\PlotExpansion-M1C2-ScriptTest-<GUID>` 独立虚构目录运行，真实存档从未访问。日志 `tests/reports/m1-c-2/script-simulation-log.txt`（209 行，SHA256 `4f4f9645...`）。**兼容性限制已如实记录：Junction 已实测；SymbolicLink 因系统权限未实测；其他 reparse 类型未构造实测，仅依赖 `FileAttributes.ReparsePoint` 判断。**
- **测试手册 r2**：`docs/plans/m1-c-2-test-manual.md`（453 行，SHA256 `f26aec6a...`；33 用例×8 要素，不含 M1-C-3）。移除全部本机绝对路径/用户名（`garsbary` 与 `C:\Users\` 0 命中），命令改用 `<你电脑上选择的...>` 占位符；新增 §0.8 路径选择与执行前逐字核对、§0.9 根目录重解析点说明；P-04/P-08/T-C-35 改为两步 dry-run+执行、`SafetyRoot` 必填、`EXTRA` 清单核对与删除警告；候选哈希改 `033b4a72...`。
- **文档与记录**：方案更新为 **rev7**（新增 §0.4，更新 §2.7/P-04/P-05/P-08）；`PROJECT-HANDOFF.md`、`HANDOFF-小D.md`、`CHANGELOG.md`、`tests/test-log.md`、`tests/reports/m1-c-2/{preparation-report.md,dll-hash-investigation.md,baseline-check.txt,build-mod.txt,script-simulation-log.txt}` 与旧报告顶注同步；旧 `m1-c-2-preparation`（r1）条目标注为历史。
- **明确未做**：未修改任何已验收 `.cs`、测试 C#、工程配置或 `src/.../manifest.xml`；未部署、未启动游戏、未访问/操作真实存档、未执行真实备份/恢复、未修改自动保存或 Steam 云同步设置、未运行 `mod-scan`、未执行实机用例、未执行 M1-C-3、未进入 M2。
- **四态口径**：小D准备包 r2 修订完成并提交=**是**；ChatGPT 对 r2 的审查=**待审查**；创作者对 M1-C-1 正式验收=**已通过（2026-12-26）**，对 M1-C-2 执行授权=**未授权**；游戏实机验证=**否**。

---

## [0.1.0 · M1 · docs + tools · m1-c-2-preparation] · 2026-12-26 · M1-C-1 正式验收确认与 M1-C-2 准备包（仅准备材料/脚本/文档；未改已验收代码；未部署、未启动游戏、未接触真实存档；M1-C-2 未获正式执行授权）

> **历史条目（r1 准备包，已被顶部 `m1-c-2-prep-review-r2` 取代）**：当时候选 DLL 为 `d0f8ec84...`、模拟测试 50 断言；r2 已改定唯一候选 `033b4a72...`、脚本根目录重解析点拒绝与 SafetyRoot 必填、模拟测试 60 PASS/1 SKIP，详见顶部条目与调查记录。

> 状态：**M1-C-1 已通过 ChatGPT 代码审查与创作者正式验收（未实机）**；M1-C-2 处于**准备阶段**且**尚未获得正式执行授权**；本条目不构成 M1-C-2 执行授权。

- **基线与验收口径更正**：已验收 M1-C-1 代码基线 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）；文档同步基线 `3eddbe7d346ba1cf16295d5d48159eb3470980f5`（`3eddbe7`）发生在创作者正式验收之前，其“创作者验收待决定”已在方案 rev6、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md` 与本文件更正为“创作者已于 2026-12-26 正式验收 M1-C-1”。**M1-C-1 未实机验证，不代表 M1-C 整体完成。** `4774775` 后 `src/` 与 `tests/PlotExpansion.Tests` 无代码变化（`3ea165a`、`3eddbe7` 均为文档提交）；`manifest.xml` 版本仍 `0.1.0`（SHA256 `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b`）；游戏内当前部署仍为 M0 DLL（SHA256 `81e6524e...`）。
- **候选部署包 `deploy/m1-c-2/`**：`PlotExpansion.dll`（107,008 字节，SHA256 `d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268`；使用 `-p:SkipModInstall=true -p:Deterministic=true -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 固定验收提交重建，0 警告 0 错误，多次重建哈希一致；不随包额外依赖 DLL）、`manifest.xml`、`build-mod.txt`、`PACKAGE-INFO.md`、`MOD-SCAN.md`、`FILES.txt`、`SHA256SUMS.txt`。说明：直接在当前 HEAD 构建会把 HEAD 文档提交写入 `InformationalVersion`（哈希 `7dafbdd7...`）；M1-C-1 报告旧记录 `a7b88441...` 本轮未复现，已列为待审查确认事项。`mod-scan plot_expansion` **未执行**（准备阶段禁止启动游戏），`MOD-SCAN.md` 记录静态预检结果与待执行步骤。
- **备份/恢复脚本 `scripts/m1-c-2/`（纯 ASCII，兼容 Windows PowerShell 5.1；完全不使用 `robocopy` 或 `/MIR`）**：
  - `Backup-SaveDirectory.ps1`：默认/生产模式只接受精确存档路径，校验 `saves_index.es3` 与 `save_*.es3` 标记、游戏进程关闭、备份根目录在源目录和 Git 仓库之外且非源祖先、拒绝覆盖已有备份；非删除逐文件复制到 `payload/`，生成 `SHA256SUMS.txt`/`DIRECTORIES.txt`/`backup-info.json` 并比对源目录前后与备份清单，校验失败退出码 1 输出 `BACKUP_FAILED`，成功才输出 `VERIFIED_IDENTICAL`/`BACKUP_SUCCESS`。
  - `Restore-SaveDirectory.ps1`：默认 **dry-run** 不改文件；生产模式校验精确目标路径、进程关闭、路径隔离（含备份不在仓库内）、清单格式与相对路径安全（拒绝 `..`/盘符/重复项）及备份 payload 哈希一致后才允许继续；`-ExecuteRestore` 前先创建并验证 pre-restore 安全包；额外文件须显式 `-AllowRemoveExtraTargetFiles` 才逐个删除并记日志（空目录仅非递归清理）；恢复后生成目标 SHA256 清单文件（写入 `SafetyRoot`）并与备份逐文件大小/SHA256 及目录集合比对，完全一致才输出 `RESTORE_VERIFIED_IDENTICAL`；失败输出 `RESTORE_FAILED` 与安全包回滚命令，绝不把部分恢复说成成功。
  - `Test-Scripts-Simulation.ps1`：仅在 `%TEMP%\PlotExpansion-M1C2-ScriptTest-<guid>` 下模拟 T1–T19（非标准源拒绝、仓库内/源内路径拒绝、缺标记拒绝、进程占用拒绝、备份成功与源不变、拒绝覆盖、非标准目标拒绝、dry-run 零改动、额外文件无开关拒绝、安全包恢复与额外文件清理、篡改备份拦截、进程拒绝、安全包回滚恢复、重复恢复、仓库内备份源拒绝、路径穿越拦截），**50 条断言全部 PASS**（`SIMULATION_TEST_PASS count=50`），结束后自动清理临时根目录；日志 `tests/reports/m1-c-2/script-simulation-log.txt`。**未对真实存档执行任何备份、恢复或访问。**
- **实机测试手册 `docs/plans/m1-c-2-test-manual.md`**：33 个用例（T-C-01～T-C-31、可选 T-C-34、收尾 T-C-35），每个含编号/前提/操作步骤/预期结果/PASS 条件/FAIL 条件/对存档影响/失败安全处置 8 项；附 P-01～P-09 前置流程与 21 按钮精确位置标签表；明确 F9 `TrySave`/强制重置/坏档注入只写内存 `modData`、游戏自身保存才落盘；不含 M1-C-3 的 T-C-32/T-C-33。方案 §2.7/§5.2 同步改为脚本备份恢复流程并停用裸 `robocopy` 示例。
- **其他文档**：`docs/plans/m1-c-implementation-plan.md` 更新为 **rev6**（新增 §0.3、改写 §2.7 与 P-04/P-05/P-08）；两份交接文档更新正式验收与准备状态；`tests/test-log.md` 新增第五节（仅准备记录，实机项全部“未验证”）；旧 `tests/reports/m1-c/report.md` 顶部加注后续候选包哈希说明；准备报告 `tests/reports/m1-c-2/preparation-report.md`（A–J）。
- **明确未做**：未修改任何已验收 `.cs`、离线测试 C# 代码、工程配置或 `manifest.xml`；未修改游戏自动保存设置或 Steam 云同步设置；未执行真实存档备份/恢复；未启动游戏或部署 DLL。M1-C-3 未执行；M2 未开始。
- **四态口径**：小D准备材料完成并提交=**是**；ChatGPT 对准备包的审查=**待审查**（对 M1-C-1 代码的审查此前已通过）；创作者对 M1-C-1 正式验收=**已通过（2026-12-26）**，对 M1-C-2 准备包的确认与执行授权=**待决定/未授权**；游戏实机验证=**否**。

---

## [0.1.0 · M1 · docs · m1-c-1-review-r5-docs-rev5] · 2026-12-26

> 历史条目（rev5 文档同步时点，早于创作者正式验收）；M1-C-1 后续已通过创作者正式验收、M1-C-2 进入准备阶段，见顶部 `m1-c-2-preparation` 条目。 · M1-C-1 第二轮审查后纯文档修订：记录 R5 测试模式门禁代码审查通过、补齐 R6 文档同步（纯文档；代码基线仍 `4774775`；待 ChatGPT 检查文档与创作者验收；未改代码/未编译/未实机）

- **第二轮审查结果（2026-12-26）**：ChatGPT 对代码基线 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）完成第二轮审查：**R5 测试模式门禁代码审查通过**（已独立检查 `TestModeGate.cs`、`LunStateService.cs`、`Main.cs`、`DebugPanel.cs` 关键调用路径；确认默认关闭、仅内存不持久化、15 秒双击人工启用、绑定当前存档对象/runID/slotId/令牌引用与代次、强制重置与坏档注入在实际写入路径独立复核、固定非法载荷限制、新增 41 条门禁测试、原 1120 条测试保留且总计 **1161 PASS / 0 FAIL**、两工程 **0 警告 0 错误**）。同时指出：上次提交/报告声称已完成 R6 文档同步，但实际文件未同步到最新提交（文档同步缺口）。本次 rev5 为**纯文档修订**，补齐并统一记录上述结果。
- **文档修订内容（未改代码）**：
  - `docs/plans/m1-c-implementation-plan.md` 更新为 **rev5**：新增 §0.2 记录第二轮审查结果、R5 门禁设计（默认关闭/仅内存不持久化/人工显式启用/唯一固定载荷 `{"schema":1,"favor":-1}`/会话变化与重置成功自动关闭/写前双层复核/拒绝零后端 `Set`）与代码审查通过；记录 1161 PASS / 0 FAIL、两工程 0 警告 0 错误；明确 `Main.TryWriteRawForTest` 与真实 F9 面板交互尚待实机验证；统一全篇状态口径并清理“待 ChatGPT 复审”等旧状态。
  - `docs/PROJECT-HANDOFF.md`：最新代码基线完整 SHA 保持 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）；记录离线 1161 PASS / 0 FAIL；明确 **R5 代码审查通过**（仅针对代码，不等于创作者验收通过）；**创作者验收待决定**；**M1-C-2 部署/实机仍未获授权**；更新顶部状态、阶段表、四态对照、风险、来源与 §11 修订记录。
  - `docs/HANDOFF-小D.md`：记录本次修订提交与文件变化范围（仅文档）、`TestModeGate` 门禁实现与测试证据（含 41 条新增/1161 总 PASS/0 FAIL）、第二轮审查结果、R6 文档同步补齐；明确 `Main.TryWriteRawForTest` 与真实 F9 交互尚未实机验证；更新 §2、§3.6、§5、§10.1、§11、§13、§14。
  - 本 `CHANGELOG.md` 追加本条；文档同步提交 SHA 见 Git 历史。
- **明确未改**：`src/` 下任何 `.cs`、`tests/`、工程配置、`manifest.xml`（仍 `0.1.0`）或游戏文件；**未编译、未运行测试、未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存**；代码基线仍为 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`）。
- **状态口径（四态区分）**：小D报告/文档完成并提交（rev5 文档同步）=**是**；ChatGPT 对代码的 **R5 测试模式门禁代码审查=通过**；R6 文档同步=已由本次 rev5 补齐、**待 ChatGPT 检查文档**；**创作者验收=待决定（不得写成验收通过；2026-12-26 批准编码不等于验收）**；**游戏实机验证=否**（离线 1161 PASS 不等于实机通过；`Main`/真实 F9 交互、磁盘持久化、生命周期钩子尚未实机验证）。**M1-C-2 仍未获部署/实机授权；M1-C-3 只读探查仅设计获准、执行须另行批准；M2 及后续未开始、禁止提前开发；本轮完成后立即停止。**

---

## [0.1.0 · M1 · code + docs · m1-c-1-review-r5-r6] · 2026-12-26 · M1-C-1 第一轮审查修订：R5 默认关闭测试模式门禁与固定载荷、R6 方案统一 rev4（代码+文档；修订提交 `4774775`；待 ChatGPT 复审与创作者验收；未部署、未实机）

> 历史条目（第一轮审查修订时点状态）；第二轮审查结果（R5 代码审查通过、R6 文档同步由 rev5 补齐）见顶部 `m1-c-1-review-r5-docs-rev5` 条目。

- **审查与基线**：初版 `5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，离线 1120 PASS / 0 FAIL）经 ChatGPT 第一轮代码审查结论“**暂不通过**”，要求在 M1-C-1 范围内修订 **R5**（破坏性 F9 操作缺真正测试模式门禁）与 **R6**（M1-C 方案/交接文档版本与状态相互矛盾）。修订提交 `4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，`fix(M1-C-1): gate destructive F9 writes behind opt-in test mode and fixed payload`）。前序代码基线 `fe04d4f`（M1-B-3 已审查+验收，未实机）。未改 `TryForceReset` 既定状态语义、R1/R2 快照格式与已验收的 M1-B 规则。
- **R5 新增/修改（代码）**：
  - 新增 `src/PlotExpansion/Core/TestModeGate.cs`（纯 C#，无游戏依赖）：默认关闭、仅内存不持久化，`Main.OnEnable` 每次新建；`ApprovedBadPayload="{\"schema\":1,\"favor\":-1}"` 为唯一批准固定非法载荷，`IsApprovedPayload` 逐字符 Ordinal 相等（null/空串/空白/其他 JSON/改序/增删字符均拒绝）；`TryEnable(store, runId, slotId, token, out error)` 绑定当前 `PlayerStore` 引用、runID、slotId、令牌引用与代次；`TryAuthorize` 任一不一致自动 `Disable()` 并拒绝；`TryAuthorizeTestWrite` 先门禁后固定载荷；`Disable()` 幂等；拒绝原因常量 `ReasonDisabled`/`ReasonInvalidTarget`/`ReasonSessionChanged`/`ReasonPayloadRejected`。防误启用方案：无法可靠区分正式存档与测试副本，故默认关闭、人工显式两击启用（仅测试副本流程），会话变化/重新读取/新游戏/重置成功换发令牌/停用/Shutdown 自动关闭。
  - `src/PlotExpansion/LunStateService.cs`：构造新增必填 `TestModeGate`（null 抛 `ArgumentNullException`，fail-closed）；新增 `TryEnableTestMode/DisableTestMode/IsTestModeEnabled`；`OnGameLoadedNormal`/`OnNewGameStarted`/`TryForceReset` 成功后（`guard.BeginSession` 后）/`Shutdown` 自动关闭门禁并记日志；`TryForceReset` 在 `TryPrepareWriteAccess` 后、任何读写前 `testModeGate.TryAuthorize` 复核，默认关闭或失效返回 `error="测试模式门禁拒绝：..."`、**零后端调用**（`Has/Get/Set` 均 0）、字段/令牌不变。
  - `src/PlotExpansion/Core/PanelActionConfirm.cs`：`F9ConfirmAction` 新增 `EnableTestMode = 4`。
  - `src/PlotExpansion/DebugPanel.cs`：测试分类新增“启用测试模式（仅测试副本，默认关闭；两次点击确认）”“关闭测试模式（立即生效）”（共 21 按钮）；`ForceReset`/`InjectBadAndReread` 在武装前与第二次点击执行前检查 `service.IsTestModeEnabled(token)`，默认拒绝；`EnableTestMode` 两击确认调用 `TryEnableTestMode`；`DisableTestMode` 直接关闭并取消确认；状态打印增加 `IsTestModeEnabled` 行；坏档注入仅使用 `TestModeGate.ApprovedBadPayload` 常量，无任意原始字符串输入。
  - `src/PlotExpansion/Main.cs`：新增 `testModeGate`，`EnsureStateService` 每次新建 `TestModeGate` 传入服务，`OnDisable` 清空；`TryWriteRawForTest` 独立复核门禁：服务/门禁存在且 `IsActive` → `PlayerStore.HasInstance` → 后端非 null → `store`/`token` 非 null → `TryAuthorizeTestWrite(store, runId, slotId, token, raw, out gateError)` → `Status==Loaded` → 才写常量 `ApprovedBadPayload`；任一拒绝不调用 `Set`。
- **测试与构建（小D自测）**：`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` 新增 `Core/TestModeGate.cs` 链接；`Program.cs` 的 `ServiceContext` 注入 `TestModeGate`，既有 S-70–S-89 共 37 处夹具显式启用门禁（**未改断言**；除 S-06 外原 919 条未改），新增第 26 组 `TestTestModeGate`（S-110–S-121，**41 条**：默认关闭拒绝、显式启用允许、状态/令牌/会话变化不满足拒绝并自动关闭、固定载荷唯一性、服务启用/重置/重读/新游戏/Shutdown 自动关闭、拒绝零后端 `Set`、构造 null 门禁 fail-closed）；离线测试 **1161 PASS / FAIL 0**（原 1120 保留 + 新增 41）、退出码 0；MOD 工程与测试工程编译 **0 警告 0 错误**（原始输出 `tests/reports/m1-c/{report.md,build-mod.txt,build-tests.txt,test-output.txt}`；`test-output.txt` 1376 行）。
- **R6 文档统一（rev4）**：`docs/plans/m1-c-implementation-plan.md` 统一为 **rev4**，清理“rev3/待决定/R2 未采纳/待审查/19 按钮/仅计划”等旧口径（历史记录段保留原样）；同步 `docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`（含新增 §3.6.1a `TestModeGate` 说明、§3.6.2 门禁方法、§3.6.3 21 按钮、§3.6.4 `TryWriteRawForTest` 独立复核、§3.6.5 1161 条证据、§10.1 修订记录）与本 `CHANGELOG.md`（文档同步提交 SHA 见 Git 历史）。
- **明确未改**：`LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`PlotExpansion.csproj`、`manifest.xml`（版本仍 `0.1.0`）、游戏文件、真实存档；D-61 与购买/检测规则仍未进入代码；M2 未开始。
- **状态口径（四态区分）**：小D报告完成并提交（修订）=**是**；ChatGPT 第一轮审查（初版 `5e102d0`）=**暂不通过**，修订 `4774775` 复审=**未**；创作者验收=**未**（2026-12-26 批准 M1-C-1 编码不等于验收）；游戏实机验证=**否**（未部署、未启动游戏、未接触真实存档、未订阅夜切钩子、未实现自动保存）。**M1-C-2 部署/实机尚未获授权；M1-C-3 只读探查仅设计获准、执行须另行批准；本轮完成后立即停止，等待第二轮审查。**

---

## [0.1.0 · M1 · code + docs · m1-c-1] · 2026-12-26 · M1-C-1 实施：F9 M1 调试面板、受控强制重置、只读 RawTextPresence、确认状态机与 Dirty 重读确认（代码+离线测试已提交；待 ChatGPT 审查与创作者验收；未部署、未实机）

- **授权与决定记录**：创作者 2026-12-26 明确批准 **M1-C-1 开始编码**（仅覆盖 M1-C-1，完成后立即停止）；同日裁定 **D-C-3** 确认窗口统一 15 秒、**D-C-4** 实机测试前关闭自动保存并暂停 Steam 云同步、**D-C-5** 创作者亲自操作实机（ChatGPT 提供逐步清单，小D负责代码与报告）、**D-C-6** 规则自检只检查当前已验收代码中的规则（不含 D-61）、**D-C-7** 坏档注入只提供一个固定非法数据载荷按钮、**D-C-8** 版本号保持 `0.1.0`；**R2 双段内存状态快照正式采纳**（存储原始 JSON 与当前内存状态 JSON 分段记录；内存状态序列化失败必须拒绝重置）。`docs/plans/m1-c-implementation-plan.md` 更新为 **rev4** 原样记录。
- **代码提交**：`5e102d08fc310e4b7e2d42e94aee56d7c4f392b5`（`5e102d0`，`feat(M1-C-1): add M1 F9 panel, controlled force reset, and dirty reread confirm with offline tests`）。
- **修改/新增文件**：
  - 新增 `src/PlotExpansion/Core/PanelActionConfirm.cs`：`F9ConfirmAction`、`F9EntryToken.TryResolveEntryToken`（服务未活动/无令牌拒绝且不输出令牌）、`F9ConfirmState`（15 秒窗口、绑定令牌引用/代次/runID/slotId/store 引用/UTC 时间、`TryArm/TryConfirm/Cancel`、失败即解除、成功一次性消费不缓存）。
  - `src/PlotExpansion/LunStateService.cs`：新增 `PreResetSnapshotKey`、`PreResetSnapshotPrefix`、`LunRawTextPresence { Unknown, KeyAbsent, ValueNull, ValueString }` 与只读 `RawTextPresence`（构造/读档/新游戏/保存/强制重置/停用全路径维护）；新增受控 `TryForceReset(SaveSessionToken, out string replacedRawText, out string error)`：仅 `Loaded`/`BadLocked`，入口前置同 `TrySave`；默认 JSON 经 `LunStateCodec` 校验并反序列化为独立提交对象；`Loaded` 时序列化当前内存状态（失败立即拒绝、无存储写入），`BadLocked` 记 `not_applicable`；`Unknown` 时只读重试 `Has/Get` 确认三态（异常即拒绝、不改字段）；双段快照写入快照键并读回逐字符校验（失败拒绝、不写状态键）；两段取证日志；写前再校验令牌；写状态键默认 JSON；成功才换发新令牌并更新 `Loaded/defaultJson/ValueString/Dirty=false/LoadError=null`；任一失败保持原状态/原文信息/锁定/`Dirty`/令牌不变；不向外抛异常；成功口径限于“写入当前存档对象内存 modData，待游戏保存流程落盘（未验证磁盘持久化）”。
  - `src/PlotExpansion/DebugPanel.cs`：重写为 M1 面板（id `m1`、标题 `Plot Expansion · M1`、四分类 状态/修改/存档/测试，19 按钮）；`AddDebugPanel` 返回 false 时不注册任何按钮；所有按钮入口校验 + 每次点击重读 `CurrentToken` + try/catch + 其他按钮取消确认；状态与完整字段/派生值打印；修改按钮（好感/成瘾/越界/分线/晋升机会）；保存状态、从当前存档对象内存重新读取（`Dirty=false` 直接、`Dirty=true` 同按钮限时两次点击确认并明确警告放弃未保存修改）、打印存储原文与长度（按四态）、强制重置（两次点击确认）；规则自检（30 项，注明 M1-A rev2 口径不含 D-61/真实 ID）、旧会话令牌写入测试、固定载荷注入坏档并重新读取。
  - `src/PlotExpansion/Main.cs`：`OnEnable` 先创建状态服务再创建/注册面板；新增受控测试写入委托 `TryWriteRawForTest`（`PlayerStore.HasInstance` 门控 + 同一 `ModHelperSaveBackend` 写固定载荷，不修改服务状态）；`OnDisable` 保持先 `Shutdown` 再退订再卸载面板；仍仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`，**不订阅 `OnHandlingNightlyServicesLate`、不启用自动保存**。
  - `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`：仅新增 `Core/PanelActionConfirm.cs` 编译链接。
  - `tests/PlotExpansion.Tests/Program.cs`：扩展 `FakeSaveBackend`（按 key 注入 `Has/Get/Set` 异常、`GetOverrides`、`Calls`/`SetHistory`、`PokeMemory`）；新增第 23 组 `TestServiceForceReset`（S-70–S-89，140 条）、第 24 组 `TestPanelActionConfirmState`（S-90–S-97，30 条）、第 25 组 `TestDirtyRereadMemorySemantics`（S-100–S-105，30 条）；**原 920 条保留 PASS，仅 S-06 因新增经批准的唯一受控 `TryForceReset` 由“无公开重置入口”更新为“唯一 reset/force 公开入口为 `TryForceReset` 且签名精确、无其他重置类入口”**。
  - 新增 `tests/reports/m1-c/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`。
- **验证结果（小D自测）**：MOD 工程与测试工程编译 **0 警告 0 错误**；离线测试 **1120 PASS / FAIL 0**（原 920：401 + A 286 + G 102 + S 131；新增 200）、退出码 0。
- **明确未改**：`LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`PlotExpansion.csproj`、`manifest.xml`（版本仍 `0.1.0`）、游戏文件、真实存档；D-61 与 2026-12-25 购买/检测规则仍未进入代码；M2 未开始。
- **状态口径（必须区分）**：小D报告完成并提交=是；ChatGPT 代码审查通过=**否（待审查）**；创作者验收通过=**否（待审查后验收；2026-12-26 批准编码不等于验收）**；游戏实机验证通过=**否**（未部署、未启动游戏、未接触存档、未订阅夜切钩子、未实现自动保存）。**M1-C-2 部署/实机尚未获授权；M1-C-3 只读探查仅设计获准。**
- **同步文档**：`docs/plans/m1-c-implementation-plan.md`（rev4）、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、本 `CHANGELOG.md`（文档同步提交 SHA 见 Git 历史）。

---

## [0.1.0 · M1 · docs · m1-c-plan-rev3] · 2026-12-26 · M1-C 方案 rev3：按审查意见 R1–R4 修订（原始 JSON 可用性与重试、双段内存快照、S-105 修正；纯文档；非编码授权；未编码/部署/实机）

- **基线**：代码基线 `fe04d4f`；文档基线 `eac55d3`（rev2 方案）。三项创作者决定**原样保留不变**：D-C-1=B（只读探查 `OnHandlingNightlyServicesLate`，暂不实现自动保存）、D-C-2=B（`Loaded` 与 `BadLocked` 均允许强制重置为默认状态 JSON）、Dirty 重新读取=B（同按钮限时连续两次点击确认，明确放弃未保存修改）。
- **方案修订**：`docs/plans/m1-c-implementation-plan.md`（rev3）：
  - **R1（审查明确要求）**：按 `fe04d4f` 的 `OnGameLoadedNormal()` 现状，`Has` 抛异常、`Get` 抛异常、`Get` 成功返回 `null`、非法字符串与外层 catch 均会进入 `BadLocked` 且 `RawText` 可能为 null，不能仅凭 `RawText==null` 判断原文可用性。修订 `TryForceReset`：建议在服务新增只读 `RawTextPresence` 四态（`Unknown`/`KeyAbsent`/`ValueNull`/`ValueString`）并在构造、`OnGameLoadedNormal`、`OnNewGameStarted`、`TrySave`、`TryForceReset`、`Shutdown` 全路径维护；`BadLocked` 且 `RawTextPresence=Unknown` 必须先只读重试 `Has/Get` 确认，确认键不存在或成功取得原值（含成功读到 `null`）才允许继续；重试仍失败拒绝并保持 `BadLocked`/`RawText`/`RawTextPresence=Unknown`/`LoadError`/`Dirty`/当前令牌不变、不写状态键；重试仅局部证据不提前改写字段；快照 payload 三态明确区分键不存在（`absent`）、键存在成功读到 null（`value_null`）、键存在为具体字符串（`value_string`，含空串）；快照写入+读回逐字符校验仍为强制前置。
  - **R2（小D技术建议，非创作者决定，待审查确认）**：`Loaded` 且 `Dirty=true` 强制重置前，快照明确分段同时记录存储原文段（三态 + UTF-8 Base64 原文）与当前内存状态经 `LunStateCodec.TrySerialize` 的 JSON（`present`/`not_applicable` + Base64），附 UTC 时间/原状态/`Dirty`/slot/runID/令牌代次；两段标签分明不混淆；若当前内存状态序列化失败则在写任何存储前拒绝重置，保持字段/`Dirty`/令牌不变。
  - **R3（审查明确要求）**：`OnGameLoadedNormal()` 为无参方法，不接收 `SaveSessionToken`；S-105 改为分别测试无存档对象调用、`Shutdown` 后调用、F9 重读入口无有效令牌拒绝（纯入口令牌解析 helper）及 null 令牌服务方法拒绝；失败路径不写存储、不建新会话/不改状态。
  - **R4（同步）**：同步 §0、§1、§2.2/§2.4/§2.8–§2.10、§3.1–§3.4/§3.6/§3.7/§3.9、§4 分批验收、§5.1（第 23 组 S-70–S-89、第 24 组 S-90–S-97、第 25 组 S-100–S-105 修正）、§5.3（T-C-05、T-C-23～T-C-28 等及实机可构造性说明）、§5.4、§6.1–§6.3、§7 限制、§8 来源、§9 状态；新增风险 R-23–R-26、小D建议 S-C-7–S-C-9；实机无法安全构造的读取异常/成功读到 null 由离线覆盖并须如实标注。
- **本轮权限边界**：仅修改 `docs/plans/m1-c-implementation-plan.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md` 注记、`CHANGELOG.md`；**未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件；未编译、未运行测试、未部署、未启动游戏、未读取或修改存档；未订阅夜切钩子；未开始 M1-C-1 编码**。
- **后续**：提交并推送文档，停止等待 ChatGPT 对 rev3 的审查；未经方案审查通过及创作者明确批准，不得开始 M1-C 编码；D-C-3～D-C-8 仍待创作者裁定。

---

## [0.1.0 · M1 · docs · m1-c-plan-rev2] · 2026-12-26 · M1-C 方案 rev2：记录创作者三项设计决定并修订只读探查/强制重置/Dirty 重读设计（纯文档；非编码授权；未编码/部署/实机）

- **创作者决定（原样记录于方案 §6.1）**：D-C-1：B——先对 `OnHandlingNightlyServicesLate` 做只读日志探查，暂不实现自动保存；探查结束后另行提交结果，由创作者决定是否加入自动保存。D-C-2：B——`Loaded` 和 `BadLocked` 两种状态均允许强制重置，重置目标为默认状态 JSON。Dirty 状态下重新读取：B——允许重新读取，但必须经过同一按钮限时连续两次点击确认，明确放弃未保存修改。
- **方案修订**：`docs/plans/m1-c-implementation-plan.md`（rev2；上一版基线 `5b719c1`，代码基线仍 `fe04d4f`）：
  - **D-C-1=B**：新增 M1-C-3 `OnHandlingNightlyServicesLate` 只读日志探查设计（§3.8）——只记录触发时间/日期/服务状态/`Dirty`/生命周期信息，不调用 `TrySave`、不修改任何 `modData`、不新增自动保存、不改变原版保存流程，区分正常结束一天与 Game Over 分支（依据随后 `Game Saved in Slot`/界面证据），探查后产出独立报告；自动保存未获批准、不实现；**本次仅批准方案中的只读探查设计，不批准现在开始订阅钩子或编写代码**。
  - **D-C-2=B**：修订 `TryForceReset` 契约（§3.3）：`Loaded` 与 `BadLocked` 均允许，`NotLoaded`/未活动/`Shutdown`/过期令牌/旧 store/旧 runID 拒绝；重置前强制记录快照（小D建议 `lun_state_v1_pre_reset_snapshot` 快照键写入 + `Get` 读回逐字符校验，**快照记录失败即拒绝重置**），日志记录 UTC 时间/原状态/存档身份/原原文与长度/操作结果；目标为经 `LunStateCodec` 生成的默认状态 JSON 独立提交对象；成功后经 `guard.BeginSession` 签发新令牌（旧令牌失效）、`Status=Loaded`、`Dirty=false`（内存提交语义）；失败不变量保持；更新 S-70–S-85、T-C-23–T-C-28。
  - **Dirty 重读=B**：修订 F9 按钮/服务契约（§3.2、§3.4、§3.7）：按钮只从当前 `PlayerStore.modData` 内存对象读取（不读磁盘）；`Dirty=false` 直接读取；`Dirty=true` 第一次仅进入限时确认并明确记录将放弃未保存修改，限时内同按钮第二次点击且令牌/存档对象/runID 绑定复核通过才执行；超时/点击其他按钮/令牌失效/换档/新游戏/重新加载/Shutdown 取消且不改状态/`Dirty`/存储；新增纯确认状态机建议 `Core/PanelActionConfirm.cs`（S-90–S-97）与内存重读语义组（S-100–S-105）、实机 T-C-11–T-C-18。
  - 同步相关章节：§0 结论摘要、§1 基线、§2 技术调查/风险（R-16–R-22）、§3 设计/日志口径/安全不变量、§4 分批 M1-C-1~M1-C-4 验收标准、§5 离线与实机场景清单（T-C-01～T-C-34）、§6 已定/待定事项（D-C-3～D-C-8 仍待创作者裁定）、§7 限制、§8 来源、§9 状态。
- **同步文档**：`CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md` 注记；**未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件；未编译、未运行测试、未部署、未启动游戏、未读取/修改存档；未开始 M1-C 编码；未订阅夜切钩子、未实现自动保存**。
- **后续**：待 ChatGPT 审查 rev2 方案与创作者批准；M1-C 编码须待方案审查通过且创作者明确批准，M1-C-3 执行须另行批准；D-C-3～D-C-8 待创作者裁定。

---

## [0.1.0 · M1 · docs · m1-c-plan] · 2026-12-26 · M1-C 实施前技术调查与详细实施方案（纯文档；待审查与创作者批准；未编码/部署/实机）

- **基线**：代码基线 `fe04d4f`（`fe04d4fc2d88f1966a800daee67aedbab427b8f7`），文档基线 `c1f537c`；M1-A rev2 与 M1-B-1/2/3 均已通过 ChatGPT 代码审查与创作者验收，**尚未游戏实机验证**；游戏内仍为 M0 版 DLL（7,680 字节，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`）；**M1-C 尚未开始，未获编码/部署/实机批准**；M2 及后续禁止提前开发。
- **新增文档**：`docs/plans/m1-c-implementation-plan.md`（M1-C 实施前技术调查报告 + 详细实施方案）：只读核查 F9 官方 API（`AddDebugPanel`/`AddDebugFunction` 仅无参 `Action` 按钮、最多 6 自定义分类、模组面板挂 Special 列、`RemoveDebugFunctions` 一并清面板、回调异常由官方捕获、`dev.txt` 启用条件）；现状 F9 缺口；`Main.cs`/`LunStateService.cs`/`ModHelperSaveBackend` 接线与持久化链路；生命周期顺序（读档 `OnGameLoadedNormal`、新游戏 `OnNewGameStarted`→`InitialSave`、结束一天 `OnHandlingNightlyServicesLate`→`BeginDay`→`SaveGame`、`OnDisable`）；`OnHandlingNightlyServicesLate` 专项调查（仅 `PlayerStore.EndNight` 触发，位于 `dayCounter++` 与 `SaveGame` 之前；game over 分支不 `SaveGame`；静态推断待实机，建议首批不启用自动保存、另列可选 M1-C-3）；独立测试存档目录与“整目录备份→仅测试新档→还原→SHA256 校验”流程；设计（F9 4 分类按钮、受控 `TryForceReset`、两击确认、日志口径、安全不变量）；分批 M1-C-1～M1-C-4 及验收标准；离线与实机场景 T-C-01～T-C-23；8 项待创作者决定事项（D-C-1～D-C-8）。
- **同步文档**：`CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`（§10.1 提示 + §11 记录）、`docs/HANDOFF-小D.md`（§10.1）、`docs/plans/m1-implementation-plan.md`（顶部注记）；**未修改任何 `.cs`、测试程序、工程配置、`manifest.xml` 或游戏文件**。
- **验证状态**：**仅文档调查与方案；未编译、未运行测试、未部署、未启动游戏、未接触存档**；方案与其中的实现细节/按钮/分批/测试均为小D技术建议，待 ChatGPT 审查与创作者批准；**批准前不得开始 M1-C 编码、部署或实机操作**。

---

## [0.1.0 · M1 · docs · m1-b-accepted] · 2026-12-26 · M1-B-3 通过代码审查与创作者验收；M1-B 全部完成并同步为 M1-C 做准备（纯文档）

- **状态记录**：M1-A rev2（`0b6ad2c`）ChatGPT 代码审查通过、创作者验收通过；M1-B-1（`1cfa80d`，离线 687 PASS / 0 FAIL）ChatGPT 代码审查通过、创作者验收通过；M1-B-2（`15056b7`，离线 789 PASS / 0 FAIL）ChatGPT 代码审查通过、创作者验收通过；**M1-B-3 最新提交 `fe04d4fc2d88f1966a800daee67aedbab427b8f7`（`fe04d4f`）于 2026-12-26 通过 ChatGPT 代码审查并由创作者正式验收通过**（离线测试 920 PASS / 0 FAIL；MOD 工程与测试工程均 0 警告 0 错误；报告 `tests/reports/m1-b-3/report.md`）。
- **阶段门禁**：M1-B 已完成代码实现、ChatGPT 代码审查与创作者验收，但**尚未进行游戏实机验证**（未部署、未启动游戏、未接触真实存档）；**M1-C 尚未开始，下一阶段为 F9 调试面板完善、部署和独立测试存档实机验证**；**M2 及后续仍未开始、禁止提前开发**；代码基线 `fe04d4f`。
- **修改文件（纯文档，未修改任何 `.cs`、测试程序、工程配置或游戏文件）**：`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`、`docs/plans/m1-implementation-plan.md`（仅更新已过时的阶段状态注记，不改变已确认技术方案与设计规则）、本 `CHANGELOG.md`。**未编译、未部署、未启动游戏、未接触存档。**
- **后续**：等待 ChatGPT 审查本次文档同步；M1-C 须经创作者批准/安排后再开始，不得自行开始编码或实机操作。

---

## [0.1.0 · M1 · code · m1-b-3-rev3] · 2026-12-25 · M1-B-3 三次审查修订：TryMutate 提交前复核会话/状态（防委托内生命周期变化与重入；离线编译 + 测试通过；未部署、未实机；等待审查验收）

- **状态记录**：M1-B-1（`1cfa80d`）与 M1-B-2（`15056b7`）**已由创作者验收**；M1-B-3（原提交 `7611fc7` + 修订 `d1a63bd` + 二次修订 `74598d3` + 本次三次修订 `fe04d4f`）**等待代码审查和创作者验收**；M1-C 尚未开始。
- **问题与修复**：按对 `74598d3` 的审查意见，外部 `Action<LunState> mutate` 委托执行期间可调用 `OnNewGameStarted`/`OnGameLoadedNormal`/`Shutdown` 或嵌套 `TryMutate`，原实现委托返回后直接提交外层 `commit`，可能覆盖新会话/新读档/内层已提交状态或破坏停用语义。修改 `src/PlotExpansion/LunStateService.cs`：保留独立提交对象引用隔离；在正式提交前调用 `TryVerifyCommitPreconditions` 复核——服务仍 `active`、当前 store 引用与开始时一致、当前 `runID` 与开始时一致、原令牌 `guard.TryValidate` 仍有效、状态仍 `Loaded` 且非 `BadLocked`、内部正式 `state` 仍与开始时捕获的原对象引用相同。任一失败返回 false、不提交外层 working、不修改当前状态/Dirty、不写存储并返回明确原因。重入语义：允许内层 `TryMutate` 正常提交；内层成功替换状态后外层被拒；内层失败未替换状态时外层可继续提交。未改 `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`Main.cs`。
- **测试**：`tests/PlotExpansion.Tests/Program.cs` 保留全部原有 914 条断言，新增第 22 组 `TestServiceMutateReentrancyAndLifecycleGuards`（S-60–S-65）6 条：委托内 `OnNewGameStarted`、`OnGameLoadedNormal`、`Shutdown`、嵌套 `TryMutate`（内层成功 / 内层失败）及正常提交路径。
- **验证结果**：MOD 与测试工程编译 **0 警告 0 错误**；离线测试 **PASS 920 / FAIL 0**（原 401 + A 286 + G 102 + S 131）；未部署、未启动游戏、未接触真实存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。
- **提交**：代码/测试/报告 `fe04d4fc2d88f1966a800daee67aedbab427b8f7`（`fe04d4f`）；文档同步提交 SHA 见 Git 历史。
- **后续**：待 ChatGPT 代码审查与创作者验收；通过后再由创作者决定是否进入 M1-C。

---

## [0.1.0 · M1 · code · m1-b-3-rev2] · 2026-12-25 · M1-B-3 二次审查修订：消除 TryMutate 提交对象引用泄漏（离线编译 + 测试通过；未部署、未实机；等待审查验收）

- **状态记录**：M1-B-1（`1cfa80d`）与 M1-B-2（`15056b7`）**已由创作者验收**；M1-B-3（原提交 `7611fc7` + 审查修订 `d1a63bd` + 本次二次修订 `74598d3`）**等待代码审查和创作者验收**；M1-C 尚未开始。
- **问题与修复**：按对 `d1a63bd` 的审查意见，`TryMutate` 原先在完整校验通过后直接执行 `state = working`；外部 `Action<LunState> mutate` 委托可保存传入的 `working` 引用（或其嵌套对象/集合引用），并在成功后继续修改正式状态，绕过完整校验与 `Dirty` 标记。修改 `src/PlotExpansion/LunStateService.cs`：保留克隆→委托修改→完整校验流程；校验通过后经 `LunStateCodec.TryDeserialize(validatedJson, ...)` **再创建独立提交对象**，再把该提交对象赋给正式 `state`；失败回滚、`Dirty`、日志与事务语义不变。未改 `LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`Main.cs`。
- **测试**：`tests/PlotExpansion.Tests/Program.cs` 保留全部原有 909 条断言，新增第 21 组 `TestServiceMutateReferenceLeak`（S-50–S-53）5 条：委托保存 `working` 与嵌套 `Visit`/`Opps`/`Opp`/`StashDeliveries`/`PendingReport` 引用；成功后经 `TryCopyState` 确认提交；继续修改这些引用后正式状态完全不变、`Dirty` 与存储写入次数符合预期；`TrySave` 写入提交对象内容；校验失败回滚路径同样隔离。
- **验证结果**：MOD 与测试工程编译 **0 警告 0 错误**；离线测试 **PASS 914 / FAIL 0**（原 401 + A 286 + G 102 + S 115）；未部署、未启动游戏、未接触真实存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。
- **提交**：代码/测试/报告 `74598d395473bdd510a175efc38d2cc74b027afd`（`74598d3`）；文档同步提交 SHA 见 Git 历史。
- **后续**：待 ChatGPT 代码审查与创作者验收；通过后再由创作者决定是否进入 M1-C。

---

## [0.1.0 · M1 · code · m1-b-3-rev] · 2026-12-25 · M1-B-3 审查修订：删除公开 State 属性，正式状态仅经 TryCopyState 副本读取 / TryMutate 修改（离线编译 + 测试通过；未部署、未实机；等待审查验收）

- **状态记录**：M1-B-1（`1cfa80d`）与 M1-B-2（`15056b7`）**已由创作者验收**；M1-B-3（原提交 `7611fc7` + 本次审查修订）**等待代码审查和验收**；M1-C 尚未开始。
- **修改文件**：`src/PlotExpansion/LunStateService.cs`（删除公开 `State` 属性；`state` 仅私有字段，外部只能经 `TryCopyState` 取得独立副本、经 `TryMutate` 修改；类注释同步）；`tests/PlotExpansion.Tests/Program.cs`（原测试中 38 处服务 `State` 读取改走 `ReadServiceState`→`TryCopyState` 副本；新增第 20 组 `TestServiceStateEncapsulation` 10 条 S-40–S-42）；`tests/reports/m1-b-3/`（报告与原始构建 / 测试输出更新为修订后结果）；`CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`。
- **未改**：`LunRules.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`Main.cs`、`DebugPanel.cs`、工程配置、`manifest.xml`；业务规则、生命周期钩子设计、持久化口径、自动保存均未变。
- **验证结果**：MOD 工程与测试工程编译均 **0 警告 0 错误**；离线测试 **PASS 909 / FAIL 0**（原 401 + A 286 + G 102 + S 110 + 新增第 20 组 10）；未部署、未启动游戏、未接触存档；真实存档、生命周期钩子与磁盘持久化仍未实机验证（M1-C）。
- **后续**：待 ChatGPT 代码审查与创作者验收；通过后再由创作者决定是否进入 M1-C。

---

## [0.1.0 · M1 · code · m1-b-3] · 2026-12-25 · M1-B-3 状态服务与生命周期接线（离线编译 + 测试通过；未部署、未实机；待审查验收）

- **范围**：M1-B 第三批（方案 §5.3、§5.4、§9 M1-B-3）；前序代码基线 `15056b7`（M1-B-2）。
- **修改文件**：新增 `src/PlotExpansion/LunStateService.cs`（`ISaveBackend`、`LunStateLoadStatus`、`LunStateService`：`OnGameLoadedNormal` / `OnNewGameStarted` / `IsTokenCurrent` / `TryCopyState` / 事务式 `TryMutate` / `TrySave` / `Shutdown`；坏档锁定保留原文禁止写；空 `runID` 自动重签；全部入口捕获异常不抛出）；修改 `src/PlotExpansion/Main.cs`（`ModHelperSaveBackend` 适配器、服务创建、仅订阅 `OnGameLoadedNormal`/`OnNewGameStarted`、`OnDisable` 先 `Shutdown` 再退订并卸载面板、`HasInstance` 取 store、处理器内部 try/catch）；`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`（链接服务源码）；`tests/PlotExpansion.Tests/Program.cs`（保留 401 + A 286 + G 102，新增 S 组 110 条：`FakeSaveBackend`/`ServiceContext` + 第 16–19 组）；`tests/reports/m1-b-3/`（`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`）。
- **验证结果**：MOD 工程 `dotnet build -c Release -p:SkipModInstall=true` **0 警告 0 错误**（未安装、未部署）；测试工程编译 **0 警告 0 错误**；离线测试 **PASS 899 / FAIL 0**（原 401 + A 286 + G 102 + S 110）。覆盖读档/坏档锁定/读取异常、事务式修改回滚、只读副本、`TrySave` 仅写内存 `modData`（模拟磁盘快照未变、日志不含落盘成功措辞）、`Set` 异常保护、令牌失效/换档/延迟旧回调/空 runID 刷新/`Shutdown` 不写档/重复事件、未进档安全、无公开强制重置入口、MOD 命名空间隔离离线模拟（D-01–D-03）。
- **明确未做 / 未验证**：未改 `LunRules.cs`、`DebugPanel.cs`、`LunState.cs`、`LunStateCodec.cs`、`SaveSessionGuard.cs`、`PlotExpansion.csproj`、`manifest.xml`；未启用自动保存、未订阅夜切/Init/Early/Late 钩子；未实现 F9 扩展、强制重置、D-61 结算、购买检测/真实 ID/欣快度/毒性、M4 低药效反馈、M2 剧情；未部署、未启动游戏、未接触存档；**真实存档读写、生命周期钩子与磁盘持久化（保存→退出→重载）仍未实机验证（M1-C）**；多 MOD 真实隔离 D-04 未验证。
- **后续**：待 ChatGPT 代码审查与创作者验收 M1-B-3；通过后再由创作者决定进入 M1-C。

---

## [0.1.0 · M1 · docs · handoff-status-m1-b] · 2026-12-25 · 交接文档状态同步（M1-B 进行中；仅文档，代码未修改）

- 代码基线更新为 `15056b7`（M1-B-2 会话守卫）；当前阶段：**M1-B 进行中**。
- 明确 **M1-B-1（`1cfa80d`）创作者验收通过**；**M1-B-2（`15056b7`）已完成编码，等待 ChatGPT 审查和创作者验收**；**M1-B-3 尚未开始，M1-C 尚未开始**。
- 保留说明：真实存档读写、生命周期钩子与磁盘持久化均尚未实机验证；离线测试通过不等于实机验证。
- 同步 `docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`；未改任何 `.cs`、测试程序或工程配置，未编译/测试/部署/启动游戏/接触存档。

---

## [0.1.0 · M1 · code · m1-b-2] · 2026-12-25 · M1-B-2 会话守卫 SaveSessionGuard（离线编译 + 测试通过；未接线、未部署；待审查验收）

- **范围**：M1-B 第二批（方案 §5.2、§9 M1-B-2）；代码基线 `1cfa80d`（M1-B-1 已验收）。
- **修改文件**：新增 `src/PlotExpansion/Core/SaveSessionGuard.cs`（`SaveSessionToken`：`Generation`/`RunId`/`SlotId`/`Store` 不可变，`runId=null` 规范化为空串，`store=null` 抛 `ArgumentNullException`；`SaveSessionGuard`：`BeginSession`/`Invalidate` 代次单调 +1，`IsCurrent`/`TryValidate` 逐项校验令牌非空、活动会话、代次、令牌 store 与当前会话、令牌 runID 与当前会话、传入 store 引用、传入 runID（`Ordinal`，`null` 按空串），拒绝时返回固定原因常量）；`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`（链接守卫源文件）；`tests/PlotExpansion.Tests/Program.cs`（保留原 401 + A 组 286，新增 G 组 102 条）；`tests/reports/m1-b-2/`（`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`）。
- **验证结果**：MOD 工程 `dotnet build -c Release -p:SkipModInstall=true` **0 警告 0 错误**（未安装）；测试工程编译 **0 警告 0 错误**；离线测试 **PASS 789 / FAIL 0**（原 401 + A 286 + 守卫 102），覆盖签发/失效/重复事件/空 runID 过渡/换档/回主菜单/延迟旧回调拒绝/七类拒绝原因。
- **明确未做 / 未验证**：未改 `Main.cs`、`LunRules.cs`、`DebugPanel.cs`、`LunState.cs`、`LunStateCodec.cs`、`PlotExpansion.csproj`、`manifest.xml`；未接入任何生命周期钩子；未实现 `LunStateService`（`TryMutate`/`TrySave`/`TryCopyState`、坏档锁定、空 runID 刷新均由 M1-B-3 完成）；未部署、未启动游戏、未接触存档；**无真实存档/落盘/钩子验证（归 M1-C）**；M1-B-3 未开始。
- **后续**：待 ChatGPT 代码审查与创作者验收 M1-B-2 后，再决定是否进入 M1-B-3。

---

## [0.1.0 · M1 · code · m1-b-1] · 2026-12-25 · M1-B-1 模型与 JSON 编解码（离线编译 + 测试通过；未部署、未实机；待审查验收）

- **范围**：按已批准方案（`2fe9c91` / 方案基线 `6f84724`）实施 M1-B 第一批；代码基线 `0b6ad2c`。
- **修改文件**：`src/PlotExpansion/Core/LunState.cs`（新增顶层 `LowPotencyFeedbackPending` ↔ `lowPotencyFeedbackPending`，全部属性 `[JsonProperty]` 显式冻结字段名，修正两处旧口径注释）；新增 `src/PlotExpansion/Core/LunStateCodec.cs`（三层严格解析 + 逐字段校验 + `TrySerialize` 往返校验）；`src/PlotExpansion/PlotExpansion.csproj`（引用游戏 `Managed\Newtonsoft.Json.dll`，`Private=false`，不打包）；`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`（导入 `local.props`、`GameDir`/DLL 缺失明确报错、链接 codec、测试侧 `Private=true` 仅复制到忽略的 bin）；`tests/PlotExpansion.Tests/Program.cs`（保留原 401 条，新增 A 组 286 条）；`tests/reports/m1-b-1/`（`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`）。
- **严格 JSON 实现**：`StrictJsonText`（严格 RFC 8259 扫描：拒注释、尾随逗号、单引号/无引号属性名、`NaN/Infinity`、前导零/加号、转义等价重复键、根后任何非空白、深度上限 16）+ `JsonTextReader(SupportMultipleContent=false)` / `JsonLoadSettings{ CommentHandling=Load, DuplicatePropertyNameHandling=Error }` / `ContainsComment` / `reader.Read()` 复查 + 逐字段白名单/类型/范围/枚举/集合校验；`pendingAddictionDelta` 校验 `0–3`；`reductionItemIds` 重复 ID 直接拒绝（Ordinal，不自动去重）；缺失字段取 §5.1 默认，显式 `null` 除 5 个可空对象外拒绝；未知字段与未知 schema fail-closed。
- **验证结果**：MOD 工程 `dotnet build -c Release -p:SkipModInstall=true` **0 警告 0 错误**（未安装）；测试工程编译 **0 警告 0 错误**；离线测试 **PASS 687 / FAIL 0**（原 401 + 新 286），其中 A-09a–A-09e、A-14、A-17、A-20 均有独立可核对断言；`Newtonsoft.Json.dll` 未入库、未进 MOD 产物。
- **明确未做 / 未验证**：未改 `LunRules.cs`、`Main.cs`、`DebugPanel.cs`、`manifest.xml`；未实现 D-61 结算、购买检测、欣快度、毒性、M4 低药效反馈；未接生命周期钩子；未部署、未启动游戏、未接触存档；**无任何真实存档/落盘验证**（`TrySave`/`LunStateService`/`SaveSessionGuard` 尚未实现，属 M1-B-2/3）；M1-C 实机门禁不变。
- **风险/后续**：待 ChatGPT 代码审查与创作者验收后，再决定是否进入 M1-B-2。

---

## [0.1.0 · M1 · docs · m1-b-review-rev4] · 2026-12-25 · M1-B 方案第四轮文档澄清（基线更新 + TrySave 持久化语义；仅文档，待审查；代码未修改）

- **修订原因**：创作者/ChatGPT 审查 `6f84724` 后要求仅做两项文档澄清，不重写方案、不改已通过的 R1–R3。
- **修改文件**：`docs/plans/m1-b-pre-implementation-review.md`；同步本 `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`。**仅文档**。
- **基线更新**：方案头部与 §0 的仓库基线由 `4f2a344` 更新为 `6f8472473281e41160dd9ff7b78888ecbc697775`；代码基线仍为 `0b6ad2c`（未改动）。
- **`TrySave` 持久化语义**：明确 `ModHelper.SetModData` 只写当前 `PlayerStore.modData` 内存对象（返回 void，无错误返回）；落盘由游戏自身 `PlayerStore.SaveGame()`/`WriteSlotFile` 负责；`TrySave=true` 仅表示 JSON 已写入当前存档对象、等待游戏保存流程落盘，**不代表磁盘已写入**；`Dirty=false` 仅表示状态已交给游戏存档对象，**不代表落盘确认**；M1-B 不新增自动保存/不改保存钩子；持久化由 **M1-C 实机**按“保存→退出→重启→重新加载”验证；日志与报告不得把内存写入写成磁盘保存成功（新增测试 C-14，更新 §5.3、§7、§8、§9、§10）。
- **纪律**：未修改任何 `.cs`、测试程序、工程配置、`manifest.xml`；未编译、未测试、未部署、未启动游戏、未接触存档；R1–R3 内容未改动；M1-B 尚未开始、未获编码批准。

---

## [0.1.0 · M1 · docs · m1-b-review-rev3] · 2026-12-25 · M1-B 实施前方案第三轮定点修订（R1–R3；仅文档，待审查；代码未修改）

- **修订原因**：创作者/ChatGPT 审查 `4f2a344` 后要求只做三项定点修订，不重写全文：① `pendingAddictionDelta` 范围改为 `0–3`（B）；② 补足 JSON 严格解析的技术保证与独立测试；③ `visit.reductionItemIds` 重复成员按 B 类直接拒绝。其余方案与已接受事项保持不变。
- **修订文件**：`docs/plans/m1-b-pre-implementation-review.md`（第三轮定点修订）；同步本 `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`。**仅文档**。
- **R1**：`pendingAddictionDelta` 校验 `0–3`（B：三源购买/上缴/越权各最多 +1，单次来访临时记录最多 3；不得限 2、不得允许 99；D-61 仅约束每周最终实际并入成瘾度 ≤+2；第三源即使周额度已满仍须记录为有效增加）；测试 A-14 逐值、A-20 往返不截断。
- **R2**：新增 §4.1.1——`Newtonsoft.Json 13.0.0.0` 元数据证据（`JsonLoadSettings.DuplicatePropertyNameHandling`/`Error`、`CommentHandling` 仅 `Ignore`/`Load`、`JsonToken.Comment=5`、`ParseNumberNaN*` 方法）与 13.0.1 源码行为（注释被 token 化、默认被忽略；尾随逗号不保证拒绝）；`LunStateCodec.TryDeserialize` 三层防线：① 自带严格 RFC 8259 文法扫描 `StrictJsonText`（拒绝注释、尾随逗号、单引号/无引号名、`NaN/Infinity`、重复键含转义等价、根后任何非空白、深度上限 16）；② `JsonTextReader`（`SupportMultipleContent=false`）+ `JsonLoadSettings{ CommentHandling=Load, DuplicatePropertyNameHandling=Error }` + `ContainsComment` + `reader.Read()` 复查；③ 字段白名单/类型/范围校验；独立测试 A-09a–A-09e。
- **R3**：`visit.reductionItemIds` 同数组重复 ID（Ordinal）直接拒绝、不自动去重、原文保留并坏档锁定，改列 B 类（依据 D-52/D-55 与 `TryAddAddictionReduction` 去重实现）；测试 A-17 扩充。
- **其余**：`patrolOpp7` 仅 `"disabled"` 与不新增 JSON `modId` 经审查接受；`pendingReport.weekday` 仍仅整数待定、`visit.kind` 开放字符串、`visit.phase` `""/buy/nearness`、`OnGameLoadedNormal` 与 M1-C 门禁保持；不改剧情规则/数值。
- **纪律**：未修改任何 `.cs`、测试程序、工程配置、`manifest.xml`；未编译、未测试、未部署、未启动游戏、未接触存档；M1-B 尚未开始、未获编码批准。

---

## [0.1.0 · M1 · docs · m1-b-review-rev2] · 2026-12-25 · M1-B 实施前方案第二轮修订（Q1–Q7 审查意见 + MOD 存档隔离/ES3 读档取证；仅文档，待审查；代码未修改）

- **修订原因**：创作者/ChatGPT 审查 `a648958` 后给出 Q1–Q7 结论及额外存档安全要求（未知字段 fail-closed、字段校验逐项分类、MOD 间 modData 隔离、生命周期读档时点、事务式 `TryMutate`、测试工程引用等）。
- **修订文件**：重写 `docs/plans/m1-b-pre-implementation-review.md`（rev2）；同步本 `CHANGELOG.md`、`docs/PROJECT-HANDOFF.md`、`docs/HANDOFF-小D.md`。**仅文档**。
- **Q1–Q7 落实**：未知字段/未知 schema fail-closed；`pendingAddictionDelta` 只判 ≥0 不设 2、`contrabandTotal` 无上限；`[JsonProperty]` 显式映射；允许 M1-B-1 仅修正 `LunState.cs` 两处旧注释（不动 `LunRules.cs`）；纯逻辑服务 + 存档适配器分层；事务式 `TryMutate(token, ...)`（克隆→副本修改→完整校验→成功才替换）；测试工程引用本机 `Newtonsoft.Json.dll`（不入库，仅测试 bin）。
- **新增核查证据**：`ModHelper` 按 `modId + ":" + key` 在共享 `PlayerStore.modData` 字典做前缀隔离（`GetModDataKeys`/`ClearModData` 按前缀过滤；无访问控制；另有按 MOD 分目录的文件 API，不用作本状态）；`PlayerStore.WriteSlotFile` 用 ES3 保存 `"playerStore"` 整对象（`modData`/`runID`/`saveSlotId` 为 public 非 `[NonSerialized]` 字段）；`LoadGame`：`FireOnGameLoadedInit` 在 ES3 `LoadInto("playerStore")` 之前，`Early`/`Normal` 在 ES3 恢复之后；`OnNewGameStarted` 仍早于 `InitialSave`（`runID` 为空）；结论：M1-B 不订阅 Init、采用 `OnGameLoadedNormal`（Late 备选不双订阅），不得以 `HasModData==false` 判新档，不启用自动保存，不订阅夜切。
- **新增结论/待定**：不新增 JSON `modId` 字段（隔离已由存储键前缀提供，列入待审查确认）；`weekday`/`visit.kind`/`visit.phase`/`poolVersion`/`seed`/重复 `reductionItemIds` 等按 A/B/C 分类并留下待确认项；`visit.phase` 证据为 U-05 的 `buy`/`nearness` + 默认空串；`visit.kind` 为开放集合仅判非 null 字符串；`pendingReport.weekday` 仅判整数待明确编号基准。
- **纪律**：未修改任何 `.cs`、测试程序、工程配置、`manifest.xml`；未编译、未测试、未部署、未启动游戏、未接触存档；M1-B 尚未开始、未获编码批准。

---

## [0.1.0 · M1 · docs · m1-b-review] · 2026-12-25 · M1-B 实施前技术核查与详细实施方案（仅文档，待审查；代码未修改）

- **本次产出**：`docs/plans/m1-b-pre-implementation-review.md`（M1-B 实施前技术核查与详细实施方案，待创作者审查批准；仅调研/设计，不构成已确认规则）。
- **环境与基线核查**：`main` @ `317d878`；工作区干净；游戏内部署仍是 M0 版 DLL（7,680 字节，SHA256 `81e6524e…60c46`）；游戏 `Managed` 目录 `Newtonsoft.Json.dll` 版本 `13.0.0.0`（691,712 字节）；MOD/测试工程均尚未引用它。
- **代码与规格差异**：`LunState` 已覆盖 §5.1 全部子对象与 26/27 个顶层字段，**缺顶层 `lowPotencyFeedbackPending`（bool，默认 false）**；`LunState.cs` 两处旧口径注释（+3 / `item_pink_alt_injector`）仅文字、无行为；`LunRules.cs` 旧常量/旧 +3 模型属后续批次，不在 M1-B 改动。`.gitignore` 已包含 `tests/**/bin/`、`tests/**/obj/`（原计划该项已过期）。
- **反编译核查（只读 `Assembly-CSharp.dll`，未启动游戏）**：`ModHelper.SetModData/GetModData/HasModData/RemoveModData` 与 `ModDataStore` 行为（无局时 Set 仅告警不写入）；`PlayerStore.Instance` 会懒创建，须用 `HasInstance`/`IsInstanceExist()` 探测；`PlayerStore.ResetData` 在回主菜单时清空实例；`OnNewGameStarted` 在 `InitialSave`（才生成 `runID`/`saveSlotId`）之前触发；`LoadGame` 钩子顺序 Init→Early→Normal→Late；`EndNight` 的 Early→Late 顺序；`ModHook.SafeInvoke` 逐处理器捕获异常。
- **方案内容（待批准）**：`LunState` 补字段与 JSON 字段映射；`LunStateCodec` 严格 JToken 解析/校验/往返；`SaveSessionGuard`（代次 + `runID` + store 引用）；`LunStateService`（纯逻辑 + 注入 `ModHelper`/`PlayerStore` 适配器，便于离线测试）；`Main.cs` 仅订阅 `OnGameLoadedNormal` / `OnNewGameStarted`，不订阅夜切、不启用自动保存、不改 F9 面板；离线测试组 1–21 计划。
- **待创作者确认 Q1–Q7**：未知字段拒绝或忽略；规格未写明的校验边界清单；`[JsonProperty]` 或 codec 手写映射；是否修正 `LunState.cs` 两处注释；服务分层是否同意纯逻辑+适配器；是否预留 `TryMutate` / `IsTokenCurrent`；测试工程引用本机 `Newtonsoft.Json.dll` 是否接受。
- **纪律与六项汇报口径**：本次仅文档修改；未改任何 `.cs`、测试程序、工程配置、`manifest.xml`；未编译、未测试、未部署、未启动游戏、未接触存档。以后每次提交代码须同时提供：修改的 `.cs`、GitHub 提交、编译输出、测试输入与实际输出、游戏运行日志、尚未验证部分；实际 `.cs` 与测试结果一并推送 GitHub。

---

## [0.1.0 · M1 · docs · handoff-final] · 2026-12-25 · M1-A rev2 正式验收状态同步与最终交接文档补全（代码未修改）

- **创作者正式验收状态（2026-12-25）**：M1-A rev2 commit `0b6ad2cf4e0596c4e938b0c66e99f63c6cff67a9`（短 `0b6ad2c`）；ChatGPT 独立代码审查通过；创作者正式验收通过；小D报告编译 0 警告 0 错误、离线测试 PASS 401 / FAIL 0；**游戏实机验证尚未进行**；M1-B 可以进入准备和实施阶段（尚未开始，须按既定规格推进）；M1-C 未开始；不代表 M1-B/M1-C/M2 已完成。
- **同步文档**：`docs/PROJECT-HANDOFF.md`（头部互链与文档职责、§1 当前阶段、§3.9 三项未确认构想、§4 阶段表、§5.1–§5.3 验收与状态口径、§6、§7.1–§7.2 M1-B 边界、§8 #9/#15、§10.1–§10.2、§11 更新记录、附录 A/B）；`docs/HANDOFF-小D.md`（文件职责与互链、验收状态、D-61 说明、M1-B 边界、未确认构想、冲突消解与统计、新窗口启动清单）；`README.md`、`docs/specs/len-v0.1-implementation-spec.md`（状态行/进度行）、`docs/plans/m1-implementation-plan.md`（状态与历史注记）、`docs/project-plan.md`（现状表）、`src/PlotExpansion/README.md`、本 `CHANGELOG.md`。
- **D-61 口径**：已由创作者确认并写入设计文档（每自然周累计增加上限 +2；三源仍独立各 +1；三源全有效仍只 +2；额度已满后的第三来源有效增加行为仍触发增加优先于减少，治疗品不生效、不抵消、不结转；下一周重新计算，未用额度不结转；D12/D16/D23 不受影响；成瘾 0–12）；**尚未进入 C# 代码，也没有针对 D-61 的离线测试**。
- **未确认构想在 `HANDOFF-小D.md` §8 标记为【仅对话，未落盘】**：内部清查当天额外减少 1 名顾客的经营惩罚构想（尚待核实顾客生成机制等）；购房前后 1–2 周灰线体验节奏构想；MOD 的叙事目标/设计原则。三项均未正式确认、未入规格、未实现。
- **M1-B 交接信息补全**：状态持久化、JSON 编解码、会话防串档骨架（`LunStateCodec`、`SaveSessionGuard`、`LunStateService`）；缺失字段默认值、非法 JSON / 超范围 / 非法枚举 / 未知 schema 处理；坏档保留原文、禁止自动覆盖，仅用户二次确认强制重置可覆盖；旧存档回调不得写入新存档；`OnDisable` 不自动写档；M1-C 实机验证前不得贸然启用自动保存；M1-B 不得提前实现 M2 顾客/对话/日程/剧情。
- **纪律**：本次仅文档修改；未改任何 `.cs`、测试程序、工程配置、`manifest.xml`；未编译、未测试、未部署、未启动游戏、未接触存档；未进入 M1-B/M1-C/M2。

---

## [0.1.0 · M1 · docs · weekly-addiction-cap] · 2026-12-25 · 成瘾度每周总增加上限 +2（D-61）与 T-16 清单整理（代码未修改）

- **创作者正式确认（D-61）**：D23 分线完成后的灰线伦警官每个**自然周（周一–周日）**成瘾度累计增加总量最多 **+2**；当前每周仅一次周五来访，故限制同一次来访三源合计。三个来源保持独立、各上限 +1：购买环节有效成瘾品成交最多 +1、上缴环节成瘾品上缴最多 +1、越权支付（越级 >0 且当面收下合格成瘾品）整笔最多 +1；单源 +1、两源 +2、三源全部有效仍只 +2（不得 +3）；不按物品数量或不同 ID 累加，不允许通过来源触发顺序绕过每周总上限。未使用额度不结转、不产生负额度、不影响下一周；成瘾度最终仍夹 0–12。
- **增加优先于减少保持不变**：任一来源产生有效成瘾增加行为，本次所有成瘾减少均不生效、不抵消、不结转；即使前两来源已达 +2，**第三来源的有效增加行为仍属有效增加**（不得因额度用完允许减少生效，不得让赛纳普斯/合规奥克莫吸抵消，不得结转未生效减少）；下一次周五重新判断。分线、D12/D16/D23、成瘾档（1–4/5–8/9–12）、每日越界、越界阈值与清查冻结、减少数值与按 ID 去重均不变。
- **规则测试用例（仅写入设计规格，未写入测试程序）**：在规格 §5.1 新增 9 条边界用例（三源全有效仍 +2；先买+上缴后越权仍 +2；三源有效+赛纳普斯/合规奥克莫吸所有减少不生效仍 +2；单源 +1；购买+上缴 +2；下一周重新 +2；D12/D16/D23 不受影响；成瘾 11→12；成瘾 12 保持 12 且优先规则仍生效）。
- **T-16 待确认清单整理（不猜测）**：`pink_injector`/`pure_white_injector` 按常规池有效成瘾品计购买 +1 已在规格正文明确，**移出待确认**（原「T-16 确认」标记清理）；低药效反馈基本规则已由 D-58 确认（750–999 不增加成瘾并记录反馈），仅「同场还有有效成瘾品（≥1000）时是否仍记录」保留为组合边界待确认；梦尘/芬太片具体纯度门槛**仍未确认、不得擅自设为 45%**；`bottled_water_premium` 是否排除、不合格 `pink_alt_injector` 是否收购/计成瘾/致死、死亡事件本体实现阶段仍待确认；精确「实际欣快度=0 / 毒性=0」读取仍属 T-15。
- **交接文档附录 A 修正**：`docs/PROJECT-HANDOFF.md` 附录 A 由「2026-12-24 / 0b6ad2c 全部资料来源」更新为 2026-12-25 当前文档状态（覆盖 D-57–D-61，代码基线仍 `0b6ad2c`、不含购买/检测与 D-61 代码）；§3.1、§3.2、§3.8、§4 备注、§5.1 备注、§7.3、§8（#12–#13）、§9.2（D-51/D-53 注记、新增 D-61）、§9.3（+3 撤回）、§11 同步更新。
- **同步文档**：`docs/decisions/decisions.md`（头部、D-20/D-51/D-53/D-56/D-58 修订与注记、新增 D-61、撤回表新增 +3 撤回行）、`docs/character/len.md`、`docs/systems/variables.md`、`docs/specs/len-v0.1-implementation-spec.md`（顶部注记、F-17/F-29、§5.1 字段/规则/结算式与 9 条测试用例、U-14/U-20/U-21、Q-12/Q-13/Q-16、T-16、M1 表）、`docs/PROJECT-HANDOFF.md`、`CHANGELOG.md`、`docs/story/story-flow.html`（仅规则摘要文字，seed JSON 结构仍 21 泳道 / 182 节点 / 165 边）、`tests/test-log.md` T-17（仍为未验证）；`docs/plans/m1-implementation-plan.md` 与 `docs/plans/m1-addiction-tick-revision-plan.md` 顶部加 D-61 历史注记（旧 +3 记为当时实现记录，不改写历史正文）；根目录工作副本同步。
- **未修改代码 / 未验证**：未改任何 `.cs`、工程配置、`manifest.xml`；未编译、未运行测试、未部署、未启动游戏、未接触存档、未实机验证；**未进入 M1-B/M1-C/M2**。当前代码基线 `0b6ad2c` 仍按旧 +3 模型（PASS 401 / FAIL 0 为旧规则测试结果，本次未重跑）；D-61 尚未实现，需后续获准后修订规则层并补测试。

---

## [0.1.0 · M1 · docs · purchase-drug-detection] · 2026-12-25 · 购买机制、化学成品检测与药物效果规则同步（代码未修改）

- **创作者正式确认的规则**：
  - **常规「止痛药」购买池（灰线）**：「止痛药」仍是剧情暗语、不是物品 ID/分类；实际指 4 种带麻醉品标签物品：`pink_injector`（奥克西莫注射器，不检测纯度/欣快/毒性）、`pure_white_injector`（纳洛通注射器，不检测）、`dream_dust`（一小瓶“梦尘”，检测真实纯度/欣快/毒性）、`fanta_pill`（芬太片，检测真实纯度/欣快/毒性）。
  - **特殊购买（灰线）**：`pink_alt_injector`（奥克莫吸注射器，不带麻醉品标签；真实纯度 ≥45% 且实际欣快度=0 且实际毒性=0 三项全满足才 −1，否则无治疗效果）；`black_injector`（赛纳普斯注射器，不带麻醉品标签、无纯度/成分数据、不可自制；特殊允许购买、不检测、−10 保留）。
  - **化学成品检测机制**：伦能检测真实纯度、不信玩家改过的显示等级/标签、不达购买要求拒收；但检测纯度不代表能检测具体化学成分，无法识别混入成分，合格纯度仍可能高欣快/高毒性；固定检测范围仅 `dream_dust`、`fanta_pill`、`pink_alt_injector`。
  - **成型机原液规则**：配方只决定成品 ID，药效只由原液实际成分决定，选配方不生成有效成分；同一成品 ID 可因原液不同而有完全不同纯度/欣快/毒性；保留两示例：100% `liquid_nomore` 制 `dream_dust` 纯度 0（淀粉级）拒收（改标签仍被识破）；45% `liquid_dream_cap_extract` + 55% `liquid_nightmare_extract` 制 `dream_dust` 纯度 45% 通过检测但可能高毒致死。
  - **欣快度与成瘾度**：同时具有欣快感与毒性（非“成瘾性”）的液体为 `liquid_fanta`、`liquid_nightmare_extract`、`liquid_nightmare_cap_mush`；`dream_dust`/`fanta_pill` 按成品实际欣快度判定：≥1000 才属有效成瘾品，<1000 不增加，750–999 记录 `lowPotencyFeedbackPending` 于下一次来访专门台词反馈并清理（不叠加连续低药效惩罚、不得靠当前成瘾度反推）；购买环节成交至少一种有效成瘾品最多 +1，不按数量/种类/ID 累加；三源独立 +1 与增加优先于减少规则不变。
  - **毒性死亡判定**：实际毒性 ≥750 触发死亡结局、<750 暂不触发（MOD 自定义门槛；不得改回原版 1000 致命门槛；不新增 750 以下中毒/不适状态）；欣快度与毒性独立；事件本体沿用 Q-10 暂留空（T-16 待确认）。
  - **移除掺药水购买**：`mini_bottle`、`small_bottled_water`、`bottled_water`、`large_bottled_water`、`water_pitcher`、`water_jug`、`water_tank` 一律拒收、不检测；旧“检出芬太/梦帽菇且欣快感微弱以上才收 / 我要的不是这种水”规则删除。
- **反编译核实（游戏 1.0.1.5，记录于规格 §4.1、T-13–T-16）**：
  - 物品实际 `GameItem.identifier` 为目录注册键**裸 ID**（`pink_injector`/`pure_white_injector`/`dream_dust`/`fanta_pill`/`pink_alt_injector`/`black_injector`/容器等）；`item_<id>_name` 是本地化键。**旧文档/旧代码 `item_*` 写法与现有 `LunRules.cs` 常量需后续修正（本次未改）**。
  - 真实纯度：`ChemicalProductHelper.GetPurity(item)` 读 `CHEMICAL_PRODUCT_PURITY_TAG`；`GetCurrentChemicalConditionId` 读显示条件（可被改标签），真实条件在 `ItemFeature.realCondition`；`GetPurityGradeDifference` 为原版识破差异依据。
  - 欣快度：`ChemicalFeedbackHelper.GetEuphoriaLevel(item)` 仅返回等级（<750=0、750–999=1、≥1000=2…）；`IsToxic`=毒性≥750、`IsLethal`=≥1000、`GetLethalDose`=floor(总量/1000)；`IsNarcotic(item)` 实际是欣快度≥750、不是标签检查。**精确“欣快度=0 / 毒性=0”无公开 API**（等级 0 / IsToxic false 只表示 <750），需小D确认（T-15）。
  - 成型机 `CanOutput` 只查液量/干燥，不查活性成分；`GradeProduct` 按活性成分/总液量×100 写入真实纯度（阈值 99/90/80/60/45/30）。
  - 常规池 4 件通过 `SetGameItemType("NARCOTIC")`；`pink_alt_injector`（`MEDICAL`+`InitNarcoticRelief`）与 `black_injector`（`MEDICAL`+`LUXURY_ITEM`）不带 `NARCOTIC`。
- **文档同步**：`docs/specs/len-v0.1-implementation-spec.md`（顶部注记、F-14–F-17B、F-29、F-33、§4.1 新增命名/检测/成型机行、§5.1 新增 `lowPotencyFeedbackPending` 并重写购买/检测/成瘾规则、U-14/U-19/U-20/U-21/U-29、Q-08/Q-10/Q-12/Q-13 更新 + 新增 Q-14–Q-16、T-12/T-13 更新 + T-14–T-16、M4/M11）、`docs/systems/variables.md`、`docs/decisions/decisions.md`（D-16/D-17/D-22/D-23/D-52/D-55 更新、新增 D-57–D-60、撤回表）、`docs/character/len.md`、`docs/PROJECT-HANDOFF.md`、`docs/story/story-flow.html`（仅规则摘要文字，seed JSON 仍 21 泳道/182 节点/165 边）、`tests/test-log.md` T-14（仍为未验证），以及根目录副本（规格/设定与数值表/剧情总览）。
- **待确认（T-16，未猜测）**：梦尘/芬太片纯度门槛具体数值；`bottled_water_premium` 是否也排除；不合格 `pink_alt_injector` 是否收购/是否计成瘾/是否按毒性致死；`pink_injector`/`pure_white_injector` 是否固定计购买 +1；同场有效成瘾品+低药效品时低药效反馈是否仍记录；死亡事件本体实现阶段。
- **未修改代码**：未改任何 `.cs`、工程配置、`manifest.xml`；未编译、未运行测试（基线仍为 `0b6ad2c` 的 0 警告 0 错误 / PASS 401 / FAIL 0，本次未重跑）；未部署、未启动游戏、未接触存档、未实机验证；**未进入 M1-B 或 M2**。

---

## [0.1.0 · M1 · docs · item-classification] · 2026-12-24 · 购买物品分类与成瘾度判定规则同步（代码未修改）

- **创作者正式确认**：
  - 烟：白线、灰线购买清单均含；普通日用品；不增加成瘾度；不得归类为成瘾品。
  - 酒：仅灰线购买清单含；剧情用于暗示伦警官逐渐沉溺于麻醉自己的快感（人物状态 / 剧情表现），不代表酒本身具有成瘾度增加效果；不增加成瘾度；不得归类为成瘾品。
  - 「止痛药」：不是独立游戏物品 ID，而是伦与玩家之间的剧情暗语（相识从止痛药开始），实际指会导致成瘾度增加的成瘾品；程序 / 测试不得创建或检查虚构的「止痛药」物品 ID，必须按实际成交物品真实 ID、标签或已确认判定规则判断；剧情文本可继续使用该称呼。
  - 真正来源：只有实际成交且符合成瘾品判定规则的物品才触发购买环节成瘾增加；烟、酒无论成交多少都不触发；一次购买环节无论成交多少种、件、不同有效成瘾品 ID，合计最多 +1，不按数量 / ID 累加。其余三源独立 +1、增加优先于减少等规则不变。
- **同步文档**：`docs/specs/len-v0.1-implementation-spec.md`（顶部注记、F-14/F-16/F-17、§4.1 物品分类与待核实 ID、§5.1 成瘾结算规则、U-14/U-21、新增 Q-13、T-12）、`docs/systems/variables.md`（§1.3 分类与判定、§1.6 清单）、`docs/decisions/decisions.md`（D-16/D-17/D-18 修订、新增 D-56、撤回表）、`docs/character/len.md`、`docs/story/story-flow.html`（仅规则摘要文字，seed JSON 仍 21 泳道 / 182 节点 / 165 边）、`docs/PROJECT-HANDOFF.md`（新增 §3.1 并顺延、§9.2 D-56、§9.3 撤回、§11 更新记录、附录 B 第 4 条冲突消解）、根目录副本（`伦警官线 v0.1 实现规格与开发计划.md`、`深空当铺-伦警官线·设定与数值表.md`、`深空当铺-伦警官线·剧情总览.md`）。
- **代码静态检查（未修改代码）**：`LunRules.cs` 只按来源记录正向增加，不按物品 ID 分类；无烟 / 酒 / 「止痛药」虚构物品 ID，现有规则层与新规则不冲突。实际成交物品的成瘾品过滤属 M4 购买流程，尚未实现；本次未改 `.cs`、未部署、未启动游戏、未接触存档、未实机验证；M1-B 未开始。

---

## [0.1.0 · M1-A · rev2] · 2026-12-24 · 成瘾规则、奥克莫吸注射器纯度与每日 tick 去重实施（待验收）

- **`src/PlotExpansion/Core/LunState.cs`**（197 → 216 行）：新增 `LunState.LastExposureTickDay`（int，默认 0）、`LunState.PendingAddictionReduction`（int，默认 0）、`VisitSnapshot.ReductionItemIds`（`List<string>`，默认空列表）；`PendingAddictionDelta` 注释收紧为仅正向增加。
- **`src/PlotExpansion/Core/LunRules.cs`**（529 → 635 行）：
  - `ApplyDailyExposureTick` 实现持久化水位：`day < 1` 或 `day <= LastExposureTickDay` 直接返回 false；`day >` 水位时无条件写回 `LastExposureTickDay = day`，再按灰线 / post / 未冻结 / rate>0 条件决定是否加 `dailyExposureRate`；同日重复、日期回拨、跳日不补算。
  - 新增常量 `SanapusItemId = "item_black_injector"`、`SanapusAddictionReduction = 10`、`OkomoxiInjectorItemId = "item_pink_alt_injector"`、`OkomoxiAddictionReduction = 1`、`OkomoxiMinPurityPercent = 45.0`；`liquid_nomore` 不定义为减量物品。
  - 新增 `GetAddictionReductionAmount(itemId, purityPercent)`：赛纳普斯 10（忽略纯度）；`item_pink_alt_injector` 仅实际纯度 ≥45.0（非 NaN）为 1；`liquid_nomore` / 未知 / 空 ID 为 0。
  - 以 `TryAddAddictionReduction(state, itemId, purityPercent)` 取代旧 `AddAddictionReduction(state, amount)`：仅灰线、有 `Visit`、非空 ID、查表正数才记录；未达标不占去重名额；按 `Visit.ReductionItemIds`（Ordinal）同一来访同 ID 只计一次、不同 ID 分别计；累计到 `PendingAddictionReduction`，不碰 `PendingAddictionDelta`；不跨来访（随 `Visit` 清空）。
  - `CommitPendingAddiction` 先取出并清零两个 pending；`hasIncrease = gain > 0 || Visit 任一正向来源标记为真`；任一来源有效增加则只结算正向增加，本次所有减少不生效、不抵消、不结转；无任何增加才结算减少；灰线夹 0–12、归 0 回白并置 `thanksPending`，白线恒 0，未定线只清 pending。
- **`tests/PlotExpansion.Tests/Program.cs`**（614 → 1067 行）：更新为新 API 与 10 组测试，共 **PASS 401 / FAIL 0**（退出码 0）。
- **编译**：MOD 工程 `-c Release -p:SkipModInstall=true` 与测试工程均 **0 警告 0 错误**；产物 `PlotExpansion.dll` 23,040 字节，SHA256 `5f690115a931380907d017954139b127bc8f84780a8686e1d173b648df8a8144`；**未部署**（游戏内仍为 M0 版 7,680 字节 `81e6524e…793260c46`）。
- **报告与原始日志**：`tests/reports/m1-a-rev2/report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`（430 行）；旧 `tests/reports/m1-a/` 保留为旧规则历史证据并加后注。
- **纪律**：未改 `Main.cs`、`DebugPanel.cs`、工程配置、`manifest.xml`；未启动游戏、未接触存档；未进入 M1-B；M1-A rev2 待代码审查与创作者验收。
- 配套状态文档：`docs/plans/m1-addiction-tick-revision-plan.md`（已批准、已实施待验收）、`docs/plans/m1-implementation-plan.md`、`README.md`。

---

## [0.1.0 · M1 · docs · priority] · 2026-12-24 · 成瘾增加优先确认适用于全部三源（代码仍未修改）

- 创作者确认：成瘾增加优先于减少适用于同一次来访的**全部成瘾增加来源**——购买环节 +1、上缴环节 +1、越权支付成瘾品 +1，三源相互独立、各上限 +1、合计最多 +3。
- 只要本次来访任一来源产生有效成瘾增加，本次**所有**成瘾减少物品均不生效：不参与结算、不与增加值抵消、不结转到下一次来访（含先记减少后记增加）；只有三源都没有有效增加时才结算减少；下一次来访重新判断并清空临时记录。
- 叙事依据：玩家一边给伦警官解毒药、一边又给他毒品并要求他越权办事，等于一边帮助他戒断、一边利用他的依赖，两种行为不能同时获得收益。
- 同步文档：`docs/specs/len-v0.1-implementation-spec.md`（状态行、F-29、§5.1 成瘾结算规则、U-21 测试项、Q-12）、`docs/systems/variables.md`（§1.3）、`docs/decisions/decisions.md`（D-53）、`docs/character/len.md`、`docs/plans/m1-addiction-tick-revision-plan.md`（方案第 4 项标记已确认、测试清单补充）、`docs/plans/m1-implementation-plan.md`（规则/测试/状态）、`README.md` 入口标签。
- 根目录工作副本同步：`伦警官线 v0.1 实现规格与开发计划.md`、`深空当铺-伦警官线·设定与数值表.md`、`深空当铺-伦警官线·剧情总览.md`。
- **本提交仍仅文档，未修改任何 `.cs` / 测试代码，未部署、未启动游戏、未接触存档**；其余最小改动确认点（字段命名、纯度阈值、tick 语义等）仍待创作者确认，M1-B 未开始。

---

## [0.1.0 · M1 · docs · okomoxi] · 2026-12-24 · 奥克莫吸只认注射器与纯度门槛（代码仍未修改）

- 反编译核实（`Assembly-CSharp.dll`）：
  - `liquid_nomore` 是瓶内液体/活性成分 ID（`nomore`），不能独立售卖，不是物品 ID；不得作为成瘾减少物品。
  - 可交易的奥克莫吸物品为 `item_pink_alt_injector`（`MedsItemDirectory.Injector`，注册键 `pink_alt_injector`），由 `SetNomoreInjectorPurity(45, 60)` / `ChemFinisherRecipe.SetCompositionByPurity(item, 45, 60, 4000, "nomore")` 经 `ChemicalProductHelper.GradeProduct` 生成；常量 `NOMORE_PROTOTYPE_MIN_PURITY=45`、`MAX=60`。
  - 实际纯度存于 `GameItem` 标签 `CHEMICAL_PRODUCT_PURITY_TAG`（double，0–100），公开读取 `ChemicalProductHelper.GetPurity(GameItem)`（无标签返回 0）。
  - 等级（`CATEGORY_CHEMICAL_PURITY`，`GetCurrentChemicalConditionId` + `GetGradeNumber`）：`lab_pure`(≥99)=6、`pharma_grade`(≥90)=5、`near_pharma`(≥80)=4、`street_standard`(≥60)=3、`cut_product`(≥45，掺兑级)=2、`junk_grade`(≥30)=1、`starch_grade`(<30)=0；**达标门槛：纯度 ≥45.0（掺兑级及以上）**。
- 规则修订：同一次来访中，符合纯度条件（≥45%）的 `item_pink_alt_injector` 无论成交多少件只计一次 **−1**；未达门槛/缺纯度数据不计；`liquid_nomore` 永不作为减量物品 ID；赛纳普斯 −10、购买/上缴独立 +1 上限、增加优先等其余规则不变。
- 文档同步：`docs/specs/len-v0.1-implementation-spec.md`（§4.1 增纯度行、§5.1 成瘾减少、F-16/F-29、U-14/U-21、Q-12、T-12/T-13、修订注记）、`docs/systems/variables.md`、`docs/decisions/decisions.md`（D-17/D-22/D-52 指向 D-55，新增 D-55，撤回表）、`docs/character/len.md`、`docs/plans/m1-addiction-tick-revision-plan.md`（API 改为 `TryAddAddictionReduction(state, itemId, purityPercent)` 等，新增游戏数据核实记录与纯度测试清单）、`docs/plans/m1-implementation-plan.md`、`docs/story/story-flow.html`（文字同步，seed JSON 仍 21/182/165）；根目录同名规格/设定表/总览副本同步。
- **本提交仍仅文档，未修改任何 `.cs` / 测试代码**；最近代码基线 `b41e492` 测试 PASS 204 / FAIL 0；未重新编译/部署、未启动游戏、未接触存档。M1-A 修订方案待创作者再次确认，未进入 M1-B。

---

## [0.1.0 · M1 · docs] · 2026-12-24 · 成瘾规则与每日 tick 修订写入规格（代码待创作者确认）

- 依据创作者 2026-12-24 补充确认（规格 Q-12、`decisions.md` D-51–D-54）：
  - 成瘾增加：购买环节与上缴环节各为独立 +1 上限（每环节不论多少种/件/不同物品 ID 都只 +1，绝不按 ID 累加；两环节同时触发合计最多 +2）；越权 +1 保留，三源合计最多 +3。
  - 成瘾减少：赛纳普斯 −10、奥克莫吸 **−1**（原 −2 撤回）；同一次来访同一物品 ID 最多计一次，不同 ID 分别计；去重记录仅属于当前来访、不跨来访。
  - 增加优先于减少：本次有任一有效正向成瘾增加成交时只结算增加，减少不参与、不抵消、不结转；无增加成交才结算减少；对话结束统一结算并夹 0–12，白线/灰线转换规则不变。
  - 每日越界 tick：新增 `lastExposureTickDay`（int，默认 0）持久化去重，仅 `day > lastExposureTickDay` 时执行并写回当日（无论是否实际增长）；同日重复/日期回拨不重复加；跨多日只执行一次不补算。
- 文档更新：`docs/specs/len-v0.1-implementation-spec.md`（§5.1 状态表新增 `lastExposureTickDay`、`pendingAddictionReduction`、`visit.reductionItemIds`，新增「成瘾结算规则」，更新 F-16/F-17/F-27/F-29、U-14/U-20/U-21/U-22、Q-12、T-08、§9/§10 状态）；`docs/systems/variables.md` §1.3/§1.4/§1.6；`docs/decisions/decisions.md`（D-17/D-20/D-22 修订，新增 D-51–D-54 与撤回表）；`docs/character/len.md`；`docs/plans/m1-implementation-plan.md`；`docs/story/story-flow.html`（文字同步，seed JSON 已校验 21 泳道可解析）；工作区根目录同名规格/设定表/总览副本同步。
- 新增 `docs/plans/m1-addiction-tick-revision-plan.md`：最小代码改动方案（数据结构、`ApplyDailyExposureTick` 水位、按物品 ID 去重、增加优先结算、离线测试清单、预计修改文件、待确认点）。**当前状态：待创作者确认，未修改代码。**
- **本提交仅文档**：无 `.cs` / 测试代码变更；未重新编译、未重新运行测试、未部署 DLL、未启动游戏、未接触存档（最近一次代码基线仍为 `b41e492`，PASS 204 / FAIL 0）。确认方案后再修订 `LunState.cs` / `LunRules.cs` / `Program.cs`，重新编译并重跑全部离线测试。

---

## [0.1.0 · M1-A · review] · 2026-12-24 · 复核意见处理：tick 去重方案待确认、减量语义注明、报告行数修正

- `src/PlotExpansion/Core/LunRules.cs`（仅补充 XML 注释，行为未变）：`ApplyDailyExposureTick` 明确调用方契约——同一游戏日最多调用一次，当前不记录当天是否执行，同一天重复调用会重复增加；持久化去重字段（建议 §5.1 增 `lastExposureTickDay`，默认 0）待确认后加入。`AddAddictionReduction` 明确每次实际成交的治疗品各调用一次、同一来访可多次累计（定稿未设每次来访减量次数上限），事件级/单件成交防重复由购买阶段成交调用方负责。
- `tests/PlotExpansion.Tests/Program.cs`：新增 12 条断言覆盖同一来访多件治疗（赛纳普斯 −10 + 奥克莫吸 −2 → pending −12 → 结算 0 回白并置感谢）与同一治疗品两次成交（pending −20 → 夹 0）；总断言 204 条，全部通过（PASS 204 / FAIL 0，退出码 0）。
- `tests/reports/m1-a/report.md`：新增第 7 节记录三条复核意见的决定与依据；行数按 `wc -l` 口径更新为 `LunState.cs` 197 / `LunRules.cs` 529 / `Program.cs` 614（初版提交 `ae48df8` 实测 197 / 525 / 593，与初版报告一致；差异来自复核追加及计数口径）。
- 重新编译：游戏工程与测试工程均 0 警告 0 错误；DLL 21,504 字节 SHA256 `f9364453…6396cdc0`；仍用 `-p:SkipModInstall=true`，未部署、未启动游戏、未接触存档。
- **未添加新字段、未改状态表与公式、未进入 M1-B**；M1 整体仍未完成、未验收。

---

## [0.1.0 · M1-A] · 2026-12-24 · 数据模型、纯函数规则与离线单元测试（待验收）

### 新增代码
- `src/PlotExpansion/Core/LunState.cs`：§5.1 统一状态表数据模型与默认值（含 `Opportunity`、`PendingReport`、`VisitSnapshot`、`StashDelivery`、`InspectionState`、`RoutineReviewState`、`ReviewFlags` 与阶段/分线/机会状态常量）。纯 C#，不访问游戏对象或存档。
- `src/PlotExpansion/Core/LunRules.cs`：纯函数规则层——`GetAddictionTier` / `GetDailyExposureRate` 分开命名；`ExpectedExposure`（`E = V + 5 × dailyExposureRate`）与 `IsInspectionTriggered`（`V ≥ 30 || E ≥ 30`）；`AddExposure` / `ApplyDailyExposureTick`；`ApplyFavorDelta` / `GainWeeklyFavor`（每周 +20 上限，晋升 +20 不受上限）；`TryAccrueAddiction` / `AddAddictionReduction` / `CommitPendingAddiction`（三来源合计 +3、结算 0–12、归 0 回白并置感谢）；`CalculateRank` / `CompleteOpportunity`（1..6，⑦ 不参与）；服务扣费表与越权 `50 × 越级等级`。
- `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`、`Program.cs`：零外部框架的离线单测控制台工程（`net10.0`），链接 `Core/LunState.cs` 与 `Core/LunRules.cs`；8 组 192 条断言，逐条输出输入/期望/实际，失败退出码 1。

### 配套
- `.gitignore`：新增 `tests/**/bin/`、`tests/**/obj/`。
- `docs/plans/m1-implementation-plan.md`：状态改为已确认、按 M1-A / M1-B / M1-C 分批；补充四项特别注意与提交要求。
- `tests/reports/m1-a/`：批次报告与本批原始编译/测试输出（`report.md`、`build-mod.txt`、`build-tests.txt`、`test-output.txt`）。

### 验证（离线，未进入游戏）
- 游戏工程 `dotnet build src/PlotExpansion/PlotExpansion.csproj -c Release -p:SkipModInstall=true`：0 警告 0 错误，退出码 0；产物 DLL 21,504 字节，SHA256 `942b90daa78d933de73a49ee8b0e6b4388b697a3ec50e20b4a9644eab1fb1172`。因 `SkipModInstall=true`，游戏 `Mods\PlotExpansion\` 中仍为 M0 版 DLL（`81e6524e…793260c46`），未部署。
- 测试工程 `dotnet build`：0 警告 0 错误；`dotnet run -c Release --no-build`：PASS 192 / FAIL 0，退出码 0（首次运行 190/192 为两条期望字符串格式 `0/0` vs `0/0.0`，仅改测试期望后复跑全过）。
- 未修改 `Main.cs`、`DebugPanel.cs`、`PlotExpansion.csproj`、`manifest.xml`、规格与设计数值；未启动游戏、未接触存档；`mod-scan` 与游戏内验证留 M1-C；M1 整体未完成、未验收。

---

## [0.1.0 · M1 · plan] · 2026-12-23 · 归档 M1 实施计划（待确认）

- 新增 `docs/plans/m1-implementation-plan.md`：M1「存档与规则内核」的现状检查（M0 已有内容与缺口）、预计新增/修改文件、§5.1 数据结构、纯函数规则层、读档/坏档保护/会话防护、F9 调试面板、离线单测与游戏内验收方案、本阶段明确不做范围。状态：待用户确认，尚未开始编码。
- `README.md`：快速入口加入 M1 实施计划链接。
- 未改任何 C# 源码、规格、设计文档或剧情数值。

---

## [0.1.0 · M0 · docs] · 2026-12-23 · 规格状态收尾：M0 已完成，M1 及后续尚未完成

- `docs/specs/len-v0.1-implementation-spec.md`：§9 开头进度说明改为「M0 已完成并验证通过（M0-01–M0-08）；M1 及后续里程碑尚未完成、尚未验证」；§10.1 留档说明与“确认规格并开工”一行改为已完成状态；§11「下一步」与结尾同步为进入 M1、后续未完成；顶部验证条目补到 M0-01–M0-08。
- 未修改任何已确认的剧情规则、数值、技术方案或开发顺序。

---

## [0.1.0 · M0 · repo] · 2026-12-23 · 仓库整理：归档实现规格，移除本机路径与凭据风险

### 文档
- 新增 `docs/specs/len-v0.1-implementation-spec.md`：审核通过的《伦警官线 v0.1 实现规格与开发计划》（含 2026-12-23 的 11 条决议、Spike S-01 验证方案、M0–M11 开发顺序；归档时脱敏本机路径）。
- `README.md`：快速入口加入实现规格；`docs/` 说明改为含规格。
- `docs/story/story-flow.html`：删除保存时生成的 `file:///C:/...` 注释行。

### 工程配置
- `PlotExpansion.csproj`：移除硬编码的游戏安装路径；游戏目录改为读取被忽略的 `local.props`（或 `-p:GameDir=...`），缺失时给出明确报错；新增 `-p:SkipModInstall=true` 仅编译开关。
- 新增 `src/PlotExpansion/local.props.example`（模板，入库）；`local.props`（本机真实路径，不提交）。
- `src/PlotExpansion/README.md`：构建与存档路径改为通用写法，补充 `local.props` 准备步骤。
- `.gitignore`：新增本地配置与凭据排除（`local.props`、`.env*`、`*.key`、`*.pem`、`id_rsa*`、`id_ed25519*`、`secrets.json` 等）。

### 验证
- `dotnet build -c Release -p:SkipModInstall=true`（.NET SDK 10.0.405）：0 警告 0 错误；产物 `PlotExpansion.dll` SHA256 `c02bbaf875291daba92eab64b130618a5988da4439f41c422bf04a3dafc37cbf`。
- 未改任何 C# 源码；原版游戏文件与正式存档未改动；游戏运行期间未覆盖已部署 DLL。
- 游戏关闭后重新部署（`dotnet build -c Release`）：0 警告 0 错误；新 DLL 已写入 `Mods\PlotExpansion\`，编译产物与部署副本一致，SHA256 `81e6524e3147b39ac05fe6482d905243863e2e7f3a8e4d640c7465b793260c46`；以 `-p:Deterministic=true` 连续两次 `-t:Rebuild` 哈希一致。

---

## [0.1.0 · M0] · 2026-12-23 · 工程骨架（可加载、可日志、可 F9）

### 新增代码（`src/PlotExpansion/`）
- `PlotExpansion.csproj`：`netstandard2.1` 工程，引用游戏 `Assembly-CSharp.dll` / `UnityEngine*.dll`（不复制进包）；构建后自动复制 DLL 与 `manifest.xml` 到 `Mods\PlotExpansion\`（不改原版文件）。
- `manifest.xml`：ID `plot_expansion`、名称 `Plot Expansion`、版本 `0.1.0`、适用 `1.0.1`、无额外能力、程序集 `PlotExpansion.dll`。
- `Main.cs`：`IMod` 入口，只做 `Init` / `OnEnable` / `OnDisable` 日志与注册/注销调试面板；无顾客、无对话、无存档、无交易。
- `DebugPanel.cs`：F9 独立面板「Plot Expansion · M0」，两列「状态」「测试」：打印模组信息、打印当前日期（只读 `StoreStation.GetDayCounter()`）、写一条测试日志。
- `README.md`：构建、部署、游戏内验证与测试纪律。
- `tests/screenshots/`：M0 实机截图 4 张。

### 验证（2026-12-23，游戏 1.0.1.5 / buildid 27316719）
- `dotnet build -c Release`（.NET SDK 10.0.405）：成功，0 警告 0 错误；DLL `7680` 字节，SHA256 `30eb7e347703523a3a02c92376d1b7d47de1cba2b96b20e40bbb3f321603d90`。
- 模组菜单：`Plot Expansion / garsbary / 0.1.0 / 适用 1.0.1 / 权限：无`，激活并重启后正常加载。
- F8 日志：`Init`、`OnEnable：加载成功，游戏版本=1.0.1.5`、`F9 调试面板已注册`、`[ModLoader] Initialized`、退出时 `OnDisable`；无 Error。
- F9 面板与 3 个按钮全部成功；打印当前日期得到 `D27`。
- `mod-scan plot_expansion`：`methods scanned: 18`，`declared: none`，`detected: none`，`manifest covers everything detected`，无拒绝/警告项。
- 测试存档隔离：原 D27 测试用存档目录测试前备份、退出后还原，逐文件 SHA256 与测试前一致。

### 文档 / 命名同步
- 越界命名统一：`addictionTier`（成瘾档，0–3）与 `dailyExposureRate`（每日越界增量，0/1/1.5/2）区分；公式统一 **`E = V + 5 × dailyExposureRate`**。同步 `tests/test-log.md` 与仓库 `docs/` 中公式。
- 规格新增/固化 Spike S-01 验证安排与备用方案（同客户切换 / 同日连续子来访 / 对话回调直收）；**M0 不实现**，M2 才做最小验证。
- `tests/test-log.md`：新增 M0-01–M0-06 全通过；T-01 置「通过」。

---

## [v14] · 2026-12-21 · 伦警官线：周五三段式 + 服务重做 + 越界公式

### 周五到访改为三段
- **开场**：戒瘾感谢（上次灰线、这次回白）→ 解释晋升 + 报级 + **口头提新功能**（两线都只说、不演示）→ **盘查预警**（1 级起，到店好感 ≥30 才自动播；<30 跳过不补报）。
- **购买**：预算 = 随机(10–50) + 2 × 天数 + 25 × 警衔；预算内、清单上的都收；白线 = 食物 + 烟；灰线 = 食物、水（检测芬太 / 梦帽菇萃取液且欣快感微弱以上才收）、烟、酒、止痛药；赛纳普斯 / 奥克莫吸第一次摆上先吐槽、之后照收；梦魇菇萃取液不收。
- **近况三选一**：「……行，先这些。对了，最近怎么样？」→ 需要帮助 / 交违禁品 / 没事；用完一项后只给剩余项 + 常驻「算了」；点「没事」伦才走。
- 按铃：购买阶段按铃 = 进入近况；进入近况后按铃失效。

### 服务与模块
- **盘查替换**（2 级，−10 / +1）：伦亲自来盘查，只转一圈做样子；演完进正常冷却；不影响内部清查与例行评查。
- **物资自取**（3 级，−20 / +2；5 级，−40 / +4）：需已翻出垃圾场隐蔽储物格；下周一刷入，不限期、免费；L3 池不含食物。
- **证据消除**（4 级，−30 / +3）：次日夜间生效，按王尔德善后人 II 级水平；夜间播报优先于王尔德善后人；灰线另付 `50 × 越级等级` 的成瘾品，越级 >0 才 +1 成瘾。
- **越权**（灰线）：按目标等级扣好感、越界 +1；成瘾档 1/2/3 分别可越 1/2/3 级。
- **交违禁品**：每次周五 1 次；点一次交易收全部违禁品 / 赃物，+10；白线收所有；灰线收所有但一小瓶梦尘与芬太片留作自用；累计 500 在对话结束结算，下周五报 3 级。
- 灰线晋升演示台词全部删除。

### 数值与触发
- 成瘾：每次来访最多 +3（购买 +1 / 交违禁品 +1 / 越权 +1）；酒不加也不是成瘾品；对话结束统一结算；菜单按到店快照。
- 越界：服务按目标等级 +1/+2/+3/+4，越权再 +1；灰线每日按成瘾档 +1 / +1.5 / +2；每周五对话结束判 `V ≥ 30` 或 `E = V + 5d ≥ 30` → 清零并冻结每日增长至下周三清查结束，周日纸条、下周三督察上门。
- 例行评查挪到**报 3 级的周五后的周六**（白线一次）；同周撞车顺序：周六评查 → 周日纸条 → 下周三清查。
- ② 换警棍电池挪**周二**（灰线 D30 / 白线 D44）；⑥ 社区维稳固定**周六、周日、周一**；⑦ 屠夫巡逻日待定。
- 白→灰三次机会（D12 / D16 / D23）为前期唯一事件，用完即止；回白后不再转灰。
- 规则只作用于开始分灰白线、每周五到访之后。

### 流程图 / 文档
- 流程图升至 v14：21 泳道 / 182 节点 / 165 边；`lun` 泳道 51 卡 = A 15 / 中 20 / B 16；新增 `lw44`、`lg30`、`lun_r8`；`lun_s4` 挪到 `lw82` 之后。
- 新增《伦警官线·剧情总览》（面向策划）。

---

## [v13] · 2026-12-21 · 越界与内部清查合并

- 越界与内部清查合并为一张说明卡 `lun_s2`（约 D42，灰线 B 行），删除 `lun_s3`。
- 流程图：21 泳道 / 179 节点 / 163 边；`lun` 48 卡。

## [v12] · 2026-12-20 · 逐周五列卡 + 五句骨架

- 周五定访逐周列卡；固定开场五句骨架；白线也报 `x` 天；例行评查挪到晋升③次日（v14 再改）；灰线酒 / 止痛药并入购买句；按铃特例（第一次按铃只结束购买）。

## [v11] · 2026-12-20 · 总则上时间线、数值按分支归位

- 「7 次晋升机会总则」上时间线并排在 D20 之前；成瘾 / 越界 / 内部清查移到灰线分支，例行评查移到白线分支。

## [v10] · 2026-12-19 · 晋升机会并入分支

- 机会②–⑦ 六张事件卡只放在白 / 灰分支，删除主线上的重复卡。

## [v9] · 2026-12-19 · D23 分叉

- D23 之后由紫卡 `lw0` / `lg0` 直接分为白线 A 行与灰线 B 行。

## [v8] · 2026-12-19 · 并回单泳道

- 取消 `lun_white` / `lun_grey` 两条支线泳道，全部并回「伦警官」单泳道三行排版。

## [v7] · 2026-12-19 · 周五定访 + 白灰两线

- 伦警官改为每周五固定到访；区分白线 / 灰线两套流程。

## [v6] · 2026-12-19 · 晋升 / 服务 / 数值体系进图

- 新增「晋升与服务」「数值与清查」两条泳道；补 7 次晋升、1–5 级服务、越权、成瘾 / 越界 / 清查 / 评查。旧版晋升演示「白说灰做」为当时口径（v14 已删）。

---

## 仓库

### 2026-12-22 · 初始化
- 建立 `Plot-Expansion` 仓库与目录结构（`docs/`、`src/`、`tests/`、`CHANGELOG.md`）。
- 归档现有设计：伦警官线 v14、屠夫线、剧情时间线、变量说明、依赖关系、决策记录；流程图 v14 收入 `docs/story/story-flow.html`。
- 精简 README 首页：改为快速入口表 + 四条原则 + 修改约定，移除重复的目录说明、进度表与待定清单（收归各文档）。
- `src/` 与游戏内测试尚未开始。
