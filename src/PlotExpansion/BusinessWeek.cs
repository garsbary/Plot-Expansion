#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        // Two branches from the same native morning save. Never skip a blocked shutter.
        private IEnumerator BusinessWeek(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(3);
            var p=PlayerStore.Instance;
            var station=StoreStation.Instance;
            var ui=DialogUIManager.Instance;
            var shutter=StoreShutterButton.Instance;
            bool sale=scenario=="businessSale";
            bool resume=station.dayCounter==57 || station.dayCounter==58;
            bool Safe()=>Valid(t) && !p.endlessMode && !p.devMode && !HealthData.IsSentinel() && p.playerCash>=220;
            void Note(string stage)
            {
                if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) return;
                Debug.Log($"[biz] D{station.dayCounter} {stage} store={p.storeState} peace={s.Peace}/{s.PeaceDays} riot={station.storeEventManager.IsEventActive("ll_riot")} gate={p.CanEndDay()} sixth={s.Opps[5].State} last={s.LastOpening} told={s.ReportedMask} visitor={p.currentClientInstance?.GetClientBlueprint()?.identifier}");
            }
            if(!Safe() || !service.TryCopyState(t,out var start,out _) || p.currentClientInstance!=null ||
               start.Peace!=(resume?"request":"idle") || (!resume && station.dayCounter!=1) ||
               start.PeaceDays!=(station.dayCounter==58?1:0)) yield break;
            if(!resume) station.dayCounter=51;
            for(int d=station.dayCounter;d<=61;d++)
            {
                Note("morning");
                if(!Safe() || station.dayCounter!=d || p.storeState!=PlayerStore.StoreState.MORNING ||
                   p.currentClientInstance!=null) yield break;
                if(d>51) StartOfDayUIManager.Instance.OnStartDayButtonClicked();
                yield return new WaitForSecondsRealtime(1);
                if(!Safe() || station.dayCounter!=d) yield break;
                if((d>=56 && d<=59) || d==61)
                {
                    shutter.OnClick();
                    yield return new WaitForSecondsRealtime(5);
                    if(!Safe() || p.storeState!=PlayerStore.StoreState.OPEN) yield break;
                    var q=p.storeClientManager.clientStack;
                    Note($"opened queue={q.Count} important={q.Count(x=>!x.dismissable)}");
                    if(d==56 || d==61 || (sale && d==58))
                    {
                        var id=d==56?LunSchedule.Emergency:sale?LunSchedule.Patrol:LunSchedule.Friday;
                        var c=d==58?StoreClientList.CreateMercBuyer():q.SingleOrDefault(x=>x.identifier==id);
                        if(c==null) { Note("absent"); yield break; }
                        if(d==58) c.OverrideBudget(200);
                        else q.Remove(c);
                        q.Insert(0,c);
                        if(!p.CanNextClient()) { Note("blocked"); yield break; }
                        p.TryCallNextClient();
                        bool arrived=false,bell=false,leave=false;
                        for(int i=0;i<110;i++)
                        {
                            yield return new WaitForSecondsRealtime(.4f);
                            if(!Safe() || station.dayCounter!=d) yield break;
                            if(p.currentClientInstance==null && arrived) break;
                            if(p.currentClientInstance?.GetClientBlueprint()!=c) continue;
                            if(!arrived) Note("arrived");
                            arrived=true;
                            if(ui.currentDialog?.choices?.Count>=2 && bell && !leave && d==61)
                            {
                                leave=true;
                                ui.SelectChoice(ui.currentDialog.choices.Count-1);
                            }
                            else if(ui.currentDialog!=null && !(ui.currentDialog.choices?.Count>0)) ui.OnAdvancePressed();
                            else if(!bell && d==58 && i>10)
                            {
                                var table=EmporiumEntry.Instance.backInvinvElement;
                                if(table.childItems.Count!=0) yield break;
                                var x=DirectoryMaster.Item("small_pistol_ammo");
                                GeneralHelper.SetItemOwned(x,true);
                                GraphUtils.TryAcceptAll(table,x,-1);
                                if(!table.childItems.Contains(x)) yield break;
                                p.currentNegociatedItem=x;
                                if(!p.CanSellThisItem(x,false)) { Note("refused"); yield break; }
                                int cash=p.playerCash, budget=c.GetBudget();
                                p.SellItemFromTable();
                                Note($"ammo cash={p.playerCash-cash} debit={budget-c.GetBudget()} removed={!table.childItems.Contains(x)}");
                                if(p.playerCash<=cash || table.childItems.Contains(x)) yield break;
                                bell=true;
                            }
                            else if((d==58 && bell && !leave) || (d==61 && !sale && !bell &&
                                service.TryCopyState(t,out var state,out _) && state.Visit?.Phase=="buy"))
                            {
                                if(d==58) leave=true;
                                bell=true;
                                Resources.FindObjectsOfTypeAll<StoreBell>().First(x=>x.gameObject.scene.isLoaded).OnClick();
                                Note("bell");
                            }
                        }
                        yield return new WaitForSecondsRealtime(3);
                        Note("after");
                        if(!arrived || !Safe() || p.currentClientInstance!=null || d==61) yield break;
                    }
                    if(!p.CanEndDay())
                    {
                        Note("blocked-close");
                        for(int i=0;i<180 && Safe() && station.dayCounter==d && !p.CanEndDay();i++)
                            yield return new WaitForSecondsRealtime(1);
                        if(!Safe() || station.dayCounter!=d || p.storeState!=PlayerStore.StoreState.OPEN ||
                           !p.CanEndDay() || p.currentClientInstance!=null) yield break;
                        Note("released");
                    }
                    shutter.OnClick();
                    if(StoreUIManager.Instance.closeShutterConfirmationPanel.activeSelf) shutter.EndAndClose();
                    yield return new WaitForSecondsRealtime(5);
                    Note("closed");
                    if(!Safe() || (int)p.storeState!=0) yield break;
                }
                if(!Safe() || p.currentClientInstance!=null || station.dayCounter!=d) yield break;
                MapUIManager.Instance.Sleep();
                yield return new WaitForSecondsRealtime(1);
                if(!Safe() || !EndOfDayUIManager.Instance.IsOpen) yield break;
                EndOfDayUIManager.Instance.OnEndDayButtonClick();
                yield return new WaitForSecondsRealtime(6);
            }
        }
    }
}
#endif
