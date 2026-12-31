# 项目状态

**当前总控复核**　[编码 58bf18c](https://github.com/garsbary/Plot-Expansion/commit/58bf18c65c2c46d972c57af5cd6bd22def215df0) 已更新 D-93/94，关闸、受理历史和三日暴乱取得隔离证据。剧情 5af8ad0 待跟进 D-96–104。只登记规则，正式接入和跨进程回归仍待完成，未合并、未整体验收。[证据与限制](docs/specs/len-service-shutter-review.md) · [权威决定](docs/decisions/decisions.md)

**M1 已由创作者正式验收。S-01 核心验证已通过，M2 基础交互已合入，M3 分支待复核。** M1 验收覆盖规则内核、存档防护、手动写入、原版落盘和跨进程读回。已知限制随验收保留。详见 [M1 验收记录](tests/reports/m1-c/m1-acceptance.md)。

| 项目 | 当前状态 | 下一步 |
|---|---|---|
| M1 | 已验收。离线 1187 项通过，正式存档已恢复并通过整目录核验 | 保留现有证据和复现条件 |
| M2 | [基础实机记录](tests/reports/m2-interaction/live.md)，当时白线取消回菜单仅为演示 | [新增交互审查](docs/specs/len-interaction-review.md)，已有拦截与模拟，补实际议价和普通客实售 |
| 伦警官台词 | [5af8ad0](https://github.com/garsbary/Plot-Expansion/blob/5af8ad032d500cc4fa8a95756a46123f4ba7b736/docs/specs/len-dialogue.md) 已整理 D-92–95 | 下一批按 D-96–104 更新失败巡逻、越级介绍及调查叙述 |
| M3 / M4-A | [0c20422](https://github.com/garsbary/Plot-Expansion/blob/0c20422fb7dc36dd88a5c230c2db4dd5c0bd7c2a/tests/reports/m3-schedule/early.md) 已含 D21/D26 与前期联动，[55c2f1b](https://github.com/garsbary/Plot-Expansion/blob/55c2f1bc79315281be17b357fa30c65ed2da5197/tests/reports/m3-schedule/interrupt.md) 承接商品分类和中断恢复。均未合入 main | 复核自然推进、真实举报、记忆和周字段读回，保留已有证据 |
| 已知覆盖限制 | 主菜单 F9 无法触达、部分日志缺失、Game Over 和多模组隔离等已有记录 | 在相关改动触及对应路径时安排针对性复测 |

**已定排期**　[D-62、D-63](docs/decisions/decisions.md) 规定 D26 首次定访、D29 值夜班、白 D36 / 灰 D41 换电池。中途回白不丢失、不重复。日程与晋升待 M3 / M9 实现和验证。

**总控复核**　main 570c98d。M4 分支报告核心 4305、日志 39 通过，定向跳日与回放不等于自然全流程。M3 尚未整体验收。

**下一步**　M4 核 D29 自然可达性，M9 区分达成、兑现和已播，S-05 只调整目标委托。O-17 暂行，O-19 保留。见[决定与未定表](docs/decisions/decisions.md)。探针独立，合并时保留双方测试索引。

全局顺序见 [路线图](ROADMAP.md)，各窗口的操作约定见 [协作说明](docs/CONTRIBUTING.md)。
