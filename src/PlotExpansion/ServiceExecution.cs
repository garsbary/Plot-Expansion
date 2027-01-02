using System;
using System.Collections;
using System.Collections.Generic;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private (StoreClient Original,StoreClient Replacement,SaveSessionToken Token) queuedReplacement;

        private void CancelQueuedReplacement(PlayerStore store)
        {
            var (original,replacement,token)=queuedReplacement;
            if(replacement==null) return;
            queuedReplacement=default;
            var queue=store?.storeClientManager?.clientStack;
            if(queue==null || !service.IsTokenCurrent(token)) return;
            int index=queue.IndexOf(replacement);
            if(index<0) return;
            queue[index]=original;
            ReleaseGate(replacement,"service canceled");
        }

        private void EvidenceNight()
        {
            try
            {
                int day=StoreStation.GetDayCounter();
                if(day<=0 || !Live(out var owner,out var token) || owner!=this ||
                    !service.TryCopyState(token,out var s,out _) || s.LunDead || s.DeathPending || s.EvidenceRemoveDay!=day) return;
                var p=PlayerStore.Instance;
                var crimes=p.secData.crimeAmount;
                int percent=NetworkUpgradeList.WILD_FIXER_PERCENT[1],flat=NetworkUpgradeList.WILD_FIXER_FLAT[1];
                var after=crimes.ConvertAll(x=>ServiceOrder.ReduceEvidence(x,percent,flat));
                var text=ServiceLines.Text("LEN-EVIDENCE-NIGHT");
                if(p.nightLogs==null || !Change(token,state=>{
                    if(state.EvidenceRemoveDay!=day) throw new InvalidOperationException("stale evidence order");
                    state.EvidenceRemoveDay=0;
                })) return;
                for(int i=0;i<after.Count;i++) crimes[i]=after[i];
                p.AddNightLog(text);
                Trace("LEN-EVIDENCE-NIGHT");
            }
            catch(Exception ex) { Error("night service "+ex); }
        }

        private sealed class InspectionStart
        {
            internal SaveSessionToken Token;
            internal HashSet<StoreClient> Existing;
        }

        private static void BeforeOrdinary(StoreClientManager __instance,out InspectionStart __state)
        {
            __state=null;
            try
            {
                if(Live(out var a,out var t) && __instance==PlayerStore.Instance.storeClientManager &&
                    a.service.TryCopyState(t,out var s,out _) && s.InspectionReplaceArmed && !s.LunDead && !s.DeathPending)
                    __state=new InspectionStart{Token=t,Existing=new HashSet<StoreClient>(__instance.clientStack)};
            }
            catch(Exception ex) { Error("inspection snapshot "+ex); }
        }

        // The original method has already scheduled the next ordinary inspection.
        private static void AfterOrdinary(StoreClientManager __instance,InspectionStart __state)
        {
            if(__state==null) return;
            try
            {
                if(!Live(out var a,out var t) || !a.service.IsTokenCurrent(__state.Token) ||
                    __instance!=PlayerStore.Instance.storeClientManager) return;
                var queue=__instance.clientStack;
                int index=-1;
                for(int i=0;i<queue.Count;i++)
                {
                    if(queue[i]?.identifier=="plotlun_replace") return;
                    if(queue[i]?.identifier!="securityInspector" || __state.Existing.Contains(queue[i])) continue;
                    if(index!=-1) return;
                    index=i;
                }
                if(index<0 || !a.service.TryCopyState(t,out var s,out _) || s.LunDead || s.DeathPending || !s.InspectionReplaceArmed) return;
                int day=StoreStation.GetDayCounter();
                var c=a.Replacement(t,day);
                a.Protect(c,t,day);
                a.queuedReplacement=(queue[index],c,t);
                queue[index]=c;
                Trace("ordinary replacement queued");
            }
            catch(Exception ex) { Error("inspection replacement "+ex); }
        }

        private StoreClient Replacement(SaveSessionToken t,int day)
        {
            var p=PlayerStore.Instance;
            var c=new StoreClient{identifier="plotlun_replace",displayName="伦警官",
                spriteName="officer_lun",bubbleColor="sec",clientIntent=StoreClient.ClientIntent.DIALOGUE};
            ModHelper.SetClientSource(c,Main.ModId);
            StoreClientFactionSetup.InitSecurity(c);
            c.arrestable=false;
            c.isNoContributeToEvidence=true;
            bool ended=false;
            bool Current()=>!ended && service.IsTokenCurrent(t) && StoreStation.GetDayCounter()==day &&
                p.currentClientInstance?.GetClientBlueprint()==c;
            bool Block() { c.tryInterceptDismiss=Block; return Current(); }
            IEnumerator Leave()
            {
                yield return null;
                if(!Current()) yield break;
                ended=true;
                c.tryInterceptDismiss=null;
                p.DismissCurrentClient(false,true,true);
            }
            c.mainDialogue.SetText(c.displayName,"……").SetStartAction(()=>{
                if(!Current() || !service.TryCopyState(t,out var s,out _) || s.LunDead || s.DeathPending || !s.InspectionReplaceArmed ||
                    !Change(t,v=>v.InspectionReplaceArmed=false))
                {
                    DialogUIManager.Instance.StartCoroutine(Leave());
                    return;
                }
                string id="LEN-CHECK-REPLACE-"+(s.Line==LunLines.Grey?"G":"W");
                var lines=ServiceLines.Text(id).Split(new[]{"〈换句〉"},StringSplitOptions.None);
                var last=c.mainDialogue.SetText(c.displayName,lines[0]);
                for(int i=1;i<lines.Length;i++) last=last.NextDialogue().SetText(c.displayName,lines[i]);
                last.SetEndAction(()=>DialogUIManager.Instance.StartCoroutine(Leave()));
                Trace(id);
            });
            c.CompleteClientCreation(false);
            c.CanReturn=c.CanReturnAsBuyer=false;
            c.tryInterceptDismiss=Block;
            c.OnDismiss=()=>{
                ended=true;
                if(queuedReplacement.Replacement==c) queuedReplacement=default;
            };
            return c;
        }
    }
}
