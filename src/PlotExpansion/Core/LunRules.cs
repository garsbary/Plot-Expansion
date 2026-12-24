using System;

namespace PlotExpansion.Core
{
    /// <summary>
    /// 伦警官线纯规则层（M1-A）。
    /// 只实现已审核的规则与数值；不读写存档、不访问任何游戏对象。
    /// 变量命名按规格：`addictionTier`（成瘾档：0–3）与 `dailyExposureRate`（每日越界增量：0 / 1 / 1.5 / 2）分开；
    /// 周五判定公式：E = V + 5 × dailyExposureRate（V = 当前 exposure，E = 周五结算后预期越界值）。
    /// </summary>
    public static class LunRules
    {
        public const int FavorMin = 0;
        public const int FavorMax = 100;

        public const int AddictionMin = 0;
        public const int AddictionMax = 12;

        public const double ExposureMin = 0.0;
        public const double ExposureMax = 30.0;
        public const double ExposureStep = 0.5;

        /// <summary>清查判定阈值：V ≥ 30 或 E ≥ 30（含等号）。</summary>
        public const double InspectionThreshold = 30.0;

        /// <summary>周五 E 的预测天数（固定 5 天）。</summary>
        public const double ExposureForecastDays = 5.0;

        public const int RankMax = 5;

        /// <summary>v0.1 只有六个晋升机会（①–⑥）；⑦ 不加入、不计数（Q-04）。</summary>
        public const int AdvancementOpportunityCount = 6;

        /// <summary>购买 + 交违禁品每周好感累计上限。</summary>
        public const int WeeklyFavorGainCap = 20;

        /// <summary>每次晋升完成的好感奖励（不受每周 +20 上限约束）。</summary>
        public const int AdvancementFavorGain = 20;

        /// <summary>每次来访由三个正向来源累计的成瘾最多 +3（购买 / 交违禁品 / 越权各一次）。</summary>
        public const int MaxAddictionGainPerVisit = 3;

        /// <summary>越权成瘾品价值单位：每个越级等级 50。</summary>
        public const int OverreachContrabandUnitValue = 50;

        // ───────────────────────── 成瘾档 / 每日越界增量 ─────────────────────────

        /// <summary>
        /// `addictionTier`（成瘾档）：白线或 addiction ≤ 0 → 0；
        /// 灰线：1–4 → 1、5–8 → 2、9–12 → 3。
        /// </summary>
        public static int GetAddictionTier(string line, int addiction)
        {
            if (!string.Equals(line, LunLines.Grey, StringComparison.Ordinal) || addiction <= 0)
            {
                return 0;
            }

            if (addiction <= 4)
            {
                return 1;
            }

            if (addiction <= 8)
            {
                return 2;
            }

            return 3;
        }

        /// <summary>按当前状态取 `addictionTier`。</summary>
        public static int GetAddictionTier(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return GetAddictionTier(state.Line, state.Addiction);
        }

        /// <summary>
        /// `dailyExposureRate`（每日越界增量）：由成瘾档查表。
        /// 0 → 0、1 → 1、2 → 1.5、3 → 2。不是成瘾档本身。
        /// </summary>
        public static double GetDailyExposureRate(int addictionTier)
        {
            switch (addictionTier)
            {
                case 1:
                    return 1.0;
                case 2:
                    return 1.5;
                case 3:
                    return 2.0;
                default:
                    return 0.0;
            }
        }

        // ───────────────────────── 越界与周五清查判定 ─────────────────────────

        /// <summary>E = V + 5 × dailyExposureRate（V = exposure；不做封顶，判定时与 30 比较）。</summary>
        public static double ExpectedExposure(double exposure, int addictionTier)
        {
            return exposure + ExposureForecastDays * GetDailyExposureRate(addictionTier);
        }

        /// <summary>按当前状态计算 E（内部先取 `addictionTier` 再查 `dailyExposureRate`）。</summary>
        public static double ExpectedExposure(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return ExpectedExposure(state.Exposure, GetAddictionTier(state));
        }

