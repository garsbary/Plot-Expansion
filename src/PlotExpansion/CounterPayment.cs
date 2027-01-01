using System;
using System.Collections.Generic;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    // Only direct, owned leaf items. No Destroy until the state copy has committed.
    internal sealed class CounterPayment
    {
        private readonly Delivery<GameItem> tx=new Delivery<GameItem>();
        internal void Cancel()=>tx.Cancel();
        internal bool Low { get; private set; }
        internal Delivery<GameItem>.Result Confirm(int required,Func<long,bool> commit)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var counts=new Dictionary<GameItem,int>();
            var taken=new List<GameItem>();
            bool Present(GameItem x)=>table.childItems.Contains(x) && x.parentInventory==table;
            Low=false;
            long? Price(GameItem x)
            {
                var kind=LunScheduler.ClassifyDrug(x);
                if(kind==LunPurchase.Drug.None) return 0;
                if(kind==LunPurchase.Drug.Conflict || !Present(x) || x.unitCount<=0 ||
                    !GeneralHelper.IsItemEffectivelyOwned(x) || x.FindAllChildItems().Count!=0) return null;
                // O-26/27: do not infer third party chemistry or trigger a lethal result.
                if(x.identifier=="dream_dust" || x.identifier=="fanta_pill")
                {
                    if(!x.IsTag("CHEMICAL_PRODUCT_PURITY_TAG")) return null;
                    double purity=ChemicalProductHelper.GetPurity(x);
                    if(purity==0) Low=true;
                    if(!(purity>0 && purity<=100) || ChemicalFeedbackHelper.IsToxic(x) ||
                        ChemicalFeedbackHelper.GetEuphoriaLevel(x)<2) return null;
                }
                else if(x.identifier!="pink_injector" && x.identifier!="pure_white_injector")
                    return null;
                if(counts.TryGetValue(x,out int count) && count!=x.unitCount) return null;
                counts[x]=x.unitCount;
                long unit=x.GetCurrentValue(false,false,true,false,0);
                return unit>0 ? checked(unit*x.unitCount) : (long?)null;
            }
            var result=tx.Confirm(table.childItems.ToArray(),required,Price,x=>{
                taken.Add(x);
                return table.Expel(x) && x.parentInventory==null && !table.childItems.Contains(x);
            },Present,x=>{
                if(x.parentInventory!=null || x.unitCount!=counts[x]) return false;
                GraphUtils.TryAcceptAll(table,x,-1);
                return Present(x) && x.unitCount==counts[x];
            },amount=>taken.All(x=>x.parentInventory==null && !table.childItems.Contains(x) &&
                x.unitCount==counts[x]) && commit(amount));
            if(result==Delivery<GameItem>.Result.Accepted)
                foreach(var x in taken) x.Destroy();
            if(result==Delivery<GameItem>.Result.Quarantined)
                foreach(var x in tx.Unrestored) Debug.LogError("[PlotExpansion] payment isolated "+x.identifier+" count="+counts[x]);
            return result;
        }
    }
}
