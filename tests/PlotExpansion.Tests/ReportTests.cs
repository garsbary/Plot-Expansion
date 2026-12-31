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
            LunRules.Pay(s,s.Opps[3]);
            return s;
        }
        private static LunState ReportFixture()
        {
            var s=Promotions(7);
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
            LunRules.Pay(s,s.Opps[3]);
            string label=mask+"/"+history;
            var r=new FridayReport(s,61);
            r.Freeze(s);
            var lines=r.Lines().ToArray();
            Check("snapshot "+label,(pending,previous,history),(r.Batch,r.Previous,s.ReportedMask));
            string[] names={"","值夜班","换电池","累计上缴","举报商人","退休派对","社区维稳"};
            var expected=ids.Take(ids.Length>=4?1:3).Select((id,index)=>
                (index==0?"[主要贡献 ":"[次要贡献 ")+names[id]+"]");
            Check("details "+label,string.Join("|",expected),string.Join("|",lines.Where(x=>x.Contains("贡献"))));
            Check("summary "+label,ids.Length>=4?2:0,lines.Count(x=>x.EndsWith("。")));
            Check("rank "+label,s.Rank>previous?1:0,lines.Count(x=>x.Contains("级")));
            Check("abilities "+label,s.Rank-previous,lines.Count(x=>x.StartsWith("[介绍")));
            Check("memory "+label,s.Rank==5 && previous<5,lines.Any(x=>x.Contains("D12")));
            Check("commendation "+label,s.Rank-previous>1,lines.Any(x=>x.Contains("集中表彰")));
            if(s.Rank==5 && previous<4)
                Check("sequence "+label,true,string.Concat(lines).Contains("[集中表彰前两句][晋升 5级 D12遇袭回忆]"));
            var retry=new FridayReport(s,61);
            retry.Freeze(s);
            Check("interrupt "+label,string.Concat(lines),string.Concat(retry.Lines()));
            Check("consume "+label,true,retry.Confirm(s));
            Check("replay "+label,false,retry.Confirm(s));
            Check("next "+label,(mask,0),(s.ReportedMask,new FridayReport(s,68).Batch));
        }

        private static void TestReports()
        {
            TestRetirementIsolation();
            TestDeferral();
            for(int mask=0;mask<64;mask++)
            {
                int count=Enumerable.Range(0,6).Count(i=>(mask & (1<<i))!=0);
                var s=Promotions(mask);
                var r=new FridayReport(s,47);
                var lines=r.Lines().ToArray();
                Check("priority "+mask,string.Join("|",lines),string.Join("|",new FridayReport(Promotions(mask,true),47).Lines()));
                Check("before "+mask,(Math.Min(count,5),Math.Min(count*20,100),mask),(s.Rank,s.Favor,r.Batch));
                Check("size "+mask,Math.Min(3,count)+(count>0?1:0)+(count>=5?1:0)+s.Rank,lines.Length);
                for(int history=mask;;history=(history-1)&mask)
                {
                    CheckHistoryBatch(mask,history);
                    if(history==0) break;
                }
                r.Freeze(s);
                Check("confirm",true,r.Confirm(s));
                Check("duplicate",false,r.Confirm(s));
                Check("consumed",(mask,0,count>=3?48:0),(s.ReportedMask,new FridayReport(s,54).Batch,s.RoutineReview?.ScheduledDay??0));
                Check("persist",true,LunStateCodec.TryDeserialize(SerializeOrNull(s),out var copy,out _));
                Check("reload",mask,copy.ReportedMask);
            }
            Check("all","[主要贡献 社区维稳]还有些事，我就不一件件说了。总之，这段时间你可帮了我不少忙。",
                string.Concat(new FridayReport(Promotions(63),33).Lines().Take(3)));
            Check("grey single","[灰线晋升 1级]",new FridayReport(Promotions(1,false,"grey"),33).Lines().ElementAt(1));
            Check("white single","[白线晋升 1级]",new FridayReport(Promotions(1),33).Lines().ElementAt(1));
            Check("145","[主要贡献 值夜班][次要贡献 举报商人][次要贡献 退休派对]",
                string.Concat(new FridayReport(Promotions(25),33).Lines().Take(3)));
            foreach (int old in Enumerable.Range(0,6))
            foreach (int n in Enumerable.Range(Math.Max(old,3),7-Math.Max(old,3)))
            {
                var s=Promotions((1<<n)-1);
                s.ReportedMask=(1<<old)-1;
                var r=new FridayReport(s,40);
                r.Freeze(s);
                Check("abilities",Math.Min(5,n)-old,r.Lines().Count(x=>x.StartsWith("[介绍")));
                Check("single announcement",old<Math.Min(5,n)?1:0,r.Lines().Count(x=>x.Contains("级")));
                r.Confirm(s);
                Check("D91",old<3?41:0,s.RoutineReview?.ScheduledDay??0);
            }
            var grey=Promotions(7,false,"grey");
            grey.Line="white";
            var back=new FridayReport(grey,47);
            back.Freeze(grey);
            back.Confirm(grey);
            Check("O17",true,grey.RoutineReview==null);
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
            Check("grey one",true,new FridayReport(one,33).Help);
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
            var delayed=Promotions(1);
            LunSchedule.Queued(delayed,33);
            LunSchedule.Queued(delayed,40);
            delayed.Opps[1].State="open";
            LunRules.CompleteOpportunity(delayed,2,41);
            var before=new FridayReport(delayed,47);
            before.Freeze(delayed);
            Check("skipped weeks",3,before.Batch);
            delayed.Opps[2].State="open";
            LunRules.CompleteOpportunity(delayed,3,47);
            before.Confirm(delayed);
            Check("handoff deferred",4,new FridayReport(delayed,54).Batch);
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
