# 深空当铺 · 剧情扩展（Plot Expansion）

> **当前 M1 状态**　M1-C-4 文档已收尾，M1 整体验收待确认。模组自动保存关闭。实测结果、证据缺口和验收步骤见 [M1 整体验收资料](tests/reports/m1-c/m1-acceptance.md)。下方旧日期的进度记载供历史查阅。

《深空当铺》（Probably Stolen）的非官方剧情 mod 设计仓库：给原版剧情较薄的角色（屠夫、伦警官、通缉犯）补长期剧情与互动，并为买下店铺后的后期提供新目标。

> **当前阶段（2026-12-27）**　M1-C-2 第一轮实机复测已收尾。T-C-01、03、35 通过，T-C-02 因主菜单无法打开 F9 未执行。工作进入第二轮准备。见[实机报告](tests/reports/m1-c-2-retest1/live-report.md)、[第二轮计划](docs/plans/m1-c-2-retest2-plan.md)和[工作记录](docs/CODEX-WORKLOG.md)。
> M0 已实机验证。M1-A rev2、M1-B-1 至 3、M1-C-1 已按原基线验收。伦警官线 v14 与屠夫线为设计稿，剧情功能尚未上线。

## 快速入口

| 想了解 | 看这里 |
|---|---|
| **项目权威交接文档**（规则、阶段、验收状态） | [docs/PROJECT-HANDOFF.md](docs/PROJECT-HANDOFF.md) |
| **小D技术交接文档**（代码、提交、测试证据、新窗口清单） | [docs/HANDOFF-小D.md](docs/HANDOFF-小D.md) |
| 项目目标、阶段与优先级 | [docs/project-plan.md](docs/project-plan.md) |
| 伦警官线 v0.1 实现规格与开发计划 | [docs/specs/len-v0.1-implementation-spec.md](docs/specs/len-v0.1-implementation-spec.md) |
| M1 实施计划（存档与规则内核，已确认） | [docs/plans/m1-implementation-plan.md](docs/plans/m1-implementation-plan.md) |
| M1 成瘾/每日 tick 修订最小代码改动方案（已批准；M1-A rev2 已实施并验收） | [docs/plans/m1-addiction-tick-revision-plan.md](docs/plans/m1-addiction-tick-revision-plan.md) |
| 伦警官线（v14 完整规则） | [docs/character/len.md](docs/character/len.md) |
| 屠夫线（来访、委托、举报后三阶段） | [docs/character/butcher.md](docs/character/butcher.md) |
| 乔治奥 / 索耶 / 埃莉诺 / 杰克逊 | [docs/character/others.md](docs/character/others.md) |
| 第几天发生什么 | [docs/story/timeline.md](docs/story/timeline.md) |
| 可视化流程图（离线单文件） | [docs/story/story-flow.html](docs/story/story-flow.html) · [读图说明](docs/story/story-flow.md) |
| 好感 / 成瘾 / 越界等数值 | [docs/systems/variables.md](docs/systems/variables.md) |
| 角色、剧情之间的依赖与冲突 | [docs/systems/dependencies.md](docs/systems/dependencies.md) |
| 已定决定、待定事项、已撤回方案 | [docs/decisions/decisions.md](docs/decisions/decisions.md) |
| 游戏内验证进度 | [tests/test-log.md](tests/test-log.md) |
| M0 工程与构建说明 | [src/PlotExpansion/README.md](src/PlotExpansion/README.md) |
| 改动记录 | [CHANGELOG.md](CHANGELOG.md) |

## 目录

```
docs/    设计资料（策划可读，不含实现细节）与程序实现规格（docs/specs/）
src/     实际进入游戏的 mod 源码（M0 工程骨架、M1 规则和状态服务、F9 调试面板）
tests/   游戏内验证记录
```

## 四条原则

1. **`docs/` 是设计资料，不是待执行的代码。** 写“玩家看到什么、数值怎么算”，不写类名、方法名、字段名。
2. **`src/` 是真正进入游戏的内容。** 只有能编译、能加载、进过游戏的代码才放这里。
3. **`tests/` 记录哪些内容已经在游戏里验证过。** 没在游戏里跑过的，不算验证。
4. **`decisions.md` 记录已经做出的决定。** 已定的不要反复推翻；要改就新增一条，把旧条标为已撤回。

## 修改约定

- 改设定：同步改对应文档、`decisions.md`（若推翻旧结论）与 `CHANGELOG.md`；改流程图时整份替换 `docs/story/story-flow.html`。
- `docs/` 保持不含实现细节；流程图在浏览器里的编辑只存在本地，导出后覆盖文件才算落库。
