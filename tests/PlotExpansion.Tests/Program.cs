using System;
using System.Collections.Generic;
using System.Globalization;
using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    /// <summary>
    /// M1-A 离线单元测试：数据模型默认值 + 纯函数规则边界。
    /// 零外部测试框架；每条断言打印输入/期望/实际，失败时退出码为 1。
    /// </summary>
    internal static class Program
    {
        private static int passCount;
        private static int failCount;
        private static readonly List<string> Failures = new List<string>();

        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Console.WriteLine("Plot Expansion · M1-A 离线单元测试");
            Console.WriteLine("被测源码：src/PlotExpansion/Core/LunState.cs、Core/LunRules.cs");
            Console.WriteLine("测试工程：tests/PlotExpansion.Tests（net10.0，不依赖游戏运行，不读写存档）");
            Console.WriteLine("格式：[PASS/FAIL] 场景（输入） | 期望=... 实际=...");
            Console.WriteLine();

            TestAddictionTierAndRate();
            TestExposureForecastAndTrigger();
            TestExposureOperationsAndDailyTick();
            TestFavor();
            TestAddictionAccrualAndSettlement();
            TestRankAndOpportunities();
            TestServiceAndOverreach();
            TestDefaultState();

            Console.WriteLine();
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("总计：PASS " + passCount + " / FAIL " + failCount);
            if (failCount > 0)
            {
                Console.WriteLine("失败项：");
                foreach (string failure in Failures)
                {
                    Console.WriteLine("  - " + failure);
                }
            }

            Console.WriteLine(failCount == 0 ? "结果：全部通过（退出码 0）" : "结果：存在失败（退出码 1）");
            return failCount == 0 ? 0 : 1;
        }

        // ───────────────────────── 测试分组 ─────────────────────────

        private static void TestAddictionTierAndRate()
        {
            Section("1. 成瘾档 addictionTier 与每日越界增量 dailyExposureRate（分开命名）");

            Check("addictionTier：line=grey addiction=0", 0, LunRules.GetAddictionTier(LunLines.Grey, 0));
            Check("addictionTier：line=grey addiction=1", 1, LunRules.GetAddictionTier(LunLines.Grey, 1));
            Check("addictionTier：line=grey addiction=4", 1, LunRules.GetAddictionTier(LunLines.Grey, 4));
            Check("addictionTier：line=grey addiction=5", 2, LunRules.GetAddictionTier(LunLines.Grey, 5));
            Check("addictionTier：line=grey addiction=8", 2, LunRules.GetAddictionTier(LunLines.Grey, 8));
            Check("addictionTier：line=grey addiction=9", 3, LunRules.GetAddictionTier(LunLines.Grey, 9));
            Check("addictionTier：line=grey addiction=12", 3, LunRules.GetAddictionTier(LunLines.Grey, 12));
            Check("addictionTier：line=white addiction=9（白线恒 0）", 0, LunRules.GetAddictionTier(LunLines.White, 9));
            Check("addictionTier：line=空 addiction=9（未定线恒 0）", 0, LunRules.GetAddictionTier(LunLines.Unset, 9));

            Check("dailyExposureRate：tier=0", 0.0, LunRules.GetDailyExposureRate(0));
            Check("dailyExposureRate：tier=1", 1.0, LunRules.GetDailyExposureRate(1));
            Check("dailyExposureRate：tier=2", 1.5, LunRules.GetDailyExposureRate(2));
            Check("dailyExposureRate：tier=3", 2.0, LunRules.GetDailyExposureRate(3));

            var whiteState = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Addiction = 12 };
            Check("state：白线 addiction=12 → addictionTier=0、dailyExposureRate=0",
                "0/0.0",
                LunRules.GetAddictionTier(whiteState) + "/" + Fmt(LunRules.GetDailyExposureRate(LunRules.GetAddictionTier(whiteState))));

            var greyState = new LunState { Phase = LunPhases.Post, Line = LunLines.Grey, Addiction = 9 };
            Check("state：灰线 addiction=9 → addictionTier=3、dailyExposureRate=2",
                "3/2.0",
                LunRules.GetAddictionTier(greyState) + "/" + Fmt(LunRules.GetDailyExposureRate(LunRules.GetAddictionTier(greyState))));
        }

        private static void TestExposureForecastAndTrigger()
        {
            Section("2. E = V + 5 × dailyExposureRate 与周五触发边界（V ≥ 30 或 E ≥ 30，含等号）");

            // tier 3 → dailyExposureRate = 2，5 × 2 = 10
            Check("E：V=20, tier=3(rate=2) → 20+10", 30.0, LunRules.ExpectedExposure(20.0, 3));
            Check("触发：V=20, tier=3 → E=30（等号）", true, LunRules.IsInspectionTriggered(20.0, 3));
            Check("E：V=19.5, tier=3 → 29.5", 29.5, LunRules.ExpectedExposure(19.5, 3));
            Check("触发：V=19.5, tier=3 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(19.5, 3));

            // tier 2 → dailyExposureRate = 1.5，5 × 1.5 = 7.5
            Check("E：V=22.5, tier=2(rate=1.5) → 30", 30.0, LunRules.ExpectedExposure(22.5, 2));
            Check("触发：V=22.5, tier=2 → E=30（等号）", true, LunRules.IsInspectionTriggered(22.5, 2));
            Check("E：V=22, tier=2 → 29.5", 29.5, LunRules.ExpectedExposure(22.0, 2));
            Check("触发：V=22, tier=2 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(22.0, 2));

            // tier 1 → dailyExposureRate = 1，5 × 1 = 5
            Check("E：V=25, tier=1(rate=1) → 30", 30.0, LunRules.ExpectedExposure(25.0, 1));
            Check("触发：V=25, tier=1 → E=30（等号）", true, LunRules.IsInspectionTriggered(25.0, 1));
            Check("触发：V=24.5, tier=1 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(24.5, 1));

            // tier 0（白线）：dailyExposureRate = 0，E = V
            Check("E：白线(tier=0) V=29.5 → E=V=29.5", 29.5, LunRules.ExpectedExposure(29.5, 0));
            Check("触发：白线 V=29.5 → 不触发", false, LunRules.IsInspectionTriggered(29.5, 0));
            Check("触发：白线 V=30 → E=V=30 触发", true, LunRules.IsInspectionTriggered(30.0, 0));
            Check("触发：V ≥ 30 直接触发（tier=0）", true, LunRules.IsInspectionTriggered(30.0, 0));
            Check("触发：灰线 tier=1、V=30（V ≥ 30 直接触发）", true, LunRules.IsInspectionTriggered(30.0, 1));

            // 从状态派生（先按 line/addiction 得 tier，再查 rate）
            var grey = GreyPost(9, 20.0); // grey addiction=9 → tier 3 → rate 2
            Check("state：灰线 addiction=9（tier=3）V=20 → E", 30.0, LunRules.ExpectedExposure(grey));
            Check("state：灰线 addiction=9 V=20 → 触发", true, LunRules.IsInspectionTriggered(grey));
            grey.Exposure = 19.5;
            Check("state：灰线 addiction=9 V=19.5 → 不触发", false, LunRules.IsInspectionTriggered(grey));
            Check("state：灰线 addiction=9 V=19.5 → E", 29.5, LunRules.ExpectedExposure(grey));

            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Addiction = 12, Exposure = 30.0 };
            Check("state：白线 addiction=12 V=30 → 触发（白线 rate=0，E=V）", true, LunRules.IsInspectionTriggered(white));
            white.Exposure = 29.5;
            Check("state：白线 addiction=12 V=29.5 → 不触发", false, LunRules.IsInspectionTriggered(white));
        }

        private static void TestExposureOperationsAndDailyTick()
        {
            Section("3. 越界增减（0–30、步长 0.5）与每日 tick（含周五时序）");

            Check("AddExposure(0, 0.5)", 0.5, LunRules.AddExposure(0.0, 0.5));
            Check("AddExposure(10, 1.5)", 11.5, LunRules.AddExposure(10.0, 1.5));
            Check("AddExposure(29.5, 2) → 封顶 30", 30.0, LunRules.AddExposure(29.5, 2.0));
            Check("AddExposure(0, -1) → 下限 0", 0.0, LunRules.AddExposure(0.0, -1.0));
            Check("ClampExposure(1.2) → 按 0.5 步长取 1.0", 1.0, LunRules.ClampExposure(1.2));
            Check("ClampExposure(1.3) → 按 0.5 步长取 1.5", 1.5, LunRules.ClampExposure(1.3));

            var tick = GreyPost(9, 5.0); // tier 3 → rate 2
            Check("tick：灰线 post day=1 frozenUntilDay=0 exposure=5 → 涨", true, LunRules.ApplyDailyExposureTick(tick, 1));
            Check("tick：涨后 exposure=7", 7.0, tick.Exposure);

            var frozen = GreyPost(9, 5.0);
            frozen.FrozenUntilDay = 10;
            Check("tick：冻结日 day=10（= frozenUntilDay）不涨", false, LunRules.ApplyDailyExposureTick(frozen, 10));
            Check("tick：冻结日 exposure 保持 5", 5.0, frozen.Exposure);
            Check("tick：解冻后 day=11 恢复涨", true, LunRules.ApplyDailyExposureTick(frozen, 11));
            Check("tick：解冻后 exposure=7", 7.0, frozen.Exposure);

            var pre = new LunState { Phase = LunPhases.Pre, Line = LunLines.Grey, Addiction = 9, Exposure = 5.0 };
            Check("tick：phase=pre 不加（即使 line=grey）", false, LunRules.ApplyDailyExposureTick(pre, 1));
            Check("tick：phase=pre exposure 保持 5", 5.0, pre.Exposure);

            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Addiction = 12, Exposure = 5.0 };
            Check("tick：白线 day=1 不涨", false, LunRules.ApplyDailyExposureTick(white, 1));
            Check("tick：白线 exposure 保持 5", 5.0, white.Exposure);

            var half = GreyPost(5, 10.0); // tier 2 → rate 1.5
            Check("tick：tier=2(rate=1.5) day=3 exposure=10 → 涨", true, LunRules.ApplyDailyExposureTick(half, 3));
            Check("tick：tier=2 涨后 exposure=11.5", 11.5, half.Exposure);

            var capped = GreyPost(9, 29.0); // rate 2
            Check("tick：exposure=29, rate=2 → 涨至 30 封顶", true, LunRules.ApplyDailyExposureTick(capped, 1));
            Check("tick：封顶后 exposure=30", 30.0, capped.Exposure);

            // 周五时序（T-08）：周五当天每日开始先 tick 一次；周五对话结束再用更新后的 V 判 E。
            // D19 是周五（第 1 天周一）。tier=3 → rate=2：
            //   对话前 V=18 → 周五开始 tick 后 V=20 → 对话结束 E = 20 + 5×2 = 30 → 触发。
            var friday = GreyPost(12, 18.0);
            Check("周五时序：日切 tick 前 V=18, E=28 → 尚未触发", false, LunRules.IsInspectionTriggered(friday));
            Check("周五时序：周五每日开始 tick（day=19）执行", true, LunRules.ApplyDailyExposureTick(friday, 19));
            Check("周五时序：tick 后当前 V=20", 20.0, friday.Exposure);
            Check("周五时序：对话结束 E=20+5×2=30 → 触发", true, LunRules.IsInspectionTriggered(friday));

            var fridayBelow = GreyPost(12, 16.0);
            Check("周五时序对照：tick（day=19）执行", true, LunRules.ApplyDailyExposureTick(fridayBelow, 19));
            Check("周五时序对照：tick 后 V=18", 18.0, fridayBelow.Exposure);
            Check("周五时序对照：对话结束 E=18+10=28 → 不触发", false, LunRules.IsInspectionTriggered(fridayBelow));
        }

        private static void TestFavor()
        {
            Section("4. 好感（0–100）与每周 +20 上限");

            Check("ApplyFavorDelta：95 + 10 → 封顶 100", 100, LunRules.ApplyFavorDelta(95, 10));
            Check("ApplyFavorDelta：3 - 10 → 下限 0", 0, LunRules.ApplyFavorDelta(3, -10));
            Check("ApplyFavorDelta：50 + 10", 60, LunRules.ApplyFavorDelta(50, 10));
            Check("ApplyFavorDelta：50 - 30（4 级服务扣费）", 20, LunRules.ApplyFavorDelta(50, -30));

            var first = LunRules.GainWeeklyFavor(0, 0, 10);
            Check("每周好感：favor=0 周累计=0 尝试+10（第 1 次）", "10/10/10", Fmt(first));
            var second = LunRules.GainWeeklyFavor(first.Favor, first.WeeklyFavorGained, 10);
            Check("每周好感：favor=10 周累计=10 尝试+10（第 2 次）", "20/20/10", Fmt(second));
            var third = LunRules.GainWeeklyFavor(second.Favor, second.WeeklyFavorGained, 10);
            Check("每周好感：favor=20 周累计=20 尝试+10（第 3 次，封顶）", "20/20/0", Fmt(third));

            var partial = LunRules.GainWeeklyFavor(50, 15, 10);
            Check("每周好感：favor=50 周累计=15 尝试+10 → 只生效 5", "55/20/5", Fmt(partial));
            var atCap = LunRules.GainWeeklyFavor(95, 0, 10);
            Check("每周好感：favor=95 周累计=0 尝试+10 → 好感只成功 5、周累计只计 5", "100/5/5", Fmt(atCap));
            var weeklyFull = LunRules.GainWeeklyFavor(40, 20, 10);
            Check("每周好感：favor=40 周累计=20 尝试+10 → 不生效", "40/20/0", Fmt(weeklyFull));
            var negative = LunRules.GainWeeklyFavor(40, 20, -5);
            Check("每周好感：amount=-5 → 不生效", "40/20/0", Fmt(negative));

            // 晋升 +20 不受每周 +20 上限约束
            var adv = new LunState { Favor = 50, Visit = new VisitSnapshot { WeeklyFavorGained = 20 } };
            adv.Opps[0].State = OpportunityStates.Open;
            Check("晋升：favor=50 且周累计已满 20，完成机会①", true, LunRules.CompleteOpportunity(adv, 1, 20));
            Check("晋升后：favor=70（+20 不受周上限）、周累计仍 20", "70/20", adv.Favor + "/" + adv.Visit.WeeklyFavorGained);
        }

        private static void TestAddictionAccrualAndSettlement()
        {
            Section("5. 成瘾（三来源各一次合计 +3、对话结束统一结算、0–12、归 0 回白）");

            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Visit = new VisitSnapshot() };
            Check("白线：购买来源不记", false, LunRules.TryAccrueAddiction(white, AddictionSource.Purchase));
            Check("白线：pendingAddictionDelta 保持 0", 0, white.PendingAddictionDelta);
            Check("白线：visit.PurchaseAddiction 保持 false", false, white.Visit.PurchaseAddiction);

            var noVisit = GreyPost(5, 0.0);
            Check("灰线但无 visit 快照：不记来源", false, LunRules.TryAccrueAddiction(noVisit, AddictionSource.Purchase));
            Check("灰线无 visit：pendingAddictionDelta 保持 0", 0, noVisit.PendingAddictionDelta);

            var grey = GreyPost(8, 0.0);
            grey.Visit = new VisitSnapshot();
            Check("灰线：购买第 1 次成功", true, LunRules.TryAccrueAddiction(grey, AddictionSource.Purchase));
            Check("灰线：购买后 pending=1", 1, grey.PendingAddictionDelta);
            Check("灰线：购买第 2 次（重复来源）拒绝", false, LunRules.TryAccrueAddiction(grey, AddictionSource.Purchase));
            Check("灰线：购买重复后 pending 仍 1", 1, grey.PendingAddictionDelta);
            Check("灰线：交违禁品第 1 次成功", true, LunRules.TryAccrueAddiction(grey, AddictionSource.Contraband));
            Check("灰线：交违禁品后 pending=2", 2, grey.PendingAddictionDelta);
            Check("灰线：交违禁品重复拒绝", false, LunRules.TryAccrueAddiction(grey, AddictionSource.Contraband));
            Check("灰线：越权第 1 次成功", true, LunRules.TryAccrueAddiction(grey, AddictionSource.Overreach));
            Check("灰线：越权后 pending=3（三来源合计 +3）", 3, grey.PendingAddictionDelta);
            Check("灰线：越权重复拒绝", false, LunRules.TryAccrueAddiction(grey, AddictionSource.Overreach));
            Check("灰线：三来源用尽后 pending 仍 3（封顶）", 3, grey.PendingAddictionDelta);
            Check("灰线：结算前 addiction 仍 8（未直接改）", 8, grey.Addiction);

            // 对话结束结算：8 + 3 = 11
            LunRules.CommitPendingAddiction(grey);
            Check("对话结束结算：8+3=11", 11, grey.Addiction);
            Check("对话结束结算：line 保持 grey", LunLines.Grey, grey.Line);
            Check("对话结束结算：pendingAddictionDelta 清空为 0", 0, grey.PendingAddictionDelta);
            Check("对话结束结算：thanksPending 仍 false", false, grey.ThanksPending);

            // 成瘾 12 封顶：11 + 3 → 12
            var cap = GreyPost(11, 0.0);
            cap.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(cap, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(cap, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(cap, AddictionSource.Overreach);
            Check("成瘾封顶前：addiction=11 pending=3", "11/3", cap.Addiction + "/" + cap.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(cap);
            Check("成瘾封顶：11+3 → 夹到 12", 12, cap.Addiction);
            Check("成瘾封顶后：pending 清空", 0, cap.PendingAddictionDelta);
            Check("成瘾封顶后：line 保持 grey", LunLines.Grey, cap.Line);

            // 减量（赛纳普斯 -10 / 奥克莫吸 -2 走同一路径）
            var reduce = GreyPost(10, 0.0);
            Check("灰线：记录减量 2", true, LunRules.AddAddictionReduction(reduce, 2));
            Check("灰线：减量 2 后 pending=-2", -2, reduce.PendingAddictionDelta);
            Check("灰线：结算前 addiction 仍 10", 10, reduce.Addiction);
            LunRules.CommitPendingAddiction(reduce);
            Check("减量结算：10-2=8", 8, reduce.Addiction);
            Check("减量结算：line 保持 grey", LunLines.Grey, reduce.Line);
            Check("减量结算：pending 清空", 0, reduce.PendingAddictionDelta);

            Check("白线：AddAddictionReduction 无效", false, LunRules.AddAddictionReduction(white, 2));
            Check("减量 amount=0：无效", false, LunRules.AddAddictionReduction(reduce, 0));

            // 成瘾 1 → 奥克莫吸 -2 → 0：回白线并置感谢
            var toZero = GreyPost(1, 0.0);
            toZero.Visit = new VisitSnapshot();
            Check("灰线：成瘾 1 记录减量 2", true, LunRules.AddAddictionReduction(toZero, 2));
            LunRules.CommitPendingAddiction(toZero);
            Check("成瘾 1-2：夹到 0", 0, toZero.Addiction);
            Check("成瘾归 0：line=white", LunLines.White, toZero.Line);
            Check("成瘾归 0：thanksPending=true", true, toZero.ThanksPending);
            Check("成瘾归 0：pending 清空", 0, toZero.PendingAddictionDelta);

            var bigReduce = GreyPost(2, 0.0);
            Check("灰线：成瘾 2 记录减量 10", true, LunRules.AddAddictionReduction(bigReduce, 10));
            LunRules.CommitPendingAddiction(bigReduce);
            Check("减量结算：2-10 → 0（不低于 0）", 0, bigReduce.Addiction);
            Check("减量结算：2-10 → line=white", LunLines.White, bigReduce.Line);
            Check("减量结算：2-10 → thanksPending=true", true, bigReduce.ThanksPending);

            // 同一来访多件治疗品：每次实际成交调用一次，逐次累计（定稿未设每次来访减量次数上限）
            var multiTreat = GreyPost(12, 0.0);
            multiTreat.Visit = new VisitSnapshot();
            Check("灰线多件治疗：赛纳普斯 -10 成交一次", true, LunRules.AddAddictionReduction(multiTreat, 10));
            Check("灰线多件治疗：奥克莫吸 -2 成交一次", true, LunRules.AddAddictionReduction(multiTreat, 2));
            Check("灰线多件治疗：多次减量累计 pending=-12", -12, multiTreat.PendingAddictionDelta);
            Check("灰线多件治疗：结算前 addiction 仍 12", 12, multiTreat.Addiction);
            LunRules.CommitPendingAddiction(multiTreat);
            Check("灰线多件治疗：结算 12-12 → 0", 0, multiTreat.Addiction);
            Check("灰线多件治疗：归 0 回 white", LunLines.White, multiTreat.Line);
            Check("灰线多件治疗：归 0 置 thanksPending", true, multiTreat.ThanksPending);
            Check("灰线多件治疗：pending 清空", 0, multiTreat.PendingAddictionDelta);

            var sameTreatTwice = GreyPost(12, 0.0);
            sameTreatTwice.Visit = new VisitSnapshot();
            Check("同一治疗品两次成交：第 1 次 -10", true, LunRules.AddAddictionReduction(sameTreatTwice, 10));
            Check("同一治疗品两次成交：第 2 次仍可记录 -10（核心函数不按来源去重）", true, LunRules.AddAddictionReduction(sameTreatTwice, 10));
            Check("同一治疗品两次成交：pending=-20", -20, sameTreatTwice.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(sameTreatTwice);
            Check("同一治疗品两次成交：结算 12-20 → 0（不低于 0）", 0, sameTreatTwice.Addiction);

            // 白线结算恒 0
            var whiteSettle = new LunState
            {
                Phase = LunPhases.Post,
                Line = LunLines.White,
                Addiction = 7,
                PendingAddictionDelta = 5,
                ThanksPending = false
            };
            LunRules.CommitPendingAddiction(whiteSettle);
            Check("白线结算：addiction 恒 0", 0, whiteSettle.Addiction);
            Check("白线结算：pending 清空", 0, whiteSettle.PendingAddictionDelta);
            Check("白线结算：line 保持 white", LunLines.White, whiteSettle.Line);
            Check("白线结算：thanksPending 不被改写", false, whiteSettle.ThanksPending);

            // 未定线（phase=pre）保护：只清 pending，不改 addiction/line
            var preSettle = new LunState
            {
                Phase = LunPhases.Pre,
                Line = LunLines.Unset,
                Addiction = 5,
                PendingAddictionDelta = 2
            };
            LunRules.CommitPendingAddiction(preSettle);
            Check("未定线保护：pending 清空", 0, preSettle.PendingAddictionDelta);
            Check("未定线保护：addiction 保持 5", 5, preSettle.Addiction);
            Check("未定线保护：line 保持空", LunLines.Unset, preSettle.Line);
        }

        private static void TestRankAndOpportunities()
        {
            Section("6. 警衔 rank = min(5, 机会 1..6 中 done 数量) 与晋升机会");

            var fresh = new LunState();
            Check("默认：6 个晋升机会（①–⑥）", 6, fresh.Opps.Length);
            Check("默认：opportunity[1] = locked/0", OpportunityStates.Locked + "/0", fresh.Opps[0].State + "/" + fresh.Opps[0].Day);
            Check("默认：CalculateRank=0", 0, LunRules.CalculateRank(fresh));
            Check("默认：state.Rank=0", 0, fresh.Rank);

            var mixed = new LunState();
            mixed.Opps[0].State = OpportunityStates.Done;
            mixed.Opps[1].State = OpportunityStates.Open;
            mixed.Opps[2].State = OpportunityStates.Done;
            mixed.Opps[3].State = OpportunityStates.Missed;
            mixed.Opps[4].State = OpportunityStates.Locked;
            mixed.Opps[5].State = OpportunityStates.Done;
            Check("混合态：done 3 / open 1 / missed 1 / locked 1 → rank=3（missed 不算）", 3, LunRules.CalculateRank(mixed));

            var five = new LunState();
            for (int i = 0; i < 5; i++)
            {
                five.Opps[i].State = OpportunityStates.Done;
            }

            Check("5 项 done（第 6 项 locked）→ rank=5", 5, LunRules.CalculateRank(five));

            var six = new LunState();
            for (int i = 0; i < 6; i++)
            {
                six.Opps[i].State = OpportunityStates.Done;
            }

            Check("6 项 done → min(5,6)=5", 5, LunRules.CalculateRank(six));

            // ⑦ 不参与：即使数组里塞了第 7 项也不计数
            var seven = new LunState { Opps = new Opportunity[7] };
            for (int i = 0; i < 7; i++)
            {
                seven.Opps[i] = new Opportunity();
            }

            seven.Opps[0].State = OpportunityStates.Done;
            seven.Opps[1].State = OpportunityStates.Done;
            seven.Opps[6].State = OpportunityStates.Done; // 下标 6 = 第 7 项
            Check("数组含第 7 项且 done：只统计 1..6 → rank=2", 2, LunRules.CalculateRank(seven));

            var a = new LunState();
            Check("完成 locked 的①：拒绝", false, LunRules.CompleteOpportunity(a, 1, 20));
            Check("拒绝后：① 仍 locked/0", OpportunityStates.Locked + "/0", a.Opps[0].State + "/" + a.Opps[0].Day);
            Check("拒绝后：favor 仍 0", 0, a.Favor);
            Check("拒绝后：rank 仍 0", 0, a.Rank);

            a.Opps[1].State = OpportunityStates.Open; // 机会②
            Check("完成 open 的②：成功", true, LunRules.CompleteOpportunity(a, 2, 30));
            Check("② 置 done 并记录完成日", OpportunityStates.Done + "/30", a.Opps[1].State + "/" + a.Opps[1].Day);
            Check("完成②：好感 +20", 20, a.Favor);
            Check("完成②：重算 rank=1", 1, a.Rank);
            a.Opps[1].State = OpportunityStates.Done;
            Check("对已 done 的②再次完成：拒绝", false, LunRules.CompleteOpportunity(a, 2, 31));
            Check("重复完成被拒后：favor 仍 20", 20, a.Favor);
            Check("重复完成被拒后：完成日仍 30", 30, a.Opps[1].Day);

            var missed = new LunState();
            missed.Opps[2].State = OpportunityStates.Missed;
            Check("完成 missed 的③：拒绝", false, LunRules.CompleteOpportunity(missed, 3, 30));
            Check("missed 被拒后：③ 仍 missed", OpportunityStates.Missed, missed.Opps[2].State);

            var invalid = new LunState();
            Check("oppId=0：拒绝", false, LunRules.CompleteOpportunity(invalid, 0, 10));
            Check("oppId=7（⑦不加入 v0.1）：拒绝", false, LunRules.CompleteOpportunity(invalid, 7, 10));
            Check("oppId=-1：拒绝", false, LunRules.CompleteOpportunity(invalid, -1, 10));
            Check("非法 oppId 后：favor 仍 0、rank 仍 0", "0/0", invalid.Favor + "/" + invalid.Rank);

            var fiveDone = new LunState { Favor = 95 };
            for (int i = 0; i < 4; i++)
            {
                fiveDone.Opps[i].State = OpportunityStates.Done;
            }

            fiveDone.Opps[4].State = OpportunityStates.Open;
            Check("4 done + 完成 open 的⑤（favor=95 → 封顶 100）：成功", true, LunRules.CompleteOpportunity(fiveDone, 5, 55));
            Check("完成⑤后：rank=5", 5, fiveDone.Rank);
            Check("完成⑤后：favor 封顶 100", 100, fiveDone.Favor);
            Check("完成⑤后：⑤ 记录完成日 55", OpportunityStates.Done + "/55", fiveDone.Opps[4].State + "/" + fiveDone.Opps[4].Day);
        }

        private static void TestServiceAndOverreach()
        {
            Section("7. 服务扣费表与越权（50 × 越级等级）");

            int[] ranks = { 2, 3, 4, 5 };
            int[] favorCosts = { 10, 20, 30, 40 };
            int[] exposureGains = { 1, 2, 3, 4 };
            for (int i = 0; i < ranks.Length; i++)
            {
                int rank = ranks[i];
                Check("服务扣好感：目标等级 " + rank + " → -" + favorCosts[i], favorCosts[i], LunRules.GetServiceFavorCost(rank));
                Check("服务加越界：目标等级 " + rank + " → +" + exposureGains[i], exposureGains[i], LunRules.GetServiceExposureGain(rank));
            }

            Check("1 级无服务：好感扣费 0", 0, LunRules.GetServiceFavorCost(1));
            Check("1 级无服务：越界 0", 0, LunRules.GetServiceExposureGain(1));
            Check("非法目标等级 6：好感扣费 0", 0, LunRules.GetServiceFavorCost(6));
            Check("非法目标等级 0：越界 0", 0, LunRules.GetServiceExposureGain(0));

            Check("越级等级：2 → 4", 2, LunRules.GetOverreachLevel(2, 4));
            Check("越级等级：4 → 4（本职）", 0, LunRules.GetOverreachLevel(4, 4));
            Check("越级等级：5 → 2（不越级）", 0, LunRules.GetOverreachLevel(5, 2));
            Check("越级等级：1 → 5", 4, LunRules.GetOverreachLevel(1, 5));

            Check("越权成瘾品价值：2 → 4（50×2）", 100, LunRules.GetOverreachContrabandValue(2, 4));
            Check("越权成瘾品价值：4 → 4（本职为 0）", 0, LunRules.GetOverreachContrabandValue(4, 4));
            Check("越权成瘾品价值：1 → 5（50×4）", 200, LunRules.GetOverreachContrabandValue(1, 5));

            Check("越权额外越界：2 → 4 → +1", 1, LunRules.GetOverreachExposureBonus(2, 4));
            Check("越权额外越界：4 → 4 → 0", 0, LunRules.GetOverreachExposureBonus(4, 4));
            Check("服务总越界：2 → 4（基础 3 + 越权 1）", 4, LunRules.GetTotalServiceExposureGain(2, 4));
            Check("服务总越界：4 → 4（基础 3）", 3, LunRules.GetTotalServiceExposureGain(4, 4));
            Check("服务总越界：1 → 5（基础 4 + 越权 1）", 5, LunRules.GetTotalServiceExposureGain(1, 5));

            // 越权示例：2 级、成瘾档 2 做 4 级服务
            var overreach = GreyPost(8, 0.0); // grey addiction=8 → tier 2
            overreach.Visit = new VisitSnapshot();
            Check("越权示例：当前 2 级 → 4 级扣好感", 30, LunRules.GetServiceFavorCost(4));
            Check("越权示例：当前 2 级 → 4 级越界增量", 4, LunRules.GetTotalServiceExposureGain(2, 4));
            Check("越权示例：当前 2 级 → 4 级成瘾品价值", 100, LunRules.GetOverreachContrabandValue(2, 4));
            Check("越权示例：灰线记录越权成瘾源", true, LunRules.TryAccrueAddiction(overreach, AddictionSource.Overreach));
            Check("越权示例：pendingAddictionDelta=+1（对话结束才结算）", 1, overreach.PendingAddictionDelta);
        }

        private static void TestDefaultState()
        {
            Section("8. 数据模型默认值（§5.1）");

            var d = new LunState();
            string summary = string.Join("|", new[]
            {
                "schema=" + d.Schema,
                "phase=" + d.Phase,
                "line=" + (d.Line ?? "<null>"),
                "favor=" + d.Favor,
                "addiction=" + d.Addiction,
                "exposure=" + d.Exposure.ToString("0.0##", CultureInfo.InvariantCulture),
                "frozenUntilDay=" + d.FrozenUntilDay,
                "rank=" + d.Rank,
                "pendingReport=" + (d.PendingReport == null ? "null" : "object"),
                "lastVisitDay=" + d.LastVisitDay,
                "visit=" + (d.Visit == null ? "null" : "object"),
                "pendingAddictionDelta=" + d.PendingAddictionDelta,
                "thanksPending=" + d.ThanksPending,
                "inspectionReplaceArmed=" + d.InspectionReplaceArmed,
                "evidenceRemoveDay=" + d.EvidenceRemoveDay,
                "contrabandTotal=" + d.ContrabandTotal,
                "inspection=" + (d.Inspection == null ? "null" : "object"),
                "routineReview=" + (d.RoutineReview == null ? "null" : "object"),
                "reviewFlags=" + (d.ReviewFlags == null ? "null" : "object"),
                "patrolOpp7=" + d.PatrolOpp7,
                "deathPending=" + d.DeathPending,
                "lunDead=" + d.LunDead
            });
            Check("新状态默认值（22 项标量/对象字段）",
                "schema=1|phase=pre|line=|favor=0|addiction=0|exposure=0.0|frozenUntilDay=0|rank=0|pendingReport=null|lastVisitDay=0|visit=null|pendingAddictionDelta=0|thanksPending=False|inspectionReplaceArmed=False|evidenceRemoveDay=0|contrabandTotal=0|inspection=null|routineReview=null|reviewFlags=null|patrolOpp7=disabled|deathPending=False|lunDead=False",
                summary);

            Check("stashDeliveries 默认是空列表（非 null）",
                "empty",
                d.StashDeliveries == null ? "null" : (d.StashDeliveries.Count == 0 ? "empty" : "count=" + d.StashDeliveries.Count));

            Check("opps 默认 6 项", 6, d.Opps.Length);
            string oppSummary = string.Join(",", RenderOpps(d.Opps));
            Check("opps 默认全部 locked/0",
                "locked/0,locked/0,locked/0,locked/0,locked/0,locked/0",
                oppSummary);
            Check("默认状态 CalculateRank=0", 0, LunRules.CalculateRank(d));

            d.Opps[0].State = OpportunityStates.Done;
            d.Opps[0].Day = 20;
            var d2 = new LunState();
            Check("新状态之间不共享机会数组（另一个新状态①仍 locked/0）",
                "locked/0",
                d2.Opps[0].State + "/" + d2.Opps[0].Day);
            Check("修改一个状态的①后，另一个新状态 rank 仍 0", 0, LunRules.CalculateRank(d2));

            var visit = new VisitSnapshot();
            string visitSummary = string.Join("|", new[]
            {
                "day=" + visit.Day,
                "kind=" + (visit.Kind ?? "<null>"),
                "phase=" + (visit.Phase ?? "<null>"),
                "rankAtArrival=" + visit.RankAtArrival,
                "tierAtArrival=" + visit.TierAtArrival,
                "favorAtArrival=" + visit.FavorAtArrival,
                "serviceUsed=" + visit.ServiceUsed,
                "contrabandUsed=" + visit.ContrabandUsed,
                "purchaseAddiction=" + visit.PurchaseAddiction,
                "contrabandAddiction=" + visit.ContrabandAddiction,
                "overturnAddiction=" + visit.OverturnAddiction,
                "weeklyFavorGained=" + visit.WeeklyFavorGained
            });
            Check("VisitSnapshot 默认值",
                "day=0|kind=|phase=|rankAtArrival=0|tierAtArrival=0|favorAtArrival=0|serviceUsed=False|contrabandUsed=False|purchaseAddiction=False|contrabandAddiction=False|overturnAddiction=False|weeklyFavorGained=0",
                visitSummary);
        }

        // ───────────────────────── 工具 ─────────────────────────

        private static void Section(string title)
        {
            Console.WriteLine();
            Console.WriteLine("── " + title + " ──");
        }

        private static LunState GreyPost(int addiction, double exposure)
        {
            return new LunState
            {
                Phase = LunPhases.Post,
                Line = LunLines.Grey,
                Addiction = addiction,
                Exposure = exposure
            };
        }

        private static string Fmt(double value)
        {
            return value.ToString("0.0##", CultureInfo.InvariantCulture);
        }

        private static string Fmt(FavorGainResult result)
        {
            return result.Favor + "/" + result.WeeklyFavorGained + "/" + result.Applied;
        }

        private static IEnumerable<string> RenderOpps(Opportunity[] opps)
        {
            foreach (Opportunity opp in opps)
            {
                yield return opp.State + "/" + opp.Day;
            }
        }

        private static void Check<T>(string scenario, T expected, T actual)
        {
            bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
            string line = scenario + " | 期望=" + Format(expected) + " 实际=" + Format(actual);
            if (ok)
            {
                passCount++;
                Console.WriteLine("[PASS] " + line);
            }
            else
            {
                failCount++;
                Failures.Add(line);
                Console.WriteLine("[FAIL] " + line);
            }
        }

        private static string Format<T>(T value)
        {
            if (value == null)
            {
                return "null";
            }

            if (value is double d)
            {
                return d.ToString("0.0##", CultureInfo.InvariantCulture);
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }
}
