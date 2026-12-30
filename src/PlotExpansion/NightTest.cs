#if P0_BATCH
using System.Collections;
using System.Reflection;
using UnityEngine;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator MerchantSample(SaveSessionToken t,PlayerStore p)
        {
            // Factory only. Never activate, deliver, expire or edit a request.
            var r=StoreRequestList.LunRetirementParty();
            Record($"factory={r.id} item={r.requiredItem} n={r.requiredItemCount} days={r.duration} pay={r.creditReward} rep={r.reputationReward} active={p.storeRequests.Contains(r)} seen={p.seenRequest.Contains(r.id)}");
            bool lower = scenario=="chemist";
            var sample=DirectoryMaster.Item("dream_dust");
            Record($"dust grade={sample.GetTagReadonly("CONTRABAND_LEVEL").GetString()} serious={ContrabandHelper.IsSeriousContraband(sample)}");
            sample.Destroy();
            StoreStation.Instance.dayCounter=lower?9:13;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if (!Valid(t) || !p.CanNextClient()) yield break;
            var q=p.storeClientManager.clientStack;
            var c=q.Find(x=>x.identifier==(lower?"lowerLevelChemist":"shadyPharma"));
            Record("native seller="+(c!=null)+" story="+p.enableStoryClient);
            if (c==null)
            {
                c=lower?StoreClientList.CreateLowerLevelChemist(true):StoreClientList.CreateShadyPharmacist();
                Record("factory fallback");
            }
            q.Remove(c);
            q.Insert(0,c);
            p.TryCallNextClient();
            yield return new WaitForSecondsRealtime(11);
            if (!Valid(t) || p.currentClientInstance?.GetClientBlueprint()!=c) yield break;
            Record($"seller arrestable={c.arrestable} serious={c.IsSellingContraband()} wanted={c.isWanted} intercept={c.tryInterceptReport!=null}");
            foreach(var item in EmporiumEntry.Instance.GetAllNonOwnedItem())
                Record($"goods={item.identifier} grade={item.GetTagReadonly("CONTRABAND_LEVEL").GetString()}");
        }

        private IEnumerator NightTest(SaveSessionToken t, PlayerStore p, bool bell)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var m=p.storeClientManager;
            if (table.childItems.Count!=0) yield break;
            StoreStation.Instance.dayCounter=29;
            Dawn();
            Change(t,s=>{ s.ThanksPending=true; if(bell){s.Line="grey";s.Addiction=2;} });
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            bool Call(string id)
            {
                if (!Valid(t) || !p.CanNextClient()) return false;
                var next=m.clientStack.Find(x=>x.identifier==id);
                if (next==null) return false;
                m.clientStack.Remove(next);
                m.clientStack.Insert(0,next);
                p.TryCallNextClient();
                return true;
            }
            if (!Call(LunSchedule.Night)) { Record("night absent"); yield break; }
            yield return new WaitForSecondsRealtime(12);
            var c=p.currentClientInstance?.GetClientBlueprint();
            bool Current()=>Valid(t) && c!=null && p.currentClientInstance?.GetClientBlueprint()==c;
            if (!Current() || c.identifier!=LunSchedule.Night) yield break;
            var wrong=DirectoryMaster.Item("bandage_item");
            var item=DirectoryMaster.Item("caffeine_pill");
            GeneralHelper.SetItemOwned(wrong,true);
            GeneralHelper.SetItemOwned(item,true);
            GraphUtils.TryAcceptAll(table,wrong,-1);
            yield return new WaitForSecondsRealtime(3);
            if(!Current()) yield break;
            Record($"night wrong={c.IsClientBuyingThisItem(wrong)} target={c.IsClientBuyingThisItem(item)} budget={c.GetBudget()}");
            if (bell)
            {
                if (!table.Expel(wrong)) yield break;
                wrong.Destroy();
                p.TryPlayerDismissCurrentClient(false);
                p.TryPlayerDismissCurrentClient(false);
            }
            else
            {
                GraphUtils.TryAcceptAll(table,item,-1);
                yield return new WaitForSecondsRealtime(2);
                if(!Current() || !table.childItems.Contains(item) || !table.childItems.Contains(wrong)) yield break;
                p.currentNegociatedItem=item;
                if(!p.CanSellThisItem(item,false)) { Record("cannot sell"); yield break; }
                p.SellItemFromTable();
                c.onItemBought(item,10);
                Record($"mixed remains={table.childItems.Contains(item)}/{table.childItems.Contains(wrong)} repeatAllowed={c.IsClientBuyingThisItem(item)} budget={c.GetBudget()}");
                if (table.Expel(wrong)) wrong.Destroy();
                p.TryPlayerDismissCurrentClient(false);
            }
            yield return new WaitForSecondsRealtime(6);
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) yield break;
            Record($"night gone={p.currentClientInstance==null} opp={s.Opps[0].State} thanks={s.ThanksPending} rank={s.Rank}");
            if (p.currentClientInstance!=null || table.childItems.Count!=0) yield break;
            StoreStation.Instance.dayCounter=33;
            Run(m,false);
            void Add(int id) => Change(t,x=>{ x.Opps[id-1].State="open"; LunRules.CompleteOpportunity(x,id,33); });
            if (!bell) { Add(4); Add(5); }
            if(!Call(LunSchedule.Friday)) { Record("friday absent"); yield break; }
            yield return new WaitForSecondsRealtime(4);
            if(!Valid(t) || p.currentClientInstance?.GetClientBlueprint()?.identifier!=LunSchedule.Friday) yield break;
            var helper=typeof(PlayerStore).Assembly.GetType("AutosaveHelper");
            var block=helper?.GetMethod("GetManualSaveBlockReason",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.Invoke(null,null);
            Record("save guard="+block);
            if (!bell) Add(3);
            yield return new WaitForSecondsRealtime(25);
            if (!Valid(t) || !service.TryCopyState(t,out var end,out _)) yield break;
            Record($"rank={end.Rank} frozen={end.Visit?.RankAtArrival} phase={end.Visit?.Phase} reported={end.ReportedMask} review={end.RoutineReview?.ScheduledDay} thanks={end.ThanksPending}");
            if (end.Visit?.Phase!="buy") yield break;
            p.TryPlayerDismissCurrentClient(false);
            yield return new WaitForSecondsRealtime(4);
            if (!Valid(t)) yield break;
            var ui=DialogUIManager.Instance;
            int n=ui.currentDialog?.choices?.Count??0;
            Record("menu="+n);
            if (n>=2) ui.SelectChoice(n-1);
        }
    }
}
#endif
