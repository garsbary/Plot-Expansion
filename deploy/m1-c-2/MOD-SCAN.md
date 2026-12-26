# mod-scan 检查说明与结果（M1-C-2 准备阶段）

## 1. 本轮结果（必须如实记录）

- **执行状态：未执行（NOT RUN）**。
- 原因：`mod-scan plot_expansion` 是游戏内开发工具命令，需要在游戏中运行；本轮为准备阶段，指令明确禁止启动游戏、部署 DLL 或执行实机测试。
- 因此本包不包含 `mod-scan` 实机输出，也不宣称 `mod-scan` 通过；`mod-scan` 是 M1-C-2 正式执行后的第一个验证项（对应 T-C-01）。

## 2. 正式执行时的操作步骤（待授权后）

1. 完成候选包部署（仅测试准备完成后、获得 M1-C-2 授权时；部署前按备份脚本整目录备份并校验）。
2. 启动游戏（测试环境启用 `dev.txt`），进入主菜单/测试槽后通过游戏内控制台（F8）执行：

   ```text
   mod-scan plot_expansion
   ```

3. 将完整输出（或可读截图）保存到 `tests/screenshots/` 或 `tests/reports/m1-c-2/`，并把关键行摘录到 `tests/test-log.md` 的 M1-C 条目。

## 3. 通过标准（M1-C-2 T-C-01 / 方案 §4 M1-C-2）

- `author: "garsbary"`；
- `game versions: 1.0.1 (covers 1.0.1.5)`（以实际游戏版本为准）；
- `assemblies: PlotExpansion.dll`；
- `declared: none`、`detected: none`，且 `manifest covers everything detected`；
- 无被拒绝的能力声明（`<Capabilities />` 为空）、无异常/报错。

## 4. 静态预检结果（本轮已完成，仅静态/离线）

| 检查项 | 结果 | 依据 |
|---|---|---|
| 候选 DLL 存在且哈希记录 | 通过（离线）：107,008 字节，SHA256 `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`（审查修订后唯一候选：固定 `SourceRevisionId=4774775...` + `EnableSourceLink=false`） | `deploy/m1-c-2/SHA256SUMS.txt`、`tests/reports/m1-c-2/dll-hash-investigation.md` |
| manifest XML 可解析 | 通过：根 `Manifest`，ID `plot_expansion`，名称 `Plot Expansion`，版本 `0.1.0`，作者 `garsbary` | `deploy/m1-c-2/manifest.xml` |
| 游戏版本声明 | 通过：`<GameVersions><Version>1.0.1</Version></GameVersions>` | 同上 |
| 程序集声明 | 通过：仅 `PlotExpansion.dll`（无未声明额外 DLL） | 同上 |
| 前置/能力声明 | 通过：`<Prerequisites />` 为空、`<Capabilities />` 为空 | 同上 |
| 生产源码反射/动态代码静态检索 | 未发现 `System.Reflection`/`Emit`/`DynamicMethod`/`Harmony` 等直接引用（仅在 `obj/` 自动生成的 `AssemblyInfo.cs` 中出现程序集特性） | 静态 `grep`（排除生成文件） |
| 历史基线 | M0 实机 `mod-scan plot_expansion` 通过（`methods scanned: 18`、`declared: none`、`detected: none`、`manifest covers everything detected`） | `tests/test-log.md` M0-05；仅历史参考，不代表 M1-C-1 候选包结果 |

**结论**：静态预检未发现 manifest 声明缺口；`mod-scan` 官方结果必须等 M1-C-2 实机执行后填写，当前状态为未执行/未验证，不能写成通过。
