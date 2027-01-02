using System;
using System.Linq;
using Newtonsoft.Json;
using PlotExpansion.Core;
using W=PlotExpansion.Core.PromotionWindow;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static LunState Contributions(params (int id,int day)[] list)
        {
            var s=Promotions(0);
            foreach(var p in list)
            {
                s.Opps[p.id-1].State="open";
                LunRules.CompleteOpportunity(s,p.id,p.day);
            }
            return s;
        }

        private static void TestUnifiedWindow()
        {
            TestInterruptions();
            foreach(bool reverse in new[]{false,true})
            foreach(int mask in Enumerable.Range(0,64))
            {
                var tied=Contributions(Enumerable.Range(1,6).Where(i=>(mask&(1<<(i-1)))!=0)
                    .OrderBy(i=>reverse?-i:i).Select(i=>(i,29)).ToArray());
                int expected=new[]{6,2,1,5,3,4}.Where(i=>(mask&(1<<(i-1)))!=0)
                    .Take(2).Sum(i=>1<<(i-1));
                Check("independent of callback order",expected,W.Open(tied,33).Batch);
            }
            foreach(int history in Enumerable.Range(0,16))
            foreach(bool grey in new[]{false,true})
            {
                var oldThree=Promotions(7,false,grey?"grey":"white");
                oldThree.ReportedMask=7;
                oldThree.OverreachHistory=history;
                W.Record(oldThree,5,63);
                W.Record(oldThree,4,62);
                var pair=W.Open(oldThree,68);
                string[] ids=pair.Lines().ToArray();
                Check("brief B",grey && (history&4)!=0,ids[3].EndsWith("G-PRIOR]"));
                Check("full historical",(history&8)!=0,ids[4].EndsWith("-PRIOR]"));
                Check("lead only A",(history&8)==0,pair.Lead(ids[4])!="");
            }
            var legacyHold=Contributions((3,54),(4,57));
            legacyHold.Peace="hold";
            legacyHold=ReloadWindow(legacyHold);
            W.Boundary(legacyHold,60,false);
            Check("no early release",0,legacyHold.Favor);
            Check("old hold eligible",12,W.Open(legacyHold,61).Batch);
            var returned=Promotions(7,false,"grey");
            returned.ReportedMask=7;
            returned.Line="white";
            returned.ThirdReachedGrey=true;
            returned.ThanksPending=true;
            returned.OverreachHistory=1;
            var thanks=W.Open(returned,61);
            thanks.Progress(returned,"[LEN-FRI-RECOVER-THANKS]");
            W.Open(returned,68).Confirm(returned);
            Check("D-128 recovery preserves history without a review",true,returned.ThirdReachedGrey && returned.RoutineReview==null);
            foreach (bool completed in new[] { false, true })
            {
                // A legacy review date may coincide with a real visit, or have already passed.
                var legacy = Promotions(13);
                legacy.ReportedMask = 13;
                legacy.Favor = 72;
                legacy.ThirdReachedGrey = true;
                legacy.RoutineReview = new RoutineReviewState
                {
                    ScheduledDay = 41,
                    Done = completed,
                    Applied = completed,
                    Result = completed ? "good" : "",
                };
                legacy.ReviewFlags = new ReviewFlags
                {
                    LunReviewGood = completed,
                    LunReviewedAtRank = completed ? 3 : 0,
                };
                legacy.Opps[1].State = OpportunityStates.Open;
                legacy = ReloadWindow(legacy);

                Check("D-128 no replacement for the battery errand", LunSchedule.Battery, LunSchedule.Due(legacy, 41));
                Check("D-128 no overdue visitor", true, LunSchedule.Due(legacy, 42) == null);
                Check("D-128 normal Friday remains due", LunSchedule.Friday, LunSchedule.Due(legacy, 47));
                var next = W.Open(legacy, 47);
                Check("D-128 no review feedback", true, !next.Lines().Any());
                next.Confirm(legacy);
                legacy = ReloadWindow(legacy);
                Check("D-128 legacy review stays inert after reload",
                    (72, 41, completed, completed, completed, completed ? 3 : 0, true),
                    (legacy.Favor, legacy.RoutineReview.ScheduledDay, legacy.RoutineReview.Done,
                        legacy.RoutineReview.Applied, legacy.ReviewFlags.LunReviewGood,
                        legacy.ReviewFlags.LunReviewedAtRank, legacy.ThirdReachedGrey));
            }
            Check("no invented prior",false,LunStateCodec.TryDeserialize("{\"priorPending\":true}",out _,out _));
            Check("strict cursor",false,LunStateCodec.TryDeserialize("{\"priorPending\":1}",out _,out _));
            foreach(var route in new[]{"white","grey"})
            for(int old=0;old<=5;old++)
            for(int n=1;n<=Math.Min(2,6-old);n++)
            {
                var model=Promotions((1<<old)-1,false,route);
                model.ReportedMask=(1<<old)-1;
                model.Favor=20;
                for(int i=old;i<old+n;i++)
                {
                    model.Opps[i].State="open";
                    LunRules.CompleteOpportunity(model,i+1,50);
                }
                var batch=W.Open(model,61);
                var lines=batch.Lines().ToArray();
                int delta=Math.Min(5,old+n)-old;
                string suffix=route=="grey"?"G":"W";
                Check("both grants",20+20*n,model.Favor);
                Check("rank only once",delta>0?1:0,lines.Count(x=>x.StartsWith("[LEN-FRI-RANK-")));
                if(delta>0) Check("rank route","[LEN-FRI-RANK-"+(delta==2?"DOUBLE-":"")+suffix+"]",lines[n]);
                if(old==0 && n==2) Check("combined","[LEN-FRI-PAIR12-"+suffix+"]",lines.Last());
                if(delta==2 && old>0) Check("brief",true,lines[n+1].Contains("BRIEF"));
                if(old==3 && n==2) Check("lead",route=="grey"?"另外，":"对了，",batch.Lead(lines.Last()));
                if(delta==0) Check("five",n,lines.Length);
                batch.Confirm(model);
                Check("D-128 no new review",true,model.RoutineReview==null && !model.ThirdReachedGrey);
            }
            var choice=Contributions((1,29),(3,26),(4,27));
            Check("primary before night","[LEN-FRI-TURNIN-MAIN][LEN-FRI-NIGHT-SHORT]",
                string.Concat(W.Open(choice,33).Lines().Take(2)));
            var seller=Contributions((5,64),(4,63));
            Check("primary before party","[LEN-FRI-MERCHANT-MAIN-ALT][LEN-FRI-PARTY-SHORT]",
                string.Concat(W.Open(seller,68).Lines().Take(2)));
            for(int code=0;code<4096;code++)
            {
                int paid=0,told=0,earned=0;
                for(int i=0;i<6;i++)
                {
                    int v=(code>>(2*i))&3;
                    if(v==1) earned|=1<<i;
                    if(v>=2) paid|=1<<i;
                    if(v==3) told|=1<<i;
                }
                var s=Promotions(paid);
                s.ReportedMask=told;
                for(int i=0;i<6;i++)
                    if((earned&(1<<i))!=0){ s.Opps[i].State="earned"; s.Opps[i].Day=29; }
                var raw=JsonConvert.SerializeObject(s);
                bool isolated=Count(paid & ~told)>2;
                bool valid=LunStateCodec.TryDeserialize(raw,out var loaded,out string error);
                Check("decode "+code,!isolated,valid);
                if(isolated) { Check("O24",true,error?.Contains("O-24")==true); continue; }
                if(!valid) throw new Exception(error);
                s=loaded;
                int target=earned|paid;
                for(int day=33;day<=54;day+=7)
                {
                    int batch=paid & ~told;
                    int before=s.Favor;
                    bool resume=batch!=0;
                    if(!resume)
                        foreach(int bit in new[]{32,2,1,16,4,8})
                            if((earned&bit)!=0 && Count(batch)<2) batch|=bit;
                    var r=W.Open(s,day);
                    Check("paid and batch "+code,(batch,Math.Min(100,before+(resume?0:20*Count(batch)))),(r.Batch,s.Favor));
                    Check("repeat or rollback",true,W.Open(s,day)==null && W.Open(s,day-7)==null);
                    Check("finish",true,r.Confirm(s));
                    Check("stale",false,r.Confirm(s));
                    told|=batch; paid|=batch; earned&=~batch;
                    if(told==target) break;
                }
                Check("all done",(target,target),(FridayReport.Done(s),s.ReportedMask));
            }
            var bad=Promotions(1);
            bad.Rank=5; bad.ReportedMask=1;
            Check("rank mismatch",false,LunStateCodec.TryDeserialize(JsonConvert.SerializeObject(bad),out _,out _));
            foreach(var fixture in new[]{bad,Promotions(7)})
            {
                var ctx=new ServiceContext { Store=new GuardFakeStore { SlotId=1, RunId="unknown" } };
                var service=ctx.CreateService();
                ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,
                    JsonConvert.SerializeObject(fixture));
                service.OnGameLoadedNormal();
                Check("raw quarantine",false,service.TrySave(service.CurrentToken,out _));
                Check("no overwrite",0,ctx.Backend.SetCalls);
            }
            var zero=Contributions((1,29)); zero.Opps[0].Day=0;
            Check("missing day",false,LunStateCodec.TrySerialize(zero,out _,out _));
            foreach(int id in new[]{4,5})
            {
                var s=Contributions((id,68));
                Check("morning",0,W.Open(s,68).Batch);
                s=ReloadWindow(s);
                Check("empty batch locked",true,W.Open(s,68)==null);
                Check("next week",1<<(id-1),W.Open(s,75).Batch);
            }
            var tie=Contributions((5,40),(1,29),(6,50),(2,40));
            Check("date then tie",3,W.Open(tie,54).Batch);
            foreach(bool skip in new[]{false,true})
            {
                var s=Contributions((3,54));
                W.Deliver(s,56); W.Boundary(s,57,true); W.Boundary(s,59,true);
                Check("missing D58","unknown",s.Peace);
                if(!skip) W.Open(s,61).Confirm(s);
                W.Record(s,5,62); W.Record(s,4,63);
                var r=W.Open(s,68);
                Check("missing evidence",skip?20:24,r.Batch);
                s=ReloadWindow(s);
                Check("interrupt",true,W.Open(s,68)==null);
                var retry=W.Open(s,75);
                Check("resume no payment",(r.Batch,r.Favor),(retry.Batch,retry.Favor));
                Check("old callback",false,r.Confirm(s));
                retry.Confirm(s);
                Check("remaining",skip?8:0,W.Open(s,82).Batch);
            }
        }
    }
}
