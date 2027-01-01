using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    /// <summary>
    /// M1-A rev2 离线单元测试：数据模型默认值 + 纯函数规则边界（含 2026-12-24 成瘾与每日 tick 修订）。
    /// 零外部测试框架；每条断言打印输入/期望/实际，失败时退出码为 1。
    /// </summary>
    internal static partial class Program
    {
        private static int passCount;
        private static int failCount;
        private static readonly List<string> Failures = new List<string>();

        private const string PinkId = "item_pink_alt_injector";
        private const string SanapusId = "item_black_injector";
        private const string LiquidNomoreId = "liquid_nomore";

        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--read-week") return ReadWeek();
            if (args.Length == 1 && args[0] == "--replay-cut62") return ReplayCut62();
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Console.WriteLine("Plot Expansion · M1-A rev2 + M1-B-1/2/3 + M1-C-1 + M1-C-2 F9 + M2 来访回归（离线）");
            Console.WriteLine("被测源码：Core/LunVisit.cs、src/PlotExpansion/Core/LunState.cs、Core/LunRules.cs、Core/LunStateCodec.cs、Core/SaveSessionGuard.cs、Core/PanelActionConfirm.cs、Core/TestModeGate.cs、LunStateService.cs、DebugPanel.cs（M1-C-2 模拟游戏接口）");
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
            TestServiceForceReset();
            TestPanelActionConfirmState();
            TestDirtyRereadMemorySemantics();
            TestTestModeGate();
            TestPanelSessionTransition();
            TestLunVisit();
            TestSchedule();
            TestWeekly();
            TestOffers();
            TestReports();
            TestServiceLab();
            TestPeaceLab();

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
            Check("tick：灰线 post day=26 frozenUntilDay=0 exposure=5 → 涨", true, LunRules.ApplyDailyExposureTick(tick, 26));
            Check("tick：涨后 exposure=7", 7.0, tick.Exposure);
            Check("tick：处理后水位 lastExposureTickDay=1", 26, tick.LastExposureTickDay);
            Check("tick：同一天再次调用 day=26 → 拒绝", false, LunRules.ApplyDailyExposureTick(tick, 26));
            Check("tick：同日重复调用后 exposure 仍 7（不重复涨）", 7.0, tick.Exposure);
            Check("tick：同日重复调用后水位仍 26", 26, tick.LastExposureTickDay);
            Check("tick：跨日 day=27 正常涨", true, LunRules.ApplyDailyExposureTick(tick, 27));
            Check("tick：day=27 后 exposure=9", 9.0, tick.Exposure);
            Check("tick：day=27 后水位=27", 27, tick.LastExposureTickDay);

            // ── 冻结日与解冻 ──
            var frozen = GreyPost(9, 5.0);
            frozen.FrozenUntilDay = 35;
            Check("tick：冻结日 day=35（= frozenUntilDay）不涨", false, LunRules.ApplyDailyExposureTick(frozen, 35));
            Check("tick：冻结日 exposure 保持 5", 5.0, frozen.Exposure);
            Check("tick：冻结日处理也推进水位到 35", 35, frozen.LastExposureTickDay);
            Check("tick：冻结日同日重复 day=35 → 拒绝", false, LunRules.ApplyDailyExposureTick(frozen, 35));
            Check("tick：冻结日日期回拨 day=34 → 拒绝", false, LunRules.ApplyDailyExposureTick(frozen, 34));
            Check("tick：冻结日回拨后水位仍 35", 35, frozen.LastExposureTickDay);
            Check("tick：解冻后 day=36 恢复涨", true, LunRules.ApplyDailyExposureTick(frozen, 36));
            Check("tick：解冻后 exposure=7", 7.0, frozen.Exposure);
            Check("tick：解冻后水位=36", 36, frozen.LastExposureTickDay);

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
            Check("tick：tier=2(rate=1.5) day=28 exposure=10 → 涨", true, LunRules.ApplyDailyExposureTick(half, 28));
            Check("tick：tier=2 涨后 exposure=11.5", 11.5, half.Exposure);
            Check("tick：tier=2 水位=28", 28, half.LastExposureTickDay);

            var capped = GreyPost(9, 29.0); // rate 2
            Check("tick：exposure=29, rate=2 → 涨至 30 封顶", true, LunRules.ApplyDailyExposureTick(capped, 26));
            Check("tick：封顶后 exposure=30", 30.0, capped.Exposure);
            Check("tick：封顶当日水位=26", 26, capped.LastExposureTickDay);
            Check("tick：已达 30 后 day=27 不涨", false, LunRules.ApplyDailyExposureTick(capped, 27));
            Check("tick：已达 30 后 exposure 仍 30", 30.0, capped.Exposure);
            Check("tick：已达 30 后水位仍推进到 27", 27, capped.LastExposureTickDay);

            var alreadyMax = GreyPost(12, 30.0);
            Check("tick：初始 exposure=30 day=26 不涨", false, LunRules.ApplyDailyExposureTick(alreadyMax, 26));
            Check("tick：初始 exposure=30 水位推进到 26", 26, alreadyMax.LastExposureTickDay);
            Check("tick：初始 exposure=30 保持 30", 30.0, alreadyMax.Exposure);

            // ── 日期回拨 / 跳日 / 非法 day / 旧档默认 ──
            var rollback = GreyPost(9, 5.0);
            Check("tick：day=30 首次 → 涨至 7", true, LunRules.ApplyDailyExposureTick(rollback, 30));
            Check("tick：day=30 后 exposure=7", 7.0, rollback.Exposure);
            Check("tick：日期回拨 day=29 → 拒绝", false, LunRules.ApplyDailyExposureTick(rollback, 29));
            Check("tick：回拨后 exposure 仍 7", 7.0, rollback.Exposure);
            Check("tick：回拨后水位仍 30", 30, rollback.LastExposureTickDay);
            Check("tick：再次 day=30（同日）→ 拒绝", false, LunRules.ApplyDailyExposureTick(rollback, 30));
            Check("tick：day=31 恢复涨", true, LunRules.ApplyDailyExposureTick(rollback, 31));
            Check("tick：day=31 后 exposure=9、水位=31", "9.0/31", Fmt(rollback.Exposure) + "/" + rollback.LastExposureTickDay);

            var jump = GreyPost(9, 5.0);
            Check("tick 跳日：day=30 首次执行 → 7", true, LunRules.ApplyDailyExposureTick(jump, 30));
            Check("tick 跳日：day=30 → day=33 只执行一次（+2 而非 +6）", true, LunRules.ApplyDailyExposureTick(jump, 33));
            Check("tick 跳日：跳日后 exposure=9（不补算 31/32）", 9.0, jump.Exposure);
            Check("tick 跳日：跳日后水位=33", 33, jump.LastExposureTickDay);
            Check("tick 跳日：同日 day=33 再调用拒绝", false, LunRules.ApplyDailyExposureTick(jump, 33));
            Check("tick 跳日：拒绝后 exposure 仍 9", 9.0, jump.Exposure);

            var invalidDay = GreyPost(9, 5.0);
            Check("tick：day=0 无效（不改状态）", false, LunRules.ApplyDailyExposureTick(invalidDay, 0));
            Check("tick：day=0 后 exposure 仍 5、水位仍 0", "5.0/0", Fmt(invalidDay.Exposure) + "/" + invalidDay.LastExposureTickDay);
            Check("tick：day=-1 无效", false, LunRules.ApplyDailyExposureTick(invalidDay, -1));
            Check("tick：day=-1 后水位仍 0", 0, invalidDay.LastExposureTickDay);

            var legacy = GreyPost(9, 5.0); // LastExposureTickDay 默认 0
            Check("tick 旧档默认：LastExposureTickDay=0 可处理 D26", true, LunRules.ApplyDailyExposureTick(legacy, 26));
            Check("tick 旧档默认：D26 后 exposure=7、水位=26", "7.0/26", Fmt(legacy.Exposure) + "/" + legacy.LastExposureTickDay);

            var persisted = GreyPost(9, 5.0);
            persisted.LastExposureTickDay = 44;
            Check("tick 已持久化水位：day=44 同日拒绝", false, LunRules.ApplyDailyExposureTick(persisted, 44));
            Check("tick 已持久化水位：拒绝后 exposure=5、水位=44", "5.0/44", Fmt(persisted.Exposure) + "/" + persisted.LastExposureTickDay);
            Check("tick 已持久化水位：day=45 正常涨", true, LunRules.ApplyDailyExposureTick(persisted, 45));
            Check("tick 已持久化水位：day=45 后 exposure=7、水位=45", "7.0/45", Fmt(persisted.Exposure) + "/" + persisted.LastExposureTickDay);

            // ── 周五时序（T-08）：周五当天每日开始先 tick 一次；对话结束再用更新后的 V 判 E ──
            // D26 是周五（第 1 天周一）。tier=3 → rate=2：
            //   对话前 V=18 → 周五开始 tick 后 V=20 → 对话结束 E = 20 + 5×2 = 30 → 触发。
            var friday = GreyPost(12, 18.0);
            Check("周五时序：日切 tick 前 V=18, E=28 → 尚未触发", false, LunRules.IsInspectionTriggered(friday));
            Check("周五时序：周五每日开始 tick（day=26）执行", true, LunRules.ApplyDailyExposureTick(friday, 26));
            Check("周五时序：tick 后当前 V=20", 20.0, friday.Exposure);
            Check("周五时序：tick 后水位=26", 26, friday.LastExposureTickDay);
            Check("周五时序：同日再次 tick（day=26）拒绝", false, LunRules.ApplyDailyExposureTick(friday, 26));
            Check("周五时序：重复 tick 后 V 仍 20", 20.0, friday.Exposure);
            Check("周五时序：对话结束 E=20+5×2=30 → 触发", true, LunRules.IsInspectionTriggered(friday));

            var fridayBelow = GreyPost(12, 16.0);
            Check("周五时序对照：tick（day=26）执行", true, LunRules.ApplyDailyExposureTick(fridayBelow, 26));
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
            Check("earned only",50,adv.Favor);
            PromotionWindow.Open(adv,33);
            Check("新周五晋升后：favor=70，未占新周额度", "70/0", adv.Favor + "/" + adv.Visit.WeeklyFavorGained);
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
            Check("D-61 对话结束结算：8+2=10", 10, grey.Addiction);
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

            // 三源全触发，周增量封顶 2
            var allThreeWins = GreyPost(8, 0.0);
            allThreeWins.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(allThreeWins, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(allThreeWins, SanapusId, 0.0);
            LunRules.TryAddAddictionReduction(allThreeWins, PinkId, 45.0);
            LunRules.CommitPendingAddiction(allThreeWins);
            Check("三源全触发 + 全部减少：只结算 +2 → 10（减少不生效）", 10, allThreeWins.Addiction);
            Check("三源全触发：pendingReduction 清空为 0", 0, allThreeWins.PendingAddictionReduction);

            var allThreeCap = GreyPost(11, 0.0);
            allThreeCap.Visit = new VisitSnapshot();
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Contraband);
            LunRules.TryAccrueAddiction(allThreeCap, AddictionSource.Overreach);
            LunRules.TryAddAddictionReduction(allThreeCap, SanapusId, 0.0);
            LunRules.TryAddAddictionReduction(allThreeCap, PinkId, 45.0);
            LunRules.CommitPendingAddiction(allThreeCap);
            Check("三源全触发 + 减少：11+2 夹到 12", 12, allThreeCap.Addiction);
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
            PromotionWindow.Open(a,33);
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
            fiveDone.ReportedMask=15;
            fiveDone.Rank=4;
            PromotionWindow.Open(fiveDone,61);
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
            "schema,phase,line,favor,addiction,exposure,frozenUntilDay,lastExposureTickDay,rank,opps,pendingReport,reportedMask,thirdReachedGrey," +
            "peace,peaceDays,patrolDay,lastOpening,overreachOffered,overreachHistory,serviceHistory,historyUnknown,riotPlanned," +
            "earlyTradeMask,lastEarlyDay,addictionWeek,weeklyAddictionGained,d12RefusalSpoken,d12MedicalSold,assailantReported,sanapusSeen,sanapusDenied,okomoxiIntroduced,lastVisitDay,visit,pendingAddictionDelta,pendingAddictionReduction,thanksPending,priorPending,lowPotencyFeedbackPending," +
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

            Check("A-01 顶层字段数量", 49, names.Count);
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

            CheckTypeJsonProperty(typeof(LunState), 49, AllTopLevelKeys);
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
                Check("A-04 {} 缺失越级历史按未知处理", SerializeOrNull(new LunState { HistoryUnknown=true }),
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
            ExpectJsonFail("A-14 rank=5 缺少已付记录", "{\"rank\":5}");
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
            ExpectJsonFail("A-18 跨字段：rank=5 但 opps 全 locked",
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
                Rank = 2,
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

            // M1-C-1 测试扩展：按 key 注入失败/读回覆盖/调用序列/写入历史（不改变既有默认行为与计数口径）。
            public readonly List<string> Calls = new List<string>();
            public readonly List<KeyValuePair<string, string>> SetHistory = new List<KeyValuePair<string, string>>();
            public readonly HashSet<string> ThrowOnHasKeys = new HashSet<string>(StringComparer.Ordinal);
            public readonly HashSet<string> ThrowOnGetKeys = new HashSet<string>(StringComparer.Ordinal);
            public readonly HashSet<string> ThrowOnSetKeys = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> GetOverrides = new Dictionary<string, string>(StringComparer.Ordinal);

            public static string Composite(string ns, string key)
            {
                return ns + ":" + key;
            }

            public void ResetCalls()
            {
                Calls.Clear();
                SetHistory.Clear();
                HasCalls = 0;
                GetCalls = 0;
                SetCalls = 0;
            }

            public bool Has(string ns, string key)
            {
                string composite = Composite(ns, key);
                HasCalls++;
                Calls.Add("Has:" + composite);
                if (ThrowOnHas || ThrowOnHasKeys.Contains(composite))
                {
                    throw new InvalidOperationException("fake Has failure");
                }

                return memory.ContainsKey(composite);
            }

            public string Get(string ns, string key)
            {
                string composite = Composite(ns, key);
                GetCalls++;
                Calls.Add("Get:" + composite);
                if (ThrowOnGet || ThrowOnGetKeys.Contains(composite))
                {
                    throw new InvalidOperationException("fake Get failure");
                }

                string overridden;
                if (GetOverrides.TryGetValue(composite, out overridden))
                {
                    return overridden;
                }

                string value;
                return memory.TryGetValue(composite, out value) ? value : null;
            }

            public void Set(string ns, string key, string value)
            {
                string composite = Composite(ns, key);
                SetCalls++;
                Calls.Add("Set:" + composite);
                LastSetNs = ns;
                LastSetKey = key;
                LastSetValue = value;
                SetHistory.Add(new KeyValuePair<string, string>(composite, value));
                if (ThrowOnSet || ThrowOnSetKeys.Contains(composite))
                {
                    throw new InvalidOperationException("fake Set failure");
                }

                // 模拟 ModHelper.SetModData：value ?? ""，仅写当前存档对象内存字典，不触碰磁盘快照。
                memory[composite] = value ?? string.Empty;
            }

            public void Seed(string ns, string key, string value)
            {
                string composite = Composite(ns, key);
                memory[composite] = value;
                disk[composite] = value;
            }

            /// <summary>测试专用：只写入内存字典、不计入 Set 调用/历史（模拟外部对内存 modData 的改动，不碰磁盘快照）。</summary>
            public void PokeMemory(string ns, string key, string value)
            {
                memory[Composite(ns, key)] = value;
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
                return memory.ContainsKey(Composite(ns, key));
            }

            public string MemoryGet(string ns, string key)
            {
                string value;
                return memory.TryGetValue(Composite(ns, key), out value) ? value : null;
            }

            public bool DiskHas(string ns, string key)
            {
                return disk.ContainsKey(Composite(ns, key));
            }

            public string DiskGet(string ns, string key)
            {
                string value;
                return disk.TryGetValue(Composite(ns, key), out value) ? value : null;
            }

            public int DiskCount
            {
                get { return disk.Count; }
            }
        }

        private sealed class ServiceContext
        {
            public readonly FakeSaveBackend Backend = new FakeSaveBackend();
            public readonly TestModeGate Gate = new TestModeGate();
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
                    Errors.Add,
                    Gate);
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

            // B-05（M1-C-1 规格更新）：M1-B 时无任何重置入口；M1-C-1 经批准仅新增受控 TryForceReset。
            // 本断言保留原有防护意图并适配新契约：公开方法中唯一允许的 reset/force 类入口必须是
            // TryForceReset(SaveSessionToken, out string, out string)，不得存在其他 Reset/Clear/Force/Delete/Overwrite 入口。
            MethodInfo[] publicMethods = typeof(LunStateService).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            bool hasUnexpectedResetLike = false;
            string suspicious = "";
            MethodInfo forceResetMethod = null;
            foreach (MethodInfo method in publicMethods)
            {
                string name = method.Name;
                if (name.IndexOf("Reset", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Clear", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Force", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Delete", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Overwrite", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (string.Equals(name, "TryForceReset", StringComparison.Ordinal))
                    {
                        forceResetMethod = method;
                    }
                    else
                    {
                        hasUnexpectedResetLike = true;
                        suspicious += name + ",";
                    }
                }
            }

            ParameterInfo[] forceResetParams = forceResetMethod != null ? forceResetMethod.GetParameters() : new ParameterInfo[0];
            bool forceResetSignatureOk = forceResetMethod != null
                && forceResetMethod.ReturnType == typeof(bool)
                && forceResetParams.Length == 3
                && forceResetParams[0].ParameterType == typeof(SaveSessionToken)
                && forceResetParams[1].IsOut
                && forceResetParams[1].ParameterType == typeof(string).MakeByRefType()
                && forceResetParams[2].IsOut
                && forceResetParams[2].ParameterType == typeof(string).MakeByRefType()
                && forceResetParams[1].Name == "replacedRawText"
                && forceResetParams[2].Name == "error";
            Check("S-06 唯一 reset/force 类公开入口为受控 TryForceReset(SaveSessionToken, out string, out string)，无其他 Reset/Clear/Force/Delete/Overwrite 入口",
                "False|True|",
                hasUnexpectedResetLike + "|" + forceResetSignatureOk + "|" + suspicious);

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
                ctx.Errors.Add,
                ctx.Gate);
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

        // ───────────────────────── M1-C-1：受控强制重置、确认状态机、Dirty 重新读取内存语义 ─────────────────────────

        private static ServiceContext NewContext(string runId, int slotId)
        {
            ServiceContext ctx = new ServiceContext();
            ctx.Store = new GuardFakeStore { RunId = runId, SlotId = slotId };
            return ctx;
        }

        /// <summary>
        /// 测试夹具辅助（R5）：在具体用例中显式启用测试模式（默认关闭），供既有 TryForceReset 成功/失败路径用例
        /// 通过门禁到达其原本要验证的业务分支；门禁本身（默认关闭拒绝、绑定失败拒绝、固定载荷限制）由第 26 组独立覆盖。
        /// </summary>
        private static void EnableTestModeForFixture(LunStateService svc)
        {
            string error;
            if (!svc.TryEnableTestMode(svc.CurrentToken, out error))
            {
                throw new InvalidOperationException("测试夹具启用测试模式失败：" + error);
            }
        }

        private static string SerializeOrNull(LunState state)
        {
            string json;
            string error;
            return LunStateCodec.TrySerialize(state, out json, out error) ? json : null;
        }

        private static string DefaultStateJson()
        {
            return SerializeOrNull(new LunState());
        }

        private static string PayloadField(string payload, string label)
        {
            if (payload == null)
            {
                return null;
            }

            string[] lines = payload.Split('\n');
            string prefix = label + "=";
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith(prefix, StringComparison.Ordinal))
                {
                    return lines[i].Substring(prefix.Length);
                }
            }

            return null;
        }

        private static string DecodeBase64Utf8(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return Encoding.UTF8.GetString(Convert.FromBase64String(text));
        }

        private static string SnapshotFrom(ServiceContext ctx)
        {
            return ctx.Backend.MemoryGet(LunStateService.ModDataNamespace, LunStateService.PreResetSnapshotKey);
        }

        private static string CallsText(ServiceContext ctx)
        {
            return string.Join("|", ctx.Backend.Calls);
        }

        private static string CompositeKey(string key)
        {
            return LunStateService.ModDataNamespace + ":" + key;
        }

        private static bool ContainsAnyPhrase(string text, string[] phrases)
        {
            if (text == null)
            {
                return false;
            }

            for (int i = 0; i < phrases.Length; i++)
            {
                if (text.Contains(phrases[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static readonly string[] ForbiddenDiskReadPhrases =
        {
            "从磁盘读取",
            "磁盘读取",
            "从磁盘重新加载",
            "重新读取磁盘存档",
            "重载存档文件",
            "已重载磁盘"
        };

        private static void TestServiceForceReset()
        {
            Section("23. 状态服务：受控强制重置 TryForceReset（S-70–S-89：三态确认/Unknown 重试/双段快照/读回校验/换发令牌）");

            string ns = LunStateService.ModDataNamespace;
            string stateKey = LunStateService.StateKey;
            string snapshotKey = LunStateService.PreResetSnapshotKey;
            string defaultJson = DefaultStateJson();
            Check("S-70 构造常量：命名空间/状态键/快照键/快照前缀", "plot_expansion_lun|lun_state_v1|lun_state_v1_pre_reset_snapshot|M1C_PRE_RESET_SNAPSHOT_V1",
                ns + "|" + stateKey + "|" + snapshotKey + "|" + LunStateService.PreResetSnapshotPrefix);
            Check("S-70 默认状态 JSON 可序列化且非空", true, !string.IsNullOrEmpty(defaultJson));

            // S-70：Loaded（ValueString、Dirty=false）强制重置成功路径
            {
                LunState seed = new LunState { Favor = 30, Addiction = 3, Exposure = 7.5, Line = LunLines.White, Phase = LunPhases.Post };
                string seedJson = SerializeOrNull(seed);
                ServiceContext ctx = NewContext("run-70", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken oldToken = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                Check("S-70 重置前：Loaded、ValueString、RawText=seedJson、Dirty=false", "Loaded|ValueString|True|False",
                    svc.Status + "|" + svc.RawTextPresence + "|" + (svc.RawText == seedJson) + "|" + svc.IsDirty);

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(oldToken, out replacedRaw, out error);

                Check("S-70 返回 true 且 error=null", "True|True", ok + "|" + (error == null));
                Check("S-70 replacedRawText=原 RawText", true, string.Equals(replacedRaw, seedJson, StringComparison.Ordinal));
                Check("S-70 重置后 Status=Loaded、Dirty=false、LoadError=null", "Loaded|False|True",
                    svc.Status + "|" + svc.IsDirty + "|" + (svc.LoadError == null));
                Check("S-70 重置后 RawText=默认状态 JSON、RawTextPresence=ValueString", "True|ValueString",
                    string.Equals(svc.RawText, defaultJson, StringComparison.Ordinal) + "|" + svc.RawTextPresence);
                Check("S-70 旧令牌失效、新令牌有效且代次更高", "False|True|True|True",
                    svc.IsTokenCurrent(oldToken) + "|" + (svc.CurrentToken != null) + "|" + svc.IsTokenCurrent(svc.CurrentToken) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > oldToken.Generation));

                LunState copyOld;
                string copyOldErr;
                bool oldCopyOk = svc.TryCopyState(oldToken, out copyOld, out copyOldErr);
                LunState copyNew;
                string copyNewErr;
                bool newCopyOk = svc.TryCopyState(svc.CurrentToken, out copyNew, out copyNewErr);
                Check("S-70 旧令牌 TryCopyState 拒绝、新令牌 TryCopyState 成功且为默认状态", "False|True|0|0.0|1",
                    oldCopyOk + "|" + newCopyOk + "|" + (newCopyOk ? copyNew.Favor : -1) + "|" + (newCopyOk ? Fmt(copyNew.Exposure) : "?") + "|" + (newCopyOk ? copyNew.Schema : -1));

                string payload = SnapshotFrom(ctx);
                Check("S-70 快照 payload 以固定前缀开头", true, payload != null && payload.StartsWith(LunStateService.PreResetSnapshotPrefix + "\n", StringComparison.Ordinal));
                Check("S-70 快照存储原文段：storagePresence=value_string、长度、Base64 解码逐字符等于原 RawText", "value_string|True|True",
                    PayloadField(payload, "storagePresence") + "|" + (PayloadField(payload, "storageRawLength") == seedJson.Length.ToString()) + "|" + (DecodeBase64Utf8(PayloadField(payload, "storageRawBase64")) == seedJson));
                Check("S-70 快照内存状态段：memoryStatePresence=present、解码等于当前状态序列化 JSON", "present|True|True",
                    PayloadField(payload, "memoryStatePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) == seedJson) + "|" + (PayloadField(payload, "memoryStateLength") == seedJson.Length.ToString()));
                DateTime capturedUtc;
                bool utcOk = DateTime.TryParse(PayloadField(payload, "capturedUtc"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out capturedUtc) && capturedUtc.Kind == DateTimeKind.Utc;
                Check("S-70 快照元数据：capturedUtc(UTC)/statusBefore=Loaded/dirtyBefore=false/slotId=1/runId=run-70/tokenGeneration", "True|Loaded|false|1|run-70|" + oldToken.Generation,
                    utcOk + "|" + PayloadField(payload, "statusBefore") + "|" + PayloadField(payload, "dirtyBefore") + "|" + PayloadField(payload, "slotId") + "|" + PayloadField(payload, "runId") + "|" + PayloadField(payload, "tokenGeneration"));

                Check("S-70 调用顺序：Set(快照)→Get(快照)→Set(状态键)；场景内 Set=2/Get=1/Has=0", "Set:" + ns + ":" + snapshotKey + "|Get:" + ns + ":" + snapshotKey + "|Set:" + ns + ":" + stateKey,
                    CallsText(ctx));
                Check("S-70 SetCalls=2、GetCalls=1、HasCalls=0", "2|1|0", ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls);
                Check("S-70 SetHistory[0]=快照键 payload、SetHistory[1]=状态键默认 JSON", "True|True",
                    (ctx.Backend.SetHistory.Count == 2 && ctx.Backend.SetHistory[0].Key == ns + ":" + snapshotKey && ctx.Backend.SetHistory[0].Value == payload)
                    + "|" + (ctx.Backend.SetHistory.Count == 2 && ctx.Backend.SetHistory[1].Key == ns + ":" + stateKey && ctx.Backend.SetHistory[1].Value == defaultJson));
                Check("S-70 磁盘快照未变（仍为 seedJson）、磁盘无快照键", "True|False",
                    string.Equals(ctx.Backend.DiskGet(ns, stateKey), seedJson, StringComparison.Ordinal) + "|" + ctx.Backend.DiskHas(ns, snapshotKey));

                string logs = ctx.AllLogs();
                Check("S-70 日志含两段标签/原全文/长度/内存 modData/未验证磁盘持久化口径", "True|True|True|True|True",
                    logs.Contains("[存储原文段]") + "|" + logs.Contains("[内存状态段]") + "|" + logs.Contains(seedJson) + "|" + logs.Contains("长度=" + seedJson.Length) + "|" + (logs.Contains("内存 modData") && logs.Contains("未验证磁盘持久化")));
                Check("S-70 日志不含“已落盘修复/已重置磁盘存档”等误导表述", "False|False",
                    logs.Contains("已落盘修复") + "|" + logs.Contains("已重置磁盘存档"));
            }

            // S-71：BadLocked（非法 JSON、ValueString）
            {
                string badJson = "{\"schema\":1,\"favor\":-1}";
                ServiceContext ctx = NewContext("run-71", 2);
                ctx.Backend.Seed(ns, stateKey, badJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken oldToken = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                Check("S-71 初始为 BadLocked/ValueString/原 LoadError 非空", "BadLocked|ValueString|True|True",
                    svc.Status + "|" + svc.RawTextPresence + "|" + string.Equals(svc.RawText, badJson, StringComparison.Ordinal) + "|" + (!string.IsNullOrEmpty(svc.LoadError)));

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(oldToken, out replacedRaw, out error);

                Check("S-71 返回 true、replacedRawText=坏原文", "True|True|True",
                    ok + "|" + (error == null) + "|" + string.Equals(replacedRaw, badJson, StringComparison.Ordinal));
                string payload = SnapshotFrom(ctx);
                Check("S-71 快照：storagePresence=value_string、解码=坏原文", "value_string|True",
                    PayloadField(payload, "storagePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "storageRawBase64")) == badJson));
                Check("S-71 快照：memoryStatePresence=not_applicable、长度 0、Base64 空", "not_applicable|0|True",
                    PayloadField(payload, "memoryStatePresence") + "|" + PayloadField(payload, "memoryStateLength") + "|" + (PayloadField(payload, "memoryStateBase64") == ""));
                Check("S-71 快照元数据 statusBefore=BadLocked、dirtyBefore=false", "BadLocked|false",
                    PayloadField(payload, "statusBefore") + "|" + PayloadField(payload, "dirtyBefore"));

                Check("S-71 重置后：BadLocked→Loaded、LoadError=null、RawText=默认、ValueString、Dirty=false", "Loaded|True|True|ValueString|False",
                    svc.Status + "|" + (svc.LoadError == null) + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty);
                Check("S-71 旧令牌失效、新令牌有效且代次更高", "False|True|True",
                    svc.IsTokenCurrent(oldToken) + "|" + (svc.CurrentToken != null) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > oldToken.Generation && svc.IsTokenCurrent(svc.CurrentToken)));

                LunState copy;
                string copyErr;
                bool copyOk = svc.TryCopyState(svc.CurrentToken, out copy, out copyErr);
                string mutateErr;
                bool mutateOk = svc.TryMutate(svc.CurrentToken, s => s.Favor = 45, out mutateErr);
                string saveErr;
                bool saveOk = svc.TrySave(svc.CurrentToken, out saveErr);
                Check("S-71 新令牌可正常副本/修改/保存（保存后 Set=3）", "True|True|True|3",
                    copyOk + "|" + mutateOk + "|" + saveOk + "|" + ctx.Backend.SetCalls);

                string logs = ctx.AllLogs();
                Check("S-71 日志含坏原文、memoryStatePresence=not_applicable 与成功口径", "True|True|True",
                    logs.Contains(badJson) + "|" + logs.Contains("memoryStatePresence=not_applicable") + "|" + logs.Contains("强制重置完成"));
            }

            // S-72：Loaded 且 Dirty=true，双段快照内容不同、放弃未保存修改
            {
                LunState seed = new LunState { Favor = 10 };
                string seedJson = SerializeOrNull(seed);
                ServiceContext ctx = NewContext("run-72", 3);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token0 = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                string mutateErr;
                bool mutated = svc.TryMutate(token0, s => { s.Favor = 77; s.Exposure = 3.5; }, out mutateErr);
                Check("S-72 准备：TryMutate 成功、Dirty=true、RawText 仍为存储原文", "True|True|True",
                    mutated + "|" + svc.IsDirty + "|" + string.Equals(svc.RawText, seedJson, StringComparison.Ordinal));

                LunState dirtyCopy;
                string copyErr;
                svc.TryCopyState(token0, out dirtyCopy, out copyErr);
                string expectedDirtyJson = SerializeOrNull(dirtyCopy);

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token0, out replacedRaw, out error);
                string payload = SnapshotFrom(ctx);

                Check("S-72 返回 true、replacedRawText=seedJson（非脏状态）", "True|True|True",
                    ok + "|" + (error == null) + "|" + string.Equals(replacedRaw, seedJson, StringComparison.Ordinal));
                Check("S-72 快照存储原文段=seedJson（不含未保存修改）", "value_string|True",
                    PayloadField(payload, "storagePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "storageRawBase64")) == seedJson));
                Check("S-72 快照内存状态段=含未保存修改的当前状态 JSON（与存储段不同）", "present|True|True|True",
                    PayloadField(payload, "memoryStatePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) == expectedDirtyJson)
                    + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) != seedJson)
                    + "|" + (PayloadField(payload, "storageRawBase64") != PayloadField(payload, "memoryStateBase64")));
                Check("S-72 快照元数据 statusBefore=Loaded、dirtyBefore=true", "Loaded|true",
                    PayloadField(payload, "statusBefore") + "|" + PayloadField(payload, "dirtyBefore"));
                Check("S-72 两段标签分明（日志同时含 [存储原文段] 与 [内存状态段] 且提示放弃未保存修改）", "True|True|True",
                    ctx.AllLogs().Contains("[存储原文段]") + "|" + ctx.AllLogs().Contains("[内存状态段]") + "|" + ctx.AllLogs().Contains("放弃未保存修改"));

                LunState after;
                string afterErr;
                bool afterOk = svc.TryCopyState(svc.CurrentToken, out after, out afterErr);
                Check("S-72 重置后：未保存修改丢弃（默认状态）、Dirty=false、RawText=默认、ValueString、新令牌有效", "True|0|0.0|False|True|ValueString",
                    afterOk + "|" + (afterOk ? after.Favor : -1) + "|" + (afterOk ? Fmt(after.Exposure) : "?") + "|" + svc.IsDirty + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence);
                Check("S-72 旧令牌失效、新令牌有效、Set=2", "False|True|2",
                    svc.IsTokenCurrent(token0) + "|" + svc.IsTokenCurrent(svc.CurrentToken) + "|" + ctx.Backend.SetCalls);
            }

            // S-73：NotLoaded（未读档/未建立会话）拒绝；另用反射覆盖 status=NotLoaded 的防御分支
            {
                ServiceContext ctx = NewContext("run-73", 1);
                LunStateService svc = ctx.CreateService();
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(null, out replacedRaw, out error);
                Check("S-73 未读档/无令牌：返回 false、原因非空含令牌", "False|True|True",
                    ok + "|" + (error != null && error.Contains("令牌")) + "|" + (replacedRaw == null));
                Check("S-73 未读档：Set/Get/Has 全 0、状态保持 NotLoaded、RawText=null、Presence=Unknown、令牌 null", "0|0|0|NotLoaded|True|Unknown|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls + "|" + svc.Status + "|" + (svc.RawText == null) + "|" + svc.RawTextPresence + "|" + (svc.CurrentToken == null));

                string seedJson = SerializeOrNull(new LunState { Favor = 5 });
                ServiceContext ctx2 = NewContext("run-73b", 1);
                ctx2.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc2 = ctx2.CreateService();
                svc2.OnGameLoadedNormal();
                SaveSessionToken token = svc2.CurrentToken;
                EnableTestModeForFixture(svc2);
                FieldInfo statusField = typeof(LunStateService).GetField("status", BindingFlags.NonPublic | BindingFlags.Instance);
                statusField.SetValue(svc2, LunStateLoadStatus.NotLoaded);
                ctx2.Backend.ResetCalls();
                string replaced2;
                string error2;
                bool ok2 = svc2.TryForceReset(token, out replaced2, out error2);
                Check("S-73 (防御分支) 令牌有效但 Status=NotLoaded：返回 false、错误含“状态尚未加载”", "False|True|True",
                    ok2 + "|" + (error2 != null && error2.Contains("状态尚未加载")) + "|" + (replaced2 == null));
                Check("S-73 防御分支：无快照/状态写入、无读取、令牌未被换发", "0|0|0|True",
                    ctx2.Backend.SetCalls + "|" + ctx2.Backend.GetCalls + "|" + ctx2.Backend.HasCalls + "|" + ReferenceEquals(svc2.CurrentToken, token));
            }

            // S-74：Shutdown 后（服务已停用）拒绝
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 9 });
                ServiceContext ctx = NewContext("run-74", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken oldToken = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                svc.Shutdown();
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(oldToken, out replacedRaw, out error);
                Check("S-74 Shutdown 后：返回 false、错误含“服务已停用”", "False|True|True",
                    ok + "|" + (error != null && error.Contains("服务已停用")) + "|" + (replacedRaw == null));
                Check("S-74 无任何读写/写入、状态保持 NotLoaded、state=null、CurrentToken=null", "0|0|0|NotLoaded|True|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls + "|" + svc.Status + "|" + (ReadServiceState(svc) == null) + "|" + (svc.CurrentToken == null));
                string error2;
                bool ok2 = svc.TryForceReset(null, out replacedRaw, out error2);
                Check("S-74 重复调用仍拒绝且无异常（Set=0、IsActive=false）", "False|0|False",
                    ok2 + "|" + ctx.Backend.SetCalls + "|" + svc.IsActive);
            }

            // S-75：过期/跨会话旧令牌、旧 store 引用、旧 runID、错误代次调用强制重置均拒绝
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 12 });
                ServiceContext ctx = NewContext("run-75", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token1 = svc.CurrentToken;
                svc.OnGameLoadedNormal();
                SaveSessionToken token2 = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                Check("S-75 准备：两次读档令牌换代、token1 已过期", "True|True|True",
                    (token2 != null && token2.Generation > token1.Generation) + "|" + (!svc.IsTokenCurrent(token1)) + "|" + svc.IsTokenCurrent(token2));

                ctx.Backend.ResetCalls();
                SaveSessionToken forgedOldStore = new SaveSessionToken(token2.Generation, token2.RunId, token2.SlotId, new GuardFakeStore { RunId = "run-75", SlotId = 1 });
                SaveSessionToken forgedOldRun = new SaveSessionToken(token2.Generation, "run-old", token2.SlotId, token2.Store);
                SaveSessionToken forgedOldGen = new SaveSessionToken(token2.Generation - 1, token2.RunId, token2.SlotId, token2.Store);
                SaveSessionToken[] badTokens = { token1, forgedOldStore, forgedOldRun, forgedOldGen };
                string[] labels = { "过期令牌", "旧store引用", "旧runID", "错误代次" };
                bool allRejected = true;
                bool allTokenErrors = true;
                for (int i = 0; i < badTokens.Length; i++)
                {
                    string replaced;
                    string error;
                    bool ok = svc.TryForceReset(badTokens[i], out replaced, out error);
                    if (ok)
                    {
                        allRejected = false;
                    }

                    if (error == null || !error.Contains("会话令牌无效"))
                    {
                        allTokenErrors = false;
                    }
                }

                Check("S-75 四种非法令牌全部拒绝（false）且错误含“会话令牌无效”", "True|True", allRejected + "|" + allTokenErrors);
                Check("S-75 失败路径无任何读写/写入（Set=0/Get=0/Has=0）", "0|0|0", ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls);
                LunState stateAfter;
                string copyErr;
                bool copyOk = svc.TryCopyState(token2, out stateAfter, out copyErr);
                Check("S-75 当前会话状态/原文/锁定/令牌均未受影响", "True|Loaded|12|True|ValueString|False|False|True",
                    copyOk + "|" + svc.Status + "|" + (copyOk ? stateAfter.Favor : -1) + "|" + string.Equals(svc.RawText, seedJson, StringComparison.Ordinal) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError != null) + "|" + (ReferenceEquals(svc.CurrentToken, token2) && svc.IsTokenCurrent(token2)));
            }

            // S-76：空 runID 过渡（当前令牌可执行；runID 生成后旧空令牌刷新失效拒绝，刷新后的 CurrentToken 可成功）
            {
                ServiceContext ctx1 = NewContext("", 0);
                LunStateService svc1 = ctx1.CreateService();
                svc1.OnNewGameStarted("new-game");
                SaveSessionToken tokenEmpty = svc1.CurrentToken;
                EnableTestModeForFixture(svc1);
                Check("S-76 准备：新游戏空 runID 会话（Loaded、令牌 RunId 为空）", "True|Loaded|True",
                    (tokenEmpty != null) + "|" + svc1.Status + "|" + (tokenEmpty != null && tokenEmpty.RunId.Length == 0));
                ctx1.Backend.ResetCalls();
                string replaced1;
                string error1;
                bool ok1 = svc1.TryForceReset(tokenEmpty, out replaced1, out error1);
                string payload1 = SnapshotFrom(ctx1);
                Check("S-76 runID 仍为空：当前令牌可成功重置（快照 absent/内存 present、Set=2）", "True|True|absent|present|2",
                    ok1 + "|" + (error1 == null) + "|" + PayloadField(payload1, "storagePresence") + "|" + PayloadField(payload1, "memoryStatePresence") + "|" + ctx1.Backend.SetCalls);
                Check("S-76 空 runID 重置成功：Status=Loaded、RawText=默认、ValueString、Dirty=false、新令牌有效（RunId 仍空）", "Loaded|True|ValueString|False|True|True",
                    svc1.Status + "|" + (svc1.RawText == defaultJson) + "|" + svc1.RawTextPresence + "|" + svc1.IsDirty + "|" + svc1.IsTokenCurrent(svc1.CurrentToken) + "|" + (svc1.CurrentToken.RunId.Length == 0));

                ServiceContext ctx2 = NewContext("", 0);
                LunStateService svc2 = ctx2.CreateService();
                svc2.OnNewGameStarted("new-game-2");
                SaveSessionToken tokenOldEmpty = svc2.CurrentToken;
                EnableTestModeForFixture(svc2);
                ctx2.Store.RunId = "run-generated";
                ctx2.Backend.ResetCalls();
                string replaced2;
                string error2;
                bool ok2 = svc2.TryForceReset(tokenOldEmpty, out replaced2, out error2);
                Check("S-76 runID 生成后旧空令牌：入口刷新后被拒（false、含会话令牌无效）", "False|True|True",
                    ok2 + "|" + (error2 != null && error2.Contains("会话令牌无效")) + "|" + (replaced2 == null));
                Check("S-76 旧空令牌被拒路径无读写/写入（Set=0/Get=0/Has=0）", "0|0|0", ctx2.Backend.SetCalls + "|" + ctx2.Backend.GetCalls + "|" + ctx2.Backend.HasCalls);
                Check("S-76 刷新后的 CurrentToken：RunId=run-generated、代次更高、旧令牌失效", "run-generated|True|False|True",
                    svc2.CurrentToken.RunId + "|" + (svc2.CurrentToken.Generation > tokenOldEmpty.Generation) + "|" + svc2.IsTokenCurrent(tokenOldEmpty) + "|" + svc2.IsTokenCurrent(svc2.CurrentToken));
                string replaced3;
                string error3;
                EnableTestModeForFixture(svc2);
                bool ok3 = svc2.TryForceReset(svc2.CurrentToken, out replaced3, out error3);
                Check("S-76 刷新后的 CurrentToken 重试成功（Set=2、Status=Loaded）", "True|True|2|Loaded",
                    ok3 + "|" + (error3 == null) + "|" + ctx2.Backend.SetCalls + "|" + svc2.Status);
            }

            // S-77：快照成功才允许写状态键（顺序与读回校验）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 5 });
                ServiceContext ctx = NewContext("run-77", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);

                Check("S-77 返回成功且 replacedRawText=seedJson", "True|True|True", ok + "|" + (error == null) + "|" + (replacedRaw == seedJson));
                Check("S-77 调用序列严格为 Set(快照)→Get(快照)→Set(状态键)", "Set:" + ns + ":" + snapshotKey + "|Get:" + ns + ":" + snapshotKey + "|Set:" + ns + ":" + stateKey, CallsText(ctx));
                string payload = SnapshotFrom(ctx);
                Check("S-77 SetHistory：先快照 payload 后默认 JSON；读回值逐字符等于 payload", "True|True|True",
                    (ctx.Backend.SetHistory.Count == 2 && ctx.Backend.SetHistory[0].Key == ns + ":" + snapshotKey && ctx.Backend.SetHistory[0].Value == payload) + "|"
                    + (ctx.Backend.SetHistory.Count == 2 && ctx.Backend.SetHistory[1].Key == ns + ":" + stateKey && ctx.Backend.SetHistory[1].Value == defaultJson) + "|"
                    + (payload != null && payload.StartsWith(LunStateService.PreResetSnapshotPrefix + "\n", StringComparison.Ordinal)));
                Check("S-77 状态/原文正确", "Loaded|True|ValueString|False",
                    svc.Status + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty);
            }

            // S-78：快照写入失败（Loaded / BadLocked Unknown / BadLocked ValueString）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 6 });
                ServiceContext ctx = NewContext("run-78", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                ctx.Backend.ThrowOnSetKeys.Add(ns + ":" + snapshotKey);
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                Check("S-78 Loaded：快照写入抛异常→false、错误含“快照记录失败”", "False|True|True",
                    ok + "|" + (error != null && error.Contains("快照记录失败")) + "|" + (replacedRaw == null));
                Check("S-78 Loaded：状态键未写（仅 1 次失败的快照 Set）；内存状态键仍为 seedJson", "1|True|0|True",
                    ctx.Backend.SetCalls + "|" + (CallsText(ctx) == "Set:" + ns + ":" + snapshotKey) + "|" + 0 + "|" + (ctx.Backend.MemoryGet(ns, stateKey) == seedJson));
                LunState stateAfter;
                string copyErr;
                bool copyOk = svc.TryCopyState(token, out stateAfter, out copyErr);
                Check("S-78 Loaded：state/Status/RawText/ValueString/Dirty/LoadError/令牌全部保持", "True|Loaded|True|ValueString|False|True|True",
                    copyOk + "|" + svc.Status + "|" + (svc.RawText == seedJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError == null) + "|" + (ReferenceEquals(svc.CurrentToken, token) && svc.IsTokenCurrent(token)));
                Check("S-78 Loaded：失败日志含“快照记录失败”", true, ctx.AllLogs().Contains("快照记录失败"));

                string illegal = "{\"schema\":1,\"favor\":-1}";
                ServiceContext ctxU = NewContext("run-78u", 2);
                ctxU.Backend.Seed(ns, stateKey, illegal);
                ctxU.Backend.ThrowOnHas = true;
                LunStateService svcU = ctxU.CreateService();
                svcU.OnGameLoadedNormal();
                string loadErrU = svcU.LoadError;
                ctxU.Backend.ThrowOnHas = false;
                SaveSessionToken tokenU = svcU.CurrentToken;
                EnableTestModeForFixture(svcU);
                ctxU.Backend.ResetCalls();
                ctxU.Backend.ThrowOnSetKeys.Add(ns + ":" + snapshotKey);
                string replacedU;
                string errorU;
                bool okU = svcU.TryForceReset(tokenU, out replacedU, out errorU);
                Check("S-78 BadLocked Unknown：重试读取成功但快照写入失败→false、含“快照记录失败”", "False|True|True",
                    okU + "|" + (errorU != null && errorU.Contains("快照记录失败")) + "|" + (replacedU == null));
                Check("S-78 BadLocked Unknown：重试只读发生（Has=1/Get=1）、仅失败快照 Set、无状态键写入", "1|1|1|True",
                    ctxU.Backend.HasCalls + "|" + ctxU.Backend.GetCalls + "|" + ctxU.Backend.SetCalls + "|" + (CallsText(ctxU) == "Has:" + ns + ":" + stateKey + "|Get:" + ns + ":" + stateKey + "|Set:" + ns + ":" + snapshotKey));
                Check("S-78 BadLocked Unknown：仍 BadLocked、RawText=null、Presence=Unknown、LoadError/Dirty/令牌不变", "BadLocked|True|Unknown|True|False|True|True",
                    svcU.Status + "|" + (svcU.RawText == null) + "|" + svcU.RawTextPresence + "|" + (svcU.LoadError == loadErrU) + "|" + svcU.IsDirty + "|" + (ReferenceEquals(svcU.CurrentToken, tokenU) && svcU.IsTokenCurrent(tokenU)) + "|" + (ctxU.Backend.MemoryGet(ns, stateKey) == illegal));

                ServiceContext ctxV = NewContext("run-78v", 3);
                ctxV.Backend.Seed(ns, stateKey, illegal);
                LunStateService svcV = ctxV.CreateService();
                svcV.OnGameLoadedNormal();
                string loadErrV = svcV.LoadError;
                SaveSessionToken tokenV = svcV.CurrentToken;
                EnableTestModeForFixture(svcV);
                ctxV.Backend.ResetCalls();
                ctxV.Backend.ThrowOnSetKeys.Add(ns + ":" + snapshotKey);
                string replacedV;
                string errorV;
                bool okV = svcV.TryForceReset(tokenV, out replacedV, out errorV);
                Check("S-78 BadLocked ValueString：快照写入失败→false、含“快照记录失败”、无状态键写入", "False|True|1|True|True",
                    okV + "|" + (errorV != null && errorV.Contains("快照记录失败")) + "|" + ctxV.Backend.SetCalls + "|" + (ctxV.Backend.MemoryGet(ns, stateKey) == illegal) + "|" + (CallsText(ctxV) == "Set:" + ns + ":" + snapshotKey));
                Check("S-78 BadLocked ValueString：仍 BadLocked、RawText=坏原文、ValueString、LoadError/Dirty/令牌不变", "BadLocked|True|ValueString|True|False|True|True",
                    svcV.Status + "|" + (svcV.RawText == illegal) + "|" + svcV.RawTextPresence + "|" + (svcV.LoadError == loadErrV) + "|" + svcV.IsDirty + "|" + (ReferenceEquals(svcV.CurrentToken, tokenV) && svcV.IsTokenCurrent(tokenV)) + "|" + (replacedV == null));
            }

            // S-79：快照读回失败（Get 抛异常 / 读回不一致）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 7 });
                ServiceContext ctx = NewContext("run-79a", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                ctx.Backend.ThrowOnGetKeys.Add(ns + ":" + snapshotKey);
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                Check("S-79a 读回抛异常→false、错误含“快照记录失败”与“读回异常”", "False|True|True|True",
                    ok + "|" + (error != null && error.Contains("快照记录失败")) + "|" + (error != null && error.Contains("读回异常")) + "|" + (replacedRaw == null));
                Check("S-79a 只发生快照 Set、未写状态键（Set=1、状态键仍 seedJson）", "1|True|True",
                    ctx.Backend.SetCalls + "|" + (CallsText(ctx) == "Set:" + ns + ":" + snapshotKey + "|Get:" + ns + ":" + snapshotKey) + "|" + (ctx.Backend.MemoryGet(ns, stateKey) == seedJson));
                Check("S-79a 状态/原文信息/ValueString/Dirty/令牌不变", "Loaded|True|ValueString|False|True|True",
                    svc.Status + "|" + (svc.RawText == seedJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError == null) + "|" + (ReferenceEquals(svc.CurrentToken, token) && svc.IsTokenCurrent(token)));
                Check("S-79a 失败日志记录", true, ctx.AllLogs().Contains("读回异常"));

                ServiceContext ctx2 = NewContext("run-79b", 2);
                ctx2.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc2 = ctx2.CreateService();
                svc2.OnGameLoadedNormal();
                SaveSessionToken token2 = svc2.CurrentToken;
                EnableTestModeForFixture(svc2);
                ctx2.Backend.ResetCalls();
                ctx2.Backend.GetOverrides[ns + ":" + snapshotKey] = "tampered-payload";
                string replaced2;
                string error2;
                bool ok2 = svc2.TryForceReset(token2, out replaced2, out error2);
                Check("S-79b 读回不一致→false、错误含“快照记录失败”与“不一致”", "False|True|True|True",
                    ok2 + "|" + (error2 != null && error2.Contains("快照记录失败")) + "|" + (error2 != null && error2.Contains("不一致")) + "|" + (replaced2 == null));
                Check("S-79b 未写状态键（Set=1、状态键仍 seedJson）", "1|True",
                    ctx2.Backend.SetCalls + "|" + (ctx2.Backend.MemoryGet(ns, stateKey) == seedJson));
                Check("S-79b 状态/原文信息/ValueString/Dirty/令牌不变", "Loaded|True|ValueString|False|True|True",
                    svc2.Status + "|" + (svc2.RawText == seedJson) + "|" + svc2.RawTextPresence + "|" + svc2.IsDirty + "|" + (svc2.LoadError == null) + "|" + (ReferenceEquals(svc2.CurrentToken, token2) && svc2.IsTokenCurrent(token2)));
            }

            // S-80：快照成功后状态键写入失败（Loaded / BadLocked）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 9 });
                ServiceContext ctx = NewContext("run-80", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                ctx.Backend.ThrowOnSetKeys.Add(ns + ":" + stateKey);
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                Check("S-80 Loaded：状态键写入抛异常→false、错误含“未确认写入”", "False|True|True",
                    ok + "|" + (error != null && error.Contains("未确认写入")) + "|" + (replacedRaw == null));
                Check("S-80 Loaded：序列 Set(快照)→Get(快照)→Set(状态键)（Set=2）", "Set:" + ns + ":" + snapshotKey + "|Get:" + ns + ":" + snapshotKey + "|Set:" + ns + ":" + stateKey + "|2",
                    CallsText(ctx) + "|" + ctx.Backend.SetCalls);
                Check("S-80 Loaded：快照已写入保留作证据、内存状态键仍 seedJson", "True|True|True",
                    ctx.Backend.MemoryHas(ns, snapshotKey) + "|" + (SnapshotFrom(ctx) != null && SnapshotFrom(ctx).StartsWith(LunStateService.PreResetSnapshotPrefix + "\n", StringComparison.Ordinal)) + "|" + (ctx.Backend.MemoryGet(ns, stateKey) == seedJson));
                LunState stateAfter;
                string copyErr;
                bool copyOk = svc.TryCopyState(token, out stateAfter, out copyErr);
                Check("S-80 Loaded：state/Status/RawText/ValueString/Dirty/LoadError/令牌全部保持", "True|Loaded|True|ValueString|False|True|True|9",
                    copyOk + "|" + svc.Status + "|" + (svc.RawText == seedJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError == null) + "|" + (ReferenceEquals(svc.CurrentToken, token) && svc.IsTokenCurrent(token)) + "|" + (copyOk ? stateAfter.Favor : -1));
                Check("S-80 Loaded：失败日志记录", true, ctx.AllLogs().Contains("未确认写入"));

                string badJson = "{\"schema\":1,\"favor\":-1}";
                ServiceContext ctxB = NewContext("run-80b", 2);
                ctxB.Backend.Seed(ns, stateKey, badJson);
                LunStateService svcB = ctxB.CreateService();
                svcB.OnGameLoadedNormal();
                string loadErrB = svcB.LoadError;
                SaveSessionToken tokenB = svcB.CurrentToken;
                EnableTestModeForFixture(svcB);
                ctxB.Backend.ResetCalls();
                ctxB.Backend.ThrowOnSetKeys.Add(ns + ":" + stateKey);
                string replacedB;
                string errorB;
                bool okB = svcB.TryForceReset(tokenB, out replacedB, out errorB);
                Check("S-80 BadLocked：状态键写入抛异常→false、含“未确认写入”、Set=2", "False|True|True|2",
                    okB + "|" + (errorB != null && errorB.Contains("未确认写入")) + "|" + (replacedB == null) + "|" + ctxB.Backend.SetCalls);
                Check("S-80 BadLocked：仍 BadLocked、RawText=坏原文、ValueString、LoadError/Dirty/令牌不变、快照保留", "BadLocked|True|ValueString|True|False|True|True",
                    svcB.Status + "|" + (svcB.RawText == badJson) + "|" + svcB.RawTextPresence + "|" + (svcB.LoadError == loadErrB) + "|" + svcB.IsDirty + "|" + (ReferenceEquals(svcB.CurrentToken, tokenB) && svcB.IsTokenCurrent(tokenB)) + "|" + (SnapshotFrom(ctxB) != null && ctxB.Backend.MemoryGet(ns, stateKey) == badJson));
                Check("S-80 BadLocked：快照内存段 not_applicable、存储段保留坏原文", "not_applicable|value_string|True",
                    PayloadField(SnapshotFrom(ctxB), "memoryStatePresence") + "|" + PayloadField(SnapshotFrom(ctxB), "storagePresence") + "|" + (DecodeBase64Utf8(PayloadField(SnapshotFrom(ctxB), "storageRawBase64")) == badJson));
            }

            // S-81：Loaded 且 RawTextPresence=KeyAbsent（无键读档）
            {
                ServiceContext ctx = NewContext("run-81", 1);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                Check("S-81 准备：无键读档→Loaded、RawText=null、Presence=KeyAbsent、Dirty=false", "Loaded|True|KeyAbsent|False",
                    svc.Status + "|" + (svc.RawText == null) + "|" + svc.RawTextPresence + "|" + svc.IsDirty);
                SaveSessionToken oldToken = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(oldToken, out replacedRaw, out error);
                string payload = SnapshotFrom(ctx);
                Check("S-81 返回 true、replacedRawText=null", "True|True|True", ok + "|" + (error == null) + "|" + (replacedRaw == null));
                Check("S-81 快照 storagePresence=absent（长度 0、Base64 空，不为 value_null）", "absent|0|True|False",
                    PayloadField(payload, "storagePresence") + "|" + PayloadField(payload, "storageRawLength") + "|" + (PayloadField(payload, "storageRawBase64") == "") + "|" + (PayloadField(payload, "storagePresence") == "value_null"));
                Check("S-81 快照 memoryStatePresence=present 且解码=默认状态 JSON", "present|True",
                    PayloadField(payload, "memoryStatePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) == defaultJson));
                Check("S-81 状态键写入默认 JSON 1 次、无额外读写（Set=2/Get=1/Has=0）", "2|1|0|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls + "|" + (ctx.Backend.SetHistory.Count == 2 && ctx.Backend.SetHistory[1].Key == ns + ":" + stateKey && ctx.Backend.SetHistory[1].Value == defaultJson));
                Check("S-81 重置后：Loaded、RawText=默认、ValueString、Dirty=false、新令牌有效、旧令牌已失效", "Loaded|True|ValueString|False|True|False",
                    svc.Status + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + svc.IsTokenCurrent(svc.CurrentToken) + "|" + svc.IsTokenCurrent(oldToken));
                Check("S-81 日志明确“已确认状态键不存在”与 storagePresence=absent", "True|True",
                    ctx.AllLogs().Contains("已确认状态键不存在") + "|" + ctx.AllLogs().Contains("storagePresence=absent"));
            }

            // S-82：默认目标符合 LunStateCodec 规范且为独立提交对象
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 21, Addiction = 2 });
                ServiceContext ctx = NewContext("run-82", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token0 = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token0, out replacedRaw, out error);

                LunState parsed;
                string parseErr;
                bool parsedOk = LunStateCodec.TryDeserialize(svc.RawText, out parsed, out parseErr) && parsed != null;
                Check("S-82 重置成功且默认 JSON 可经 LunStateCodec.TryDeserialize 成功", "True|True", ok + "|" + parsedOk);
                string scalarSummary = parsedOk
                    ? parsed.Schema + "|" + parsed.Phase + "|" + (parsed.Line.Length == 0 ? "unset" : parsed.Line) + "|" + parsed.Favor + "|" + parsed.Addiction + "|" + Fmt(parsed.Exposure)
                        + "|" + parsed.FrozenUntilDay + "|" + parsed.LastExposureTickDay + "|" + parsed.Rank + "|" + parsed.LastVisitDay
                        + "|" + parsed.PendingAddictionDelta + "|" + parsed.PendingAddictionReduction + "|" + parsed.ThanksPending + "|" + parsed.LowPotencyFeedbackPending
                        + "|" + parsed.InspectionReplaceArmed + "|" + parsed.EvidenceRemoveDay + "|" + parsed.ContrabandTotal + "|" + parsed.PatrolOpp7 + "|" + parsed.DeathPending + "|" + parsed.LunDead
                    : "parse-failed";
                Check("S-82 默认字段等于 new LunState()（schema=1/pre/未定线/全 0/false/patrolOpp7=disabled）",
                    "1|pre|unset|0|0|0.0|0|0|0|0|0|0|False|False|False|0|0|disabled|False|False", scalarSummary);
                bool oppsDefault = parsedOk && parsed.Opps != null && parsed.Opps.Length == 6;
                if (oppsDefault)
                {
                    for (int i = 0; i < parsed.Opps.Length; i++)
                    {
                        Opportunity opp = parsed.Opps[i];
                        if (opp == null || opp.State != OpportunityStates.Locked || opp.Day != 0)
                        {
                            oppsDefault = false;
                        }
                    }
                }
                Check("S-82 opps：6 项全为 locked/day=0；pendingReport/visit/inspection/routineReview/reviewFlags 均 null；stashDeliveries 空", "True|True|True|True|True|True|True|True",
                    oppsDefault + "|" + (parsedOk && parsed.PendingReport == null) + "|" + (parsedOk && parsed.Visit == null) + "|" + (parsedOk && parsed.Inspection == null) + "|" + (parsedOk && parsed.RoutineReview == null) + "|" + (parsedOk && parsed.ReviewFlags == null) + "|" + (parsedOk && parsed.StashDeliveries != null && parsed.StashDeliveries.Count == 0) + "|" + (parsedOk && SerializeOrNull(parsed) == svc.RawText));

                LunState copy1;
                string copy1Err;
                bool copy1Ok = svc.TryCopyState(svc.CurrentToken, out copy1, out copy1Err);
                copy1.Favor = 99;
                copy1.Exposure = 30.0;
                copy1.Opps[0].State = OpportunityStates.Done;
                copy1.Opps[0].Day = 7;
                LunState copy2;
                string copy2Err;
                bool copy2Ok = svc.TryCopyState(svc.CurrentToken, out copy2, out copy2Err);
                Check("S-82 正式状态与副本隔离：改副本后正式仍默认（Favor=0/Exposure=0/opp0=locked/0），副本为不同实例", "True|True|True|0|0.0|locked|0|True",
                    copy1Ok + "|" + copy2Ok + "|" + (!ReferenceEquals(copy1, copy2)) + "|" + (copy2Ok ? copy2.Favor : -1) + "|" + (copy2Ok ? Fmt(copy2.Exposure) : "?") + "|" + (copy2Ok ? copy2.Opps[0].State : "?") + "|" + (copy2Ok ? copy2.Opps[0].Day : -1) + "|" + (copy2Ok && SerializeOrNull(copy2) == svc.RawText));
            }

            // S-83：成功后的令牌语义；失败路径不换令牌
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 3 });
                ServiceContext ctx = NewContext("run-83", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token0 = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                string replacedRaw;
                string error;
                svc.TryForceReset(token0, out replacedRaw, out error);
                SaveSessionToken token1 = svc.CurrentToken;
                Check("S-83 成功后：旧令牌 IsTokenCurrent=false；新令牌非空、非同一引用、代次更高、IsTokenCurrent=true", "False|True|True|True|True",
                    svc.IsTokenCurrent(token0) + "|" + (token1 != null) + "|" + (token1 != null && !ReferenceEquals(token1, token0)) + "|" + (token1 != null && token1.Generation > token0.Generation) + "|" + svc.IsTokenCurrent(token1));

                int setsAfterReset = ctx.Backend.SetCalls;
                LunState copyOld;
                string copyOldErr;
                string mutateOldErr;
                string saveOldErr;
                bool copyOldOk = svc.TryCopyState(token0, out copyOld, out copyOldErr);
                bool mutateOldOk = svc.TryMutate(token0, s => s.Favor = 66, out mutateOldErr);
                bool saveOldOk = svc.TrySave(token0, out saveOldErr);
                Check("S-83 旧令牌 TryCopyState/TryMutate/TrySave 全拒且无新增写入", "False|False|False|" + setsAfterReset,
                    copyOldOk + "|" + mutateOldOk + "|" + saveOldOk + "|" + ctx.Backend.SetCalls);

                LunState copyNew;
                string copyNewErr;
                string mutateNewErr;
                string saveNewErr;
                bool copyNewOk = svc.TryCopyState(token1, out copyNew, out copyNewErr);
                bool mutateNewOk = svc.TryMutate(token1, s => s.Favor = 21, out mutateNewErr);
                bool saveNewOk = svc.TrySave(token1, out saveNewErr);
                Check("S-83 新令牌可正常 TryCopyState/TryMutate/TrySave（Set=重置 2+保存 1=3）", "True|True|True|3|False",
                    copyNewOk + "|" + mutateNewOk + "|" + saveNewOk + "|" + ctx.Backend.SetCalls + "|" + svc.IsTokenCurrent(token0));

                ServiceContext ctxFail = NewContext("run-83f", 2);
                ctxFail.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svcFail = ctxFail.CreateService();
                svcFail.OnGameLoadedNormal();
                SaveSessionToken tokenF = svcFail.CurrentToken;
                EnableTestModeForFixture(svcFail);
                ctxFail.Backend.ThrowOnSetKeys.Add(ns + ":" + snapshotKey);
                string replacedF;
                string errorF;
                bool okF = svcFail.TryForceReset(tokenF, out replacedF, out errorF);
                Check("S-83 失败路径（快照写入失败）不换令牌：CurrentToken 仍为原引用且有效", "False|True|True|True",
                    okF + "|" + ReferenceEquals(svcFail.CurrentToken, tokenF) + "|" + svcFail.IsTokenCurrent(tokenF) + "|" + (svcFail.CurrentToken.Generation == tokenF.Generation));
            }

            // S-84：成功后 Dirty 提交语义、保存与再次重置（双段快照）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 10 });
                ServiceContext ctx = NewContext("run-84", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token0 = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                string replaced0;
                string error0;
                bool ok0 = svc.TryForceReset(token0, out replaced0, out error0);
                SaveSessionToken token1 = svc.CurrentToken;
                Check("S-84 首次重置成功：Dirty=false、RawText=默认、ValueString", "True|False|True|ValueString",
                    ok0 + "|" + svc.IsDirty + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence);

                ctx.Backend.ResetCalls();
                string saveErr;
                bool saveOk = svc.TrySave(token1, out saveErr);
                Check("S-84 新令牌 TrySave 成功：Set=1、RawText 仍默认、Dirty=false、令牌未换", "True|1|True|False|True",
                    saveOk + "|" + ctx.Backend.SetCalls + "|" + (svc.RawText == defaultJson) + "|" + svc.IsDirty + "|" + ReferenceEquals(svc.CurrentToken, token1));

                string mutateErr;
                bool mutateOk = svc.TryMutate(token1, s => { s.Favor = 55; s.Exposure = 2.5; }, out mutateErr);
                Check("S-84 TryMutate 后 Dirty=true、RawText 仍默认（未保存）", "True|True|True",
                    mutateOk + "|" + svc.IsDirty + "|" + (svc.RawText == defaultJson));

                LunState dirtyCopy;
                string copyErr;
                svc.TryCopyState(token1, out dirtyCopy, out copyErr);
                string expectedSecondMemoryJson = SerializeOrNull(dirtyCopy);

                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                string replaced1;
                string error1;
                bool ok1 = svc.TryForceReset(token1, out replaced1, out error1);
                string payload = SnapshotFrom(ctx);
                Check("S-84 再次重置成功：replacedRawText=上次默认 JSON、Set=2", "True|True|True|True|2",
                    ok1 + "|" + (error1 == null) + "|" + string.Equals(replaced1, defaultJson, StringComparison.Ordinal) + "|" + (ctx.Backend.SetHistory.Count == 2) + "|" + ctx.Backend.SetCalls);
                Check("S-84 再次重置快照：存储段=上次默认 JSON（value_string）、内存段=含新修改的当前状态 JSON（present、两段不同）", "value_string|True|present|True|True",
                    PayloadField(payload, "storagePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "storageRawBase64")) == defaultJson)
                    + "|" + PayloadField(payload, "memoryStatePresence") + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) == expectedSecondMemoryJson)
                    + "|" + (DecodeBase64Utf8(PayloadField(payload, "memoryStateBase64")) != defaultJson));
                Check("S-84 再次重置元数据：statusBefore=Loaded、dirtyBefore=true", "Loaded|true",
                    PayloadField(payload, "statusBefore") + "|" + PayloadField(payload, "dirtyBefore"));
                Check("S-84 再次重置后：Dirty=false、RawText=默认、ValueString；旧令牌失效、新令牌有效且代次更高", "False|True|ValueString|False|False|True",
                    svc.IsDirty + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence + "|" + svc.IsTokenCurrent(token1) + "|" + ReferenceEquals(svc.CurrentToken, token1) + "|" + (svc.CurrentToken.Generation > token1.Generation && svc.IsTokenCurrent(svc.CurrentToken)));
            }

            // S-85：命名空间/其他键隔离、不删键不写 null/空串；状态读取不读快照键
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 11 });
                ServiceContext ctx = NewContext("run-85", 5);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                ctx.Backend.Seed(ns, "other_key", "other-value");
                ctx.Backend.Seed("other_mod", stateKey, "other-mod-value");
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                string payload = SnapshotFrom(ctx);

                Check("S-85 重置成功；其他同命名空间键与其他模组同名键内容不变", "True|True|other-value|other-mod-value|True|True",
                    ok + "|" + (ctx.Backend.MemoryHas(ns, "other_key") && ctx.Backend.MemoryHas("other_mod", stateKey))
                    + "|" + ctx.Backend.MemoryGet(ns, "other_key") + "|" + ctx.Backend.MemoryGet("other_mod", stateKey)
                    + "|" + (ctx.Backend.MemoryHas(ns, stateKey) && ctx.Backend.MemoryHas(ns, snapshotKey))
                    + "|" + (ctx.Backend.DiskGet(ns, "other_key") == "other-value" && ctx.Backend.DiskGet("other_mod", stateKey) == "other-mod-value"));
                bool allInNamespace = ctx.Backend.SetHistory.Count == 2;
                bool noNullOrEmpty = true;
                for (int i = 0; i < ctx.Backend.SetHistory.Count; i++)
                {
                    if (!ctx.Backend.SetHistory[i].Key.StartsWith(ns + ":", StringComparison.Ordinal)
                        || string.IsNullOrEmpty(ctx.Backend.SetHistory[i].Value))
                    {
                        allInNamespace = false;
                    }

                    if (ctx.Backend.SetHistory[i].Key.Contains(ns + ":" + snapshotKey) || ctx.Backend.SetHistory[i].Key.Contains(ns + ":" + stateKey))
                    {
                        // 正常范围内
                    }
                    else
                    {
                        allInNamespace = false;
                    }
                }

                Check("S-85 仅写快照键+状态键各 1 次、均在本命名空间、均非 null/空串、无删键/写其他键", "True|True",
                    allInNamespace + "|" + noNullOrEmpty);

                string payloadBefore = payload;
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                Check("S-85 再次读档只读 StateKey（不因快照键误判坏档、不影响 RawTextPresence、快照不被读取/改写）", "Loaded|True|ValueString|False|Has:" + ns + ":" + stateKey + "|Get:" + ns + ":" + stateKey + "|True",
                    svc.Status + "|" + (svc.RawText == defaultJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + CallsText(ctx) + "|" + (SnapshotFrom(ctx) == payloadBefore));
            }

            // S-86：BadLocked Unknown（Has/Get 抛异常）重试读取成功三态（a 非法串 / b 键不存在 / c 读到 null / d 读到空串）
            {
                string illegal = "{\"schema\":1,\"favor\":-1}";

                // a：Has 抛异常 → 重试 Has=true、Get 返回非法字符串
                ServiceContext ctxA = NewContext("run-86a", 1);
                ctxA.Backend.Seed(ns, stateKey, illegal);
                ctxA.Backend.ThrowOnHas = true;
                LunStateService svcA = ctxA.CreateService();
                svcA.OnGameLoadedNormal();
                ctxA.Backend.ThrowOnHas = false;
                SaveSessionToken tokenA = svcA.CurrentToken;
                EnableTestModeForFixture(svcA);
                Check("S-86a 重试前：仍 BadLocked、RawText=null、Presence=Unknown、原 LoadError 非空", "BadLocked|True|Unknown|True",
                    svcA.Status + "|" + (svcA.RawText == null) + "|" + svcA.RawTextPresence + "|" + (!string.IsNullOrEmpty(svcA.LoadError)));
                ctxA.Backend.ResetCalls();
                string replacedA;
                string errorA;
                bool okA = svcA.TryForceReset(tokenA, out replacedA, out errorA);
                string payloadA = SnapshotFrom(ctxA);
                Check("S-86a 重试确认 value_string 后重置成功：replacedRaw=非法串、快照存储段 value_string 解码一致、内存段 not_applicable", "True|True|value_string|True|not_applicable",
                    okA + "|" + string.Equals(replacedA, illegal, StringComparison.Ordinal) + "|" + PayloadField(payloadA, "storagePresence") + "|" + (DecodeBase64Utf8(PayloadField(payloadA, "storageRawBase64")) == illegal) + "|" + PayloadField(payloadA, "memoryStatePresence"));
                Check("S-86a 重试只读确认→快照→状态键 各 1 次（Has=1/Get=2/Set=2）", "Has:" + ns + ":" + stateKey + "|Get:" + ns + ":" + stateKey + "|Set:" + ns + ":" + snapshotKey + "|Get:" + ns + ":" + snapshotKey + "|Set:" + ns + ":" + stateKey + "|1|2|2",
                    CallsText(ctxA) + "|" + ctxA.Backend.HasCalls + "|" + ctxA.Backend.GetCalls + "|" + ctxA.Backend.SetCalls);
                Check("S-86a 重置后：Loaded、RawText=默认、ValueString、Dirty=false、LoadError=null、新令牌有效、旧令牌失效", "Loaded|True|ValueString|False|True|True|False",
                    svcA.Status + "|" + (svcA.RawText == defaultJson) + "|" + svcA.RawTextPresence + "|" + svcA.IsDirty + "|" + (svcA.LoadError == null) + "|" + svcA.IsTokenCurrent(svcA.CurrentToken) + "|" + svcA.IsTokenCurrent(tokenA));
                Check("S-86a 日志记录重试确认结果（value_string 与原文）", true, ctxA.AllLogs().Contains("storagePresence=value_string") && ctxA.AllLogs().Contains(illegal));

                // b：Has 抛异常 → 重试 Has=false（键不存在）
                ServiceContext ctxB = NewContext("run-86b", 2);
                ctxB.Backend.ThrowOnHas = true;
                LunStateService svcB = ctxB.CreateService();
                svcB.OnGameLoadedNormal();
                ctxB.Backend.ThrowOnHas = false;
                SaveSessionToken tokenB = svcB.CurrentToken;
                EnableTestModeForFixture(svcB);
                ctxB.Backend.ResetCalls();
                string replacedB;
                string errorB;
                bool okB = svcB.TryForceReset(tokenB, out replacedB, out errorB);
                string payloadB = SnapshotFrom(ctxB);
                Check("S-86b 重试确认键不存在：重置成功、replacedRaw=null、存储段 absent（长度 0）、内存段 not_applicable（BadLocked 起点、长度 0）", "True|True|absent|0|not_applicable|0",
                    okB + "|" + (errorB == null && replacedB == null) + "|" + PayloadField(payloadB, "storagePresence") + "|" + PayloadField(payloadB, "storageRawLength") + "|" + PayloadField(payloadB, "memoryStatePresence") + "|" + PayloadField(payloadB, "memoryStateLength"));
                Check("S-86b 仅快照+状态键各写 1 次（Set=2/Get=1/Has=1）且状态正确", "2|1|1|Loaded|True|ValueString|False",
                    ctxB.Backend.SetCalls + "|" + ctxB.Backend.GetCalls + "|" + ctxB.Backend.HasCalls + "|" + svcB.Status + "|" + (svcB.RawText == defaultJson) + "|" + svcB.RawTextPresence + "|" + svcB.IsDirty);

                // c：Get 抛异常 → 重试 Has=true、Get 返回 null（ValueNull）
                ServiceContext ctxC = NewContext("run-86c", 3);
                ctxC.Backend.Seed(ns, stateKey, null);
                ctxC.Backend.ThrowOnGet = true;
                LunStateService svcC = ctxC.CreateService();
                svcC.OnGameLoadedNormal();
                Check("S-86c 重试前：内存键存在（值为 null），BadLocked/Unknown", "BadLocked|True|Unknown|True",
                    svcC.Status + "|" + (svcC.RawText == null) + "|" + svcC.RawTextPresence + "|" + ctxC.Backend.MemoryHas(ns, stateKey));
                ctxC.Backend.ThrowOnGet = false;
                SaveSessionToken tokenC = svcC.CurrentToken;
                EnableTestModeForFixture(svcC);
                ctxC.Backend.ResetCalls();
                string replacedC;
                string errorC;
                bool okC = svcC.TryForceReset(tokenC, out replacedC, out errorC);
                string payloadC = SnapshotFrom(ctxC);
                Check("S-86c 重试成功读到 null→storagePresence=value_null（长度 0/Base64 空、区别于 absent）、replacedRaw=null、重置成功", "True|value_null|0|True|True|True",
                    okC + "|" + PayloadField(payloadC, "storagePresence") + "|" + PayloadField(payloadC, "storageRawLength") + "|" + (PayloadField(payloadC, "storageRawBase64") == "") + "|" + (replacedC == null) + "|" + (PayloadField(payloadC, "memoryStatePresence") == "not_applicable"));
                Check("S-86c 仅快照+状态键各写 1 次（Set=2/Get=2/Has=1）且状态正确", "2|2|1|Loaded|True|ValueString|False",
                    ctxC.Backend.SetCalls + "|" + ctxC.Backend.GetCalls + "|" + ctxC.Backend.HasCalls + "|" + svcC.Status + "|" + (svcC.RawText == defaultJson) + "|" + svcC.RawTextPresence + "|" + svcC.IsDirty);

                // d：Get 抛异常 → 重试 Has=true、Get 返回空串 ""（ValueString，区别于 null/absent）
                ServiceContext ctxD = NewContext("run-86d", 4);
                ctxD.Backend.Seed(ns, stateKey, "");
                ctxD.Backend.ThrowOnGet = true;
                LunStateService svcD = ctxD.CreateService();
                svcD.OnGameLoadedNormal();
                ctxD.Backend.ThrowOnGet = false;
                SaveSessionToken tokenD = svcD.CurrentToken;
                EnableTestModeForFixture(svcD);
                ctxD.Backend.ResetCalls();
                string replacedD;
                string errorD;
                bool okD = svcD.TryForceReset(tokenD, out replacedD, out errorD);
                string payloadD = SnapshotFrom(ctxD);
                Check("S-86d 空串：storagePresence=value_string（长度 0/Base64 空，区别于 null/absent）、replacedRaw=\"\"（非 null）、重置成功", "True|value_string|0|True|True|True|True",
                    okD + "|" + PayloadField(payloadD, "storagePresence") + "|" + PayloadField(payloadD, "storageRawLength") + "|" + (PayloadField(payloadD, "storageRawBase64") == "") + "|" + (replacedD == "" && replacedD != null) + "|" + (PayloadField(payloadD, "memoryStatePresence") == "not_applicable") + "|" + (errorD == null));
                Check("S-86d 仅快照+状态键各写 1 次（Set=2/Get=2/Has=1）且状态正确", "2|2|1|Loaded|True|ValueString|False",
                    ctxD.Backend.SetCalls + "|" + ctxD.Backend.GetCalls + "|" + ctxD.Backend.HasCalls + "|" + svcD.Status + "|" + (svcD.RawText == defaultJson) + "|" + svcD.RawTextPresence + "|" + svcD.IsDirty);
            }

            // S-87：BadLocked Unknown 重试仍失败（A/B/C 三种）
            {
                // A：Has 抛异常后重试 Has 仍抛异常
                ServiceContext ctxA = NewContext("run-87a", 1);
                ctxA.Backend.ThrowOnHas = true;
                LunStateService svcA = ctxA.CreateService();
                svcA.OnGameLoadedNormal();
                string loadErrA = svcA.LoadError;
                SaveSessionToken tokenA = svcA.CurrentToken;
                EnableTestModeForFixture(svcA);
                ctxA.Backend.ResetCalls();
                string replacedA;
                string errorA;
                bool okA = svcA.TryForceReset(tokenA, out replacedA, out errorA);
                Check("S-87A 重试 Has 仍抛异常：false、错误含“原始存档内容未能确认”", "False|True|True",
                    okA + "|" + (errorA != null && errorA.Contains("原始存档内容未能确认")) + "|" + (replacedA == null));
                Check("S-87A Set=0、Has 重试 1 次、Get=0、仍 BadLocked/Unknown/Raw=null、LoadError/Dirty/令牌不变", "0|1|0|BadLocked|Unknown|True|True|False|True|True",
                    ctxA.Backend.SetCalls + "|" + ctxA.Backend.HasCalls + "|" + ctxA.Backend.GetCalls + "|" + svcA.Status + "|" + svcA.RawTextPresence + "|" + (svcA.RawText == null) + "|" + (svcA.LoadError == loadErrA) + "|" + svcA.IsDirty + "|" + (ReferenceEquals(svcA.CurrentToken, tokenA) && svcA.IsTokenCurrent(tokenA)) + "|" + (ReadServiceState(svcA) == null));
                Check("S-87A 日志记录重试失败与拒绝结果", "True|True",
                    ctxA.AllLogs().Contains("原始存档内容未能确认") + "|" + ctxA.AllLogs().Contains("强制重置失败"));

                // B：Get 抛异常（读档时）后重试 Has=true、Get 仍抛异常
                ServiceContext ctxB = NewContext("run-87b", 2);
                ctxB.Backend.Seed(ns, stateKey, "{\"schema\":1,\"favor\":-1}");
                ctxB.Backend.ThrowOnGet = true;
                LunStateService svcB = ctxB.CreateService();
                svcB.OnGameLoadedNormal();
                string loadErrB = svcB.LoadError;
                SaveSessionToken tokenB = svcB.CurrentToken;
                EnableTestModeForFixture(svcB);
                ctxB.Backend.ResetCalls();
                string replacedB;
                string errorB;
                bool okB = svcB.TryForceReset(tokenB, out replacedB, out errorB);
                Check("S-87B 重试 Get 仍抛异常：false、错误含“原始存档内容未能确认”、Set=0、Has=1/Get=1", "False|True|True|0|1|1",
                    okB + "|" + (errorB != null && errorB.Contains("原始存档内容未能确认")) + "|" + (replacedB == null) + "|" + ctxB.Backend.SetCalls + "|" + ctxB.Backend.HasCalls + "|" + ctxB.Backend.GetCalls);
                Check("S-87B 仍 BadLocked/Unknown/Raw=null、LoadError/Dirty/令牌不变、无 State 可读", "BadLocked|Unknown|True|True|False|True|True",
                    svcB.Status + "|" + svcB.RawTextPresence + "|" + (svcB.RawText == null) + "|" + (svcB.LoadError == loadErrB) + "|" + svcB.IsDirty + "|" + (ReferenceEquals(svcB.CurrentToken, tokenB) && svcB.IsTokenCurrent(tokenB)) + "|" + (ReadServiceState(svcB) == null));

                // C：Has 抛异常（读档时）后重试 Has=true、Get 抛异常
                ServiceContext ctxC = NewContext("run-87c", 3);
                ctxC.Backend.Seed(ns, stateKey, "{\"schema\":1,\"favor\":-1}");
                ctxC.Backend.ThrowOnHas = true;
                LunStateService svcC = ctxC.CreateService();
                svcC.OnGameLoadedNormal();
                string loadErrC = svcC.LoadError;
                ctxC.Backend.ThrowOnHas = false;
                ctxC.Backend.ThrowOnGet = true;
                SaveSessionToken tokenC = svcC.CurrentToken;
                EnableTestModeForFixture(svcC);
                ctxC.Backend.ResetCalls();
                string replacedC;
                string errorC;
                bool okC = svcC.TryForceReset(tokenC, out replacedC, out errorC);
                Check("S-87C 重试 Has=true 后 Get 抛异常：false、错误含“原始存档内容未能确认”、Set=0、Has=1/Get=1", "False|True|True|0|1|1",
                    okC + "|" + (errorC != null && errorC.Contains("原始存档内容未能确认")) + "|" + (replacedC == null) + "|" + ctxC.Backend.SetCalls + "|" + ctxC.Backend.HasCalls + "|" + ctxC.Backend.GetCalls);
                Check("S-87C 仍 BadLocked/Unknown/Raw=null、LoadError/Dirty/令牌不变、无 State 可读", "BadLocked|Unknown|True|True|False|True|True",
                    svcC.Status + "|" + svcC.RawTextPresence + "|" + (svcC.RawText == null) + "|" + (svcC.LoadError == loadErrC) + "|" + svcC.IsDirty + "|" + (ReferenceEquals(svcC.CurrentToken, tokenC) && svcC.IsTokenCurrent(tokenC)) + "|" + (ReadServiceState(svcC) == null));
            }

            // S-88：快照 payload 三态与双段结构（absent / value_null / value_string 非空 / value_string 空串；present / not_applicable）
            {
                string badJson = "{\"schema\":1,\"favor\":-1}";

                // absent（无键 Loaded，内存默认）
                ServiceContext ctxAbsent = NewContext("run-88a", 1);
                LunStateService svcAbsent = ctxAbsent.CreateService();
                svcAbsent.OnGameLoadedNormal();
                EnableTestModeForFixture(svcAbsent);
                ctxAbsent.Backend.ResetCalls();
                string tmp;
                string errTmp;
                svcAbsent.TryForceReset(svcAbsent.CurrentToken, out tmp, out errTmp);
                string pAbsent = SnapshotFrom(ctxAbsent);

                // value_null（Get 返回 null 的 BadLocked，内存 not_applicable）
                ServiceContext ctxNull = NewContext("run-88n", 2);
                ctxNull.Backend.Seed(ns, stateKey, null);
                LunStateService svcNull = ctxNull.CreateService();
                svcNull.OnGameLoadedNormal();
                EnableTestModeForFixture(svcNull);
                ctxNull.Backend.ResetCalls();
                bool okNull = svcNull.TryForceReset(svcNull.CurrentToken, out tmp, out errTmp);
                string pNull = SnapshotFrom(ctxNull);

                // value_string 非空（非法 JSON 的 BadLocked，内存 not_applicable）
                ServiceContext ctxNonEmpty = NewContext("run-88s", 3);
                ctxNonEmpty.Backend.Seed(ns, stateKey, badJson);
                LunStateService svcNonEmpty = ctxNonEmpty.CreateService();
                svcNonEmpty.OnGameLoadedNormal();
                EnableTestModeForFixture(svcNonEmpty);
                ctxNonEmpty.Backend.ResetCalls();
                bool okNonEmpty = svcNonEmpty.TryForceReset(svcNonEmpty.CurrentToken, out tmp, out errTmp);
                string pNonEmpty = SnapshotFrom(ctxNonEmpty);

                // value_string 空串 ""（BadLocked，内存 not_applicable）
                ServiceContext ctxEmpty = NewContext("run-88e", 4);
                ctxEmpty.Backend.Seed(ns, stateKey, "");
                LunStateService svcEmpty = ctxEmpty.CreateService();
                svcEmpty.OnGameLoadedNormal();
                EnableTestModeForFixture(svcEmpty);
                ctxEmpty.Backend.ResetCalls();
                bool okEmpty = svcEmpty.TryForceReset(svcEmpty.CurrentToken, out tmp, out errTmp);
                string pEmpty = SnapshotFrom(ctxEmpty);

                // Loaded Dirty=true（内存 present 且与存储段不同）
                ServiceContext ctxDirty = NewContext("run-88d", 5);
                string seedJson = SerializeOrNull(new LunState { Favor = 10 });
                ctxDirty.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svcDirty = ctxDirty.CreateService();
                svcDirty.OnGameLoadedNormal();
                SaveSessionToken tokenDirty = svcDirty.CurrentToken;
                EnableTestModeForFixture(svcDirty);
                svcDirty.TryMutate(tokenDirty, s => s.Favor = 88, out errTmp);
                LunState dirtyCopy;
                svcDirty.TryCopyState(tokenDirty, out dirtyCopy, out errTmp);
                string dirtyJson = SerializeOrNull(dirtyCopy);
                ctxDirty.Backend.ResetCalls();
                bool okDirty = svcDirty.TryForceReset(tokenDirty, out tmp, out errTmp);
                string pDirty = SnapshotFrom(ctxDirty);

                Check("S-88 五次重置均成功且 payload 非空、首行均为固定前缀", "True|True|True|True|True|True",
                    okNull + "|" + okNonEmpty + "|" + okEmpty + "|" + okDirty + "|" + (pDirty != null && pDirty.StartsWith(LunStateService.PreResetSnapshotPrefix + "\n", StringComparison.Ordinal)) + "|" + (pAbsent != null && pNull != null && pNonEmpty != null && pEmpty != null));
                Check("S-88 存储三态精确互斥：absent/value_null/value_string/value_string(空串)", "absent|value_null|value_string|value_string",
                    PayloadField(pAbsent, "storagePresence") + "|" + PayloadField(pNull, "storagePresence") + "|" + PayloadField(pNonEmpty, "storagePresence") + "|" + PayloadField(pEmpty, "storagePresence"));
                Check("S-88 absent 与 value_null 长度 0/Base64 空但 presence 不同；空串为 value_string 长度 0/Base64 空（≠ null/absent）", "0|0|True|True|True|True|0||True",
                    PayloadField(pAbsent, "storageRawLength") + "|" + PayloadField(pNull, "storageRawLength")
                    + "|" + (PayloadField(pAbsent, "storageRawBase64") == "") + "|" + (PayloadField(pNull, "storageRawBase64") == "")
                    + "|" + (PayloadField(pAbsent, "storagePresence") != PayloadField(pNull, "storagePresence"))
                    + "|" + (PayloadField(pEmpty, "storagePresence") == "value_string" && PayloadField(pEmpty, "storagePresence") != PayloadField(pNull, "storagePresence"))
                    + "|" + PayloadField(pEmpty, "storageRawLength") + "|" + PayloadField(pEmpty, "storageRawBase64")
                    + "|" + (PayloadField(pEmpty, "storageRawBase64") == ""));
                Check("S-88 value_string 非空：长度与 Base64 解码逐字符等于 badJson", true,
                    PayloadField(pNonEmpty, "storageRawLength") == badJson.Length.ToString() && (DecodeBase64Utf8(PayloadField(pNonEmpty, "storageRawBase64")) == badJson));
                Check("S-88 内存段：absent→present(默认 JSON)、value_null/non-empty/empty→not_applicable(长度0/Base64空)", "present|True|not_applicable|not_applicable|not_applicable|0|True",
                    PayloadField(pAbsent, "memoryStatePresence") + "|" + (DecodeBase64Utf8(PayloadField(pAbsent, "memoryStateBase64")) == defaultJson)
                    + "|" + PayloadField(pNull, "memoryStatePresence") + "|" + PayloadField(pNonEmpty, "memoryStatePresence") + "|" + PayloadField(pEmpty, "memoryStatePresence")
                    + "|" + PayloadField(pNull, "memoryStateLength") + "|" + (PayloadField(pNull, "memoryStateBase64") == "" && PayloadField(pNonEmpty, "memoryStateBase64") == "" && PayloadField(pEmpty, "memoryStateBase64") == ""));
                Check("S-88 Dirty 示例：存储段与内存段内容不同且分段分明（storage=seedJson、memory=dirtyJson）", "value_string|present|True|True|True",
                    PayloadField(pDirty, "storagePresence") + "|" + PayloadField(pDirty, "memoryStatePresence")
                    + "|" + (DecodeBase64Utf8(PayloadField(pDirty, "storageRawBase64")) == seedJson)
                    + "|" + (DecodeBase64Utf8(PayloadField(pDirty, "memoryStateBase64")) == dirtyJson)
                    + "|" + (PayloadField(pDirty, "storageRawBase64") != PayloadField(pDirty, "memoryStateBase64") && dirtyJson != seedJson));
                DateTime dirtyUtc;
                bool dirtyUtcOk = DateTime.TryParse(PayloadField(pDirty, "capturedUtc"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dirtyUtc) && dirtyUtc.Kind == DateTimeKind.Utc;
                Check("S-88 Dirty 元数据完整：capturedUtc(UTC)/statusBefore=Loaded/dirtyBefore=true/slotId=5/runId=run-88d/tokenGeneration", "True|Loaded|true|5|run-88d|" + tokenDirty.Generation,
                    dirtyUtcOk + "|" + PayloadField(pDirty, "statusBefore") + "|" + PayloadField(pDirty, "dirtyBefore") + "|" + PayloadField(pDirty, "slotId") + "|" + PayloadField(pDirty, "runId") + "|" + PayloadField(pDirty, "tokenGeneration"));
                Check("S-88 日志同时含两段标签（存储原文段/内存状态段）且不混写", "True|True",
                    ctxDirty.AllLogs().Contains("[存储原文段]") + "|" + ctxDirty.AllLogs().Contains("[内存状态段]"));
            }

            // S-89：Loaded 且 Dirty=true 时当前内存状态序列化失败（测试专用反射注入不合法内存状态）→ 拒绝重置
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 5 });
                ServiceContext ctx = NewContext("run-89", 6);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                EnableTestModeForFixture(svc);
                string mutateErr;
                bool mutated = svc.TryMutate(token, s => s.Favor = 66, out mutateErr);
                FieldInfo stateField = typeof(LunStateService).GetField("state", BindingFlags.NonPublic | BindingFlags.Instance);
                object injected = new LunState { Favor = 999 };
                stateField.SetValue(svc, injected);

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);

                Check("S-89 准备：Dirty=true，反射注入后的内部 state 引用为注入对象", "True|True|True",
                    mutated + "|" + svc.IsDirty + "|" + ReferenceEquals(stateField.GetValue(svc), injected));
                Check("S-89 返回 false、错误含“当前内存状态序列化失败”、replacedRaw=null、无异常外抛", "False|True|True",
                    ok + "|" + (error != null && error.Contains("当前内存状态序列化失败")) + "|" + (replacedRaw == null));
                Check("S-89 在任何存储写入前拒绝：Set=0/Get=0/Has=0、无快照与状态键写入", "0|0|0|False|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls + "|" + ctx.Backend.MemoryHas(ns, snapshotKey) + "|" + (ctx.Backend.MemoryGet(ns, stateKey) == seedJson));
                Check("S-89 内部 state 仍为注入对象、Status=Loaded、RawText 不变、Presence=ValueString、Dirty=true、LoadError=null", "True|Loaded|True|ValueString|True|True",
                    ReferenceEquals(stateField.GetValue(svc), injected) + "|" + svc.Status + "|" + (svc.RawText == seedJson) + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError == null));
                Check("S-89 当前令牌保持原引用且仍有效、代次未变", "True|True|True",
                    ReferenceEquals(svc.CurrentToken, token) + "|" + svc.IsTokenCurrent(token) + "|" + (svc.CurrentToken.Generation == token.Generation));
                Check("S-89 日志记录失败结果（含“当前内存状态序列化失败”）", true, ctx.AllLogs().Contains("当前内存状态序列化失败"));
            }
        }

        private static void TestPanelActionConfirmState()
        {
            Section("24. 确认状态机与入口令牌解析（S-90–S-97，窗口 15 秒，绑定令牌/store/runID/slot/代次）");

            GuardFakeStore storeA = new GuardFakeStore { RunId = "run-panel", SlotId = 1 };
            SaveSessionToken tokenA = new SaveSessionToken(5, "run-panel", 1, storeA);
            DateTime t0 = new DateTime(2026, 12, 26, 4, 0, 0, DateTimeKind.Utc);

            // S-90：未武装/非法武装/入口 helper
            {
                F9ConfirmState st = new F9ConfirmState();
                SaveSessionToken confirmed;
                string error;
                bool confirmOk = st.TryConfirm(F9ConfirmAction.ForceReset, t0, tokenA, t => true, out confirmed, out error);
                Check("S-90 未武装确认返回 false、无令牌输出、错误非空、保持未武装", "False|True|True|False",
                    confirmOk + "|" + (confirmed == null) + "|" + (error != null && error.Length > 0) + "|" + st.IsArmed);

                string armErr1;
                bool noneArm = st.TryArm(F9ConfirmAction.None, tokenA, t0, out armErr1);
                Check("S-90 对 None 动作 TryArm 返回 false、错误非空、保持未武装", "False|True|False|None",
                    noneArm + "|" + (armErr1 != null && armErr1.Length > 0) + "|" + st.IsArmed + "|" + st.ArmedAction);

                string armErr2;
                bool nullArm = st.TryArm(F9ConfirmAction.ForceReset, null, t0, out armErr2);
                Check("S-90 对 null 令牌 TryArm 返回 false、错误非空、保持未武装", "False|True|False",
                    nullArm + "|" + (armErr2 != null && armErr2.Length > 0) + "|" + st.IsArmed);

                SaveSessionToken t1;
                string e1;
                bool r1 = F9EntryToken.TryResolveEntryToken(false, tokenA, out t1, out e1);
                Check("S-90 入口 helper：isActive=false → false、不输出令牌、原因含“当前无活动会话令牌”", "False|True|True|True",
                    r1 + "|" + (t1 == null) + "|" + (e1 != null && e1.Contains("当前无活动会话令牌")) + "|" + (e1 != null && e1.Contains("请先进入存档")));

                SaveSessionToken t2;
                string e2;
                bool r2 = F9EntryToken.TryResolveEntryToken(true, null, out t2, out e2);
                Check("S-90 入口 helper：currentToken=null → false、不输出令牌、原因含“当前无活动会话令牌”", "False|True|True",
                    r2 + "|" + (t2 == null) + "|" + (e2 != null && e2.Contains("当前无活动会话令牌")));

                SaveSessionToken t3;
                string e3;
                bool r3 = F9EntryToken.TryResolveEntryToken(true, tokenA, out t3, out e3);
                Check("S-90 入口 helper：活动且令牌非空 → true、输出同一引用、无错误", "True|True|True", r3 + "|" + ReferenceEquals(t3, tokenA) + "|" + (e3 == null));
                Check("S-90 窗口常量：ConfirmWindowSeconds=15、ConfirmWindow=15 秒", "15|True", F9ConfirmState.ConfirmWindowSeconds + "|" + (F9ConfirmState.ConfirmWindow == TimeSpan.FromSeconds(15)));
            }

            // S-91：武装绑定字段
            {
                F9ConfirmState st = new F9ConfirmState();
                string error;
                bool ok = st.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out error);
                Check("S-91 TryArm 成功、error=null、IsArmed=true", "True|True|True", ok + "|" + (error == null) + "|" + st.IsArmed);
                Check("S-91 绑定字段：ArmedAction=ForceReset、ArmedToken 同一引用、ArmedRunId/ArmedSlotId/ArmedGeneration/ArmedStore/ArmedAtUtc", "ForceReset|True|run-panel|1|5|True|True",
                    st.ArmedAction + "|" + ReferenceEquals(st.ArmedToken, tokenA) + "|" + st.ArmedRunId + "|" + st.ArmedSlotId + "|" + st.ArmedGeneration + "|" + ReferenceEquals(st.ArmedStore, storeA) + "|" + (st.ArmedAtUtc == t0));
                Check("S-91 武装不改变外部令牌与 store 状态", "True|run-panel|1|5",
                    (tokenA.RunId == "run-panel" && storeA.RunId == "run-panel") + "|" + tokenA.RunId + "|" + tokenA.SlotId + "|" + tokenA.Generation);
            }

            // S-92：已武装时再次 TryArm 不静默覆盖；窗口内确认成功并一次性解除
            {
                F9ConfirmState st = new F9ConfirmState();
                string err;
                st.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                GuardFakeStore storeOther = new GuardFakeStore { RunId = "run-panel", SlotId = 1 };
                SaveSessionToken tokenOther = new SaveSessionToken(6, "run-panel", 1, storeOther);
                string reArmErr;
                bool reArm = st.TryArm(F9ConfirmAction.ReRead, tokenOther, t0.AddSeconds(1), out reArmErr);
                Check("S-92 已武装时再次 TryArm 返回 false、保持原武装（动作/令牌未被覆盖）", "False|True|True|True|True",
                    reArm + "|" + (reArmErr != null && reArmErr.Length > 0) + "|" + st.IsArmed + "|" + (st.ArmedAction == F9ConfirmAction.ForceReset) + "|" + ReferenceEquals(st.ArmedToken, tokenA));

                SaveSessionToken confirmed;
                string confirmErr;
                bool ok = st.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(10), tokenA, t => true, out confirmed, out confirmErr);
                Check("S-92 t0+10s 窗口内确认成功：输出同一令牌引用、error=null、确认后 IsArmed=false", "True|True|True|False",
                    ok + "|" + ReferenceEquals(confirmed, tokenA) + "|" + (confirmErr == null) + "|" + st.IsArmed);
                SaveSessionToken confirmed2;
                string confirmErr2;
                bool ok2 = st.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(10), tokenA, t => true, out confirmed2, out confirmErr2);
                Check("S-92 确认一次性消费：再次确认返回 false、无令牌输出、错误非空", "False|True|True",
                    ok2 + "|" + (confirmed2 == null) + "|" + (confirmErr2 != null && confirmErr2.Length > 0));
            }

            // S-93：超时与边界（<= 15 秒有效）
            {
                F9ConfirmState st1 = new F9ConfirmState();
                string err;
                st1.TryArm(F9ConfirmAction.ReRead, tokenA, t0, out err);
                SaveSessionToken c1;
                string e1;
                bool ok1 = st1.TryConfirm(F9ConfirmAction.ReRead, t0.AddSeconds(16), tokenA, t => true, out c1, out e1);
                Check("S-93 t0+16s 超时：false、错误含“超时”、已解除武装、无令牌输出", "False|True|False|True",
                    ok1 + "|" + (e1 != null && e1.Contains("超时")) + "|" + st1.IsArmed + "|" + (c1 == null));

                F9ConfirmState st2 = new F9ConfirmState();
                st2.TryArm(F9ConfirmAction.ReRead, tokenA, t0, out err);
                SaveSessionToken c2;
                string e2;
                bool ok2 = st2.TryConfirm(F9ConfirmAction.ReRead, t0.AddSeconds(15), tokenA, t => true, out c2, out e2);
                Check("S-93 边界 t0+15s（<= 窗口）：true、输出令牌、解除武装", "True|True|False|True",
                    ok2 + "|" + ReferenceEquals(c2, tokenA) + "|" + st2.IsArmed + "|" + (e2 == null));

                F9ConfirmState st3 = new F9ConfirmState();
                st3.TryArm(F9ConfirmAction.ReRead, tokenA, t0, out err);
                SaveSessionToken c3;
                string e3;
                bool ok3 = st3.TryConfirm(F9ConfirmAction.ReRead, t0.AddSeconds(15).AddTicks(1), tokenA, t => true, out c3, out e3);
                Check("S-93 边界 t0+15s+1tick：false、错误含“超时”、解除武装", "False|True|False|True",
                    ok3 + "|" + (e3 != null && e3.Contains("超时")) + "|" + st3.IsArmed + "|" + (c3 == null));

                F9ConfirmState st4 = new F9ConfirmState();
                st4.TryArm(F9ConfirmAction.ReRead, tokenA, t0, out err);
                SaveSessionToken c4;
                string e4;
                bool ok4 = st4.TryConfirm(F9ConfirmAction.ReRead, t0.AddSeconds(-1), tokenA, t => true, out c4, out e4);
                Check("S-93 时间倒退（t0-1s）：false、错误非空、解除武装、无令牌", "False|True|False|True",
                    ok4 + "|" + (e4 != null && e4.Length > 0) + "|" + st4.IsArmed + "|" + (c4 == null));
            }

            // S-94：动作不匹配 / Cancel
            {
                F9ConfirmState st = new F9ConfirmState();
                string err;
                st.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                SaveSessionToken c;
                string e;
                bool ok = st.TryConfirm(F9ConfirmAction.InjectBad, t0.AddSeconds(1), tokenA, t => true, out c, out e);
                Check("S-94 动作不匹配：false、解除武装、无令牌输出、错误非空", "False|False|True|True",
                    ok + "|" + st.IsArmed + "|" + (c == null) + "|" + (e != null && e.Length > 0));
                SaveSessionToken c2;
                string e2;
                bool ok2 = st.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), tokenA, t => true, out c2, out e2);
                Check("S-94 动作不匹配解除后，原动作确认也失败", "False|True", ok2 + "|" + (c2 == null));

                F9ConfirmState st2 = new F9ConfirmState();
                st2.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                st2.Cancel();
                Check("S-94 Cancel 后：IsArmed=false、ArmedAction=None、ArmedToken=null、ArmedGeneration=0、ArmedRunId 空、ArmedStore=null、ArmedAtUtc=default", "False|None|True|0|True|True|True",
                    st2.IsArmed + "|" + st2.ArmedAction + "|" + (st2.ArmedToken == null) + "|" + st2.ArmedGeneration + "|" + (st2.ArmedRunId == string.Empty) + "|" + (st2.ArmedStore == null) + "|" + (st2.ArmedAtUtc == default(DateTime)));
                SaveSessionToken c3;
                string e3;
                bool ok3 = st2.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), tokenA, t => true, out c3, out e3);
                Check("S-94 Cancel 后确认：false、无令牌、错误非空", "False|True|True", ok3 + "|" + (c3 == null) + "|" + (e3 != null && e3.Length > 0));
            }

            // S-95：令牌失效 / 当前令牌字段不一致 / 当前令牌 null
            {
                F9ConfirmState st1 = new F9ConfirmState();
                string err;
                st1.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                SaveSessionToken c1;
                string e1;
                bool ok1 = st1.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), tokenA, t => false, out c1, out e1);
                Check("S-95 令牌有效性谓词为 false：拒绝、错误含“令牌已失效”、解除武装、无令牌输出", "False|True|False|True",
                    ok1 + "|" + (e1 != null && e1.Contains("令牌已失效")) + "|" + st1.IsArmed + "|" + (c1 == null));

                F9ConfirmState stN = new F9ConfirmState();
                stN.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                SaveSessionToken cN;
                string eN;
                bool okN = stN.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), tokenA, null, out cN, out eN);
                Check("S-95 缺少令牌校验谓词（null）：拒绝、错误非空、解除武装、无令牌", "False|True|False|True",
                    okN + "|" + (eN != null && eN.Length > 0) + "|" + stN.IsArmed + "|" + (cN == null));

                GuardFakeStore storeB = new GuardFakeStore { RunId = "run-panel", SlotId = 1 };
                SaveSessionToken genMismatch = new SaveSessionToken(6, "run-panel", 1, storeA);
                SaveSessionToken runMismatch = new SaveSessionToken(5, "other-run", 1, storeA);
                SaveSessionToken slotMismatch = new SaveSessionToken(5, "run-panel", 2, storeA);
                SaveSessionToken storeMismatch = new SaveSessionToken(5, "run-panel", 1, storeB);
                SaveSessionToken[] mismatches = { genMismatch, runMismatch, slotMismatch, storeMismatch };
                bool[] mismatchRejected = new bool[4];
                bool[] mismatchErrorOk = new bool[4];
                for (int i = 0; i < mismatches.Length; i++)
                {
                    F9ConfirmState st = new F9ConfirmState();
                    st.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                    SaveSessionToken c;
                    string e;
                    bool ok = st.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), mismatches[i], t => true, out c, out e);
                    mismatchRejected[i] = !ok && c == null && !st.IsArmed;
                    mismatchErrorOk[i] = e != null && e.Contains("不一致");
                }

                Check("S-95 谓词为 true 但当前令牌代次/runID/slot/store 引用与武装记录不一致（4 种）：全部拒绝、解除武装、错误含“不一致”", "True|True|True|True|True|True|True|True",
                    mismatchRejected[0] + "|" + mismatchRejected[1] + "|" + mismatchRejected[2] + "|" + mismatchRejected[3] + "|" + mismatchErrorOk[0] + "|" + mismatchErrorOk[1] + "|" + mismatchErrorOk[2] + "|" + mismatchErrorOk[3]);

                F9ConfirmState stNull = new F9ConfirmState();
                stNull.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                SaveSessionToken cNull;
                string eNull;
                bool okNull = stNull.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), null, t => true, out cNull, out eNull);
                Check("S-95 当前令牌为 null（谓词为 true）：拒绝、错误含“令牌”、解除武装、无令牌输出", "False|True|False|True",
                    okNull + "|" + (eNull != null && eNull.Contains("令牌")) + "|" + stNull.IsArmed + "|" + (cNull == null));
            }

            // S-96：伪造旧 store/旧 runID/旧 slot 令牌的绑定字段记录与二次比较
            {
                GuardFakeStore storeForged = new GuardFakeStore { RunId = "run-x", SlotId = 4 };
                SaveSessionToken tokenForged = new SaveSessionToken(9, "run-x", 4, storeForged);
                F9ConfirmState st = new F9ConfirmState();
                string err;
                bool armOk = st.TryArm(F9ConfirmAction.ForceReset, tokenForged, t0, out err);
                Check("S-96 以伪造令牌武装：绑定字段与令牌自身一致（RunId=run-x/SlotId=4/Generation=9/Store 同一引用）", "True|run-x|4|9|True",
                    armOk + "|" + st.ArmedRunId + "|" + st.ArmedSlotId + "|" + st.ArmedGeneration + "|" + ReferenceEquals(st.ArmedStore, storeForged));
                SaveSessionToken confirmed;
                string confirmErr;
                bool confirmOk = st.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), tokenForged, t => true, out confirmed, out confirmErr);
                Check("S-96 当前令牌与伪造令牌字段完全一致且谓词通过：状态机确认成功（谓词为外部有效性判断）", "True|True", confirmOk + "|" + ReferenceEquals(confirmed, tokenForged));

                F9ConfirmState st2 = new F9ConfirmState();
                st2.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                GuardFakeStore storeOther = new GuardFakeStore { RunId = "run-panel", SlotId = 1 };
                SaveSessionToken sameFieldsOtherStore = new SaveSessionToken(5, "run-panel", 1, storeOther);
                SaveSessionToken c2;
                string e2;
                bool ok2 = st2.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(1), sameFieldsOtherStore, t => true, out c2, out e2);
                Check("S-96 即使谓词误为 true，当前令牌 Store 引用与武装记录不同仍必须拒绝", "False|True|True|False",
                    ok2 + "|" + (e2 != null && e2.Contains("不一致")) + "|" + (c2 == null) + "|" + st2.IsArmed);
            }

            // S-97：成功/超时互斥、不缓存复用令牌、错误原因非空
            {
                F9ConfirmState stOk = new F9ConfirmState();
                F9ConfirmState stTimeout = new F9ConfirmState();
                string err;
                stOk.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                stTimeout.TryArm(F9ConfirmAction.ForceReset, tokenA, t0, out err);
                SaveSessionToken cOk;
                string eOk;
                SaveSessionToken cTimeout;
                string eTimeout;
                bool okSuccess = stOk.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(15), tokenA, t => true, out cOk, out eOk);
                bool okTimeout = stTimeout.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(15).AddTicks(1), tokenA, t => true, out cTimeout, out eTimeout);
                Check("S-97 同一武装时间下：恰好 15s 成功、15s+1tick 超时失败（互斥）", "True|False|True|True",
                    okSuccess + "|" + okTimeout + "|" + (cOk != null) + "|" + (cTimeout == null && eTimeout != null && eTimeout.Length > 0));
                Check("S-97 成功后 ISArmed=false、不缓存旧绑定字段（ArmedToken=null/Generation=0），再次确认失败且错误非空", "False|True|0|False|True|True",
                    stOk.IsArmed + "|" + (stOk.ArmedToken == null) + "|" + stOk.ArmedGeneration + "|" + stOk.TryConfirm(F9ConfirmAction.ForceReset, t0.AddSeconds(15), tokenA, t => true, out cTimeout, out eTimeout) + "|" + (cTimeout == null) + "|" + (eTimeout != null && eTimeout.Length > 0));
            }
        }

        private static void TestDirtyRereadMemorySemantics()
        {
            Section("25. Dirty 重新读取内存语义（S-100–S-105：仅读当前内存 modData、不写存储、不换错令牌、无参 OnGameLoadedNormal）");

            string ns = LunStateService.ModDataNamespace;
            string stateKey = LunStateService.StateKey;

            // S-100：Dirty=true 确认通过后调用 OnGameLoadedNormal()（模拟面板执行）→ 恢复内存 modData 的内容、丢弃未保存修改
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 10, Exposure = 1.0 });
                ServiceContext ctx = NewContext("run-100", 3);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token1 = svc.CurrentToken;
                string mutateErr;
                bool mutated = svc.TryMutate(token1, s => { s.Favor = 88; s.Exposure = 4.5; }, out mutateErr);
                Check("S-100 准备：Dirty=true、RawText 仍为已写入内存的 seedJson、旧令牌仍有效", "True|True|True|True",
                    mutated + "|" + svc.IsDirty + "|" + (svc.RawText == seedJson) + "|" + svc.IsTokenCurrent(token1));
                string diskBefore = ctx.Backend.DiskGet(ns, stateKey);
                int diskCountBefore = ctx.Backend.DiskCount;
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                LunState restored;
                string copyErr;
                bool copyOk = svc.TryCopyState(svc.CurrentToken, out restored, out copyErr);
                Check("S-100 重新读取后：状态恢复为内存 modData 的 JSON（favor=10/exposure=1.0，未保存修改丢弃）", "True|10|1.0",
                    copyOk + "|" + (copyOk ? restored.Favor : -1) + "|" + (copyOk ? Fmt(restored.Exposure) : "?"));
                Check("S-100 重新读取后：Dirty=false、RawText=seedJson、Status=Loaded、Presence=ValueString", "False|True|Loaded|ValueString",
                    svc.IsDirty + "|" + (svc.RawText == seedJson) + "|" + svc.Status + "|" + svc.RawTextPresence);
                Check("S-100 未写入存储（Set=0/Has=1/Get=1）", "0|1|1", ctx.Backend.SetCalls + "|" + ctx.Backend.HasCalls + "|" + ctx.Backend.GetCalls);
                Check("S-100 旧令牌失效、新令牌有效且代次更高", "False|True|True",
                    svc.IsTokenCurrent(token1) + "|" + (svc.CurrentToken != null) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > token1.Generation && svc.IsTokenCurrent(svc.CurrentToken)));
                Check("S-100 磁盘快照未变（DiskGet 一致、DiskCount 一致）", "True|True",
                    (ctx.Backend.DiskGet(ns, stateKey) == diskBefore) + "|" + (ctx.Backend.DiskCount == diskCountBefore));
                Check("S-100 服务日志不含“从磁盘读取/磁盘读取/从磁盘重新加载”等禁用措辞", false, ContainsAnyPhrase(ctx.AllLogs(), ForbiddenDiskReadPhrases));
            }

            // S-101：Dirty=false 直接调用 OnGameLoadedNormal()（刚读档 / 刚 TrySave 两种）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 20 });
                ServiceContext ctx = NewContext("run-101a", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token0 = svc.CurrentToken;
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                LunState copy;
                string copyErr;
                bool copyOk = svc.TryCopyState(svc.CurrentToken, out copy, out copyErr);
                Check("S-101a 刚读档 Dirty=false 直接重读：状态/原文一致、Dirty=false、Set=0", "True|20|True|False|0",
                    copyOk + "|" + (copyOk ? copy.Favor : -1) + "|" + (svc.RawText == seedJson) + "|" + svc.IsDirty + "|" + ctx.Backend.SetCalls);
                Check("S-101a 旧令牌失效、新令牌有效且代次更高", "False|True|True",
                    svc.IsTokenCurrent(token0) + "|" + (svc.CurrentToken != null && !ReferenceEquals(svc.CurrentToken, token0)) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > token0.Generation && svc.IsTokenCurrent(svc.CurrentToken)));

                ServiceContext ctx2 = NewContext("run-101b", 2);
                ctx2.Backend.Seed(ns, stateKey, SerializeOrNull(new LunState { Favor = 5 }));
                LunStateService svc2 = ctx2.CreateService();
                svc2.OnGameLoadedNormal();
                SaveSessionToken token2a = svc2.CurrentToken;
                string mutateErr;
                string saveErr;
                bool mutateOk = svc2.TryMutate(token2a, s => s.Favor = 44, out mutateErr);
                bool saveOk = svc2.TrySave(token2a, out saveErr);
                string savedRaw = svc2.RawText;
                Check("S-101b 准备：TryMutate+TrySave 成功→Dirty=false、RawText=新 JSON（非 seed）", "True|True|False|True|True",
                    mutateOk + "|" + saveOk + "|" + svc2.IsDirty + "|" + (savedRaw != null) + "|" + (savedRaw != seedJson));
                ctx2.Backend.ResetCalls();
                svc2.OnGameLoadedNormal();
                LunState restored;
                string copyErr2;
                bool copyOk2 = svc2.TryCopyState(svc2.CurrentToken, out restored, out copyErr2);
                Check("S-101b 刚保存 Dirty=false 直接重读：恢复为已保存值（favor=44）、RawText=savedRaw、ValueString、Dirty=false", "True|44|True|ValueString|False",
                    copyOk2 + "|" + (copyOk2 ? restored.Favor : -1) + "|" + (svc2.RawText == savedRaw) + "|" + svc2.RawTextPresence + "|" + svc2.IsDirty);
                Check("S-101b 重读无写入（Set=0/Has=1/Get=1）、旧令牌失效、新令牌有效", "0|1|1|False|True",
                    ctx2.Backend.SetCalls + "|" + ctx2.Backend.HasCalls + "|" + ctx2.Backend.GetCalls + "|" + svc2.IsTokenCurrent(token2a) + "|" + (svc2.CurrentToken.Generation > token2a.Generation && svc2.IsTokenCurrent(svc2.CurrentToken)));
            }

            // S-102：内存 modData 无状态键（新游戏/无键读档后 Dirty=true）重新读取 → 恢复默认、RawText=null、KeyAbsent
            {
                ServiceContext ctx = NewContext("run-102", 2);
                LunStateService svc = ctx.CreateService();
                svc.OnNewGameStarted("new-game");
                Check("S-102 准备：新游戏后 Loaded、RawText=null、RawTextPresence=Unknown（尚未确认键是否存在）", "Loaded|True|Unknown",
                    svc.Status + "|" + (svc.RawText == null) + "|" + svc.RawTextPresence);
                SaveSessionToken token1 = svc.CurrentToken;
                string mutateErr;
                bool mutated = svc.TryMutate(token1, s => s.Favor = 33, out mutateErr);
                Check("S-102 修改后 Dirty=true、RawText 仍为 null", "True|True|True", mutated + "|" + svc.IsDirty + "|" + (svc.RawText == null));
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                LunState copy;
                string copyErr;
                bool copyOk = svc.TryCopyState(svc.CurrentToken, out copy, out copyErr);
                Check("S-102 重新读取后：恢复默认状态（favor=0/exposure=0）、Loaded、RawText=null、Presence=KeyAbsent、Dirty=false", "True|0|0.0|Loaded|True|KeyAbsent|False",
                    copyOk + "|" + (copyOk ? copy.Favor : -1) + "|" + (copyOk ? Fmt(copy.Exposure) : "?") + "|" + svc.Status + "|" + (svc.RawText == null) + "|" + svc.RawTextPresence + "|" + svc.IsDirty);
                Check("S-102 无写入（Set=0/Has=1/Get=0）、旧令牌失效、新令牌有效", "0|1|0|False|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.HasCalls + "|" + ctx.Backend.GetCalls + "|" + svc.IsTokenCurrent(token1) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > token1.Generation && svc.IsTokenCurrent(svc.CurrentToken)));
            }

            // S-103：内存 modData 状态键为非法 JSON（外部写入）时重新读取 → BadLocked，保留非法原文、不写回、换令牌
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 10 });
                ServiceContext ctx = NewContext("run-103", 4);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token1 = svc.CurrentToken;
                string mutateErr;
                bool mutated = svc.TryMutate(token1, s => s.Favor = 77, out mutateErr);
                string illegal = "{\"schema\":1,\"favor\":-1}";
                ctx.Backend.PokeMemory(ns, stateKey, illegal);
                string diskBefore = ctx.Backend.DiskGet(ns, stateKey);
                int diskCountBefore = ctx.Backend.DiskCount;
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                Check("S-103 重新读取后进入 BadLocked，RawText 逐字符保留非法文本、Presence=ValueString", "BadLocked|True|ValueString",
                    svc.Status + "|" + string.Equals(svc.RawText, illegal, StringComparison.Ordinal) + "|" + svc.RawTextPresence);
                Check("S-103 state 不可读（副本被拒）、Dirty=false、LoadError 非空", "True|False|True",
                    (ReadServiceState(svc) == null) + "|" + svc.IsDirty + "|" + (!string.IsNullOrEmpty(svc.LoadError)));
                Check("S-103 未写回修正（Set=0/Has=1/Get=1）、内存仍为非法文本、磁盘快照不变", "0|1|1|True|True|True",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.HasCalls + "|" + ctx.Backend.GetCalls + "|" + (ctx.Backend.MemoryGet(ns, stateKey) == illegal) + "|" + (ctx.Backend.DiskGet(ns, stateKey) == diskBefore) + "|" + (ctx.Backend.DiskCount == diskCountBefore));
                Check("S-103 旧令牌失效、新令牌已签发且有效（代次更高）", "False|True|True",
                    svc.IsTokenCurrent(token1) + "|" + (svc.CurrentToken != null) + "|" + (svc.CurrentToken != null && svc.CurrentToken.Generation > token1.Generation && svc.IsTokenCurrent(svc.CurrentToken)));
            }

            // S-104：存储侧证据——只读内存 modData、不写存储、日志无误导性磁盘读取措辞
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 12 });
                ServiceContext ctx = NewContext("run-104", 6);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                string mutateErr;
                svc.TryMutate(token, s => s.Favor = 34, out mutateErr);
                string diskBefore = ctx.Backend.DiskGet(ns, stateKey);
                int diskCountBefore = ctx.Backend.DiskCount;
                ctx.Backend.ResetCalls();
                svc.OnGameLoadedNormal();
                Check("S-104 重新读取全程 SetCalls=0、磁盘快照未变", "0|True|True",
                    ctx.Backend.SetCalls + "|" + (ctx.Backend.DiskGet(ns, stateKey) == diskBefore) + "|" + (ctx.Backend.DiskCount == diskCountBefore));
                Check("S-104 服务日志不含误导性“磁盘读取”措辞", false, ContainsAnyPhrase(ctx.AllLogs(), ForbiddenDiskReadPhrases));

                ServiceContext ctx2 = NewContext("run-104b", 7);
                LunStateService svc2 = ctx2.CreateService();
                ctx2.Backend.ResetCalls();
                svc2.OnGameLoadedNormal();
                Check("S-104 无状态键读档：仅 Has=1、Get=0、Set=0", "1|0|0", ctx2.Backend.HasCalls + "|" + ctx2.Backend.GetCalls + "|" + ctx2.Backend.SetCalls);
            }

            // S-105（R3）：无存档对象调用 / Shutdown 后调用 / 无有效令牌入口与 null 令牌服务方法 —— 均使用无参 OnGameLoadedNormal
            {
                // a：无存档对象调用 OnGameLoadedNormal()
                ServiceContext ctxA = NewContext("run-105a", 1);
                ctxA.Store = null;
                LunStateService svcA = ctxA.CreateService();
                ctxA.Backend.ResetCalls();
                svcA.OnGameLoadedNormal();
                Check("S-105a 无存档对象：忽略并警告含“当前没有存档对象”，Has/Get/Set 全 0", "True|0|0|0",
                    (ctxA.Warnings.Count > 0 && ctxA.Warnings[ctxA.Warnings.Count - 1].Contains("当前没有存档对象")) + "|" + ctxA.Backend.HasCalls + "|" + ctxA.Backend.GetCalls + "|" + ctxA.Backend.SetCalls);
                Check("S-105a 无存档对象：CurrentToken=null、Status=NotLoaded、state=null、RawText=null、Presence=Unknown、Dirty=false；无错误日志", "True|NotLoaded|True|True|Unknown|False|0",
                    (svcA.CurrentToken == null) + "|" + svcA.Status + "|" + (ReadServiceState(svcA) == null) + "|" + (svcA.RawText == null) + "|" + svcA.RawTextPresence + "|" + svcA.IsDirty + "|" + ctxA.Errors.Count);

                // b：Shutdown 后调用 OnGameLoadedNormal()
                ServiceContext ctxB = NewContext("run-105b", 2);
                ctxB.Backend.Seed(ns, stateKey, SerializeOrNull(new LunState { Favor = 5 }));
                LunStateService svcB = ctxB.CreateService();
                svcB.OnGameLoadedNormal();
                SaveSessionToken tokenB = svcB.CurrentToken;
                svcB.Shutdown();
                ctxB.Backend.ResetCalls();
                svcB.OnGameLoadedNormal();
                Check("S-105b Shutdown 后：忽略并警告含“服务已停用”、Has/Get/Set 全 0、无新会话", "True|0|0|0|True|False",
                    (ctxB.Warnings.Count > 0 && ctxB.Warnings[ctxB.Warnings.Count - 1].Contains("服务已停用")) + "|" + ctxB.Backend.HasCalls + "|" + ctxB.Backend.GetCalls + "|" + ctxB.Backend.SetCalls + "|" + (svcB.CurrentToken == null) + "|" + svcB.IsActive);
                Check("S-105b Shutdown 后：Status=NotLoaded、state=null、RawText=null、Presence=Unknown、Dirty=false、旧令牌仍无效、无错误日志", "NotLoaded|True|True|Unknown|False|False|0",
                    svcB.Status + "|" + (ReadServiceState(svcB) == null) + "|" + (svcB.RawText == null) + "|" + svcB.RawTextPresence + "|" + svcB.IsDirty + "|" + svcB.IsTokenCurrent(tokenB) + "|" + ctxB.Errors.Count);

                // c：F9 重读入口在无有效会话令牌时拒绝（入口 helper）+ 服务公开方法 null 令牌全拒
                SaveSessionToken proxyToken = new SaveSessionToken(1, "run", 1, new GuardFakeStore { RunId = "run", SlotId = 1 });
                SaveSessionToken entry1;
                string entryErr1;
                bool entryOk1 = F9EntryToken.TryResolveEntryToken(false, proxyToken, out entry1, out entryErr1);
                SaveSessionToken entry2;
                string entryErr2;
                bool entryOk2 = F9EntryToken.TryResolveEntryToken(true, null, out entry2, out entryErr2);
                Check("S-105c 重读入口 helper：服务未活动或无令牌均返回 false、不输出令牌、原因明确", "False|False|True|True|True|True",
                    entryOk1 + "|" + entryOk2 + "|" + (entry1 == null) + "|" + (entry2 == null) + "|" + (entryErr1 != null && entryErr1.Contains("当前无活动会话令牌")) + "|" + (entryErr2 != null && entryErr2.Contains("当前无活动会话令牌")));

                ServiceContext ctxC = NewContext("run-105c", 3);
                string seedJson = SerializeOrNull(new LunState { Favor = 7 });
                ctxC.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svcC = ctxC.CreateService();
                svcC.OnGameLoadedNormal();
                SaveSessionToken tokenC = svcC.CurrentToken;
                ctxC.Backend.ResetCalls();
                LunState copyNull;
                string eCopy;
                string eMutate;
                string eSave;
                string eReset;
                string resetRaw;
                bool copyOk = svcC.TryCopyState(null, out copyNull, out eCopy);
                bool mutateOk = svcC.TryMutate(null, s => s.Favor = 1, out eMutate);
                bool saveOk = svcC.TrySave(null, out eSave);
                bool resetOk = svcC.TryForceReset(null, out resetRaw, out eReset);
                Check("S-105c null 令牌调用 TryCopyState/TryMutate/TrySave/TryForceReset 全部 false、错误含“令牌”", "False|False|False|False|True|True|True|True",
                    copyOk + "|" + mutateOk + "|" + saveOk + "|" + resetOk
                    + "|" + (eCopy != null && eCopy.Contains("令牌")) + "|" + (eMutate != null && eMutate.Contains("令牌")) + "|" + (eSave != null && eSave.Contains("令牌")) + "|" + (eReset != null && eReset.Contains("令牌")));
                LunState stateAfter;
                string copyErr2;
                bool readOk = svcC.TryCopyState(tokenC, out stateAfter, out copyErr2);
                Check("S-105c null 令牌调用：无写入/无读取、状态/Dirty/令牌未变、空输出", "0|0|0|True|True|7|True|ValueString|False|True|True",
                    ctxC.Backend.SetCalls + "|" + ctxC.Backend.GetCalls + "|" + ctxC.Backend.HasCalls
                    + "|" + (copyNull == null) + "|" + (resetRaw == null) + "|" + (readOk ? stateAfter.Favor : -1)
                    + "|" + (svcC.RawText == seedJson) + "|" + svcC.RawTextPresence + "|" + svcC.IsDirty
                    + "|" + ReferenceEquals(svcC.CurrentToken, tokenC) + "|" + svcC.IsTokenCurrent(tokenC));
            }
        }

        private static void TestTestModeGate()
        {
            Section("26. 测试模式门禁 TestModeGate（R5：默认关闭、显式启用、会话绑定失效、固定载荷限制、写入路径复核）");

            string ns = LunStateService.ModDataNamespace;
            string stateKey = LunStateService.StateKey;

            // S-110：门禁默认关闭（纯门禁）
            {
                TestModeGate gate = new TestModeGate();
                object store = new object();
                SaveSessionToken token = new SaveSessionToken(3, "run-g", 2, store);
                Check("S-110 新门禁默认关闭：IsEnabled=false、BoundSlotId=0、BoundRunId 空、BoundGeneration=0、EnableCount=0", "False|0|True|0|0",
                    gate.IsEnabled + "|" + gate.BoundSlotId + "|" + (gate.BoundRunId.Length == 0) + "|" + gate.BoundGeneration + "|" + gate.EnableCount);

                string err;
                bool auth = gate.TryAuthorize(store, "run-g", 2, token, out err);
                Check("S-110 默认关闭 TryAuthorize=false、原因含“测试模式未启用”", "False|True",
                    auth + "|" + (err != null && err.Contains("测试模式未启用")));
                string errW;
                bool writeAuth = gate.TryAuthorizeTestWrite(store, "run-g", 2, token, TestModeGate.ApprovedBadPayload, out errW);
                Check("S-110 默认关闭 TryAuthorizeTestWrite（固定载荷）同样拒绝、原因含“测试模式未启用”", "False|True",
                    writeAuth + "|" + (errW != null && errW.Contains("测试模式未启用")));

                string err1;
                string err2;
                bool enableNullStore = gate.TryEnable(null, "run-g", 2, token, out err1);
                bool enableNullToken = gate.TryEnable(store, "run-g", 2, null, out err2);
                Check("S-110 TryEnable 目标无效（store=null / token=null）拒绝且保持关闭", "False|False|False|0",
                    enableNullStore + "|" + enableNullToken + "|" + gate.IsEnabled + "|" + gate.EnableCount);

                gate.Disable();
                gate.Disable();
                Check("S-110 Disable 对未启用门禁幂等且不抛异常", "False|0", gate.IsEnabled + "|" + gate.EnableCount);
            }

            // S-111：固定非法载荷限制（唯一批准常量）
            {
                Check("S-111 批准载荷逐字符等于固定非法 JSON（D-C-7）", "True|{\"schema\":1,\"favor\":-1}",
                    (TestModeGate.ApprovedBadPayload == "{\"schema\":1,\"favor\":-1}") + "|" + TestModeGate.ApprovedBadPayload);
                Check("S-111 IsApprovedPayload：唯一批准常量=true", true, TestModeGate.IsApprovedPayload(TestModeGate.ApprovedBadPayload));
                string[] rejected = { null, "", " ", "{}", "{\"schema\":1,\"favor\":2}", "{\"schema\":1,\"favor\":-1} ", " {\"schema\":1,\"favor\":-1}",
                    "{\"favor\":-1,\"schema\":1}", "{\"schema\":1,\"favor\":-1,\"addiction\":0}", "{\"schema\":1,\"favor\":-1}" + "\n", "{\"schema\":1,\"favor\":-1}x" };
                bool allRejected = true;
                for (int i = 0; i < rejected.Length; i++)
                {
                    if (TestModeGate.IsApprovedPayload(rejected[i]))
                    {
                        allRejected = false;
                    }
                }

                Check("S-111 IsApprovedPayload 拒绝 null/空串/空白/其他合法 JSON/前后缀/改序/换行/追加等任意变体", true, allRejected);
            }

            // S-112：显式启用需要当前令牌与存档身份一致
            {
                TestModeGate gate = new TestModeGate();
                object storeA = new object();
                object storeB = new object();
                SaveSessionToken token = new SaveSessionToken(4, "run-e", 3, storeA);
                string err1;
                string err2;
                string err3;
                bool eStore = gate.TryEnable(storeB, "run-e", 3, token, out err1);
                bool eRun = gate.TryEnable(storeA, "run-other", 3, token, out err2);
                bool eSlot = gate.TryEnable(storeA, "run-e", 4, token, out err3);
                Check("S-112 TryEnable 身份不一致（store 引用/runID/slotId）全部拒绝、原因含“启用目标无效”、保持关闭", "False|False|False|False|True",
                    eStore + "|" + eRun + "|" + eSlot + "|" + gate.IsEnabled + "|" + (err1 != null && err1.Contains("启用目标无效") && err2 != null && err2.Contains("启用目标无效") && err3 != null && err3.Contains("启用目标无效")));

                string err;
                bool enableOk = gate.TryEnable(storeA, "run-e", 3, token, out err);
                Check("S-112 显式启用成功：IsEnabled=true、绑定 slotId/runID/代次、EnableCount=1、error=null", "True|True|3|run-e|4|1|True",
                    enableOk + "|" + gate.IsEnabled + "|" + gate.BoundSlotId + "|" + gate.BoundRunId + "|" + gate.BoundGeneration + "|" + gate.EnableCount + "|" + (err == null));

                string authErr;
                bool authOk = gate.TryAuthorize(storeA, "run-e", 3, token, out authErr);
                string writeErr;
                bool writeOk = gate.TryAuthorizeTestWrite(storeA, "run-e", 3, token, TestModeGate.ApprovedBadPayload, out writeErr);
                Check("S-112 启用后 TryAuthorize 与固定载荷 TryAuthorizeTestWrite 均通过（error=null）", "True|True|True|True",
                    authOk + "|" + writeOk + "|" + (authErr == null) + "|" + (writeErr == null));
            }

            // S-113：启用后非固定载荷仍被拒绝且不关闭门禁
            {
                TestModeGate gate = new TestModeGate();
                object store = new object();
                SaveSessionToken token = new SaveSessionToken(5, "run-p", 1, store);
                string err;
                gate.TryEnable(store, "run-p", 1, token, out err);
                string rejectErr;
                bool bad1 = gate.TryAuthorizeTestWrite(store, "run-p", 1, token, "{\"schema\":1,\"favor\":2}", out rejectErr);
                bool badErrOk = rejectErr != null && rejectErr.Contains("载荷被拒绝") && rejectErr.Contains("固定非法");
                string rejectErr2;
                bool bad2 = gate.TryAuthorizeTestWrite(store, "run-p", 1, token, "", out rejectErr2);
                string rejectErr3;
                bool bad3 = gate.TryAuthorizeTestWrite(store, "run-p", 1, token, null, out rejectErr3);
                Check("S-113 启用后任意载荷（其他 JSON/空串/null）经 TryAuthorizeTestWrite 一律拒绝并给出固定载荷错误", "False|False|False|True",
                    bad1 + "|" + bad2 + "|" + bad3 + "|" + badErrOk);
                Check("S-113 载荷拒绝不关闭门禁，随后批准载荷仍可通过", "True|True",
                    gate.IsEnabled + "|" + gate.TryAuthorizeTestWrite(store, "run-p", 1, token, TestModeGate.ApprovedBadPayload, out rejectErr));
            }

            // S-114：启用后任一绑定字段变化 → 自动失效并拒绝恢复
            {
                object storeA = new object();
                object storeB = new object();
                SaveSessionToken token = new SaveSessionToken(6, "run-s", 2, storeA);
                TestModeGate gate = new TestModeGate();
                string err;

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                bool wrongStore = gate.TryAuthorize(storeB, "run-s", 2, token, out err);
                string errStore = err;
                Check("S-114 store 引用变化：拒绝、原因含“测试模式已失效”、门禁自动关闭", "False|True|False",
                    wrongStore + "|" + (errStore != null && errStore.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                bool wrongRun = gate.TryAuthorize(storeA, "run-x", 2, token, out err);
                Check("S-114 runID 变化：拒绝、原因含“测试模式已失效”、门禁自动关闭", "False|True|False",
                    wrongRun + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                bool wrongSlot = gate.TryAuthorize(storeA, "run-s", 9, token, out err);
                Check("S-114 slotId 变化：拒绝、原因含“测试模式已失效”、门禁自动关闭", "False|True|False",
                    wrongSlot + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                SaveSessionToken forgedGen = new SaveSessionToken(token.Generation + 1, token.RunId, token.SlotId, token.Store);
                bool wrongGen = gate.TryAuthorize(storeA, "run-s", 2, forgedGen, out err);
                Check("S-114 令牌代次变化：拒绝、原因含“测试模式已失效”、门禁自动关闭", "False|True|False",
                    wrongGen + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                SaveSessionToken sameFieldsOtherRef = new SaveSessionToken(token.Generation, token.RunId, token.SlotId, storeA);
                bool wrongTokenRef = gate.TryAuthorize(storeA, "run-s", 2, sameFieldsOtherRef, out err);
                Check("S-114 同字段不同令牌引用（非启用时当前令牌）：拒绝、含“测试模式已失效”、自动关闭", "False|True|False",
                    wrongTokenRef + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                bool nullToken = gate.TryAuthorize(storeA, "run-s", 2, null, out err);
                Check("S-114 令牌为 null：拒绝、含“测试模式已失效”、自动关闭", "False|True|False",
                    nullToken + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);

                gate.TryEnable(storeA, "run-s", 2, token, out err);
                bool nullStore = gate.TryAuthorize(null, "run-s", 2, token, out err);
                Check("S-114 存档对象为 null：拒绝、含“测试模式已失效”、自动关闭", "False|True|False",
                    nullStore + "|" + (err != null && err.Contains("测试模式已失效")) + "|" + gate.IsEnabled);
            }

            // S-115：服务默认关闭 —— Loaded 状态强制重置在写入前被拒绝（零后端调用、字段不变）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 13, Exposure = 2.0 });
                ServiceContext ctx = NewContext("run-115", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                Check("S-115 服务门禁默认关闭：ctx.Gate.IsEnabled=false、IsTestModeEnabled(token)=false", "False|False",
                    ctx.Gate.IsEnabled + "|" + svc.IsTestModeEnabled(token));

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                Check("S-115 默认关闭强制重置拒绝：false、错误含“测试模式未启用”、replacedRaw=null", "False|True|True",
                    ok + "|" + (error != null && error.Contains("测试模式未启用")) + "|" + (replacedRaw == null));
                Check("S-115 拒绝路径零后端调用（Set=0/Get=0/Has=0）", "0|0|0",
                    ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls);

                LunState stateAfter;
                string copyErr;
                bool copyOk = svc.TryCopyState(token, out stateAfter, out copyErr);
                Check("S-115 拒绝后状态/原文/Presence/Dirty/LoadError/令牌/门禁全部不变", "True|Loaded|13|True|ValueString|False|True|True|False",
                    copyOk + "|" + svc.Status + "|" + (copyOk ? stateAfter.Favor : -1) + "|" + (svc.RawText == seedJson)
                    + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + (svc.LoadError == null)
                    + "|" + (ReferenceEquals(svc.CurrentToken, token) && svc.IsTokenCurrent(token)) + "|" + ctx.Gate.IsEnabled);
            }

            // S-116：服务默认关闭 —— BadLocked 同样拒绝（不因坏档而绕过门禁）
            {
                string badJson = "{\"schema\":1,\"favor\":-1}";
                ServiceContext ctx = NewContext("run-116", 2);
                ctx.Backend.Seed(ns, stateKey, badJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                string loadErrBefore = svc.LoadError;
                SaveSessionToken token = svc.CurrentToken;
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool ok = svc.TryForceReset(token, out replacedRaw, out error);
                Check("S-116 BadLocked 默认关闭同样拒绝：false、含“测试模式未启用”、replacedRaw=null、Set/Get/Has=0", "False|True|True|0|0|0",
                    ok + "|" + (error != null && error.Contains("测试模式未启用")) + "|" + (replacedRaw == null)
                    + "|" + ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls);
                Check("S-116 拒绝后仍 BadLocked、无 state、原文保留、LoadError/Dirty/令牌不变、门禁关闭", "BadLocked|True|True|ValueString|True|False|True|False",
                    svc.Status + "|" + (ReadServiceState(svc) == null) + "|" + (svc.RawText == badJson) + "|" + svc.RawTextPresence
                    + "|" + (svc.LoadError == loadErrBefore) + "|" + svc.IsDirty
                    + "|" + (ReferenceEquals(svc.CurrentToken, token) && svc.IsTokenCurrent(token)) + "|" + ctx.Gate.IsEnabled);
            }

            // S-117：显式启用要求有效令牌与可操作状态；启用后可成功重置并自动关闭门禁
            {
                ServiceContext ctxNo = NewContext("run-117a", 1);
                LunStateService svcNo = ctxNo.CreateService();
                string errNo;
                bool okNo = svcNo.TryEnableTestMode(null, out errNo);
                Check("S-117 未读档/无令牌 TryEnableTestMode 拒绝（false、错误含“令牌”、门禁保持关闭）", "False|True|False",
                    okNo + "|" + (errNo != null && errNo.Contains("令牌")) + "|" + ctxNo.Gate.IsEnabled);

                string seedJson = SerializeOrNull(new LunState { Favor = 15 });
                ServiceContext ctx = NewContext("run-117b", 2);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token1 = svc.CurrentToken;
                svc.OnGameLoadedNormal();
                SaveSessionToken token2 = svc.CurrentToken;
                string errOld;
                bool okOld = svc.TryEnableTestMode(token1, out errOld);
                Check("S-117 过期令牌 TryEnableTestMode 拒绝（含“会话令牌无效”、门禁保持关闭）", "False|True|False",
                    okOld + "|" + (errOld != null && errOld.Contains("会话令牌无效")) + "|" + ctx.Gate.IsEnabled);

                string errEnable;
                bool enableOk = svc.TryEnableTestMode(token2, out errEnable);
                Check("S-117 Loaded 显式启用成功：IsTestModeEnabled(token2)=true、门禁绑定该令牌、IsTestModeEnabled(旧令牌)=false", "True|True|True|True|False",
                    enableOk + "|" + (errEnable == null) + "|" + svc.IsTestModeEnabled(token2) + "|" + ctx.Gate.IsEnabled + "|" + svc.IsTestModeEnabled(token1));

                ctx.Backend.ResetCalls();
                string replacedRaw;
                string error;
                bool resetOk = svc.TryForceReset(token2, out replacedRaw, out error);
                Check("S-117 显式启用后强制重置成功（Set=2、replacedRaw=seedJson、默认 JSON、新令牌有效、旧令牌失效）", "True|True|True|2|True|Loaded|True|ValueString|False|False|True",
                    resetOk + "|" + (error == null) + "|" + (replacedRaw == seedJson) + "|" + ctx.Backend.SetCalls
                    + "|" + (svc.RawText == DefaultStateJson()) + "|" + svc.Status + "|" + svc.IsTokenCurrent(svc.CurrentToken)
                    + "|" + svc.RawTextPresence + "|" + svc.IsDirty + "|" + svc.IsTokenCurrent(token2) + "|" + (svc.CurrentToken.Generation > token2.Generation));
                Check("S-117 重置成功换发令牌后门禁自动关闭：ctx.Gate.IsEnabled=false、IsTestModeEnabled(新令牌)=false", "False|False",
                    ctx.Gate.IsEnabled + "|" + svc.IsTestModeEnabled(svc.CurrentToken));

                // 重新显式启用后可再次重置
                SaveSessionToken token3 = svc.CurrentToken;
                string errRe;
                bool reEnable = svc.TryEnableTestMode(token3, out errRe);
                ctx.Backend.ResetCalls();
                string replacedRaw2;
                string error2;
                bool resetOk2 = svc.TryForceReset(token3, out replacedRaw2, out error2);
                Check("S-117 重新显式启用（新令牌）后再次重置成功（初始 enableOk、Set=2、再次自动关闭）", "True|True|True|2|False",
                    reEnable + "|" + resetOk2 + "|" + (error2 == null) + "|" + ctx.Backend.SetCalls + "|" + ctx.Gate.IsEnabled);
            }

            // S-118：BadLocked 可显式启用并重置；Shutdown 后启用/重置均拒绝
            {
                string badJson = "{\"schema\":1,\"favor\":-1}";
                ServiceContext ctxB = NewContext("run-118a", 3);
                ctxB.Backend.Seed(ns, stateKey, badJson);
                LunStateService svcB = ctxB.CreateService();
                svcB.OnGameLoadedNormal();
                SaveSessionToken tokenB = svcB.CurrentToken;
                string errB;
                bool enableB = svcB.TryEnableTestMode(tokenB, out errB);
                ctxB.Backend.ResetCalls();
                string replacedB;
                string resetErrB;
                bool resetB = svcB.TryForceReset(tokenB, out replacedB, out resetErrB);
                Check("S-118 BadLocked 显式启用成功且重置成功（Loaded、replacedRaw=坏原文、Set=2、门禁自动关闭）", "True|True|True|True|Loaded|True|2|False",
                    enableB + "|" + resetB + "|" + (resetErrB == null) + "|" + (replacedB == badJson) + "|" + svcB.Status
                    + "|" + (svcB.RawText == DefaultStateJson()) + "|" + ctxB.Backend.SetCalls + "|" + ctxB.Gate.IsEnabled);

                ServiceContext ctxS = NewContext("run-118b", 4);
                LunStateService svcS = ctxS.CreateService();
                svcS.OnGameLoadedNormal();
                SaveSessionToken tokenS = svcS.CurrentToken;
                svcS.Shutdown();
                ctxS.Backend.ResetCalls();
                string errS;
                bool enableS = svcS.TryEnableTestMode(tokenS, out errS);
                Check("S-118 Shutdown 后 TryEnableTestMode 拒绝（含“服务已停用”、零后端调用、门禁关闭）", "False|True|0|0|0|False",
                    enableS + "|" + (errS != null && errS.Contains("服务已停用")) + "|" + ctxS.Backend.SetCalls
                    + "|" + ctxS.Backend.GetCalls + "|" + ctxS.Backend.HasCalls + "|" + ctxS.Gate.IsEnabled);
            }

            // S-119：会话变化（重新读取/新游戏/停用/手动关闭）使门禁自动关闭，拒绝时零写入
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 17 });
                ServiceContext ctx = NewContext("run-119a", 1);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                string err;
                svc.TryEnableTestMode(token, out err);
                svc.OnGameLoadedNormal();
                SaveSessionToken tokenNew = svc.CurrentToken;
                Check("S-119 重新读取（OnGameLoadedNormal）自动关闭门禁：门禁 false、IsTestModeEnabled(新令牌)=false", "False|False",
                    ctx.Gate.IsEnabled + "|" + svc.IsTestModeEnabled(tokenNew));
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string resetErr;
                bool resetOk = svc.TryForceReset(tokenNew, out replacedRaw, out resetErr);
                Check("S-119 重新读取后未重新启用即重置：拒绝含“测试模式未启用”、Set=0、状态仍为原 seed", "False|True|0|True",
                    resetOk + "|" + (resetErr != null && resetErr.Contains("测试模式未启用")) + "|" + ctx.Backend.SetCalls + "|" + (svc.RawText == seedJson));

                ServiceContext ctxN = NewContext("run-119b", 2);
                LunStateService svcN = ctxN.CreateService();
                svcN.OnGameLoadedNormal();
                SaveSessionToken tokenN = svcN.CurrentToken;
                string errN;
                svcN.TryEnableTestMode(tokenN, out errN);
                svcN.OnNewGameStarted("restart");
                Check("S-119 新游戏（OnNewGameStarted）自动关闭门禁且 IsTestModeEnabled=false", "False|False",
                    ctxN.Gate.IsEnabled + "|" + svcN.IsTestModeEnabled(svcN.CurrentToken));

                ServiceContext ctxD = NewContext("run-119c", 3);
                ctxD.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svcD = ctxD.CreateService();
                svcD.OnGameLoadedNormal();
                SaveSessionToken tokenD = svcD.CurrentToken;
                string errD;
                svcD.TryEnableTestMode(tokenD, out errD);
                bool disableWasEnabled = svcD.DisableTestMode();
                bool disableAgain = svcD.DisableTestMode();
                ctxD.Backend.ResetCalls();
                string resetErrD;
                bool resetOkD = svcD.TryForceReset(tokenD, out replacedRaw, out resetErrD);
                Check("S-119 手动关闭：首次返回 true、再次 false；之后重置拒绝含“测试模式未启用”、Set=0、令牌未变", "True|False|False|True|0|True",
                    disableWasEnabled + "|" + disableAgain + "|" + resetOkD + "|" + (resetErrD != null && resetErrD.Contains("测试模式未启用"))
                    + "|" + ctxD.Backend.SetCalls + "|" + (ReferenceEquals(svcD.CurrentToken, tokenD) && svcD.IsTokenCurrent(tokenD)));

                ServiceContext ctxSh = NewContext("run-119d", 4);
                LunStateService svcSh = ctxSh.CreateService();
                svcSh.OnGameLoadedNormal();
                string errSh;
                svcSh.TryEnableTestMode(svcSh.CurrentToken, out errSh);
                svcSh.Shutdown();
                Check("S-119 Shutdown 自动关闭门禁（Context.Gate.IsEnabled=false）", false, ctxSh.Gate.IsEnabled);
            }

            // S-120：服务门禁被外部/手动失效后，TryForceReset 写入前再次复核拒绝（结构防御）
            {
                string seedJson = SerializeOrNull(new LunState { Favor = 19 });
                ServiceContext ctx = NewContext("run-120", 5);
                ctx.Backend.Seed(ns, stateKey, seedJson);
                LunStateService svc = ctx.CreateService();
                svc.OnGameLoadedNormal();
                SaveSessionToken token = svc.CurrentToken;
                string err;
                svc.TryEnableTestMode(token, out err);
                ctx.Gate.Disable();
                ctx.Backend.ResetCalls();
                string replacedRaw;
                string resetErr;
                bool ok = svc.TryForceReset(token, out replacedRaw, out resetErr);
                Check("S-120 门禁被关闭后 TryForceReset 拒绝：false、含“测试模式未启用”、Set/Get/Has=0、字段不变", "False|True|0|0|0|True|Loaded|False",
                    ok + "|" + (resetErr != null && resetErr.Contains("测试模式未启用")) + "|" + ctx.Backend.SetCalls + "|" + ctx.Backend.GetCalls + "|" + ctx.Backend.HasCalls
                    + "|" + (svc.RawText == seedJson) + "|" + svc.Status + "|" + svc.IsDirty);
            }

            // S-121：服务构造缺少门禁（null）必须 fail-closed（抛 ArgumentNullException，不允许无门禁运行）
            {
                bool nullGateThrows = false;
                try
                {
                    new LunStateService(
                        new FakeSaveBackend(),
                        () => new GuardFakeStore { RunId = "run-121", SlotId = 1 },
                        s => ((GuardFakeStore)s).RunId,
                        s => ((GuardFakeStore)s).SlotId,
                        m => { },
                        m => { },
                        m => { },
                        null);
                }
                catch (ArgumentNullException)
                {
                    nullGateThrows = true;
                }

                Check("S-121 LunStateService 缺少 TestModeGate（null）构造抛出 ArgumentNullException（fail-closed）", true, nullGateThrows);
            }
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
