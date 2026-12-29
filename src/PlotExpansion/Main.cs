using System;
using PlotExpansion.Core;

namespace PlotExpansion
{
    /// <summary>
    /// Plot Expansion 模组入口。
    /// M1-C-1：F9 调试面板为 M1 版（状态 / 修改 / 存档 / 测试四类，接入状态服务）；先创建状态服务再注册面板；
    /// 仅订阅 OnGameLoadedNormal / OnNewGameStarted 两个生命周期钩子；OnDisable 先 Shutdown、再退订、最后卸载面板；
    /// 按审查修订 R5 持有默认关闭的 <see cref="TestModeGate"/>：仅内存、不持久化，每次 OnEnable 重新创建为未启用；
    /// 强制重置由服务复核门禁，坏档注入委托独立复核门禁与唯一固定载荷；不订阅夜切钩子、不启用自动保存。
    /// </summary>
    public sealed class Main : IMod
    {
        /// <summary>与 manifest.xml 的 &lt;ID&gt; 保持一致。</summary>
        public const string ModId = "plot_expansion";

        public static Main Instance { get; private set; }

        public ModManifest Manifest { get; private set; }

        public ModLog Log { get; private set; }

        private DebugPanel debugPanel;
        private ModHelperSaveBackend saveBackend;
        private LunStateService stateService;
        private TestModeGate testModeGate;
        private bool hooksSubscribed;

        /// <summary>加载器在主菜单阶段调用：只保存清单与日志器，不碰游戏状态。</summary>
        public void Init(ModManifest manifest)
        {
            Instance = this;
            Manifest = manifest;
            Log = new ModLog(manifest);

            Log.Log("Init：Plot Expansion v" + manifest.ModVersion + "（M2 访客交互）");
            Log.Log("Init：测试伦仅从 F9 测试模式生成。模组自动保存关闭，测试模式默认关闭。");
        }

        /// <summary>启用模组：先创建状态服务，再创建并注册 F9 调试面板（失败则其内部不注册任何按钮），最后订阅两个生命周期钩子。</summary>
        public void OnEnable()
        {
            Log.Log("OnEnable：加载成功，游戏版本=" + ModHelper.GetGameVersion());

            EnsureStateService();

            if (debugPanel == null)
            {
                debugPanel = new DebugPanel(ModId, Log, stateService, TryWriteRawForTest, LunVisitor.SpawnTest, LunVisitor.PlaceTestFood);
                bool panelRegistered = debugPanel.Register();
                if (panelRegistered)
                {
                    Log.Log("OnEnable：F9 调试面板已注册（Special → Plot Expansion · M2）。");
                }
                else
                {
                    Log.Warning("OnEnable：F9 调试面板注册返回 false（没有可用的开发工具或分类无效），未注册任何按钮；模组其余功能不受影响。");
                }
            }

            SubscribeLifecycleHooks();
#if S01
            S01Probe.Enable();
#endif
        }

        /// <summary>停用/关闭游戏：先停用状态服务（令牌失效、不写档），再退订钩子，最后撤掉 F9 面板。</summary>
        public void OnDisable()
        {
            LunVisitor.Reset();
            if (stateService != null)
            {
                try
                {
                    stateService.Shutdown();
                }
                catch (Exception ex)
                {
                    Log.Error("OnDisable：停止状态服务时异常（已捕获，不会写入存档）：" + ex.Message);
                }
            }

#if S01
            S01Probe.Disable();
#endif
            UnsubscribeLifecycleHooks();
            stateService = null;
            saveBackend = null;
            testModeGate = null;

            if (debugPanel != null)
            {
                debugPanel.Unregister();
                debugPanel = null;
            }

            Log.Log("OnDisable：已依序关闭状态服务、退订钩子、卸载 F9 面板。OnDisable 不自动保存。");
        }

        private void EnsureStateService()
        {
            if (stateService != null)
            {
                return;
            }

            saveBackend = new ModHelperSaveBackend();
            testModeGate = new TestModeGate();
            stateService = new LunStateService(
                saveBackend,
                GetStoreOrNull,
                GetRunId,
                GetSlotId,
                message => Log.Log(message),
                message => Log.Warning(message),
                message => Log.Error(message),
                testModeGate);

            Log.Log("OnEnable：状态服务已创建（命名空间=" + LunStateService.ModDataNamespace + "，键=" + LunStateService.StateKey
                + "）；仅写当前存档对象内存，不自动保存；测试模式门禁默认关闭（IsEnabled=" + testModeGate.IsEnabled + "，仅内存、不持久化）。");
        }

