#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator InterruptSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(3);
            var p=PlayerStore.Instance;
            var station=StoreStation.Instance;
            var ui=DialogUIManager.Instance;
            var shutter=StoreShutterButton.Instance;
            var m=p.storeClientManager;
            var q=m.clientStack;
            if(!Valid(t) || p.devMode || p.currentClientInstance!=null || p.storeState!=PlayerStore.StoreState.MORNING ||
                !service.TryCopyState(t,out var load,out _) || load.Peace!="skipped") yield break;
            void Log(string stage)
            {
                if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) return;
                Debug.Log($"[cut] D{station.dayCounter} {stage} rank={s.Rank} favor={s.Favor} paid={FridayReport.Done(s)} told={s.ReportedMask} review={s.RoutineReview?.ScheduledDay??0} last={s.LastOpening} weak={s.LowPotencyFeedbackPending} gate={p.CanEndDay()} manual={AutosaveHelper.GetManualSaveBlockReason()??"free"} auto={AutosaveHelper.GetBlockReason()??"free"}");
            }
            Log("load");
            bool first=station.dayCounter==59;
            if(first)
            {
                if(load.Rank!=0 || load.Favor!=0 || load.LastOpening!=0) yield break;
                if(!Change(t,s=>{
                    for(int i=0;i<2;i++) {s.Opps[i].State="done";s.Opps[i].Day=i==0?29:36;}
                    s.Rank=2; s.ReportedMask=3; s.Favor=40;
                    s.LowPotencyFeedbackPending=true;
                    s.Opps[2].State="open";
                    LunRules.CompleteOpportunity(s,3,54);
                    PromotionWindow.Record(s,4,57);
                })) yield break;
            }
            else if(station.dayCounter==62)
            {
                if(load.Rank!=4 || load.Favor!=80 || load.ReportedMask!=3 || load.LastOpening!=61 ||
                   load.Opps[4].State!="locked") yield break;
                if(!Change(t,s=>PromotionWindow.Record(s,5,63))) yield break;
            }
            else if(station.dayCounter!=69 || load.Rank!=4 || load.Favor!=80 || load.ReportedMask!=15 ||
                load.LastOpening!=68 || load.Opps[4].State!="earned" || load.Opps[4].Day!=63) yield break;
            int? legacyReviewDay=load.RoutineReview?.ScheduledDay;
            // Load the native save from the previous process before advancing to another Friday.
            foreach(int day in new[]{first?61:station.dayCounter==62?68:75})
            {
                if(!Valid(t) || p.currentClientInstance!=null) yield break;
                station.dayCounter=day;
                Dawn();
                shutter.OnClick();
                yield return new WaitForSecondsRealtime(5);
                if(!Valid(t) || p.storeState!=PlayerStore.StoreState.OPEN) yield break;
                Generate(m);
                var lun=q.SingleOrDefault(c=>c.identifier==LunSchedule.Friday);
                if(lun==null || !p.CanNextClient()) { Log("not-ready"); yield break; }
                var landlord=StoreClientList.CreateLandlordClient();
                q.Insert(0,landlord);
                Log("landlord-first nativeDismissable="+landlord.dismissable);
                q.Remove(lun); q.Insert(0,lun);
                Log("lun-first count="+q.Count(c=>c.identifier==LunSchedule.Friday));
                p.TryCallNextClient();
                bool arrived=false,forced=false,bell=false,leave=false;
                Dialogue seen=null;
                int openingIndex=-1;
                int afterRankAnnouncement=-1;
                for(int i=0;i<130;i++)
                {
                    yield return new WaitForSecondsRealtime(.35f);
                    if(!Valid(t) || station.dayCounter!=day || !service.TryCopyState(t,out var s,out _)) yield break;
                    if(p.currentClientInstance==null && (forced || leave)) break;
                    if(p.currentClientInstance?.GetClientBlueprint()!=lun) continue;
                    if(ui.currentDialog!=null && ui.currentDialog!=seen)
                    {
                        seen=ui.currentDialog;
                        int index=0;
                        var cursor=lun.mainDialogue;
                        while(cursor!=null && cursor!=seen && index<80) { cursor=cursor.nextDialogue; index++; }
                        openingIndex=cursor==seen?index:-1;
                        if(openingIndex>=0) Log("opening-index="+index);
                    }
                    if(!arrived && s.LastOpening==day)
                    {
                        Log("paid");
                        arrived=true;
                        if(day==61)
                        {
                            var report=new FridayReport(s,day);
                            afterRankAnnouncement=0;
                            foreach(string id in report.Lines())
                            {
                                afterRankAnnouncement+=FridayText.Resolve(id,report.Rank).Length;
                                if(id.StartsWith("[LEN-FRI-RANK-",System.StringComparison.Ordinal)) break;
                            }
                        }
                    }
                    if(arrived && !forced && ((day==61 && afterRankAnnouncement>=0 && openingIndex==afterRankAnnouncement && s.ReportedMask==3) ||
                        (day==68 && s.ReportedMask==15)))
                    {
                        Log(day==61?"first-intro":"warning");
                        forced=true;
                        p.DismissCurrentClient(false,true,true);
                        continue;
                    }
                    if(!bell && s.Visit?.Phase=="buy")
                    {
                        Log("buy");
                        Resources.FindObjectsOfTypeAll<StoreBell>().First(x=>x.gameObject.scene.isLoaded).OnClick();
                        bell=true;
                    }
                    else if(!leave && bell && ui.currentDialog?.choices?.Count>=2)
                    {
                        Log("menu");
                        ui.SelectChoice(ui.currentDialog.choices.Count-1);
                        leave=true;
                    }
                    else if(ui.currentDialog!=null && !(ui.currentDialog.choices?.Count>0)) ui.OnAdvancePressed();
                }
                yield return new WaitForSecondsRealtime(3);
                if(!Valid(t) || p.currentClientInstance!=null) yield break;
                Log("lun-gone landlord="+q.Contains(landlord));
                q.Remove(landlord);
                Generate(m);
                Log("released duplicate="+q.Contains(lun));
                if(!p.CanEndDay() || !service.TryCopyState(t,out var result,out _) ||
                   result.LastOpening!=day || result.ReportedMask!=(day==61?3:day==68?15:31) ||
                   result.Favor!=(day==75?100:80) || result.Rank!=(day==75?5:4) ||
                   result.RoutineReview?.ScheduledDay!=legacyReviewDay || result.Visit!=null) yield break;
                shutter.OnClick();
                if(StoreUIManager.Instance.closeShutterConfirmationPanel.activeSelf) shutter.EndAndClose();
                yield return new WaitForSecondsRealtime(5);
                if(!Valid(t) || (int)p.storeState!=0 || HealthData.IsSentinel() || p.playerCash<300) yield break;
                Log("closed");
                MapUIManager.Instance.Sleep();
                yield return new WaitForSecondsRealtime(1);
                if(!Valid(t) || !EndOfDayUIManager.Instance.IsOpen) yield break;
                EndOfDayUIManager.Instance.OnEndDayButtonClick();
                yield return new WaitForSecondsRealtime(7);
                Log("slept");
            }
        }
    }
}
#endif
