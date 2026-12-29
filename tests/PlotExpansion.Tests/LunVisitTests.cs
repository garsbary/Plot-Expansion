using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestLunVisit()
        {
            Section("M2 同一访客与菜单回调");
            var v = new LunVisit();
            Check("未开场不能进近况", false, v.RequestMenu());
            Check("开场", true, v.Open());
            Check("开场只触发一次", false, v.Open());
            Check("购买阶段按铃", true, v.RequestMenu());
            Check("菜单尚未显示时防止连按", false, v.RequestMenu());
            v.RequestFailed();
            Check("启动失败后可重试", true, v.RequestMenu());
            Check("显示首轮近况", true, v.ShowMenu(1));
            Check("预算回调与铃竞争只显示一次", false, v.ShowMenu(1));
            Check("近况按铃不转场", false, v.RequestMenu());
            Check("近况按铃后仍在近况", LunVisit.Step.Menu, v.Phase);
            Check("进入交接", true, v.BeginHandoff(1));
            Check("交接防双击", false, v.BeginHandoff(1));
            Check("空台取消", true, v.RequestMenu());
            Check("取消期间不收取", false, v.BeginConfirmation());
            Check("取消回近况", true, v.ShowMenu(2));
            Check("取消不占次数", false, v.HandoffUsed);
            Check("上一轮交接选项失效", false, v.BeginHandoff(1));
            Check("上一轮离场选项失效", false, v.Leave(1));
            Check("可以重新交接", true, v.BeginHandoff(2));
            Check("未确认不可完成", false, v.CompleteHandoff());
            Check("确认一次", true, v.BeginConfirmation());
            Check("确认期间不可再次扣物", false, v.BeginConfirmation());
            Check("等待清台不可跳过", false, v.ShowMenu(3));
            Check("等待清台不可按铃", false, v.RequestMenu());
            Check("完成一次", true, v.CompleteHandoff());
            Check("拒绝重复完成", false, v.CompleteHandoff());
            Check("拒绝重复确认", false, v.BeginConfirmation());
            Check("返回新菜单", true, v.ShowMenu(3));
            Check("已用额度禁止重复交接", false, v.BeginHandoff(3));
            Check("仅当前菜单可离场", true, v.Leave(3));
            Check("重复离场选项无效", false, v.Leave(3));
            Check("离场一次", true, v.Finish());
            Check("离场延迟回调不可重放", false, v.Finish());
            var next = new LunVisit();
            Check("下一位预算归零直接进菜单", true, next.Open() && next.ShowMenu(1));
            Check("下一位不继承确认", false, next.HandoffUsed);
            Check("无需交接即可离场", true, next.Leave(1) && next.Finish());
            var menu = new LunVisit();
            Check("首访进入菜单", true, menu.Open() && menu.ShowMenu(1));
            Check("D26 零级隐藏帮助", false, menu.CanOfferHelp(0));
            Check("零级拒绝强行进入", false, menu.BeginHelp(1, 0));
            Check("通用帮助", true, menu.BeginHelp(1, 1));
            Check("拒绝跨分支确认", false, menu.ReturnFromChoice(1, LunVisit.Step.Handoff, true));
            Check("帮助取消", true, menu.ReturnFromChoice(1, LunVisit.Step.Help, false));
            Check("旧确认不能抢占取消", false, menu.ReturnFromChoice(1, LunVisit.Step.Help, true));
            Check("帮助重试", true, menu.ShowMenu(2) && menu.BeginHelp(2, 1));
            Check("帮助完成", true, menu.ReturnFromChoice(2, LunVisit.Step.Help, true) && menu.ShowMenu(3));
            Check("帮助用后隐藏", false, menu.CanOfferHelp(1));
            Check("交接取消", true, menu.BeginHandoff(3) && menu.ReturnFromChoice(3, LunVisit.Step.Handoff, false));
            Check("交接重试", true, menu.ShowMenu(4) && menu.BeginHandoff(4));
            Check("交接完成", true, menu.ReturnFromChoice(4, LunVisit.Step.Handoff, true) && menu.ShowMenu(5));
            Check("仅剩离场", true, menu.HandoffUsed && menu.HelpUsed && menu.Leave(5));
        }
    }
}
