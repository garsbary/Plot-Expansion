#if P0_BATCH
using System;
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator CounterSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(3);
            var table=EmporiumEntry.Instance.backInvinvElement;
            var p=PlayerStore.Instance;
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _) || !s.InspectionReplaceArmed ||
                s.Line!="grey" || s.OverreachHistory!=1 || s.Favor!=50 || p.devMode || p.currentClientInstance!=null ||
                StoreStation.GetDayCounter()!=34 || p.storeState!=PlayerStore.StoreState.MORNING ||
                table.childItems.Count!=0) yield break;
            foreach(string id in new[]{"pink_injector","pure_white_injector","dream_dust","fanta_pill"})
            {
                var a=DirectoryMaster.Item(id);
                var b=DirectoryMaster.Item(id);
                GeneralHelper.SetItemOwned(a,true);
                GeneralHelper.SetItemOwned(b,true);
                Debug.Log($"[counter125] native={id} kind={ClassifyDrug(a)} stack={a.MayStack(b)} unit={a.GetCurrentValue(false,false)}");
                a.Destroy();
                b.Destroy();
            }
            var x=DirectoryMaster.Item("pink_injector");
            var y=DirectoryMaster.Item("pure_white_injector");
            var legal=DirectoryMaster.Item("energy_credit_ext");
            var all=new[]{x,y,legal};
            foreach(var item in all)
            {
                GeneralHelper.SetItemOwned(item,true);
                GraphUtils.TryAcceptAll(table,item,-1);
            }
            bool Intact()=>table.childItems.Count==3 && all.All(i=>i.parentInventory==table &&
                table.childItems.Contains(i) && i.unitCount==1);
            if(!Intact()) yield break;
            int attempts=0,calls=0;
            var payment=new CounterPayment();
            var result=payment.Confirm(50,total=>{calls++;return false;},null,(item,value)=>{
                if(++attempts==2) throw new InvalidOperationException("test second item failure");
            });
            Debug.Log($"[counter125] partial={result} value={payment.Quoted} attempts={attempts} commits={calls} intact={Intact()}");
            if(!Intact() || attempts!=2 || calls!=0) yield break;
            result=payment.Confirm(100,total=>{calls++;return false;});
            Debug.Log($"[counter125] short={result} intact={Intact()} commits={calls}");
            result=payment.Confirm(50,total=>{calls++;return true;});
            var stale=payment.Confirm(50,total=>{calls++;return true;});
            Debug.Log($"[counter125] accepted={result} stale={stale} commits={calls} legalOnly={table.childItems.Count==1 && table.childItems.Contains(legal)}");
            if(table.childItems.Count!=1 || !table.Expel(legal)) yield break;
            legal.Destroy();

            // Synthetic mod fixture, using the game's real type/tag and split APIs.
            var mod=DirectoryMaster.Item("energy_credit_ext");
            GeneralHelper.SetItemOwned(mod,true);
            mod.SetGameItemType("NARCOTIC");
            mod.SetGameItemType("CONTRABAND");
            mod.EnableTag("CONTRABAND_ITEM_TAG",false);
            bool ok=CounterPayment.ReadEffects(mod,out bool model,out _,out _);
            Debug.Log($"[counter125] synthetic={ClassifyDrug(mod)} model={model} read={ok}");
            mod.mayStackItemFunc=(a,b)=>a.identifier==b.identifier;
            mod.maxSlotAmountItemFunc=(a,inventory,marker)=>10;
            mod.SetUnitCount(3);
            var split=mod.GetSplitItem(1);
            Debug.Log($"[counter125] split={mod.unitCount}+{split.unitCount} source={ClassifyDrug(mod)} part={ClassifyDrug(split)}");
            GeneralHelper.SetItemOwned(split,true);
            split.mayStackItemFunc=mod.mayStackItemFunc;
            split.maxSlotAmountItemFunc=mod.maxSlotAmountItemFunc;
            int left=GraphUtils.TryAcceptAll(table,mod,-1);
            Debug.Log($"[counter125] syntheticStack={mod.MayStack(split)} left={left} slots={table.childItems.Count} unitsBefore={mod.unitCount}");
            if(!table.childItems.Contains(mod)) yield break;
            var mock=new CounterPayment();
            long expected=mod.GetCurrentValue(false,false)*mod.unitCount;
            result=mock.Confirm(50,total=>false);
            Debug.Log($"[counter125] syntheticRollback={result} quote={mock.Quoted} expected={expected} original={table.childItems.Contains(mod)} units={mod.unitCount}");
            if(!table.Expel(mod)) yield break;
            mod.EnableTag("CHEMICAL_PRODUCT_PURITY_TAG",false);
            Debug.Log($"[counter125] missingCompositionRead={CounterPayment.ReadEffects(mod,out _,out _,out _)}");
            mod.Destroy();
            split.Destroy();
        }
    }
}
#endif
