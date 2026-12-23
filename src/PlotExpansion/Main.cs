using System;

namespace PlotExpansion
{
    /// <summary>
    /// Plot Expansion 模组入口。
    /// M0 只负责：记录加载/卸载日志 + 注册 F9 调试面板。
    /// 本阶段不创建顾客、不接对话、不读写存档，也不改任何游戏数据。
    /// </summary>
    public sealed class Main : IMod
    {
        /// <summary>与 manifest.xml 的 &lt;ID&gt; 保持一致。</summary>
        public const string ModId = "plot_expansion";

        public static Main Instance { get; private set; }

        public ModManifest Manifest { get; private set; }

        public ModLog Log { get; private set; }

        private DebugPanel debugPanel;

        /// <summary>加载器在主菜单阶段调用：只保存清单与日志器，不碰游戏状态。</summary>
        public void Init(ModManifest manifest)
        {
            Instance = this;
            Manifest = manifest;
            Log = new ModLog(manifest);

            Log.Log("Init：Plot Expansion v" + manifest.ModVersion + "（M0 工程骨架）");
            Log.Log("Init：本阶段只注册日志与 F9 调试面板，不包含伦警官剧情/存档/交互。");
        }

        /// <summary>启用模组：注册 F9 面板与按钮（此时仍在主菜单）。</summary>
        public void OnEnable()
        {
            Log.Log("OnEnable：加载成功，游戏版本=" + ModHelper.GetGameVersion());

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

        /// <summary>停用/关闭游戏：撤掉本模组注册的 F9 按钮与面板。</summary>
        public void OnDisable()
        {
            if (debugPanel != null)
            {
                debugPanel.Unregister();
                debugPanel = null;
            }

            Log.Log("OnDisable：已卸载，未改动任何游戏数据。");
        }
    }
}
