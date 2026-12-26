# PowerShell 5.1 子目录 Junction 递归枚举核查与脚本加固报告（M1-C-2 准备包 r3）

> 日期：2026-12-26；性质：**准备包核查记录，非 M1-C-2 执行授权**。
> 范围：仅针对 `scripts/m1-c-2/` 准备脚本做静态审查与 `%TEMP%` 独立临时目录模拟；未修改已验收 M1-C-1 代码，未部署 DLL、未启动游戏、未访问/修改/备份/恢复真实存档、未运行 `mod-scan` 或任何实机用例。

## 1. 核查问题与直接结论

| 问题 | 结论（区分事实与实现保证） |
|---|---|
| 1. `Get-ChildItem -Recurse -Force -Directory` 遇到子目录 Junction 是否递归进入目标？ | **在本机 Windows PowerShell 5.1 实测：不进入。** 返回项只有 Junction 目录本身（属性 `Directory, ReparsePoint`），没有目标目录内部项。 |
| 2. `Get-ChildItem -Recurse -Force -File` 是否可能枚举 Junction 目标内部文件？ | **在相同实测环境：不会枚举。** 仅返回源目录自身文件；外部目标文件未被枚举。 |
| 3. 原 `Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 的检查顺序是否足以保证不读取/复制目标外部文件？ | **原实现不能作为自身显式保证（虽然本机默认行为未跟随）：** 原 `Get-Manifest` 仅检查枚举到的文件是否重解析点，不检查子目录 Junction；在本机它不会报错而是静默跳过 Junction（未 fail-closed），随后 `Get-DirectoryList` 才抛错；而且备份脚本先创建了备份目标目录，再读取清单；`Copy-TreeNoDelete` 也是先创建目标目录才枚举。若 PowerShell 版本/组件行为不同或有其他路径跟随 Junction，原代码没有在读取/复制前显式拒绝的保证。 |
| 4. 是否已调整？ | **已调整（不修改已验收 C# 代码，仅改准备脚本）。** 备份/恢复脚本均新增 `Get-SafeTree`：**不使用 `Get-ChildItem -Recurse`**，改为显式栈式逐层遍历；每个子项在加入列表/压栈/读取/复制**之前**检查 `ReparsePoint`，命中立即抛错拒绝（`reparse point ... encountered in directory tree; refusing to follow, read, copy, modify, or delete it: <path>`）；不跟随、不读取、不复制、不修改、不删除链接。`Get-Manifest`、`Get-DirectoryList`、`Copy-TreeNoDelete` 全部改用该函数。备份在创建任何备份目录/复制之前完成源树遍历；`Copy-TreeNoDelete` 在创建目标前完成整树校验。 |

## 2. PowerShell 5.1 行为实测证据

- 探针脚本：`scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1`（纯 ASCII，SHA256 `456bb1b6100327f9db1fab0552059680f1d4f21dcd4d0118ef5c71288043a751`）。
- 原始输出：`tests/reports/m1-c-2/ps51-subdir-junction-probe-output.txt`（SHA256 `d2edd09e23e69f9a38878575a59235b6388b53bea4ab3c13dc9528b1f124feac`）。
- 运行环境（原始输出）：`PSVersion=5.1.26100.10248`、`PSEdition=Desktop`、`OS=Microsoft Windows NT 10.0.26300.0`。
- 测试结构（全部在 `%TEMP%` 下新建的独立临时根内）：`src\src_file.txt` + `src\sub_junction`（NTFS Junction 指向同级 `external\`），`external\external_secret.txt` 仅存在于外部目标；探针结束后先非递归删除 Junction 再删除临时根，输出 `cleanup done; temp root exists=False`。

关键原始输出：

```text
link attributes=Directory, ReparsePoint
external direct children count=1
--- Get-ChildItem -LiteralPath <src> -Recurse -Force -Directory ---
count=1
DIR rel=src\sub_junction attrs=Directory, ReparsePoint
directory enumeration entered external target? False
--- Get-ChildItem -LiteralPath <src> -Recurse -Force -File ---
count=1
FILE rel=src\src_file.txt attrs=Archive len=6
file enumeration entered external target? False
--- Get-ChildItem -LiteralPath <src> -Recurse -Force (all) ---
count=2
ALL rel=src\sub_junction attrs=Directory, ReparsePoint
ALL rel=src\src_file.txt attrs=Archive
--- Explicit direct enumeration of the Junction path (shows target is reachable if entered) ---
direct children of junction path count=1
JUNCTION_CHILD rel=src\sub_junction\external_secret.txt
cleanup done; temp root exists=False
```

**解读边界**：
- 已证实（仅针对本机该 PowerShell 5.1 版本）：默认 `-Recurse` 不进入子目录 Junction；显式传入 Junction 路径本身可以访问其目标内容（说明不是目标不可访问，而是递归枚举没有进入）。
- 不能据此断言所有 Windows/PowerShell 5.1 补丁级别或所有重解析类型行为永久一致；因此修订并未停留在“依赖默认行为”，而是改为显式逐层检查并在进入前拒绝（fail-closed）。

## 3. 脚本修订内容（准备脚本，非已验收 C# 代码）

| 脚本 | 修订 | 新 SHA256 |
|---|---|---|
| `scripts/m1-c-2/Backup-SaveDirectory.ps1` | 新增 `Get-SafeTree` 显式栈式遍历并在每个子项前检查 `ReparsePoint`；`Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 改用该遍历；源树清单遍历与 `Get-DirectoryList` 提前到创建备份根/目标目录之前；`Copy-TreeNoDelete` 在创建目标前完成整树校验；保持纯 ASCII、无 BOM。 | `84fc16da85111c3cd6fc39a5a5131624e7217c52230cd48e312195e3e662f5e1`（379 行，15,690 字节） |
| `scripts/m1-c-2/Restore-SaveDirectory.ps1` | 新增同一 `Get-SafeTree`；`Get-Manifest`/`Get-DirectoryList`/`Copy-TreeNoDelete` 改用该遍历；`Copy-TreeNoDelete` 在创建目标前校验整树；恢复目标/备份 payload/安全包前置校验与恢复后校验全部复用；保持 `SafetyRoot` 必填、dry-run 零修改、EXTRA 警告、pre-restore 安全包、失败回滚指令、恢复后实测清单与全一致才报 `RESTORE_VERIFIED_IDENTICAL`。 | `8ad32fe8e84084b803c560bccdc23a944c6f1126f64c060ecc66d4b987bbb9db`（542 行，25,988 字节） |
| `scripts/m1-c-2/Test-Scripts-Simulation.ps1` | 新增 T24（备份源树内子目录 Junction 拒绝，8 断言）与 T25（恢复目标树内子目录 Junction 拒绝，5 断言）；保持 T22 SymbolicLink 条件 SKIP；均只在 `%TEMP%` 独立临时根运行，清理时先非递归删除测试 Junction。 | `a41297bc3de85919997bf2583139ca0c2a77a9a7980fe1d2661060d41916cc7b`（449 行，29,244 字节） |
| `scripts/m1-c-2/Probe-PS51-JunctionBehavior.ps1`（新增，证据工具） | 仅临时目录复现上述 PowerShell 5.1 行为并清理；不接触游戏/存档/仓库内容。 | `456bb1b6100327f9db1fab0552059680f1d4f21dcd4d0118ef5c71288043a751`（73 行，3,638 字节） |

