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
        internal long Quoted { get; private set; }
        internal static bool ReadEffects(GameItem x,out bool chemical,out int effect,out bool toxic)
        {
            effect=-1; toxic=false;
            bool tagged=x.IsTag("CHEMICAL_PRODUCT_PURITY_TAG");
            chemical=tagged || x.identifier=="dream_dust" || x.identifier=="fanta_pill" ||
                x.FindItemFeatureByCategory("CATEGORY_CHEMICAL_PURITY")!=null;
            if(!chemical) return true;
            if(!tagged || Liquid.Liquids==null) return false;
            double purity=ChemicalProductHelper.GetPurity(x);
            if(!(purity>=0 && purity<=100)) return false;
            bool composition=false;
            foreach(var part in Liquid.Liquids)
            {
                int units=x.GetTagReadonly(part.currentPart).GetInt();
                if(units<0) return false;
                composition|=units>0;
            }
            if(!composition) return false;
            effect=ChemicalFeedbackHelper.GetEuphoriaLevel(x);
            toxic=ChemicalFeedbackHelper.IsToxic(x);
            return true;
        }
        internal Delivery<GameItem>.Result Confirm(int required,Func<long,bool> commit)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var counts=new Dictionary<GameItem,int>();
            var taken=new List<GameItem>();
            bool Present(GameItem x)=>table.childItems.Contains(x) && x.parentInventory==table;
            Quoted=0;
            bool unresolved=false;
            long? Price(GameItem x)
            {
                var kind=LunScheduler.ClassifyDrug(x);
                if(kind==LunPurchase.Drug.Conflict || !Present(x) || x.unitCount<=0 ||
                    !GeneralHelper.IsItemEffectivelyOwned(x) || x.FindAllChildItems().Count!=0 ||
                    !ReadEffects(x,out bool chemical,out int effect,out bool toxic))
                {
                    Debug.LogWarning("[PlotExpansion] payment evidence unavailable "+x.identifier);
                    return null;
                }
                // O-27 does not change the quote. Only commit when both proposed policies agree.
                unresolved|=chemical && (toxic || effect<2);
                if(counts.TryGetValue(x,out int count) && count!=x.unitCount) return null;
                counts[x]=x.unitCount;
                long unit=x.GetCurrentValue(false,false,true,false,0);
                return unit>=0 ? checked(unit*x.unitCount) : (long?)null;
            }
            var result=tx.Confirm(table.childItems.ToArray(),required,Price,x=>{
                taken.Add(x);
                return table.Expel(x) && x.parentInventory==null && !table.childItems.Contains(x);
            },Present,x=>{
                if(x.parentInventory!=null || x.unitCount!=counts[x]) return false;
                GraphUtils.TryAcceptAll(table,x,-1);
                return Present(x) && x.unitCount==counts[x];
            },amount=>taken.All(x=>x.parentInventory==null && !table.childItems.Contains(x) &&
                x.unitCount==counts[x]) && !unresolved && commit(amount),
                x=>LunScheduler.ClassifyDrug(x)!=LunPurchase.Drug.None,
                total=>{ Quoted=total; return !unresolved; });
            if(result==Delivery<GameItem>.Result.Accepted)
                foreach(var x in taken) x.Destroy();
            if(result==Delivery<GameItem>.Result.Quarantined)
                foreach(var x in tx.Unrestored) Debug.LogError("[PlotExpansion] payment isolated "+x.identifier+" count="+counts[x]);
            return result;
        }
    }
}