        private void SubscribeLifecycleHooks()
        {
            if (hooksSubscribed)
            {
                return;
            }

            ModHook.OnGameLoadedNormal += HandleGameLoadedNormal;
            ModHook.OnNewGameStarted += HandleNewGameStarted;
#if M1C_NIGHTLY_PROBE
            ModHook.OnHandlingNightlyServicesLate += HandleNightlyServicesLateProbe;
            Log.Log("[M1C-PROBE] 已订阅夜间只读探查。模组自动保存关闭。");
#endif
            hooksSubscribed = true;
            Log.Log("OnEnable：已订阅生命周期钩子 OnGameLoadedNormal / OnNewGameStarted。模组自动保存关闭。");
        }

        private void UnsubscribeLifecycleHooks()
        {
            if (!hooksSubscribed)
            {
                return;
            }

#if M1C_NIGHTLY_PROBE
            try
            {
                ModHook.OnHandlingNightlyServicesLate -= HandleNightlyServicesLateProbe;
                Log.Log("[M1C-PROBE] 已退订夜间只读探查。");
            }
            catch (Exception ex)
            {
                Log.Error("[M1C-PROBE] 退订失败：" + ex.GetType().Name);
            }
#endif

            try
            {
                ModHook.OnGameLoadedNormal -= HandleGameLoadedNormal;
            }
            catch (Exception ex)
            {
                Log.Error("OnDisable：退订 OnGameLoadedNormal 异常（已捕获）：" + ex.Message);
            }

            try
            {
                ModHook.OnNewGameStarted -= HandleNewGameStarted;
            }
            catch (Exception ex)
            {
                Log.Error("OnDisable：退订 OnNewGameStarted 异常（已捕获）：" + ex.Message);
            }

            hooksSubscribed = false;
        }

#if M1C_NIGHTLY_PROBE
        private void HandleNightlyServicesLateProbe()
        {
            try
            {
                DateTimeOffset now = DateTimeOffset.Now;
                object store = GetStoreOrNull();
                var service = stateService;
                string raw = service?.RawText;
                Log.Log($"[M1C-PROBE] local={now:O} utc={now.UtcDateTime:O} "
                    + $"day={(store == null ? (int?)null : StoreStation.GetDayCounter())} "
                    + $"hasStore={store != null} runID={GetRunId(store)} slot={GetSlotId(store)} "
                    + $"active={service?.IsActive} status={service?.Status} dirty={service?.IsDirty} "
                    + $"hasLoadError={!string.IsNullOrEmpty(service?.LoadError)} "
                    + $"rawLength={raw?.Length.ToString() ?? "null"} rawPresence={service?.RawTextPresence} "
                    + $"token={service?.CurrentToken}");
            }
            catch (Exception ex)
            {
                Log.Warning("[M1C-PROBE] 读取探查信息失败：" + ex.GetType().Name);
            }
        }
#endif

        private void HandleGameLoadedNormal()
        {
            LunVisitor.Reset();
            try
            {
                if (stateService != null)
                {
                    stateService.OnGameLoadedNormal();
                }
            }
            catch (Exception ex)
            {
                Log.Error("OnGameLoadedNormal 处理器异常（已捕获，不写档）：" + ex.Message);
            }
        }

        private void HandleNewGameStarted(string arg)
        {
            LunVisitor.Reset();
            try
            {
                if (stateService != null)
                {
                    stateService.OnNewGameStarted(arg);
                }
            }
            catch (Exception ex)
            {
                Log.Error("OnNewGameStarted 处理器异常（已捕获，不写档）：" + ex.Message);
            }
        }

