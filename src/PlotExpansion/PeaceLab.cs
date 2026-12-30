#if P0_BATCH || LUN_LAB
namespace PlotExpansion
{
    // Probe only. O-23: insufficient evidence is never a success.
    internal sealed class PeaceLab
    {
        internal bool Requested, Violation, Closed, FailurePending;
        internal int ObservedDays;
        internal bool Sale(int day,bool sold,bool weapon,bool ammo,bool part)
        {
            if(!Requested || Closed || Violation || !sold || day<57 || day>59 || part || !(weapon || ammo)) return false;
            Violation=true;
            return true;
        }
        internal bool End(int day)
        {
            if(!Requested || Closed || day<57 || day>59) return false;
            ObservedDays|=1<<(day-57);
            if(day!=59 || ObservedDays!=7) return false;
            Closed=true;
            FailurePending=Violation;
            return true;
        }
        internal bool Acknowledge(int day,bool played)
        {
            if(day<61 || (day-61)%7!=0 || !played || !FailurePending) return false;
            FailurePending=false;
            return true;
        }
    }
}
#endif
