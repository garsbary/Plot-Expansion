using System;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private static Offer Evaluate(LunPurchase policy, GameItem item)
        {
            if (item == null) return Offer.Refuse;
            string id = item.identifier;
            var decision = policy.Decide(id,item.IsGameItemType("MEDICAL"),item.IsTag("FOOD"),
                item.IsTag("CIGARETTE_TAG"),item.IsTag("ALCOHOL"));
            // Never override inspection, chemical checks or the tier-three seizure.
            if(decision==Offer.Buy && item.IsTag("CIGARETTE_TAG") && item.itemFeatures!=null &&
               item.itemFeatures.Exists(f=>f!=null && !f.isDisabled && f.useCondition &&
                  f.realCondition!=null && f.fakeCondition!=null && !f.IsFeatureMatch()))
                return Offer.FakeLabel;
            if (decision != Offer.MissingData) return decision;
            var feature = item.FindItemFeatureByCategory("CATEGORY_CHEMICAL_PURITY");
            if (feature?.realCondition == null || feature.GetCurrentItemCondition() == null ||
                !item.IsTag("CHEMICAL_PRODUCT_PURITY_TAG")) return Offer.MissingData;
            return policy.Decide(id,false,false,false,false,
                feature.GetCurrentItemCondition().identifier == feature.realCondition.identifier,
                ChemicalProductHelper.GetPurity(item));
        }

        private void BindOffers(StoreClient c, SaveSessionToken token, LunPurchase policy)
        {
            // Vanilla checks both lists before the preference delegate. Scope to this blueprint.
            c.clientBuyingIdList.Clear();
            c.clientBuyingTagList.Clear();
            c.willAcceptItem = item => Evaluate(policy,item) == Offer.Buy;
            if (!c.clientBlackIdList.Contains("fanta_pill")) c.clientBlackIdList.Add("fanta_pill");
            var native = c.onItemAddedToWeighted;
            bool introducing = false;
            int sequence = 0;
            bool seizedOnce=false;
            if(c.identifier==LunSchedule.Friday && policy.Line==LunLines.Grey)
            {
                var bought=c.onItemBought;
                var credited=new System.Collections.Generic.HashSet<GameItem>();
                c.onItemBought=(item,price)=>{
                    bought?.Invoke(item,price);
                    if(!Current() || item==null || !LunPurchase.Strong(item.identifier) || !credited.Add(item)) return;
                    bool dust=item.identifier=="dream_dust";
                    int effect=dust?ChemicalFeedbackHelper.GetEuphoriaLevel(item):0;
                    bool toxic=dust && ChemicalFeedbackHelper.IsToxic(item);
                    Change(token,s=>LunRules.Received(s,item.identifier,false,effect,toxic));
                };
            }
            // Bell interception is one-shot in PlayerStore. Re-arm while paused.
            bool Guard()
            {
                if (!introducing) return false;
                c.tryInterceptDismiss = Guard;
                return true;
            }
            bool Current() => scheduled == c && service.IsTokenCurrent(token) &&
                StoreStation.GetDayCounter() == policy.Day && PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint() == c;
            c.onItemAddedToWeighted = item =>
            {
                if (item == null || !Current()) return;
                var result = Evaluate(policy,item);
                var id = item.identifier;
                if (introducing) return;
                if (result==Offer.Seize && c.identifier==LunSchedule.Friday)
                {
                    var table=EmporiumEntry.Instance.backInvinvElement;
                    bool Direct()=>item is GameItemElement e && !e.IsDestroyed() &&
                        item.identifier=="fanta_pill" && item.parentInventory==table &&
                        table.childItems.Contains(item) && GeneralHelper.IsItemEffectivelyOwned(item) &&
                        item.unitCount==1 && item.FindAllChildItems().Count==0;
                    bool Buying()=>Current() && service.TryCopyState(token,out var s,out _) &&
                        s.Visit?.Kind=="fri" && s.Visit.Day==policy.Day && s.Line==LunLines.Grey &&
                        s.Visit.Phase=="buy" && s.Visit.TierAtArrival==3 && !s.DeathPending && !s.LunDead;
                    if(!Buying() || !Direct()) return;
                    var previous=c.tryInterceptDismiss;
                    var accept=c.willAcceptItem;
                    int ticket=++sequence;
                    void Restore()
                    {
                        if(ticket!=sequence) return;
                        introducing=false;
                        c.tryInterceptDismiss=previous;
                        c.willAcceptItem=accept;
                    }
                    bool completed=false;
                    var dialog=new Dialogue().SetText(c.displayName,seizedOnce?"[LEN-SEIZE-SHORT]":"[LEN-SEIZE-FIRST]");
                    dialog.SetEndAction(()=>{
                        if(completed || !introducing || ticket!=sequence) return;
                        completed=true;
                        try
                        {
                            if(!Buying() || !Direct()) return;
                            bool toxic=ChemicalFeedbackHelper.IsToxic(item);
                            int effect=toxic?0:ChemicalFeedbackHelper.GetEuphoriaLevel(item);
                            item.Destroy();
                            if(table.childItems.Contains(item) || !((GameItemElement)item).IsDestroyed())
                            { Error("seizure removal unverified"); return; }
                            seizedOnce=true;
                            if(!Change(token,s=>LunRules.Received(s,"fanta_pill",true,effect,toxic)))
                                Error("seizure state unavailable");
                            if(toxic && Current()) PlayerStore.Instance.DismissCurrentClient(false,true,true);
                        }
                        finally { Restore(); }
                    });
                    introducing=true;
                    c.tryInterceptDismiss=Guard;
                    c.willAcceptItem=_=>false;
                    bool started=false;
                    try
                    {
                        NegociationUIManager.Instance?.CloseUI();
                        started=DialogUIManager.Instance.StartDialogue(dialog,false);
                    }
                    finally { if(!started) Restore(); }
                    System.Collections.IEnumerator WatchSeizure()
                    {
                        yield return null;
                        while(ticket==sequence && introducing && Current() && DialogUIManager.Instance.currentDialog==dialog)
                            yield return null;
                        if(ticket==sequence && introducing) Restore();
                    }
                    if(started) DialogUIManager.Instance.StartCoroutine(WatchSeizure());
                    return;
                }
                if (result == Offer.Inspect)
                {
                    Trace("intent only=" + result);
                    return;
                }
                var ui = DialogUIManager.Instance;
                Dialogue Line(string text) => new Dialogue().SetText(c.displayName,text);
                if (id == "pink_alt_injector" && result == Offer.Buy &&
                    service.TryCopyState(token,out var memory,out _) && !memory.OkomoxiIntroduced)
                {
                    var previous = c.tryInterceptDismiss;
                    int attempt = ++sequence;
                    void Release()
                    {
                        introducing = false;
                        c.tryInterceptDismiss = previous;
                        c.willAcceptItem = candidate => Evaluate(policy,candidate) == Offer.Buy;
                    }
                    var answer = Line("[介绍完成]").SetEndAction(() =>
                    {
                        if (attempt != sequence || !introducing || !Current()) return;
                        Release();
                        Change(token,x=>x.OkomoxiIntroduced=true);
                        Trace("introduction complete");
                    });
                    var prompt = Line(policy.Day == 12 ? "[紧急询问]" : "[询问药品]");
                    var caption = Line("[解释]").SetNextDialogue(answer);
                    bool chosen = false;
                    prompt.AddChoice(DirectoryMaster.Item("cup_noodle"),"[解释]","[解释]",caption,()=>chosen=true,()=>Current() && !chosen);
                    System.Collections.IEnumerator Watch()
                    {
                        while (attempt == sequence && introducing && Current())
                        {
                            yield return null;
                            if (attempt != sequence || !introducing || !Current()) yield break;
                            if (ui.currentDialog == prompt || ui.currentDialog == caption || ui.currentDialog == answer) continue;
                            // SelectChoice can clear currentDialog before the delayed end action.
                            if (chosen && ui.currentDialog == null)
                            {
                                yield return new UnityEngine.WaitForSecondsRealtime(1.5f);
                                if (attempt != sequence || !introducing || !Current()) yield break;
                                if (ui.currentDialog == caption || ui.currentDialog == answer) continue;
                            }
                            Release();
                            Trace("introduction interrupted");
                            yield break;
                        }
                    }
                    introducing = true;
                    c.tryInterceptDismiss = Guard;
                    c.willAcceptItem = candidate => false;
                    bool started = false;
                    try
                    {
                        NegociationUIManager.Instance?.CloseUI();
                        started = ui.StartDialogue(prompt,false);
                        if (started) ui.StartCoroutine(Watch());
                    }
                    finally { if (!started) Release(); }
                    return;
                }
                if (result == Offer.RefuseMedical)
                {
                    Trace("LEN-G-BUY-MED-REFUSE");
                    ui.StartDialogue(Line("不对不对，我不是要这种药。"),false);
                    return;
                }
                if (result == Offer.FakeLabel || result == Offer.LowPurity || result == Offer.MissingData || result == Offer.Warn)
                {
                    ui.StartDialogue(Line("[" + result + "]"),false);
                    return;
                }
                if (id == "black_injector" && service.TryCopyState(token,out var s,out _))
                {
                    if (!s.SanapusSeen) Change(token,x=>x.SanapusSeen=true);
                    if (result != Offer.Buy) return;
                    bool first = !s.SanapusDenied;
                    var denial = Line(first ? "[首次否认依赖]" : "[再见赛纳普斯]");
                    if (first && policy.Day == 16)
                    {
                        denial.SetText(c.displayName,LocHelper.GetLocalizedDialogue("dialog_lun_duty_blackinjector_no"));
                        denial.NextDialogue().SetText(c.displayName,LocHelper.GetLocalizedDialogue("dialog_lun_duty_blackinjector_no2"));
                    }
                    denial.SetStartAction(()=>{ if (first && Current()) Change(token,x=>x.SanapusDenied=true); });
                    ui.StartDialogue(denial,false);
                    return;
                }
                if (result == Offer.Buy && (policy.Day == 16 || policy.Day == LunSchedule.ThirdDay) && LunPurchase.Strong(id))
                {
                    if (policy.CanPlayLong(id))
                        ui.StartDialogue(Line("[强效药长反馈 D" + policy.Day + "]").SetStartAction(()=>
                        {
                            if (Current()) policy.BeginLongReaction(id);
                        }),false);
                    else if (policy.Tier > 0) ui.StartDialogue(Line("[强效药短反馈]"),false);
                    return;
                }
                native?.Invoke(item);
            };
        }
    }
}