        /// <summary>
        /// 周五对话结束判定：V ≥ 30 或 E ≥ 30（含等号）→ 触发内部清查。
        /// 时机：周五当天每日开始 tick 已执行后，对话结束时调用。
        /// </summary>
        public static bool IsInspectionTriggered(double exposure, int addictionTier)
        {
            return exposure >= InspectionThreshold
                || ExpectedExposure(exposure, addictionTier) >= InspectionThreshold;
        }

        /// <summary>按当前状态执行周五对话结束判定（不修改状态；清零/冻结由后续里程碑接入时处理）。</summary>
        public static bool IsInspectionTriggered(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return IsInspectionTriggered(state.Exposure, GetAddictionTier(state));
        }

        /// <summary>把越界值夹到 0–30，并按 0.5 最小步长取整（四舍五入到最近半点）。</summary>
        public static double ClampExposure(double value)
        {
            double clamped = value < ExposureMin ? ExposureMin : (value > ExposureMax ? ExposureMax : value);
            double steps = Math.Round(clamped / ExposureStep, MidpointRounding.AwayFromZero);
            double snapped = steps * ExposureStep;
            if (snapped < ExposureMin)
            {
                return ExposureMin;
            }

            if (snapped > ExposureMax)
            {
                return ExposureMax;
            }

            return snapped;
        }

        /// <summary>越界增减：结果限定 0–30、步长 0.5。</summary>
        public static double AddExposure(double current, double delta)
        {
            return ClampExposure(current + delta);
        }

