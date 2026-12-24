using System;
using System.Collections.Generic;
using System.Globalization;
using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    /// <summary>
    /// M1-A rev2 离线单元测试：数据模型默认值 + 纯函数规则边界（含 2026-12-24 成瘾与每日 tick 修订）。
    /// 零外部测试框架；每条断言打印输入/期望/实际，失败时退出码为 1。
    /// </summary>
    internal static class Program
    {
        private static int passCount;
        private static int failCount;
        private static readonly List<string> Failures = new List<string>();

        private const string PinkId = "item_pink_alt_injector";
        private const string SanapusId = "item_black_injector";
        private const string LiquidNomoreId = "liquid_nomore";

        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Console.WriteLine("Plot Expansion · M1-A rev2 离线单元测试（成瘾规则与每日 tick 修订）");
            Console.WriteLine("被测源码：src/PlotExpansion/Core/LunState.cs、Core/LunRules.cs");
            Console.WriteLine("测试工程：tests/PlotExpansion.Tests（net10.0，不依赖游戏运行，不读写存档）");
            Console.WriteLine("格式：[PASS/FAIL] 场景（输入） | 期望=... 实际=...");
            Console.WriteLine();

            TestAddictionTierAndRate();
            TestExposureForecastAndTrigger();
            TestExposureOperationsAndDailyTick();
            TestFavor();
            TestAddictionAccrualSources();
            TestAddictionReductionPurityAndDedup();
            TestAddictionSettlementPriority();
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

            Check("E：V=20, tier=3(rate=2) → 20+10", 30.0, LunRules.ExpectedExposure(20.0, 3));
            Check("触发：V=20, tier=3 → E=30（等号）", true, LunRules.IsInspectionTriggered(20.0, 3));
            Check("E：V=19.5, tier=3 → 29.5", 29.5, LunRules.ExpectedExposure(19.5, 3));
            Check("触发：V=19.5, tier=3 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(19.5, 3));

            Check("E：V=22.5, tier=2(rate=1.5) → 30", 30.0, LunRules.ExpectedExposure(22.5, 2));
            Check("触发：V=22.5, tier=2 → E=30（等号）", true, LunRules.IsInspectionTriggered(22.5, 2));
            Check("E：V=22, tier=2 → 29.5", 29.5, LunRules.ExpectedExposure(22.0, 2));
            Check("触发：V=22, tier=2 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(22.0, 2));

            Check("E：V=25, tier=1(rate=1) → 30", 30.0, LunRules.ExpectedExposure(25.0, 1));
            Check("触发：V=25, tier=1 → E=30（等号）", true, LunRules.IsInspectionTriggered(25.0, 1));
            Check("触发：V=24.5, tier=1 → E=29.5 不触发", false, LunRules.IsInspectionTriggered(24.5, 1));

            Check("E：白线(tier=0) V=29.5 → E=V=29.5", 29.5, LunRules.ExpectedExposure(29.5, 0));
            Check("触发：白线 V=29.5 → 不触发", false, LunRules.IsInspectionTriggered(29.5, 0));
            Check("触发：白线 V=30 → E=V=30 触发", true, LunRules.IsInspectionTriggered(30.0, 0));
            Check("触发：V ≥ 30 直接触发（tier=0）", true, LunRules.IsInspectionTriggered(30.0, 0));
            Check("触发：灰线 tier=1、V=30（V ≥ 30 直接触发）", true, LunRules.IsInspectionTriggered(30.0, 1));

            var grey = GreyPost(9, 20.0);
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
            Section("3. 越界增减（0–30、步长 0.5）与每日 tick 去重（lastExposureTickDay，含周五时序）");

            Check("AddExposure(0, 0.5)", 0.5, LunRules.AddExposure(0.0, 0.5));
            Check("AddExposure(10, 1.5)", 11.5, LunRules.AddExposure(10.0, 1.5));
            Check("AddExposure(29.5, 2) → 封顶 30", 30.0, LunRules.AddExposure(29.5, 2.0));
            Check("AddExposure(0, -1) → 下限 0", 0.0, LunRules.AddExposure(0.0, -1.0));
            Check("ClampExposure(1.2) → 按 0.5 步长取 1.0", 1.0, LunRules.ClampExposure(1.2));
            Check("ClampExposure(1.3) → 按 0.5 步长取 1.5", 1.5, LunRules.ClampExposure(1.3));

            // ── 基础 tick 与同日去重 ──
            var tick = GreyPost(9, 5.0); // tier 3 → rate 2
            Check("tick：初始水位 lastExposureTickDay=0（默认）", 0, tick.LastExposureTickDay);
            Check("tick：灰线 post day=1 frozenUntilDay=0 exposure=5 → 涨", true, LunRules.ApplyDailyExposureTick(tick, 1));
            Check("tick：涨后 exposure=7", 7.0, tick.Exposure);
            Check("tick：处理后水位 lastExposureTickDay=1", 1, tick.LastExposureTickDay);
            Check("tick：同一天再次调用 day=1 → 拒绝", false, LunRules.ApplyDailyExposureTick(tick, 1));
            Check("tick：同日重复调用后 exposure 仍 7（不重复涨）", 7.0, tick.Exposure);
            Check("tick：同日重复调用后水位仍 1", 1, tick.LastExposureTickDay);
            Check("tick：跨日 day=2 正常涨", true, LunRules.ApplyDailyExposureTick(tick, 2));
            Check("tick：day=2 后 exposure=9", 9.0, tick.Exposure);
            Check("tick：day=2 后水位=2", 2, tick.LastExposureTickDay);

            // ── 冻结日与解冻 ──
            var frozen = GreyPost(9, 5.0);
            frozen.FrozenUntilDay = 10;
            Check("tick：冻结日 day=10（= frozenUntilDay）不涨", false, LunRules.ApplyDailyExposureTick(frozen, 10));
            Check("tick：冻结日 exposure 保持 5", 5.0, frozen.Exposure);
            Check("tick：冻结日处理也推进水位到 10", 10, frozen.LastExposureTickDay);
            Check("tick：冻结日同日重复 day=10 → 拒绝", false, LunRules.ApplyDailyExposureTick(frozen, 10));
            Check("tick：冻结日日期回拨 day=9 → 拒绝", false, LunRules.ApplyDailyExposureTick(frozen, 9));
            Check("tick：冻结日回拨后水位仍 10", 10, frozen.LastExposureTickDay);
            Check("tick：解冻后 day=11 恢复涨", true, LunRules.ApplyDailyExposureTick(frozen, 11));
            Check("tick：解冻后 exposure=7", 7.0, frozen.Exposure);
            Check("tick：解冻后水位=11", 11, frozen.LastExposureTickDay);

            // ── pre / 白线：不涨但推进水位 ──
            var pre = new LunState { Phase = LunPhases.Pre, Line = LunLines.Grey, Addiction = 9, Exposure = 5.0 };
            Check("tick：phase=pre day=1 不涨", false, LunRules.ApplyDailyExposureTick(pre, 1));
            Check("tick：phase=pre exposure 保持 5", 5.0, pre.Exposure);
            Check("tick：phase=pre 也推进水位到 1", 1, pre.LastExposureTickDay);
            Check("tick：phase=pre 同日重复 day=1 → 拒绝", false, LunRules.ApplyDailyExposureTick(pre, 1));
            Check("tick：phase=pre day=2 仍不涨但水位到 2", 2, AdvanceTickAndGetWatermark(pre, 2));

            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Addiction = 12, Exposure = 5.0 };
            Check("tick：白线 day=1 不涨", false, LunRules.ApplyDailyExposureTick(white, 1));
            Check("tick：白线 exposure 保持 5", 5.0, white.Exposure);
            Check("tick：白线 day=1 也推进水位到 1", 1, white.LastExposureTickDay);
            Check("tick：白线同日重复 day=1 → 拒绝", false, LunRules.ApplyDailyExposureTick(white, 1));
            Check("tick：白线 day=2 仍不涨、水位到 2", 2, AdvanceTickAndGetWatermark(white, 2));
            Check("tick：白线 exposure 仍 5", 5.0, white.Exposure);

            // ── rate 1.5 / 封顶 / 已 30 ──
            var half = GreyPost(5, 10.0); // tier 2 → rate 1.5
            Check("tick：tier=2(rate=1.5) day=3 exposure=10 → 涨", true, LunRules.ApplyDailyExposureTick(half, 3));
            Check("tick：tier=2 涨后 exposure=11.5", 11.5, half.Exposure);
            Check("tick：tier=2 水位=3", 3, half.LastExposureTickDay);

            var capped = GreyPost(9, 29.0); // rate 2
            Check("tick：exposure=29, rate=2 → 涨至 30 封顶", true, LunRules.ApplyDailyExposureTick(capped, 1));
            Check("tick：封顶后 exposure=30", 30.0, capped.Exposure);
            Check("tick：封顶当日水位=1", 1, capped.LastExposureTickDay);
            Check("tick：已达 30 后 day=2 不涨", false, LunRules.ApplyDailyExposureTick(capped, 2));
            Check("tick：已达 30 后 exposure 仍 30", 30.0, capped.Exposure);
            Check("tick：已达 30 后水位仍推进到 2", 2, capped.LastExposureTickDay);

            var alreadyMax = GreyPost(12, 30.0);
            Check("tick：初始 exposure=30 day=1 不涨", false, LunRules.ApplyDailyExposureTick(alreadyMax, 1));
            Check("tick：初始 exposure=30 水位推进到 1", 1, alreadyMax.LastExposureTickDay);
            Check("tick：初始 exposure=30 保持 30", 30.0, alreadyMax.Exposure);

            // ── 日期回拨 / 跳日 / 非法 day / 旧档默认 ──
            var rollback = GreyPost(9, 5.0);
            Check("tick：day=5 首次 → 涨至 7", true, LunRules.ApplyDailyExposureTick(rollback, 5));
            Check("tick：day=5 后 exposure=7", 7.0, rollback.Exposure);
            Check("tick：日期回拨 day=4 → 拒绝", false, LunRules.ApplyDailyExposureTick(rollback, 4));
            Check("tick：回拨后 exposure 仍 7", 7.0, rollback.Exposure);
            Check("tick：回拨后水位仍 5", 5, rollback.LastExposureTickDay);
            Check("tick：再次 day=5（同日）→ 拒绝", false, LunRules.ApplyDailyExposureTick(rollback, 5));
            Check("tick：day=6 恢复涨", true, LunRules.ApplyDailyExposureTick(rollback, 6));
            Check("tick：day=6 后 exposure=9、水位=6", "9.0/6", Fmt(rollback.Exposure) + "/" + rollback.LastExposureTickDay);

            var jump = GreyPost(9, 5.0);
            Check("tick 跳日：day=5 首次执行 → 7", true, LunRules.ApplyDailyExposureTick(jump, 5));
            Check("tick 跳日：day=5 → day=8 只执行一次（+2 而非 +6）", true, LunRules.ApplyDailyExposureTick(jump, 8));
            Check("tick 跳日：跳日后 exposure=9（不补算 6/7）", 9.0, jump.Exposure);
            Check("tick 跳日：跳日后水位=8", 8, jump.LastExposureTickDay);
            Check("tick 跳日：同日 day=8 再调用拒绝", false, LunRules.ApplyDailyExposureTick(jump, 8));
            Check("tick 跳日：拒绝后 exposure 仍 9", 9.0, jump.Exposure);

            var invalidDay = GreyPost(9, 5.0);
            Check("tick：day=0 无效（不改状态）", false, LunRules.ApplyDailyExposureTick(invalidDay, 0));
            Check("tick：day=0 后 exposure 仍 5、水位仍 0", "5.0/0", Fmt(invalidDay.Exposure) + "/" + invalidDay.LastExposureTickDay);
            Check("tick：day=-1 无效", false, LunRules.ApplyDailyExposureTick(invalidDay, -1));
            Check("tick：day=-1 后水位仍 0", 0, invalidDay.LastExposureTickDay);

            var legacy = GreyPost(9, 5.0); // LastExposureTickDay 默认 0
            Check("tick 旧档默认：LastExposureTickDay=0 可处理 D1", true, LunRules.ApplyDailyExposureTick(legacy, 1));
            Check("tick 旧档默认：D1 后 exposure=7、水位=1", "7.0/1", Fmt(legacy.Exposure) + "/" + legacy.LastExposureTickDay);

            var persisted = GreyPost(9, 5.0);
            persisted.LastExposureTickDay = 19;
            Check("tick 已持久化水位：day=19 同日拒绝", false, LunRules.ApplyDailyExposureTick(persisted, 19));
            Check("tick 已持久化水位：拒绝后 exposure=5、水位=19", "5.0/19", Fmt(persisted.Exposure) + "/" + persisted.LastExposureTickDay);
            Check("tick 已持久化水位：day=20 正常涨", true, LunRules.ApplyDailyExposureTick(persisted, 20));
            Check("tick 已持久化水位：day=20 后 exposure=7、水位=20", "7.0/20", Fmt(persisted.Exposure) + "/" + persisted.LastExposureTickDay);

            // ── 周五时序（T-08）：周五当天每日开始先 tick 一次；对话结束再用更新后的 V 判 E ──
            // D19 是周五（第 1 天周一）。tier=3 → rate=2：
            //   对话前 V=18 → 周五开始 tick 后 V=20 → 对话结束 E = 20 + 5×2 = 30 → 触发。
            var friday = GreyPost(12, 18.0);
            Check("周五时序：日切 tick 前 V=18, E=28 → 尚未触发", false, LunRules.IsInspectionTriggered(friday));
            Check("周五时序：周五每日开始 tick（day=19）执行", true, LunRules.ApplyDailyExposureTick(friday, 19));
            Check("周五时序：tick 后当前 V=20", 20.0, friday.Exposure);
            Check("周五时序：tick 后水位=19", 19, friday.LastExposureTickDay);
            Check("周五时序：同日再次 tick（day=19）拒绝", false, LunRules.ApplyDailyExposureTick(friday, 19));
            Check("周五时序：重复 tick 后 V 仍 20", 20.0, friday.Exposure);
            Check("周五时序：对话结束 E=20+5×2=30 → 触发", true, LunRules.IsInspectionTriggered(friday));

            var fridayBelow = GreyPost(12, 16.0);
            Check("周五时序对照：tick（day=19）执行", true, LunRules.ApplyDailyExposureTick(fridayBelow, 19));
            Check("周五时序对照：tick 后 V=18", 18.0, fridayBelow.Exposure);
            Check("周五时序对照：对话结束 E=18+10=28 → 不触发", false, LunRules.IsInspectionTriggered(fridayBelow));
        }

        private static int AdvanceTickAndGetWatermark(LunState state, int day)
        {
            LunRules.ApplyDailyExposureTick(state, day);
            return state.LastExposureTickDay;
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

            var adv = new LunState { Favor = 50, Visit = new VisitSnapshot { WeeklyFavorGained = 20 } };
            adv.Opps[0].State = OpportunityStates.Open;
            Check("晋升：favor=50 且周累计已满 20，完成机会①", true, LunRules.CompleteOpportunity(adv, 1, 20));
            Check("晋升后：favor=70（+20 不受周上限）、周累计仍 20", "70/20", adv.Favor + "/" + adv.Visit.WeeklyFavorGained);
        }

        private static void TestAddictionAccrualSources()
        {
            Section("5. 成瘾正向上限：购买 +1 / 上缴 +1 / 越权 +1 独立、合计最多 +3（不按物品 ID 累加）");

            Check("常量 MaxAddictionGainPerVisit=3", 3, LunRules.MaxAddictionGainPerVisit);

            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Visit = new VisitSnapshot() };
            Check("白线：购买来源不记", false, LunRules.TryAccrueAddiction(white, AddictionSource.Purchase));
            Check("白线：pendingAddictionDelta 保持 0", 0, white.PendingAddictionDelta);
            Check("白线：visit.PurchaseAddiction 保持 false", false, white.Visit.PurchaseAddiction);

            var noVisit = GreyPost(5, 0.0);
            Check("灰线但无 visit 快照：不记来源", false, LunRules.TryAccrueAddiction(noVisit, AddictionSource.Purchase));
            Check("灰线无 visit：pendingAddictionDelta 保持 0", 0, noVisit.PendingAddictionDelta);

            // 单个来源多次调用（模拟多个不同 ID / 同 ID 多件）只 +1
            var purchaseOnly = GreyPost(8, 0.0);
            purchaseOnly.Visit = new VisitSnapshot();
            int purchaseSuccess = 0;
            for (int i = 0; i < 5; i++)
            {
                if (LunRules.TryAccrueAddiction(purchaseOnly, AddictionSource.Purchase))
                {
                    purchaseSuccess++;
                }
            }

            Check("购买环节：5 次调用（模拟多种/多件/多 ID）仅成功 1 次", 1, purchaseSuccess);
            Check("购买环节：pendingAddictionDelta=+1", 1, purchaseOnly.PendingAddictionDelta);
            Check("购买环节：仅 PurchaseAddiction=true", "True/False/False",
                purchaseOnly.Visit.PurchaseAddiction + "/" + purchaseOnly.Visit.ContrabandAddiction + "/" + purchaseOnly.Visit.OverturnAddiction);
            LunRules.CommitPendingAddiction(purchaseOnly);
            Check("购买环节单独：8+1=9", 9, purchaseOnly.Addiction);

            var contrabandOnly = GreyPost(8, 0.0);
            contrabandOnly.Visit = new VisitSnapshot();
            Check("上缴环节：第 1 次成功", true, LunRules.TryAccrueAddiction(contrabandOnly, AddictionSource.Contraband));
            Check("上缴环节：第 2 次拒绝（多 ID/多件不累加）", false, LunRules.TryAccrueAddiction(contrabandOnly, AddictionSource.Contraband));
            Check("上缴环节：pendingAddictionDelta=+1", 1, contrabandOnly.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(contrabandOnly);
            Check("上缴环节单独：8+1=9", 9, contrabandOnly.Addiction);

            var overreachOnly = GreyPost(8, 0.0);
            overreachOnly.Visit = new VisitSnapshot();
            Check("越权来源：第 1 次成功", true, LunRules.TryAccrueAddiction(overreachOnly, AddictionSource.Overreach));
            Check("越权来源：第 2 次拒绝（整笔一次）", false, LunRules.TryAccrueAddiction(overreachOnly, AddictionSource.Overreach));
            Check("越权来源：pendingAddictionDelta=+1", 1, overreachOnly.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(overreachOnly);
            Check("越权来源单独：8+1=9", 9, overreachOnly.Addiction);

            // 两两组合均 +2
            var purchaseAndContraband = GreyPost(8, 0.0);
            purchaseAndContraband.Visit = new VisitSnapshot();
            Check("组合：购买成功", true, LunRules.TryAccrueAddiction(purchaseAndContraband, AddictionSource.Purchase));
            Check("组合：上缴成功", true, LunRules.TryAccrueAddiction(purchaseAndContraband, AddictionSource.Contraband));
            Check("组合：购买+上缴 → pending=2", 2, purchaseAndContraband.PendingAddictionDelta);
            Check("组合：购买+上缴重复上缴拒绝", false, LunRules.TryAccrueAddiction(purchaseAndContraband, AddictionSource.Contraband));
            Check("组合：重复拒绝后 pending 仍 2", 2, purchaseAndContraband.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(purchaseAndContraband);
            Check("组合：购买+上缴 → 8+2=10", 10, purchaseAndContraband.Addiction);

            var purchaseAndOverreach = GreyPost(8, 0.0);
            purchaseAndOverreach.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(purchaseAndOverreach, AddictionSource.Purchase);
            Check("组合：购买+越权 → 第 2 个来源成功", true, LunRules.TryAccrueAddiction(purchaseAndOverreach, AddictionSource.Overreach));
            Check("组合：购买+越权 → pending=2", 2, purchaseAndOverreach.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(purchaseAndOverreach);
            Check("组合：购买+越权 → 8+2=10", 10, purchaseAndOverreach.Addiction);

            var contrabandAndOverreach = GreyPost(8, 0.0);
            contrabandAndOverreach.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(contrabandAndOverreach, AddictionSource.Contraband);
            Check("组合：上缴+越权 → 第 2 个来源成功", true, LunRules.TryAccrueAddiction(contrabandAndOverreach, AddictionSource.Overreach));
            Check("组合：上缴+越权 → pending=2", 2, contrabandAndOverreach.PendingAddictionDelta);
            LunRules.CommitPendingAddiction(contrabandAndOverreach);
            Check("组合：上缴+越权 → 8+2=10", 10, contrabandAndOverreach.Addiction);

            // 三源合计 +3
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

            LunRules.CommitPendingAddiction(grey);
            Check("对话结束结算：8+3=11", 11, grey.Addiction);
            Check("对话结束结算：line 保持 grey", LunLines.Grey, grey.Line);
            Check("对话结束结算：pendingAddictionDelta 清空为 0", 0, grey.PendingAddictionDelta);
            Check("对话结束结算：pendingAddictionReduction 清空为 0", 0, grey.PendingAddictionReduction);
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

            // 无来源 + 无 pending：保持原值
            var none = GreyPost(8, 0.0);
            none.Visit = new VisitSnapshot();
            LunRules.CommitPendingAddiction(none);
            Check("无来源无 pending：灰线 8 保持 8", 8, none.Addiction);
            Check("无来源无 pending：line 保持 grey", LunLines.Grey, none.Line);

            // 非法来源枚举
            Check("非法来源 (AddictionSource)99 → 拒绝", false, LunRules.TryAccrueAddiction(none, (AddictionSource)99));
            Check("非法来源拒绝后 pending 仍 0", 0, none.PendingAddictionDelta);
        }

        private static void TestAddictionReductionPurityAndDedup()
        {
            Section("6. 成瘾减少：赛纳普斯 −10 / 合规奥克莫吸注射器 −1（纯度 ≥45%）、liquid_nomore 不计、同来访按物品 ID 去重");

            Check("常量：SanapusItemId", SanapusId, LunRules.SanapusItemId);
            Check("常量：SanapusAddictionReduction=10", 10, LunRules.SanapusAddictionReduction);
            Check("常量：OkomoxiInjectorItemId", PinkId, LunRules.OkomoxiInjectorItemId);
            Check("常量：OkomoxiAddictionReduction=1", 1, LunRules.OkomoxiAddictionReduction);
            Check("常量：OkomoxiMinPurityPercent=45", 45.0, LunRules.OkomoxiMinPurityPercent);

            // ── 查表：赛纳普斯忽略纯度 ──
            Check("查表：赛纳普斯 purity=0 → 10", 10, LunRules.GetAddictionReductionAmount(SanapusId, 0.0));
            Check("查表：赛纳普斯 purity=100 → 10", 10, LunRules.GetAddictionReductionAmount(SanapusId, 100.0));
            Check("查表：赛纳普斯 purity=NaN → 10（忽略纯度）", 10, LunRules.GetAddictionReductionAmount(SanapusId, double.NaN));

            // ── 查表：奥克莫吸注射器纯度边界 ──
            Check("查表：注射器 purity=0 → 0", 0, LunRules.GetAddictionReductionAmount(PinkId, 0.0));
            Check("查表：注射器 purity=-1 → 0", 0, LunRules.GetAddictionReductionAmount(PinkId, -1.0));
            Check("查表：注射器 purity=44.9 → 0", 0, LunRules.GetAddictionReductionAmount(PinkId, 44.9));
            Check("查表：注射器 purity=44.999 → 0", 0, LunRules.GetAddictionReductionAmount(PinkId, 44.999));
            Check("查表：注射器 purity=NaN → 0", 0, LunRules.GetAddictionReductionAmount(PinkId, double.NaN));
            Check("查表：注射器 purity=45.0 → 1（含等号，掺兑级下限）", 1, LunRules.GetAddictionReductionAmount(PinkId, 45.0));
            Check("查表：注射器 purity=59.999 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 59.999));
            Check("查表：注射器 purity=60 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 60.0));
            Check("查表：注射器 purity=80 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 80.0));
            Check("查表：注射器 purity=90 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 90.0));
            Check("查表：注射器 purity=99 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 99.0));
            Check("查表：注射器 purity=100 → 1", 1, LunRules.GetAddictionReductionAmount(PinkId, 100.0));

            // ── 查表：liquid_nomore 与未知/空 ID 永久 0 ──
            Check("查表：liquid_nomore purity=0 → 0", 0, LunRules.GetAddictionReductionAmount(LiquidNomoreId, 0.0));
            Check("查表：liquid_nomore purity=45 → 0", 0, LunRules.GetAddictionReductionAmount(LiquidNomoreId, 45.0));
            Check("查表：liquid_nomore purity=100 → 0", 0, LunRules.GetAddictionReductionAmount(LiquidNomoreId, 100.0));
            Check("查表：未知物品 item_other purity=100 → 0", 0, LunRules.GetAddictionReductionAmount("item_other", 100.0));
            Check("查表：itemId=null → 0", 0, LunRules.GetAddictionReductionAmount(null, 100.0));
            Check("查表：itemId=空 → 0", 0, LunRules.GetAddictionReductionAmount("", 100.0));
            Check("查表：itemId=空白 → 0", 0, LunRules.GetAddictionReductionAmount("   ", 100.0));

            // ── 入口限制：白线 / 无 visit / 空 ID ──
            var white = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Visit = new VisitSnapshot() };
            Check("白线：赛纳普斯减少不记", false, LunRules.TryAddAddictionReduction(white, SanapusId, 0.0));
            Check("白线：pendingAddictionReduction 保持 0", 0, white.PendingAddictionReduction);
            Check("白线：未写入 reductionItemIds", 0, white.Visit.ReductionItemIds.Count);

            var noVisit = GreyPost(8, 0.0);
            Check("灰线无 visit：赛纳普斯减少不记", false, LunRules.TryAddAddictionReduction(noVisit, SanapusId, 0.0));
            Check("灰线无 visit：pendingAddictionReduction 保持 0", 0, noVisit.PendingAddictionReduction);

            var emptyId = GreyPost(8, 0.0);
            emptyId.Visit = new VisitSnapshot();
            Check("itemId=null → 拒绝", false, LunRules.TryAddAddictionReduction(emptyId, null, 45.0));
            Check("itemId=空 → 拒绝", false, LunRules.TryAddAddictionReduction(emptyId, "", 45.0));
            Check("itemId=空白 → 拒绝", false, LunRules.TryAddAddictionReduction(emptyId, "   ", 45.0));
            Check("空 ID 拒绝后 pendingReduction=0、列表空", "0/0", emptyId.PendingAddictionReduction + "/" + emptyId.Visit.ReductionItemIds.Count);

            // ── liquid_nomore：即使传 ≥45 也不计、不占名额 ──
            var liquid = GreyPost(8, 0.0);
            liquid.Visit = new VisitSnapshot();
            Check("liquid_nomore purity=100 → 拒绝", false, LunRules.TryAddAddictionReduction(liquid, LiquidNomoreId, 100.0));
            Check("liquid_nomore 拒绝后 pendingReduction=0", 0, liquid.PendingAddictionReduction);
            Check("liquid_nomore 不写入 reductionItemIds", 0, liquid.Visit.ReductionItemIds.Count);

            // ── 纯度门槛：低纯度不记也不占名额；达标后同 ID 只计一次 ──
            var purityGate = GreyPost(8, 0.0);
            purityGate.Visit = new VisitSnapshot();
            Check("注射器 purity=44.9 → 拒绝", false, LunRules.TryAddAddictionReduction(purityGate, PinkId, 44.9));
            Check("低纯度拒绝后 pendingReduction=0", 0, purityGate.PendingAddictionReduction);
            Check("低纯度不合格不占用去重名额（列表仍空）", 0, purityGate.Visit.ReductionItemIds.Count);
            Check("注射器 purity=45.0 → 记 −1（成功）", true, LunRules.TryAddAddictionReduction(purityGate, PinkId, 45.0));
            Check("合规注射器后 pendingReduction=1", 1, purityGate.PendingAddictionReduction);
            Check("reductionItemIds=[item_pink_alt_injector]", PinkId, JoinIds(purityGate));
            Check("同 ID 再次成交 purity=60 → 拒绝（同来访同 ID 只计一次）", false, LunRules.TryAddAddictionReduction(purityGate, PinkId, 60.0));
            Check("同 ID 重复后 pendingReduction 仍 1", 1, purityGate.PendingAddictionReduction);
            Check("同 ID 重复后列表仍 1 项", 1, purityGate.Visit.ReductionItemIds.Count);

            // ── 同次来访多支合规注射器：只计一次 ──
            var manyPink = GreyPost(8, 0.0);
            manyPink.Visit = new VisitSnapshot();
            int pinkSuccess = 0;
            foreach (double purity in new[] { 45.0, 60.0, 99.0 })
            {
                if (LunRules.TryAddAddictionReduction(manyPink, PinkId, purity))
                {
                    pinkSuccess++;
                }
            }

            Check("多支合规注射器（45/60/99）仅 1 次成功", 1, pinkSuccess);
            Check("多支合规注射器：pendingReduction=1（不是 3）", 1, manyPink.PendingAddictionReduction);
            Check("多支合规注射器：reductionItemIds 仅 1 项", 1, manyPink.Visit.ReductionItemIds.Count);

            // ── 同 ID 赛纳普斯多次成交只计一次 ──
            var sanapusTwice = GreyPost(8, 0.0);
            sanapusTwice.Visit = new VisitSnapshot();
            Check("赛纳普斯第 1 次成交 purity=0 → 记 −10", true, LunRules.TryAddAddictionReduction(sanapusTwice, SanapusId, 0.0));
            Check("赛纳普斯第 2 次成交 → 拒绝（同 ID 去重）", false, LunRules.TryAddAddictionReduction(sanapusTwice, SanapusId, 0.0));
            Check("赛纳普斯重复后 pendingReduction=10", 10, sanapusTwice.PendingAddictionReduction);
            Check("赛纳普斯重复后 pendingDelta=0（不混入正向字段）", 0, sanapusTwice.PendingAddictionDelta);
            Check("赛纳普斯重复后列表仅 1 项", 1, sanapusTwice.Visit.ReductionItemIds.Count);

            // ── 不同 ID 分别计：赛纳普斯 + 合规注射器 = −11 ──
            var both = GreyPost(12, 0.0);
            both.Visit = new VisitSnapshot();
            Check("不同 ID：赛纳普斯成交成功", true, LunRules.TryAddAddictionReduction(both, SanapusId, 0.0));
            Check("不同 ID：合规注射器成交成功", true, LunRules.TryAddAddictionReduction(both, PinkId, 45.0));
            Check("不同 ID：pendingReduction=11", 11, both.PendingAddictionReduction);
            Check("不同 ID：reductionItemIds 两项", SanapusId + "," + PinkId, JoinIds(both));
            Check("不同 ID：pendingDelta 仍 0", 0, both.PendingAddictionDelta);

            // ── 已有正向增加时仍允许记录减少（成交顺序无关；结算时由优先规则裁决） ──
            var increaseThenReduce = GreyPost(8, 0.0);
            increaseThenReduce.Visit = new VisitSnapshot();
            Check("先记增加：购买来源成功", true, LunRules.TryAccrueAddiction(increaseThenReduce, AddictionSource.Purchase));
            Check("已有增加时仍允许记录赛纳普斯减少", true, LunRules.TryAddAddictionReduction(increaseThenReduce, SanapusId, 0.0));
            Check("已有增加时仍允许记录合规注射器减少", true, LunRules.TryAddAddictionReduction(increaseThenReduce, PinkId, 45.0));
            Check("记录后：pendingDelta=1、pendingReduction=11", "1/11",
                increaseThenReduce.PendingAddictionDelta + "/" + increaseThenReduce.PendingAddictionReduction);

            // ── 来访结束重置：同 ID 下一次来访可重新记录 ──
            var reuse = GreyPost(12, 0.0);
            reuse.Visit = new VisitSnapshot();
            Check("来访1：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(reuse, SanapusId, 0.0));
            Check("来访1：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(reuse, PinkId, 45.0));
            LunRules.CommitPendingAddiction(reuse);
            Check("来访1：12−11=1、仍灰线", "1/" + LunLines.Grey, reuse.Addiction + "/" + reuse.Line);
            Check("来访1：结算后 pendingReduction 清空为 0", 0, reuse.PendingAddictionReduction);
            Check("来访1：Visit 及其去重列表保留（由调用方来访结束时清空）", 2, reuse.Visit.ReductionItemIds.Count);
            reuse.Visit = new VisitSnapshot();
            Check("来访2：新 Visit 的 reductionItemIds 为空", 0, reuse.Visit.ReductionItemIds.Count);
            Check("来访2：同一赛纳普斯 ID 可重新记录", true, LunRules.TryAddAddictionReduction(reuse, SanapusId, 0.0));
            Check("来访2：同一合规注射器 ID 可重新记录", true, LunRules.TryAddAddictionReduction(reuse, PinkId, 45.0));
            Check("来访2：重新累计 pendingReduction=11", 11, reuse.PendingAddictionReduction);
            LunRules.CommitPendingAddiction(reuse);
            Check("来访2：1−11 → 0 回白并置感谢", "0/" + LunLines.White + "/True",
                reuse.Addiction + "/" + reuse.Line + "/" + reuse.ThanksPending);
        }

        private static void TestAddictionSettlementPriority()
        {
            Section("7. 对话结束结算：增加优先适用于全部三源（购买/上缴/越权任一有效增加则本次所有减少不生效、不抵消、不结转）");

            // ── 无增加：减少正常结算 ──
            var noIncrease = GreyPost(12, 0.0);
            noIncrease.Visit = new VisitSnapshot();
            Check("无增加：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(noIncrease, SanapusId, 0.0));
            Check("无增加：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(noIncrease, PinkId, 45.0));
            Check("无增加：结算前 pendingDelta=0、pendingReduction=11", "0/11",
                noIncrease.PendingAddictionDelta + "/" + noIncrease.PendingAddictionReduction);
            LunRules.CommitPendingAddiction(noIncrease);
            Check("无增加：成瘾 12−11 → 1（不是 0）", 1, noIncrease.Addiction);
            Check("无增加：仍灰线", LunLines.Grey, noIncrease.Line);
            Check("无增加：thanksPending 仍 false", false, noIncrease.ThanksPending);
            Check("无增加：两个 pending 均清空", "0/0", noIncrease.PendingAddictionDelta + "/" + noIncrease.PendingAddictionReduction);
            Check("无增加：Visit 不由 Commit 清空（留给调用方）", true, noIncrease.Visit != null);

            var toZeroByPink = GreyPost(1, 0.0);
            toZeroByPink.Visit = new VisitSnapshot();
            Check("成瘾 1：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(toZeroByPink, PinkId, 45.0));
            LunRules.CommitPendingAddiction(toZeroByPink);
            Check("成瘾 1：−1 → 0 回白", "0/" + LunLines.White, toZeroByPink.Addiction + "/" + toZeroByPink.Line);
            Check("成瘾 1：thanksPending=true", true, toZeroByPink.ThanksPending);

            var lowPurityNoEffect = GreyPost(1, 0.0);
            lowPurityNoEffect.Visit = new VisitSnapshot();
            Check("成瘾 1：低纯度注射器 44.9 记录失败", false, LunRules.TryAddAddictionReduction(lowPurityNoEffect, PinkId, 44.9));
            LunRules.CommitPendingAddiction(lowPurityNoEffect);
            Check("成瘾 1：低纯度注射器结算后仍 1、不回白", "1/" + LunLines.Grey, lowPurityNoEffect.Addiction + "/" + lowPurityNoEffect.Line);
            Check("成瘾 1：低纯度注射器未置 thanksPending", false, lowPurityNoEffect.ThanksPending);

            var bigReduce = GreyPost(2, 0.0);
            bigReduce.Visit = new VisitSnapshot();
            Check("成瘾 2：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(bigReduce, SanapusId, 0.0));
            LunRules.CommitPendingAddiction(bigReduce);
            Check("成瘾 2−10 → 0（不低于 0）", 0, bigReduce.Addiction);
            Check("成瘾 2−10 → white", LunLines.White, bigReduce.Line);
            Check("成瘾 2−10 → thanksPending=true", true, bigReduce.ThanksPending);

            var overKill = GreyPost(3, 0.0);
            overKill.Visit = new VisitSnapshot();
            LunRules.TryAddAddictionReduction(overKill, SanapusId, 0.0);
            LunRules.TryAddAddictionReduction(overKill, PinkId, 45.0);
            LunRules.CommitPendingAddiction(overKill);
            Check("成瘾 3−11 → 0（夹取下限）", 0, overKill.Addiction);
            Check("成瘾 3−11 → white", LunLines.White, overKill.Line);

            // ── 三源分别触发增加优先 ──
            var purchaseWins = GreyPost(8, 0.0);
            purchaseWins.Visit = new VisitSnapshot();
            Check("购买增加优先：购买来源成功", true, LunRules.TryAccrueAddiction(purchaseWins, AddictionSource.Purchase));
            Check("购买增加优先：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(purchaseWins, SanapusId, 0.0));
            Check("购买增加优先：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(purchaseWins, PinkId, 45.0));
            LunRules.CommitPendingAddiction(purchaseWins);
            Check("购买增加优先：只结算增加 8+1=9（减少 −11 不生效）", 9, purchaseWins.Addiction);
            Check("购买增加优先：仍灰线、thanksPending=false", LunLines.Grey + "/False", purchaseWins.Line + "/" + purchaseWins.ThanksPending);
            Check("购买增加优先：pendingReduction 清空为 0（不结转）", 0, purchaseWins.PendingAddictionReduction);

            // 先记减少后记增加（顺序无关）
            var reduceThenPurchase = GreyPost(8, 0.0);
            reduceThenPurchase.Visit = new VisitSnapshot();
            Check("先减后增：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(reduceThenPurchase, SanapusId, 0.0));
            Check("先减后增：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(reduceThenPurchase, PinkId, 45.0));
            Check("先减后增：购买来源记录成功", true, LunRules.TryAccrueAddiction(reduceThenPurchase, AddictionSource.Purchase));
            LunRules.CommitPendingAddiction(reduceThenPurchase);
            Check("先减后增：增加优先 → 8+1=9（减少不抵消）", 9, reduceThenPurchase.Addiction);

            var contrabandWins = GreyPost(8, 0.0);
            contrabandWins.Visit = new VisitSnapshot();
            Check("上缴增加优先：上缴来源成功", true, LunRules.TryAccrueAddiction(contrabandWins, AddictionSource.Contraband));
            Check("上缴增加优先：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(contrabandWins, SanapusId, 0.0));
            LunRules.CommitPendingAddiction(contrabandWins);
            Check("上缴增加优先：只结算增加 8+1=9（减少 −10 不生效）", 9, contrabandWins.Addiction);
            Check("上缴增加优先：仍灰线、pendingReduction=0", LunLines.Grey + "/0", contrabandWins.Line + "/" + contrabandWins.PendingAddictionReduction);

            var overreachWins = GreyPost(8, 0.0);
            overreachWins.Visit = new VisitSnapshot();
            Check("越权增加优先：越权来源成功", true, LunRules.TryAccrueAddiction(overreachWins, AddictionSource.Overreach));
            Check("越权增加优先：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(overreachWins, SanapusId, 0.0));
            Check("越权增加优先：合规注射器记录成功", true, LunRules.TryAddAddictionReduction(overreachWins, PinkId, 45.0));
            LunRules.CommitPendingAddiction(overreachWins);
            Check("越权增加优先：只结算增加 8+1=9（减少 −11 不生效）", 9, overreachWins.Addiction);
            Check("越权增加优先：仍灰线、thanksPending=false、pendingReduction=0",
                LunLines.Grey + "/False/0",
                overreachWins.Line + "/" + overreachWins.ThanksPending + "/" + overreachWins.PendingAddictionReduction);

            // ── 两两组合 + 减少：只结算 +2 ──
            var purchasePlusContrabandWins = GreyPost(8, 0.0);
            purchasePlusContrabandWins.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(purchasePlusContrabandWins, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(purchasePlusContrabandWins, AddictionSource.Contraband);
            LunRules.TryAddAddictionReduction(purchasePlusContrabandWins, SanapusId, 0.0);
            LunRules.CommitPendingAddiction(purchasePlusContrabandWins);
            Check("购买+上缴 + 赛纳普斯：只结算 +2 → 10（减少不生效）", 10, purchasePlusContrabandWins.Addiction);

            var purchasePlusOverreachWins = GreyPost(8, 0.0);
            purchasePlusOverreachWins.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(purchasePlusOverreachWins, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(purchasePlusOverreachWins, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(purchasePlusOverreachWins, PinkId, 45.0);
            LunRules.CommitPendingAddiction(purchasePlusOverreachWins);
            Check("购买+越权 + 合规注射器：只结算 +2 → 10（减少不生效）", 10, purchasePlusOverreachWins.Addiction);

            var contrabandPlusOverreachWins = GreyPost(8, 0.0);
            contrabandPlusOverreachWins.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(contrabandPlusOverreachWins, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(contrabandPlusOverreachWins, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(contrabandPlusOverreachWins, SanapusId, 0.0);
            LunRules.CommitPendingAddiction(contrabandPlusOverreachWins);
            Check("上缴+越权 + 赛纳普斯：只结算 +2 → 10（减少不生效）", 10, contrabandPlusOverreachWins.Addiction);

            // ── 三源全触发 + 全部减少：只结算 +3，封顶 12 ──
            var allThreeWins = GreyPost(8, 0.0);
            allThreeWins.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(allThreeWins, SanapusId, 0.0);
            LunRules.TryAddAddictionReduction(allThreeWins, PinkId, 45.0);
            LunRules.CommitPendingAddiction(allThreeWins);
            Check("三源全触发 + 全部减少：只结算 +3 → 11（减少不生效）", 11, allThreeWins.Addiction);
            Check("三源全触发：pendingReduction 清空为 0", 0, allThreeWins.PendingAddictionReduction);

            var allThreeCap = GreyPost(11, 0.0);
            allThreeCap.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(allThreeCap, SanapusId, 0.0);
            LunRules.TryAddAddictionReduction(allThreeCap, PinkId, 45.0);
            LunRules.CommitPendingAddiction(allThreeCap);
            Check("三源全触发 + 减少：11+3 夹到 12（不是被治疗药拉低）", 12, allThreeCap.Addiction);
            Check("三源封顶后：仍灰线", LunLines.Grey, allThreeCap.Line);

            var overreachCap = GreyPost(12, 0.0);
            overreachCap.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(overreachCap, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(overreachCap, SanapusId, 0.0);
            LunRules.CommitPendingAddiction(overreachCap);
            Check("成瘾 12 + 越权 +1 且有赛纳普斯：增加优先 → 12 封顶（不降为 2）", 12, overreachCap.Addiction);
            Check("成瘾 12 越权优先：仍灰线", LunLines.Grey, overreachCap.Line);

            // ── 越级 0：不记越权来源，不触发优先，减少正常结算 ──
            var noOverreach = GreyPost(8, 0.0);
            noOverreach.Visit = new VisitSnapshot();
            Check("越级 0：GetOverreachLevel(4,4)=0", 0, LunRules.GetOverreachLevel(4, 4));
            Check("越级 0：不产生越权成瘾增加（OverturnAddiction=false）", false, noOverreach.Visit.OverturnAddiction);
            Check("越级 0：赛纳普斯记录成功", true, LunRules.TryAddAddictionReduction(noOverreach, SanapusId, 0.0));
            LunRules.CommitPendingAddiction(noOverreach);
            Check("越级 0 且无其他增加：减少正常结算 8−10 → 0 回白", "0/" + LunLines.White,
                noOverreach.Addiction + "/" + noOverreach.Line);
            Check("越级 0 结算：thanksPending=true", true, noOverreach.ThanksPending);

            // ── hasIncrease 判定的两个分支：pendingDelta>0（无标志）与标志为真（pendingDelta=0） ──
            var gainOnly = GreyPost(8, 0.0);
            gainOnly.Visit = new VisitSnapshot();
            gainOnly.PendingAddictionDelta = 1;
            gainOnly.PendingAddictionReduction = 10;
            LunRules.CommitPendingAddiction(gainOnly);
            Check("仅 pendingDelta=1（标志全 false）+ 减少 10：优先 → 9", 9, gainOnly.Addiction);
            Check("仅 pendingDelta 分支：pendingReduction 清空", 0, gainOnly.PendingAddictionReduction);

            var flagOnly = GreyPost(8, 0.0);
            flagOnly.Visit = new VisitSnapshot { OverturnAddiction = true };
            flagOnly.PendingAddictionReduction = 10;
            LunRules.CommitPendingAddiction(flagOnly);
            Check("仅标志为真（pendingDelta=0）+ 减少 10：仍触发优先 → 保持 8", 8, flagOnly.Addiction);
            Check("仅标志分支：pendingReduction 清空", 0, flagOnly.PendingAddictionReduction);

            // ── 不结转：本次被忽略的减少不会在下一次来访/下一次结算生效 ──
            var noCarry = GreyPost(8, 0.0);
            noCarry.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(noCarry, AddictionSource.Purchase);
            LunRules.TryAddAddictionReduction(noCarry, SanapusId, 0.0);
            LunRules.CommitPendingAddiction(noCarry);
            Check("不结转：来访1 购买优先 → 8+1=9", 9, noCarry.Addiction);
            Check("不结转：结算后 pendingReduction=0", 0, noCarry.PendingAddictionReduction);
            noCarry.Visit = new VisitSnapshot(); // 来访结束，清空 visit
            LunRules.CommitPendingAddiction(noCarry); // 来访2 无任何增加/减少
            Check("不结转：来访2 无任何记录时再次结算仍 9（不会回放上次的 −10）", 9, noCarry.Addiction);
            Check("不结转：来访2 仍灰线", LunLines.Grey, noCarry.Line);
            Check("下一次来访重新计算：来访2 赛纳普斯可重新记录", true, LunRules.TryAddAddictionReduction(noCarry, SanapusId, 0.0));
            Check("下一次来访重新计算：新记录 pendingReduction=10", 10, noCarry.PendingAddictionReduction);
            LunRules.CommitPendingAddiction(noCarry);
            Check("下一次来访无增加：9−10 → 0 回白并置感谢", "0/" + LunLines.White + "/True",
                noCarry.Addiction + "/" + noCarry.Line + "/" + noCarry.ThanksPending);

            // ── 白线 / 未定线结算清理 ──
            var whiteSettle = new LunState
            {
                Phase = LunPhases.Post,
                Line = LunLines.White,
                Addiction = 7,
                PendingAddictionDelta = 5,
                PendingAddictionReduction = 10,
                ThanksPending = false,
                Visit = new VisitSnapshot { PurchaseAddiction = true }
            };
            LunRules.CommitPendingAddiction(whiteSettle);
            Check("白线结算：addiction 恒 0", 0, whiteSettle.Addiction);
            Check("白线结算：pendingDelta=0、pendingReduction=0", "0/0",
                whiteSettle.PendingAddictionDelta + "/" + whiteSettle.PendingAddictionReduction);
            Check("白线结算：line 保持 white", LunLines.White, whiteSettle.Line);
            Check("白线结算：thanksPending 不被改写", false, whiteSettle.ThanksPending);

            var preSettle = new LunState
            {
                Phase = LunPhases.Pre,
                Line = LunLines.Unset,
                Addiction = 5,
                PendingAddictionDelta = 2,
                PendingAddictionReduction = 7
            };
            LunRules.CommitPendingAddiction(preSettle);
            Check("未定线保护：pendingDelta=0、pendingReduction=0", "0/0",
                preSettle.PendingAddictionDelta + "/" + preSettle.PendingAddictionReduction);
            Check("未定线保护：addiction 保持 5", 5, preSettle.Addiction);
            Check("未定线保护：line 保持空", LunLines.Unset, preSettle.Line);
        }

        private static void TestRankAndOpportunities()
        {
            Section("8. 警衔 rank = min(5, 机会 1..6 中 done 数量) 与晋升机会");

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

            var seven = new LunState { Opps = new Opportunity[7] };
            for (int i = 0; i < 7; i++)
            {
                seven.Opps[i] = new Opportunity();
            }

            seven.Opps[0].State = OpportunityStates.Done;
            seven.Opps[1].State = OpportunityStates.Done;
            seven.Opps[6].State = OpportunityStates.Done;
            Check("数组含第 7 项且 done：只统计 1..6 → rank=2", 2, LunRules.CalculateRank(seven));

            var a = new LunState();
            Check("完成 locked 的①：拒绝", false, LunRules.CompleteOpportunity(a, 1, 20));
            Check("拒绝后：① 仍 locked/0", OpportunityStates.Locked + "/0", a.Opps[0].State + "/" + a.Opps[0].Day);
            Check("拒绝后：favor 仍 0", 0, a.Favor);
            Check("拒绝后：rank 仍 0", 0, a.Rank);

            a.Opps[1].State = OpportunityStates.Open;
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
            Section("9. 服务扣费表与越权（50 × 越级等级）");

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
            Section("10. 数据模型默认值（§5.1，含 2026-12-24 新增字段）");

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
                "lastExposureTickDay=" + d.LastExposureTickDay,
                "rank=" + d.Rank,
                "pendingReport=" + (d.PendingReport == null ? "null" : "object"),
                "lastVisitDay=" + d.LastVisitDay,
                "visit=" + (d.Visit == null ? "null" : "object"),
                "pendingAddictionDelta=" + d.PendingAddictionDelta,
                "pendingAddictionReduction=" + d.PendingAddictionReduction,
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
            Check("新状态默认值（24 项标量/对象字段）",
                "schema=1|phase=pre|line=|favor=0|addiction=0|exposure=0.0|frozenUntilDay=0|lastExposureTickDay=0|rank=0|pendingReport=null|lastVisitDay=0|visit=null|pendingAddictionDelta=0|pendingAddictionReduction=0|thanksPending=False|inspectionReplaceArmed=False|evidenceRemoveDay=0|contrabandTotal=0|inspection=null|routineReview=null|reviewFlags=null|patrolOpp7=disabled|deathPending=False|lunDead=False",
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
                "reductionItemIds=" + (visit.ReductionItemIds == null ? "null" : (visit.ReductionItemIds.Count == 0 ? "empty" : "count=" + visit.ReductionItemIds.Count)),
                "weeklyFavorGained=" + visit.WeeklyFavorGained
            });
            Check("VisitSnapshot 默认值（reductionItemIds 为空列表）",
                "day=0|kind=|phase=|rankAtArrival=0|tierAtArrival=0|favorAtArrival=0|serviceUsed=False|contrabandUsed=False|purchaseAddiction=False|contrabandAddiction=False|overturnAddiction=False|reductionItemIds=empty|weeklyFavorGained=0",
                visitSummary);

            Check("VisitSnapshot.ReductionItemIds 非 null 且为空", "empty",
                visit.ReductionItemIds == null ? "null" : (visit.ReductionItemIds.Count == 0 ? "empty" : "count=" + visit.ReductionItemIds.Count));

            var visitA = new VisitSnapshot();
            var visitB = new VisitSnapshot();
            visitA.ReductionItemIds.Add(SanapusId);
            Check("不同 VisitSnapshot 不共享 reductionItemIds 列表（B 仍空）", 0, visitB.ReductionItemIds.Count);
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

        private static string JoinIds(LunState state)
        {
            if (state == null || state.Visit == null || state.Visit.ReductionItemIds == null)
            {
                return "<null>";
            }

            return string.Join(",", state.Visit.ReductionItemIds);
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