**核心 diff（概念）**：

```diff
+# 显式栈式遍历，不使用 Get-ChildItem -Recurse；每个子项先检查 ReparsePoint 再决定是否压栈/读取
+function Get-SafeTree {
+  param([string]$Root)
+  $rootFull = Get-NormPath $Root
+  ...
+  $stack.Push($rootFull)
+  while ($stack.Count -gt 0) {
+    $current = [string]$stack.Pop()
+    $entries = @(Get-ChildItem -LiteralPath $current -Force)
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
```

备份脚本顺序变化：

```diff
-  [void][System.IO.Directory]::CreateDirectory($backupRootFull)
-  [void][System.IO.Directory]::CreateDirectory($targetDir)
-  ...
-  Write-Log 'reading source manifest BEFORE copy...'
-  $sourceBefore = @(Get-Manifest $sourceFull)
-  $dirsBefore = @(Get-DirectoryList $sourceFull)
+  Write-Log 'reading source manifest BEFORE creating any backup target or copying...'
+  $sourceBefore = @(Get-Manifest $sourceFull)
+  $dirsBefore = @(Get-DirectoryList $sourceFull)
+  Write-Log ('source files=' + $sourceBefore.Count + ', directories=' + $dirsBefore.Count)
+
+  [void][System.IO.Directory]::CreateDirectory($backupRootFull)
+  [void][System.IO.Directory]::CreateDirectory($targetDir)
```