        /// <summary>
        /// 每日越界 tick（日切用）：仅灰线、`phase=post`、`day > frozenUntilDay` 时
        /// 加当天的 `dailyExposureRate`；白线不加、冻结日（含冻结结束的周三当天）不加。
        /// 返回是否改变了 exposure。调用顺序：每天开始时执行一次（含周五当天）；
        /// 周五对话结束再用更新后的 V 计算 E = V + 5 × dailyExposureRate。
        /// 调用方契约：同一游戏日最多调用一次。本函数只按传入 day 计算，不记录“当天是否已执行”，
        /// 同一天重复调用会重复增加；持久化去重字段（如 `lastExposureTickDay`）需先确认并补入 §5.1，M1-A 未添加。
        /// </summary>
        public static bool ApplyDailyExposureTick(LunState state, int day)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal)
                || !string.Equals(state.Phase, LunPhases.Post, StringComparison.Ordinal)
                || day <= state.FrozenUntilDay)
            {
                return false;
            }

            double rate = GetDailyExposureRate(GetAddictionTier(state));
            if (rate <= 0.0)
            {
                return false;
            }

            double next = AddExposure(state.Exposure, rate);
            if (next == state.Exposure)
            {
                return false;
            }

            state.Exposure = next;
            return true;
        }

        // ───────────────────────── 好感 ─────────────────────────

        /// <summary>好感增减并夹在 0–100。</summary>
        public static int ApplyFavorDelta(int favor, int delta)
        {
            long value = (long)favor + delta;
            if (value < FavorMin)
            {
                return FavorMin;
            }

            if (value > FavorMax)
            {
                return FavorMax;
            }

            return (int)value;
        }

        /// <summary>
        /// 购买 / 交违禁品这类每周好感增长：每次尝试 amount，受每周累计上限 +20 约束；
        /// 实际只计成功增加的部分（好感封顶 100 时未生效的部分不计入每周已用额度）。
        /// 不改状态；调用方把 Favor / WeeklyFavorGained 写回状态与到访快照。
        /// </summary>
        public static FavorGainResult GainWeeklyFavor(int favor, int weeklyFavorGained, int amount)
        {
            int safeFavor = favor < FavorMin ? FavorMin : (favor > FavorMax ? FavorMax : favor);
            int safeWeekly = weeklyFavorGained < 0 ? 0 : (weeklyFavorGained > WeeklyFavorGainCap ? WeeklyFavorGainCap : weeklyFavorGained);
            if (amount <= 0)
            {
                return new FavorGainResult(safeFavor, safeWeekly, 0);
            }

            int weeklyRoom = WeeklyFavorGainCap - safeWeekly;
            int favorRoom = FavorMax - safeFavor;
            int applied = Math.Min(amount, Math.Min(weeklyRoom, favorRoom));
            return new FavorGainResult(safeFavor + applied, safeWeekly + applied, applied);
        }

        // ───────────────────────── 成瘾 ─────────────────────────

        /// <summary>
        /// 尝试记一次本次来访的正向成瘾来源（购买 / 交违禁品 / 越权）。
        /// 仅灰线、且存在当前到访快照时有效；每个来源每次来访只成功一次，三源合计最多 +3。
        /// 成功时把 +1 累计到 `pendingAddictionDelta`（对话结束才并入 `addiction`）。
        /// </summary>
        public static bool TryAccrueAddiction(LunState state, AddictionSource source)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal))
            {
                return false;
            }

            VisitSnapshot visit = state.Visit;
            if (visit == null)
            {
                return false;
            }

            switch (source)
            {
                case AddictionSource.Purchase:
                    if (visit.PurchaseAddiction)
                    {
                        return false;
                    }

                    visit.PurchaseAddiction = true;
                    break;
                case AddictionSource.Contraband:
                    if (visit.ContrabandAddiction)
                    {
                        return false;
                    }

                    visit.ContrabandAddiction = true;
                    break;
                case AddictionSource.Overreach:
                    if (visit.OverturnAddiction)
                    {
                        return false;
                    }

                    visit.OverturnAddiction = true;
                    break;
                default:
                    return false;
            }

            state.PendingAddictionDelta += 1;
            return true;
        }

        /// <summary>
        /// 记录一次成瘾减量（赛纳普斯 −10、奥克莫吸 −2 等），先累计到 `pendingAddictionDelta`，
        /// 对话结束统一结算。仅灰线有效；amount 取正数表示减多少。
        /// 语义：每次实际成交的治疗品各调用一次，同一来访可多次累计（定稿未设每次来访减量次数上限）。
        /// 事件级 / 单件成交防重复由调用方（购买阶段成交结算）负责，本函数不做来源去重或次数限制。
        /// </summary>
        public static bool AddAddictionReduction(LunState state, int amount)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (amount <= 0 || !string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal))
            {
                return false;
            }

            state.PendingAddictionDelta -= amount;
            return true;
        }

        /// <summary>
        /// 对话结束统一结算成瘾：`addiction = clamp(addiction + pendingAddictionDelta, 0, 12)`，
        /// 并清空 `pendingAddictionDelta`。
        /// 灰线归 0 → `line=white`、`thanksPending=true`、`addiction=0`（回白后不再转灰）。
        /// 白线恒 0；未定线（`phase=pre` 等空 line）只清 pending、不改 addiction/line。
        /// </summary>
        public static void CommitPendingAddiction(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            int pending = state.PendingAddictionDelta;
            state.PendingAddictionDelta = 0;

            if (string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal))
            {
                long sum = (long)state.Addiction + pending;
                int next = sum < AddictionMin ? AddictionMin : (sum > AddictionMax ? AddictionMax : (int)sum);
                if (next <= 0)
                {
                    state.Addiction = 0;
                    state.Line = LunLines.White;
                    state.ThanksPending = true;
                }
                else
                {
                    state.Addiction = next;
                }

                return;
            }

            if (string.Equals(state.Line, LunLines.White, StringComparison.Ordinal))
            {
                state.Addiction = 0;
            }
        }

        // ───────────────────────── 警衔 / 晋升机会 ─────────────────────────

        /// <summary>
        /// 警衔 = min(5, 机会 1..6 中 `done` 的数量)。只统计 1..6；`missed` 不算；⑦ 不参与。
        /// </summary>
        public static int CalculateRank(Opportunity[] opps)
        {
            if (opps == null)
            {
                return 0;
            }

            int limit = Math.Min(opps.Length, AdvancementOpportunityCount);
            int done = 0;
            for (int i = 0; i < limit; i++)
            {
                Opportunity opp = opps[i];
                if (opp != null && string.Equals(opp.State, OpportunityStates.Done, StringComparison.Ordinal))
                {
                    done++;
                }
            }

            return Math.Min(RankMax, done);
        }

        /// <summary>按当前状态的 opps 计算警衔（只算 1..6）。</summary>
        public static int CalculateRank(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            return CalculateRank(state.Opps);
        }

        /// <summary>
        /// 完成一个晋升机会（1..6）：要求该项为 `open`；
        /// 置 `done`、记录完成日、好感 +20（不受每周上限约束）、按已完成数重算警衔。
        /// ⑦ 不加入（oppId 不在 1..6 返回 false）。
        /// </summary>
        public static bool CompleteOpportunity(LunState state, int oppId, int day)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (oppId < 1 || oppId > AdvancementOpportunityCount)
            {
                return false;
            }

            Opportunity[] opps = state.Opps;
            if (opps == null || opps.Length < AdvancementOpportunityCount)
            {
                return false;
            }

            Opportunity opp = opps[oppId - 1];
            if (opp == null || !string.Equals(opp.State, OpportunityStates.Open, StringComparison.Ordinal))
            {
                return false;
            }

            opp.State = OpportunityStates.Done;
            opp.Day = day;
            state.Favor = ApplyFavorDelta(state.Favor, AdvancementFavorGain);
            state.Rank = CalculateRank(opps);
            return true;
        }

        // ───────────────────────── 服务扣费 / 越权 ─────────────────────────

        /// <summary>服务按目标等级扣好感：2 级 −10、3 级 −20、4 级 −30、5 级 −40（1 级无服务，返回 0）。</summary>
        public static int GetServiceFavorCost(int targetRank)
        {
            switch (targetRank)
            {
                case 2:
                    return 10;
                case 3:
                    return 20;
                case 4:
                    return 30;
                case 5:
                    return 40;
                default:
                    return 0;
            }
        }

        /// <summary>服务按目标等级加越界的基础值：2 级 +1、3 级 +2、4 级 +3、5 级 +4（1 级无服务，返回 0）。</summary>
        public static int GetServiceExposureGain(int targetRank)
        {
            switch (targetRank)
            {
                case 2:
                    return 1;
                case 3:
                    return 2;
                case 4:
                    return 3;
                case 5:
                    return 4;
                default:
                    return 0;
            }
        }

        /// <summary>越级等级 = max(0, 目标等级 − 当前等级)。</summary>
        public static int GetOverreachLevel(int currentRank, int targetRank)
        {
            int diff = targetRank - currentRank;
            return diff > 0 ? diff : 0;
        }

        /// <summary>越权额外越界：越级等级 &gt; 0 时 +1；本职（越级 0）为 0。</summary>
        public static int GetOverreachExposureBonus(int currentRank, int targetRank)
        {
            return GetOverreachLevel(currentRank, targetRank) > 0 ? 1 : 0;
        }

        /// <summary>服务总越界增量 = 目标等级基础值 + 越权额外 +1。</summary>
        public static int GetTotalServiceExposureGain(int currentRank, int targetRank)
        {
            return GetServiceExposureGain(targetRank) + GetOverreachExposureBonus(currentRank, targetRank);
        }

        /// <summary>越权当面交付成瘾品的价值下限：50 × 越级等级（本职为 0）。</summary>
        public static int GetOverreachContrabandValue(int currentRank, int targetRank)
        {
            return GetOverreachLevel(currentRank, targetRank) * OverreachContrabandUnitValue;
        }
    }

    /// <summary>本次来访中可各记一次的三类正向成瘾来源。</summary>
    public enum AddictionSource
    {
        Purchase = 0,
        Contraband = 1,
        Overreach = 2
    }

    /// <summary>每周好感增长计算结果（不修改状态）。</summary>
    public sealed class FavorGainResult
    {
        public FavorGainResult(int favor, int weeklyFavorGained, int applied)
        {
            Favor = favor;
            WeeklyFavorGained = weeklyFavorGained;
            Applied = applied;
        }

        /// <summary>本次增长后的好感（0–100）。</summary>
        public int Favor { get; private set; }

        /// <summary>本次增长后的每周已累计获得好感（0–20）。</summary>
        public int WeeklyFavorGained { get; private set; }

        /// <summary>本次实际生效的好感增量（受每周上限与好感 100 封顶共同约束）。</summary>
        public int Applied { get; private set; }
    }
}
