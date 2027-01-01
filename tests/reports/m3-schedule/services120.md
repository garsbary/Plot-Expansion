# 购买、物品与服务验证

## 102-REV2 定向实机

基线 dbb0040，批前 48 文件 VERIFIED_IDENTICAL，Steam AC Launch Sync Disabled。P0Batch 的 offers120 场景限定槽及 runId，从 D1 跳日，原版柜台，探针提供实物。[日志](offers120.txt)。临时 DLL SHA256 前缀 4337BE89BD8E。

* D12 与 D16 芬太片取下再放、单卖后同帧全部出售、强离后模拟迟到回调。两笔现金各 +26、预算各 −26，成瘾 0→1→2，好感 0→10→20。D12 实售置位。D21 样品纯度 77，毒性判断为真，停止在上柜前。
* 原生两种针剂一般，梦尘和芬太片强效，咖啡因无。禁用样品 NARCOTIC 标签后类型仍在，识别为冲突。没有模拟玩家贴纸或第三方模组实装。
* 原生 energy_credit_ext 改余量 42，容量仍 250。energy_credit_dis 余量 250，容量 1000。未证明实际专访成交。
* GetCurrentValue 默认参数 useRetailMarkup=false、withChild=true、includeEvents=true、forceMarkup=false、extraMarketMod=0。样品数量设为 2 前后单价相同，粉针 50、白针 30、梦尘 18、芬太片 12。交易现金与单价不同。合成数量不证明合法堆叠，也未做玩家还价。

## 离线与静态

dbb0040 默认构建通过，核心 50,405 项通过。D36/D41 排期与回白保留、无预警直接接需求、旧档提议位默认值及标签组合为离线证据。原版普通盘查要求非 SEC_VIP、贩运至少 50、已播种且倒计时有效。仅有替换待办不能证明已关联。D11 仍仅有盘查意图，未执行真实处罚。
