# 项目状态

**M1 已由创作者正式验收。S-01 核心验证已通过，M2 基础交互已合入，M3 分支待复核。** M1 验收覆盖规则内核、存档防护、手动写入、原版落盘和跨进程读回。已知限制随验收保留。详见 [M1 验收记录](tests/reports/m1-c/m1-acceptance.md)。

| 项目 | 当前状态 | 下一步 |
|---|---|---|
| M1 | 已验收。离线 1187 项通过，正式存档已恢复并通过整目录核验 | 保留现有证据和复现条件 |
| M2 | [基础实机记录](tests/reports/m2-interaction/live.md)，当时白线取消回菜单仅为演示 | [新增交互审查](docs/specs/len-interaction-review.md)，先核成交前拦截和盘查出口 |
| 伦警官台词 | [67 ID 初稿](https://github.com/garsbary/Plot-Expansion/blob/b244588b1783d049284f215fd015433703715f60/docs/specs/len-dialogue.md) 独立分支 | 剧情窗口维护定稿、已选与候选，分批接入 |
| M3 与保存 | [日程分支证据](https://github.com/garsbary/Plot-Expansion/blob/60d89068e51f7b57f2cafa88c88ad8a4fb3d62fa/tests/reports/m3-schedule/live.md)，仅日程变更接入保存，尚未合并 | 复核最终版早期字段跨进程、旧档兼容和拒收路径，再扩展保存范围 |
| 已知覆盖限制 | 主菜单 F9 无法触达、部分日志缺失、Game Over 和多模组隔离等已有记录 | 在相关改动触及对应路径时安排针对性复测 |

**已定排期**　[D-62、D-63](docs/decisions/decisions.md) 规定 D26 首次定访、D29 值夜班、白 D36 / 灰 D41 换电池。中途回白不丢失、不重复。日程与晋升待 M3 / M9 实现和验证。

**统筹窗口的下一次检查**　核 M3 证据、O-09–14 定案与 S-08-B / S-09 可行性，独立合并，不把探针带进发布包。

全局顺序见 [路线图](ROADMAP.md)，各窗口的操作约定见 [协作说明](docs/CONTRIBUTING.md)。
