# M1-C-2 候选部署包（准备阶段，不是执行授权）

- 包标识：`plot_expansion-m1-c-2-candidate`
- 状态：**候选部署包 / 准备阶段**；未部署、未启动游戏、未执行 `mod-scan`、未做任何实机测试。
- 验收代码基线（source commit）：`4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，M1-C-1 R5/R6 修订；ChatGPT 代码审查通过并由创作者正式验收）
- 文档基线（构建时 HEAD）：`3eddbe7d346ba1cf16295d5d48159eb3470980f5`（`3eddbe7`；仅文档变动）
- 源码一致性：`git diff 4774775724aff32208444e90741e0cc4b456c8b6 -- src tests` 为空；`tests` 仅离线测试与报告，不进入模组包。
- 构建环境：Windows / .NET SDK `10.0.405`（`C:\Users\garsbary\.dotnet\dotnet.exe`）
- 构建命令（未部署，`SkipModInstall=true`）：

```text
dotnet build -c Release -t:Rebuild -p:SkipModInstall=true -p:Deterministic=true -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6 -v:m src/PlotExpansion/PlotExpansion.csproj
```

> **重要构建说明**：本项目未设置 `IncludeSourceRevisionInInformationalVersion=false`，SDK 默认把构建时 `git HEAD` 写入 `AssemblyInformationalVersion`。直接在当前 HEAD（文档提交 `3eddbe7`）构建会把 `3eddbe7` 写进 DLL 并得到不同哈希（`7dafbdd7...`）。为与验收代码提交严格对应，本包显式设置 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6`，生成程序集元数据 `1.0.0+4774775724aff32208444e90741e0cc4b456c8b6`，得到稳定候选产物 `d0f8ec84...`（两次重建哈希一致）。M1-C-1 报告曾记录构建产物哈希 `a7b88441...`，本轮在验收源码树可重复重建得到的是 `d0f8ec84...`，两者不一致；原因未能从仓库证据确认，已列入准备报告风险/待解决项，**部署前须由审查确认采用本包哈希作为部署校验值**。

- 构建结果：退出码 0，**0 个警告 / 0 个错误**（原始日志见 `build-mod.txt`）。
- 包内文件：

| 文件 | 字节数 | SHA256 | 说明 |
|---|---:|---|---|
| `PlotExpansion.dll` | 107008 | `d0f8ec8403a46a1b64ec2c302d0fe991e037bf7eb171d1e521a62aabe93bf268` | Release 候选程序集（需要部署的唯一 DLL） |
| `manifest.xml` | 637 | `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b` | 与验收源码 `src/PlotExpansion/manifest.xml` 逐字节一致；ID `plot_expansion`，版本 `0.1.0` |
| `build-mod.txt` | - | 见 `SHA256SUMS.txt` | 原始 Release 构建输出 |
| `PACKAGE-INFO.md` | - | 见 `SHA256SUMS.txt` | 本说明 |
| `MOD-SCAN.md` | - | 见 `SHA256SUMS.txt` | `mod-scan` 说明、静态预检与待执行结果 |
| `FILES.txt` | - | 见 `SHA256SUMS.txt` | 包内文件清单（路径、长度、SHA256） |
| `SHA256SUMS.txt` | - | （自身不列入） | 上述文件的 SHA256 清单 |

- 必要依赖文件：**无需额外随包 DLL**。`PlotExpansion.csproj` 对游戏自带的 `Assembly-CSharp`、`UnityEngine`、`UnityEngine.CoreModule`、`Newtonsoft.Json` 均设 `Private=false`；构建输出目录只生成 `PlotExpansion.dll`（另有 `.pdb` 与 `.deps.json` 仅本机调试/构建中间信息，不随模组部署）。
- 部署方式（**仅在未来获得 M1-C-2 正式执行授权后**）：确认游戏已关闭 → 整目录备份存档并校验 → 将 `PlotExpansion.dll` 与 `manifest.xml` 复制到 `<GameDir>\Mods\PlotExpansion\` 覆盖旧 M0 文件 → 核对部署后两文件 SHA256 与本包一致。**本轮未执行任何部署；当前游戏内仍为 M0 版 DLL。**
- 本包不含 `dev.txt`；`dev.txt` 是本机游戏目录的开发工具标记（0 字节），不随模组分发。
