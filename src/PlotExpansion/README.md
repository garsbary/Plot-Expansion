# PlotExpansion（M0 工程骨架 + M1-A rev2 规则内核）

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](../../tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

这是《深空当铺》剧情扩展模组的 C# 工程。**M0 工程骨架已完成并实机验证**（游戏内当前部署的仍是 M0 版 DLL）；**M1-A rev2 纯数据模型与规则（`Core/LunState.cs`、`Core/LunRules.cs`）已实现，通过 ChatGPT 独立代码审查与创作者正式验收、离线测试 401 PASS / 0 FAIL，但尚未接入 `Main.cs` / `DebugPanel.cs`，未部署、未实机验证**。M1-B（存档系统）尚未开始。

## M0 包含什么

- 官方 `IMod` 入口：`Main.cs`（只做初始化、日志、注销）。
- `manifest.xml`：模组 ID `plot_expansion`、程序集 `PlotExpansion.dll`、游戏版本 `1.0.1`（本机 1.0.1.5）。
- F9 调试面板：`DebugPanel.cs`（3 个只读/测试按钮，不修改任何游戏数据）。
- 构建后自动把 DLL 与 `manifest.xml` 复制到 `<游戏安装目录>\Mods\PlotExpansion\`。
- 当前入口与部署形态**不包含**任何伦警官剧情、顾客、对话、存档读写或交易逻辑；`Core/` 下的 M1-A rev2 规则内核尚未接入入口。M1-B / M1-C 及后续阶段再加。

## 构建

需要 .NET SDK（8 或更高；本工程验证用 10.0）、Windows 与通过 Steam 正常安装的《深空当铺》。**仓库不包含游戏原版 DLL，也不包含任何本机绝对路径。**

1. 准备本机游戏目录配置（二选一）：
   - 复制同目录的 `local.props.example` 为 `local.props`（已在 `.gitignore` 中排除，不会被提交），把 `GameDir` 改成你的游戏安装目录；
   - 或者不建文件，构建时传参：`-p:GameDir="X:\...\Probably Stolen"`。
2. 在工程目录执行：

```powershell
dotnet build -c Release
```

- 产物：`bin\Release\netstandard2.1\PlotExpansion.dll`，同时已自动复制到 `<游戏安装目录>\Mods\PlotExpansion\`。
- 只想验证编译、不写入游戏目录时加 `-p:SkipModInstall=true`（例如游戏正在运行或 CI 场景）。
- 编译缓存（`bin\`、`obj\`）与 `local.props` 均不纳入版本管理。

## 进入游戏验证（M0）

1. 在游戏目录（与 `Probably Stolen.exe` 同级）放一个空文件 `dev.txt`（启用 F8/F9 开发工具）。测试完可删除；不随模组发布。
2. 启动游戏 → 模组菜单 → 启用 **Plot Expansion**（首次本地模组需要一次“审核并启用”；之后可开“开发者模式”省去每次重编译重新批准）→ 按提示重启/继续。
3. F8 控制台应看到 `[Plot Expansion] Init...` / `OnEnable：加载成功，游戏版本=...`。
4. F9 → Special 列出现 **Plot Expansion · M0** 按钮 → 进入后有两列「状态」「测试」：
   - 「打印模组信息」→ F8 输出模组 ID/名称/版本/游戏版本。
   - 「打印当前日期」→ 进存档后在店里按，输出 `D` 天数；在主菜单按会提示读不到。
   - 「写一条测试日志」→ F8 输出时间戳。
5. 正常退出游戏，F8 应记录 `OnDisable` 卸载日志。

## 测试纪律

- 不动正式存档：测试前先备份存档目录（Windows 下为 `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\`）下的存档文件，或新建一个专门测试档。
- 不改原版游戏文件：本工程只写 `Mods\PlotExpansion\`，不改 `Managed`、`resources` 等。
- 所有测试结论记录在仓库 `tests/test-log.md`。
