using System;

namespace PlotExpansion
{
    /// <summary>
    /// M0 的最小 F9 调试面板：只读信息、打印日志。
    /// 不提供改数值、跳天、生成顾客等按钮——那些属于 M1/M2 及以后的范围。
    /// </summary>
    internal sealed class DebugPanel
    {
        private const string PanelId = "m0";
        private const string CategoryInfo = "状态";
        private const string CategoryTest = "测试";

        private readonly string modId;
        private readonly ModLog log;

        internal DebugPanel(string modId, ModLog log)
        {
            this.modId = modId;
            this.log = log;
        }

        /// <summary>注册独立调试面板，并在其中放 M0 的 3 个按钮。</summary>
        internal bool Register()
        {
            bool panelOk = ModHelper.AddDebugPanel(
                modId,
                PanelId,
                "Plot Expansion · M0",
                new[] { CategoryInfo, CategoryTest });

            ModHelper.AddDebugFunction(modId, CategoryInfo, "打印模组信息", LogModInfo, tall: true);
            ModHelper.AddDebugFunction(modId, CategoryInfo, "打印当前日期", LogCurrentDay);
            ModHelper.AddDebugFunction(modId, CategoryTest, "写一条测试日志", LogTestLine);

            return panelOk;
        }

        /// <summary>移除本模组的所有按钮与面板（官方接口一并清理）。</summary>
        internal void Unregister()
        {
            int removed = ModHelper.RemoveDebugFunctions(modId);
            log.Log("已移除 F9 调试面板与按钮，共 " + removed + " 项。");
        }

        private void LogModInfo()
        {
            ModManifest manifest = Main.Instance != null ? Main.Instance.Manifest : null;

            log.Log("===== M0 工程信息 =====");
            log.Log("模组 ID：" + (manifest != null ? manifest.ID : "(未知)"));
            log.Log("模组名称：" + (manifest != null ? manifest.Name : "(未知)"));
            log.Log("模组版本：" + (manifest != null ? manifest.ModVersion : "(未知)"));
            log.Log("游戏版本：" + ModHelper.GetGameVersion());
            log.Log("当前阶段：M0 工程骨架（仅日志 + F9 面板；无剧情、无存档、无顾客）。");
            log.Log("========================");
        }

        private void LogCurrentDay()
        {
            try
            {
                int day = StoreStation.GetDayCounter();
                if (day <= 0)
                {
                    log.Log("当前没有进行中的存档（天数为 0）；请进入存档后再按此按钮。");
                    return;
                }

                log.Log("当前游戏天数：D" + day + "（M0 只读校验，不修改任何状态）");
            }
            catch (Exception ex)
            {
                log.Warning("读取当前天数失败：" + ex.Message);
            }
        }

        private void LogTestLine()
        {
            log.Log("F9 测试日志正常：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }
    }
}
