# PlotExpansion（M0 工程骨架）

这是《深空当铺》剧情扩展模组的 C# 工程，当前只完成 **M0：工程骨架**。

## M0 包含什么

- 官方 `IMod` 入口：`Main.cs`（只做初始化、日志、注销）。
- `manifest.xml`：模组 ID `plot_expansion`、程序集 `PlotExpansion.dll`、游戏版本 `1.0.1`（本机 1.0.1.5）。
- F9 调试面板：`DebugPanel.cs`（3 个只读/测试按钮，不修改任何游戏数据）。
- 构建后自动把 DLL 与 `manifest.xml` 复制到 `E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\PlotExpansion\`。
- **不包含**任何伦警官剧情、顾客、对话、存档字段或交易逻辑（M1 起再加）。

## 构建

需要 .NET SDK（8 或更高；本工程验证用 10.0）。本机已装到用户目录 `C:\Users\garsbary\.dotnet`，需先加入 PATH 或直接用完整路径：

```powershell
$env:PATH = "C:\Users\garsbary\.dotnet;" + $env:PATH
cd "C:\Users\garsbary\WorkBuddy\2026-11-19-23-31-47\Plot-Expansion\src\PlotExpansion"
dotnet build -c Release
```

- 若游戏不在 E 盘默认位置：加 `-p:GameDir="你的游戏目录"`。
- 产物：`bin\Release\netstandard2.1\PlotExpansion.dll`，同时已复制到游戏 `Mods\PlotExpansion\`。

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

- 不动正式存档：测试前先备份 `C:\Users\garsbary\AppData\LocalLow\Questing Goose Studio\Probably Stolen\` 下的存档文件，或新建一个专门测试档。
- 不改原版游戏文件：本工程只写 `Mods\PlotExpansion\`，不改 `Managed`、`resources` 等。
- 所有测试结论记录在仓库 `tests/test-log.md`。
