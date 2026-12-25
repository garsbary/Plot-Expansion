# M1-B-2 实施报告（会话守卫 `SaveSessionGuard`）

- 批次：M1-B-2「`Core/SaveSessionGuard.cs`（令牌 + 代次 + `runID` + `PlayerStore` 引用）+ C 组纯守卫离线测试」
- 日期：2026-12-25
- 代码基线：`1cfa80d`（M1-B-1 已通过创作者验收）
- 方案基线：`docs/plans/m1-b-pre-implementation-review.md`（§5.2、§6 C 组纯守卫部分、§7、§9 M1-B-2）
- 性质：**仅离线编译与离线单元测试**；未接线 `Main.cs`、未部署、未启动游戏、未读写任何真实存档，未开始 M1-B-3。

## 1. 修改文件

| 文件 | 变更 |
|---|---|
| `src/PlotExpansion/Core/SaveSessionGuard.cs`（新增） | `SaveSessionToken`（不可变：`Generation`/`RunId`/`SlotId`/`Store`；`runId=null` 规范化为空串；`store=null` 构造抛 `ArgumentNullException`）；`SaveSessionGuard`（`Generation`、`Current`、`BeginSession`、`Invalidate`、`IsCurrent`、`TryValidate`）。每次 `BeginSession`/`Invalidate` 代次单调 +1；`IsCurrent` 逐项校验：令牌非空 → 存在活动会话 → 代次一致 → 令牌 `store` 引用与当前会话一致 → 令牌 `runID` 与当前会话一致 → 令牌 `store` 引用与传入 `storeNow` 引用一致 → 令牌 `runID` 与传入 `runIdNow` 一致（`Ordinal`，`null` 按空串）。拒绝时输出固定原因常量，供服务层记日志；不引用 `ModHelper`/`PlayerStore`。 |
| `tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj` | 新增链接 `Core/SaveSessionGuard.cs`（`Private` 引用与 `GameDir` 报错逻辑沿用 M1-B-1，未改）。 |
| `tests/PlotExpansion.Tests/Program.cs` | 保留原有 10 组 401 条与 A 组 286 条；新增 5 个守卫测试方法：第 11 组 23 条、第 12 组 20 条、第 13 组 23 条、第 14 组 26 条、第 15 组 10 条，共 **102 条**。新增私有测试替身 `GuardFakeStore`（仅 `RunId`/`SlotId` 字段）与 `ValidateReason` 辅助。 |
| `tests/reports/m1-b-2/*`（新增） | 本报告、`build-mod.txt`、`build-tests.txt`、`test-output.txt`。 |

明确未改：`LunRules.cs`、`Main.cs`、`DebugPanel.cs`、`LunState.cs`、`LunStateCodec.cs`、`PlotExpansion.csproj`、`manifest.xml`、`.gitignore`、`LunStateService.cs`（不存在）。未接入任何游戏生命周期钩子、未实现事务式 `TryMutate`/`TrySave`/`TryCopyState`（属 M1-B-3）。

## 2. 编译结果（原始输出见同目录 `build-mod.txt`、`build-tests.txt`）

| 工程 | 命令 | 结果 |
|---|---|---|
| MOD（`src/PlotExpansion/PlotExpansion.csproj`） | `dotnet build -c Release -p:SkipModInstall=true -v:m` | **成功，0 个警告 / 0 个错误**；新文件 `SaveSessionGuard.cs` 在 `netstandard2.1` 下编译通过；未安装到 `Mods\PlotExpansion`；产物目录无 `Newtonsoft.Json.dll` |
| 测试（`tests/PlotExpansion.Tests/PlotExpansion.Tests.csproj`） | `dotnet build -c Release -v:m` | **成功，0 个警告 / 0 个错误**；`SaveSessionGuard.cs` 链接编译通过 |

## 3. 测试结果（原始完整输出见同目录 `test-output.txt`）

- 运行：`dotnet run --project tests/PlotExpansion.Tests -c Release --no-build`，退出码 0。
- **总计：PASS 789 / FAIL 0**。
  - 原有 10 组（规则 + 默认值）：**401 PASS / 0 FAIL**（未改动）。
  - A 组（M1-B-1 JSON 编解码）：**286 PASS / 0 FAIL**（未改动）。
  - 新增守卫组（G-01…G-12）：**102 PASS / 0 FAIL**。

