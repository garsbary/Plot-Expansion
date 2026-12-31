#if P0_BATCH
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private void Reach(SaveSessionToken t,PlayerStore p)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            if(p.devMode || p.storeClientData.lunAddictionLevel!=0 || table.childItems.Count!=0) return;
            var old=p.storeClientManager;
            try
            {
                foreach(int day in new[]{12,16,21,26})
                {
                    if(!Valid(t)) return;
                    StoreStation.Instance.dayCounter=day;
                    var m=new StoreClientManager();
                    p.storeClientManager=m;
                    m.CheckStoryLineOfficerLun();
                    BeforeStory(m);
                    Generate(m);
                    var c=scheduled;
                    if(c==null || !m.clientStack.Remove(c)) return;
                    p.currentClientInstance=StoreClientInstance.CreateClientInstance(c);
                    if(day==26 && Arrive(c,t,day)==null) return;
                    void Log(string text)=>Debug.Log($"[reach] D{day} {text} budget={c.GetBudget()} native={p.storeClientData.lunAddictionLevel}");
                    Log($"buyer={c.identifier} variety={c.isRequireVariety}");
                    var ids=new[]{"pink_injector","pure_white_injector","dream_dust","pink_alt_injector","fanta_pill","salve"};
                    var samples=ids.Select(id=>DirectoryMaster.Item(id)).ToArray();
                    foreach(var x in samples)
                        Log($"{x.identifier} accepted={c.IsClientBuyingThisItem(x)} narc={x.IsGameItemType("NARCOTIC")} price={x.GetNegociatedValue()} purity={ChemicalProductHelper.GetPurity(x)} effect={ChemicalFeedbackHelper.GetEuphoriaLevel(x)} toxic={ChemicalFeedbackHelper.IsToxic(x)}");
                    var pool=samples.Take(3).OrderBy(x=>x.GetNegociatedValue()).ToArray();
                    for(int i=0;i<12 && c.GetBudget()>0;i++)
                    {
                        bool sold=false;
                        foreach(var model in pool.OrderBy(x=>scenario=="reach" && day==12 && i==0 && x.identifier=="pink_injector"?0:1))
                        {
                            var x=DirectoryMaster.Item(model.identifier);
                            if(x.identifier=="dream_dust" && (ChemicalFeedbackHelper.IsToxic(x) ||
                               ChemicalFeedbackHelper.GetEuphoriaLevel(x)<2 || !c.IsClientBuyingThisItem(x))) continue;
                            GeneralHelper.SetItemOwned(x,true);
                            GraphUtils.TryAcceptAll(table,x,-1);
                            if(!table.childItems.Contains(x)) return;
                            p.currentNegociatedItem=x;
                            bool allowed=p.CanSellThisItem(x,false);
                            Log($"offer={x.identifier} allowed={allowed} price={x.GetNegociatedValue()} purity={ChemicalProductHelper.GetPurity(x)} effect={ChemicalFeedbackHelper.GetEuphoriaLevel(x)} toxic={ChemicalFeedbackHelper.IsToxic(x)}");
                            if(!allowed)
                            {
                                if(!table.Expel(x)) return;
                                p.currentNegociatedItem=null;
                                continue;
                            }
                            var cash=p.playerCash;
                            p.SellItemFromTable();
                            Log($"sale={x.identifier} delta={p.playerCash-cash} removed={!table.childItems.Contains(x)} same={p.currentClientInstance?.GetClientBlueprint()==c}");
                            if(table.childItems.Contains(x) || cash>=p.playerCash) return;
                            if(day!=26) { c.OnItemBought(x,p.playerCash-cash); Log("repeat"); }
                            sold=true;
                            break;
                        }
                        if(!sold || p.currentClientInstance?.GetClientBlueprint()!=c) break;
                    }
                    p.currentClientInstance=null;
                    Close();
                }
                if(service.TryCopyState(t,out var s,out _)) Debug.Log($"[reach] split={s.Addiction} tier={LunRules.GetAddictionTier(s)}");
                if(scenario!="reachMax") return;
                StoreStation.Instance.dayCounter=29;
                p.storeClientManager=new StoreClientManager();
                Generate(p.storeClientManager);
                if(service.TryCopyState(t,out var night,out _))
                    Debug.Log($"[reach] D29 queued={scheduled?.identifier} addiction={night.Addiction} tier={LunRules.GetAddictionTier(night)} weekGain={night.WeeklyAddictionGained}");
            }
            finally { p.currentClientInstance=null; p.storeClientManager=old; }
        }
    }
}
#endif
