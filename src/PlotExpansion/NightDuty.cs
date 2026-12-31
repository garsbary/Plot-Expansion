using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        // Selected lines from 01d527a. D29 has no Friday menu or ordinary pool.
        private StoreClient Night(PlayerStore p, SaveSessionToken token, LunState preview)
        {
            var c = new StoreClient { identifier=LunSchedule.Night, displayName="伦警官",
                spriteName="officer_lun", bubbleColor="sec", clientIntent=StoreClient.ClientIntent.BUY };
            ModHelper.SetClientSource(c, Main.ModId);
            StoreClientFactionSetup.InitSecurity(c);
            c.SetBudget(100);
            c.arrestable = false;
            c.isNoContributeToEvidence = true;
            c.tradeReputationMultiplier = 0;
            bool ready = false, ending = false, retired = false;
            bool Current() => !retired && c == scheduled && service.IsTokenCurrent(token) &&
                StoreStation.GetDayCounter()==29 && p.currentClientInstance?.GetClientBlueprint()==c;
            var policy = new LunPurchase(29,preview.Line,preview.Rank,LunRules.GetAddictionTier(preview));
            Dialogue Say(Dialogue line,string id,string text) => line.SetText(c.displayName,text)
                .SetStartAction(()=>{ if (Current()) Trace("LEN-D29-"+id); });
            var open = Say(c.mainDialogue,"OPEN","你好，又是我。");
            var night = Say(open.NextDialogue(),"NIGHT","今晚轮到我值夜班了。刚才等着换岗，差点儿睡过去。");
            bool grey = preview.Line == LunLines.Grey;
            if(preview.LowPotencyFeedbackPending)
                night=night.NextDialogue().SetText(c.displayName,"[LEN-LOW-POTENCY]")
                    .SetStartAction(()=>{ if(Current()) Trace("LEN-LOW-POTENCY"); });
            var ask = grey ? Say(night.NextDialogue(),"G-ASK","我来买点药。咖啡因药片。") :
                Say(night.NextDialogue(),"W-ASK","你这儿有咖啡因药片吗？");
            if(preview.LowPotencyFeedbackPending)
                ask.startAction+=()=>{ if(Current()) Change(token,s=>s.LowPotencyFeedbackPending=false); };
            ask.NextDialogue().SetText(c.displayName,grey ? "……今晚得打起精神来。" : "我得想办法让自己清醒点。")
                .SetEndAction(()=> {
                    if (!Current() || !service.TryCopyState(token,out var s,out _)) return;
                    policy = new LunPurchase(29,s.Line,s.Rank,LunRules.GetAddictionTier(s));
                    ready = s.Opps[0].State == OpportunityStates.Open;
                    Trace("night ready="+ready);
                });
            IEnumerator Leave()
            {
                yield return null;
                if (Current() && ending) p.DismissCurrentClient(false,true,true);
            }
            Dialogue Exit(string id,string text) => Say(new Dialogue(),id,text).SetEndAction(()=>{
                if (Current() && ending) DialogUIManager.Instance.StartCoroutine(Leave());
            });
            var success = Exit("OK","就是这个。谢了。");
            bool Bell()
            {
                if (!Current()) return false;
                c.tryInterceptDismiss = Bell;
                if (!ready || ending) return true;
                ending = true;
                NegociationUIManager.Instance?.CloseUI();
                if (!DialogUIManager.Instance.StartDialogue(Exit("LEAVE-NONE","行，我再去别处问问。"),false))
                    ending = false;
                return true;
            }
            c.onItemAddedToWeighted = item => {
                if (!Current() || !ready || ending || item == null) return;
                var decision = Evaluate(policy,item);
                if (decision == Offer.Inspect || decision == Offer.Warn || item.IsTag("CONTRABAND_ITEM_TAG") ||
                    item.IsTag("STOLEN_TAG") || item.identifier=="fanta_pill")
                {
                    Trace("night restricted="+decision);
                    if (decision == Offer.Warn)
                        DialogUIManager.Instance.StartDialogue(new Dialogue().SetText(c.displayName,"[警告]"),false);
                    return;
                }
                if (decision != Offer.Buy)
                    DialogUIManager.Instance.StartDialogue(Say(new Dialogue(),"WRONG","我就要些咖啡因药片。"),false);
            };
            c.onItemBought = (item,price) => {
                if (!Current() || !ready || ending || item?.identifier!="caffeine_pill") return;
                ending = true;
                bool awarded = false;
                if (!Change(token,s=>awarded=LunRules.CompleteOpportunity(s,1,29)) || !awarded)
                    Error("night sale without opportunity");
                Trace("night paid="+price+" credited="+awarded);
                c.acceptDealDialogue = success;
                c.allDoneDialogue = success;
            };
            c.OnDismiss = () => { retired = true; };
            c.CompleteClientCreation(false);
            c.clientBuyingTagList.Clear();
            c.clientBuyingIdList.Clear();
            c.willAcceptItem = item => ready && !ending && Current() && item?.identifier=="caffeine_pill" &&
                !item.IsTag("CONTRABAND_ITEM_TAG") && !item.IsTag("STOLEN_TAG");
            c.dismissable = true;
            c.CanReturn = c.CanReturnAsBuyer = false;
            c.tryInterceptDismiss = Bell;
            return c;
        }
    }
}
