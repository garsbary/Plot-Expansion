#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private void Snapshot104(SaveSessionToken token,string phase)
        {
            if(Valid(token) && service.TryCopyState(token,out var s,out _))
                Debug.Log($"[104] {phase} day={StoreStation.GetDayCounter()} peace={s.Peace}/{s.PeaceDays} third={s.Opps[2].State} report={s.Opps[3].State} rank={s.Rank} favor={s.Favor} thanks={s.ThanksPending} low={s.LowPotencyFeedbackPending} paid={FridayReport.Done(s)} told={s.ReportedMask} last={s.LastOpening} patrol={s.PatrolDay}");
        }

        private void WindowSample(SaveSessionToken t,PlayerStore p)
        {
            if(p.devMode || active!=this || p.currentClientInstance!=null) return;
            var station=StoreStation.Instance;
            station.dayCounter=54;
            Dawn();
            if(!Change(t,s=>{
                PromotionWindow.Open(s,54).Confirm(s);
                s.Opps[2].State="open";
                s.Favor+=10;
                LunRules.CompleteOpportunity(s,3,54);
                PromotionWindow.Record(s,4,54);
                s.ThanksPending=true;
                s.LowPotencyFeedbackPending=true;
            })) return;
            Snapshot104(t,"fixture");
            station.dayCounter=56;
            Dawn();
            var m=p.storeClientManager;
            Generate(m);
            var c=m.clientStack.SingleOrDefault(x=>x.identifier==LunSchedule.Emergency);
            if(c==null || !m.clientStack.Remove(c)) return;
            p.currentClientInstance=StoreClientInstance.CreateClientInstance(c);
            try
            {
                var tail=c.mainDialogue;
                while(tail.nextDialogue!=null) tail=tail.nextDialogue;
                tail.endAction();
                tail.endAction();
            }
            finally { p.currentClientInstance=null; }
            Snapshot104(t,"request-tail");
            Close();
            foreach(int day in new[]{57,58,59})
            {
                station.dayCounter=day;
                Dawn();
                if(day==58)
                {
                    var buyer=StoreClientList.CreateTouristWeaponSouvenirBuyer();
                    buyer.OverrideBudget(200);
                    p.currentClientInstance=StoreClientInstance.CreateClientInstance(buyer);
                    try
                    {
                        var item=DirectoryMaster.Item("small_pistol_ammo");
                        GeneralHelper.SetItemOwned(item,true);
                        int cash=p.playerCash;
                        p.SellItem(item);
                        Debug.Log("[104] ammo delta="+(p.playerCash-cash));
                    }
                    finally { p.currentClientInstance=null; }
                }
                Close();
                Close();
                Snapshot104(t,"close");
            }
            station.dayCounter=60;
            Dawn();
            p.SaveGame();
            Snapshot104(t,"saved");
        }

        // Never invoke OnCustomerReported, a native reward, or arrest. Only generated items.
        private IEnumerator ReportSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(2);
            var p=PlayerStore.Instance;
            var shop=EmporiumEntry.Instance;
            var table=shop.backInvinvElement;
            if(!Valid(t) || p.currentClientInstance!=null || table.childItems.Count!=0 ||
                shop.GetAllNonOwnedItem().Count!=0 || !service.TryCopyState(t,out var before,out _)) yield break;
            Debug.Log($"[seller] reload={before.Peace} planned={before.RiotPlanned} day={before.LastExposureTickDay}");
            var clients=new[]{StoreClientList.CreateWaterSeller(),StoreClientList.CreateThief(),
                StoreClientList.CreatePettyThief(),StoreClientList.CreateShadyPharmacist(),
                StoreClientList.CreateTouristWeaponSouvenirBuyer()};
            foreach(var c in clients)
            {
                if(!Valid(t) || p.currentClientInstance!=null) yield break;
                p.currentClientInstance=StoreClientInstance.CreateClientInstance(c);
                try
                {
                    Debug.Log($"[seller] id={c.identifier} selling={c.IsClientSelling()} reportable={c.CanReport()} intercept={c.tryInterceptReport!=null} base={c.IsSellingContraband()}");
                    if(c.IsSellingContraband()) continue;
                    foreach(string grade in new[]{"STOLEN","LOW","MID","HIGH","CRITICAL"})
                    {
                        var x=DirectoryMaster.Item(grade=="STOLEN"?"bandage_item":"dream_dust");
                        try
                        {
                            if(grade=="STOLEN") StolenHelper.InitStolenItem(x,10);
                            else x.ModifyTag("CONTRABAND_LEVEL",tag=>tag.SetString("CONTRABAND_LEVEL_"+grade),true);
                            GeneralHelper.SetItemOwned(x,false);
                            GraphUtils.TryAcceptAll(table,x,-1);
                            if(!table.childItems.Contains(x)) yield break;
                            System.Action noop=()=>{};
                            c.reported=false;
                            bool failed=TrackReward(p,c,noop)!=noop;
                            c.reported=true;
                            var wrapped=TrackReward(p,c,noop);
                            Debug.Log($"[seller] {c.identifier} {grade} stolen={c.IsSellingStolen()} contraband={c.IsSellingContraband()} failedWrapped={failed} successWrapped={wrapped!=noop}");
                            if(grade=="MID" && c==clients[0])
                            {
                                c.isWanted=true;
                                bool wanted=TrackReward(p,c,noop)!=noop;
                                c.isWanted=false;
                                wrapped(); wrapped();
                                if(service.TryCopyState(t,out var after,out _))
                                    Debug.Log($"[seller] wantedGate={wanted} duplicate={after.Opps[3].State}/{after.Opps[3].Day} favor={after.Favor} rank={after.Rank}");
                            }
                        }
                        finally { x.Destroy(); }
                    }
                }
                finally { p.currentClientInstance=null; }
            }
        }

        // Single setup jump. The native night UI owns subsequent day changes and saves.
        private IEnumerator RolloverSample(SaveSessionToken t,PlayerStore p)
        {
            if(p.devMode || HealthData.IsSentinel() || p.playerCash<400 || !Valid(t)) yield break;
            StoreStation.Instance.dayCounter=51;
            for(int day=51;day<=59;day++)
            {
                if(!Valid(t) || StoreStation.GetDayCounter()!=day || p.currentClientInstance!=null ||
                   !service.TryCopyState(t,out var s,out _)) yield break;
                var events=StoreStation.Instance.storeEventManager;
                Debug.Log($"[roll] day={day} plan={s.RiotPlanned} active={events.IsEventActive("ll_riot")} future={events.futurEvents.Count} lock={StoreStation.Instance.IsStationOnLockdown()} peace={s.Peace} store={p.storeState} cash={p.playerCash}");
                if(day==59 || p.playerCash<300 || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
                if(day>51) StartOfDayUIManager.Instance.OnStartDayButtonClicked();
                yield return new WaitForSecondsRealtime(1);
                if(!Valid(t) || p.currentClientInstance!=null || StoreStation.GetDayCounter()!=day) yield break;
                MapUIManager.Instance.Sleep();
                yield return new WaitForSecondsRealtime(1);
                if(!Valid(t) || !EndOfDayUIManager.Instance.IsOpen) yield break;
                EndOfDayUIManager.Instance.OnEndDayButtonClick();
                yield return new WaitForSecondsRealtime(6);
            }
        }

        // Dedicated legacy D60 failure save. No inventory, payment or penalty writes.
        private IEnumerator FridaySample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(2);
            var p=PlayerStore.Instance;
            if(!Valid(t) || p.devMode || p.currentClientInstance!=null ||
                !service.TryCopyState(t,out var start,out _) || start.Peace!="failed") yield break;
            Snapshot104(t,"legacy");
            var m=p.storeClientManager;
            foreach(int day in new[]{61,68,75})
            {
                if(!Valid(t) || p.currentClientInstance!=null) yield break;
                if(day==68) Change(t,x=>PromotionWindow.Record(x,5,63));
                StoreStation.Instance.dayCounter=day;
                Dawn();
                if(day==61) StoreShutterButton.Instance.OnClick();
                else Generate(m);
                yield return new WaitForSecondsRealtime(4);
                if(!Valid(t)) yield break;
                var q=m.clientStack;
                var c=q.SingleOrDefault(x=>x.identifier==(day==61?LunSchedule.Patrol:LunSchedule.Friday));
                Debug.Log($"[112] day={day} queued={c!=null} gate={p.CanEndDay()} others={q.Count-1}");
                if(c==null || !p.CanNextClient() || !q.Remove(c)) yield break;
                q.Insert(0,c);
                p.TryCallNextClient();
                var ui=DialogUIManager.Instance;
                bool bell=false,leave=false;
                for(int i=0;i<110;i++)
                {
                    yield return new WaitForSecondsRealtime(.45f);
                    if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) yield break;
                    if(p.currentClientInstance==null && i>5) break;
                    if(p.currentClientInstance?.GetClientBlueprint()!=c) continue;
                    if(!bell && s.Visit?.Phase=="buy")
                    {
                        bell=true;
                        Snapshot104(t,"buy");
                        p.TryPlayerDismissCurrentClient(false);
                    }
                    else if(ui.currentDialog?.choices?.Count>=2 && bell && !leave)
                    {
                        leave=true;
                        ui.SelectChoice(ui.currentDialog.choices.Count-1);
                    }
                    else if(ui.currentDialog!=null && !(ui.currentDialog.choices?.Count>0)) ui.OnAdvancePressed();
                }
                Snapshot104(t,"after");
                Debug.Log($"[112] day={day} bell={bell} leave={leave} released={p.CanEndDay()} next={p.CanNextClient()}");
            }
        }

        private IEnumerator PatrolSample(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(2);
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _) || s.Peace!="failed") yield break;
            Snapshot104(t,"restart");
            var p=PlayerStore.Instance;
            StoreStation.Instance.dayCounter=61;
            Dawn();
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if(!Valid(t)) yield break;
            var q=p.storeClientManager.clientStack;
            var c=q.SingleOrDefault(x=>x.identifier==LunSchedule.Patrol);
            if(c==null) yield break;
            Debug.Log($"[104] queued end={p.CanEndDay()} tip={StoreShutterButton.Instance.GetTooltip()} normal={q.Count(x=>x.identifier==LunSchedule.Friday)} others={q.Count-1}");
            yield return new WaitForSecondsRealtime(40);
            if(!Valid(t) || !p.CanNextClient() || !q.Remove(c)) yield break;
            q.Insert(0,c);
            p.TryCallNextClient();
            yield return new WaitForSecondsRealtime(12);
            if(!Valid(t)) yield break;
            Snapshot104(t,"after");
            Debug.Log($"[104] released={p.CanEndDay()} current={p.currentClientInstance!=null} next={p.CanNextClient()}");
            if(p.currentClientInstance!=null || !service.TryCopyState(t,out s,out _) || s.Peace!="patrolled") yield break;
            StoreStation.Instance.dayCounter=68;
            Dawn();
            Generate(p.storeClientManager);
            var normal=q.SingleOrDefault(x=>x.identifier==LunSchedule.Friday);
            if(normal==null) yield break;
            var report=Arrive(normal,t,68);
            Debug.Log($"[104] D68 batch={report?.Batch} warn={report?.Warn} rank={report?.Rank}");
            Snapshot104(t,"D68");
        }
    }
}
#endif