        /// <summary>
        /// 仅供 F9 测试分类“注入坏档并重新读取”使用的受控测试写入委托（审查修订 R5：独立复核门禁，不信任调用方）：
        /// 1) 服务/门禁必须存在且服务活动；2) 当前存在存档对象（PlayerStore.HasInstance，避免懒创建）且后端可用；
        /// 3) 当前存在有效会话令牌；4) 门禁必须已人工显式启用且绑定的 store/runID/slotId/令牌引用与代次完全一致；
        /// 5) 载荷必须逐字符等于唯一批准固定非法载荷 <see cref="TestModeGate.ApprovedBadPayload"/>（拒绝任意原始字符串）；
        /// 6) 仅 Loaded 状态允许注入。
        /// 任一不满足都直接拒绝且不调用后端 Set；全部通过后经同一 ModHelperSaveBackend 写固定载荷到当前存档对象内存 modData，
        /// 不修改服务内存状态、不写磁盘；随后由 F9 立即调用服务正式 OnGameLoadedNormal() 走读取/锁定路径。
        /// 不接受任意命名空间/键参数，不向其他调用方暴露。
        /// </summary>
        private bool TryWriteRawForTest(string raw, out string error)
        {
            error = null;
            try
            {
                if (stateService == null || testModeGate == null || !stateService.IsActive)
                {
                    error = "状态服务或测试模式门禁不可用（服务尚未创建或已停用）";
                    Log.Warning("F9 测试注入被拒绝：" + error + "；未写入任何数据、未调用后端 Set。");
                    return false;
                }

                if (!PlayerStore.HasInstance)
                {
                    error = "当前没有存档对象（PlayerStore 实例不存在）";
                    return false;
                }

                if (saveBackend == null)
                {
                    error = "存档后端不可用（服务尚未创建）";
                    return false;
                }

                object store = PlayerStore.Instance;
                SaveSessionToken token = stateService.CurrentToken;
                if (store == null || token == null)
                {
                    error = "当前无有效会话令牌（请先进入存档）";
                    Log.Warning("F9 测试注入被拒绝：" + error + "；未写入任何数据、未调用后端 Set。");
                    return false;
                }

                string runId = GetRunId(store);
                int slotId = GetSlotId(store);
                string gateError;
                if (!testModeGate.TryAuthorizeTestWrite(store, runId, slotId, token, raw, out gateError))
                {
                    error = gateError;
                    Log.Warning("F9 测试注入被拒绝（门禁/固定载荷校验失败）：" + gateError + "；未写入任何数据、未调用后端 Set。");
                    return false;
                }

                if (stateService.Status != LunStateLoadStatus.Loaded)
                {
                    error = "当前状态为 " + stateService.Status + "（仅 Loaded 状态允许注入坏档）";
                    Log.Warning("F9 测试注入被拒绝：" + error + "；未写入任何数据、未调用后端 Set。");
                    return false;
                }

                saveBackend.Set(LunStateService.ModDataNamespace, LunStateService.StateKey, TestModeGate.ApprovedBadPayload);
                Log.Warning("F9 测试注入：测试模式门禁校验通过，已向当前存档对象内存 modData 写入固定非法坏档载荷（仅限独立测试存档副本；仅写内存、未落盘），随后将重新读取进入坏档锁定路径并自动关闭测试模式。");
                return true;
            }
            catch (Exception ex)
            {
                error = "测试写入异常：" + ex.Message;
                return false;
            }
        }

        /// <summary>未进入存档时返回 null（使用 HasInstance，避免 PlayerStore.Instance 懒创建）。</summary>
        private static object GetStoreOrNull()
        {
            return PlayerStore.HasInstance ? (object)PlayerStore.Instance : null;
        }

        private static string GetRunId(object store)
        {
            PlayerStore playerStore = store as PlayerStore;
            if (playerStore == null || playerStore.runID == null)
            {
                return string.Empty;
            }

            return playerStore.runID;
        }

        private static int GetSlotId(object store)
        {
            PlayerStore playerStore = store as PlayerStore;
            return playerStore != null ? playerStore.saveSlotId : 0;
        }

        /// <summary>游戏侧存档适配器：只调用官方 ModHelper 存档 API（写入当前内存 modData，不负责落盘）。</summary>
        private sealed class ModHelperSaveBackend : ISaveBackend
        {
            public bool Has(string ns, string key)
            {
                return ModHelper.HasModData(ns, key);
            }

            public string Get(string ns, string key)
            {
                return ModHelper.GetModData(ns, key, null);
            }

            public void Set(string ns, string key, string value)
            {
                ModHelper.SetModData(ns, key, value);
            }
        }
    }
}
