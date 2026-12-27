# 深空当铺 · 剧情扩展（Plot Expansion）

《深空当铺》（Probably Stolen）的非官方剧情模组。项目为伦警官、屠夫与其他角色新增长期互动，并扩展买下店铺后的剧情目标。

## 安装与试用

当前处于开发阶段，首个公开剧情版尚未发布。开发构建已在 VERSION 102-Rev2 上验证。开发者可按[构建说明](src/PlotExpansion/README.md)生成本地 DLL，将它与配套的 `manifest.xml` 放入游戏的 `Mods/PlotExpansion/`，再在游戏的模组列表启用。建议使用独立测试存档尝试调试功能。

当前构建包含规则、存档服务和 F9 调试面板。F9 的模组保存先写入当前存档对象，再由游戏保存流程写盘。完整剧情及自动跟随原版保存仍在后续开发范围。

## 项目入口

| 查阅内容 | 文件 |
|---|---|
| 开发顺序与版本 | [路线图](ROADMAP.md) |
| 当前进度与下一步 | [项目状态](PROJECT-STATUS.md) |
| 剧情、台词与功能 | [设计规格](docs/specs/README.md) |
| 已确认规则与修订 | [决定记录](docs/decisions/decisions.md) |
| 测试及详细证据 | [测试索引](tests/test-log.md) |
| 版本变更 | [变更记录](CHANGELOG.md) |
| 多窗口交接和审查 | [协作说明](docs/CONTRIBUTING.md) |
