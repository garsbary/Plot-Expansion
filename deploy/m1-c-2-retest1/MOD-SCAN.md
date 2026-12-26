# 复测候选的扫描记录

**游戏内扫描未执行。** 下述静态核对只用于部署前排错。

|项目|离线结果|
|---|---|
|XML|ID 为 `plot_expansion`，作者 garsbary，版本 0.1.0。仅声明 PlotExpansion.dll，前置依赖和能力声明为空。|
|程序集元数据|引用 netstandard、Assembly-CSharp、Newtonsoft.Json。包含 Main、DebugPanel、LunStateService、TestModeGate。未见离线模拟的 ModHelper、Fake 或 Tests 类型。|
|游戏版本|清单保留 1.0.1，上轮运行日志为 1.0.2.2。准备时 Steam Build 为 27617545。原样记录扫描输出，不预填兼容结论。|

正式授权且备份、部署与哈希检查完成后，由创作者打开 F8，运行 `mod-scan plot_expansion`。能在主菜单完成时先在那里留证。若只能进档后执行，先保留首次状态和日期日志，避免丢失首击证据。

记录游戏实际版本、author、game versions、assemblies、扫描方法数、declared、detected、manifest 覆盖结果与全部警告。核对 `declared: none`、`detected: none`、`manifest covers everything detected`。不沿用旧版方法数或扫描结果。若加载、版本兼容、扫描或能力声明有异常，暂停并保留日志，由创作者确认处理。未取得完整结果不能判 T-C-01 通过。
