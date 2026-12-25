using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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

            Console.WriteLine("Plot Expansion · M1-A rev2 + M1-B-1/2/3 离线单元测试（规则 + JSON 编解码 + 会话守卫 + 状态服务）");
            Console.WriteLine("被测源码：src/PlotExpansion/Core/LunState.cs、Core/LunRules.cs、Core/LunStateCodec.cs、Core/SaveSessionGuard.cs、LunStateService.cs");
            Console.WriteLine("测试工程：tests/PlotExpansion.Tests（net10.0，不依赖游戏运行，不读写存档；仅引游戏自带 Newtonsoft.Json.dll 到测试 bin）");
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
            TestCodecRoundTripAndAttributes();
            TestCodecDefaultsAndMissing();
            TestCodecStrictJsonText();
            TestCodecFieldValidation();
            TestCodecCollectionAndDuplicateIds();
            TestCodecMiscBoundaries();
            TestCodecSerializeValidation();
            TestCodecPendingAddictionDeltaThreeSources();
            TestSessionGuardBeginAndValidate();
            TestSessionGuardInvalidateAndNullStore();
            TestSessionGuardTokenElementFailures();
            TestSessionGuardEmptyRunIdAndStoreTransitions();
            TestSessionGuardDelayedCallbacksAndRepeatedEvents();
            TestServiceLoadAndBadLockProtection();
            TestServiceSaveAndTransactionalMutate();
            TestServiceSessionIsolationAndShutdown();
            TestServiceModIsolationSimulation();
            TestServiceStateEncapsulation();
            TestServiceMutateReferenceLeak();
            TestServiceMutateReentrancyAndLifecycleGuards();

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

        // ───────────────────────── M1-B-1：LunStateCodec（A 组） ─────────────────────────

        private const string AllTopLevelKeys =
            "schema,phase,line,favor,addiction,exposure,frozenUntilDay,lastExposureTickDay,rank,opps,pendingReport," +
            "lastVisitDay,visit,pendingAddictionDelta,pendingAddictionReduction,thanksPending,lowPotencyFeedbackPending," +
            "inspectionReplaceArmed,evidenceRemoveDay,stashDeliveries,contrabandTotal,inspection,routineReview," +
            "reviewFlags,patrolOpp7,deathPending,lunDead";

        private static void TestCodecRoundTripAndAttributes()
        {
            Section("A-01/A-02/A-03 默认往返、全字段覆盖与 [JsonProperty] 映射");

            var defaults = new LunState();
            bool ok = LunStateCodec.TrySerialize(defaults, out string defaultJson, out string err);
            Check("A-01 默认状态 TrySerialize", "成功", ok ? "成功" : "失败: " + err);
            if (!ok)
            {
                return;
            }

            JObject root = JObject.Parse(defaultJson);
            var names = new List<string>();
            foreach (JProperty p in root.Properties())
            {
                names.Add(p.Name);
            }

            Check("A-01 顶层字段数量", 27, names.Count);
            Check("A-01 顶层字段名称与顺序（§5.1）", AllTopLevelKeys, string.Join(",", names));

            bool dok = LunStateCodec.TryDeserialize(defaultJson, out LunState parsedDefault, out string derr);
            Check("A-01 默认 JSON TryDeserialize", "成功", dok ? "成功" : "失败: " + derr);
            if (dok)
            {
                string again = LunStateCodec.TrySerialize(parsedDefault, out string againJson, out _) ? againJson : "<失败>";
                Check("A-01 默认状态往返后再次序列化逐字符一致", defaultJson, again);
            }

            var full = CreateFullState();
            bool fok = LunStateCodec.TrySerialize(full, out string fullJson, out string ferr);
            Check("A-02 全字段状态 TrySerialize", "成功", fok ? "成功" : "失败: " + ferr);
            if (!fok)
            {
                return;
            }

            bool rvok = LunStateCodec.TryDeserialize(fullJson, out LunState back, out string rverr);
            Check("A-02 全字段状态 TryDeserialize", "成功", rvok ? "成功" : "失败: " + rverr);
            if (!rvok)
            {
                return;
            }

            Check("A-02 schema", full.Schema, back.Schema);
            Check("A-02 phase", full.Phase, back.Phase);
            Check("A-02 line", full.Line, back.Line);
            Check("A-02 favor", full.Favor, back.Favor);
            Check("A-02 addiction", full.Addiction, back.Addiction);
            Check("A-02 exposure", full.Exposure, back.Exposure);
            Check("A-02 frozenUntilDay", full.FrozenUntilDay, back.FrozenUntilDay);
            Check("A-02 lastExposureTickDay", full.LastExposureTickDay, back.LastExposureTickDay);
            Check("A-02 rank", full.Rank, back.Rank);
            Check("A-02 opps", string.Join(";", RenderOpps(full.Opps)), string.Join(";", RenderOpps(back.Opps)));
            Check("A-02 pendingReport", full.PendingReport.OppId + "/" + full.PendingReport.Weekday,
                back.PendingReport == null ? "<null>" : back.PendingReport.OppId + "/" + back.PendingReport.Weekday);
            Check("A-02 lastVisitDay", full.LastVisitDay, back.LastVisitDay);
            Check("A-02 visit 摘要",
                "20/d20/nearness/2/2/30/True/True/True/False/True/black_injector,pink_alt_injector/15",
                back.Visit == null
                    ? "<null>"
                    : back.Visit.Day + "/" + back.Visit.Kind + "/" + back.Visit.Phase + "/" + back.Visit.RankAtArrival
                      + "/" + back.Visit.TierAtArrival + "/" + back.Visit.FavorAtArrival + "/" + back.Visit.ServiceUsed
                      + "/" + back.Visit.ContrabandUsed + "/" + back.Visit.PurchaseAddiction
                      + "/" + back.Visit.ContrabandAddiction + "/" + back.Visit.OverturnAddiction + "/"
                      + string.Join(",", back.Visit.ReductionItemIds) + "/" + back.Visit.WeeklyFavorGained);
            Check("A-02 pendingAddictionDelta", full.PendingAddictionDelta, back.PendingAddictionDelta);
            Check("A-02 pendingAddictionReduction", full.PendingAddictionReduction, back.PendingAddictionReduction);
            Check("A-02 thanksPending", full.ThanksPending, back.ThanksPending);
            Check("A-02 lowPotencyFeedbackPending", full.LowPotencyFeedbackPending, back.LowPotencyFeedbackPending);
            Check("A-02 inspectionReplaceArmed", full.InspectionReplaceArmed, back.InspectionReplaceArmed);
            Check("A-02 evidenceRemoveDay", full.EvidenceRemoveDay, back.EvidenceRemoveDay);
            Check("A-02 stashDeliveries",
                "L3/27/2/12345;L5/34/1/-7",
                back.StashDeliveries == null
                    ? "<null>"
                    : string.Join(";", FormatDeliveries(back.StashDeliveries)));
            Check("A-02 contrabandTotal", full.ContrabandTotal, back.ContrabandTotal);
            Check("A-02 inspection",
                "10/11/13/auditor/barely/True",
                back.Inspection == null
                    ? "<null>"
                    : back.Inspection.TriggeredDay + "/" + back.Inspection.PaperDay + "/" + back.Inspection.AuditorDay
                      + "/" + back.Inspection.Status + "/" + back.Inspection.Result + "/" + back.Inspection.BountyPaid);
            Check("A-02 routineReview",
                "14/True/neutral/True",
                back.RoutineReview == null
                    ? "<null>"
                    : back.RoutineReview.ScheduledDay + "/" + back.RoutineReview.Done + "/"
                      + back.RoutineReview.Result + "/" + back.RoutineReview.Applied);
            Check("A-02 reviewFlags",
                "True/False/3",
                back.ReviewFlags == null
                    ? "<null>"
                    : back.ReviewFlags.LunReviewGood + "/" + back.ReviewFlags.LunReviewWarn + "/"
                      + back.ReviewFlags.LunReviewedAtRank);
            Check("A-02 patrolOpp7", full.PatrolOpp7, back.PatrolOpp7);
            Check("A-02 deathPending", full.DeathPending, back.DeathPending);
            Check("A-02 lunDead", full.LunDead, back.LunDead);

            string fullAgain = LunStateCodec.TrySerialize(back, out string fullJson2, out _) ? fullJson2 : "<失败>";
            Check("A-02 全字段状态往返后再次序列化逐字符一致", fullJson, fullAgain);

            CheckTypeJsonProperty(typeof(LunState), 27, AllTopLevelKeys);
            CheckTypeJsonProperty(typeof(Opportunity), 2, "state,day");
            CheckTypeJsonProperty(typeof(PendingReport), 2, "oppId,weekday");
            CheckTypeJsonProperty(typeof(VisitSnapshot), 13,
                "day,kind,phase,rankAtArrival,tierAtArrival,favorAtArrival,serviceUsed,contrabandUsed,purchaseAddiction," +
                "contrabandAddiction,overturnAddiction,reductionItemIds,weeklyFavorGained");
            CheckTypeJsonProperty(typeof(StashDelivery), 4, "kind,deliverDay,poolVersion,seed");
            CheckTypeJsonProperty(typeof(InspectionState), 6, "triggeredDay,paperDay,auditorDay,status,result,bountyPaid");
            CheckTypeJsonProperty(typeof(RoutineReviewState), 4, "scheduledDay,done,result,applied");
            CheckTypeJsonProperty(typeof(ReviewFlags), 3, "lunReviewGood,lunReviewWarn,lunReviewedAtRank");
        }

        private static void TestCodecDefaultsAndMissing()
        {
            Section("A-04/A-05/A-08 缺失字段默认值、lowPotencyFeedbackPending 与缺失 schema");

            ExpectJsonOk("A-04 空对象 {} 取全部默认值", "{}");
            ExpectJsonOk("A-08 缺失 schema 默认 1", "{\"favor\":30}");
            if (LunStateCodec.TryDeserialize("{}", out LunState emptyState, out _))
            {
                Check("A-08 {} schema=1", 1, emptyState.Schema);
                Check("A-04 {} 全部默认值（与 new LunState 序列化一致）", SerializeDefaultState(),
                    LunStateCodec.TrySerialize(emptyState, out string a, out _) ? a : "<失败>");
            }

            if (LunStateCodec.TryDeserialize("{\"favor\":30}", out LunState favorOnly, out _))
            {
                Check("A-04 {favor:30} favor=30 且其余默认", "30|0|pre|disabled|False|0",
                    favorOnly.Favor + "|" + favorOnly.Addiction + "|" + favorOnly.Phase + "|" + favorOnly.PatrolOpp7
                    + "|" + favorOnly.LowPotencyFeedbackPending + "|" + favorOnly.StashDeliveries.Count);
            }

            if (LunStateCodec.TryDeserialize("{\"lastExposureTickDay\":7,\"pendingAddictionReduction\":11}", out LunState partial, out _))
            {
                Check("A-04 缺失/存在字段：lastExposureTickDay=7、pendingAddictionReduction=11", "7|11|0|False",
                    partial.LastExposureTickDay + "|" + partial.PendingAddictionReduction + "|" + partial.PendingAddictionDelta
                    + "|" + partial.LowPotencyFeedbackPending);
            }
            else
            {
                Check("A-04 缺失/存在字段：lastExposureTickDay/pendingAddictionReduction 应成功", "成功", "失败");
            }

            if (LunStateCodec.TryDeserialize("{\"visit\":{\"day\":22}}", out LunState v, out _))
            {
                Check("A-04 visit 仅给 day：其余取默认（reductionItemIds=[]）", "22|0||False",
                    v.Visit.Day + "|" + v.Visit.ReductionItemIds.Count + "|" + v.Visit.Kind + v.Visit.Phase + "|" + v.Visit.ServiceUsed);
            }
            else
            {
                Check("A-04 visit 仅给 day 应成功", "成功", "失败");
            }

            if (LunStateCodec.TryDeserialize("{\"opps\":[{},{},{},{},{},{}]}", out LunState oppsOnly, out _))
            {
                Check("A-04 opps 六个空对象取默认 locked/0", "6|locked/0",
                    oppsOnly.Opps.Length + "|" + string.Join(";", RenderOpps(oppsOnly.Opps)).Substring(0, "locked/0".Length));
                Check("A-04 opps 六项全 locked/0", "locked/0;locked/0;locked/0;locked/0;locked/0;locked/0",
                    string.Join(";", RenderOpps(oppsOnly.Opps)));
            }
            else
            {
                Check("A-04 opps 六空对象应成功", "成功", "失败");
            }

            if (LunStateCodec.TryDeserialize("{\"inspection\":{}}", out LunState ins, out _))
            {
                Check("A-04 inspection {} 默认 none/\"\"/False", "none|/False",
                    ins.Inspection.Status + "|" + ins.Inspection.Result + "/" + ins.Inspection.BountyPaid);
            }

            if (LunStateCodec.TryDeserialize("{\"routineReview\":{}}", out LunState rr, out _))
            {
                Check("A-04 routineReview {} 默认 result=\"\"/done=False/applied=False", "|False|False",
                    rr.RoutineReview.Result + "|" + rr.RoutineReview.Done + "|" + rr.RoutineReview.Applied);
            }

            if (LunStateCodec.TryDeserialize("{\"reviewFlags\":{}}", out LunState rf, out _))
            {
                Check("A-04 reviewFlags {} 默认 False/False/0", "False/False/0",
                    rf.ReviewFlags.LunReviewGood + "/" + rf.ReviewFlags.LunReviewWarn + "/" + rf.ReviewFlags.LunReviewedAtRank);
            }

            if (LunStateCodec.TryDeserialize("{\"pendingReport\":{\"oppId\":1}}", out LunState pr, out _))
            {
                Check("A-04 pendingReport 缺 weekday 默认 0", "1/0", pr.PendingReport.OppId + "/" + pr.PendingReport.Weekday);
            }

            // A-05 lowPotencyFeedbackPending
            bool a5ok = LunStateCodec.TryDeserialize("{}", out LunState lowMissing, out _);
            Check("A-05 缺失 lowPotencyFeedbackPending → false", "True|False", a5ok ? "True|" + lowMissing.LowPotencyFeedbackPending : "False|<deserialize failed>");
            if (LunStateCodec.TryDeserialize("{\"lowPotencyFeedbackPending\":true}", out LunState lowTrue, out _))
            {
                Check("A-05 true 反序列化", true, lowTrue.LowPotencyFeedbackPending);
                Check("A-05 true 再序列化保持 true",
                    true,
                    LunStateCodec.TrySerialize(lowTrue, out string json, out _) && json.Contains("\"lowPotencyFeedbackPending\":true"));
            }
            else
            {
                Check("A-05 true 反序列化应成功", "成功", "失败");
            }

            if (LunStateCodec.TryDeserialize("{\"lowPotencyFeedbackPending\":false}", out LunState lowFalse, out _))
            {
                Check("A-05 false 反序列化", false, lowFalse.LowPotencyFeedbackPending);
            }
            else
            {
                Check("A-05 false 反序列化应成功", "成功", "失败");
            }

            ExpectJsonFail("A-05 lowPotencyFeedbackPending=null → 失败", "{\"lowPotencyFeedbackPending\":null}");
            ExpectJsonFail("A-05 lowPotencyFeedbackPending=\"true\" → 失败", "{\"lowPotencyFeedbackPending\":\"true\"}");
            ExpectJsonFail("A-05 lowPotencyFeedbackPending=1 → 失败", "{\"lowPotencyFeedbackPending\":1}");
        }

        private static void TestCodecStrictJsonText()
        {
            Section("A-09/A-09a–A-09e 严格 JSON 文本（重复键/注释/尾随逗号/根后内容/非 JSON 方言）");

            ExpectJsonFail("A-09 空串", "");
            ExpectJsonFail("A-09 纯空白", "   \n\t ");
            ExpectJsonFail("A-09 截断 JSON {\"favor\":", "{\"favor\":");
            ExpectJsonFail("A-09 非法 token @", "{\"favor\":@}");
            ExpectJsonFail("A-09 无引号属性名", "{favor:1}");
            ExpectJsonFail("A-09 单引号字符串", "{'favor':1}");
            ExpectJsonFail("A-09 未闭合字符串", "{\"favor\":\"abc}");

            ExpectJsonFail("A-09a 重复键：顶层", "{\"favor\":1,\"favor\":2}");
            ExpectJsonFail("A-09a 重复键：嵌套 visit", "{\"visit\":{\"day\":1,\"day\":2}}");
            ExpectJsonFail("A-09a 重复键：数组对象内", "{\"opps\":[{\"state\":\"open\",\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");
            ExpectJsonFail("A-09a 重复键：转义等价 fa\\u0076or 与 favor", "{\"favor\":1,\"fa\\u0076or\":2}");
            ExpectJsonOk("A-09a 对照：不同对象层同名键不算重复", "{\"schema\":1,\"opps\":[{\"day\":1,\"state\":\"open\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");
            ExpectJsonFail("A-09a 重复键：非法重复不被后值覆盖（后值非法则仍失败）", "{\"favor\":1,\"favor\":\"x\"}");

            ExpectJsonFail("A-09b 注释：行注释在对象内", "{\"favor\":1 // c\n}");
            ExpectJsonFail("A-09b 注释：行注释在根前", "// c\n{\"favor\":1}");
            ExpectJsonFail("A-09b 注释：块注释在根后", "{\"favor\":1}\n/* end */");
            ExpectJsonFail("A-09b 注释：块注释在对象内成员前", "{/*c*/\"favor\":1}");
            ExpectJsonFail("A-09b 注释：数组内行注释", "{\"visit\":{\"reductionItemIds\":[\"a\", // c\n \"b\"]}}");
            ExpectJsonFail("A-09b 注释：未闭合块注释", "{\"favor\":1}/*");

            ExpectJsonFail("A-09c 尾随逗号：对象", "{\"favor\":1,}");
            ExpectJsonFail("A-09c 尾随逗号：数组根", "[1,]");
            ExpectJsonFail("A-09c 尾随逗号：嵌套对象", "{\"visit\":{\"day\":1,}}");
            ExpectJsonFail("A-09c 尾随逗号：嵌套数组", "{\"visit\":{\"reductionItemIds\":[\"black_injector\",]}}");
            ExpectJsonFail("A-09c 尾随逗号：空对象只有逗号", "{,}");

            ExpectJsonFail("A-09d 根后多余内容：两个根对象", "{\"favor\":1}{\"favor\":2}");
            ExpectJsonFail("A-09d 根后多余内容：垃圾文本", "{\"favor\":1} x");
            ExpectJsonFail("A-09d 根后多余内容：数字", "{\"favor\":1} 0");
            ExpectJsonFail("A-09d 根后多余内容：null", "{\"favor\":1} null");
            ExpectJsonFail("A-09d 根后多余内容：trailing", "{\"favor\":1} trailing");
            ExpectJsonFail("A-09d 根后多余内容：{}[]", "{}[]");
            ExpectJsonFail("A-09d 根后多余内容：根后 JSON 空白之外的换行文本", "{\"favor\":1}\n x");

            ExpectJsonFail("A-09e 非 JSON 方言：NaN", "{\"exposure\":NaN}");
            ExpectJsonFail("A-09e 非 JSON 方言：Infinity", "{\"exposure\":Infinity}");
            ExpectJsonFail("A-09e 非 JSON 方言：-Infinity", "{\"exposure\":-Infinity}");
            ExpectJsonFail("A-09e 非 JSON 方言：前导零", "{\"favor\":01}");
            ExpectJsonFail("A-09e 非 JSON 方言：前导加号", "{\"favor\":+1}");
            ExpectJsonFail("A-09e 非 JSON 方言：.5", "{\"exposure\":.5}");
            ExpectJsonFail("A-09e 非 JSON 方言：1.", "{\"exposure\":1.}");
            ExpectJsonFail("A-09e 非 JSON 方言：双小数点", "{\"exposure\":1.2.3}");
            ExpectJsonFail("A-09e 非 JSON 方言：非 JSON 空白 U+00A0", "{\u00A0\"favor\":1}");
        }

        private static void TestCodecFieldValidation()
        {
            Section("A-06/A-07/A-10–A-16/A-18 未知字段、schema、根类型、null、枚举、范围与跨字段");

            ExpectJsonFail("A-06 未知字段：顶层", "{\"unknown\":1}");
            ExpectJsonFail("A-06 未知字段：visit 内", "{\"visit\":{\"unknown\":1}}");
            ExpectJsonFail("A-06 未知字段：opps[0] 内", "{\"opps\":[{\"x\":1},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");
            ExpectJsonFail("A-06 未知字段：pendingReport 内", "{\"pendingReport\":{\"oppId\":1,\"x\":1}}");
            ExpectJsonFail("A-06 未知字段：inspection 内", "{\"inspection\":{\"x\":1}}");
            ExpectJsonFail("A-06 未知字段：routineReview 内", "{\"routineReview\":{\"x\":1}}");
            ExpectJsonFail("A-06 未知字段：reviewFlags 内", "{\"reviewFlags\":{\"x\":1}}");
            ExpectJsonFail("A-06 未知字段：stashDeliveries[0] 内", "{\"stashDeliveries\":[{\"kind\":\"L3\",\"x\":1}]}");
            Check("A-06 未知字段错误包含路径", true,
                !LunStateCodec.TryDeserialize("{\"visit\":{\"unknown\":1}}", out _, out string uerr) && uerr != null && uerr.Contains("visit"));

            ExpectJsonFail("A-07 未知 schema：0", "{\"schema\":0}");
            ExpectJsonFail("A-07 未知 schema：2", "{\"schema\":2}");
            ExpectJsonFail("A-07 未知 schema：-1", "{\"schema\":-1}");
            ExpectJsonFail("A-07 未知 schema：999", "{\"schema\":999}");
            ExpectJsonFail("A-07 未知 schema：1.5", "{\"schema\":1.5}");
            ExpectJsonFail("A-07 未知 schema：\"1\"", "{\"schema\":\"1\"}");
            ExpectJsonFail("A-07 未知 schema：null", "{\"schema\":null}");
            ExpectJsonFail("A-07 未知 schema：true", "{\"schema\":true}");
            Check("A-07 未知 schema 错误包含 schema", true,
                !LunStateCodec.TryDeserialize("{\"schema\":2}", out _, out string serr) && serr != null && serr.Contains("schema"));

            ExpectJsonFail("A-10 根类型错误：数组", "[]");
            ExpectJsonFail("A-10 根类型错误：字符串", "\"x\"");
            ExpectJsonFail("A-10 根类型错误：数字", "123");
            ExpectJsonFail("A-10 根类型错误：布尔", "true");
            ExpectJsonFail("A-10 根类型错误：null", "null");
            ExpectJsonFail("A-10 根类型错误：[{}]", "[{}]");

            ExpectJsonFail("A-11 显式 null：favor", "{\"favor\":null}");
            ExpectJsonFail("A-11 显式 null：thanksPending", "{\"thanksPending\":null}");
            ExpectJsonFail("A-11 显式 null：schema", "{\"schema\":null}");
            ExpectJsonFail("A-11 显式 null：phase", "{\"phase\":null}");
            ExpectJsonFail("A-11 显式 null：opps", "{\"opps\":null}");
            ExpectJsonFail("A-11 显式 null：stashDeliveries", "{\"stashDeliveries\":null}");
            ExpectJsonFail("A-11 显式 null：visit.reductionItemIds", "{\"visit\":{\"reductionItemIds\":null}}");
            ExpectJsonFail("A-11 显式 null：visit.kind", "{\"visit\":{\"kind\":null}}");
            ExpectJsonFail("A-11 显式 null：inspection.result", "{\"inspection\":{\"result\":null}}");
            ExpectJsonFail("A-11 显式 null：patrolOpp7", "{\"patrolOpp7\":null}");
            ExpectJsonFail("A-11 显式 null：visit.reductionItemIds[0]", "{\"visit\":{\"reductionItemIds\":[null]}}");

            ExpectJsonOk("A-12 可空对象为 null：五个全 null",
                "{\"pendingReport\":null,\"visit\":null,\"inspection\":null,\"routineReview\":null,\"reviewFlags\":null}");
            if (LunStateCodec.TryDeserialize(
                "{\"pendingReport\":null,\"visit\":null,\"inspection\":null,\"routineReview\":null,\"reviewFlags\":null}",
                out LunState nulls, out _))
            {
                Check("A-12 五个可空对象保持 null",
                    "True|True|True|True|True",
                    (nulls.PendingReport == null) + "|" + (nulls.Visit == null) + "|" + (nulls.Inspection == null)
                    + "|" + (nulls.RoutineReview == null) + "|" + (nulls.ReviewFlags == null));
                Check("A-12 null 对象再序列化仍含五个 null", true,
                    LunStateCodec.TrySerialize(nulls, out string nj, out _)
                    && nj.Contains("\"pendingReport\":null") && nj.Contains("\"visit\":null")
                    && nj.Contains("\"inspection\":null") && nj.Contains("\"routineReview\":null")
                    && nj.Contains("\"reviewFlags\":null"));
            }

            ExpectJsonOk("A-13 空集合：stashDeliveries=[]", "{\"stashDeliveries\":[]}");
            ExpectJsonOk("A-13 空集合：visit.reductionItemIds=[]", "{\"visit\":{\"reductionItemIds\":[]}}");
            ExpectJsonFail("A-13 空数组 opps=[] 失败", "{\"opps\":[]}");
            ExpectJsonFail("A-13 stashDeliveries=[{}]（kind 缺失默认空串）失败", "{\"stashDeliveries\":[{}]}");
            ExpectJsonFail("A-13 pendingReport={}（oppId 缺失默认 0）失败", "{\"pendingReport\":{}}");

            // A-14 超范围/类型错误
            ExpectJsonFail("A-14 favor=-1", "{\"favor\":-1}");
            ExpectJsonFail("A-14 favor=101", "{\"favor\":101}");
            ExpectJsonFail("A-14 favor=1.5", "{\"favor\":1.5}");
            ExpectJsonFail("A-14 favor=\"5\"", "{\"favor\":\"5\"}");
            ExpectJsonOk("A-14 favor=0 边界", "{\"favor\":0}");
            ExpectJsonOk("A-14 favor=100 边界", "{\"favor\":100}");
            ExpectJsonFail("A-14 addiction=-1", "{\"addiction\":-1}");
            ExpectJsonFail("A-14 addiction=13", "{\"addiction\":13}");
            ExpectJsonOk("A-14 addiction=12 边界", "{\"addiction\":12}");

            ExpectJsonFail("A-14 exposure=-0.5", "{\"exposure\":-0.5}");
            ExpectJsonFail("A-14 exposure=30.5", "{\"exposure\":30.5}");
            ExpectJsonFail("A-14 exposure=0.3", "{\"exposure\":0.3}");
            ExpectJsonFail("A-14 exposure=30.25", "{\"exposure\":30.25}");
            ExpectJsonOk("A-14 exposure=0 边界", "{\"exposure\":0}");
            ExpectJsonOk("A-14 exposure=0.5 边界", "{\"exposure\":0.5}");
            ExpectJsonOk("A-14 exposure=17.5 步长内", "{\"exposure\":17.5}");
            ExpectJsonOk("A-14 exposure=30 边界", "{\"exposure\":30}");

            ExpectJsonFail("A-14 rank=-1", "{\"rank\":-1}");
            ExpectJsonFail("A-14 rank=6", "{\"rank\":6}");
            ExpectJsonOk("A-14 rank=5 边界", "{\"rank\":5}");
            ExpectJsonFail("A-14 frozenUntilDay=-1", "{\"frozenUntilDay\":-1}");
            ExpectJsonFail("A-14 lastExposureTickDay=-1", "{\"lastExposureTickDay\":-1}");
            ExpectJsonFail("A-14 lastVisitDay=-1", "{\"lastVisitDay\":-1}");
            ExpectJsonFail("A-14 evidenceRemoveDay=-1", "{\"evidenceRemoveDay\":-1}");
            ExpectJsonFail("A-14 pendingAddictionReduction=-1", "{\"pendingAddictionReduction\":-1}");
            ExpectJsonFail("A-14 contrabandTotal=-1", "{\"contrabandTotal\":-1}");
            ExpectJsonOk("A-14 contrabandTotal=999999（无上限）", "{\"contrabandTotal\":999999}");

            ExpectJsonFail("A-14 pendingAddictionDelta=-1", "{\"pendingAddictionDelta\":-1}");
            ExpectJsonFail("A-14 pendingAddictionDelta=4", "{\"pendingAddictionDelta\":4}");
            ExpectJsonFail("A-14 pendingAddictionDelta=99", "{\"pendingAddictionDelta\":99}");
            ExpectJsonFail("A-14 pendingAddictionDelta=1.5", "{\"pendingAddictionDelta\":1.5}");
            ExpectJsonFail("A-14 pendingAddictionDelta=\"3\"", "{\"pendingAddictionDelta\":\"3\"}");
            for (int delta = 0; delta <= 3; delta++)
            {
                string djson = "{\"pendingAddictionDelta\":" + delta + "}";
                bool ok = LunStateCodec.TryDeserialize(djson, out LunState ds, out string derr);
                Check("A-14 pendingAddictionDelta=" + delta + " 成功且保留原值", delta + "|成功",
                    ok ? ds.PendingAddictionDelta + "|成功" : "<失败>|失败: " + derr);
            }

            ExpectJsonFail("A-14 weeklyFavorGained=-1", "{\"visit\":{\"weeklyFavorGained\":-1}}");
            ExpectJsonFail("A-14 weeklyFavorGained=21", "{\"visit\":{\"weeklyFavorGained\":21}}");
            ExpectJsonOk("A-14 weeklyFavorGained=20 边界", "{\"visit\":{\"weeklyFavorGained\":20}}");
            ExpectJsonFail("A-14 lunReviewedAtRank=-1", "{\"reviewFlags\":{\"lunReviewedAtRank\":-1}}");
            ExpectJsonFail("A-14 lunReviewedAtRank=6", "{\"reviewFlags\":{\"lunReviewedAtRank\":6}}");
            ExpectJsonFail("A-14 pendingReport.oppId=0", "{\"pendingReport\":{\"oppId\":0}}");
            ExpectJsonFail("A-14 pendingReport.oppId=7", "{\"pendingReport\":{\"oppId\":7}}");
            ExpectJsonFail("A-14 pendingReport.weekday=1.5（类型错）", "{\"pendingReport\":{\"oppId\":1,\"weekday\":1.5}}");
            ExpectJsonOk("A-14 pendingReport.weekday=7（仅校验整数，不限范围）", "{\"pendingReport\":{\"oppId\":1,\"weekday\":7}}");
            ExpectJsonOk("A-14 pendingReport.weekday=3 有效", "{\"pendingReport\":{\"oppId\":6,\"weekday\":3}}");

            // A-15 非法枚举
            ExpectJsonFail("A-15 phase=POST", "{\"phase\":\"POST\"}");
            ExpectJsonFail("A-15 phase=x", "{\"phase\":\"x\"}");
            ExpectJsonFail("A-15 phase=null", "{\"phase\":null}");
            ExpectJsonFail("A-15 line=black", "{\"line\":\"black\"}");
            ExpectJsonFail("A-15 line=null", "{\"line\":null}");
            ExpectJsonFail("A-15 opps[i].state=unknown", "{\"opps\":[{\"state\":\"unknown\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");
            ExpectJsonFail("A-15 visit.phase=pre", "{\"visit\":{\"phase\":\"pre\"}}");
            ExpectJsonFail("A-15 visit.phase=x", "{\"visit\":{\"phase\":\"x\"}}");
            ExpectJsonFail("A-15 inspection.status=x", "{\"inspection\":{\"status\":\"x\"}}");
            ExpectJsonFail("A-15 inspection.result=x", "{\"inspection\":{\"result\":\"x\"}}");
            ExpectJsonFail("A-15 routineReview.result=x", "{\"routineReview\":{\"result\":\"x\"}}");
            ExpectJsonFail("A-15 stashDeliveries.kind=L4", "{\"stashDeliveries\":[{\"kind\":\"L4\"}]}");
            ExpectJsonFail("A-15 patrolOpp7=enabled", "{\"patrolOpp7\":\"enabled\"}");
            ExpectJsonFail("A-15 opps[i].state 大小写不符 LOCKED", "{\"opps\":[{\"state\":\"LOCKED\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");

            // A-16 合法枚举边界
            ExpectJsonOk("A-16 phase=pre", "{\"phase\":\"pre\"}");
            ExpectJsonOk("A-16 phase=post", "{\"phase\":\"post\"}");
            ExpectJsonOk("A-16 line=\"\"", "{\"line\":\"\"}");
            ExpectJsonOk("A-16 line=white", "{\"line\":\"white\"}");
            ExpectJsonOk("A-16 line=grey", "{\"line\":\"grey\"}");
            ExpectJsonOk("A-16 visit.phase=\"\"", "{\"visit\":{\"phase\":\"\"}}");
            ExpectJsonOk("A-16 visit.phase=buy", "{\"visit\":{\"phase\":\"buy\"}}");
            ExpectJsonOk("A-16 visit.phase=nearness", "{\"visit\":{\"phase\":\"nearness\"}}");
            ExpectJsonOk("A-16 visit.kind 为任意字符串 d44", "{\"visit\":{\"kind\":\"d44\"}}");
            ExpectJsonOk("A-16 inspection.result=\"\"", "{\"inspection\":{\"result\":\"\"}}");
            ExpectJsonOk("A-16 inspection.result=pretty", "{\"inspection\":{\"result\":\"pretty\"}}");
            ExpectJsonOk("A-16 inspection.result=betray", "{\"inspection\":{\"result\":\"betray\"}}");
            ExpectJsonOk("A-16 inspection.status=done", "{\"inspection\":{\"status\":\"done\"}}");
            ExpectJsonOk("A-16 routineReview.result=\"\"", "{\"routineReview\":{\"result\":\"\"}}");
            ExpectJsonOk("A-16 routineReview.result=warn", "{\"routineReview\":{\"result\":\"warn\"}}");
            ExpectJsonOk("A-16 stash kind=L3", "{\"stashDeliveries\":[{\"kind\":\"L3\"}]}");
            ExpectJsonOk("A-16 stash kind=L5", "{\"stashDeliveries\":[{\"kind\":\"L5\"}]}");
            ExpectJsonOk("A-16 patrolOpp7=disabled", "{\"patrolOpp7\":\"disabled\"}");

            // A-18 跨字段状态：当前 M1-B 不校验
            ExpectJsonOk("A-18 跨字段：rank=5 但 opps 全 locked（不校验）",
                "{\"rank\":5,\"opps\":[{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"},{\"state\":\"locked\"}]}");
            ExpectJsonOk("A-18 跨字段：line=white 且 addiction=5（不校验）", "{\"line\":\"white\",\"addiction\":5}");
            ExpectJsonOk("A-18 跨字段：addiction=0 但 visit.tierAtArrival=3（不校验）", "{\"addiction\":0,\"visit\":{\"tierAtArrival\":3}}");
        }

        private static void TestCodecCollectionAndDuplicateIds()
        {
            Section("A-17 集合成员与 reductionItemIds 重复 ID 拒绝");

            ExpectJsonFail("A-17 reductionItemIds=[null]", "{\"visit\":{\"reductionItemIds\":[null]}}");
            ExpectJsonFail("A-17 reductionItemIds=[\"\"]", "{\"visit\":{\"reductionItemIds\":[\"\"]}}");
            ExpectJsonFail("A-17 reductionItemIds=[\"  \"]", "{\"visit\":{\"reductionItemIds\":[\"  \"]}}");
            ExpectJsonFail("A-17 reductionItemIds=[1]", "{\"visit\":{\"reductionItemIds\":[1]}}");
            ExpectJsonFail("A-17 reductionItemIds=\"not-array\"", "{\"visit\":{\"reductionItemIds\":\"not-array\"}}");
            ExpectJsonFail("A-17 stashDeliveries=[null]", "{\"stashDeliveries\":[null]}");
            ExpectJsonFail("A-17 opps 长度 5", "{\"opps\":[{},{},{},{},{}]}");
            ExpectJsonFail("A-17 opps 长度 7", "{\"opps\":[{},{},{},{},{},{},{}]}");
            ExpectJsonFail("A-17 opps 含 null", "{\"opps\":[null,{},{},{},{},{}]}");
            ExpectJsonFail("A-17 stashDeliveries 元素为字符串", "{\"stashDeliveries\":[\"L3\"]}");

            ExpectJsonFail("A-17 reductionItemIds 相邻重复",
                "{\"visit\":{\"reductionItemIds\":[\"black_injector\",\"black_injector\"]}}");
            ExpectJsonFail("A-17 reductionItemIds 非相邻重复",
                "{\"visit\":{\"reductionItemIds\":[\"a\",\"b\",\"a\"]}}");
            Check("A-17 重复被拒错误指出重复 ID", true,
                !LunStateCodec.TryDeserialize("{\"visit\":{\"reductionItemIds\":[\"black_injector\",\"black_injector\"]}}", out _, out string duperr)
                && duperr != null && duperr.Contains("black_injector"));

            ExpectJsonOk("A-17 对照：不同 ID 成功",
                "{\"visit\":{\"reductionItemIds\":[\"black_injector\",\"pink_alt_injector\"]}}");
            if (LunStateCodec.TryDeserialize("{\"visit\":{\"reductionItemIds\":[\"a\",\" a\"]}}", out LunState spaced, out _))
            {
                Check("A-17 对照：Ordinal 精确比较，\"a\" 与 \" a\" 不算重复", 2, spaced.Visit.ReductionItemIds.Count);
            }
            else
            {
                Check("A-17 对照：\"a\" 与 \" a\" 不算重复（应成功）", "成功", "失败");
            }

            ExpectJsonOk("A-17 对照：stashDeliveries 两批允许（不查重）",
                "{\"stashDeliveries\":[{\"kind\":\"L3\",\"deliverDay\":27,\"poolVersion\":1,\"seed\":1},{\"kind\":\"L3\",\"deliverDay\":27,\"poolVersion\":1,\"seed\":1}]}");
        }

        private static void TestCodecMiscBoundaries()
        {
            Section("A-19 解析失败保护（本批仅 codec 层：输入原文不变、state=null、error 非空）");

            const string badJson = "{\"favor\":1,\"favor\":2}";
            string original = badJson;
            bool ok = LunStateCodec.TryDeserialize(badJson, out LunState state, out string error);
            Check("A-19 坏 JSON 解析失败", "失败", ok ? "成功" : "失败");
            Check("A-19 失败时 state=null", "null", state == null ? "null" : "非 null");
            Check("A-19 失败时 error 非空", "非空", string.IsNullOrEmpty(error) ? "空" : "非空");
            Check("A-19 输入字符串引用与内容完全不变", "True|True",
                ReferenceEquals(badJson, original) + "|" + (badJson == "{\"favor\":1,\"favor\":2}"));

            ExpectJsonFail("A-19 尾随逗号坏串同样失败且不改输入", "{\"favor\":1,}");
            ExpectJsonFail("A-19 未知字段坏串同样失败", "{\"unknown\":1}");
        }

        private static void TestCodecSerializeValidation()
        {
            Section("A-21 TrySerialize 状态校验与失败不改原值");

            bool nullOk = LunStateCodec.TrySerialize(null, out string nullJson, out string nullErr);
            Check("A-21 TrySerialize(null) 失败且 json=null", "False|null|非空",
                nullOk + "|" + (nullJson == null ? "null" : "非 null") + "|" + (string.IsNullOrEmpty(nullErr) ? "空" : "非空"));

            var badFavor = new LunState { Favor = 101 };
            bool fok = LunStateCodec.TrySerialize(badFavor, out string fj, out string ferr);
            Check("A-21 favor=101 序列化失败、json=null、原值不变", "False|null|101|非空",
                fok + "|" + (fj == null ? "null" : "非 null") + "|" + badFavor.Favor + "|" + (string.IsNullOrEmpty(ferr) ? "空" : "非空"));

            var badExposure = new LunState { Exposure = 0.3 };
            bool eok = LunStateCodec.TrySerialize(badExposure, out string ej, out string eerr);
            Check("A-21 exposure=0.3 序列化失败、原值不变", "False|null|0.3|非空",
                eok + "|" + (ej == null ? "null" : "非 null") + "|" + badExposure.Exposure + "|" + (string.IsNullOrEmpty(eerr) ? "空" : "非空"));

            var badOpps = new LunState { Opps = new Opportunity[5] };
            Check("A-21 opps 长度 5 序列化失败", false, LunStateCodec.TrySerialize(badOpps, out string oj, out _) || oj != null);
            Check("A-21 opps 长度 5 原值不变", 5, badOpps.Opps.Length);

            var badDup = CreateFullState();
            badDup.Visit.ReductionItemIds = new List<string> { "black_injector", "black_injector" };
            Check("A-21 reductionItemIds 重复序列化失败", false, LunStateCodec.TrySerialize(badDup, out string dj, out _) || dj != null);
            Check("A-21 重复列表原值未被自动去重", 2, badDup.Visit.ReductionItemIds.Count);

            var badNullList = CreateFullState();
            badNullList.Visit.ReductionItemIds = null;
            Check("A-21 visit.reductionItemIds=null 序列化失败", false, LunStateCodec.TrySerialize(badNullList, out string nj, out _) || nj != null);

            var badSchema = new LunState { Schema = 2 };
            Check("A-21 schema=2 序列化失败", false, LunStateCodec.TrySerialize(badSchema, out string sj, out _) || sj != null);
            Check("A-21 schema 原值不变", 2, badSchema.Schema);

            var badPhase = new LunState { Phase = "POST" };
            Check("A-21 phase=POST 序列化失败", false, LunStateCodec.TrySerialize(badPhase, out string pj, out _) || pj != null);

            var badPatrol = new LunState { PatrolOpp7 = "enabled" };
            Check("A-21 patrolOpp7=enabled 序列化失败", false, LunStateCodec.TrySerialize(badPatrol, out string patj, out _) || patj != null);
            Check("A-21 patrolOpp7 原值不变", "enabled", badPatrol.PatrolOpp7);
        }

        private static void TestCodecPendingAddictionDeltaThreeSources()
        {
            Section("A-20 pendingAddictionDelta 三源独立（临时记录 3 不截断为 2）");

            var s = CreateFullState();
            s.PendingAddictionDelta = 3;
            s.PendingAddictionReduction = 1;
            s.Visit.PurchaseAddiction = true;
            s.Visit.ContrabandAddiction = true;
            s.Visit.OverturnAddiction = true;

            bool ok = LunStateCodec.TrySerialize(s, out string json, out string err);
            Check("A-20 三源全真 + pendingAddictionDelta=3 + reduction=1 序列化", "成功", ok ? "成功" : "失败: " + err);
            if (!ok)
            {
                return;
            }

            Check("A-20 序列化后的 JSON 不把 3 改写为 2", true, json.Contains("\"pendingAddictionDelta\":3"));
            bool dok = LunStateCodec.TryDeserialize(json, out LunState back, out string derr);
            Check("A-20 反序列化成功", "成功", dok ? "成功" : "失败: " + derr);
            if (!dok)
            {
                return;
            }

            Check("A-20 pendingAddictionDelta 往返保持 3", 3, back.PendingAddictionDelta);
            Check("A-20 pendingAddictionReduction 往返保持 1（不合并、不抵消）", 1, back.PendingAddictionReduction);
            Check("A-20 三源标记往返保持",
                "True|True|True",
                back.Visit.PurchaseAddiction + "|" + back.Visit.ContrabandAddiction + "|" + back.Visit.OverturnAddiction);

            ExpectJsonFail("A-20 delta=4 仍被拒绝（上限 3）", "{\"visit\":{\"purchaseAddiction\":true,\"contrabandAddiction\":true,\"overturnAddiction\":true},\"pendingAddictionDelta\":4}");
            ExpectJsonFail("A-20 delta=99 仍被拒绝", "{\"pendingAddictionDelta\":99}");
        }

        private static void ExpectJsonOk(string label, string json)
        {
            bool ok = LunStateCodec.TryDeserialize(json, out LunState state, out string error);
            string actual;
            if (!ok)
            {
                actual = "失败: " + error;
            }
            else if (state == null)
            {
                actual = "成功但 state=null";
            }
            else
            {
                actual = "成功";
            }

            Check(label, "成功", actual);
        }

        private static void ExpectJsonFail(string label, string json)
        {
            bool ok = LunStateCodec.TryDeserialize(json, out LunState state, out string error);
            string actual;
            if (ok)
            {
                actual = "成功（不应成功）";
            }
            else if (state != null)
            {
                actual = "失败但 state 非 null";
            }
            else if (string.IsNullOrEmpty(error))
            {
                actual = "失败但 error 为空";
            }
            else
            {
                actual = "失败";
            }

            Check(label, "失败", actual);
            if (!ok && !string.IsNullOrEmpty(error))
            {
                Console.WriteLine("       错误信息：" + error);
            }
        }

        private static void CheckTypeJsonProperty(Type type, int expectedCount, string expectedNames)
        {
            PropertyInfo[] props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var actualNames = new List<string>();
            int withAttribute = 0;
            foreach (PropertyInfo p in props)
            {
                var attr = (JsonPropertyAttribute)Attribute.GetCustomAttribute(p, typeof(JsonPropertyAttribute));
                if (attr != null && attr.PropertyName != null)
                {
                    withAttribute++;
                    actualNames.Add(attr.PropertyName);
                }
                else
                {
                    actualNames.Add("<missing:" + p.Name + ">");
                }
            }

            string[] expected = expectedNames.Split(',');
            string[] actualSorted = actualNames.ToArray();
            Array.Sort(expected, StringComparer.Ordinal);
            Array.Sort(actualSorted, StringComparer.Ordinal);
            Check("A-03 " + type.Name + " 公共可写/可读属性数", expectedCount, props.Length);
            Check("A-03 " + type.Name + " JsonProperty 覆盖数", expectedCount, withAttribute);
            Check("A-03 " + type.Name + " JSON 名称集合", string.Join("|", expected), string.Join("|", actualSorted));
        }

        private static string SerializeDefaultState()
        {
            return LunStateCodec.TrySerialize(new LunState(), out string json, out _) ? json : "<失败>";
        }

        private static IEnumerable<string> FormatDeliveries(List<StashDelivery> list)
        {
            foreach (StashDelivery d in list)
            {
                yield return d.Kind + "/" + d.DeliverDay + "/" + d.PoolVersion + "/" + d.Seed;
            }
        }

        private static LunState CreateFullState()
        {
            return new LunState
            {
                Schema = 1,
                Phase = LunPhases.Post,
                Line = LunLines.Grey,
                Favor = 37,
                Addiction = 9,
                Exposure = 21.5,
                FrozenUntilDay = 12,
                LastExposureTickDay = 23,
                Rank = 3,
                Opps = new[]
                {
                    new Opportunity { State = OpportunityStates.Done, Day = 4 },
                    new Opportunity { State = OpportunityStates.Open, Day = 0 },
                    new Opportunity { State = OpportunityStates.Missed, Day = 15 },
                    new Opportunity { State = OpportunityStates.Locked, Day = 0 },
                    new Opportunity { State = OpportunityStates.Open, Day = 0 },
                    new Opportunity { State = OpportunityStates.Done, Day = 30 }
                },
                PendingReport = new PendingReport { OppId = 4, Weekday = 3 },
                LastVisitDay = 19,
                Visit = new VisitSnapshot
                {
                    Day = 20,
                    Kind = "d20",
                    Phase = "nearness",
                    RankAtArrival = 2,
                    TierAtArrival = 2,
                    FavorAtArrival = 30,
                    ServiceUsed = true,
                    ContrabandUsed = true,
                    PurchaseAddiction = true,
                    ContrabandAddiction = false,
                    OverturnAddiction = true,
                    ReductionItemIds = new List<string> { "black_injector", "pink_alt_injector" },
                    WeeklyFavorGained = 15
                },
                PendingAddictionDelta = 3,
                PendingAddictionReduction = 11,
                ThanksPending = true,
                LowPotencyFeedbackPending = true,
                InspectionReplaceArmed = true,
                EvidenceRemoveDay = 25,
                StashDeliveries = new List<StashDelivery>
                {
                    new StashDelivery { Kind = "L3", DeliverDay = 27, PoolVersion = 2, Seed = 12345 },
                    new StashDelivery { Kind = "L5", DeliverDay = 34, PoolVersion = 1, Seed = -7 }
                },
                ContrabandTotal = 42,
                Inspection = new InspectionState
                {
                    TriggeredDay = 10,
                    PaperDay = 11,
                    AuditorDay = 13,
                    Status = "auditor",
                    Result = "barely",
                    BountyPaid = true
                },
                RoutineReview = new RoutineReviewState
                {
                    ScheduledDay = 14,
                    Done = true,
                    Result = "neutral",
                    Applied = true
                },
                ReviewFlags = new ReviewFlags
                {
                    LunReviewGood = true,
                    LunReviewWarn = false,
                    LunReviewedAtRank = 3
                },
                PatrolOpp7 = LunState.DefaultPatrolOpp7,
                DeathPending = true,
                LunDead = true
            };
        }

        // ───────────────────────── M1-B-2：会话守卫（SaveSessionGuard，纯逻辑，可离线） ─────────────────────────

        private sealed class GuardFakeStore
        {
            public string RunId;
            public int SlotId;
        }

        private static string ValidateReason(SaveSessionGuard guard, SaveSessionToken token, object storeNow, string runIdNow)
        {
            string reason;
            guard.TryValidate(token, storeNow, runIdNow, out reason);
            return reason;
        }

        private static void TestSessionGuardBeginAndValidate()
        {
            Section("11. 会话守卫：签发与基本校验（G-01–G-03）");

            SaveSessionGuard guard = new SaveSessionGuard();
            Check("G-01 新建守卫 Generation=0", 0L, guard.Generation);
            Check("G-01 新建守卫 Current=null", true, guard.Current == null);
            GuardFakeStore storeA = new GuardFakeStore { RunId = "run-a", SlotId = 2 };
            Check("G-01 无会话时 null 令牌 IsCurrent=false", false, guard.IsCurrent(null, storeA, "run-a"));
            Check("G-01 无会话时 null 令牌原因=令牌为空", SaveSessionGuard.ReasonNullToken, ValidateReason(guard, null, storeA, "run-a"));

            SaveSessionToken t1 = guard.BeginSession(storeA, "run-a", 2);
            Check("G-02 BeginSession 返回非空令牌", true, t1 != null);
            Check("G-02 首次 BeginSession Generation=1", 1L, guard.Generation);
            Check("G-02 令牌代次=1", 1L, t1.Generation);
            Check("G-02 令牌 RunId=run-a", "run-a", t1.RunId);
            Check("G-02 令牌 SlotId=2", 2, t1.SlotId);
            Check("G-02 令牌 Store 为同一引用", true, ReferenceEquals(t1.Store, storeA));
            Check("G-02 Current 为同一令牌实例", true, ReferenceEquals(guard.Current, t1));
            Check("G-02 当前令牌 IsCurrent=true", true, guard.IsCurrent(t1, storeA, "run-a"));
            Check("G-02 当前令牌 TryValidate 原因为空", SaveSessionGuard.ReasonNone, ValidateReason(guard, t1, storeA, "run-a"));

            storeA.RunId = "run-a-changed";
            Check("G-02 令牌 RunId 不随 store 字段变化（不可变快照）", "run-a", t1.RunId);
            storeA.RunId = "run-a";

            SaveSessionToken t2 = guard.BeginSession(storeA, "run-a", 2);
            Check("G-03 第二次 BeginSession Generation=2", 2L, guard.Generation);
            Check("G-03 新令牌代次=2", 2L, t2.Generation);
            Check("G-03 Current 替换为 t2", true, ReferenceEquals(guard.Current, t2));
            Check("G-03 旧令牌 t1 立即失效", false, guard.IsCurrent(t1, storeA, "run-a"));
            Check("G-03 旧令牌拒绝原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard, t1, storeA, "run-a"));
            Check("G-03 新令牌 t2 有效", true, guard.IsCurrent(t2, storeA, "run-a"));

            SaveSessionToken t3 = guard.BeginSession(storeA, "run-a", 2);
            Check("G-03 第三次 BeginSession（相同参数）Generation=3", 3L, guard.Generation);
            Check("G-03 t2 失效", false, guard.IsCurrent(t2, storeA, "run-a"));
            Check("G-03 t3 有效", true, guard.IsCurrent(t3, storeA, "run-a"));
        }

        private static void TestSessionGuardInvalidateAndNullStore()
        {
            Section("12. 会话守卫：Invalidate / 重复停用 / null store 防护（G-04–G-05）");

            SaveSessionGuard guard = new SaveSessionGuard();
            GuardFakeStore store = new GuardFakeStore { RunId = "run-x", SlotId = 1 };
            SaveSessionToken t1 = guard.BeginSession(store, "run-x", 1);

            guard.Invalidate();
            Check("G-04 Invalidate 后 Generation=2", 2L, guard.Generation);
            Check("G-04 Invalidate 后 Current=null", true, guard.Current == null);
            Check("G-04 Invalidate 后旧令牌 IsCurrent=false", false, guard.IsCurrent(t1, store, "run-x"));
            Check("G-04 拒绝原因=无活动会话", SaveSessionGuard.ReasonNoActiveSession, ValidateReason(guard, t1, store, "run-x"));

            guard.Invalidate();
            Check("G-04 重复 Invalidate Generation=3", 3L, guard.Generation);
            Check("G-04 重复 Invalidate 仍 Current=null", true, guard.Current == null);
            Check("G-04 重复 Invalidate 后旧令牌仍失效", false, guard.IsCurrent(t1, store, "run-x"));
            Check("G-04 重复 Invalidate 拒绝原因=无活动会话", SaveSessionGuard.ReasonNoActiveSession, ValidateReason(guard, t1, store, "run-x"));

            SaveSessionToken t2 = guard.BeginSession(store, "run-x", 1);
            Check("G-04 Invalidate 后重开会话 Generation=4", 4L, guard.Generation);
            Check("G-04 重开会话 t2 有效", true, guard.IsCurrent(t2, store, "run-x"));
            Check("G-04 重开会话旧令牌 t1 仍失效", false, guard.IsCurrent(t1, store, "run-x"));
            Check("G-04 重开会话旧令牌原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard, t1, store, "run-x"));

            bool threwNullStore = false;
            try
            {
                guard.BeginSession(null, "run-x", 1);
            }
            catch (ArgumentNullException)
            {
                threwNullStore = true;
            }

            Check("G-05 BeginSession(null store) 抛 ArgumentNullException", true, threwNullStore);
            Check("G-05 失败调用不改变 Generation", 4L, guard.Generation);
            Check("G-05 失败调用不改变 Current", true, ReferenceEquals(guard.Current, t2));
            Check("G-05 失败调用后 t2 仍有效", true, guard.IsCurrent(t2, store, "run-x"));

            bool tokenNullStoreThrew = false;
            try
            {
                new SaveSessionToken(1L, "run-x", 1, null);
            }
            catch (ArgumentNullException)
            {
                tokenNullStoreThrew = true;
            }

            Check("G-05 构造令牌 store=null 抛 ArgumentNullException", true, tokenNullStoreThrew);

            SaveSessionGuard fresh = new SaveSessionGuard();
            bool freshThrew = false;
            try
            {
                fresh.BeginSession(null, "", 0);
            }
            catch (ArgumentNullException)
            {
                freshThrew = true;
            }

            Check("G-05 新守卫 null store 确实抛出异常", true, freshThrew);
            Check("G-05 新守卫 null store 不改变 Generation=0", 0L, fresh.Generation);
            Check("G-05 新守卫 null store 不改变 Current=null", true, fresh.Current == null);
        }

        private static void TestSessionGuardTokenElementFailures()
        {
            Section("13. 会话守卫：令牌各要素逐项校验（C-02，G-06–G-07）");

            SaveSessionGuard guard = new SaveSessionGuard();
            GuardFakeStore storeA = new GuardFakeStore { RunId = "run-a", SlotId = 1 };
            GuardFakeStore storeB = new GuardFakeStore { RunId = "run-a", SlotId = 1 };
            SaveSessionToken token = guard.BeginSession(storeA, "run-a", 1);

            Check("G-06 活动会话下 null 令牌被拒", false, guard.IsCurrent(null, storeA, "run-a"));
            Check("G-06 null 令牌原因=令牌为空", SaveSessionGuard.ReasonNullToken, ValidateReason(guard, null, storeA, "run-a"));

            SaveSessionToken forgedGenNext = new SaveSessionToken(token.Generation + 1, token.RunId, token.SlotId, token.Store);
            Check("G-06 伪造代次+1 被拒", false, guard.IsCurrent(forgedGenNext, storeA, "run-a"));
            Check("G-06 伪造代次+1 原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard, forgedGenNext, storeA, "run-a"));
            SaveSessionToken forgedGenZero = new SaveSessionToken(0L, token.RunId, token.SlotId, token.Store);
            Check("G-06 伪造代次 0 被拒", false, guard.IsCurrent(forgedGenZero, storeA, "run-a"));
            SaveSessionToken forgedGenPrev = new SaveSessionToken(token.Generation - 1, token.RunId, token.SlotId, token.Store);
            Check("G-06 伪造代次-1 被拒", false, guard.IsCurrent(forgedGenPrev, storeA, "run-a"));

            Check("G-06 传入不同 store 引用（同 runID）被拒", false, guard.IsCurrent(token, storeB, "run-a"));
            Check("G-06 不同 store 引用原因=与当前存档对象不一致", SaveSessionGuard.ReasonStoreNowMismatch, ValidateReason(guard, token, storeB, "run-a"));
            Check("G-06 传入 storeNow=null 被拒", false, guard.IsCurrent(token, null, "run-a"));
            Check("G-06 storeNow=null 原因=与当前存档对象不一致", SaveSessionGuard.ReasonStoreNowMismatch, ValidateReason(guard, token, null, "run-a"));

            SaveSessionToken forgedStore = new SaveSessionToken(token.Generation, token.RunId, token.SlotId, storeB);
            Check("G-06 伪造 store 引用（即使传入 storeB）被拒", false, guard.IsCurrent(forgedStore, storeB, "run-a"));
            Check("G-06 伪造 store 引用原因=与当前会话不一致", SaveSessionGuard.ReasonStoreMismatch, ValidateReason(guard, forgedStore, storeB, "run-a"));

            SaveSessionToken forgedRunId = new SaveSessionToken(token.Generation, "run-b", token.SlotId, token.Store);
            Check("G-06 伪造令牌 runID 被拒（传入原 run-a）", false, guard.IsCurrent(forgedRunId, storeA, "run-a"));
            Check("G-06 伪造令牌 runID 原因=与当前会话不一致", SaveSessionGuard.ReasonTokenRunIdMismatch, ValidateReason(guard, forgedRunId, storeA, "run-a"));
            Check("G-06 伪造令牌 runID 即使与传入 run-b 一致也被拒", false, guard.IsCurrent(forgedRunId, storeA, "run-b"));
            Check("G-06 伪造令牌 runID（传入 run-b）原因=与当前会话不一致", SaveSessionGuard.ReasonTokenRunIdMismatch, ValidateReason(guard, forgedRunId, storeA, "run-b"));

            Check("G-06 真实令牌但当前 runID 变化被拒", false, guard.IsCurrent(token, storeA, "run-b"));
            Check("G-06 runID 变化原因=与当前存档不一致", SaveSessionGuard.ReasonRunIdMismatch, ValidateReason(guard, token, storeA, "run-b"));
            Check("G-06 runIdNow=null 且令牌非空被拒", false, guard.IsCurrent(token, storeA, null));
            Check("G-06 runIdNow=null 原因=与当前存档不一致", SaveSessionGuard.ReasonRunIdMismatch, ValidateReason(guard, token, storeA, null));
            Check("G-07 runID 大小写敏感（RUN-A 被拒）", false, guard.IsCurrent(token, storeA, "RUN-A"));
            Check("G-07 runID 大小写差异原因=与当前存档不一致", SaveSessionGuard.ReasonRunIdMismatch, ValidateReason(guard, token, storeA, "RUN-A"));
            Check("G-07 runID 不去空白（run-a+空格 被拒）", false, guard.IsCurrent(token, storeA, "run-a "));
        }

        private static void TestSessionGuardEmptyRunIdAndStoreTransitions()
        {
            Section("14. 会话守卫：空 runID 过渡与换档 / 回主菜单（C-03/C-04/C-08/C-13 纯守卫部分，G-08–G-10）");

            SaveSessionGuard guard = new SaveSessionGuard();
            GuardFakeStore newGameStore = new GuardFakeStore { RunId = "", SlotId = 0 };
            SaveSessionToken emptyToken = guard.BeginSession(newGameStore, null, 0);
            Check("G-08 runId=null 规范化为空串", "", emptyToken.RunId);
            Check("G-08 空 runID 令牌对空 runID 有效", true, guard.IsCurrent(emptyToken, newGameStore, ""));
            Check("G-08 空 runID 令牌对 null runIdNow 按空串有效", true, guard.IsCurrent(emptyToken, newGameStore, null));
            Check("G-08 空 runID 成功原因=空串", SaveSessionGuard.ReasonNone, ValidateReason(guard, emptyToken, newGameStore, ""));

            newGameStore.RunId = "11111111-2222-3333-4444-555555555555";
            Check("G-08 模拟 InitialSave 后旧空 runID 令牌被拒", false, guard.IsCurrent(emptyToken, newGameStore, newGameStore.RunId));
            Check("G-08 空 runID 过渡拒绝原因=与当前存档不一致", SaveSessionGuard.ReasonRunIdMismatch, ValidateReason(guard, emptyToken, newGameStore, newGameStore.RunId));

            SaveSessionToken refreshedToken = guard.BeginSession(newGameStore, newGameStore.RunId, 0);
            Check("G-08 以新 runID 重签后 Generation=2", 2L, guard.Generation);
            Check("G-08 重签令牌绑定 GUID", true, refreshedToken.RunId == newGameStore.RunId && refreshedToken.RunId.Length > 0);
            Check("G-08 重签令牌有效", true, guard.IsCurrent(refreshedToken, newGameStore, newGameStore.RunId));
            Check("G-08 空 runID 旧令牌彻底失效（即使传入空 runID）", false, guard.IsCurrent(emptyToken, newGameStore, ""));
            Check("G-08 空 runID 旧令牌原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard, emptyToken, newGameStore, ""));

            SaveSessionGuard guard2 = new SaveSessionGuard();
            GuardFakeStore storeA = new GuardFakeStore { RunId = "run-a", SlotId = 1 };
            GuardFakeStore storeB = new GuardFakeStore { RunId = "run-b", SlotId = 2 };
            SaveSessionToken a = guard2.BeginSession(storeA, "run-a", 1);
            SaveSessionToken b = guard2.BeginSession(storeB, "run-b", 2);
            Check("G-09 换档后代次递增=2", 2L, guard2.Generation);
            Check("G-09 旧令牌对新档被拒", false, guard2.IsCurrent(a, storeB, "run-b"));
            Check("G-09 旧令牌对旧档视图也被拒（守卫已切到新会话）", false, guard2.IsCurrent(a, storeA, "run-a"));
            Check("G-09 旧令牌新档拒绝原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard2, a, storeB, "run-b"));
            Check("G-09 新档令牌有效", true, guard2.IsCurrent(b, storeB, "run-b"));

            SaveSessionToken a2 = guard2.BeginSession(storeA, "run-a2", 1);
            Check("G-09 同 store 不同 runID 换档：a2 有效、b 失效", "True|False|3", guard2.IsCurrent(a2, storeA, "run-a2") + "|" + guard2.IsCurrent(b, storeB, "run-b") + "|" + guard2.Generation);

            GuardFakeStore storeA2 = new GuardFakeStore { RunId = "run-a2", SlotId = 1 };
            SaveSessionToken a3 = guard2.BeginSession(storeA2, "run-a2", 1);
            Check("G-09 同 runID 不同 store 引用：a3 有效、a2 失效", "True|False", guard2.IsCurrent(a3, storeA2, "run-a2") + "|" + guard2.IsCurrent(a2, storeA, "run-a2"));
            Check("G-09 同 runID 不同 store 引用的 a2 拒绝原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard2, a2, storeA, "run-a2"));

            SaveSessionGuard guard3 = new SaveSessionGuard();
            GuardFakeStore menuStore = new GuardFakeStore { RunId = "run-m", SlotId = 1 };
            SaveSessionToken m1 = guard3.BeginSession(menuStore, "run-m", 1);
            Check("G-10 回主菜单 storeNow=null 被拒", false, guard3.IsCurrent(m1, null, "run-m"));
            Check("G-10 ResetData 置空原因=与当前存档对象不一致", SaveSessionGuard.ReasonStoreNowMismatch, ValidateReason(guard3, m1, null, "run-m"));
            guard3.Invalidate();
            Check("G-10 离开会话 Invalidate：Generation=2 且 Current=null", "2|True", guard3.Generation + "|" + (guard3.Current == null));

            GuardFakeStore menuStoreAgain = new GuardFakeStore { RunId = "run-m", SlotId = 1 };
            SaveSessionToken m2 = guard3.BeginSession(menuStoreAgain, "run-m", 1);
            Check("G-10 重新进入相同 runID/slot 新 store：旧令牌仍失效", false, guard3.IsCurrent(m1, menuStoreAgain, "run-m"));
            Check("G-10 旧令牌对旧 store 视图也失效", false, guard3.IsCurrent(m1, menuStore, "run-m"));
            Check("G-10 新令牌有效", true, guard3.IsCurrent(m2, menuStoreAgain, "run-m"));

            guard3.Invalidate();
            SaveSessionToken backToOld = guard3.BeginSession(menuStore, "run-m", 1);
            Check("G-10 切回旧存档（相同 store 引用/runID）旧令牌不复活", "False|True", guard3.IsCurrent(m1, menuStore, "run-m") + "|" + guard3.IsCurrent(backToOld, menuStore, "run-m"));
        }

        private static void TestSessionGuardDelayedCallbacksAndRepeatedEvents()
        {
            Section("15. 会话守卫：延迟旧回调拒绝、重复生命周期事件与拒绝原因（C-03/C-05/C-06/C-07/C-09 纯守卫部分，G-11–G-12）");

            SaveSessionGuard guard = new SaveSessionGuard();
            GuardFakeStore store1 = new GuardFakeStore { RunId = "run-1", SlotId = 1 };
            GuardFakeStore store2 = new GuardFakeStore { RunId = "run-2", SlotId = 2 };
            SaveSessionToken capturedByOldCallback = guard.BeginSession(store1, "run-1", 1);
            SaveSessionToken current = guard.BeginSession(store2, "run-2", 2); // 新会话建立（换档/新游戏）
            Check("G-11 延迟旧回调携带旧令牌校验当前会话被拒", false, guard.IsCurrent(capturedByOldCallback, store2, "run-2"));
            Check("G-11 延迟旧回调拒绝原因=代次不一致", SaveSessionGuard.ReasonGenerationMismatch, ValidateReason(guard, capturedByOldCallback, store2, "run-2"));
            Check("G-11 延迟旧回调携带旧 store/旧 runID 也被拒", false, guard.IsCurrent(capturedByOldCallback, store1, "run-1"));
            Check("G-11 新会话令牌保持有效（旧回调不影响新会话）", true, guard.IsCurrent(current, store2, "run-2"));

            SaveSessionGuard repeat = new SaveSessionGuard();
            GuardFakeStore repeatStore = new GuardFakeStore { RunId = "run-r", SlotId = 3 };
            SaveSessionToken r1 = repeat.BeginSession(repeatStore, "run-r", 3);
            SaveSessionToken r2 = repeat.BeginSession(repeatStore, "run-r", 3); // 模拟 OnGameLoadedNormal 重复触发
            Check("G-12 重复同一生命周期事件：每次代次 +1", "2|True|False|True", repeat.Generation + "|" + (repeat.Current == r2) + "|" + repeat.IsCurrent(r1, repeatStore, "run-r") + "|" + repeat.IsCurrent(r2, repeatStore, "run-r"));
            repeat.Invalidate(); // 模拟 OnDisable
            repeat.Invalidate(); // 重复 OnDisable 幂等（不抛异常，代次继续单调）
            Check("G-12 重复 OnDisable：代次单调递增至 4、无当前会话", "4|True", repeat.Generation + "|" + (repeat.Current == null));
            Check("G-12 重复 OnDisable 后 r2 失效", false, repeat.IsCurrent(r2, repeatStore, "run-r"));
            SaveSessionToken r3 = repeat.BeginSession(repeatStore, "run-r", 3);
            Check("G-12 停用后再进入新会话：代次 5、r2 仍失效、r3 有效", "5|False|True", repeat.Generation + "|" + repeat.IsCurrent(r2, repeatStore, "run-r") + "|" + repeat.IsCurrent(r3, repeatStore, "run-r"));

            // 七类拒绝原因互相区分（供服务层日志定位）
            GuardFakeStore otherStore = new GuardFakeStore { RunId = "run-r", SlotId = 3 };
            SaveSessionToken forgedStore = new SaveSessionToken(r3.Generation, r3.RunId, r3.SlotId, otherStore);
            SaveSessionToken forgedRun = new SaveSessionToken(r3.Generation, "other-run", r3.SlotId, r3.Store);
            HashSet<string> reasons = new HashSet<string>(StringComparer.Ordinal);
            reasons.Add(ValidateReason(repeat, null, repeatStore, "run-r"));
            reasons.Add(ValidateReason(new SaveSessionGuard(), r3, repeatStore, "run-r"));
            reasons.Add(ValidateReason(repeat, r2, repeatStore, "run-r"));
            reasons.Add(ValidateReason(repeat, forgedStore, otherStore, "run-r"));
            reasons.Add(ValidateReason(repeat, forgedRun, repeatStore, "run-r"));
            reasons.Add(ValidateReason(repeat, r3, null, "run-r"));
            reasons.Add(ValidateReason(repeat, r3, repeatStore, "other-run"));
            Check("G-12 七类拒绝原因互相区分且非空", 7, reasons.Count);
            Check("G-12 拒绝原因不含空串", false, reasons.Contains(""));
        }

        // ───────────────────────── M1-B-3：状态服务（注入 FakeSaveBackend，离线测试，不接触真实存档） ─────────────────────────

        private sealed class FakeSaveBackend : ISaveBackend
        {
            private readonly Dictionary<string, string> memory = new Dictionary<string, string>(StringComparer.Ordinal);
            private readonly Dictionary<string, string> disk = new Dictionary<string, string>(StringComparer.Ordinal);

            public int HasCalls;
            public int GetCalls;
            public int SetCalls;
            public bool ThrowOnHas;
            public bool ThrowOnGet;
            public bool ThrowOnSet;
            public string LastSetNs;
            public string LastSetKey;
            public string LastSetValue;

            public bool Has(string ns, string key)
            {
                HasCalls++;
                if (ThrowOnHas)
                {
                    throw new InvalidOperationException("fake Has failure");
                }

                return memory.ContainsKey(ns + ":" + key);
            }

            public string Get(string ns, string key)
            {
                GetCalls++;
                if (ThrowOnGet)
                {
                    throw new InvalidOperationException("fake Get failure");
                }

                string value;
                return memory.TryGetValue(ns + ":" + key, out value) ? value : null;
            }

            public void Set(string ns, string key, string value)
            {
                SetCalls++;
                LastSetNs = ns;
                LastSetKey = key;
                LastSetValue = value;
                if (ThrowOnSet)
                {
                    throw new InvalidOperationException("fake Set failure");
                }

                // 模拟 ModHelper.SetModData：value ?? ""，仅写当前存档对象内存字典，不触碰磁盘快照。
                memory[ns + ":" + key] = value ?? string.Empty;
            }

            public void Seed(string ns, string key, string value)
            {
                string composite = ns + ":" + key;
                memory[composite] = value;
                disk[composite] = value;
            }

            public void CommitToDisk()
            {
                disk.Clear();
                foreach (KeyValuePair<string, string> pair in memory)
                {
                    disk[pair.Key] = pair.Value;
                }
            }

            public bool MemoryHas(string ns, string key)
            {
                return memory.ContainsKey(ns + ":" + key);
            }

            public string MemoryGet(string ns, string key)
            {
                string value;
                return memory.TryGetValue(ns + ":" + key, out value) ? value : null;
            }

            public bool DiskHas(string ns, string key)
            {
                return disk.ContainsKey(ns + ":" + key);
            }

            public string DiskGet(string ns, string key)
            {
                string value;
                return disk.TryGetValue(ns + ":" + key, out value) ? value : null;
            }

            public int DiskCount
            {
                get { return disk.Count; }
            }
        }

        private sealed class ServiceContext
        {
            public readonly FakeSaveBackend Backend = new FakeSaveBackend();
            public GuardFakeStore Store;
            public readonly List<string> Infos = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Errors = new List<string>();

            public LunStateService CreateService()
            {
                return new LunStateService(
                    Backend,
                    () => Store,
                    s => ((GuardFakeStore)s).RunId,
                    s => ((GuardFakeStore)s).SlotId,
                    Infos.Add,
                    Warnings.Add,
                    Errors.Add);
            }

            public string AllLogs()
            {
                return string.Join("\n", Infos) + "\n" + string.Join("\n", Warnings) + "\n" + string.Join("\n", Errors);
            }
        }

        private static void TestServiceLoadAndBadLockProtection()
        {
            Section("16. 状态服务：读档、坏档锁定、异常与无重置入口（B-01–B-06、C-12 读档部分）");

            Check("S-01 存储命名常量", "plot_expansion_lun|lun_state_v1", LunStateService.ModDataNamespace + "|" + LunStateService.StateKey);

            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-a", SlotId = 1 };
            LunStateService svc = ctx.CreateService();
            Check("S-01 构造后 Status=NotLoaded", LunStateLoadStatus.NotLoaded, svc.Status);
            Check("S-01 构造后 State=null", true, ReadServiceState(svc) == null);
            Check("S-01 构造后 CurrentToken=null", true, svc.CurrentToken == null);
            Check("S-01 构造后 IsActive=true", true, svc.IsActive);

            svc.OnGameLoadedNormal();
            Check("S-01 无键读档 → Loaded", LunStateLoadStatus.Loaded, svc.Status);
            Check("S-01 无键读档 → 内存默认状态 schema=1/favor=0/exposure=0", "1|0|0.0", ReadServiceState(svc).Schema + "|" + ReadServiceState(svc).Favor + "|" + Fmt(ReadServiceState(svc).Exposure));
            Check("S-01 无键读档 → IsDirty=false、RawText=null、LoadError=null", "False|True|True", svc.IsDirty + "|" + (svc.RawText == null) + "|" + (svc.LoadError == null));
            Check("S-01 无键读档不写回（Set=0/Get=0/Has=1）", "0|0|1", ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls);
            Check("S-01 无键读档签发有效令牌", "True|True", (svc.CurrentToken != null) + "|" + svc.IsTokenCurrent(svc.CurrentToken));

            // 已有合法数据读档（种子 JSON 由 codec 生成）
            LunState seedState = new LunState { Favor = 42, Exposure = 7.5, LowPotencyFeedbackPending = true };
            string seedJson;
            string seedErr;
            LunStateCodec.TrySerialize(seedState, out seedJson, out seedErr);
            ServiceContext ctxOk = new ServiceContext();
            ctxOk.Store = new GuardFakeStore { RunId = "run-ok", SlotId = 2 };
            ctxOk.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, seedJson);
            LunStateService svcOk = ctxOk.CreateService();
            svcOk.OnGameLoadedNormal();
            Check("S-02 合法数据读档 → Loaded 且字段一致", "Loaded|42|7.5|True", svcOk.Status + "|" + ReadServiceState(svcOk).Favor + "|" + Fmt(ReadServiceState(svcOk).Exposure) + "|" + ReadServiceState(svcOk).LowPotencyFeedbackPending);
            Check("S-02 合法数据读档 → RawText 与原文一致、IsDirty=false", "True|False", (svcOk.RawText == seedJson) + "|" + svcOk.IsDirty);
            Check("S-02 合法数据读档不写回（Set=0）", 0, ctxOk.Backend.SetCalls);
            Check("S-02 合法数据读档令牌有效", true, svcOk.IsTokenCurrent(svcOk.CurrentToken));

            // 多种坏输入：全部进入 BadLocked、State=null、RawText 逐字符保留、无 Set、TrySave 拒绝
            string[] badInputs =
            {
                "{\"favor\":1,\"favor\":2}",
                "{\"favor\":1,\"unknown\":2}",
                "{\"favor\":101}",
                "{\"schema\":2}",
                "[1]",
                "{\"favor\":"
            };
            for (int i = 0; i < badInputs.Length; i++)
            {
                string bad = badInputs[i];
                ServiceContext badCtx = new ServiceContext();
                badCtx.Store = new GuardFakeStore { RunId = "run-bad-" + i, SlotId = i };
                badCtx.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, bad);
                LunStateService badSvc = badCtx.CreateService();
                badSvc.OnGameLoadedNormal();
                string badErr = null;
                bool badSaveOk = badSvc.TrySave(badSvc.CurrentToken, out badErr);
                Check("S-03 坏输入[" + i + "] → BadLocked 且 State=null", "BadLocked|True", badSvc.Status + "|" + (ReadServiceState(badSvc) == null));
                Check("S-03 坏输入[" + i + "] → RawText 逐字符保留", true, string.Equals(badSvc.RawText, bad, StringComparison.Ordinal));
                Check("S-03 坏输入[" + i + "] → LoadError 非空、TrySave 拒绝、Set=0", "True|False|0", (!string.IsNullOrEmpty(badSvc.LoadError)) + "|" + badSaveOk + "|" + badCtx.Backend.SetCalls);
            }

            // B-02 / B-04 坏档锁定后的反复保存与重复读档
            ServiceContext ctxBad = new ServiceContext();
            ctxBad.Store = new GuardFakeStore { RunId = "run-lock", SlotId = 3 };
            string badJson = "{\"visit\":{\"day\":1,\"day\":2}}";
            ctxBad.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, badJson);
            LunStateService svcBad = ctxBad.CreateService();
            svcBad.OnGameLoadedNormal();
            SaveSessionToken lockedToken = svcBad.CurrentToken;
            string lockErr = null;
            bool lockSave1 = svcBad.TrySave(lockedToken, out lockErr);
            bool lockSave2 = svcBad.TrySave(lockedToken, out lockErr);
            LunState lockCopy;
            bool lockMutate = svcBad.TryMutate(lockedToken, s => s.Favor = 1, out lockErr);
            bool lockCopyOk = svcBad.TryCopyState(lockedToken, out lockCopy, out lockErr);
            Check("S-04 坏档锁定：State=null、RawText 原文、LoadError 非空", "True|True|True", (ReadServiceState(svcBad) == null) + "|" + string.Equals(svcBad.RawText, badJson, StringComparison.Ordinal) + "|" + (!string.IsNullOrEmpty(svcBad.LoadError)));
            Check("S-04 坏档锁定：TrySave 多次均拒绝", "False|False", lockSave1 + "|" + lockSave2);
            Check("S-04 坏档锁定：TryMutate 拒绝且 TryCopyState 拒绝（副本 null）", "False|False|True", lockMutate + "|" + lockCopyOk + "|" + (lockCopy == null));
            Check("S-04 坏档锁定后无写入且原文不变", "0|True", ctxBad.Backend.SetCalls + "|" + string.Equals(ctxBad.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey), badJson, StringComparison.Ordinal));

            svcBad.OnGameLoadedNormal();
            bool lockSaveNew = svcBad.TrySave(svcBad.CurrentToken, out lockErr);
            Check("S-04 再次读档仍 BadLocked 且原文保留", "BadLocked|True", svcBad.Status + "|" + string.Equals(svcBad.RawText, badJson, StringComparison.Ordinal));
            Check("S-04 再次读档后新令牌 TrySave 仍拒绝、Set=0", "False|0", lockSaveNew + "|" + ctxBad.Backend.SetCalls);

            // B-03 backend.Has / Get 抛异常 → 内部捕获、锁定、不写
            ServiceContext ctxThrowHas = new ServiceContext();
            ctxThrowHas.Store = new GuardFakeStore { RunId = "run-throw-has", SlotId = 4 };
            ctxThrowHas.Backend.ThrowOnHas = true;
            LunStateService svcThrowHas = ctxThrowHas.CreateService();
            svcThrowHas.OnGameLoadedNormal();
            string throwHasErr = null;
            bool throwHasSave = svcThrowHas.TrySave(svcThrowHas.CurrentToken, out throwHasErr);
            Check("S-05 Has 抛异常 → BadLocked、State=null、错误日志非空", "BadLocked|True|True", svcThrowHas.Status + "|" + (ReadServiceState(svcThrowHas) == null) + "|" + (ctxThrowHas.Errors.Count > 0));
            Check("S-05 Has 异常后 TrySave 拒绝、Set=0", "False|0", throwHasSave + "|" + ctxThrowHas.Backend.SetCalls);

            ServiceContext ctxThrowGet = new ServiceContext();
            ctxThrowGet.Store = new GuardFakeStore { RunId = "run-throw-get", SlotId = 5 };
            ctxThrowGet.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, "{}");
            ctxThrowGet.Backend.ThrowOnGet = true;
            LunStateService svcThrowGet = ctxThrowGet.CreateService();
            svcThrowGet.OnGameLoadedNormal();
            string throwGetErr = null;
            bool throwGetSave = svcThrowGet.TrySave(svcThrowGet.CurrentToken, out throwGetErr);
            Check("S-05 Get 抛异常 → BadLocked、State=null、错误日志非空", "BadLocked|True|True", svcThrowGet.Status + "|" + (ReadServiceState(svcThrowGet) == null) + "|" + (ctxThrowGet.Errors.Count > 0));
            Check("S-05 Get 异常后 TrySave 拒绝、Set=0、原文仍为 {}", "False|0|{}", throwGetSave + "|" + ctxThrowGet.Backend.SetCalls + "|" + ctxThrowGet.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey));

            // B-05 无任何公开重置/清除/强制覆盖入口（M1-C 才允许带二次确认的强制重置）
            MethodInfo[] publicMethods = typeof(LunStateService).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            bool hasResetLike = false;
            string suspicious = "";
            foreach (MethodInfo method in publicMethods)
            {
                string name = method.Name;
                if (name.IndexOf("Reset", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Clear", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Force", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Delete", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Overwrite", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasResetLike = true;
                    suspicious += name + ",";
                }
            }

            Check("S-06 无公开 Reset/Clear/Force/Delete/Overwrite 入口", "False|", hasResetLike + "|" + suspicious);

            // C-12 未进档 / 主菜单：所有入口安全返回，backend 零调用
            ServiceContext ctxNoStore = new ServiceContext();
            ctxNoStore.Store = null;
            LunStateService svcNoStore = ctxNoStore.CreateService();
            svcNoStore.OnGameLoadedNormal();
            svcNoStore.OnNewGameStarted("start");
            string noStoreErr = null;
            LunState noStoreCopy;
            bool noStoreSave = svcNoStore.TrySave(null, out noStoreErr);
            bool noStoreMutate = svcNoStore.TryMutate(null, s => s.Favor = 1, out noStoreErr);
            bool noStoreCopyOk = svcNoStore.TryCopyState(null, out noStoreCopy, out noStoreErr);
            Check("S-07 未进档：通知被安全忽略（NotLoaded/State=null/警告>=2）", "NotLoaded|True|True", svcNoStore.Status + "|" + (ReadServiceState(svcNoStore) == null) + "|" + (ctxNoStore.Warnings.Count >= 2));
            Check("S-07 未进档：backend 零调用（Has=0/Get=0/Set=0）", "0|0|0", ctxNoStore.Backend.HasCalls + "|" + ctxNoStore.Backend.GetCalls + "|" + ctxNoStore.Backend.SetCalls);
            Check("S-07 未进档：TrySave/TryMutate/TryCopyState 均拒绝且无写入", "False|False|False|0", noStoreSave + "|" + noStoreMutate + "|" + noStoreCopyOk + "|" + ctxNoStore.Backend.SetCalls);
        }

        private static void TestServiceSaveAndTransactionalMutate()
        {
            Section("17. 状态服务：事务式修改、只读副本、保存与持久化口径（C-01/C-09/C-10/C-11/C-14、B-06）");

            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-save", SlotId = 4 };
            LunStateService svc = ctx.CreateService();
            svc.OnGameLoadedNormal();
            SaveSessionToken token = svc.CurrentToken;
            string err = null;

            // C-09 事务式回滚：委托异常
            bool throwMutateOk = svc.TryMutate(token, s => { throw new InvalidOperationException("boom"); }, out err);
            Check("S-10 委托抛异常 → TryMutate=false", false, throwMutateOk);
            Check("S-10 异常后原状态不变（favor=0、Dirty=false、Set=0）", "0|False|0", ReadServiceState(svc).Favor + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls);

            // C-09 事务式回滚：超范围
            bool rangeMutateOk = svc.TryMutate(token, s => s.Favor = 101, out err);
            Check("S-10 favor=101 → TryMutate=false", false, rangeMutateOk);
            Check("S-10 校验失败后 favor 仍 0、Dirty=false", "0|False", ReadServiceState(svc).Favor + "|" + svc.IsDirty);

            // C-09 事务式回滚：部分字段合法、部分非法（exposure 步长 0.3）
            bool partialMutateOk = svc.TryMutate(token, s => { s.Favor = 30; s.Exposure = 0.3; }, out err);
            Check("S-10 部分修改 favor=30 + exposure=0.3 → TryMutate=false", false, partialMutateOk);
            Check("S-10 整体回滚：favor=0、exposure=0、Dirty=false", "0|0.0|False", ReadServiceState(svc).Favor + "|" + Fmt(ReadServiceState(svc).Exposure) + "|" + svc.IsDirty);

            // C-09 事务式回滚：非法枚举 / 重复 ID
            bool enumMutateOk = svc.TryMutate(token, s => s.Opps[0].State = "unknown", out err);
            Check("S-10 opps[0].state=unknown → TryMutate=false 且原值仍 locked", "False|locked", enumMutateOk + "|" + ReadServiceState(svc).Opps[0].State);
            bool dupMutateOk = svc.TryMutate(token, s => s.Visit = new VisitSnapshot { Day = 1, Kind = "k", Phase = "", ReductionItemIds = new List<string> { "a", "a" } }, out err);
            Check("S-10 重复 reductionItemIds → TryMutate=false 且 Visit 仍 null", "False|True", dupMutateOk + "|" + (ReadServiceState(svc).Visit == null));
            bool deltaMutateOk = svc.TryMutate(token, s => s.PendingAddictionDelta = 99, out err);
            Check("S-10 pendingAddictionDelta=99 → TryMutate=false 且仍 0", "False|0", deltaMutateOk + "|" + ReadServiceState(svc).PendingAddictionDelta);

            // C-10 / C-01 事务式成功
            bool goodMutateOk = svc.TryMutate(token, s =>
            {
                s.Favor = 55;
                s.Exposure = 12.5;
                s.LowPotencyFeedbackPending = true;
                s.PendingAddictionDelta = 3;
                s.Visit = new VisitSnapshot
                {
                    Day = 3,
                    Kind = "buy",
                    Phase = "buy",
                    PurchaseAddiction = true,
                    ContrabandAddiction = true,
                    OverturnAddiction = true,
                    ReductionItemIds = new List<string> { "black_injector" }
                };
            }, out err);
            Check("S-11 事务式 TryMutate 成功", true, goodMutateOk);
            Check("S-11 成功后才替换：Dirty=true、字段生效、尚未写存储（Set=0）", "True|55|12.5|True|3|1|0", svc.IsDirty + "|" + ReadServiceState(svc).Favor + "|" + Fmt(ReadServiceState(svc).Exposure) + "|" + ReadServiceState(svc).LowPotencyFeedbackPending + "|" + ReadServiceState(svc).PendingAddictionDelta + "|" + ReadServiceState(svc).Visit.ReductionItemIds.Count + "|" + ctx.Backend.SetCalls);

            // C-11 只读副本
            LunState copy;
            bool copyOk = svc.TryCopyState(token, out copy, out err);
            Check("S-12 TryCopyState 成功且副本非空", "True|True", copyOk + "|" + (copy != null));
            Check("S-12 副本字段与正式状态一致", "55|12.5|3|black_injector", copy.Favor + "|" + Fmt(copy.Exposure) + "|" + copy.PendingAddictionDelta + "|" + string.Join(",", copy.Visit.ReductionItemIds));
            copy.Favor = 1;
            copy.Visit.ReductionItemIds.Add("extra");
            copy.Opps[0].State = OpportunityStates.Done;
            Check("S-12 修改副本不影响正式状态", "55|1|locked|True", ReadServiceState(svc).Favor + "|" + ReadServiceState(svc).Visit.ReductionItemIds.Count + "|" + ReadServiceState(svc).Opps[0].State + "|" + svc.IsDirty);

            // C-14 持久化口径：内存 modData 写入 vs 模拟磁盘快照
            ctx.Backend.CommitToDisk(); // 磁盘快照先同步到写入前（无本 MOD 键）
            bool saveOk = svc.TrySave(token, out err);
            string memoryJson = ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey);
            Check("S-13 (C-01) TrySave 成功", true, saveOk);
            Check("S-13 (C-14) TrySave 后 Dirty=false 且 RawText=写入的 JSON", "False|True", svc.IsDirty + "|" + (svc.RawText == memoryJson));
            Check("S-13 (C-14) Set 调用恰 1 次且键为 plot_expansion_lun / lun_state_v1", "1|plot_expansion_lun|lun_state_v1", ctx.Backend.SetCalls + "|" + ctx.Backend.LastSetNs + "|" + ctx.Backend.LastSetKey);
            Check("S-13 (C-14) 写入后内存 modData 含 JSON、模拟磁盘快照仍无该键（未落盘）", "True|False|0", ctx.Backend.MemoryHas(LunStateService.ModDataNamespace, LunStateService.StateKey) + "|" + ctx.Backend.DiskHas(LunStateService.ModDataNamespace, LunStateService.StateKey) + "|" + ctx.Backend.DiskCount);

            string logs = ctx.AllLogs();
            Check("S-13 (C-14) 日志声明“已写入当前存档对象（内存 modData）”", true, logs.Contains("已写入当前存档对象（内存 modData）"));
            Check("S-13 (C-14) 日志声明“待游戏保存流程落盘”", true, logs.Contains("待游戏保存流程落盘"));
            Check("S-13 (C-14) 日志不含“已保存到磁盘/落盘成功/持久化已验证/已持久化”", false, logs.Contains("已保存到磁盘") || logs.Contains("落盘成功") || logs.Contains("持久化已验证") || logs.Contains("已持久化"));

            LunState memoryState;
            string memoryErr;
            bool memoryReadOk = LunStateCodec.TryDeserialize(memoryJson, out memoryState, out memoryErr);
            Check("S-13 (C-14) 内存 JSON 可被 codec 读回且字段一致", "True|55|3|True", memoryReadOk + "|" + memoryState.Favor + "|" + memoryState.PendingAddictionDelta + "|" + memoryState.LowPotencyFeedbackPending);

            // B-06 Set 抛异常：TrySave=false、RawText 不变、Dirty 保持、内存仍旧 JSON
            bool dirtyMutateOk = svc.TryMutate(token, s => s.Favor = 60, out err);
            string rawBeforeFail = svc.RawText;
            int setBeforeFail = ctx.Backend.SetCalls;
            ctx.Backend.ThrowOnSet = true;
            bool failedSave = svc.TrySave(token, out err);
            ctx.Backend.ThrowOnSet = false;
            Check("S-14 (B-06) 修改 favor=60 后 Set 抛异常 → TrySave=false", "True|False", dirtyMutateOk + "|" + failedSave);
            Check("S-14 (B-06) 异常后 RawText 不变、Dirty 保持 true", "True|True", (svc.RawText == rawBeforeFail) + "|" + svc.IsDirty);
            Check("S-14 (B-06) 异常后内存仍旧 JSON（favor=55 未覆盖为 60）", "True|True", (memoryJson == ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey)) + "|" + (!ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey).Contains("\"favor\":60")));
            Check("S-14 (B-06) Set 尝试次数 +1 且记录错误日志", "True|True", (ctx.Backend.SetCalls == setBeforeFail + 1) + "|" + (ctx.Errors.Count > 0));
            bool retrySave = svc.TrySave(token, out err);
            Check("S-14 (B-06) 恢复后再次 TrySave 成功、Dirty=false", "True|False", retrySave + "|" + svc.IsDirty);

            // 新服务实例从同一 backend 内存读回
            LunStateService svcReload = new LunStateService(
                ctx.Backend,
                () => ctx.Store,
                s => ((GuardFakeStore)s).RunId,
                s => ((GuardFakeStore)s).SlotId,
                ctx.Infos.Add,
                ctx.Warnings.Add,
                ctx.Errors.Add);
            svcReload.OnGameLoadedNormal();
            Check("S-15 新服务实例读回刚写入的 JSON（favor=60、Loaded、非脏）", "Loaded|60|False", svcReload.Status + "|" + ReadServiceState(svcReload).Favor + "|" + svcReload.IsDirty);
            Check("S-15 新服务实例签发新令牌且不与旧服务令牌互通", "True|True", (svcReload.CurrentToken != null) + "|" + (!ReferenceEquals(svcReload.CurrentToken, token)));
        }

        private static void TestServiceSessionIsolationAndShutdown()
        {
            Section("18. 状态服务：令牌失效、换档、新游戏空 runID、停用与重复事件（C-02–C-08、C-12 保存部分、C-13）");

            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-a", SlotId = 1 };
            LunStateService svc = ctx.CreateService();
            svc.OnGameLoadedNormal();
            SaveSessionToken tokenA = svc.CurrentToken;
            string err = null;
            svc.TryMutate(tokenA, s => s.Favor = 11, out err);

            // C-02 无效令牌
            SaveSessionToken forgedGen = new SaveSessionToken(tokenA.Generation + 1, tokenA.RunId, tokenA.SlotId, tokenA.Store);
            string forgedErr = null;
            bool forgedMutate = svc.TryMutate(forgedGen, s => s.Favor = 12, out forgedErr);
            bool forgedSave = svc.TrySave(forgedGen, out forgedErr);
            Check("S-20 空令牌 IsTokenCurrent=false", false, svc.IsTokenCurrent(null));
            Check("S-20 伪造代次令牌 IsTokenCurrent=false、TryMutate/TrySave 被拒", "False|False|False", svc.IsTokenCurrent(forgedGen) + "|" + forgedMutate + "|" + forgedSave);
            Check("S-20 被拒后状态未变、无写入（favor=11、Dirty=true、Set=0）", "11|True|0", ReadServiceState(svc).Favor + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls);

            // C-03 新游戏使旧令牌失效（同时模拟新游戏 store.runID==""）
            ctx.Store = new GuardFakeStore { RunId = "", SlotId = 0 };
            svc.OnNewGameStarted("startType=standard");
            Check("S-21 新游戏后旧令牌 tokenA 失效", false, svc.IsTokenCurrent(tokenA));
            string oldErr = null;
            bool oldMutate = svc.TryMutate(tokenA, s => s.Favor = 12, out oldErr);
            bool oldSave = svc.TrySave(tokenA, out oldErr);
            Check("S-21 旧令牌 TryMutate/TrySave 被拒", "False|False", oldMutate + "|" + oldSave);
            Check("S-21 新游戏状态为默认值（Loaded/favor=0/Dirty=false/新令牌存在）", "Loaded|0|False|True", svc.Status + "|" + ReadServiceState(svc).Favor + "|" + svc.IsDirty + "|" + (svc.CurrentToken != null));
            Check("S-21 新游戏不读取旧数据、不写档（Has=1/Get=0/Set=0）", "1|0|0", ctx.Backend.HasCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.SetCalls);

            // C-08 新游戏空 runID → InitialSave 生成 GUID → 刷新令牌
            SaveSessionToken emptyToken = svc.CurrentToken;
            Check("S-22 新游戏令牌 runID 为空串", "", emptyToken.RunId);
            ctx.Store.RunId = "11111111-2222-3333-4444-555555555555";
            Check("S-22 InitialSave 后旧空令牌 IsTokenCurrent=false", false, svc.IsTokenCurrent(emptyToken));
            bool staleSave = svc.TrySave(emptyToken, out err);
            Check("S-22 旧空令牌 TrySave 被拒（入口先刷新令牌导致旧令牌失效）且 Set=0", "False|0", staleSave + "|" + ctx.Backend.SetCalls);
            SaveSessionToken refreshed = svc.CurrentToken;
            Check("S-22 刷新后 CurrentToken 绑定 GUID 且代次大于旧令牌", "True|True", (refreshed != null && refreshed.RunId == ctx.Store.RunId) + "|" + (refreshed.Generation > emptyToken.Generation));
            bool refreshedSave = svc.TrySave(refreshed, out err);
            Check("S-22 新令牌 TrySave 成功、Dirty=false、写入默认状态（favor=0）", "True|False|0", refreshedSave + "|" + svc.IsDirty + "|" + ReadServiceState(svc).Favor);
            Check("S-22 写入内容为默认状态 JSON（不含旧会话 favor=11）", "True|False", ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey).Contains("\"favor\":0") + "|" + ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey).Contains("\"favor\":11"));

            // C-04 换档：另一 store（不同引用 + 不同 runID），后端已有 favor=77 的合法数据
            LunState otherState = new LunState { Favor = 77 };
            string otherJson;
            string otherErr;
            LunStateCodec.TrySerialize(otherState, out otherJson, out otherErr);
            ctx.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, otherJson);
            int setBeforeSwitch = ctx.Backend.SetCalls;
            ctx.Store = new GuardFakeStore { RunId = "run-b", SlotId = 2 };
            svc.OnGameLoadedNormal();
            Check("S-23 换档后旧令牌 tokenA / 刷新令牌均失效", "False|False", svc.IsTokenCurrent(tokenA) + "|" + svc.IsTokenCurrent(refreshed));
            string switchErr = null;
            bool switchMutate = svc.TryMutate(tokenA, s => s.Favor = 1, out switchErr);
            bool switchSave = svc.TrySave(refreshed, out switchErr);
            Check("S-23 换档后旧令牌 TryMutate/TrySave 均被拒、无新写入", "False|False|True", switchMutate + "|" + switchSave + "|" + (ctx.Backend.SetCalls == setBeforeSwitch));
            Check("S-23 旧令牌拒绝原因含会话令牌无效、状态未变（favor=77、Dirty=false）", "True|77|False", switchErr.Contains("会话令牌无效") + "|" + ReadServiceState(svc).Favor + "|" + svc.IsDirty);
            Check("S-23 换档新会话状态来自新 store 数据、新令牌有效", "Loaded|77|True", svc.Status + "|" + ReadServiceState(svc).Favor + "|" + svc.IsTokenCurrent(svc.CurrentToken));

            // C-05 延迟旧回调（携带旧令牌）写入新档被拒
            string delayedErr = null;
            bool delayedMutate = svc.TryMutate(tokenA, s => s.Favor = 999, out delayedErr);
            bool delayedSave = svc.TrySave(tokenA, out delayedErr);
            Check("S-24 延迟旧回调 TryMutate/TrySave 被拒", "False|False", delayedMutate + "|" + delayedSave);
            Check("S-24 新会话状态与存储完全未受影响（favor=77、Set 计数不变）", "77|True", ReadServiceState(svc).Favor + "|" + (ctx.Backend.SetCalls == setBeforeSwitch));
            Check("S-24 拒绝有警告日志（含会话令牌无效）", true, ctx.Warnings.Count > 0 && ctx.AllLogs().Contains("会话令牌无效"));

            // C-06 Shutdown（OnDisable）：令牌失效、不自动保存、幂等
            int setBeforeShutdown = ctx.Backend.SetCalls;
            svc.Shutdown();
            Check("S-25 Shutdown 后 CurrentToken=null、IsActive=false、Status=NotLoaded、State=null", "True|False|NotLoaded|True", (svc.CurrentToken == null) + "|" + svc.IsActive + "|" + svc.Status + "|" + (ReadServiceState(svc) == null));
            string shutErr = null;
            bool shutSave = svc.TrySave(tokenA, out shutErr);
            bool shutMutate = svc.TryMutate(tokenA, s => s.Favor = 1, out shutErr);
            Check("S-25 Shutdown 后旧令牌 IsTokenCurrent/TrySave/TryMutate 全拒绝", "False|False|False", svc.IsTokenCurrent(tokenA) + "|" + shutSave + "|" + shutMutate);
            Check("S-25 Shutdown 不自动保存（Set 计数不变）", setBeforeShutdown, ctx.Backend.SetCalls);
            svc.Shutdown();
            Check("S-25 重复 Shutdown 幂等（无令牌、无写入）", "True|" + setBeforeShutdown, (svc.CurrentToken == null) + "|" + ctx.Backend.SetCalls);
            int hasBefore = ctx.Backend.HasCalls;
            int getBefore = ctx.Backend.GetCalls;
            svc.OnGameLoadedNormal();
            svc.OnNewGameStarted("x");
            Check("S-25 停用后生命周期通知被忽略（不建会话、不读写、状态仍 null）", "True|True|True|True", (svc.CurrentToken == null) + "|" + (ReadServiceState(svc) == null) + "|" + (ctx.Backend.HasCalls == hasBefore) + "|" + (ctx.Backend.GetCalls == getBefore));

            // C-13 回主菜单 ResetData 场景 + 重复生命周期事件
            ServiceContext ctx2 = new ServiceContext();
            ctx2.Store = new GuardFakeStore { RunId = "run-m", SlotId = 1 };
            LunStateService svc2 = ctx2.CreateService();
            svc2.OnGameLoadedNormal();
            SaveSessionToken tokenM = svc2.CurrentToken;
            ctx2.Store = null;
            string menuErr = null;
            bool menuSave = svc2.TrySave(tokenM, out menuErr);
            Check("S-26 回主菜单 store=null：旧令牌失效、TrySave 拒绝、无写入", "False|False|0", svc2.IsTokenCurrent(tokenM) + "|" + menuSave + "|" + ctx2.Backend.SetCalls);
            ctx2.Store = new GuardFakeStore { RunId = "run-m", SlotId = 1 };
            svc2.OnGameLoadedNormal();
            Check("S-26 重进相同 runID/slot 的新 store：旧令牌失效、新令牌有效", "False|True", svc2.IsTokenCurrent(tokenM) + "|" + svc2.IsTokenCurrent(svc2.CurrentToken));

            int setBeforeRepeat = ctx2.Backend.SetCalls;
            svc2.OnGameLoadedNormal();
            svc2.OnGameLoadedNormal();
            Check("S-27 重复 OnGameLoadedNormal：状态正确、不写档、每次令牌更新", "Loaded|0|False|True|True", svc2.Status + "|" + ReadServiceState(svc2).Favor + "|" + svc2.IsDirty + "|" + (ctx2.Backend.SetCalls == setBeforeRepeat) + "|" + (svc2.CurrentToken != null));
            SaveSessionToken firstNewGameToken = svc2.CurrentToken;
            svc2.OnNewGameStarted("again");
            Check("S-27 重复 OnNewGameStarted：旧令牌失效、新令牌代次更大、状态默认、不写档", "False|True|0|True", svc2.IsTokenCurrent(firstNewGameToken) + "|" + (svc2.CurrentToken.Generation > firstNewGameToken.Generation) + "|" + ReadServiceState(svc2).Favor + "|" + (ctx2.Backend.SetCalls == setBeforeRepeat));
        }

        private static void TestServiceModIsolationSimulation()
        {
            Section("19. MOD 存档命名空间隔离模拟（D-01–D-03，离线模拟 ModHelper 的 modId:key 语义；真实机制待 M1-C）");

            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-iso", SlotId = 1 };
            LunState ours = new LunState { Favor = 33, Exposure = 2.5 };
            string oursJson;
            string oursErr;
            LunStateCodec.TrySerialize(ours, out oursJson, out oursErr);
            string otherModJson = "{\"schema\":1,\"favor\":99,\"lowPotencyFeedbackPending\":true}";
            string sameNsOtherKey = "{\"unrelated\":true}";

            ctx.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, oursJson);
            ctx.Backend.Seed("other_mod", LunStateService.StateKey, otherModJson);
            ctx.Backend.Seed(LunStateService.ModDataNamespace, "other_key_v1", sameNsOtherKey);

            LunStateService svc = ctx.CreateService();
            svc.OnGameLoadedNormal();
            Check("S-30 (D-01/D-02) 只读取本 MOD 命名空间+键的数据（favor=33，而非另一 MOD 的 99）", "Loaded|33", svc.Status + "|" + ReadServiceState(svc).Favor);
            Check("S-30 (D-01) 另一 MOD 同名键/另一键内容未被读档修改", "True|True|True", (ctx.Backend.MemoryGet("other_mod", LunStateService.StateKey) == otherModJson) + "|" + (ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, "other_key_v1") == sameNsOtherKey) + "|" + (ctx.Backend.SetCalls == 0));

            string err = null;
            bool mutOk = svc.TryMutate(svc.CurrentToken, s => s.Favor = 44, out err);
            bool saveOk = svc.TrySave(svc.CurrentToken, out err);
            Check("S-31 (D-01/D-03) 本 MOD 修改保存成功且只写 plot_expansion_lun:lun_state_v1", "True|True|True|True", mutOk + "|" + saveOk + "|" + ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey).Contains("\"favor\":44") + "|" + (ctx.Backend.SetCalls == 1));
            Check("S-31 (D-01/D-02) 另一 MOD 同名键（含相同 schema/favor 字段名）保持原样", true, ctx.Backend.MemoryGet("other_mod", LunStateService.StateKey) == otherModJson);
            Check("S-31 (D-03) 本 MOD 命名空间下其他 key 保持原样", true, ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, "other_key_v1") == sameNsOtherKey);

            LunState otherState;
            string otherReadErr;
            bool otherReadOk = LunStateCodec.TryDeserialize(otherModJson, out otherState, out otherReadErr);
            Check("S-31 (D-02) 另一 MOD JSON 同名字段可独立读回（favor=99，不受本 MOD favor=44 影响）", "True|99", otherReadOk + "|" + otherState.Favor);
        }

        private static void TestServiceStateEncapsulation()
        {
            Section("20. 状态封装修订：不公开暴露正式状态对象，修改只能经 TryMutate（公开 API 核查 + 副本隔离）");

            Type serviceType = typeof(LunStateService);
            PropertyInfo[] publicProps = serviceType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            bool hasStateProperty = false;
            string propSummary = "";
            foreach (PropertyInfo prop in publicProps)
            {
                propSummary += prop.Name + ":" + prop.PropertyType.Name + ",";
                if (string.Equals(prop.Name, "State", StringComparison.Ordinal)
                    || prop.PropertyType == typeof(LunState)
                    || typeof(LunState).IsAssignableFrom(prop.PropertyType))
                {
                    hasStateProperty = true;
                }
            }

            Check("S-40 公开属性不含 State、无任何公开属性返回 LunState（公开属性：" + propSummary + "）", false, hasStateProperty);

            FieldInfo[] publicFields = serviceType.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            bool hasStateField = false;
            foreach (FieldInfo field in publicFields)
            {
                if (string.Equals(field.Name, "state", StringComparison.OrdinalIgnoreCase)
                    || field.FieldType == typeof(LunState)
                    || typeof(LunState).IsAssignableFrom(field.FieldType))
                {
                    hasStateField = true;
                }
            }

            Check("S-40 公开字段不含 state/State 或 LunState 类型", false, hasStateField);

            MethodInfo[] declaredPublicMethods = serviceType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            bool hasLunStateReturn = false;
            string returnSummary = "";
            foreach (MethodInfo method in declaredPublicMethods)
            {
                if (method.ReturnType == typeof(LunState) || typeof(LunState).IsAssignableFrom(method.ReturnType))
                {
                    hasLunStateReturn = true;
                    returnSummary += method.Name + ",";
                }
            }

            Check("S-40 无公开方法直接返回 LunState 对象", "False|", hasLunStateReturn + "|" + returnSummary);

            MethodInfo copyMethod = serviceType.GetMethod("TryCopyState", BindingFlags.Public | BindingFlags.Instance);
            ParameterInfo[] copyParams = copyMethod != null ? copyMethod.GetParameters() : new ParameterInfo[0];
            bool copyUsesOutCopy = copyParams.Length == 3
                && copyParams[1].IsOut
                && copyParams[1].ParameterType == typeof(LunState).MakeByRefType();
            Check("S-40 TryCopyState 以 out 副本方式提供受控读取（非公开属性）", true, copyUsesOutCopy);

            bool tokenCarriesState = false;
            foreach (PropertyInfo prop in typeof(SaveSessionToken).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                if (prop.PropertyType == typeof(LunState) || typeof(LunState).IsAssignableFrom(prop.PropertyType))
                {
                    tokenCarriesState = true;
                }
            }

            foreach (FieldInfo field in typeof(SaveSessionToken).GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                if (field.FieldType == typeof(LunState) || typeof(LunState).IsAssignableFrom(field.FieldType))
                {
                    tokenCarriesState = true;
                }
            }

            Check("S-40 SaveSessionToken 不携带 LunState 引用", false, tokenCarriesState);

            bool codecExposesStateMember = false;
            foreach (PropertyInfo prop in typeof(LunStateCodec).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                if (prop.PropertyType == typeof(LunState) || typeof(LunState).IsAssignableFrom(prop.PropertyType))
                {
                    codecExposesStateMember = true;
                }
            }

            foreach (FieldInfo field in typeof(LunStateCodec).GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                if (field.FieldType == typeof(LunState) || typeof(LunState).IsAssignableFrom(field.FieldType))
                {
                    codecExposesStateMember = true;
                }
            }

            Check("S-40 LunStateCodec 无持有/返回正式状态的公开属性或字段", false, codecExposesStateMember);

            // 行为核查：只能取得独立副本；改副本不影响正式状态
            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-encap", SlotId = 1 };
            LunStateService svc = ctx.CreateService();
            svc.OnGameLoadedNormal();
            SaveSessionToken token = svc.CurrentToken;
            string err = null;
            bool seedMutate = svc.TryMutate(token, s =>
            {
                s.Favor = 20;
                s.Exposure = 3.5;
                s.Visit = new VisitSnapshot
                {
                    Day = 2,
                    Kind = "buy",
                    Phase = "buy",
                    ReductionItemIds = new List<string> { "black_injector" }
                };
                s.Opps[1].State = OpportunityStates.Open;
                s.Opps[1].Day = 2;
            }, out err);

            LunState copy1;
            bool copy1Ok = svc.TryCopyState(token, out copy1, out err);
            copy1.Favor = 100;
            copy1.Exposure = 30.0;
            copy1.LowPotencyFeedbackPending = true;
            copy1.Visit.Kind = "tampered";
            copy1.Visit.ReductionItemIds.Clear();
            copy1.Visit.ReductionItemIds.Add("tampered");
            copy1.Opps[1].State = OpportunityStates.Done;
            copy1.Opps[1].Day = 99;

            LunState copy2;
            bool copy2Ok = svc.TryCopyState(token, out copy2, out err);
            Check("S-41 修改副本不影响正式状态（favor/exposure/visit/opps）", "True|True|20|3.5|False|buy|black_injector|open|2",
                seedMutate + "|" + (copy1Ok && copy2Ok) + "|" + copy2.Favor + "|" + Fmt(copy2.Exposure) + "|" + copy2.LowPotencyFeedbackPending
                + "|" + copy2.Visit.Kind + "|" + string.Join(",", copy2.Visit.ReductionItemIds) + "|" + copy2.Opps[1].State + "|" + copy2.Opps[1].Day);
            Check("S-41 修改副本不触发脏标记/不写存储（Dirty=true、Set=0）", "True|0", svc.IsDirty + "|" + ctx.Backend.SetCalls);

            string rejectErr = null;
            bool staleCopyOk = svc.TryCopyState(null, out copy2, out rejectErr);
            Check("S-42 无有效令牌无法取得副本（防止绕过令牌读取/修改正式状态）", "False|True|True",
                staleCopyOk + "|" + (copy2 == null) + "|" + (!string.IsNullOrEmpty(rejectErr)));

            bool lockedCopyRejected = true;
            bool lockedMutateRejected = true;
            string lockErr = null;
            ServiceContext badCtx = new ServiceContext();
            badCtx.Store = new GuardFakeStore { RunId = "run-encap-bad", SlotId = 2 };
            badCtx.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, "{\"favor\":101}");
            LunStateService badSvc = badCtx.CreateService();
            badSvc.OnGameLoadedNormal();
            LunState badCopy;
            lockedCopyRejected = !badSvc.TryCopyState(badSvc.CurrentToken, out badCopy, out lockErr) && badCopy == null;
            lockedMutateRejected = !badSvc.TryMutate(badSvc.CurrentToken, s => s.Favor = 1, out lockErr);
            Check("S-42 坏档锁定后无法经副本/修改取得或触碰正式状态", "True|True|True",
                lockedCopyRejected + "|" + lockedMutateRejected + "|" + (ReadServiceState(badSvc) == null));
        }

        private static void TestServiceMutateReferenceLeak()
        {
            Section("21. TryMutate 提交副本隔离：委托保存的 working 引用及其嵌套对象/集合不能影响正式状态");

            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = "run-leak", SlotId = 1 };
            LunStateService svc = ctx.CreateService();
            svc.OnGameLoadedNormal();
            SaveSessionToken token = svc.CurrentToken;
            string err = null;

            LunState leakedWorking = null;
            VisitSnapshot leakedVisit = null;
            Opportunity[] leakedOpps = null;
            Opportunity leakedOpp = null;
            List<StashDelivery> leakedStash = null;
            PendingReport leakedPending = null;
            bool mutateOk = svc.TryMutate(token, s =>
            {
                s.Favor = 20;
                s.Exposure = 4.5;
                s.PendingAddictionDelta = 2;
                s.Visit = new VisitSnapshot
                {
                    Day = 3,
                    Kind = "buy",
                    Phase = "buy",
                    ReductionItemIds = new List<string> { "black_injector" }
                };
                s.Opps[0].State = OpportunityStates.Open;
                s.Opps[0].Day = 3;
                s.PendingReport = new PendingReport { OppId = 1, Weekday = 5 };
                s.StashDeliveries.Add(new StashDelivery { Kind = "L3", DeliverDay = 4, PoolVersion = 1, Seed = 7 });
                leakedWorking = s;
                leakedVisit = s.Visit;
                leakedOpps = s.Opps;
                leakedOpp = s.Opps[0];
                leakedStash = s.StashDeliveries;
                leakedPending = s.PendingReport;
            }, out err);

            LunState afterCommit;
            bool afterCommitOk = svc.TryCopyState(token, out afterCommit, out err);
            Check("S-50 TryMutate 成功提交并可经 TryCopyState 读回（favor=20、exposure=4.5、visit=buy、opp0=open/3、pending=1/5、stash=1、delta=2、Dirty=true、Set=0）",
                "True|True|20|4.5|buy|3|black_injector|open|3|1|5|1|2|True|0",
                mutateOk + "|" + afterCommitOk + "|" + afterCommit.Favor + "|" + Fmt(afterCommit.Exposure) + "|" + afterCommit.Visit.Kind + "|" + afterCommit.Visit.Day + "|" + JoinIds(afterCommit) + "|" + afterCommit.Opps[0].State + "|" + afterCommit.Opps[0].Day + "|" + afterCommit.PendingReport.OppId + "|" + afterCommit.PendingReport.Weekday + "|" + afterCommit.StashDeliveries.Count + "|" + afterCommit.PendingAddictionDelta + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls);

            // 通过保存下来的 working 引用及其嵌套对象/集合引用继续篡改。
            leakedWorking.Favor = 100;
            leakedWorking.Exposure = 29.5;
            leakedWorking.PendingAddictionDelta = 3;
            leakedWorking.LowPotencyFeedbackPending = true;
            leakedWorking.Phase = LunPhases.Post;
            leakedWorking.Line = LunLines.Grey;
            leakedVisit.Day = 99;
            leakedVisit.Kind = "tampered";
            leakedVisit.Phase = "tampered";
            leakedVisit.ReductionItemIds.Clear();
            leakedVisit.ReductionItemIds.Add("tampered");
            leakedVisit.ReductionItemIds.Add("tampered");
            leakedOpp.State = OpportunityStates.Done;
            leakedOpp.Day = 88;
            leakedOpps[1].State = OpportunityStates.Missed;
            leakedOpps[1].Day = 77;
            leakedOpps[0] = new Opportunity { State = OpportunityStates.Done, Day = 55 };
            leakedStash.Clear();
            leakedStash.Add(new StashDelivery { Kind = "tampered", DeliverDay = 99, PoolVersion = 2, Seed = 0 });
            leakedPending.OppId = 6;
            leakedPending.Weekday = 1;

            LunState afterLeakEdit;
            bool afterLeakOk = svc.TryCopyState(token, out afterLeakEdit, out err);
            Check("S-51 修改保存的 working/Visit/Opps/Opp/Stash/PendingReport 引用后正式状态完全不变",
                "True|20|4.5|pre|False|buy|3|buy|black_injector|6|open|3|locked|0|1|5|1|L3|4|1|7|2",
                afterLeakOk + "|" + afterLeakEdit.Favor + "|" + Fmt(afterLeakEdit.Exposure) + "|" + afterLeakEdit.Phase + "|" + afterLeakEdit.LowPotencyFeedbackPending
                + "|" + afterLeakEdit.Visit.Kind + "|" + afterLeakEdit.Visit.Day + "|" + afterLeakEdit.Visit.Phase + "|" + JoinIds(afterLeakEdit)
                + "|" + afterLeakEdit.Opps.Length + "|" + afterLeakEdit.Opps[0].State + "|" + afterLeakEdit.Opps[0].Day
                + "|" + afterLeakEdit.Opps[1].State + "|" + afterLeakEdit.Opps[1].Day
                + "|" + afterLeakEdit.PendingReport.OppId + "|" + afterLeakEdit.PendingReport.Weekday
                + "|" + afterLeakEdit.StashDeliveries.Count + "|" + afterLeakEdit.StashDeliveries[0].Kind + "|" + afterLeakEdit.StashDeliveries[0].DeliverDay
                + "|" + afterLeakEdit.StashDeliveries[0].PoolVersion + "|" + afterLeakEdit.StashDeliveries[0].Seed + "|" + afterLeakEdit.PendingAddictionDelta);
            Check("S-51 修改泄漏引用后 Dirty 保持 true、存储写入次数保持 0", "True|0", svc.IsDirty + "|" + ctx.Backend.SetCalls);

            bool saveOk = svc.TrySave(token, out err);
            string storedJson = ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey);
            LunState storedState = null;
            string storedReadErr = null;
            bool storedReadOk = storedJson != null && LunStateCodec.TryDeserialize(storedJson, out storedState, out storedReadErr);
            Check("S-52 TrySave 写入的是提交对象内容（favor=20、exposure=4.5、visit=buy、opp0=open、stash=L3、Dirty=false、Set=1）",
                "True|True|20|4.5|buy|black_injector|open|1|L3|False|1",
                saveOk + "|" + storedReadOk + "|" + storedState.Favor + "|" + Fmt(storedState.Exposure) + "|" + storedState.Visit.Kind + "|" + JoinIds(storedState)
                + "|" + storedState.Opps[0].State + "|" + storedState.StashDeliveries.Count + "|" + storedState.StashDeliveries[0].Kind + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls);

            // 失败回滚路径：委托保存 working 引用后校验失败，之后修改该引用也不影响正式状态与存储。
            string failErr = null;
            LunState failedWorking = null;
            bool failMutate = svc.TryMutate(token, s =>
            {
                s.Favor = 101;
                failedWorking = s;
            }, out failErr);
            failedWorking.Favor = 5;
            failedWorking.Exposure = 1.0;
            failedWorking.Visit = new VisitSnapshot { Day = 1, Kind = "tampered" };
            LunState afterFail;
            bool afterFailOk = svc.TryCopyState(token, out afterFail, out err);
            string storedAfterFail = ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.StateKey);
            Check("S-53 校验失败回滚后修改失败 working 引用不影响正式状态/存储（favor=20、visit=buy、Dirty=false、Set 仍为 1、原文不变）",
                "False|True|True|20|buy|False|1|True",
                failMutate + "|" + afterFailOk + "|" + (!string.IsNullOrEmpty(failErr)) + "|" + afterFail.Favor + "|" + afterFail.Visit.Kind + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls + "|" + (storedAfterFail == storedJson));
        }

        private static void TestServiceMutateReentrancyAndLifecycleGuards()
        {
            Section("22. TryMutate 提交前复核：委托内生命周期变化/停用/嵌套重入不得覆盖当前有效状态");

            // A. mutate 委托内调用 OnNewGameStarted
            ServiceContext ctxA = new ServiceContext();
            ctxA.Store = new GuardFakeStore { RunId = "run-rl-a", SlotId = 1 };
            LunStateService svcA = ctxA.CreateService();
            svcA.OnGameLoadedNormal();
            SaveSessionToken oldTokenA = svcA.CurrentToken;
            string errA = null;
            bool outerA = svcA.TryMutate(oldTokenA, s =>
            {
                s.Favor = 20;
                svcA.OnNewGameStarted("reenter");
            }, out errA);
            SaveSessionToken newTokenA = svcA.CurrentToken;
            LunState stateA = ReadServiceState(svcA);
            Check("S-60 委托内 OnNewGameStarted：外层拒绝、旧令牌失效、新令牌有效、新游戏默认状态保留、Dirty=false、Set=0",
                "False|False|True|True|Loaded|0|False|0|True",
                outerA + "|" + svcA.IsTokenCurrent(oldTokenA) + "|" + (newTokenA != null) + "|" + svcA.IsTokenCurrent(newTokenA)
                + "|" + svcA.Status + "|" + stateA.Favor + "|" + svcA.IsDirty + "|" + ctxA.Backend.SetCalls
                + "|" + (errA != null && errA.Contains("提交前复核失败") && errA.Contains("原会话令牌已失效")));

            // B. mutate 委托内调用 OnGameLoadedNormal
            ServiceContext ctxB = new ServiceContext();
            string seedB;
            string seedBErr;
            bool seedBOk = LunStateCodec.TrySerialize(new LunState { Favor = 55, Exposure = 2.5 }, out seedB, out seedBErr);
            ctxB.Backend.Seed(LunStateService.ModDataNamespace, LunStateService.StateKey, seedB);
            ctxB.Store = new GuardFakeStore { RunId = "run-rl-b", SlotId = 2 };
            LunStateService svcB = ctxB.CreateService();
            svcB.OnGameLoadedNormal();
            SaveSessionToken oldTokenB = svcB.CurrentToken;
            string errB = null;
            bool outerB = svcB.TryMutate(oldTokenB, s =>
            {
                s.Favor = 20;
                svcB.OnGameLoadedNormal();
            }, out errB);
            SaveSessionToken newTokenB = svcB.CurrentToken;
            LunState stateB = ReadServiceState(svcB);
            Check("S-61 委托内 OnGameLoadedNormal：外层拒绝、旧令牌失效、新令牌有效、新读档状态保留、Dirty=false、Set=0",
                "True|False|False|True|Loaded|55|False|0|True",
                seedBOk + "|" + outerB + "|" + svcB.IsTokenCurrent(oldTokenB) + "|" + (newTokenB != null && svcB.IsTokenCurrent(newTokenB))
                + "|" + svcB.Status + "|" + stateB.Favor + "|" + svcB.IsDirty + "|" + ctxB.Backend.SetCalls
                + "|" + (errB != null && errB.Contains("提交前复核失败") && errB.Contains("原会话令牌已失效")));

            // C. mutate 委托内调用 Shutdown
            ServiceContext ctxC = new ServiceContext();
            ctxC.Store = new GuardFakeStore { RunId = "run-rl-c", SlotId = 3 };
            LunStateService svcC = ctxC.CreateService();
            svcC.OnGameLoadedNormal();
            SaveSessionToken oldTokenC = svcC.CurrentToken;
            string errC = null;
            bool outerC = svcC.TryMutate(oldTokenC, s =>
            {
                s.Favor = 20;
                svcC.Shutdown();
            }, out errC);
            Check("S-62 委托内 Shutdown：外层拒绝、服务保持停用、状态不可读、无存储写入",
                "False|False|NotLoaded|False|True|0|True|True",
                outerC + "|" + svcC.IsActive + "|" + svcC.Status + "|" + svcC.IsDirty + "|" + (svcC.CurrentToken == null)
                + "|" + ctxC.Backend.SetCalls + "|" + (ReadServiceState(svcC) == null)
                + "|" + (errC != null && errC.Contains("提交前复核失败") && errC.Contains("服务已停用")));

            // D. mutate 委托内嵌套调用 TryMutate（内层成功提交）
            ServiceContext ctxD = new ServiceContext();
            ctxD.Store = new GuardFakeStore { RunId = "run-rl-d", SlotId = 4 };
            LunStateService svcD = ctxD.CreateService();
            svcD.OnGameLoadedNormal();
            SaveSessionToken tokenD = svcD.CurrentToken;
            string innerErrD = null;
            bool innerOkD = false;
            string outerErrD = null;
            bool outerD = svcD.TryMutate(tokenD, s =>
            {
                s.Favor = 10;
                innerOkD = svcD.TryMutate(tokenD, inner => inner.Favor = 30, out innerErrD);
            }, out outerErrD);
            LunState stateD = ReadServiceState(svcD);
            Check("S-63 委托内嵌套 TryMutate：内层成功提交 favor=30，外层旧副本被拒、不覆盖内层、Dirty=true、Set=0",
                "True|False|30|True|0|True|True",
                innerOkD + "|" + outerD + "|" + stateD.Favor + "|" + svcD.IsDirty + "|" + ctxD.Backend.SetCalls
                + "|" + (outerErrD != null && outerErrD.Contains("提交前复核失败") && outerErrD.Contains("正式状态已被其他操作替换"))
                + "|" + (innerErrD == null));

            // D2. 嵌套 TryMutate 内层失败（未替换正式状态）：外层可继续正常提交
            ServiceContext ctxD2 = new ServiceContext();
            ctxD2.Store = new GuardFakeStore { RunId = "run-rl-d2", SlotId = 5 };
            LunStateService svcD2 = ctxD2.CreateService();
            svcD2.OnGameLoadedNormal();
            SaveSessionToken tokenD2 = svcD2.CurrentToken;
            string innerErrD2 = null;
            bool innerFailD2 = true;
            string outerErrD2 = null;
            bool outerD2 = svcD2.TryMutate(tokenD2, s =>
            {
                s.Favor = 40;
                innerFailD2 = svcD2.TryMutate(tokenD2, inner => inner.Favor = 101, out innerErrD2);
            }, out outerErrD2);
            LunState stateD2 = ReadServiceState(svcD2);
            Check("S-64 委托内嵌套 TryMutate 内层校验失败未替换状态：外层复核通过并提交 favor=40、Dirty=true、Set=0",
                "False|True|40|True|0|True",
                innerFailD2 + "|" + outerD2 + "|" + stateD2.Favor + "|" + svcD2.IsDirty + "|" + ctxD2.Backend.SetCalls
                + "|" + (outerErrD2 == null && !string.IsNullOrEmpty(innerErrD2)));

            // E. 正常 TryMutate 仍成功
            ServiceContext ctxE = new ServiceContext();
            ctxE.Store = new GuardFakeStore { RunId = "run-rl-e", SlotId = 6 };
            LunStateService svcE = ctxE.CreateService();
            svcE.OnGameLoadedNormal();
            string errE = null;
            bool okE = svcE.TryMutate(svcE.CurrentToken, s => s.Favor = 42, out errE);
            LunState stateE = ReadServiceState(svcE);
            Check("S-65 正常 TryMutate 复核通过并成功提交（favor=42、Dirty=true、Set=0、无错误）",
                "True|42|True|0|True",
                okE + "|" + stateE.Favor + "|" + svcE.IsDirty + "|" + ctxE.Backend.SetCalls + "|" + (errE == null));
        }

        private static LunState ReadServiceState(LunStateService service)
        {
            if (service == null)
            {
                return null;
            }

            SaveSessionToken token = service.CurrentToken;
            if (token == null)
            {
                return null;
            }

            LunState copy;
            string error;
            return service.TryCopyState(token, out copy, out error) ? copy : null;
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
