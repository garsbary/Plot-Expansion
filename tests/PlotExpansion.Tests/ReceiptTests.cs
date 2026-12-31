using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestReceipts()
        {
            foreach(bool charged in new[]{true,false})
            foreach(bool spoken in new[]{true,false})
            {
                var track=new TobaccoPlacement<object>();
                var a=new object();
                var b=new object();
                var delta=(charged?0:-4,-4,!spoken);
                Check("placement",delta,track.Observe(a,true,true,charged,spoken));
                Check("refresh/rearrange",(0,0,false),track.Observe(a,true,true,false,false));
                Check("distinct physical copy",delta,track.Observe(b,true,true,charged,spoken));
                Check("withdraw",(0,0,false),track.Observe(a,false,true,false,false));
                Check("replace",delta,track.Observe(a,true,true,charged,spoken));
                Check("chemical or genuine",(0,0,false),track.Observe(new object(),true,false,false,false));
            }

            LunState Fresh()=>new LunState {
                Line="grey",Phase="post",Addiction=9,Favor=30,
                Visit=new VisitSnapshot{Day=26,Kind="fri",TierAtArrival=3,Phase="buy"}
            };
            foreach(bool toxic in new[]{true,false})
            for(int effect=0;effect<=4;effect++)
            {
                var s=Fresh();
                LunRules.Received(s,"fanta_pill",true,effect,toxic);
                Check("death takes precedence",(toxic,!toxic && effect==1,!toxic && effect>=2),
                    (s.DeathPending,s.LowPotencyFeedbackPending,s.Visit.PurchaseAddiction));
                Check("no handoff or favor",(false,30,0),(s.Visit.ContrabandAddiction,s.Favor,s.ContrabandTotal));
                LunRules.Received(s,"pure_white_injector",false,0,false);
                LunRules.FinishFriday(s);
                LunRules.FinishFriday(s);
                Check("shared source once",toxic?9:10,s.Addiction);
            }
            var early=Fresh();
            early.Visit.Day=29;
            LunRules.Received(early,"fanta_pill",true,2,true);
            Check("O19",(false,0),(early.DeathPending,early.PendingAddictionDelta));
            var lower=Fresh();
            lower.Visit.TierAtArrival=2;
            LunRules.Received(lower,"fanta_pill",true,2,true);
            Check("no lower seizure",(false,0),(lower.DeathPending,lower.PendingAddictionDelta));
            var dual=Fresh();
            dual.Addiction=10;
            LunRules.Received(dual,"pure_white_injector",false,0,false);
            LunRules.Received(dual,"pink_injector",false,0,false);
            Check("valid handoff source",true,LunRules.TryAccrueAddiction(dual,AddictionSource.Contraband));
            LunRules.FinishFriday(dual);
            Check("D26 no overreach",(12,2),(dual.Addiction,dual.WeeklyAddictionGained));
            foreach(bool handoff in new[]{false,true})
            {
                var sample=Fresh();
                sample.Visit=null;
                sample.Addiction=3;
                var arrival=PromotionWindow.Open(sample,26);
                Check("E arrival",(1,0,30,false),(arrival.Tier,arrival.Rank,arrival.Favor,arrival.Help));
                LunRules.Received(sample,"pure_white_injector",false,0,false);
                LunRules.Received(sample,"pure_white_injector",false,0,false);
                if(handoff && LunRules.KeepsHandoff(sample.Line,arrival.Tier,"dream_dust"))
                    LunRules.TryAccrueAddiction(sample,AddictionSource.Contraband);
                LunRules.FinishFriday(sample);
                var night=ReloadWindow(sample);
                Check("E after load",handoff?(5,2):(4,1),(night.Addiction,night.WeeklyAddictionGained));
            }
            var weak=Fresh();
            LunRules.Received(weak,"dream_dust",false,1,false);
            LunRules.FinishFriday(weak);
            var report=PromotionWindow.Open(weak,33);
            Check("weak survived",true,report.Weak);
            Check("no early consumption",true,weak.LowPotencyFeedbackPending);
            report.Progress(weak,"[LEN-LOW-POTENCY]");
            Check("independent consumption",false,weak.LowPotencyFeedbackPending);
            Check("no repeat",false,PromotionWindow.Open(weak,40).Weak);
        }
    }
}
