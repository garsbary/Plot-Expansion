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
