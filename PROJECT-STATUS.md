# 项目状态

**M1 已由创作者正式验收。S-01 核心验证已通过，M2 基础交互已合入，M3 分支待复核。** M1 验收覆盖规则内核、存档防护、手动写入、原版落盘和跨进程读回。已知限制随验收保留。详见 [M1 验收记录](tests/reports/m1-c/m1-acceptance.md)。

| 项目 | 当前状态 | 下一步 |
|---|---|---|
| M1 | 已验收。离线 1187 项通过，正式存档已恢复并通过整目录核验 | 保留现有证据和复现条件 |
| M2 | [基础实机记录](tests/reports/m2-interaction/live.md)，当时白线取消回菜单仅为演示 | [新增交互审查](docs/specs/len-interaction-review.md)，已有拦截与模拟，补实际议价和普通客实售 |
| 伦警官台词 | [94 ID 第二轮审阅稿](https://github.com/garsbary/Plot-Expansion/blob/8912160922d4bae94f9a4241360dc674c8c73e75/docs/specs/len-dialogue.md) 独立分支 | 剧情窗口维护定稿、已选与候选，分批接入 |
| M3 与保存 | [日程分支证据](https://github.com/garsbary/Plot-Expansion/blob/09fc704728a6af67d5c2f2e6e90a9fed7ff5a563/tests/reports/m3-schedule/final.md)，仅日程变更接入保存，尚未合并 | 原三项读回已有证据，补 D12 与周字段实机读回、自然排队和强离收尾 |
| 已知覆盖限制 | 主菜单 F9 无法触达、部分日志缺失、Game Over 和多模组隔离等已有记录 | 在相关改动触及对应路径时安排针对性复测 |

**已定排期**　[D-62、D-63](docs/decisions/decisions.md) 规定 D26 首次定访、D29 值夜班、白 D36 / 灰 D41 换电池。中途回白不丢失、不重复。日程与晋升待 M3 / M9 实现和验证。

**2026-12-30 总控复核**　main 570c98d。M3 09fc704 通过本轮证据范围复核，未整体验收。D-61 核心 3825、日志 39 通过，详见[离线报告](https://github.com/garsbary/Plot-Expansion/blob/09fc704728a6af67d5c2f2e6e90a9fed7ff5a563/tests/reports/m3-schedule/weekly.md)。S-09-A、S-08-B 在 ca55dea，分自 2be8b6c，不含最新周额度提交。见[实机索引](tests/test-log.md)。

**下一步**　先整合总控和剧情文档，再在独立集成分支核 M3，手工保留测试索引双方条目。两条 spike 只引用证据，不整分支合入。可先做独立购买分类与 S-09-B，定稿合入后再接文字。[D-83–86](docs/decisions/decisions.md) 已定。先落实 D21 唯一第三访、D26 越界起算与 D12 谢药条件，再核购买与上缴共用盘查。09fc704 仍是旧排期实现。O-10、12、13、14 未决部分保留。

全局顺序见 [路线图](ROADMAP.md)，各窗口的操作约定见 [协作说明](docs/CONTRIBUTING.md)。
