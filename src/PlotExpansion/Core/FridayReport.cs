using System;
using System.Collections.Generic;

namespace PlotExpansion.Core
{
    // Award at arrival. Confirm only when the next module actually starts.
    internal sealed class FridayReport
    {
        private static readonly int[] Priority = { 6, 3, 2, 1, 4, 5 };
        private static readonly string[] Names={"","NIGHT","BATTERY","TURNIN","MERCHANT","PARTY","STABILITY"};
        private readonly string high,low;
        internal readonly int Day, Rank, Tier, Favor, Previous, Batch;
        internal readonly string Line;
        internal readonly bool Thanks, Prior, Warn, Help, Weak;
        private readonly int priorMask;
        private readonly bool review;
        private bool confirmed;
        private readonly string lastPromotion;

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
            high=LunRules.Introduction(s,Rank);
            low=LunRules.Introduction(s,Rank-1);
            Thanks = s.ThanksPending;
            Prior = s.PriorPending || (Thanks && Line==LunLines.White && s.OverreachHistory!=0);
            Weak = s.LowPotencyFeedbackPending;
            Warn = Rank >= 1 && Favor >= 30;
            Help = LunRules.CanRequest(Rank,Tier,Line==LunLines.Grey,2);
            review = Line == LunLines.White && Rank >= 3 && (s.ThirdReachedGrey ? Thanks : Previous < 3);
            if(Batch!=0) foreach(var id in Lines()) lastPromotion=id;
        }

        internal IEnumerable<string> Lines()
        {
            if (Thanks) yield return "[LEN-FRI-RECOVER-THANKS]";
            if (Prior) yield return "[LEN-FRI-RECOVER-PRIOR]";
            if (Weak) yield return "[LEN-LOW-POTENCY]";
            bool main=true;
            foreach(int id in Priority)
            {
                if((Batch & (1<<(id-1)))==0) continue;
                yield return "[LEN-FRI-"+Names[id]+(main?"-MAIN":"-SHORT")+(id==4?"-ALT":"")+"]";
                main=false;
            }
            if(Rank<=Previous) yield break;
            bool two=Rank-Previous==2;
            bool grey=Line==LunLines.Grey;
            string route=grey?"G":"W";
            yield return "[LEN-FRI-RANK-"+(two?"DOUBLE-":"")+route+"]";
            if(two && Previous==0)
            {
                yield return "[LEN-FRI-PAIR12-"+route+"]";
                yield break;
            }
            if(two) yield return "[LEN-FRI-RANK"+(Rank-1)+"-BRIEF"+(low=="B"?"-G-PRIOR":"")+"]";
            string suffix=Rank==1 || high=="A" ? (grey?"INFO-G":"INFO") :
                high=="unknown"?"GENERIC":route+"-PRIOR";
            yield return "[LEN-FRI-RANK"+Rank+"-"+suffix+"]";
        }

        internal string Lead(string id) => Previous==3 && Rank==5 && high=="A" &&
            id.StartsWith("[LEN-FRI-RANK5-INFO",StringComparison.Ordinal) ?
            (Line==LunLines.Grey?"另外，":"对了，"):"";

        internal string Warning(bool seeded,int crimes,int days,bool vip,bool replacementConfirmed)
        {
            if(!Warn || !seeded || vip || crimes<50 || days<1 || days>9) return null;
            if(replacementConfirmed) return days==1?"REPLACE-TOMORROW":"REPLACE-DAYS";
            bool grey=Line==LunLines.Grey;
            if(days==1) return grey?"TOMORROW-G":"TOMORROW-W";
            return grey?"DAYS-G":"DAYS";
        }

        internal void Freeze(LunState s)
        {
            s.Visit = new VisitSnapshot { Kind="fri", Day=Day, RankAtArrival=Rank,
                TierAtArrival=Tier, FavorAtArrival=Favor };
        }

        internal bool Checkpoint(string id) => id!=null && (id==lastPromotion ||
            id=="[LEN-FRI-RECOVER-THANKS]" || id=="[LEN-FRI-RECOVER-PRIOR]" ||
            id=="[LEN-LOW-POTENCY]" || id.StartsWith("[LEN-FRI-RANK-",StringComparison.Ordinal));

        internal void Progress(LunState s,string finished)
        {
            if(confirmed || !Checkpoint(finished) || s.Visit?.Day!=Day || s.Visit.Kind!="fri" ||
               s.ReportedMask!=priorMask || s.LastOpening!=Day) return;
            if(finished==lastPromotion) { Confirm(s); return; }
            if(finished=="[LEN-LOW-POTENCY]" && Weak) s.LowPotencyFeedbackPending=false;
            if(finished.StartsWith("[LEN-FRI-RANK-",StringComparison.Ordinal) && !s.ThirdReachedGrey)
                ScheduleReview(s);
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
            if(!s.ThirdReachedGrey) ScheduleReview(s);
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
