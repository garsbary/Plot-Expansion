# M1-B-1 实施报告（模型与 JSON 编解码）

- 批次：M1-B-1「`LunState` 模型补齐 + `LunStateCodec` 严格 JSON 编解码 + 工程引用 `Newtonsoft.Json` + A 组离线测试」
- 日期：2026-12-25
- 代码基线：`0b6ad2c`（M1-A rev2）
- 方案基线：`docs/plans/m1-b-pre-implementation-review.md`（rev4，基线 `6f84724`，批准依据 `2fe9c91`）
- 性质：**仅离线编译与离线单元测试**；未部署、未启动游戏、未读写任何真实存档，未实现 M1-B-2 / M1-B-3。

## 1. 修改文件

| 文件 | 变更 |
|---|---|
| `src/PlotExpansion/Core/LunState.cs` | 新增顶层 `LowPotencyFeedbackPending`（`lowPotencyFeedbackPending`，bool，默认 false）；全部属性加 `[JsonProperty]` 显式映射；仅修正两处过时注释（“合计最多 +3”→“三源各最多 +1（单次来访临时记录最多 3）；按 D-61 每周实际并入成瘾度最多 +2”；`item_pink_alt_injector`→`pink_alt_injector`）；未改任何常量/逻辑/字段名/默认值 |
| `src/PlotExpansion/Core/LunStateCodec.cs` | 新增：三层严格解析（`StrictJsonText` 严格 RFC 8259 扫描 + `JsonTextReader`/`JObject.Load`/`JsonLoadSettings{CommentHandling=Load, DuplicatePropertyNameHandling=Error}` 纵深防御 + 逐字段白名单/类型/范围/枚举/集合校验）；`TrySerialize` 先序列化再走完整校验（失败不产出 JSON、不改状态） |
| `src/PlotExpansion/PlotExpansion.csproj` | 增加 `Newtonsoft.Json` 引用，`HintPath=$(ManagedDir)\Newtonsoft.Json.dll`，`Private=false`（不复制、不打包进 Mods） |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 导入 `src/PlotExpansion/local.props`；`GameDir`/`ManagedDir` 解析与缺失时明确报错；链接 `Core/LunStateCodec.cs`；引用 `Newtonsoft.Json`（`Private=true`，仅复制到被忽略的测试 `bin/`） |
| `tests/PlotExpansion.Tests/Program.cs` | 保留原有 10 组 401 条；新增 8 个测试方法、286 条 A 组断言（A-01…A-21） |
| `tests/reports/m1-b-1/*` | 本报告与原始编译/测试输出 |

明确未改：`LunRules.cs`、`Main.cs`、`DebugPanel.cs`、`manifest.xml`、`.gitignore`、任何正式文档/数值规则。未新增任何游戏生命周期钩子、自动保存、D-61 结算、购买检测/欣快度/毒性/M4 逻辑。

## 2. 编译结果（原始输出见同目录 `build-mod.txt`、`build-tests.txt`）

| 工程 | 命令 | 结果 |
|---|---|---|
| MOD（`src/PlotExpansion/PlotExpansion.csproj`） | `dotnet build -c Release -p:SkipModInstall=true -v:m` | **成功，0 个警告 / 0 个错误**；产物 `bin/Release/netstandard2.1/PlotExpansion.dll`；未安装到 `Mods\PlotExpansion`（`SkipModInstall=true`）；产物目录无 `Newtonsoft.Json.dll`（`Private=false` 生效） |
| 测试（`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`） | `dotnet build -c Release -v:m` | **成功，0 个警告 / 0 个错误**；`Newtonsoft.Json.dll` 仅复制到 `tests/.../bin/Release/net10.0/`（被 `.gitignore` 忽略） |

环境：.NET SDK 10.0.405；游戏目录 `Managed\Newtonsoft.Json.dll` 程序集 `13.0.0.0`（691,712 字节）。

## 3. 测试结果（原始完整输出见同目录 `test-output.txt`）

