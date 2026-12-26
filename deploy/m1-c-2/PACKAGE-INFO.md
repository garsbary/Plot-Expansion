# M1-C-2 候选部署包（准备阶段，不是执行授权；2026-12-26 审查修订版）

- 包标识：`plot_expansion-m1-c-2-candidate`
- 状态：**候选部署包 / 准备与审查阶段**；未部署、未启动游戏、未执行 `mod-scan`、未做任何实机测试。
- 验收代码基线（source commit）：`4774775724aff32208444e90741e0cc4b456c8b6`（`4774775`，M1-C-1 R5/R6 修订；ChatGPT 代码审查通过并由创作者 2026-12-26 正式验收）
- 构建时工作区 HEAD（仅记录用，不写入产物元数据）：`c46159c4dc75ff637c56768881fb7b922355fb87`（`c46159c`，准备提交）；本次修订之后构建时 HEAD 变更不影响本包产物（见构建说明与 `tests/reports/m1-c-2/dll-hash-investigation.md`）。
- 源码一致性：`git diff 4774775724aff32208444e90741e0cc4b456c8b6 -- src tests/PlotExpansion.Tests` 为空；`tests/` 仅离线测试与报告，不进入模组包。
- 构建环境：Windows / .NET SDK `10.0.405`（实际命令使用 `dotnet` 可执行文件，未使用其他构建工具）
- **唯一候选部署 DLL**：`PlotExpansion.dll`，107,008 字节，SHA256 **`033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6`**
- 构建命令（未部署，`SkipModInstall=true`）：

```powershell
dotnet build -c Release -t:Rebuild -p:SkipModInstall=true -p:Deterministic=true `
  -p:EnableSourceLink=false `
  -p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6 `
  -v:m src/PlotExpansion/PlotExpansion.csproj
```

> **构建说明（替代上一版 `d0f8ec84...` 候选，原因见调查记录）**：
> 1. 工程未设置 `IncludeSourceRevisionInInformationalVersion=false`，SDK 默认把**构建时 git HEAD** 写入 `AssemblyInformationalVersion`；同时默认启用 SourceLink，会把**构建时 git HEAD** 写进 `obj/.../PlotExpansion.sourcelink.json` 与 PDB，从而影响最终 DLL 哈希（即使已显式传入 `SourceRevisionId` 也仍然如此）。
> 2. 上一版候选 `d0f8ec84...` 是在 HEAD=`3eddbe7`（文档提交）时用 `-p:SourceRevisionId=4774775...` 构建的，重复两次一致；但 HEAD 前进到 `c46159c` 后，同一命令得到 `3fd10ad8...`（仅 SourceLink 引用的 HEAD 由 `3eddbe7` 变成 `c46159c`）。因此 `d0f8ec84...` **依赖构建时的文档 HEAD，不再作为候选部署版本**。
> 3. 本包同时固定 `-p:SourceRevisionId=4774775724aff32208444e90741e0cc4b456c8b6` 并关闭 SourceLink（`-p:EnableSourceLink=false`）。产物中：`AssemblyVersion=1.0.0.0`、`FileVersion=1.0.0.0`、`InformationalVersion=1.0.0+4774775724aff32208444e90741e0cc4b456c8b6`；DLL/PDB 字符串检索不含 `c46159c`、`3eddbe7`、`sourcelink` 或 `githubusercontent`。同一工作区连续两次 `-t:Rebuild` 哈希均为 `033b4a72...`。
> 4. M1-C-1 `4774775` 报告曾记 `a7b88441...`：该次构建日志时间为 13:30:13，早于 `4774775` 提交时间 13:32:29，使用未固定参数的命令，处于未提交修订工作树状态；原 DLL 与原始元数据未留存，无法逐字节复现，只能确认是“构建时点/构建输入未固定”的结果，详细证据、实验与证据缺口见 `tests/reports/m1-c-2/dll-hash-investigation.md`。

- 构建结果：退出码 0，**0 个警告 / 0 个错误**（原始日志见 `build-mod.txt`）。
- 包内文件：

| 文件 | 字节数 | SHA256 | 说明 |
|---|---:|---|---|
| `PlotExpansion.dll` | 107008 | `033b4a720d5eacd206fcdd463948f23ede3056d122e76529d7fe5ee2595542a6` | **唯一候选 Release 程序集**（需要部署的唯一 DLL） |
| `manifest.xml` | 637 | `43eb9c42b390a9e0e5625a88e56540482dd133b5c7741c7b6b65f6cf86220d7b` | 与验收源码 `src/PlotExpansion/manifest.xml` 逐字节一致；ID `plot_expansion`，版本 `0.1.0` |
| `build-mod.txt` | 见 `FILES.txt` | 见 `SHA256SUMS.txt` | 规范构建原始 Release 输出（0 警告 0 错误） |
| `PACKAGE-INFO.md` | 见 `FILES.txt` | 见 `SHA256SUMS.txt` | 本说明 |
| `MOD-SCAN.md` | 见 `FILES.txt` | 见 `SHA256SUMS.txt` | `mod-scan` 未执行声明、静态预检与待执行步骤 |
| `FILES.txt` | 见 `FILES.txt` | 见 `SHA256SUMS.txt` | 包内文件清单（相对路径、长度、SHA256） |
| `SHA256SUMS.txt` | 不列入自身 | — | 上述文件的 SHA256 清单（`sha256sum -c` 可验） |

- 必要依赖文件：**无需额外随包 DLL**。`PlotExpansion.csproj` 对游戏自带的 `Assembly-CSharp`、`UnityEngine`、`UnityEngine.CoreModule`、`Newtonsoft.Json` 均设 `Private=false`；构建输出目录只生成 `PlotExpansion.dll`（另有 `.pdb` 与 `.deps.json` 仅本机调试/构建信息，不随模组部署）。
- 部署方式（**仅在未来获得 M1-C-2 正式执行授权后**）：确认游戏已关闭 → 按手册先用备份脚本整目录备份存档并校验 → 将本包 `PlotExpansion.dll` 与 `manifest.xml` 复制到 `<GameDir>\Mods\PlotExpansion\` 覆盖旧 M0 文件 → 核对部署后两文件 SHA256 与本包一致（DLL 必须以 `033b4a72...` 为准）。**不要用普通 `dotnet build` 自动安装**（会重新按当前 HEAD 生成元数据并改变 DLL 哈希）。**本轮未执行任何部署；当前游戏内仍为 M0 版 DLL。**
- 本包不含 `dev.txt`；`dev.txt` 是本机游戏目录的开发工具标记（0 字节），不随模组分发。
