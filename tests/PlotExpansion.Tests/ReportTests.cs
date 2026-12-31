using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static LunState Promotions(int bits, bool reverse=false, string line="white")
        {
            var s = new LunState { Line=line, Phase="post" };
            foreach (int i in Enumerable.Range(1,6).OrderBy(i=>reverse ? -i:i))
            {
                if ((bits & (1<<(i-1)))==0) continue;
                s.Opps[i-1].State="open";
                if (!LunRules.CompleteOpportunity(s,i,29) || LunRules.CompleteOpportunity(s,i,30))
                    throw new Exception("invalid duplicate handling");
            }
            // These fixtures enumerate already paid histories, including pre-D100 saves.
            foreach(var o in s.Opps) LunRules.Pay(s,o);
            return s;
        }
        private static LunState ReportFixture()
        {
            var s=Promotions(7); s.ReportedMask=1;
            var r=new FridayReport(s,33);
            r.Freeze(s);
            s.Opps[3].State="open";
            LunRules.CompleteOpportunity(s,4,33);
            r.Confirm(s);
            return s;
        }
        private static void CheckHistoryBatch(int mask,int history)
        {
            var s=Promotions(history);
            s.ReportedMask=history;
            int previous=s.Rank;
            int pending=mask & ~history;
            var ids=new[]{6,3,2,1,4,5}.Where(i=>(pending & (1<<(i-1)))!=0).ToArray();
            foreach(int id in ids)
            {
                s.Opps[id-1].State="open";
                Check("later completion",true,LunRules.CompleteOpportunity(s,id,40+id));
            }
            int f=61;
            do
            {
                var r=PromotionWindow.Open(s,f);
                Check("previous",previous,r.Previous);
                Check("subset",0,r.Batch & ~pending);
                Check("capacity",Math.Min(2,Count(pending)),Count(r.Batch));
                if(pending!=0 && r.Batch==0) throw new Exception("no progress");
                pending &= ~r.Batch;
                Check("rank",Math.Min(5,Count(mask & ~pending)),s.Rank);
                Check("once",true,PromotionWindow.Open(s,f)==null);
                Check("confirm",true,r.Confirm(s));
                Check("repeat",false,r.Confirm(s));
                previous=s.Rank;
                f+=7;
            } while(pending!=0);
            Check("reported",mask,s.ReportedMask);
        }

        static int Count(int mask)=>Enumerable.Range(0,6).Count(i=>(mask&(1<<i))!=0);

        private static void TestReports()
        {
            TestRetirementIsolation();
            TestDeferral();
            TestUnifiedWindow();
            for(int mask=0;mask<64;mask++)
            {
                for(int history=mask;;history=(history-1)&mask)
                {
                    CheckHistoryBatch(mask,history);
                    if(history==0) break;
                }
            }
            var mixed=ReportFixture();
            Check("after opening",(3,3,0),(mixed.Rank,mixed.Visit.RankAtArrival,new FridayReport(mixed,47).Batch));
            Check("next actual opening",8,PromotionWindow.Open(mixed,47).Batch);
            var oldJson=JObject.Parse(SerializeOrNull(Promotions(1)));
            oldJson.Remove("reportedMask");
            Check("unknown history",false,LunStateCodec.TryDeserialize(oldJson.ToString(),out _,out _));
            oldJson["pendingReport"]=new JObject { ["oppId"]=1, ["weekday"]=3 };
            Check("single",true,LunStateCodec.TryDeserialize(oldJson.ToString(),out var migrated,out _));
            Check("known pending",1,new FridayReport(migrated,33).Batch);
            foreach (string mask in new[]{"-1","64","true","1.1","\"0\"","1"})
                Check("invalid reported",false,LunStateCodec.TryDeserialize("{\"reportedMask\":"+mask+"}",out _,out _));
            foreach (string line in new[]{"white","grey"})
            {
                var s=Promotions(0,false,line);
                s.ThanksPending=true;
                LunSchedule.Queued(s,29);
                Check("night open",("open",true,null as string),(s.Opps[0].State,s.ThanksPending,LunSchedule.Due(s,29)));
                var p=new LunPurchase(29,line,0,3);
                Check("coffee",Offer.Buy,p.Decide("caffeine_pill",true,true,true,true));
                Check("wrong",Offer.Refuse,p.Decide("bandage_item",true,true,true,true));
                Check("pill",line=="white"?Offer.Inspect:Offer.Refuse,p.Decide("fanta_pill",true,true,true,true));
                Check("miss",true,LunSchedule.MissNight(s,29,true));
                Check("late",false,LunRules.CompleteOpportunity(s,1,29));
                Check("no retro",false,LunSchedule.MissNight(s,30,false));
            }
            var one=Promotions(1);
            one.Favor=29;
            Check("low favor",false,new FridayReport(one,33).Warn);
            one.Favor=30;
            var warn=new FridayReport(one,33);
            Check("white one",(true,false),(warn.Warn,warn.Help));
            one.Line="grey"; one.Addiction=1;
            Check("grey tier one",false,new FridayReport(one,33).Help);
            one.Addiction=5;
            Check("grey tier two",true,new FridayReport(one,33).Help);
            Check("grey zero tier three has no service",false,
                new FridayReport(new LunState { Line="grey", Addiction=12 },33).Help);
            Check("D26",0,new FridayReport(one,26).Batch);
            var ctx=new ServiceContext { Store=new GuardFakeStore { SlotId=1, RunId="prior" } };
            var svc=ctx.CreateService();
            ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,
                "{\"pendingReport\":{\"oppId\":2,\"weekday\":5}}");
            svc.OnGameLoadedNormal();
            Check("orphan pending write locked",false,svc.TrySave(svc.CurrentToken,out _));
            Check("orphan kept",0,ctx.Backend.SetCalls);
            ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,SerializeOrNull(ReportFixture()));
            svc.OnGameLoadedNormal();
            var stale=svc.CurrentToken;
            foreach(int slot in new[]{1,2})
            {
                ctx.Store=new GuardFakeStore { SlotId=slot,RunId="new"+slot };
                ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,"{}");
                svc.OnGameLoadedNormal();
                Check("stale report",false,svc.TryMutate(stale,x=>x.ReportedMask=7,out _));
                Check("no report leak",true,svc.TryCopyState(svc.CurrentToken,out var fresh,out _) &&
                    fresh.ReportedMask==0 && fresh.RoutineReview==null && FridayReport.Done(fresh)==0);
                stale=svc.CurrentToken;
            }
            var delayed=Promotions(1); delayed.ReportedMask=1;
            LunSchedule.Queued(delayed,33);
            LunSchedule.Queued(delayed,40);
            delayed.Opps[1].State="open";
            LunRules.CompleteOpportunity(delayed,2,41);
            var before=PromotionWindow.Open(delayed,47);
            before.Freeze(delayed);
            Check("skipped weeks",2,before.Batch);
            delayed.Opps[2].State="open";
            LunRules.CompleteOpportunity(delayed,3,47);
            before.Confirm(delayed);
            Check("handoff deferred",4,PromotionWindow.Open(delayed,54).Batch);
            Check("not yet announced",true,delayed.RoutineReview==null);
            delayed.RoutineReview=new RoutineReviewState { Done=true, ScheduledDay=34 };
            var later=new FridayReport(delayed,54);
            later.Freeze(delayed);
            later.Confirm(delayed);
            Check("already reviewed",34,delayed.RoutineReview.ScheduledDay);
        }

        // S-05 isolated ordered scan, plus D-99 production eligibility.
        private static void TestRetirementIsolation()
        {
            string Scan(int elapsed,bool hold,bool seen=false,bool active=false,
                bool landlordSeen=false,bool unlocked=true,bool endless=false,bool naive=false)
            {
                if (!unlocked || endless) return null;
                foreach (var (days,name) in new[]{(naive?61:31,"party"),(36,"landlord"),(42,"pet")})
                {
                    if (elapsed<days) return null;
                    if (name=="party" && (hold || seen || active)) continue;
                    if (name=="landlord" && landlordSeen) continue;
                    return name;
                }
                return null;
            }
            Check("S05 locked",null,Scan(50,false,unlocked:false));
            Check("S05 endless",null,Scan(50,false,endless:true));
            Check("S05 early",null,Scan(30,false));
            Check("S05 threshold","party",Scan(31,false));
            Check("S05 active",null,Scan(31,false,active:true));
            Check("S05 no replay",null,Scan(32,false,seen:true));
            Check("S05 naive blocks",null,Scan(42,false,naive:true));
            Check("S05 keep landlord","landlord",Scan(36,true));
            Check("S05 keep pet","pet",Scan(42,true,landlordSeen:true));
            Check("S05 release","party",Scan(43,false,landlordSeen:true));
            Check("D61 old market","landlord",Scan(40,!LunSchedule.RetirementDue(61,21)));
            Check("D62 old market","party",Scan(31,!LunSchedule.RetirementDue(62,31)));
            Check("D62 recent market",false,LunSchedule.RetirementDue(62,32));
            Check("D63 recent market",true,LunSchedule.RetirementDue(63,32));
            Check("market not unlocked",false,LunSchedule.RetirementDue(75,-1));
        }
    }
}
