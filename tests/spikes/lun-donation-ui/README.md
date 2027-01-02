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
dotnet run -c Release --project tests/spikes/lun-donation-ui/LunDonation.Tests

# 适配层仅编译校验（只读引用游戏 DLL，不复制到输出，不安装到游戏目录）
dotnet build -c Release `
  -p:GameDir="E:\SteamLibrary\steamapps\common\Probably Stolen" `
  tests/spikes/lun-donation-ui/LunDonation.UnityAdapter
```

构建产物在 `bin/`、`obj/`，已被仓库 `.gitignore` 忽略，不入库。

## 边界

- `DonationSheetSession` 的 `requiredValue` 必须由调用方从正式规则获取（如 `LunRules.GetOverreachContrabandValue`），原型不内置正式数值公式。
- 展示口径与结算口径分离：`DonationSnapshot.DisplayTotalValue` 仅用于公开总价值（主动上缴 = 交公 + 灰线私留合并）；`PublicValue/RetainedValue` 保持后台语义，不得据此生成公开文案。
- 点击入口与提交资格分离：`CanClickConfirm` 控制按钮可点击（越级不足仍可点击，产生 `LEN-OVER-SHORT` 反馈且不调用提交端口）；`CanSubmit` 才代表满足真实交易条件。
- 右上角 `×` 只隐藏（`Hide`），真正取消（`Cancel`）走柜台旁独立人物对话选项；`Invalidate`/`ForceClose` 用于访客离场或强制关闭。
- 真实物品读取、`CounterPayment` 事务接入、Unity 面板渲染都是适配层职责；`NativeDonationTabletView` 仅为编译通过的候选实现草案，未经实机运行。
- 详细结论、裁决关闭状态、安全检查与编码 A 实机核验清单见 `tests/reports/lun-donation-ui/native-donation-ui-investigation.md` 与 `prototype-report.md`。
