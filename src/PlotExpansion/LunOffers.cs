using System;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        internal static LunPurchase.Drug ClassifyDrug(GameItem item) => LunPurchase.Classify(
            item.IsGameItemType("NARCOTIC"),item.IsTag("NARCOTIC"),item.IsGameItemType("CONTRABAND"),
            item.IsTag("CONTRABAND"),item.IsTag("CONTRABAND_ITEM_TAG"));

        private static Offer Evaluate(LunPurchase policy, GameItem item)
        {
            if (item == null) return Offer.Refuse;
            string id = item.identifier;
            var decision = policy.Decide(id,item.IsGameItemType("MEDICAL"),item.IsTag("FOOD"),
                item.IsTag("CIGARETTE_TAG"),item.IsTag("ALCOHOL"));
            bool buying=policy.Day==12 || policy.Day==16 || policy.Day==21 ||
                (policy.Day>=26 && (policy.Day-26)%7==0 && policy.Line==LunLines.Grey);
            var kind=ClassifyDrug(item);
            if(buying && kind==LunPurchase.Drug.Conflict) return Offer.MissingData;
            if(buying && (kind==LunPurchase.Drug.General || kind==LunPurchase.Drug.Strong))
            {
                if(!CounterPayment.ReadEffects(item,out bool model,out _,out _)) return Offer.MissingData;
                if(decision!=Offer.Inspect && decision!=Offer.Warn &&
                    id!="black_injector" && id!="pink_alt_injector" && id!="dream_dust" && id!="fanta_pill" &&
                    id!="water_pitcher" && id!="water_jug" && id!="water_tank" &&
                    id!="small_bottled_water" && id!="bottled_water" && id!="large_bottled_water" && id!="mini_bottle")
                {
                    if(model)
                    {
                        var f=item.FindItemFeatureByCategory("CATEGORY_CHEMICAL_PURITY");
                        if(f?.realCondition==null || f.GetCurrentItemCondition()==null) return Offer.MissingData;
                        if(f.realCondition.identifier!=f.GetCurrentItemCondition().identifier) return Offer.FakeLabel;
                        if(ChemicalProductHelper.GetPurity(item)==0) return Offer.LowPurity;
                    }
                    decision=Offer.Buy;
                }
            }
            // Never override inspection, chemical checks.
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
            c.clientBlackIdList.RemoveAll(id=>id=="fanta_pill");
            var native = c.onItemAddedToWeighted;
            bool introducing = false;
            int sequence = 0;
            if(c.identifier==LunSchedule.Friday && policy.Line==LunLines.Grey)
            {
                var bought=c.onItemBought;
                var credited=new System.Collections.Generic.HashSet<GameItem>();
                c.onItemBought=(item,price)=>{
                    bought?.Invoke(item,price);
                    if(!Current() || item==null || (ClassifyDrug(item)!=LunPurchase.Drug.General && ClassifyDrug(item)!=LunPurchase.Drug.Strong) || !credited.Add(item)) return;
                    if(!CounterPayment.ReadEffects(item,out bool model,out int effect,out bool toxic)) return;
                    Change(token,s=>{
                        if(!model) LunRules.TryAccrueAddiction(s,AddictionSource.Purchase);
                        else LunRules.Received(s,item.identifier,effect,toxic,true);
                    });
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
                var kind=ClassifyDrug(item);
                if (result == Offer.Buy && (policy.Day==12 || policy.Day == 16 || policy.Day == LunSchedule.ThirdDay) && kind==LunPurchase.Drug.Strong)
                {
                    if (policy.CanPlayLong(kind))
                        ui.StartDialogue(Line(policy.Day==12 ? "[LEN-D12-STRONG]" : "[强效药长反馈 D" + policy.Day + "]").SetStartAction(()=>
                        {
                            if (Current()) policy.BeginLongReaction(kind);
                        }),false);
                    else if (policy.Tier > 0) ui.StartDialogue(Line("[强效药短反馈]"),false);
                    return;
                }
                native?.Invoke(item);
            };
        }
    }
}
