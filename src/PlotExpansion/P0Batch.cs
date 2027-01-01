#if P0_BATCH
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    // Opt-in, disposable D1 runs only. Local assembly metadata is never logged.
    internal sealed partial class LunScheduler
    {
        private SaveSessionToken batch;
        private int counter;
        private string scenario;
        private void StartBatch(SaveSessionToken token)
        {
            batch = null;
            if (token == null || string.IsNullOrEmpty(token.RunId)) return;
            var config = typeof(LunScheduler).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(x => x.Key == "P0Test").Value;
            var key = token.SlotId + "/" + token.RunId + "/";
            var entry = config?.Split(',').SingleOrDefault(x => x.StartsWith(key,StringComparison.Ordinal));
            if (entry == null) return;
            batch = token;
            scenario = entry.Substring(key.Length);
            if(scenario=="counter125" && StoreStation.GetDayCounter()==34)
            {
                DialogUIManager.Instance.StartCoroutine(CounterSample(token));
                return;
            }
            if(scenario=="execute125" && StoreStation.GetDayCounter()==34)
            {
                DialogUIManager.Instance.StartCoroutine(ExecutionSample(token));
                return;
            }
            if(scenario=="chem125" && StoreStation.GetDayCounter()==34)
            {
                DialogUIManager.Instance.StartCoroutine(ChemSample(token));
                return;
            }
            if(scenario=="menu120" && StoreStation.GetDayCounter()==34)
            {
                DialogUIManager.Instance.StartCoroutine(BatterySample(token));
                return;
            }
            if((scenario=="business" && StoreStation.GetDayCounter()==1) ||
               ((scenario=="business" || scenario=="businessSale") && StoreStation.GetDayCounter()>=57 &&
                StoreStation.GetDayCounter()<=58))
            {
                DialogUIManager.Instance.StartCoroutine(BusinessWeek(token));
                return;
            }
            if(scenario=="interrupt966" && (StoreStation.GetDayCounter()==59 || StoreStation.GetDayCounter()==62 ||
                StoreStation.GetDayCounter()==69))
            {
                DialogUIManager.Instance.StartCoroutine(InterruptSample(token));
                return;
            }
            if(scenario=="report112" && StoreStation.GetDayCounter()==59)
            {
                DialogUIManager.Instance.StartCoroutine(ReportSample(token));
                return;
            }
            if (scenario=="reachMax" && StoreStation.GetDayCounter()==60)
            {
                DialogUIManager.Instance.StartCoroutine(FridaySample(token));
                return;
            }
            if (scenario=="window" && StoreStation.GetDayCounter()==60)
            {
                DialogUIManager.Instance.StartCoroutine(PatrolSample(token));
                return;
            }
            if (scenario=="history" && StoreStation.GetDayCounter()==61)
            {
                CheckHistory(token);
                return;
            }
            if (StoreStation.GetDayCounter()!=1) { batch=null; return; }
            DialogUIManager.Instance.StartCoroutine(BatchRun(token));
        }

        private bool Valid(SaveSessionToken t) => batch == t && service.IsTokenCurrent(t);
        private void Record(string label)
        {
            if (!Valid(batch) || !service.TryCopyState(batch,out var s,out _)) return;
            var p = PlayerStore.Instance;
            var m = p.storeClientManager;
            Debug.Log($"[P0] D{StoreStation.GetDayCounter()} {label} cash={p.playerCash} native={p.storeClientData.lunAddictionLevel} favor={s.Favor} mask={s.EarlyTradeMask} early={s.LastEarlyDay} last={s.LastVisitDay} line={s.Line} inspection={m.inspectionSeeded}/{m.dayUntilInspection}/{m.daySinceInspection}");
        }

        private IEnumerator BatchRun(SaveSessionToken t)
        {
            yield return new WaitForSecondsRealtime(2);
            var p = PlayerStore.Instance;
            if (!Valid(t) || p.storeState != PlayerStore.StoreState.MORNING || p.endlessMode ||
                StoreStation.GetDayCounter()!=1 || p.currentClientInstance != null) yield break;
            if(scenario=="menu120")
            {
                yield return MenuSample(t,p);
                yield break;
            }
            if(scenario=="checkout")
            {
                yield return Checkout(t,p);
                yield break;
            }
            if(scenario=="reoffer" || scenario=="offers120")
            {
                yield return Reoffer(t,p);
                yield break;
            }
            if (scenario=="roll112")
            {
                yield return RolloverSample(t,p);
                yield break;
            }
            if (scenario=="window")
            {
                WindowSample(t,p);
                yield break;
            }
            if (scenario=="reach" || scenario=="reachMax")
            {
                Reach(t,p);
                yield break;
            }
            if (scenario=="queue56")
            {
                yield return Queue56(t,p);
                yield break;
            }
            if (scenario=="riot")
            {
                RiotSample(p);
                yield break;
            }
            if (scenario=="history")
            {
                WriteHistory(t,p);
                yield break;
            }
            if (scenario=="gate" || scenario=="skip")
            {
                yield return GateTest(t,p,scenario=="skip");
                yield break;
            }
            if (scenario == "merchant" || scenario == "chemist")
            {
                yield return MerchantSample(t,p);
                yield break;
            }
            if (scenario == "night" || scenario == "nightbell")
            {
                yield return NightTest(t,p,scenario == "nightbell");
                yield break;
            }
            if (scenario == "memory")
            {
                // Morning-only persistence fixture. Simulated prior facts, no actual arrest.
                StoreStation.Instance.dayCounter=16;
                if (!Change(t,s=>{
                    s.D12RefusalSpoken=true;
                    s.D12MedicalSold=true;
                    s.AssailantReported=true;
                    s.LastEarlyDay=12;
                    s.EarlyTradeMask=1;
                    s.Favor=10;
                })) yield break;
                Dawn();
                Record("synthetic D12-13 facts before save");
                p.SaveGame();
                yield break;
            }
            if (scenario == "budget")
            {
                yield return BudgetTest(t,p);
                yield break;
            }
            if (scenario == "story" || scenario == "no-sale")
            {
                yield return StoryTest(t,p);
                yield break;
            }
            if (scenario == "queue" || scenario == "interrupt")
            {
                StoreStation.Instance.dayCounter = LunSchedule.ThirdDay;
                var m = p.storeClientManager;
                void Final(StoreClientManager actual)
                {
                    if (!Valid(t) || actual != m) return;
                    Record("final=" + string.Join(",",m.clientStack.Select(x=>x.identifier + (x.isWanted ? "(wanted)" : ""))));
                    if (scenario == "interrupt" && !m.clientStack.Any(x=>x.isWanted))
                    {
                        var candidate = m.GetRandomValidWantedClient();
                        if (candidate != null) m.AddClient(candidate);
                        Record($"wanted fixture={candidate?.identifier} joined={candidate!=null && m.clientStack.Contains(candidate)} lun={m.clientStack.Contains(scheduled)}");
                    }
                    var standin = Medical();
                    standin.identifier = "probe_butcher_standin";
                    var before = m.clientStack.ToArray();
                    m.AddClient(standin);
                    Record($"standin={m.clientStack.Contains(standin)} retained={before.All(m.clientStack.Contains)} count={m.clientStack.Count}");
                }
                ModHook.OnGenerateCustomerVeryLate += Final;
                try { StoreShutterButton.Instance.OnClick(); yield return new WaitForSecondsRealtime(5); }
                finally { ModHook.OnGenerateCustomerVeryLate -= Final; }
                for (int i=0; i<12 && Valid(t) && p.CanNextClient(); i++)
                {
                    p.TryCallNextClient();
                    yield return new WaitForSecondsRealtime(6);
                    if (!Valid(t)) yield break;
                    var c = p.currentClientInstance?.GetClientBlueprint();
                    Record("served=" + c?.identifier);
                    if (c == null || !c.dismissable) yield break;
                    if (scenario=="interrupt" && c.identifier==LunSchedule.Medical)
                    {
                        yield return InterruptTest(t,p,c);
                        yield break;
                    }
                    p.TryPlayerDismissCurrentClient(false);
                    yield return new WaitForSecondsRealtime(4);
                    if (!Valid(t) || p.currentClientInstance != null) yield break;
                    Record("departed=" + c.identifier);
                    if (c.identifier == LunSchedule.Medical) yield break;
                }
                yield break;
            }
            if (scenario == "factory")
            {
                var real = p.storeClientManager;
                try
                {
                    foreach (int d in new[]{12,16,20,LunSchedule.ThirdDay,23,24,26})
                    {
                        StoreStation.Instance.dayCounter=d;
                        var m = new StoreClientManager();
                        p.storeClientManager=m;
                        m.CheckStoryLineOfficerLun();
                        var control = new StoreClient {identifier="control"};
                        m.clientStack.Add(control);
                        Record("before="+string.Join(",",m.clientStack.Select(x=>x.identifier)));
                        BeforeStory(m);
                        Generate(m);
                        Generate(m);
                        Record("after="+string.Join(",",m.clientStack.Select(x=>x.identifier)));
                        if(d==16)
                        {
                            var c=m.clientStack.Single(x=>x.identifier==LunSchedule.Duty);
                            foreach(var id in new[]{"pink_injector","pure_white_injector"})
                            {
                                var item=DirectoryMaster.Item(id);
                                c.OnItemBought(item,1);
                                Record("callback="+id);
                                c.OnItemBought(item,1);
                                Record("duplicate="+id);
                            }
                        }
                        Close();
                    }
                }
                finally { p.storeClientManager=real; }
                if (!Valid(t)) yield break;
                StoreStation.Instance.dayCounter=27;
                Record("fixture-save");
                p.SaveGame();
                yield break;
            }
            if (scenario!="medical") yield break;
            counter++;
            StoreStation.Instance.dayCounter=12;
            Record("open-shutter case="+counter);
        }

        private void BatchQueue(StoreClientManager m, StoreClient c, SaveSessionToken t)
        {
            if (!Valid(t) || scenario!="medical" || c.identifier!=LunSchedule.Shot) return;
            m.clientStack.Remove(c);
            m.clientStack.Insert(0,c);
            var end=c.mainDialogue;
            while(end.nextDialogue!=null) end=end.nextDialogue;
            end.endAction+=()=>DialogUIManager.Instance.StartCoroutine(CounterTest(t,c));
        }

        private IEnumerator CounterTest(SaveSessionToken t, StoreClient c)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            var p=PlayerStore.Instance;
            bool Active()=>Valid(t) && p.currentClientInstance?.GetClientBlueprint()==c;
            if(!Active() || EmporiumEntry.Instance.backInvinvElement.childItems.Count!=0) yield break;
            if(counter==1)
            {
                Record("bell-before");
                p.TryPlayerDismissCurrentClient(false);
                yield return new WaitForSecondsRealtime(3);
                if(Valid(t)) Record("bell-return active="+Active());
                yield break;
            }
            foreach(var id in new[]{"cat_bar","caffeine_pill","salve"})
            {
                if(!Active()) yield break;
                var item=DirectoryMaster.Item(id);
                GeneralHelper.SetItemOwned(item,true);
                var table=EmporiumEntry.Instance.backInvinvElement;
                GraphUtils.TryAcceptAll(table,item,-1);
                if(!table.childItems.Contains(item)) yield break;
                yield return new WaitForSecondsRealtime(0.5f);
                if(!Active() || !table.childItems.Contains(item)) yield break;
                p.currentNegociatedItem=item;
                bool ok=p.CanSellThisItem(item,false);
                Record($"placed={id} accepted={ok} med={item.IsGameItemType("MEDICAL")} narc={item.IsGameItemType("NARCOTIC")} budget={c.GetBudget()}");
                if(id=="cat_bar" ? ok : !ok) yield break;
                p.SellItemFromTable();
                Record($"sale-attempt={id} remains={table.childItems.Contains(item)} budget={c.GetBudget()}");
                if(table.childItems.Contains(item))
                {
                    if(ok) yield break;
                    item.Destroy();
                }
                yield return new WaitForSecondsRealtime(2);
            }
        }
    }
}
#endif
