# lun-stash-delivery 专项原型（编码 B）

> 仅离线原型与离线测试。**不启动游戏、不启动 Steam、不部署 DLL、不修改正式源码、不读写真实存档、不运行任何自动安装脚本。**
> 离线通过 ≠ 实机通过；真实储物格行为与保存一致性需编码 A 按报告清单实机核验。

## 目录

| 路径 | 说明 |
|---|---|
| `LunStash.Core/` | 投递执行器（复用正式 `ServiceOrder.StageDrop`）、确定性候选池夹具 v1、储物格写入接口与测试替身 |
| `LunStash.Tests/` | `net10.0` 控制台测试（只读链接 `src/PlotExpansion/Core/*.cs`；引用本机 `Newtonsoft.Json.dll`，不随仓库提交） |
| `LunStash.UnityAdapter/` | `netstandard2.1` **仅编译校验**的真实储物格适配草案（引用本机游戏 Managed DLL，`Private=false`；不部署） |

## 运行

```powershell
# 离线测试（只读链接正式 Core；需本机游戏目录仅为取 Newtonsoft.Json.dll）
dotnet run -c Release `
  -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen" `
  --project tests/spikes/lun-stash-delivery/LunStash.Tests

# 适配层仅编译校验（只读引用游戏 DLL，不复制到输出，不安装到游戏目录）
dotnet build -c Release `
  -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen" `
  tests/spikes/lun-stash-delivery/LunStash.UnityAdapter
```

构建产物在 `bin/`、`obj/`，已被仓库 `.gitignore` 忽略，不入库。

## 边界

- `CandidatePoolV1` 是**测试夹具**（`fixture_*` 物品 ID 与假设价值），不是正式 L3/L5 物资池，不代表真实商品或价格；正式池待创作者定稿后由编码 A 以 `IStashPoolSource` 实现。
- 投递状态复用正式 `LunState.StashDeliveries`（`kind/deliverDay/poolVersion/seed`），本轮未新增任何正式存档字段。
- 详细调查、节点推荐、保存事务与实机核验清单见 `tests/reports/lun-stash-delivery/stash-investigation.md` 与 `prototype-report.md`。