- 运行：`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`，退出码 0。
- **总计：PASS 687 / FAIL 0**。
  - 原有 10 组（成瘾档/越界/日切/好感/三源/减少/结算/警衔/服务/默认值）：**401 PASS / 0 FAIL**（与 M1-A rev2 一致，未改动）。
  - 新增 A 组（`A-01`…`A-21`）：**286 PASS / 0 FAIL**。

### 重点独立断言（均可直接在 `test-output.txt` 检索）

| 要求 | 测试输出中可检索的断言 | 结果 |
|---|---|---|
| A-09a 重复键 | `A-09a 重复键：顶层` / `嵌套 visit` / `数组对象内` / `转义等价 fa\u0076or 与 favor` / 对照跨对象同名 / 非法重复 | 6 条全 PASS（非法均失败） |
| A-09b 注释 | `A-09b 注释：行注释在对象内/根前`、`块注释在根后/对象内成员前`、`数组内行注释`、`未闭合块注释` | 6 条全 PASS（均失败） |
| A-09c 尾随逗号 | `A-09c 尾随逗号：对象`、`数组根`、`嵌套对象`、`嵌套数组`、`空对象只有逗号` | 5 条全 PASS（均失败） |
| A-09d 根后内容 | `A-09d 根后多余内容：两个根对象/垃圾文本/数字/null/trailing/{}[]/换行文本` | 7 条全 PASS（均失败） |
| A-09e 非 JSON 方言 | `NaN`/`Infinity`/`-Infinity`/前导零/前导加号/`.5`/`1.`/双小数点/`U+00A0` 空白 | 9 条全 PASS（均失败） |
| A-14 `pendingAddictionDelta` | `=-1/4/99/1.5/"3"` 均失败；`=0/1/2/3` 成功且保留原值 | 全 PASS |
| A-17 重复 `reductionItemIds` | `相邻重复`、`非相邻重复` 失败且错误指出重复 ID；不同 ID、`"a"` 与 `" a"` 非重复 | 全 PASS |
| A-20 三源临时记录 | `pendingAddictionDelta=3` 序列化不改写为 2、往返保持 3、`reduction=1` 不合并；`=4/99` 拒绝 | 全 PASS |
| A-19 解析失败保护（codec 层） | 失败时 `state=null`、`error` 非空、输入字符串引用与内容完全不变 | 全 PASS（service/坏档原文层属 M1-B-3） |
| A-21 序列化失败保护 | `favor=101`/`exposure=0.3`/`opps` 长度 5/重复 ID/`reductionItemIds=null`/`schema=2`/`phase=POST`/`patrolOpp7=enabled` 均失败、`json=null`、原状态不变 | 全 PASS |

## 4. 本批未验证事项 / 边界

- **无真实存档验证**：未部署、未启动游戏、未接触任何正式存档或游戏内 `modData`。`ModHelper.SetModData`/`PlayerStore` 的真实行为、`OnGameLoadedNormal` 挂钩时点、落盘与重读全部未验证（归 M1-B-3 / M1-C）。
- `TrySave`/`LunStateService`/`SaveSessionGuard` 本批**尚未实现**；持久化（内存 `PlayerStore.modData` → 游戏保存落盘）不在本批范围，也不得将本报告解读为“游戏内已保存成功”。
- 离线测试通过只证明 codec 在 `Newtonsoft.Json 13.0.0.0` + `net10.0` 测试宿主下的行为；真实游戏内（Unity/Mono）运行时兼容性仍待 M1-C 实机确认。
- `A-19` 本批仅验证 codec 层（入参字符串不变、失败不产出 state）；坏档锁定、原始存档文本保留、禁止覆盖需在 M1-B-3 服务层用 `FakeSaveBackend` 验证。
- 未验证 `Newtonsoft.Json.dll` 在游戏 `Assembly-CSharp` 进程内被 MOD 加载时的实际绑定路径（`Private=false` 依赖游戏 `Managed` 目录程序集）；留待 M1-B-3 接线后 M1-C 实机。
