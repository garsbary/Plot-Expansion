# 项目状态

**总控增量复核**　编码分支 f6293de 已复跑 5076/0，按旧规则保留阶段证据。D-92–95 尚需增量开发和实机回归。剧情远端 01d527a 未含本轮本地稿。未合并，未整体验收。详见[复核记录](docs/specs/len-service-shutter-review.md)。

**M1 已由创作者正式验收。S-01 核心验证已通过，M2 基础交互已合入，M3 分支待复核。** M1 验收覆盖规则内核、存档防护、手动写入、原版落盘和跨进程读回。已知限制随验收保留。详见 [M1 验收记录](tests/reports/m1-c/m1-acceptance.md)。

| 项目 | 当前状态 | 下一步 |
|---|---|---|
| M1 | 已验收。离线 1187 项通过，正式存档已恢复并通过整目录核验 | 保留现有证据和复现条件 |
| M2 | [基础实机记录](tests/reports/m2-interaction/live.md)，当时白线取消回菜单仅为演示 | [新增交互审查](docs/specs/len-interaction-review.md)，已有拦截与模拟，补实际议价和普通客实售 |
| 伦警官台词 | [01d527a](https://github.com/garsbary/Plot-Expansion/blob/01d527af488678b671250e3538b327d5ca0a1c63/docs/specs/len-dialogue.md) 119 个唯一 ID，含 D29 逐字稿 | 剧情窗口按 D-88–90 替换后续周五旧播报草案 |
| M3 / M4-A | [0c20422](https://github.com/garsbary/Plot-Expansion/blob/0c20422fb7dc36dd88a5c230c2db4dd5c0bd7c2a/tests/reports/m3-schedule/early.md) 已含 D21/D26 与前期联动，[55c2f1b](https://github.com/garsbary/Plot-Expansion/blob/55c2f1bc79315281be17b357fa30c65ed2da5197/tests/reports/m3-schedule/interrupt.md) 承接商品分类和中断恢复。均未合入 main | 复核自然推进、真实举报、记忆和周字段读回，保留已有证据 |
| 已知覆盖限制 | 主菜单 F9 无法触达、部分日志缺失、Game Over 和多模组隔离等已有记录 | 在相关改动触及对应路径时安排针对性复测 |

**已定排期**　[D-62、D-63](docs/decisions/decisions.md) 规定 D26 首次定访、D29 值夜班、白 D36 / 灰 D41 换电池。中途回白不丢失、不重复。日程与晋升待 M3 / M9 实现和验证。

**总控复核**　main 570c98d。M4 分支报告核心 4305、日志 39 通过，定向跳日与回放不等于自然全流程。M3 尚未整体验收。

**下一步**　M4 接入已定稿事件并复核快照，独立完成 U-12/26 播报状态和 D29 专访。S-05 仅核查委托生命周期，禁止先改触发值。未决 O-10、12–14、17–20 见[决定](docs/decisions/decisions.md)。保留探针分支独立，合并时保留双方测试索引。

全局顺序见 [路线图](ROADMAP.md)，各窗口的操作约定见 [协作说明](docs/CONTRIBUTING.md)。
