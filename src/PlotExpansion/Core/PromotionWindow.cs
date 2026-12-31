namespace PlotExpansion.Core
{
    // earned stores the original day. Only done grants rank, favor and reporting rights.
    internal static class PromotionWindow
    {
        internal static readonly string[] Stages = { "idle","hold","request","violation","unknown",
            "skipped","success","failed","patrolled","released" };

        internal static bool Holding(LunState s) => s.Peace=="hold" || s.Peace=="request" ||
            s.Peace=="violation" || s.Peace=="unknown" || s.Peace=="failed" || s.Peace=="patrolled";

        internal static bool Valid(LunState s)
        {
            if(s.LastOpening!=0 && (s.LastOpening<26 || (s.LastOpening-26)%7!=0)) return false;
            if(s.PatrolDay!=0 && (s.PatrolDay<61 || (s.PatrolDay-61)%7!=0)) return false;
            if((s.Peace=="patrolled" || s.Peace=="released") != (s.PatrolDay!=0)) return false;
            if(s.Peace=="released" && s.LastOpening<=s.PatrolDay) return false;
            if((s.Peace=="idle" || s.Peace=="hold" || s.Peace=="skipped") && s.PeaceDays!=0) return false;
            var sixth=s.Opps[5].State;
            if(s.Peace=="success" && (sixth!="done" || s.PeaceDays!=7)) return false;
            if((s.Peace=="failed" || s.PatrolDay!=0) && sixth!="missed") return false;
            if((s.Peace=="request" || s.Peace=="violation" || s.Peace=="unknown") && sixth!="open") return false;
            for(int i=0;i<6;i++)
                if(s.Opps[i].State==OpportunityStates.Earned &&
                   (i==5 || (i!=3 && !Holding(s)) || s.Opps[i].Day<=0 || s.Rank!=LunRules.CalculateRank(s))) return false;
            return true;
        }

        internal static bool Record(LunState s,int id,int day)
        {
            if(day<=0 || (id!=4 && id!=5)) return false;
            var opp=s.Opps[id-1];
            if(opp.State==OpportunityStates.Locked) opp.State=OpportunityStates.Open;
            return LunRules.CompleteOpportunity(s,id,day);
        }

        private static void Release(LunState s,bool includeReport)
        {
            for(int i=0;i<6;i++)
                if(i!=3 || includeReport) LunRules.Pay(s,s.Opps[i]);
        }

        // Called on the actual opening, never at queue time or in a preview.
        internal static FridayReport Open(LunState s,int day)
        {
            if(day<26 || (day-26)%7!=0 || day<=s.LastOpening || s.Peace=="failed" || day<=s.PatrolDay) return null;
            s.LastOpening=day;
            if(s.Peace=="patrolled") s.Peace="released";
            if(day>=33 && !Holding(s)) Release(s,true);
            var r=new FridayReport(s,day);
            r.Freeze(s);
            return r;
        }

        internal static bool Deliver(LunState s,int day)
        {
            if(day!=56 || (s.Peace!="hold" && s.Peace!="idle") || s.Opps[5].State!="locked") return false;
            s.Peace="request";
            s.Opps[5].State="open";
            return true;
        }

        internal static bool Sold(LunState s,int day,bool weapon,bool ammo,bool part)
        {
            if(day<57 || day>59 || s.Peace!="request" || part || !(weapon || ammo)) return false;
            s.Peace="violation";
            return true;
        }

        internal static bool Boundary(LunState s,int day,bool closing)
        {
            if((day>56 || (day==56 && closing)) && (s.Peace=="hold" || s.Peace=="idle"))
            {
                s.Peace="skipped";
                Release(s,false);
                return true;
            }
            if(s.Peace!="request" && s.Peace!="violation") return false;
            int prior=s.PeaceDays;
            if(closing && day>=57 && day<=59) s.PeaceDays|=1<<(day-57);
            if(day<59 || (day==59 && !closing)) return prior!=s.PeaceDays;
            if(s.Peace=="violation")
            {
                s.Peace="failed";
                s.Opps[5].State=OpportunityStates.Missed;
                s.Opps[5].Day=59;
            }
            else if(s.PeaceDays==7)
            {
                s.Peace="success";
                Release(s,false);
                LunRules.CompleteOpportunity(s,6,59);
            }
            else s.Peace="unknown";
            return true;
        }

        internal static bool Patrol(LunState s,int day)
        {
            if(day<61 || (day-61)%7!=0 || s.Peace!="failed") return false;
            s.Peace="patrolled";
            s.PatrolDay=day;
            return true;
        }
    }
}
