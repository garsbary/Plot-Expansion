#if P0_BATCH
using System.Collections;
using UnityEngine;
using PlotExpansion.Core;
namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator ChemSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(3);
            var p=PlayerStore.Instance;
            var table=EmporiumEntry.Instance.backInvinvElement;
            if(!Valid(t) || p.devMode || StoreStation.GetDayCounter()!=34 || p.currentClientInstance!=null ||
                p.storeState!=PlayerStore.StoreState.MORNING || table.childItems.Count!=0) yield break;
            var seen=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<160;i++)
            {
                var x=DirectoryMaster.Item(i%2==0?"dream_dust":"fanta_pill");
                bool ok=CounterPayment.ReadEffects(x,out bool model,out int effect,out bool toxic);
                string key=x.identifier+"/"+effect+"/"+toxic;
                if(!seen.Add(key)) continue;
                Debug.Log($"[chem] sample={key} read={ok} model={model} purity={ChemicalProductHelper.GetPurity(x)} native={ChemicalFeedbackHelper.GetEuphoriaLevel(x)}/{ChemicalFeedbackHelper.IsToxic(x)}");
                if(!ok || !model) continue;
                var other=DirectoryMaster.Item("pink_injector");
                GeneralHelper.SetItemOwned(x,true);
                GeneralHelper.SetItemOwned(other,true);
                GraphUtils.TryAcceptAll(table,x,-1);
                GraphUtils.TryAcceptAll(table,other,-1);
                if(!table.childItems.Contains(x) || !table.childItems.Contains(other)) yield break;
                long want=x.GetCurrentValue(false,false)+other.GetCurrentValue(false,false);
                int calls=0;
                var tx=new CounterPayment();
                var result=tx.ConfirmService(50,(total,outcome)=>{
                    calls++;
                    Debug.Log($"[chem] staged substitute total={total} outcome={outcome}");
                    return false;
                });
                Debug.Log($"[chem] result={result} actual={tx.Quoted} expected={want} calls={calls} originals={table.childItems.Contains(x) && table.childItems.Contains(other)}");
                if(!table.Expel(x) || !table.Expel(other)) yield break;
                x.Destroy(); other.Destroy();
            }
            Debug.Log("[chem] complete samples="+seen.Count);
            Debug.Log("[chem] table empty after cleanup="+(table.childItems.Count==0));
        }
    }
}
#endif
