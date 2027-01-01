#if P0_BATCH
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator ExecutionSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(3);
            var p=PlayerStore.Instance;
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _) || !s.InspectionReplaceArmed ||
                s.Line!="grey" || s.OverreachHistory!=1 || s.Favor!=50 || p.devMode || p.currentClientInstance!=null ||
                StoreStation.GetDayCounter()!=34 || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
            var data=p.secData;
            var original=data.crimeAmount;
            var logs=p.nightLogs;
            try
            {
                p.nightLogs=new List<string>();
                foreach(int amount in new[]{0,101,501})
                {
                    data.crimeAmount=new List<int>{amount};
                    if(!Change(t,v=>v.EvidenceRemoveDay=34)) yield break;
                    EvidenceNight();
                    EvidenceNight();
                    Debug.Log($"[exec125] input={amount} remaining={data.crimeAmount[0]} percent={NetworkUpgradeList.WILD_FIXER_PERCENT[1]} flat={NetworkUpgradeList.WILD_FIXER_FLAT[1]} logs={p.nightLogs.Count}");
                }
            }
            finally { data.crimeAmount=original; p.nightLogs=logs; }
            StartOfDayUIManager.Instance.OnStartDayButtonClicked();
            yield return new WaitForSecondsRealtime(2);
            if(!Valid(t) || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if(!Valid(t) || p.currentClientInstance!=null || p.storeState!=PlayerStore.StoreState.OPEN) yield break;
            var m=p.storeClientManager;
            var q=m.clientStack;
            const string id="plotlun_replace";
            if(q.Any(x=>x.identifier==id || x.identifier=="securityInspector")) yield break;
            var prior=q.ToArray();
            var types=data.crimeTypes;
            try
            {
                data.crimeTypes=new List<string>{"FENCING"};
                data.crimeAmount=new List<int>{50};
                Debug.Log($"[exec125] trafficking={data.GetTotalTraffickingCrimes()}");
                m.inspectionSeeded=true;
                m.dayUntilInspection=1;
                HarmonyLib.AccessTools.Method(typeof(StoreClientManager),"HandleInspectionClient").Invoke(m,null);
            }
            finally { data.crimeAmount=original; data.crimeTypes=types; }
            int cooldown=m.dayUntilInspection;
            var c=q.Find(x=>x.identifier==id);
            Debug.Log($"[exec125] queue={prior.Length}->{q.Count} preserved={prior.All(q.Contains)} replacement={c!=null} native={q.Count(x=>x.identifier=="securityInspector")} cooldown={cooldown}");
            if(c==null || !q.Remove(c) || !Change(t,v=>{v.Line="white";v.Addiction=0;v.ThanksPending=true;})) yield break;
            q.Insert(0,c);
            p.TryCallNextClient();
            var ui=DialogUIManager.Instance;
            for(int i=0;i<36;i++)
            {
                yield return new WaitForSecondsRealtime(.5f);
                if(!Valid(t)) yield break;
                if(p.currentClientInstance?.GetClientBlueprint()==c && ui.currentDialog!=null) ui.OnAdvancePressed();
            }
            if(service.TryCopyState(t,out var after,out _))
                Debug.Log($"[exec125] armed={after.InspectionReplaceArmed} released={!gates.ContainsKey(c)} departed={p.currentClientInstance?.GetClientBlueprint()!=c && !q.Contains(c)} cooldown={m.dayUntilInspection} original={data.crimeAmount==original}");
        }
    }
}
#endif
