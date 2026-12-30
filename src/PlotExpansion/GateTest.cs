#if P0_BATCH
using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private static Func<PlayerStore,bool> block;
        private static void Narrow(PlayerStore __instance, ref bool __result)
        {
            if (!__result || block==null) return;
            try { if (block(__instance)) __result=false; }
            catch(Exception e) { block=null; Debug.LogWarning("[gate] released "+e.GetType().Name); }
        }

        private IEnumerator GateTest(SaveSessionToken t,PlayerStore p,bool skip)
        {
            var shutter=StoreShutterButton.Instance;
            var bed=Resources.FindObjectsOfTypeAll<StoreBedroll>().FirstOrDefault(x=>x.gameObject.scene.isLoaded);
            var bell=Resources.FindObjectsOfTypeAll<StoreBell>().First(x=>x.gameObject.scene.isLoaded);
            var refuse=Resources.FindObjectsOfTypeAll<StoreDismissButton>().FirstOrDefault(x=>x.gameObject.scene.isLoaded);
            var panel=StoreUIManager.Instance.closeShutterConfirmationPanel;
            var q=p.storeClientManager.clientStack;
            var ui=EndOfDayUIManager.Instance;
            var map=MapUIManager.Instance;
            bool ValidDay(int d)=>Valid(t) && !p.devMode && StoreStation.GetDayCounter()==d;
            void Log(string text)=>Debug.Log("[gate] D"+StoreStation.GetDayCounter()+" "+text);
            void Click(string label)
            {
                if(p.devMode || p.lockShutterButtonFlag!=0 || panel.activeSelf || q.Count==0)
                { Log("blocked precondition "+label);return; }
                string tip=shutter.GetTooltip();
                bool can=p.CanEndDay();
                shutter.OnClick();
                Log($"{label} can={can} tip={tip} confirm={panel.activeSelf} state={p.storeState}");
                if(panel.activeSelf) panel.SetActive(false);
            }
            Log($"dev={p.devMode} bed={bed!=null} bell={bell!=null} refuse={refuse!=null} map={map!=null}");
            if (!ValidDay(1) || p.devMode || bed==null) yield break;
            foreach(int d in skip ? new[]{33,40}:new[]{33})
            {
                StoreStation.Instance.dayCounter=d;
                Dawn();
                bed.OnClick();
                Log($"morning bed={bed.GetTooltip()} endUI={ui.IsOpen} visit={scheduled!=null} mapOpen={map?.mapPanel?.activeInHierarchy}");
                if(ui.IsOpen || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
                shutter.OnClick();
                yield return new WaitForSecondsRealtime(5);
                if(!ValidDay(d)) yield break;
                var c=q.Find(x=>x.identifier==LunSchedule.Friday);
                Log("stack="+string.Join(",",q.Select(x=>x.identifier+"/"+x.dismissable)));
                if(c==null || p.storeState!=PlayerStore.StoreState.OPEN || p.lockShutterButtonFlag!=0) yield break;
                Run(p.storeClientManager,false);
                Log("repeat count="+q.Count(x=>x.identifier==LunSchedule.Friday));
                if(skip)
                {
                    if (!p.CanEndDay()) { Log("native lock retained");yield break; }
                    shutter.OnClick();
                    Log("skip prompt="+panel.activeSelf);
                    if(panel.activeSelf) shutter.EndAndClose();
                    yield return new WaitForSecondsRealtime(5);
                    if(!ValidDay(d)) yield break;
                    Log($"closed={p.storeState} current={p.currentClientInstance!=null} queued={q.Contains(c)}");
                    if((int)p.storeState!=0) yield break;
                    if(d==33) bed.OnClick();
                    else map.Sleep();
                    yield return new WaitForSecondsRealtime(1);
                    Log("endUI="+ui.IsOpen);
                    if(!ui.IsOpen) yield break;
                    ui.OnEndDayButtonClick();
                    yield return new WaitForSecondsRealtime(10);
                    if(!Valid(t)) yield break;
                    Log("after sleep="+p.storeState);
                    if(!ValidDay(d+1) || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
                    continue;
                }

                Click("baseline");
                var landlord=StoreClientList.CreateLandlordClient();
                q.Add(landlord);
                try { Click("native landlord"); }
                finally { q.Remove(landlord); }
                c.dismissable=false;
                Click("direct queued");
                c.dismissable=true;
                var patch=new Harmony("PlotExpansion.test.shutter");
                var original=AccessTools.Method(typeof(PlayerStore),"CanEndDay");
                patch.Patch(original,postfix:new HarmonyMethod(typeof(LunScheduler),nameof(Narrow)));
                try
                {
                    StoreClient target=null;
                    block=store=>store==p && ValidDay(d) && target!=null && store.storeState==PlayerStore.StoreState.OPEN &&
                        (q.Contains(target) || p.currentClientInstance?.GetClientBlueprint()==target);
                    Click("missing");
                    target=c;
                    Click("scoped queued");
                    q.Add(landlord);
                    try
                    {
                        Click("both");
                        target=null;
                        Click("only native");
                    }
                    finally { q.Remove(landlord); }
                    foreach(int day in new[]{11,12,16,21,26,29,36,41,56,61})
                    {
                        target=new StoreClient {identifier="stub"+day,dismissable=true};
                        q.Add(target);
                        bool held=!p.CanEndDay();
                        q.Remove(target);
                        Log($"stub={day} held={held} orphanAllows={p.CanEndDay()}");
                    }
                    target=c;
                    if (!p.CanNextClient()) yield break;
                    q.Remove(c);q.Insert(0,c);
                    p.TryCallNextClient();
                    yield return new WaitForSecondsRealtime(8);
                    if (!ValidDay(d) || p.currentClientInstance?.GetClientBlueprint()!=c) yield break;
                    var originalBell=c.tryInterceptDismiss;
                    int hits=0;
                    c.tryInterceptDismiss=()=>{hits++;return originalBell();};
                    target=null;
                    Click("current baseline");
                    c.dismissable=false;
                    Click("direct current");
                    bell.OnClick();
                    refuse?.OnClick();
                    Log($"direct hits={hits} dismissable={p.IsClientDimissable()} bellLock={p.lockNextBellFlag}");
                    c.dismissable=true;
                    target=c;
                    Click("scoped current");
                    bell.OnClick();
                    yield return new WaitForSecondsRealtime(3);
                    if(!ValidDay(d)) yield break;
                    var dialog=DialogUIManager.Instance;
                    int choices=dialog.currentDialog?.choices?.Count??0;
                    Log($"scoped hits={hits} menu={choices} can={p.CanEndDay()}");
                    if(choices<2) yield break;
                    dialog.SelectChoice(choices-1);
                    yield return new WaitForSecondsRealtime(5);
                    if(!ValidDay(d)) yield break;
                    Click("after exit");
                    if(p.currentClientInstance!=null || !p.CanNextClient()) yield break;
                    target=StoreClientList.CreateSpacerClientFoodVariety();
                    q.Insert(0,target);
                    p.TryCallNextClient();
                    yield return new WaitForSecondsRealtime(6);
                    if(!ValidDay(d) || p.currentClientInstance?.GetClientBlueprint()!=target) yield break;
                    Log("stub current can="+p.CanEndDay());
                    p.DismissCurrentClient(false,true,true);
                    yield return new WaitForSecondsRealtime(4);
                    if(ValidDay(d)) Click("forced release");
                }
                finally
                {
                    block=null;
                    patch.Unpatch(original,HarmonyPatchType.Postfix,patch.Id);
                    Log("detached");
                }
            }
        }
    }
}
#endif
