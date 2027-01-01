using System;
using System.Collections.Generic;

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

        public const int WeeklyAddictionCap = 2;

        internal static void Received(LunState s,string id,int effectLevel,bool toxic,bool verifiedChemical=false)
        {
            if(s.Visit?.Kind!="fri" || s.Visit.Day<26 || (s.Visit.Day-26)%7!=0 || s.Line!=LunLines.Grey || s.DeathPending ||
               s.LunDead) return;
            if(id=="pink_injector" || id=="pure_white_injector")
            {
                TryAccrueAddiction(s,AddictionSource.Purchase);
                return;
            }
            if(!verifiedChemical && id!="dream_dust" && id!="fanta_pill") return;
            if(toxic) { s.DeathPending=true; s.LowPotencyFeedbackPending=false; return; }
            if(effectLevel==1) s.LowPotencyFeedbackPending=true;
            if(effectLevel>=2) TryAccrueAddiction(s,AddictionSource.Purchase);
        }

        internal static void FinishFriday(LunState s)
        {
            if(s.Visit?.Kind!="fri") return;
            if(!s.DeathPending && !s.LunDead) CommitPendingAddiction(s);
            else { s.PendingAddictionDelta=0; s.PendingAddictionReduction=0; }
            s.Visit=null;
        }

        internal static bool CanRequest(int rank,int tier,bool grey,int target)
        {
            if(rank<1 || rank>5 || target<2 || target>5 || tier<0 || tier>3) return false;
            return target<=rank+(grey?Math.Max(0,tier-1):0);
        }

        // Called on the transaction copy after all service debits and the effect are staged.
        internal static bool MarkAccepted(LunState s,int target,int paidFavor,int submitted,bool eligible,bool effectStaged)
        {
            var visit=s.Visit;
            if(visit==null || s.Line!=LunLines.Grey || !eligible || !effectStaged ||
               target<2 || target>5 || visit.RankAtArrival<1 || target<=visit.RankAtArrival ||
               !CanRequest(visit.RankAtArrival,visit.TierAtArrival,true,target) ||
               paidFavor!=GetServiceFavorCost(target) ||
               submitted<GetOverreachContrabandValue(visit.RankAtArrival,target)) return false;
            int bit=1<<(target-2);
            if((s.OverreachHistory & bit)!=0) return false;
            s.OverreachHistory|=bit;
            return true;
        }

        internal static string Introduction(LunState s,int target)
        {
            if(target<2 || target>5) return "unknown";
            if((s.OverreachHistory & (1<<(target-2)))!=0) return s.Line==LunLines.Grey?"B":"C";
            return s.HistoryUnknown?"unknown":"A";
        }

        // D-123 is routing, never an eligibility test.
        internal static bool KeepsHandoff(string line,int tier,LunPurchase.Drug drug) =>
            line==LunLines.Grey && tier>=1 && tier<=3 && drug==LunPurchase.Drug.Strong;

        internal static bool StageHandoff(LunState s,int day,int publicValue,bool effective,bool weak)
        {
            var v=s.Visit;
            if(v==null || v.Kind!="fri" || v.Day!=day || v.ContrabandUsed ||
                publicValue<0 || s.LunDead || s.DeathPending) return false;
            int before=s.ContrabandTotal;
            s.ContrabandTotal=checked(before+publicValue);
            if(before<500 && s.ContrabandTotal>=500)
            {
                var o=s.Opps[2];
                if(o.State==OpportunityStates.Locked) o.State=OpportunityStates.Open;
                CompleteOpportunity(s,3,day);
            }
            var gain=GainWeeklyFavor(s.Favor,v.WeeklyFavorGained,10);
            s.Favor=gain.Favor;
            v.WeeklyFavorGained=gain.WeeklyFavorGained;
            if(s.Line==LunLines.Grey)
            {
                if(effective) TryAccrueAddiction(s,AddictionSource.Contraband);
                if(weak) s.LowPotencyFeedbackPending=true;
            }
            v.ContrabandUsed=true;
            return true;
        }

        // D-58/59。仅针对实际私用的梦尘、芬太片，反馈与毒性独立，出口留待裁决。
        private const int EffectiveEuphoria = 1000;
        internal static (bool Effective, bool Weak, bool Toxic) ChemicalEffects(int euphoria, int toxicity) =>
            (euphoria >= EffectiveEuphoria, euphoria >= 750 && euphoria < EffectiveEuphoria, toxicity >= 750);

        // D-113。两种化学品实售共用购买来源。
        internal static bool RecordChemicalPurchase(LunState state, string id, int euphoria)
        {
            int tier = state.Visit?.TierAtArrival ?? 0;
            if (tier < 1 || tier > 3 || euphoria < EffectiveEuphoria) return false;
            if (id != "fanta_pill" && id != "dream_dust") return false;
            return TryAccrueAddiction(state, AddictionSource.Purchase);
        }

        /// <summary>待结算可记录三个来源，实际增量另受自然周限制。</summary>
        public const int MaxAddictionGainPerVisit = 3;

        /// <summary>赛纳普斯物品 ID（成瘾减少 −10，不受纯度参数影响）。</summary>
        public const string SanapusItemId = "item_black_injector";

        /// <summary>赛纳普斯成瘾减少值（正数表示减多少）。</summary>
        public const int SanapusAddictionReduction = 10;

        /// <summary>奥克莫吸唯一可交易物品：奥克莫吸注射器（`liquid_nomore` 只是瓶内液体成分，不是物品 ID）。</summary>
        public const string OkomoxiInjectorItemId = "item_pink_alt_injector";

        /// <summary>合规奥克莫吸注射器的成瘾减少值（同一次来访同一物品 ID 最多计一次）。</summary>
        public const int OkomoxiAddictionReduction = 1;

        /// <summary>奥克莫吸注射器产生成瘾减少所需的最低实际纯度（掺兑级 `cut_product` 下限 45%）。</summary>
        public const double OkomoxiMinPurityPercent = 45.0;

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
        /// 每日越界 tick（日切用）：带持久化去重水位 `LastExposureTickDay`。
        /// 仅当 `day &gt;= 1` 且 `day &gt; state.LastExposureTickDay` 时执行当日处理，并**无条件**写回
        /// `state.LastExposureTickDay = day`（白线 / `pre` / 冻结日 / 已达 30 也算该日已处理）。
        /// 涨越界条件仍为：灰线、`phase=post`、`day &gt; frozenUntilDay`、`rate &gt; 0`；加当天的 `dailyExposureRate`。
        /// 白线不加；冻结日（含冻结结束的周三当天）不加；跨多日只按传入当天执行一次、不补算中间日；
        /// 日期回拨或同一天重复调用直接返回 false、不改状态。
        /// 返回是否实际改变了 exposure。调用顺序：每天开始时执行一次（含周五当天）；
        /// 周五对话结束再用更新后的 V 计算 E = V + 5 × dailyExposureRate。
        /// </summary>
        public static bool ApplyDailyExposureTick(LunState state, int day)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (day < 1 || day <= state.LastExposureTickDay)
            {
                return false;
            }

            // 先推进水位：无论当天是否实际加越界，同一游戏日都只处理一次。
            state.LastExposureTickDay = day;

            if (!string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal)
                || !string.Equals(state.Phase, LunPhases.Post, StringComparison.Ordinal)
                || day < 26 || day <= state.FrozenUntilDay)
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
        /// 仅灰线、且存在当前到访快照时有效；三个来源各自独立、每个来源每次来访只成功一次（各 +1），
        /// 三源最多记录三次，D-61 每周实际最多 +2。
        /// 成功时把 +1 累计到 `pendingAddictionDelta`（对话结束才并入 `addiction`）。
        /// 任一来访来源成功都会在 `CommitPendingAddiction` 触发「成瘾增加优先于减少」。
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
        /// 按物品 ID 与实际纯度查表得到成瘾减少值（正数表示减多少；0 = 不产生减少）。
        /// 赛纳普斯 `item_black_injector` → 10（忽略纯度参数）；
        /// 奥克莫吸只认可交易注射器 `item_pink_alt_injector`，且纯度须 ≥ 45.0（掺兑级及以上）→ 1（NaN 不达标）；
        /// `liquid_nomore` 只是瓶内液体/活性成分 ID，不是可交易物品，永久返回 0；未知 ID 返回 0。
        /// </summary>
        public static int GetAddictionReductionAmount(string itemId, double purityPercent)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            if (string.Equals(itemId, SanapusItemId, StringComparison.Ordinal))
            {
                return SanapusAddictionReduction;
            }

            if (string.Equals(itemId, OkomoxiInjectorItemId, StringComparison.Ordinal))
            {
                if (!double.IsNaN(purityPercent) && purityPercent >= OkomoxiMinPurityPercent)
                {
                    return OkomoxiAddictionReduction;
                }

                return 0;
            }

            return 0;
        }

        /// <summary>
        /// 为本次来访记录一次成瘾减少：仅灰线、有当前 `Visit`、物品 ID 非空且按规则可产生减少时有效；
        /// 按 `Visit.ReductionItemIds`（Ordinal）在同一来访内去重——同一物品 ID 只计一次，不同 ID 分别计；
        /// 未达纯度门槛、`liquid_nomore` 或未知 ID 不记，也不占用去重名额。
        /// 成功时把减少量累计到 `pendingAddictionReduction`（不修改 `pendingAddictionDelta`），
        /// 由 `CommitPendingAddiction` 在无任何有效正向增加时才结算；即使本次已有增加也允许记录，以保证成交顺序无关。
        /// 去重列表只属当前来访：调用方来访结束时清空 `Visit`，下一次来访重新计算。
        /// </summary>
        public static bool TryAddAddictionReduction(LunState state, string itemId, double purityPercent)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(itemId))
            {
                return false;
            }

            VisitSnapshot visit = state.Visit;
            if (visit == null)
            {
                return false;
            }

            int amount = GetAddictionReductionAmount(itemId, purityPercent);
            if (amount <= 0)
            {
                return false;
            }

            if (visit.ReductionItemIds == null)
            {
                visit.ReductionItemIds = new List<string>();
            }

            for (int i = 0; i < visit.ReductionItemIds.Count; i++)
            {
                if (string.Equals(visit.ReductionItemIds[i], itemId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            visit.ReductionItemIds.Add(itemId);
            state.PendingAddictionReduction += amount;
            return true;
        }

        /// <summary>
        /// 对话结束统一结算成瘾：取出并清空 `pendingAddictionDelta` / `pendingAddictionReduction`。
        /// 只要购买 / 上缴 / 越权任一来源本次产生有效正向增加（`gain &gt; 0` 或对应 visit 标记为真），
        /// 就只结算正向增加，本次所有成瘾减少不生效（不抵消、不结转）；否则结算已去重的减少。
        /// 灰线：`addiction = clamp(addiction + delta, 0, 12)`，归 0 → `line=white`、`thanksPending=true`、`addiction=0`
        /// （回白后不再转灰）。白线恒 0；未定线（`phase=pre` 等空 line）只清 pending、不改 addiction/line。
        /// 不在此函数清空 `Visit`（由调用方来访结束时统一置空）。
        /// </summary>
        public static void CommitPendingAddiction(LunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            int gain = state.PendingAddictionDelta;
            int reduction = state.PendingAddictionReduction;
            state.PendingAddictionDelta = 0;
            state.PendingAddictionReduction = 0;

            if (gain < 0)
            {
                gain = 0;
            }

            if (reduction < 0)
            {
                reduction = 0;
            }

            VisitSnapshot visit = state.Visit;
            bool hasIncrease = gain > 0
                || (visit != null && (visit.PurchaseAddiction || visit.ContrabandAddiction || visit.OverturnAddiction));

            if (string.Equals(state.Line, LunLines.Grey, StringComparison.Ordinal))
            {
                // D1 是周一。旧快照缺日期沿用已有周，过期回调不能刷新额度。
                int day = visit?.Day ?? 0;
                int week = day > 0 ? (day - 1) / 7 + 1 : Math.Max(1, state.AddictionWeek);
                if (week < state.AddictionWeek) return;
                if (week > state.AddictionWeek)
                {
                    state.AddictionWeek = week;
                    state.WeeklyAddictionGained = 0;
                }
                int remaining = Math.Max(0, WeeklyAddictionCap - state.WeeklyAddictionGained);
                long delta = hasIncrease ? Math.Min(gain, remaining) : -reduction;
                long sum = (long)state.Addiction + delta;
                int next = sum < AddictionMin ? AddictionMin : (sum > AddictionMax ? AddictionMax : (int)sum);
                if (next > state.Addiction) state.WeeklyAddictionGained += next - state.Addiction;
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
        /// 只记录达成日，实际周五开场选中时才兑现。
        /// ⑦ 不加入（oppId 不在 1..6 返回 false）。
        /// </summary>
        public static bool CompleteOpportunity(LunState state, int oppId, int day)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (day <= 0 || oppId < 1 || oppId > AdvancementOpportunityCount)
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

            opp.Day = day;
            opp.State = OpportunityStates.Earned;
            return true;
        }

        internal static void Pay(LunState state, Opportunity opp)
        {
            if (opp.State != OpportunityStates.Earned) return;
            opp.State = OpportunityStates.Done;
            state.Favor = ApplyFavorDelta(state.Favor, AdvancementFavorGain);
            state.Rank = CalculateRank(state);
            if (state.Line == LunLines.Grey && state.Rank >= 3) state.ThirdReachedGrey = true;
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
