using System;
using System.Collections.Generic;

namespace PlotExpansion.Core
{
    // Native saves are blocked during a conversation. Only the confirmed set
    // survives it. Later completions must never enter an already playing batch.
    internal sealed class FridayReport
    {
        private static readonly int[] Priority = { 6, 3, 2, 1, 4, 5 };
        private static readonly string[] Abilities = { "", "自动预警", "盘查替换", "收缴物资", "证据消除", "治安部物资" };
        private static readonly string[] Names = { "", "值夜班", "换电池", "累计上缴", "举报商人", "退休派对", "社区维稳" };
        internal readonly int Day, Rank, Tier, Favor, Previous, Batch;
        internal readonly string Line;
        internal readonly bool Thanks, Prior, Warn, Help, Weak;
        private readonly int priorMask;
        private readonly bool review;
        private bool confirmed;

        internal static int Done(LunState s)
        {
            int bits = 0;
            for (int i = 0; i < 6; i++)
                if (s.Opps[i].State == OpportunityStates.Done) bits |= 1 << i;
            return bits;
        }

        internal FridayReport(LunState s, int day)
        {
            Day = day;
            Line = s.Line;
            Favor = s.Favor;
            Tier = LunRules.GetAddictionTier(s);
            Rank = day == 26 ? 0 : s.Rank;
            priorMask = s.ReportedMask;
            for (int bits = priorMask; bits > 0; bits &= bits - 1) Previous++;
            Previous = Math.Min(5,Previous);
            if (day == 26) return;
            Batch = Done(s) & ~priorMask;
            Thanks = s.ThanksPending;
            Prior = s.PriorPending || (Thanks && Line==LunLines.White && s.OverreachHistory!=0);
            Weak = s.LowPotencyFeedbackPending;
            Warn = Rank >= 1 && Favor >= 30;
            Help = LunRules.CanRequest(Rank,Tier,Line==LunLines.Grey,2);
            review = Line == LunLines.White && Rank >= 3 && (s.ThirdReachedGrey ? Thanks : Previous < 3);
        }

        internal IEnumerable<string> Lines()
        {
            if (Thanks) yield return "[LEN-FRI-RECOVER-THANKS]";
            if (Prior) yield return "[LEN-FRI-RECOVER-PRIOR]";
            if (Weak) yield return "[LEN-LOW-POTENCY]";
            int count = 0;
            for (int bits = Batch; bits != 0; bits &= bits - 1) count++;
            bool main = true;
            foreach (int id in Priority)
            {
                if ((Batch & (1 << (id-1))) == 0) continue;
                yield return (main ? "[主要贡献 " : "[次要贡献 ") + Names[id] + "]";
                if (count >= 4)
                {
                    yield return "还有些事，我就不一件件说了。";
                    yield return "总之，这段时间你可帮了我不少忙。";
                    break;
                }
                main = false;
            }
            if (Rank <= Previous) yield break;
            if (Rank == 5)
            {
                if (Previous < 4) yield return "[集中表彰前两句]";
                yield return "[晋升 5级 D12遇袭回忆]";
            }
            else if (Rank-Previous > 1) yield return "[集中表彰 " + Rank + "级]";
            else yield return (Line == LunLines.Grey ? "[灰线晋升 " : "[白线晋升 ") + Rank + "级]";
            for (int i = Previous+1; i <= Rank; i++) yield return "[介绍 " + Abilities[i] + "]";
        }

        internal void Freeze(LunState s)
        {
            s.Visit = new VisitSnapshot { Kind="fri", Day=Day, RankAtArrival=Rank,
                TierAtArrival=Tier, FavorAtArrival=Favor };
        }

        internal void Progress(LunState s,string finished)
        {
            if(confirmed || s.Visit?.Day!=Day || s.Visit.Kind!="fri" || s.ReportedMask!=priorMask) return;
            if(finished=="[LEN-FRI-RECOVER-THANKS]" && Thanks && s.ThanksPending)
            {
                s.ThanksPending=false;
                s.PriorPending=Prior;
                if(s.ThirdReachedGrey) ScheduleReview(s);
            }
            if(finished=="[LEN-FRI-RECOVER-PRIOR]" && Prior) s.PriorPending=false;
        }

        internal bool Confirm(LunState s)
        {
            if (confirmed || Day <= 26 || (Day-26)%7 != 0 || s.Visit?.Kind != "fri" ||
                s.Visit.Day != Day || priorMask != s.ReportedMask || (Done(s) & Batch) != Batch) return false;
            confirmed = true;
            s.ReportedMask |= Batch;
            if (Thanks) s.ThanksPending = false;
            if (Prior) s.PriorPending=false;
            if (Weak) s.LowPotencyFeedbackPending = false;
            ScheduleReview(s);
            return true;
        }

        private void ScheduleReview(LunState s)
        {
            if (review && s.RoutineReview?.Done != true && s.RoutineReview?.Applied != true &&
                (s.RoutineReview?.ScheduledDay ?? 0) == 0 && (s.ReviewFlags?.LunReviewedAtRank ?? 0) == 0)
                s.RoutineReview = new RoutineReviewState { ScheduledDay = Day+1 };
        }
    }
}
