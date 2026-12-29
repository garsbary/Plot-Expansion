using System;
using System.Collections.Generic;
using PlotExpansion.Core;

// 仅在离线工程中提供面板依赖。捕获真实 Register 注册的回调，不模拟令牌刷新或状态服务。
namespace PlotExpansion
{
    internal static class ModHelper
    {
        internal static readonly Dictionary<string, Action> Buttons = new Dictionary<string, Action>();
        internal static bool AddDebugPanel(string id, string panel, string title, string[] categories)
        {
            Buttons.Clear();
            return true;
        }

        internal static void AddDebugFunction(string id, string group, string name, Action callback, bool tall = false)
            => Buttons.Add(name, callback);

        internal static int RemoveDebugFunctions(string id)
        {
            int count = Buttons.Count;
            Buttons.Clear();
            return count;
        }

        internal static string GetGameVersion() => "offline";
    }

    internal sealed class ModLog
    {
        internal readonly List<string> Lines = new List<string>();
        internal void Log(string message) => Lines.Add(message);
        internal void Warning(string message) => Lines.Add("WARN " + message);
        internal void Error(string message) => Lines.Add("ERROR " + message);
    }

    internal static class StoreStation { internal static int GetDayCounter() => 1; }
    internal sealed class Main
    {
        internal static Main Instance => null;
        internal ModManifest Manifest => null;
    }

