using PlotExpansion.Core;
using System.Collections.Generic;
using Tx=PlotExpansion.Core.Delivery<object>;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        // O-27 sandbox only. B models death as vetoing the entire tentative order.
        private static void TestChemicalAlternatives()
        {
            foreach(bool chemical in new[]{false,true})
            foreach(int e in new[]{749,750,999,1000})
            foreach(int toxicity in new[]{749,750})
            foreach(bool mixed in new[]{false,true})
            foreach(bool capped in new[]{false,true})
            foreach(string outcome in new[]{"accept","cancel","rollback"})
            {
                var s=Promotions(1,false,"grey");
                s.ReportedMask=1; s.Addiction=9; s.Favor=60;
                s.AddictionWeek=5; s.WeeklyAddictionGained=capped?2:0;
                s.OverreachOffered=true;
                s.Visit=new VisitSnapshot{Kind="fri",Day=33,RankAtArrival=1,TierAtArrival=3};
                var effects=LunRules.ChemicalEffects(e,toxicity);
                var low=new object(); var fake=new object(); var normal=new object();
                var free=new object(); var coffee=new object();
                var items=mixed?new[]{low,fake,normal,free,coffee}:new[]{low,coffee};
                var table=new HashSet<object>(items);
                var tx=new Tx();
                if(outcome=="cancel") tx.Cancel();
                bool fatal=chemical && toxicity>=750 && outcome=="accept";
                bool ok=outcome=="accept" && !fatal;
                var result=tx.Confirm(items,mixed?100:50,x=>x==low?(mixed?40:50):x==free?0:30,
                    table.Remove,table.Contains,table.Add,total=>{
                        var draft=ReloadWindow(s);
                        if(!ServiceOrder.Stage(draft,33,mixed?3:2,true,total,7)) return false;
                        if(chemical)
                        {
                            if(effects.Toxic) return false;
                            draft.LowPotencyFeedbackPending=effects.Weak;
                            // B uses actual efficacy, with one effective companion in a mixed batch.
                            if(!mixed && !effects.Effective)
                            {
                                draft.Visit.OverturnAddiction=false;
                                draft.PendingAddictionDelta=0;
                            }
                        }
                        if(outcome=="rollback") return false;
                        LunRules.FinishFriday(draft);
                        s=draft;
                        return true;
                    },x=>x!=coffee);
                Check("O27 result",ok?Tx.Result.Accepted:outcome=="cancel"?Tx.Result.Busy:Tx.Result.Failed,result);
                Check("O27 originals",true,ok?table.SetEquals(new[]{coffee}):table.SetEquals(items));
                Check("O27 account",(ok?(mixed?40:50):60,ok?(mixed?3d:2d):0d,true,ok?(mixed?2:1):0),
                    (s.Favor,s.Exposure,s.OverreachOffered,s.OverreachHistory));
                Check("O27 effects",(ok && chemical && e>=750 && e<1000,ok && !capped && (!chemical || mixed || e>=1000)?10:9),
                    (s.LowPotencyFeedbackPending,s.Addiction));
                Check("O27 pending",ok,s.InspectionReplaceArmed || s.StashDeliveries.Count==1);
            }
        }
    }
}
