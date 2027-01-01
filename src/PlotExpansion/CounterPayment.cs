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
        internal Delivery<GameItem>.Result Confirm(int required,Func<long,bool> commit,Func<GameItem,bool> eligible=null,Action<GameItem,long> received=null)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var counts=new Dictionary<GameItem,int>();
            var taken=new List<GameItem>();
            bool Present(GameItem x)=>table.childItems.Contains(x) && x.parentInventory==table;
            Quoted=0;
            bool unresolved=false;
            var values=new Dictionary<GameItem,long>();
            long? Price(GameItem x)
            {
                var kind=LunScheduler.ClassifyDrug(x);
                bool chemical=false,toxic=false;
                int effect=-1;
                if((eligible!=null && (x.IsGameItemType("CONTRABAND")!=x.IsTag("CONTRABAND_ITEM_TAG") ||
                    x.IsTag("CONTRABAND")!=x.IsTag("CONTRABAND_ITEM_TAG"))) || kind==LunPurchase.Drug.Conflict || !Present(x) || x.unitCount<=0 ||
                    !GeneralHelper.IsItemEffectivelyOwned(x) || x.FindAllChildItems().Count!=0 ||
                    (eligible==null && !ReadEffects(x,out chemical,out effect,out toxic)))
                {
                    Debug.LogWarning("[PlotExpansion] payment evidence unavailable "+x.identifier);
                    return null;
                }
                // O-27 does not change the quote. Only commit when both proposed policies agree.
                unresolved|=chemical && (toxic || effect<2);
                if(counts.TryGetValue(x,out int count) && count!=x.unitCount) return null;
                counts[x]=x.unitCount;
                long unit=x.GetCurrentValue(false,false,true,false,0);
                if(unit<0) return null;
                long value=checked(unit*x.unitCount);
                values[x]=value;
                return value;
            }
            var result=tx.Confirm(table.childItems.ToArray(),required,Price,x=>{
                received?.Invoke(x,values[x]);
                taken.Add(x);
                return table.Expel(x) && x.parentInventory==null && !table.childItems.Contains(x);
            },Present,x=>{
                if(x.parentInventory!=null || x.unitCount!=counts[x]) return false;
                // TryAcceptAll can split or merge a stack, losing the original reference.
                var slot=table.TryFindOneValidInventorySlot(x);
                if(slot==null || slot.targetItem!=null || slot.numTransfer<counts[x] ||
                    x.MaxNumRemove()<counts[x]) return false;
                return slot.TryAcceptOnce(counts[x])==counts[x] && Present(x) && x.unitCount==counts[x];
            },amount=>taken.All(x=>x.parentInventory==null && !table.childItems.Contains(x) &&
                x.unitCount==counts[x]) && !unresolved && commit(amount),
                x=>eligible!=null ? eligible(x) : LunScheduler.ClassifyDrug(x)!=LunPurchase.Drug.None,
                total=>{ Quoted=total; return !unresolved; });
            if(result==Delivery<GameItem>.Result.Accepted)
                foreach(var x in taken) x.Destroy();
            if(result==Delivery<GameItem>.Result.Quarantined)
                foreach(var x in tx.Unrestored) Debug.LogError("[PlotExpansion] payment isolated "+x.identifier+" count="+counts[x]);
            return result;
        }
    }
}
