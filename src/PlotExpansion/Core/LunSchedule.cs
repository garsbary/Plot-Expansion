namespace PlotExpansion.Core
{
    internal sealed class EarlyGain
    {
        private bool spent;
        // Physical instances, not item IDs. A late callback may carry a previously unseen item.
        private System.Collections.Generic.HashSet<object> sales = new System.Collections.Generic.HashSet<object>();
        internal bool BeginSale(object item) => item!=null && sales!=null && sales.Add(item);
        internal void Close() => sales=null;

        internal int Apply(int before,int after)
        {
            if(after<=before) return after;
            if(spent) return before;
            spent=true;
            return before+1;
        }
    }

    internal static class LunSchedule
    {
        internal const string Shot = "officerLunShot";
        internal const string Duty = "officerLunBackOnDuty";
        internal const int ThirdDay = 21;
        internal const string Medical = "plotlun_medical";
        internal const string Friday = "plotlun_fri";
        internal const string Battery = "plotlun_battery";
        internal const string Night = "plotlun_night";
        internal const string Emergency = "plotlun_emergency";
        internal const string Patrol = "plotlun_patrol";

        internal static bool RetirementDue(int day,int anchor) =>
            day>=62 && anchor>=0 && day-anchor>=31;

        internal static bool BatteryTarget(bool cell,bool source,int capacity) => cell && source && capacity==250;

        internal static bool BatteryBoundary(LunState state,int day,bool closing)
        {
            if(state.Phase!=LunPhases.Post || day<36) return false;
            var o=state.Opps[1];
            if(o.State!=OpportunityStates.Locked && o.State!=OpportunityStates.Open) return false;
            // Open without a D36 visit reserves D41 even if D40 treatment succeeds.
            if(day==36 && state.Line==LunLines.Grey && o.State==OpportunityStates.Locked)
            { o.State=OpportunityStates.Open; return true; }
            if(day>41 || (day==41 && closing) ||
                ((day>36 || (day==36 && closing)) && (state.LastVisitDay==36 ||
                    (o.State==OpportunityStates.Locked && state.Line==LunLines.White))))
            { o.State=OpportunityStates.Missed; return true; }
            return false;
        }

        internal static bool MissNight(LunState state, int day, bool closing)
        {
            var opp = state.Opps[0];
            if ((day < 29 || (day == 29 && !closing)) ||
                (opp.State != OpportunityStates.Locked && opp.State != OpportunityStates.Open)) return false;
            opp.State = OpportunityStates.Missed;
            return true;
        }

        internal static bool HealingSale(string item, bool medical) =>
            item == "fanta_pill" || (medical || item == "dream_dust" || item == "pink_injector" ||
                item == "pure_white_injector" || item == "pink_alt_injector");

        internal static string DutyOpening(LunState s) => s.D12MedicalSold ? "[LEN-D16-SALE-THANKS]" : null;

        internal static bool Suppress(int day, string id) => day >= 19 &&
            (id == "officerLunSurplus" || id == "officerLunInspection");

        private static int Bit(int day) => day == 12 ? 1 : day == 16 ? 2 : day == ThirdDay ? 4 : 0;

        internal static string Due(LunState state, int day)
        {
            if (day < state.LastExposureTickDay || state.LunDead || state.DeathPending || day <= state.LastVisitDay) return null;
            if (state.Phase == LunPhases.Pre)
            {
                if (day <= state.LastEarlyDay || (state.EarlyTradeMask & Bit(day)) != 0) return null;
                return day == 12 ? Shot : day == 16 ? Duty : day == ThirdDay ? Medical : null;
            }
            if(state.Phase==LunPhases.Post &&
               ((day==36 && state.Line==LunLines.White && state.Opps[1].State==OpportunityStates.Locked) ||
                (day==41 && (state.Opps[1].State==OpportunityStates.Open ||
                    (state.Line==LunLines.Grey && state.Opps[1].State==OpportunityStates.Locked)))))
                return Battery;
            if (day == 29 && state.Phase == LunPhases.Post &&
                (state.Line == LunLines.White || state.Line == LunLines.Grey) &&
                state.Opps[0].State == OpportunityStates.Locked)
                return Night;
            if (day==56 && state.Phase==LunPhases.Post && (state.Peace=="idle" || state.Peace=="hold") &&
                state.Opps[5].State==OpportunityStates.Locked && (state.Line=="grey" || state.Line=="white")) return Emergency;
            if (state.Phase != LunPhases.Post || day < 26 || (day - 26) % 7 != 0 ||
                (state.Line != LunLines.White && state.Line != LunLines.Grey)) return null;
            if(day>=61 && state.Peace=="failed") return Patrol;
            return Friday;
        }

        internal static void Queued(LunState state, int day)
        {
            var id = Due(state,day);
            if (id == null) return;
            if(id==Emergency || id==Patrol)
            {
                state.LastVisitDay=day;
                return;
            }
            if(id==Battery)
            {
                state.LastVisitDay=day;
                state.Opps[1].State=OpportunityStates.Open;
                return;
            }
            if (id == Night)
            {
                state.Opps[0].State = OpportunityStates.Open;
                return;
            }
            if (id != Friday)
            {
                state.LastEarlyDay = day;
                return;
            }
            state.LastVisitDay = day;
            state.Visit = new VisitSnapshot
            {
                Day = day, Kind = "fri", RankAtArrival = day == 26 ? 0 : state.Rank,
                TierAtArrival = LunRules.GetAddictionTier(state), FavorAtArrival = state.Favor
            };
        }

        internal static bool Trade(LunState state, int day)
        {
            int bit = Bit(day);
            if (bit == 0 || state.LastEarlyDay != day || state.Phase != LunPhases.Pre ||
                (state.EarlyTradeMask & bit) != 0) return false;
            state.EarlyTradeMask |= bit;
            state.Favor = LunRules.ApplyFavorDelta(state.Favor, 10);
            return true;
        }

        // Third visit dismissal or closing boundary, or catch up when loading a later day.
        internal static bool Split(LunState state, int day, bool closing, int nativeAddiction)
        {
            if (state.Phase != LunPhases.Pre || day < ThirdDay || (day == ThirdDay && !closing)) return false;
            state.Addiction = System.Math.Min(12, System.Math.Max(0, nativeAddiction));
            state.Line = state.Addiction > 0 ? LunLines.Grey : LunLines.White;
            state.Phase = LunPhases.Post;
            state.ThanksPending = false;
            return true;
        }
    }
}
