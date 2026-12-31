namespace PlotExpansion.Core
{
    // earned stores the original day. Only done grants rank, favor and reporting rights.
    internal static class PromotionWindow
    {
        internal static readonly string[] Stages = { "idle","hold","request","violation","unknown",
            "skipped","success","failed","patrolled","released" };

        internal static bool Valid(LunState s)
        {
            if(s.LastOpening!=0 && (s.LastOpening<26 || (s.LastOpening-26)%7!=0)) return false;
            if(s.PatrolDay!=0 && (s.PatrolDay<61 || (s.PatrolDay-61)%7!=0)) return false;
            if((s.Peace=="patrolled" || s.Peace=="released") != (s.PatrolDay!=0)) return false;
            if(s.Peace=="released" && s.LastOpening<=s.PatrolDay) return false;
            if((s.Peace=="idle" || s.Peace=="hold" || s.Peace=="skipped") && s.PeaceDays!=0) return false;
            var sixth=s.Opps[5].State;
            if(s.Peace=="success" && ((sixth!="done" && sixth!="earned") || s.PeaceDays!=7)) return false;
            if((s.Peace=="failed" || s.PatrolDay!=0) && sixth!="missed") return false;
            if((s.Peace=="request" || s.Peace=="violation" || s.Peace=="unknown") && sixth!="open") return false;
            foreach(var opp in s.Opps)
                if((opp.State=="earned" || opp.State=="done") && opp.Day<=0) return false;
            return s.Rank==LunRules.CalculateRank(s);
        }

        internal static bool Record(LunState s,int id,int day)
        {
            if(day<=0 || (id!=4 && id!=5)) return false;
            var opp=s.Opps[id-1];
            if(opp.State==OpportunityStates.Locked) opp.State=OpportunityStates.Open;
            return LunRules.CompleteOpportunity(s,id,day);
        }

        // First group by completion day. Enumeration breaks ties, not narration order.
        private static readonly int[] TieOrder={6,2,1,5,3,4};
        internal static int Next(LunState s,int day)
        {
            int best=0;
            foreach(int id in TieOrder)
            {
                var o=s.Opps[id-1];
                if(o.State!="earned" || o.Day<=0 || o.Day>=day) continue;
                if(id==3 || id==4) return best==0?id:best;
                if(best==0 || o.Day<s.Opps[best-1].Day) best=id;
            }
            return best;
        }

        // Called on the actual opening, never at queue time or in a preview.
        internal static FridayReport Open(LunState s,int day)
        {
            if(day<26 || (day-26)%7!=0 || day<=s.LastOpening || s.Peace=="failed" || day<=s.PatrolDay) return null;
            s.LastOpening=day;
            if(s.Peace=="patrolled") s.Peace="released";
            // An interrupted paid batch is resumed intact. Never fold it into a new award.
            if(day>=33 && FridayReport.Done(s)==s.ReportedMask)
                for(int slot=0;slot<2;slot++)
                {
                    int id=Next(s,day);
                    if(id==0) break;
                    LunRules.Pay(s,s.Opps[id-1]);
                }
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
