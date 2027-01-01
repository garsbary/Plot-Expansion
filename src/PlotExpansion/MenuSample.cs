#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator BatterySample(SaveSessionToken t,bool white=false)
        {
            yield return new WaitForSecondsRealtime(3);
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _) || StoreStation.GetDayCounter()!=34) yield break;
            Debug.Log($"[svc] reload D34 favor={s.Favor} offered={s.OverreachOffered} history={s.OverreachHistory} armed={s.InspectionReplaceArmed} visitClear={s.Visit==null} told={s.ReportedMask} addiction={s.Addiction}");
            var p=PlayerStore.Instance;
            var table=EmporiumEntry.Instance.backInvinvElement;
            if(!s.OverreachOffered || s.OverreachHistory!=1 || !s.InspectionReplaceArmed || s.Favor!=50 ||
                s.Line!="grey" || p.devMode || p.currentClientInstance!=null || table.childItems.Count!=0 ||
                p.storeState!=PlayerStore.StoreState.MORNING) yield break;
            int day=white?36:41;
            if(white && !Change(t,v=>{ v.Line="white"; v.Addiction=0; v.ThanksPending=true; })) yield break;
            StoreStation.Instance.dayCounter=day;
            Dawn();
            StartOfDayUIManager.Instance.OnStartDayButtonClicked();
            yield return new WaitForSecondsRealtime(2);
            if(!Valid(t) || p.storeState!=PlayerStore.StoreState.MORNING) yield break;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            var q=p.storeClientManager.clientStack;
            if(!Valid(t) || scheduled?.identifier!=LunSchedule.Battery || p.currentClientInstance!=null) yield break;
            var c=scheduled;
            if(!q.Remove(c)) yield break;
            q.Insert(0,c);
            p.TryCallNextClient();
            var ui=DialogUIManager.Instance;
            bool Active()=>Valid(t) && StoreStation.GetDayCounter()==day && p.currentClientInstance?.GetClientBlueprint()==c;
            for(int i=0;i<38;i++)
            {
                yield return new WaitForSecondsRealtime(.4f);
                if(!Valid(t)) yield break;
                if(Active() && ui.currentDialog!=null) ui.OnAdvancePressed();
            }
            if(!Active()) yield break;
            var cell=DirectoryMaster.Item("energy_credit_ext");
            var wrong=DirectoryMaster.Item("energy_credit_dis");
            wrong.ModifyTag("power_source_item_energy",v=>v.SetInt(250),false);
            bool full=c.IsClientBuyingThisItem(cell);
            cell.ModifyTag("power_source_item_energy",v=>v.SetInt(42),false);
            GeneralHelper.SetItemOwned(cell,true);
            Debug.Log($"[svc] D{day} full={full} partial={c.IsClientBuyingThisItem(cell)} wrong={c.IsClientBuyingThisItem(wrong)}");
            if(!full || !c.IsClientBuyingThisItem(cell) || c.IsClientBuyingThisItem(wrong)) yield break;
            GraphUtils.TryAcceptAll(table,cell,-1);
            if(!table.childItems.Contains(cell) || !table.Expel(cell)) yield break;
            if(!service.TryCopyState(t,out var before,out _) || before.Opps[1].State!="open") yield break;
            int money=p.playerCash;
            GraphUtils.TryAcceptAll(table,cell,-1);
            yield return new WaitForSecondsRealtime(1);
            if(!Active() || !table.childItems.Contains(cell)) yield break;
            p.currentNegociatedItem=cell;
            if(!p.CanSellThisItem(cell,false)) yield break;
            p.SellItemFromTable();
            for(int i=0;i<22 && Active();i++)
            {
                yield return new WaitForSecondsRealtime(.5f);
                if(Active() && ui.currentDialog!=null) ui.OnAdvancePressed();
            }
            if(Valid(t) && service.TryCopyState(t,out var after,out _))
                Debug.Log($"[svc] D{day} withdraw={before.Opps[1].State} cash={p.playerCash-money} state={after.Opps[1].State} date={after.Opps[1].Day} favor={after.Favor} empty={p.currentClientInstance==null}");
        }

        private IEnumerator MenuSample(SaveSessionToken t,PlayerStore p)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var station=StoreStation.Instance;
            if(!Valid(t) || p.devMode || table.childItems.Count!=0) yield break;
            if(!Change(t,s=>{
                s.Phase="post"; s.Line="grey"; s.Addiction=9; s.Favor=40;
                s.Opps[0].State="open"; LunRules.CompleteOpportunity(s,1,29);
            })) yield break;
            station.dayCounter=33;
            Dawn();
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            var m=p.storeClientManager;
            var c=scheduled;
            if(!Valid(t) || c?.identifier!=LunSchedule.Friday || !m.clientStack.Remove(c)) yield break;
            m.clientStack.Insert(0,c);
            p.TryCallNextClient();
            var ui=DialogUIManager.Instance;
            bool Current()=>Valid(t) && p.currentClientInstance?.GetClientBlueprint()==c && station.dayCounter==33;
            void Note(string stage)
            {
                if(Valid(t) && service.TryCopyState(t,out var s,out _))
                    Debug.Log($"[svc] {stage} favor={s.Favor} offer={s.OverreachOffered} history={s.OverreachHistory} pending={s.InspectionReplaceArmed} used={s.Visit?.ServiceUsed} goods={table.childItems.Count}");
            }
            int step=0,quiet=0;
            bool opened=false,bell=false;
            Dialogue previous=null;
            int[] expected={3,3,3,2,2,3,2,2,2};
            int[] select={0,1,0,0,1,0,0,0,1};
            for(int i=0;i<310;i++)
            {
                yield return new WaitForSecondsRealtime(.45f);
                if(!Valid(t) || station.dayCounter!=33) yield break;
                if(!Current()) continue;
                var dialog=ui.currentDialog;
                if(dialog==null)
                {
                    if(opened && !bell && ++quiet>=6)
                    {
                        bell=true;
                        Resources.FindObjectsOfTypeAll<StoreBell>().First(x=>x.gameObject.scene.isLoaded).OnClick();
                    }
                    continue;
                }
                opened=true; quiet=0;
                if(dialog!=previous)
                {
                    previous=dialog;
                    Note("title="+dialog.title+" node="+dialog.plainText+" choices="+(dialog.choices?.Count??0));
                }
                if(dialog.choices?.Count>0)
                {
                    if(step>=expected.Length || dialog.choices.Count!=expected[step]) { Note("unexpected "+step); yield break; }
                    yield return new WaitForSecondsRealtime(1);
                    if(!Current() || ui.currentDialog!=dialog) yield break;
                    if(step==7)
                    {
                        if(table.childItems.Count!=0) yield break;
                        var item=DirectoryMaster.Item("pink_injector");
                        GeneralHelper.SetItemOwned(item,true);
                        GraphUtils.TryAcceptAll(table,item,-1);
                        if(!table.childItems.Contains(item)) yield break;
                    }
                    Note("select="+step);
                    ui.SelectChoice(select[step]);
                    step++;
                    if(step==expected.Length) break;
                }
                else ui.OnAdvancePressed();
            }
            for(int i=0;i<16 && Current();i++)
            {
                yield return new WaitForSecondsRealtime(.5f);
                if(Current() && ui.currentDialog!=null && !(ui.currentDialog.choices?.Count>0)) ui.OnAdvancePressed();
            }
            Note("end empty="+(p.currentClientInstance==null));
        }
    }
}
#endif
