# M1-C-2 工作记录 | T-C-03 首次读取修复

2026-12-27 · 代码提交 [2c8c584](https://github.com/garsbary/Plot-Expansion/commit/2c8c58484489dab3610f45a99bfe7ef7c8324fa8) · MOD 0.1.0

**已完成代码修复、自审及离线回归。尚未部署，实机 T-C-03 保留原失败记录。** 本轮获准排查、修复并将代码和工作记录推送至 main。未操作正式或测试存档，未启动游戏，未修改原有候选包、手册判据、剧情规则、存档结构或夜切流程。

## 复现与判断

旧版首次打印先从 F9 取得第 1 代令牌，读取副本时发现游戏已生成 runID，服务重签第 2 代。原请求仍持第 1 代，服务拒绝一次，服务和面板各报一条警告。再次点击取得第 2 代后成功。这个顺序与 12 月 26 日现场记录相符。新游戏尚未检查原始键，RawTextPresence 为 Unknown 符合设计。

原测试只验证守卫、状态服务和确认逻辑，未编入 DebugPanel。新增测试通过模拟的按钮注册接口取得**实际面板回调**，使用真实状态服务、内存后端和模拟存档对象。先建立空编号、槽位 −1 的会话，再给同一对象赋编号和槽 16，仅点击一次打印。旧代码出现两条警告，修复后只重签一次，概要与完整副本使用同一新令牌，后端 Has、Get、Set 均为 0。未模拟 Unity 调度或实际落盘。

## 改动与自审

|文件|变化及检查点|
|---|---|
|DebugPanel.cs|21 个按钮共用的入口先排除无会话，再取得本次操作可用的令牌，状态概要直接打印它。存档不可用或身份不符时拒绝操作、取消待确认并关闭测试模式。|
|LunStateService.cs|新增内部入口 TryBeginPanelAction。只允许当前令牌对应的同一存档对象从空 runID 变为已分配编号。返回本次重签产生的令牌并复核，避免日志回调换档后把请求交给另一局。换签立即关闭旧测试模式。|
|PlotExpansion.Tests.csproj、Program.cs|把 DebugPanel 源码链接到离线工程并执行第 27 组回归。游戏接口替身仅在测试工程中编译。|
|PanelSessionTests.cs|新增 F9-01 至 F9-10 共 26 项断言，覆盖首次及重复读取、先查日期、首次修改与显式保存、旧请求拒绝、旧确认失效、门禁、换档、停用及日志回调重入。|

还发现旧面板的直接重读路径在对象已更换或已有非空编号被替换时，可能调用读档入口重新绑定。新版在执行前拒绝，模拟用例 F9-07、08 验证了这一点。没有据此认定真实存档曾发生串档。

保留 M1-B-2 的会话隔离。直接传入旧令牌的读、改、存请求仍被拒绝，没有自动重试。15 秒二次确认与实际写入前的独立门禁仍保留。M1-B-3、M1-C-1 的相关实现发生变化，先前验收结论仅适用于原版本。此次是开发者自审，未作独立审查或创作者验收。

## 测试证据

|运行|通过|失败|退出码|
|---|---:|---:|---:|
|原代码 e5353be + 原测试|1161|0|0|
|原代码 + 本次最终测试|1175|12|1|
|修复代码 + 同一套测试|1187|0|0|
|从 2c8c584 导出干净源码再测|1187|0|0|

12 项失败是新增断言中的失败数，有关联的检查会同时失败。原 1161 项始终通过。两次修复后完整输出逐字节相同。参见[旧代码对照摘录](before.txt)、[修复后完整输出](test-output.txt)、[构建输出](build.txt)。

Windows，.NET SDK 10.0.405，Release。隔离工作目录首次编译 MOD 时未指定 GameDir，触发项目配置检查而中止。显式指定后，MOD 和测试工程均 0 警告、0 错误。所有 MOD 构建均指定 SkipModInstall=true。清洁导出与修复目录按下列参数分别重建，DLL 同为 107520 字节，SHA256 为 `5363BDD4E2BB00E1C8AF9C6732CDE1694575DD542067F9845AF1CC5495B851D3`。该值仅标识本次离线构建。已部署 DLL 仍为 `033B4A72…`。

### 复核方法

在导出的代码提交根目录、已配置 GAME_DIR 的 PowerShell 中执行。需本机已具备 SDK、依赖包及游戏程序集。仅编译与离线测试，会生成 bin 和 obj，不会安装到游戏。

```powershell
$revision = '2c8c58484489dab3610f45a99bfe7ef7c8324fa8'
$options = @('-c','Release','-t:Rebuild','-p:SkipModInstall=true',
    '-p:EnableSourceLink=false','-p:Deterministic=true',
    "-p:SourceRevisionId=$revision","-p:GameDir=$env:GAME_DIR",
    "-p:PathMap=$PWD=/_/PlotExpansion",'-p:UseSharedCompilation=false')
dotnet build src/PlotExpansion @options
if ($LASTEXITCODE) { throw 'MOD build failed' }
dotnet build tests/PlotExpansion.Tests @options
if ($LASTEXITCODE) { throw 'Test build failed' }
dotnet tests/PlotExpansion.Tests/bin/Release/net10.0/PlotExpansion.Tests.dll
if ($LASTEXITCODE) { throw 'Tests failed' }
```

## 下一阶段的验收建议

完成代码复核后再批准新候选包、部署和实机复测。旧包不含本次修复。保留原 P-04 与恢复前副本，另做当轮备份。由创作者按手册复测，单独记录主菜单、扫描、首次状态、日期、再次打印及退出证据。检查重签发生在使用新令牌之前、首次完整状态可读、无令牌无效提示、无意外写入。若初始保存前的窗口无法观察，明确记为未观察。任一失败即停止依赖测试，依当轮清单按 P-08 恢复。M1-C-3、自动保存及 M2 仍未启动。
