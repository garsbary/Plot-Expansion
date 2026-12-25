using System;
using PlotExpansion.Core;

namespace PlotExpansion
{
    /// <summary>
    /// Plot Expansion 模组入口。
    /// M1-B：保留 F9 调试面板（仍为 M0 三按钮，M1-C 才扩展），并接入状态服务：
    /// 仅订阅 OnGameLoadedNormal / OnNewGameStarted 两个生命周期钩子；OnDisable 先停用服务并退订；
    /// 不订阅夜切钩子、不启用自动保存、不实现顾客/对话/剧情。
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
        private bool hooksSubscribed;

        /// <summary>加载器在主菜单阶段调用：只保存清单与日志器，不碰游戏状态。</summary>
        public void Init(ModManifest manifest)
        {
            Instance = this;
            Manifest = manifest;
            Log = new ModLog(manifest);

            Log.Log("Init：Plot Expansion v" + manifest.ModVersion + "（M1-B：状态编解码与会话守卫，尚待实机验证）");
            Log.Log("Init：本阶段不含顾客/对话/剧情，不启用自动保存；存档与游戏生命周期将在进入存档后由钩子处理。");
        }

        /// <summary>启用模组：注册 F9 面板与按钮（此时仍在主菜单），创建状态服务并订阅两个生命周期钩子。</summary>
        public void OnEnable()
        {
            Log.Log("OnEnable：加载成功，游戏版本=" + ModHelper.GetGameVersion());

            if (debugPanel == null)
            {
                debugPanel = new DebugPanel(ModId, Log);
                bool panelRegistered = debugPanel.Register();
                if (panelRegistered)
                {
                    Log.Log("OnEnable：F9 调试面板已注册（Special → Plot Expansion · M0）。");
                }
                else
                {
                    Log.Warning("OnEnable：F9 调试面板注册返回 false（没有可用的开发工具或分类无效），模组其余功能不受影响。");
                }
            }

            EnsureStateService();
            SubscribeLifecycleHooks();
        }

        /// <summary>停用/关闭游戏：先停用状态服务（令牌失效、不写档），再退订钩子，最后撤掉 F9 面板。</summary>
        public void OnDisable()
        {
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

            UnsubscribeLifecycleHooks();
            stateService = null;
            saveBackend = null;

            if (debugPanel != null)
            {
                debugPanel.Unregister();
                debugPanel = null;
            }

            Log.Log("OnDisable：已退订生命周期钩子并清空内存状态；未写入存档（OnDisable 不自动保存）。");
        }

        private void EnsureStateService()
        {
            if (stateService != null)
            {
                return;
            }

            saveBackend = new ModHelperSaveBackend();
            stateService = new LunStateService(
                saveBackend,
                GetStoreOrNull,
                GetRunId,
                GetSlotId,
                message => Log.Log(message),
                message => Log.Warning(message),
                message => Log.Error(message));

            Log.Log("OnEnable：状态服务已创建（命名空间=" + LunStateService.ModDataNamespace + "，键=" + LunStateService.StateKey + "）；仅写当前存档对象内存，不自动保存。");
        }

        private void SubscribeLifecycleHooks()
        {
            if (hooksSubscribed)
            {
                return;
            }

            ModHook.OnGameLoadedNormal += HandleGameLoadedNormal;
            ModHook.OnNewGameStarted += HandleNewGameStarted;
            hooksSubscribed = true;
            Log.Log("OnEnable：已订阅生命周期钩子 OnGameLoadedNormal / OnNewGameStarted（不订阅夜切钩子，不启用自动保存）。");
        }

        private void UnsubscribeLifecycleHooks()
        {
            if (!hooksSubscribed)
            {
                return;
            }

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

        private void HandleGameLoadedNormal()
        {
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
