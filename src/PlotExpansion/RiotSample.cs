#if P0_BATCH
using System.Linq;
using HarmonyLib;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private static StoreRequest observed;
        private static int payouts;
        private static void Rewarded(StoreRequest __instance)
        {
            if(ReferenceEquals(__instance,observed)) payouts++;
        }

        private static void Delivery(PlayerStore p)
        {
            var r=StoreRequestList.LunRetirementParty();
            var shop=EmporiumEntry.Instance;
            var table=shop.backInvinvElement;
            var cash=p.playerCash;
            if(p.seenRequest.Contains(r.id) || p.storeRequests.Any(x=>x.id==r.id) ||
               table.childItems.Count!=0 || shop.GetAllOwnedItems(false,true).Any(r.CanThisItemFillRequest)) return;
            var meat=DirectoryMaster.Item("raw_meat");
            GeneralHelper.SetItemOwned(meat,true);
            GraphUtils.TryAcceptAll(table,meat,-1);
            var candidates=shop.GetAllOwnedItems(false,true).Where(r.CanThisItemFillRequest).ToArray();
            Debug.Log($"[riot] candidates={candidates.Length} table={table.childItems.Contains(meat)}");
            if(candidates.Length!=1 || candidates[0]!=meat || !r.CanFillRequest()) return;
            var patch=new Harmony("PlotExpansion.test.delivery");
            var method=AccessTools.Method(typeof(StoreRequest),"DispenseReward");
            patch.Patch(method,postfix:new HarmonyMethod(typeof(LunScheduler),nameof(Rewarded)));
            try
            {
                var s=new LunState {Line="white",Phase="post"};
                s.Opps[4].State="open";
                var frozen=new FridayReport(s,61);
                frozen.Freeze(s);
                observed=r;
                payouts=0;
                p.storeRequests.Add(r);
                r.FillRequest();
                Debug.Log($"[riot] reward={payouts} active={p.storeRequests.Contains(r)} seen={p.seenRequest.Contains(r.id)} cashDelta={p.playerCash-cash} remains={table.childItems.Contains(meat)}");
                if(payouts!=1 || p.storeRequests.Contains(r) || table.childItems.Contains(meat)) return;
                bool first=LunRules.CompleteOpportunity(s,5,61);
                bool repeat=LunRules.CompleteOpportunity(s,5,61);
                var before=new FridayReport(s,61);
                Debug.Log($"[riot] first={first} repeat={repeat} before={before.Batch} after={frozen.Batch} confirmed={frozen.Confirm(s)} next={new FridayReport(s,68).Batch}");
            }
            finally
            {
                observed=null;
                patch.Unpatch(method,HarmonyPatchType.Postfix,patch.Id);
            }
        }

        private static void RiotSample(PlayerStore p)
        {
            if(p.devMode) return;
            var station=StoreStation.Instance;
            var old=station.storeEventManager;
            var ops=station.storeOperationManager;
            var m=new StoreEventManager();
            var target=OperationListLL.Riot();
            var items=new[]{"revolver","small_pistol_ammo","silencer","cat_bar"}.Select(id=>DirectoryMaster.Item(id)).Where(x=>x!=null).ToArray();
            Debug.Log($"[riot] duration={target.duration} cooldown={target.cooldown} old={old.GetActiveEvents().Count}/{old.futurEvents.Count}");
            try
            {
                station.storeEventManager=m;
                station.dayCounter=52;
                if(station.IsStationOnLockdown() || m.IsEventOnCooldown(target.identifier)) return;
                target.duration=3;
                m.QueueFuturEvent(target,4,true);
                for(int d=52;d<=59;d++)
                {
                    station.dayCounter=d;
                    if(d>52) { m.HandleFuturEvent(); m.UpdateTracker(); }
                    var active=m.GetActiveEvents();
                    if(active.Any(x=>x!=target)) return;
                    foreach(var x in active) x.OnDayStart();
                    var prices=string.Join(" ",items.Select(x=>$"{x.identifier}={x.GetCurrentValue(false,false,false)}/{x.GetCurrentValue(false,false,true)}"));
                    Debug.Log($"[riot] D{d} queued={m.futurEvents.Count} same={active.Contains(target)} duration={target.duration} cool={m.IsEventOnCooldown(target.identifier)} unrest={ops.lowerLevelUnrest} rev={ops.revPower} {prices}");
                    m.OnDayEnd();
                }
            }
            finally { station.storeEventManager=old; station.dayCounter=1; }
            Delivery(p);
        }

        private static PeaceLab peace;
        private static void Sold(GameItem __0)
        {
            bool weapon=__0.IsGameItemType("WEAPON"), ammo=__0.IsGameItemType("AMMUNITION");
            bool marked=peace.Sale(StoreStation.GetDayCounter(),true,weapon,ammo,false);
            Debug.Log($"[riot] sold={__0.identifier} weapon={weapon} ammo={ammo} marked={marked}");
        }

        private System.Collections.IEnumerator Queue56(SaveSessionToken token,PlayerStore p)
        {
            if(p.devMode) yield break;
            RiotSample(p);
            if(!Valid(token) || p.currentClientInstance!=null) yield break;
            var station=StoreStation.Instance;
            var patch=new Harmony("PlotExpansion.test.sold");
            var method=AccessTools.Method(typeof(PlayerStore),"SellItem");
            peace=new PeaceLab { Requested=true };
            patch.Patch(method,postfix:new HarmonyMethod(typeof(LunScheduler),nameof(Sold)));
            try
            {
                var buyer=StoreClientList.CreateTouristWeaponSouvenirBuyer();
                buyer.OverrideBudget(2000);
                p.currentClientInstance=StoreClientInstance.CreateClientInstance(buyer);
                foreach(int day in new[]{56,57,58,59})
                {
                    station.dayCounter=day;
                    var item=DirectoryMaster.Item(day==57?"silencer":day==58?"small_pistol_ammo":"revolver");
                    GeneralHelper.SetItemOwned(item,true);
                    var cash=p.playerCash;
                    p.SellItem(item);
                    Debug.Log($"[riot] D{day} buyer={buyer.identifier} cashDelta={p.playerCash-cash} closed={peace.End(day)} failure={peace.FailurePending}");
                }
            }
            finally
            {
                p.currentClientInstance=null;
                patch.Unpatch(method,HarmonyPatchType.Postfix,patch.Id);
                station.dayCounter=1;
                peace=null;
            }
            var m=station.storeEventManager;
            var target=OperationListLL.Riot();
            if(station.IsStationOnLockdown() || m.IsEventOnCooldown(target.identifier) ||
                m.futurEvents.Count!=0 || !m.IsEventCompatible(target) || !m.IsEventCompatiblePreCheck(target)) yield break;
            station.dayCounter=56;
            Dawn();
            target.duration=3;
            m.ActivateEvent(target,false,false);
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if(!Valid(token) || StoreStation.GetDayCounter()!=56) yield break;
            var q=p.storeClientManager.clientStack;
            var stub=new StoreClient {identifier="stub56",dismissable=true};
            q.Add(stub);
            try
            {
                Debug.Log($"[riot] D56 state={p.storeState} active={m.GetActiveEvents().Contains(target)} end={p.CanEndDay()} queue="+string.Join(",",q.Select(x=>x.identifier)));
            }
            finally { q.Remove(stub); }
        }
    }
}
#endif
