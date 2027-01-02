using PlotExpansion.Core;
using System.Collections.Generic;
using Tx=PlotExpansion.Core.Delivery<object>;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestConfirmedChemicalPayments()
        {
            foreach (int euphoria in new[] { 749, 750, 999, 1000 })
            foreach (int lastToxicity in new[] { 749, 750 })
            foreach (bool pendingFeedback in new[] { false, true })
            foreach (bool capped in new[] { false, true })
            foreach (string scenario in new[] { "accept", "short", "cancel", "commit failure", "changed quote" })
            {
                var state=Promotions(1, false, "grey");
                state.ReportedMask=1;
                state.Addiction=9;
                state.Favor=60;
                state.Exposure=4;
                state.OverreachOffered=true;
                state.OverreachHistory=4;
                state.ServiceHistory=2;
                state.LowPotencyFeedbackPending=pendingFeedback;
                state.AddictionWeek=5;
                state.WeeklyAddictionGained=capped ? 2 : 0;
                state.Visit=new VisitSnapshot { Kind="fri", Day=33, RankAtArrival=1, TierAtArrival=3 };
                state.InspectionReplaceArmed=true;
                state.EvidenceRemoveDay=34;
                state.StashDeliveries.Add(new StashDelivery { Kind="L5", DeliverDay=36, PoolVersion=1, Seed=7 });
                LunRules.TryAccrueAddiction(state, AddictionSource.Purchase);
                state.PendingAddictionReduction=10; // Existing treatment, whose precedence is unchanged.
                string before=SerializeOrNull(state);
                Check("D-126 fixture serializes", true, before!=null);

                var first=new object();
                var last=new object();
                var legal=new object();
                var items=new[] { first, last, legal };
                var table=new HashSet<object>(items);
                var tx=new Tx();
                if(scenario=="cancel") tx.Cancel();
                int reads=0, removals=0, commits=0;
                long? Price(object item)
                {
                    if(item==first) return scenario=="short" ? 49 : 50;
                    return scenario=="changed quote" && ++reads>1 ? 51 : 50;
                }
                var batchEffect=ServicePaymentEffect.Ineffective;
                bool Remove(object item)
                {
                    removals++;
                    var measured=LunRules.ChemicalEffects(item==first?euphoria:749,item==last?lastToxicity:749);
                    var effect=ServiceOrder.PaymentEffect(true, measured.Effective?2:measured.Weak?1:0, measured.Toxic);
                    if(effect>batchEffect) batchEffect=effect;
                    return table.Remove(item);
                }
                var result=tx.Confirm(items,100,Price,Remove,table.Contains,table.Add,total=>{
                    commits++;
                    var draft=ReloadWindow(state);
                    if(!ServiceOrder.Stage(draft,33,3,true,total,9,batchEffect) ||
                        scenario=="commit failure") return false;
                    state=ReloadWindow(draft);
                    return true;
                },item=>item!=legal);

                bool accepted=scenario=="accept";
                bool fatal=accepted && lastToxicity==750;
                var expected=scenario=="short"?Tx.Result.Short:scenario=="cancel"?Tx.Result.Busy:
                    scenario=="changed quote"?Tx.Result.Invalid:accepted?Tx.Result.Accepted:Tx.Result.Failed;
                Check("D-126 payment "+scenario, expected, result);
                Check("D-126 transaction boundaries", accepted || scenario=="commit failure" ? (2,1) : (0,0),
                    (removals,commits));
                Check("D-126 original instances", true, accepted?table.SetEquals(new[]{legal}):table.SetEquals(items));
                if(!accepted)
                {
                    Check("D-126 rejected payment keeps state", before, SerializeOrNull(state));
                    continue;
                }

                Check("D-126 purchase feedback and proposal preserved", (true,true,pendingFeedback),
                    (state.OverreachOffered,state.Visit.PurchaseAddiction,state.LowPotencyFeedbackPending));
                Check("D-127 terminal ends before success", (fatal,!fatal,fatal?60:40,fatal?4d:7d,
                        fatal?4:6,fatal?2:3),
                    (state.DeathPending,state.Visit.ServiceUsed,state.Favor,state.Exposure,
                        state.OverreachHistory,state.ServiceHistory));
                Check("D-130 only successful service counts", fatal?0:1,state.ServiceCount);
                Check("D-127 outstanding orders", (!fatal,fatal?0:34,fatal?0:2),
                    (state.InspectionReplaceArmed,state.EvidenceRemoveDay,state.StashDeliveries.Count));
                Check("D-126 independent source", !fatal && euphoria>=1000, state.Visit.OverturnAddiction);
                Check("D-126 existing treatment remains staged", 10, state.PendingAddictionReduction);
                Check("D-126 duplicate acceptance", false, ServiceOrder.Stage(state,33,3,true,100,9,batchEffect));
                LunRules.FinishFriday(state);
                state=ReloadWindow(state);
                Check("D-126 week cap and terminal precedence", fatal || capped ? 9 : euphoria>=1000 ? 11 : 10,
                    state.Addiction);
                Check("D-127 terminal stops later visits", fatal, LunSchedule.Due(state,40)==null);
            }

            Check("D-126 ordinary nonchemical", ServicePaymentEffect.Effective,
                ServiceOrder.PaymentEffect(false,-1,false));
            var visit=new LunVisit();
            visit.Open();
            visit.ShowMenu(1);
            visit.BeginHelp(1,3);
            Check("D-127 terminal leaves Help without using the quota", (true,false,false,true),
                (visit.EndHelp(1),visit.HelpUsed,visit.ShowMenu(2),visit.Finish()));
        }

        // O-27 sandbox only. B models death as vetoing the entire tentative order.
        private static void TestChemicalAlternatives()
        {
            TestConfirmedChemicalPayments();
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
                        if(!ServiceOrder.Stage(draft,33,mixed?3:2,true,total,7,ServicePaymentEffect.Effective)) return false;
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
