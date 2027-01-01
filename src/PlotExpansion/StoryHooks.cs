using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private static LunScheduler active;
        private readonly Harmony hooks=new Harmony("PlotExpansion.lun.story");
        private readonly List<System.Reflection.MethodInfo> patched=new List<System.Reflection.MethodInfo>();
        private readonly Dictionary<StoreClient,(SaveSessionToken Token,int Day)> gates =
            new Dictionary<StoreClient,(SaveSessionToken,int)>();
        private const string Retirement="unique_lun_retirement";

        // Direct activation bypasses HandleLowerLevel's CanFactionQueueOperation.
        // Riot() itself does not populate sourceFaction. Leave existing events intact.
        internal static string RiotConflict(StoreEventManager m, StoreEvent riot, bool lockdown)
        {
            if(lockdown) return "lockdown";
            if(m.IsEventActive(riot.identifier)) return "active";
            if(m.IsEventOnCooldown(riot.identifier)) return "cooldown";
            if(!m.IsEventCompatible(riot) || !m.IsEventCompatiblePreCheck(riot)) return "incompatible";
            if(m.futurEvents.Exists(e=>e.identifier==riot.identifier || e.isFactionOperation)) return "queued";
            if(m.GetActiveEvents().Exists(e=>e.isFactionOperation && e.sourceFaction=="FACTION_LOWER_LEVEL"))
                return "active-lower-level";
            return null;
        }

        // Store an intention only. Native QueueFuturEvent changes cooldown immediately
        // and cannot guarantee a conflict-free activation four days later.
        private void Riot()
        {
            try
            {
                int day=StoreStation.GetDayCounter();
                if(day<52 || !Live(out var a,out var token) || a!=this ||
                    !service.TryCopyState(token,out var s,out _) || s.LunDead || s.DeathPending) return;
                if(day==52 && !s.RiotPlanned)
                {
                    Change(token,x=>x.RiotPlanned=true);
                    return;
                }
                if(!s.RiotPlanned || day<56 || !Change(token,x=>x.RiotPlanned=false) || day!=56) return;
                var station=StoreStation.Instance;
                var m=station.storeEventManager;
                var riot=OperationListLL.Riot();
                string conflict=RiotConflict(m,riot,station.IsStationOnLockdown());
                if(conflict!=null) { Trace("riot conflict, preserve schedule reason="+conflict); return; }
                riot.duration=3;
                m.ActivateEvent(riot,false,false);
                Trace("riot active="+m.GetActiveEvents().Contains(riot));
            }
            catch(Exception e) { Error("riot check "+e); }
        }

        private void AttachHooks()
        {
            void After(Type type,string method,string patch)
            {
                var original=AccessTools.Method(type,method);
                hooks.Patch(original,postfix:new HarmonyMethod(typeof(LunScheduler),patch));
                patched.Add(original);
            }
            try
            {
                After(typeof(PlayerStore),"CanEndDay",nameof(CheckGate));
                After(typeof(PlayerStore),"SellItem",nameof(AfterSale));
                After(typeof(PlayerStore),"CreateStolenReportReward",nameof(AfterReport));
                After(typeof(PlayerStore),"OnCustomerReported",nameof(AfterWanted));
                After(typeof(StoreRequest),"CanActivateRequest",nameof(CheckRetirement));
                After(typeof(StoreRequest),"DispenseReward",nameof(Paid));
                After(typeof(StoreRequest),"FillRequest",nameof(Delivered));
                active=this;
                // Inspection replacement must never disable the unrelated story hooks.
                try
                {
                    var ordinary=AccessTools.Method(typeof(StoreClientManager),"HandleInspectionClient");
                    hooks.Patch(ordinary,prefix:new HarmonyMethod(typeof(LunScheduler),nameof(BeforeOrdinary)),
                        postfix:new HarmonyMethod(typeof(LunScheduler),nameof(AfterOrdinary)));
                    patched.Add(ordinary);
                }
                catch(Exception ex) { Error("ordinary inspection hook unavailable "+ex); }
            }
            catch(Exception e) { DetachHooks(); Error("story hooks unavailable "+e); }
        }

        private void DetachHooks()
        {
            active=null;
            gates.Clear();
            foreach(var method in patched) hooks.Unpatch(method,HarmonyPatchType.All,hooks.Id);
            patched.Clear();
        }

        // Register only after actual enqueue. Multiple guest instances may coexist.
        internal void Protect(StoreClient c,SaveSessionToken token,int day)
        {
            if(c==null || gates.ContainsKey(c)) return;
            gates.Add(c,(token,day));
            c.OnDismiss+=()=>gates.Remove(c);
        }

        private void ReleaseGate(StoreClient c,string why)
        {
            if(gates.Remove(c)) Trace("release="+c.identifier+" reason="+why);
        }

        private static void CheckGate(PlayerStore __instance,ref bool __result)
        {
            var a=active;
            if(!__result || a==null || a.gates.Count==0 || __instance!=PlayerStore.Instance ||
                __instance.storeState!=PlayerStore.StoreState.OPEN) return;
            foreach(var c in new List<StoreClient>(a.gates.Keys))
            {
                try
                {
                    var g=a.gates[c];
                    if(!a.service.IsTokenCurrent(g.Token) || g.Day!=StoreStation.GetDayCounter() ||
                       c.mainDialogue==null || (__instance.currentClientInstance?.GetClientBlueprint()!=c &&
                       __instance.storeClientManager?.clientStack?.Contains(c)!=true))
                    { a.ReleaseGate(c,"stale or removed"); continue; }
                    __result=false;
                    return;
                }
                catch(Exception e) { a.ReleaseGate(c,e.GetType().Name); }
            }
        }

        private static bool Live(out LunScheduler a,out SaveSessionToken t)
        {
            a=active;
            t=a?.service.CurrentToken;
            return t!=null && PlayerStore.Instance!=null && !PlayerStore.Instance.endlessMode && a.service.IsTokenCurrent(t);
        }

        private static void AfterSale(PlayerStore __instance,GameItem __0)
        {
            try
            {
                int day=StoreStation.GetDayCounter();
                if(day<57 || day>59 || __instance!=PlayerStore.Instance || __0==null ||
                   !Live(out var a,out var t) || !a.service.TryCopyState(t,out var s,out _) || s.Peace!="request") return;
                bool w=__0.IsGameItemType("WEAPON"), ammo=__0.IsGameItemType("AMMUNITION");
                bool part=__0.IsTag("WEAPON_MOD_TAG") || __0.IsGameItemType("GUN_MOD");
                if(PromotionWindow.Sold(s,day,w,ammo,part))
                    a.Change(t,x=>PromotionWindow.Sold(x,day,w,ammo,part));
            }
            catch(Exception e) { Error("sale observation "+e); }
        }

        private static void AfterReport(PlayerStore __instance,StoreClient __0,ref Action __result)
        {
            try
            {
                if(__0!=null && !__0.isWanted)
                    __result=TrackReward(__instance,__0,__result);
            }
            catch(Exception e) { Error("report observation "+e); }
        }

        // 102-REV2 IL_01e0: wanted success installs a separate closure. Fail closed
        // if a game update changes that binding or a special NPC intercepts reporting.
        private static void AfterWanted(PlayerStore __instance)
        {
            try
            {
                var field=AccessTools.Field(typeof(PlayerStore),"onSecAlarmLeftAction");
                var action=field?.GetValue(__instance) as Action;
                if(action?.Target==null || action.Method.Name!="<OnCustomerReported>b__0") return;
                var client=AccessTools.Field(action.Target.GetType(),"storeClient")?.GetValue(action.Target) as StoreClient;
                if(client==null || !client.isWanted) return;
                var wrapped=TrackReward(__instance,client,action);
                if(wrapped!=action) field.SetValue(__instance,wrapped);
            }
            catch(Exception e) { Error("wanted observation "+e); }
        }

        private static Action TrackReward(PlayerStore store,StoreClient client,Action reward)
        {
            if(reward==null || store!=PlayerStore.Instance ||
               store.currentClientInstance?.GetClientBlueprint()!=client || !client.reported ||
               !client.IsClientSelling() || !client.IsSellingContraband() || !Live(out var a,out var t)) return reward;
            bool observed=false;
            return ()=>{
                reward();
                if(observed || active!=a || !a.service.IsTokenCurrent(t)) return;
                observed=true;
                a.Change(t,s=>PromotionWindow.Record(s,4,StoreStation.GetDayCounter()));
            };
        }

        private static void CheckRetirement(StoreRequest __0,ref bool __result)
        {
            if(!__result || __0?.id!=Retirement || !Live(out _,out _)) return;
            int day=StoreStation.GetDayCounter(), anchor=PlayerStore.Instance.marketplaceUnlockedDay;
            if(!LunSchedule.RetirementDue(day,anchor)) __result=false;
        }

        private StoreRequest paidRequest;
        private SaveSessionToken paidToken;
        private static void Paid(StoreRequest __instance)
        {
            if(__instance?.id!=Retirement || !Live(out var a,out var t) ||
                !PlayerStore.Instance.storeRequests.Contains(__instance)) return;
            a.paidRequest=__instance;
            a.paidToken=t;
        }
        private static void Delivered(StoreRequest __instance)
        {
            if(!Live(out var a,out var t) || a.paidRequest!=__instance || a.paidToken!=t) return;
            a.paidRequest=null;
            if(!PlayerStore.Instance.storeRequests.Contains(__instance))
                a.Change(t,s=>PromotionWindow.Record(s,5,StoreStation.GetDayCounter()));
        }

        private StoreClient Brief(PlayerStore p,SaveSessionToken token,LunState s,int day,string id)
        {
            var c=new StoreClient {identifier=id,displayName="伦警官",spriteName="officer_lun",bubbleColor="sec"};
            ModHelper.SetClientSource(c,Main.ModId);
            StoreClientFactionSetup.InitSecurity(c);
            bool patrol=id==LunSchedule.Patrol;
            bool current()=>scheduled==c && service.IsTokenCurrent(token) &&
                day==StoreStation.GetDayCounter() && p.currentClientInstance?.GetClientBlueprint()==c;
            IEnumerator Exit()
            {
                yield return null;
                if(current()) p.DismissCurrentClient(false,true,true);
            }
            // D-104 takes precedence over the placement note in dialogue draft 5af8ad0.
            string[] lines=patrol ? new[]{"前几天生意不错吧？","我现在算是知道了，为什么下层区的武器永远收不完。"} :
                s.Line=="grey" ? new[]{"我知道，现在卖武器能让你赚上一笔。","但你总得给我留条活路吧？","从明天开始，三天之内，别卖武器和弹药。","就当帮我个忙。"} :
                new[]{"我知道，眼下正是你做武器生意的好时候。","不过，从明天开始，能不能暂时别卖武器和弹药？","三天就行。","街上每少一把枪，我们就能少处理一起麻烦。"};
            Dialogue tail=c.mainDialogue;
            void Append(string text) { tail.SetText(c.displayName,text); tail=tail.NextDialogue(); }
            if(!patrol)
            {
                Append("你应该听说外面的事了吧？");
                Append("长话短说，革命军那群人又在鼓动那些拾荒者造反了。");
                Append("我刚从那边过来，已经有不少人在四处打听哪儿能买到武器了。");
                Append("再这么下去，我们可有得忙了。我得请你帮个忙。");
            }
            for(int i=0;i<lines.Length-1;i++) Append(lines[i]);
            bool ended=false;
            tail.SetText(c.displayName,lines[lines.Length-1]).SetEndAction(()=>{
                if(ended || !current()) return;
                ended=true;
                bool ok=false;
                if(Change(token,x=>ok=patrol?PromotionWindow.Patrol(x,day):PromotionWindow.Deliver(x,day)) && ok)
                    Trace("confirmed="+id);
                else ReleaseGate(c,"brief not committed");
                DialogUIManager.Instance.StartCoroutine(Exit());
            });
            c.CompleteClientCreation(false);
            c.arrestable=false;
            c.CanReturn=c.CanReturnAsBuyer=false;
            c.dismissable=true;
            c.clientBuyingTagList.Clear();
            c.clientBuyingIdList.Clear();
            c.willAcceptItem=_=>false;
            return c;
        }
    }
}