## 4. 新增子目录 Junction 模拟测试（T24/T25）结果

全部模拟测试在 `%TEMP%\PlotExpansion-M1C2-ScriptTest-<GUID>` 独立临时目录执行；**真实存档未被访问/列出/读取/备份/恢复**。完整日志：`tests/reports/m1-c-2/script-simulation-log.txt`（253 行，SHA256 `88b9b257b3163291ec3ae7646b0cb2a829349b29791446d64cbebb9472b00049`）。

- **总计：`SIMULATION_TEST_PASS count=73`（73 PASS / 0 FAIL / 1 SKIP；退出码 0）**；唯一 SKIP 仍为 T22 SymbolicLink 创建权限不足，不宣称覆盖 SymbolicLink。

### T24：备份源目录内子目录 Junction（按审查要求的场景）

结构：临时源目录 `subdir_junction_source` 内含合法测试标记 `saves_index.es3`、`save_1.es3`、`nested\keep.txt`；在源目录内创建 NTFS Junction `linked_external` 指向独立外部目录 `subdir_junction_external`（内含 `external_secret.txt`）。随后运行备份脚本（`-SimulationTest`）。结果：

| 断言 | 结果 |
|---|---|
| 备份拒绝：退出码非 0，输出含 `reparse point ... encountered in directory tree; refusing to follow` 且指向 `linked_external` | PASS |
| 拒绝输出未列出外部目标文件名 `external_secret.txt` | PASS |
| 未创建备份根/目标目录（`subdir_junction_backup_dest` 不存在；脚本在创建任何备份目录前完成源树遍历） | PASS |
| 外部目标目录内容保持 1 个文件且 SHA256/大小未变 | PASS |
| 源目录内容保持 3 个文件且 SHA256/大小未变 | PASS |
| 子目录 Junction 链接本身仍存在且仍为 `ReparsePoint` | PASS |
| Junction 仍可解析到外部目录（1 个外部子项），说明链接未被破坏 | PASS |
| 备份目标中未出现 `external_secret.txt`（未发生复制） | PASS |

### T25：恢复目标目录内子目录 Junction（配套覆盖）

在恢复目标树内创建同类 `linked_external` Junction 指向同一外部目录，执行恢复（`-ExecuteRestore -AllowRemoveExtraTargetFiles`，临时目录模拟）。结果（5 条断言全部 PASS）：恢复在改动目标前拒绝（退出码非 0，输出含目录树重解析点拒绝与 `linked_external`）；恢复目标目录保持原文件集合/哈希且计数等于源基线；外部目录内容不变；Junction 链接保留且为 `ReparsePoint`；未创建 `SafetyRoot`/安全包目录。

**清理**：`finally` 中按记录先对测试创建的每个 Junction 非递归删除链接本身（`[IO.Directory]::Delete($link, $false)`），再删除临时根；日志显示 4 条测试链接均已非递归移除、临时根已删除。清理过程不会遍历进入链接目标。

## 5. 残余风险与未验证事项

- **已实测范围**：本机 PowerShell 5.1.26100.10248 下的 NTFS 目录 Junction（作为源/目标根：T20/T21；作为源/恢复目标内部子目录：T24/T25）。SymbolicLink 因本机非管理员权限无法创建（`TEST_SKIP`）；其他重解析点类型（如挂载点）未构造实测；实现依据 `FileAttributes.ReparsePoint` 统一拒绝，但报告不宣称已实测未覆盖类型。
- **TOCTOU 边界**：遍历校验与实际复制/恢复之间存在理论上的时间窗口；这是本地单用户脚本的常规边界，不防恶意并发修改目录树；若正式执行时检测到源变化（备份前后清单不一致）或恢复后不一致，脚本会失败并拒绝报成功。
- **路径与真实存档**：真实存档目录首次备份/恢复、游戏运行/加载、`mod-scan` 与全部 T-C 实机用例仍未执行；M1-C-2 仍未获正式执行授权；M1-C-3 夜切钩子未执行；自动保存仍未批准。
