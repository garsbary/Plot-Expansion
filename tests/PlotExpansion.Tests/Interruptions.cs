using System;
using System.Linq;
using Newtonsoft.Json;
using PlotExpansion.Core;
using W=PlotExpansion.Core.PromotionWindow;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestInterruptions()
        {
            foreach(int n in new[]{1,2})
            foreach(string point in new[]{"paid","event","rank","warning","purchase","twice"})
            {
                var s=Promotions(3);
                s.ReportedMask=3;
                W.Record(s,5,63);
                if(n==2) W.Record(s,4,64);
                var before=ReloadWindow(s);
                var r=W.Open(s,68);
                var lines=r.Lines().ToArray();
                int batch=n==1?16:24;
                Check("rollback baseline",(2,40,3),(before.Rank,before.Favor,before.ReportedMask));
                Check("rollback pays once",batch,W.Open(before,68).Batch);
                Check("payment",(2+n,40+20*n,batch,3),(s.Rank,s.Favor,r.Batch,s.ReportedMask));
                s.Opps[2].State="open";
                LunRules.CompleteOpportunity(s,3,68);
                bool told=point=="warning" || point=="purchase";
                bool ranked=told || point=="rank";
                if(ranked) r.Progress(s,lines[n]);
                if(told) r.Progress(s,lines.Last());
                Check("observed "+point,(ranked?69:0,told?3|batch:3),
                    (s.RoutineReview?.ScheduledDay??0,s.ReportedMask));
                LunRules.FinishFriday(s);
                r.Progress(s,lines.Last());
                s=ReloadWindow(s);
                Check("same or rollback",true,W.Open(s,68)==null && W.Open(s,61)==null);
                int f=75;
                if(!told)
                {
                    var retry=W.Open(s,f);
                    Check("unchanged", (batch,40+20*n,63),(retry.Batch,s.Favor,s.Opps[4].Day));
                    r.Progress(s,lines.Last());
                    Check("stale callback",3,s.ReportedMask);
                    if(point=="twice") { s=ReloadWindow(s); f+=7; retry=W.Open(s,f); }
                    retry.Progress(s,retry.Lines().Last());
                    Check("review once",ranked?69:f+1,s.RoutineReview.ScheduledDay);
                    f+=7;
                }
                var next=W.Open(s,f);
                Check("clear date",told?75:point=="twice"?89:82,f);
                Check("new only",(4,60+20*n,68),(next.Batch,s.Favor,s.Opps[2].Day));
                next.Progress(s,next.Lines().Last());
                Check("everything consumed",FridayReport.Done(s),s.ReportedMask);
            }
            var interrupted=Promotions(1);
            interrupted.ThanksPending=true; interrupted.OverreachHistory=1;
            interrupted.LowPotencyFeedbackPending=true;
            var friday=W.Open(interrupted,54);
            friday.Progress(interrupted,"[LEN-FRI-RECOVER-THANKS]");
            Check("prior and weak pending",(false,true,true,0),(interrupted.ThanksPending,interrupted.PriorPending,interrupted.LowPotencyFeedbackPending,interrupted.ReportedMask));
            friday.Progress(interrupted,"[LEN-FRI-RECOVER-PRIOR]");
            friday.Progress(interrupted,"[LEN-LOW-POTENCY]");
            W.Deliver(interrupted,56); W.Sold(interrupted,57,true,false,false);
            W.Record(interrupted,4,58);
            W.Boundary(interrupted,59,true);
            Check("patrol intervenes",true,W.Open(interrupted,61)==null && W.Patrol(interrupted,61));
            var resume=W.Open(interrupted,68);
            Check("independent",(false,false,false,1),(resume.Thanks,resume.Prior,resume.Weak,resume.Batch));
            resume.Progress(interrupted,resume.Lines().Last());
            Check("after patrol",8,W.Open(interrupted,75).Batch);

            // O-24: isolated read-only projection. No legacy state enters the production codec.
            for(int count=3;count<=6;count++)
            {
                var old=Promotions((1<<count)-1);
                string raw=JsonConvert.SerializeObject(old);
                var ctx=new ServiceContext { Store=new GuardFakeStore { SlotId=1, RunId="legacy" } };
                var service=ctx.CreateService();
                ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,raw);
                service.OnGameLoadedNormal();
                var token=service.CurrentToken;
                Check("overfull locked",false,service.TrySave(token,out _));
                Check("raw retained",raw,service.RawText);
                int remaining=FridayReport.Done(old), rounds=0;
                while(remaining!=0)
                {
                    int pair=new[]{32,4,2,1,8,16}.Where(x=>(remaining&x)!=0).Take(2).Sum();
                    remaining &= ~pair; rounds++;
                }
                Check("read-only rounds",((count+1)/2,raw),(rounds,JsonConvert.SerializeObject(old)));
                foreach(int slot in new[]{2,1})
                {
                    ctx.Store=new GuardFakeStore { SlotId=slot,RunId="fresh"+slot };
                    ctx.Backend.Seed(LunStateService.ModDataNamespace,LunStateService.StateKey,"{}");
                    service.OnGameLoadedNormal();
                    Check("safe new run",true,service.TryCopyState(service.CurrentToken,out var fresh,out _) &&
                        fresh.Rank==0 && fresh.Favor==0 && fresh.ReportedMask==0);
                    Check("no old write",false,service.TrySave(token,out _));
                }
            }
        }
    }
}