    internal sealed class ModManifest
    {
        internal string ID => "offline";
        internal string Name => "offline";
        internal string ModVersion => "offline";
    }
}

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestPanelSessionTransition()
        {
            Section("27. M1-C-2：真实 F9 回调 + 模拟游戏接口（T-C-03）");
            const string print = "打印服务状态与完整状态";
            const string enable = "启用测试模式（仅测试副本，默认关闭；连续点击两次确认）";
            const string reset = "强制重置本模组数据（需先启用测试模式；连续点击两次确认）";
            const string inject = "注入坏档并重新读取（仅测试副本，需先启用测试模式；连续点击两次确认）";
            const string reread = "从当前存档对象内存重新读取（不重读磁盘）";
            const string save = "保存状态（写入当前存档对象内存）";
            const string full = "完整状态（TryCopyState 独立副本）";
            var ctx = NewContext("", -1);
            var svc = ctx.CreateService();
            var log = new ModLog();
            int injections = 0;
            bool Write(string raw, out string error) { injections++; error = "unexpected"; return false; }
            string spawn = "";
            var panel = new DebugPanel("offline", log, svc, Write, (generic, route) => spawn += generic + route, () => spawn += "food");
            panel.Register();
            void Click(string name) => ModHelper.Buttons[name]();
            bool Printed() => log.Lines.Exists(s => s.Contains(full));
            string Calls() => ctx.Backend.HasCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.SetCalls;
            void Start()
            {
                ctx.Store = new GuardFakeStore { RunId = "", SlotId = -1 };
                svc.OnNewGameStarted("offline");
                ctx.Backend.ResetCalls();
                log.Lines.Clear();
            }
            void AssignId()
            {
                ctx.Store.RunId = "generated";
                ctx.Store.SlotId = 16;
            }

            Check("F9-01 F9 注册 25 个按钮", 25, ModHelper.Buttons.Count);
            foreach (var click in ModHelper.Buttons.Values) click();
            Check("F9-01 无会话全按钮拒绝，零读写、无注入", "25|0|0|0|0",
                log.Lines.FindAll(s => s.StartsWith("WARN ")).Count + "|" + Calls() + "|" + injections);
            Start();
            var old = svc.CurrentToken;
            AssignId();
            Click(print);
            var current = svc.CurrentToken;
            Check("F9-02 首次点击同一份日志已有新令牌与完整状态", true,
                log.Lines.Exists(s => s.Contains("CurrentToken=" + current)) && Printed());
            Check("F9-02 首次读取无警告或错误（服务与面板）", 0,
                ctx.Errors.Count + ctx.Warnings.Count + log.Lines.FindAll(s => s.StartsWith("WARN ") || s.StartsWith("ERROR ")).Count);
            Check("F9-02 仅重签一次，槽 16、runID 已生成", "2|16|generated|1",
                current.Generation + "|" + current.SlotId + "|" + current.RunId + "|" + ctx.Infos.FindAll(s => s.Contains("已重签")).Count);
            Check("F9-02 默认状态、未确认原文、无存储访问", "Loaded|False|Unknown|True|0|0|0",
                svc.Status + "|" + svc.IsDirty + "|" + svc.RawTextPresence + "|" + (svc.RawText == null) + "|" + Calls());
            log.Lines.Clear();
            Click(print);
            Check("F9-03 再次打印成功且未换令牌", true, Printed() && ReferenceEquals(current, svc.CurrentToken));
            Check("F9-03 不代替旧请求重试读、改、存", true,
                !svc.TryCopyState(old, out _, out _) && !svc.TryMutate(old, s => s.Favor++, out _) &&
                !svc.TrySave(old, out _) && !svc.IsDirty && Calls() == "0|0|0");

            Start();
            old = svc.CurrentToken;
            Click(print);
            Check("F9-04 编号仍空时不提前重签", true, Printed() && ReferenceEquals(old, svc.CurrentToken));
            AssignId();
            Click("打印当前日期");
            Check("F9-04 日期按钮先点也能完成重签", "generated", svc.CurrentToken.RunId);
            Click("好感 +10");
            Check("F9-04 随后修改一次生效，零存储访问", true,
                svc.TryCopyState(svc.CurrentToken, out var copy, out _) && copy.Favor == 10 && Calls() == "0|0|0");

            Start();
            Click("好感 +10");
            Click(reread);
            AssignId();
            Click(reread);
            Check("F9-05 旧重读确认不能丢弃修改", true, svc.IsDirty && Calls() == "0|0|0");
            Click(print);
            Check("F9-05 重签保留未保存的好感", true, Printed() && log.Lines.Exists(s => s.Contains("favor=10")));

            Start();
            Click(enable);
            AssignId();
            Click(enable);
            Check("F9-06 旧门禁确认失效", false, ctx.Gate.IsEnabled);
            Start();
            Click(enable);
            Click(enable);
            Check("F9-06 对照组确实启用了旧会话测试模式", true, ctx.Gate.IsEnabled);
            Check("未启用前不生成访客", "", spawn);
            Click("生成测试伦（三选项）");
            Click("生成测试伦（D26 白线 0级）");
            Click("生成测试伦（D26 灰线 0级）");
            Check("通用和首访入口分开", "TruewhiteFalsewhiteFalsegrey", spawn);
            Click("测试伦：放一件测试食品");
            Check("测试食品入口", "TruewhiteFalsewhiteFalsegreyfood", spawn);
            Click(reset);
            AssignId();
            Click(reset);
            Check("F9-06 已启用门禁与旧重置确认都不能沿用", true, !ctx.Gate.IsEnabled && Calls() == "0|0|0");
            Click("生成测试伦（三选项）");
            Click("测试伦：放一件测试食品");
            Check("会话变化拒绝生成", "TruewhiteFalsewhiteFalsegreyfood", spawn);
            Start();
            Click(enable);
            Click(enable);
            Click(inject);
            AssignId();
            Click(inject);
            Check("F9-06 注入的第二击不能跨重签执行", true,
                !ctx.Gate.IsEnabled && injections == 0 && Calls() == "0|0|0");

            Start();
            old = svc.CurrentToken;
            ctx.Store = new GuardFakeStore { RunId = "other", SlotId = 16 };
            Click(print);
            Click(save);
            Click(reread);
            Check("F9-07 不同存档对象不能借本次点击换签、读取或写入", true,
                !Printed() && ReferenceEquals(old, svc.CurrentToken) && Calls() == "0|0|0");
            Start();
            ctx.Store = null;
            Click(print);
            Check("F9-07 存档对象不可用，拒绝显示旧会话信息", true,
                !log.Lines.Exists(s => s.Contains("CurrentToken=")) && Calls() == "0|0|0");
            Start();
            AssignId();
            Click(save);
            Check("F9-08 首次显式保存只写模拟内存一次", "0|0|1", Calls());
            old = svc.CurrentToken;
            ctx.Backend.ResetCalls();
            ctx.Store.RunId = "different";
            Click(save);
            Click(reread);
            Check("F9-08 同一对象非空编号改变时拒绝自动换签与读写", true,
                ReferenceEquals(old, svc.CurrentToken) && Calls() == "0|0|0");
            Start();
            AssignId();
            Click("好感 +10");
            Check("F9-08 首次点击修改只执行一次，未触碰存储", true,
                svc.IsDirty && svc.TryCopyState(svc.CurrentToken, out var changed, out _) &&
                changed.Favor == 10 && Calls() == "0|0|0");
            Start();
            Click(enable);
            Click(enable);
            ctx.Store = new GuardFakeStore { RunId = "other", SlotId = 16 };
            Click("打印当前日期");
            Check("F9-09 存档对象失配时立即关闭测试模式", false, ctx.Gate.IsEnabled);
            Start();
            Click(enable);
            Click(enable);
            AssignId();
            Click("打印当前日期");
            Check("F9-09 重签立即关闭门禁，无需等到下次破坏性操作", false, ctx.Gate.IsEnabled);
            svc.Shutdown();
            log.Lines.Clear();
            Click(print);
            Check("F9-09 停用后不建会话、不读写", true,
                !Printed() && svc.CurrentToken == null && Calls() == "0|0|0");
            panel.Unregister();

            // 重签日志回调内切换到另一局，不能把刚才的按钮请求交给新会话。
            var nested = NewContext("", -1);
            LunStateService other = null;
            other = new LunStateService(nested.Backend, () => nested.Store, s => ((GuardFakeStore)s).RunId,
                s => ((GuardFakeStore)s).SlotId, message =>
                {
                    if (!message.Contains("已重签")) return;
                    nested.Store = new GuardFakeStore { RunId = "next", SlotId = 2 };
                    other.OnNewGameStarted("next");
                }, nested.Warnings.Add, nested.Errors.Add, nested.Gate);
            other.OnNewGameStarted("first");
            nested.Store.RunId = "first";
            var secondPanel = new DebugPanel("offline", log, other, Write);
            secondPanel.Register();
            Click(save);
            Check("F9-10 重签期间发生重入换档，禁止把保存请求交给新会话", "next|0",
                other.CurrentToken.RunId + "|" + nested.Backend.SetCalls);
            secondPanel.Unregister();
        }
    }
}