### 守卫测试覆盖明细（均在 `test-output.txt` 可逐条检索）

| 分组 | 条数 | 覆盖内容 |
|---|---|---|
| 11. 签发与基本校验（G-01–G-03） | 23 | 新建守卫 `Generation=0`/`Current=null`；`BeginSession` 返回令牌字段、`Current` 同一实例、`IsCurrent=true`、`Validate` 原因为空；令牌不可变快照（外部修改 store 字段不影响 `token.RunId`）；相同参数连续 `BeginSession` 代次 1→2→3 且旧令牌立即失效。 |
| 12. `Invalidate` / 重复停用 / `null store`（G-04–G-05） | 20 | `Invalidate` 代次 +1、`Current=null`、旧令牌 reason=无活动会话；重复 `Invalidate` 代次继续单调且保持 `null`；停用后重开会话代次 4、旧令牌仍失效；`BeginSession(null store)` 抛 `ArgumentNullException` 且不改变代次/当前令牌/令牌仍有效；构造 `SaveSessionToken` 时 `store=null` 同样抛异常。 |
| 13. 令牌要素逐项校验（C-02，G-06–G-07） | 23 | `null` 令牌；伪造代次 `+1`/`0`/`-1`；传入不同 store 引用（同 runID）与 `storeNow=null`；伪造 token 的 store 引用（即使传入对应 store 也被拒）；伪造 token 的 runID（传入原 runID 或伪造 runID 均被拒，原因分别对应“令牌 runID 与当前会话不一致 / 与当前存档不一致”）；真实令牌但当前 runID 变化/为 `null`/大小写不同/尾随空格均被拒。 |
| 14. 空 `runID` 过渡与换档（C-03/C-04/C-08/C-13 纯守卫部分，G-08–G-10） | 26 | 新游戏 `runId=null` 规范化为空串、空 runID 令牌对 `""`/`null` 有效；模拟 `InitialSave` 把 store.runID 置为 GUID 后旧空令牌被拒（与当前存档不一致）；以新 runID 重签（代次 2）后旧令牌即使传空 runID 也因代次失效；换档（不同 store+不同 runID）旧令牌对新档/旧档视图均被拒；同 store 不同 runID、同 runID 不同 store 引用两种换档；模拟回主菜单 `storeNow=null` 被拒；`Invalidate` 后以相同 runID/slot 重进，旧令牌失效；切回先前相同 store 引用/runID 的旧档，旧令牌不复活。 |
| 15. 延迟旧回调、重复生命周期、拒绝原因（C-03/C-05/C-06/C-07/C-09 纯守卫部分，G-11–G-12） | 10 | 旧回调捕获的令牌在新会话建立后对当前 store/runID 与旧视图均被拒，且不影响新会话令牌；重复 `BeginSession` 每次代次 +1、旧令牌失效；重复 `Invalidate` 幂等（代次单调至 4、`Current=null`）；停用后再开会话旧令牌仍失效；七类拒绝原因互相区分且不为空串（令牌为空 / 无活动会话 / 代次 / 令牌 store 与当前会话 / 令牌 runID 与当前会话 / 当前 store / 当前 runID）。 |

## 4. 未验证事项 / 本批未做

- **未接入 `Main.cs`**：`OnGameLoadedNormal`/`OnNewGameStarted`/`OnDisable` 的订阅与退订、`ModHelper` 适配器、`LunStateService`（`BeginSession`/`Invalidate` 的真实调用时机、空 runID 刷新、事务式 `TryMutate`、`TrySave`、坏档锁定）均属 **M1-B-3，未实现**。
- **未验证任何真实游戏行为**：`PlayerStore.HasInstance/Instance/runID/saveSlotId/modData`、`ModHelper.SetModData` 内存写入、游戏 `SaveGame` 落盘、重读、生命周期钩子触发顺序、多 MOD 实机隔离均未验证，全部留待 **M1-C 实机**；本批未部署、未启动游戏、未接触存档。
- 守卫测试仅证明纯 C# 逻辑（代次/引用/runID 比较与失效路径）；离线测试通过不代表游戏内会话隔离已经验证。
- 方案 §8 其余待定项（`pendingReport.weekday` 范围、`visit.phase` 其他值、`visit.kind` 白名单、`poolVersion/seed` 语义、字段名冻结约定、跨字段不变量、落盘验证）状态不变，未因本批改动。
