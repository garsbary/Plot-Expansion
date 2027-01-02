# lun-donation-ui 专项原型（编码 B）

> 仅离线原型与离线测试。**不启动游戏、不启动 Steam、不部署 DLL、不修改正式源码、不读写真实存档、不运行任何自动安装脚本。**

## 目录

| 路径 | 说明 |
|---|---|
| `LunDonation.Core/` | 纯 C# 面板数据与会话状态机（无 Unity 依赖，不复制正式规则公式） |
| `LunDonation.Tests/` | `net10.0` 控制台测试（无第三方包；退出码 0=全过，1=有失败） |
| `LunDonation.UnityAdapter/` | `netstandard2.1` **仅编译校验**的 Unity 适配层（引用本机游戏 Managed DLL，`Private=false`；不部署） |

## 运行

```powershell
# 离线测试（不引用游戏程序集、不联网）
C:\Users\garsbary\.dotnet\dotnet.exe run -c Release --project tests/spikes/lun-donation-ui/LunDonation.Tests

# 适配层仅编译校验（只读引用游戏 DLL，不复制到输出，不安装到游戏目录）
C:\Users\garsbary\.dotnet\dotnet.exe build -c Release `
  -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen" `
  tests/spikes/lun-donation-ui/LunDonation.UnityAdapter
```

构建产物在 `bin/`、`obj/`，已被仓库 `.gitignore` 忽略，不入库。

## 边界

- `DonationSheetSession` 的 `requiredValue` 必须由调用方从正式规则获取（如 `LunRules.GetOverreachContrabandValue`），原型不内置正式数值公式。
- 真实物品读取、`CounterPayment` 事务接入、Unity 面板渲染都是适配层职责；`NativeDonationTabletView` 仅为编译通过的候选实现草案，未经实机运行。
- 详细结论、待裁决问题与编码 A 实机核验清单见 `tests/reports/lun-donation-ui/native-donation-ui-investigation.md` 与 `prototype-report.md`。
