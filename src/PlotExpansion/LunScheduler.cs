using System;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private readonly LunStateService service;
        private SaveSessionToken dirty, jump;
        private StoreClientManager tracking;
        private int? surplus, inspection;
        private const string Surplus = "officerLunSurplus", Inspection = "officerLunInspection";

        internal LunScheduler(LunStateService service) { this.service = service; }

        internal void ResetSession(bool loaded)
        {
            dirty = jump = null;
            gates.Clear();
            paidRequest=null;
            paidToken=null;
            scheduled = null;
            queuedReplacement = default;
            tracking = null;
            if (loaded && service.TryCopyState(service.CurrentToken, out var s, out _))
            {
                Trace($"loaded line={s.Line} favor={s.Favor} last={s.LastVisitDay} mask={s.EarlyTradeMask} early={s.LastEarlyDay} tick={s.LastExposureTickDay} exposure={s.Exposure}");
                Trace($"memory spoken={s.D12RefusalSpoken} drug={s.D12MedicalSold} report={s.AssailantReported} introduced={s.OkomoxiIntroduced}");
#if P0_BATCH
                StartBatch(service.CurrentToken);
#endif
                // Native loads do not reconstruct a live dialogue or the customer queue.
                if (s.Visit?.Kind == "fri") Change(service.CurrentToken,LunRules.FinishFriday);
            }
        }

        internal void Start()
        {
            AttachHooks();
            ModHook.OnHandlingNightlyServicesEarly += EvidenceNight;
            ModHook.OnGenerateCustomerEarly += BeforeStory;
            ModHook.OnGenerateCustomerNormal += Generate;
            ModHook.OnGoingSleepEarly += Close;
            ModHook.OnGameLoadedLate += Dawn;
            ModHook.OnWakingUpEarly += Dawn;
            ModHook.OnWakingUpLate += Riot;
            ModHook.OnGameLoadedLate += Riot;
            ModHook.OnGameSaving += Save;
        }

        internal void Stop()
        {
            ModHook.OnHandlingNightlyServicesEarly -= EvidenceNight;
            DetachHooks();
            ModHook.OnGenerateCustomerEarly -= BeforeStory;
            ModHook.OnGenerateCustomerNormal -= Generate;
            ModHook.OnGoingSleepEarly -= Close;
            ModHook.OnGameLoadedLate -= Dawn;
            ModHook.OnWakingUpEarly -= Dawn;
            ModHook.OnWakingUpLate -= Riot;
            ModHook.OnGameLoadedLate -= Riot;
            ModHook.OnGameSaving -= Save;
        }

        private static void Trace(string text) => Debug.Log($"[M3] day={StoreStation.GetDayCounter()} {text}");
        private static void Error(string text) => Debug.LogError("[M3] " + text);

        private void Dawn() => Run(null, false);

        private void Save()
        {
            Dawn();
            var token = dirty;
            if (token == null || !service.IsTokenCurrent(token)) return;
            if (!service.TrySave(token, out var error)) { Error(error); return; }
            dirty = null;
            Trace("staged for native save");
        }

        private bool Change(SaveSessionToken token, Action<LunState> action)
        {
            if (!service.TryMutate(token, action, out var error)) { Error(error); return false; }
            dirty = token;
            return true;
        }

        private void Close() => Run(null, true);
        private void Generate(StoreClientManager manager) => Run(manager, false);

        // AddClient records a cooldown before the Normal hook runs. Preserve any older entry.
        private void BeforeStory(StoreClientManager manager)
        {
            tracking = null;
            if (StoreStation.GetDayCounter() < 19 || manager?.clientTracker == null) return;
            surplus = manager.clientTracker.TryGetValue(Surplus, out int a) ? a : (int?)null;
            inspection = manager.clientTracker.TryGetValue(Inspection, out int b) ? b : (int?)null;
            tracking = manager;
        }

        private void Run(StoreClientManager manager, bool closing)
        {
            try
            {
                var store = PlayerStore.Instance;
                int day = StoreStation.GetDayCounter();
                if (store == null || store.endlessMode || day < 1 ||
                    (manager != null && manager != store.storeClientManager) ||
                    !service.TryBeginPanelAction(service.CurrentToken, out var token) ||
                    !service.TryCopyState(token, out var state, out _)) return;
                if (manager != null && tracking == manager)
                {
                    foreach (string key in new[]{Surplus, Inspection})
                    {
                        if (!LunSchedule.Suppress(day,key) || manager.clientStack.RemoveAll(c => c?.identifier == key) == 0) continue;
                        var old = key == Surplus ? surplus : inspection;
                        if (old.HasValue) manager.clientTracker[key] = old.Value;
                        else manager.clientTracker.Remove(key);
                        Trace("suppressed=" + key);
                    }
                    tracking = null;
                }
                int level = store.storeClientData.lunAddictionLevel;
                if (LunSchedule.Split(state, day, closing, level))
                {
                    if (!Change(token, s => LunSchedule.Split(s,day,closing,level))) return;
                    Trace($"split={state.Line} native={level} favor={state.Favor}");
                }
                if (day > state.LastExposureTickDay)
                {
                    if (!Change(token, s => LunRules.ApplyDailyExposureTick(s,day))) return;
                    LunRules.ApplyDailyExposureTick(state,day);
                    Trace($"tick={state.LastExposureTickDay} line={state.Line} exposure={state.Exposure}");
                }
                if (LunSchedule.BatteryBoundary(state,day,closing) &&
                    !Change(token,s=>LunSchedule.BatteryBoundary(s,day,closing))) return;
                if (LunSchedule.MissNight(state,day,closing) &&
                    !Change(token,s=>LunSchedule.MissNight(s,day,closing))) return;
                if (PromotionWindow.Boundary(state,day,closing) &&
                    !Change(token,s=>PromotionWindow.Boundary(s,day,closing))) return;
                if (closing)
                {
                    gates.Clear();
                    scheduled = null;
                    jump = null;
                    if (state.Visit?.Kind == "fri") Change(token,LunRules.FinishFriday);
                    return;
                }
                if (manager == null || day < 11 || store.storeClientData.officerLunArrested) return;
                if (day == 11)
                {
                    var first = manager.clientStack.Find(x=>x?.identifier=="officerLunVisit");
                    if (first != null && scheduled != first)
                    {
                        scheduled = first;
                        BindRefusal(first,store,token);
                        Protect(first,token,day);
                    }
                    return;
                }
                string id = LunSchedule.Due(state, day);
                var queue = manager.clientStack;
                if (day == 13 && state.Phase == LunPhases.Pre && !state.AssailantReported)
                {
                    var suspect = queue.Find(x => x?.identifier == "lunCriminel" && x.isWanted);
                    if (suspect != null && suspect != scheduled)
                    {
                        scheduled = suspect;
                        BindReport(suspect,token);
                    }
                }
                if (id == LunSchedule.Medical && queue.Exists(c => c?.identifier == "plotlun_d23"))
                {
                    Change(token, s => LunSchedule.Queued(s,day));
                    Trace("legacy third visit already queued");
                    return;
                }
                if (day == 12 || day == 16)
                {
                    string expected = day == 12 ? LunSchedule.Shot : LunSchedule.Duty;
                    if (id == null)
                    {
                        queue.RemoveAll(c => c?.identifier == expected && !ReferenceEquals(c, scheduled));
                        return;
                    }
                }
                if (id == null) { Trace("no visit"); return; }
                var client = queue.Find(c => c?.identifier == id);
                bool shortVisit = id==LunSchedule.Emergency || id==LunSchedule.Patrol;
                bool errand=id==LunSchedule.Night || id==LunSchedule.Battery;
                bool custom = shortVisit || id == LunSchedule.Medical || id == LunSchedule.Friday || errand;
                if (custom)
                {
                    if (client != null) return;
                    client = shortVisit ? Brief(store,token,state,day,id) :
                        errand ? Errand(store,token,state,day) : id == LunSchedule.Medical ? Medical() :
                        LunVisitor.CreateFriday(store, state.Line, c => Arrive(c,token,day),
                            (report,finished) => {
                                if (service.IsTokenCurrent(token) && StoreStation.GetDayCounter()==day && day>26)
                                    Change(token,s=>report.Progress(s,finished));
                            },
                            phase => UpdateFriday(token,day,phase),
                            ()=>service.TryCopyState(token,out var snapshot,out _)?snapshot:null,
                            edit=>service.IsTokenCurrent(token) && StoreStation.GetDayCounter()==day && Change(token,edit));
                    manager.AddClient(client);
                    if (!queue.Contains(client)) { Error("queue rejected " + id); return; }
                }
                if (client == null) { Trace("native absent=" + id); return; }
                if (!Change(token, s => LunSchedule.Queued(s,day)))
                {
                    if (custom) queue.Remove(client);
                    return;
                }
                scheduled = client;
                Protect(client,token,day);
                if (shortVisit || errand) { Trace("queued=" + id); return; }
                if (id != LunSchedule.Friday)
                    BindOffers(client,token,new LunPurchase(day,state.Line,state.Rank,LunRules.GetAddictionTier(LunLines.Grey,level)));
                if (id != LunSchedule.Friday) BindTrade(client,store,day,token);
                if (day == 16) BindDuty(client,store,token,state);
#if P0_BATCH
                BatchQueue(manager, client, token);
#endif
                if (jump == token && service.IsTestModeEnabled(token))
                {
#if M3_REPLAY
                    if (id != LunSchedule.Friday) AttachSample(client,token);
#endif
                    queue.Remove(client);
                    queue.Insert(0,client);
                    Trace("debug priority");
                }
                Trace($"queued={id} line={state.Line} favor={state.Favor} native={level} count={queue.Count}");
            }
            catch (Exception e) { Error(e.ToString()); }
        }

        private StoreClient scheduled;

        private FridayReport Arrive(StoreClient c, SaveSessionToken token, int day)
        {
            if (c != scheduled || StoreStation.GetDayCounter()!=day ||
                !service.TryCopyState(token,out var state,out _) || state.LastVisitDay != day) return null;
            FridayReport report=null;
            if (!Change(token,s=>report=PromotionWindow.Open(s,day)) || report==null)
            {
                ReleaseGate(c,"opening failed");
                return null;
            }
            Purchase(c,report.Line,day,report.Rank);
            BindOffers(c,token,new LunPurchase(day,report.Line,report.Rank,report.Tier));
            return report;
        }

        private void UpdateFriday(SaveSessionToken token, int day, string phase)
        {
            if (!service.IsTokenCurrent(token) || !service.TryCopyState(token,out var state,out _) ||
                state.Visit?.Kind != "fri" || state.Visit.Day != day) return;
            if (Change(token, s =>
            {
                if (phase == null) LunRules.FinishFriday(s);
                else s.Visit.Phase = phase;
            }))
            {
                if(phase==null && (state.DeathPending || state.LunDead)) CancelQueuedReplacement(PlayerStore.Instance);
                Trace("friday=" + (phase ?? "cleared"));
            }
        }

        private void BindTrade(StoreClient client, PlayerStore store, int day, SaveSessionToken token)
        {
            var gain = new EarlyGain();
            client.OnDismiss += () =>
            {
                gain.Close();
                if (scheduled != client || !service.IsTokenCurrent(token) || StoreStation.GetDayCounter() != day) return;
                scheduled = null;
                if (day == LunSchedule.ThirdDay) Run(null, true);
            };
            var original = client.onItemBought;
            bool credited = false;
            client.onItemBought = (item, price) =>
            {
                if (item == null || !service.IsTokenCurrent(token) ||
                    StoreStation.GetDayCounter() != day || scheduled != client || !gain.BeginSale(item)) return;
                var drug=ClassifyDrug(item);
                bool regular=(drug==LunPurchase.Drug.General || drug==LunPurchase.Drug.Strong) &&
                    CounterPayment.ReadEffects(item,out bool model,out _,out _) && !model;
                bool medical = day == 12 && (regular || LunSchedule.HealingSale(item.identifier,item.IsGameItemType("MEDICAL")));
                var data=store.storeClientData;
                int before=data.lunAddictionLevel;
                try { original?.Invoke(item,price); }
                finally
                {
                    if(day==12 || day==16 || day==21)
                        data.lunAddictionLevel=gain.Apply(before,regular && before<12 && data.lunAddictionLevel==before?before+1:data.lunAddictionLevel);
                }
                Trace($"sale day={day} item={item.identifier} price={price} native={before}->{data.lunAddictionLevel}");
                if (medical) Change(token, s => s.D12MedicalSold = true);
                if (credited) return;
                bool added = false;
                if (Change(token, s => added = LunSchedule.Trade(s,day)))
                {
                    credited = added;
                    Trace($"trade={client.identifier} credited={added} native={store.storeClientData.lunAddictionLevel}");
                }
            };
        }

        private StoreClient Medical()
        {
            var c = new StoreClient { identifier = LunSchedule.Medical, displayName = "伦警官",
                spriteName = "officer_lun", bubbleColor = "sec", clientIntent = StoreClient.ClientIntent.BUY };
            ModHelper.SetClientSource(c, Main.ModId);
            StoreClientFactionSetup.InitSecurity(c);
            c.SetBudget(100);
            c.AcceptingContrabandOverride = true;
            c.arrestable = false;
            c.isNoContributeToEvidence = true;
            c.clientBuyingTagList.Add("MEDICAL");
            c.clientBuyingTagList.Add("NARCOTIC");
            c.mainDialogue.SetText(c.displayName, "[伤没好全，需要医疗品]");
            c.acceptDealDialogue = new Dialogue().SetText(c.displayName, "[成交]");
            c.onItemBought = (item, price) =>
            {
                if (item.IsGameItemType("NARCOTIC")) PlayerStore.Instance.storeClientData.lunAddictionLevel++;
            };
            c.CompleteClientCreation(false);
            c.CanReturn = c.CanReturnAsBuyer = false;
            c.dismissable = true;
            return c;
        }

        private static void Purchase(StoreClient c, string route, int day, int rank)
        {
            c.SetBudget(UnityEngine.Random.Range(10,51) + 2 * day + 25 * rank);
            c.AcceptingContrabandOverride = route == LunLines.Grey;
        }

        internal void Jump(int day)
        {
            var store = PlayerStore.Instance;
#if M3_REPLAY
            if (day == -1 && store != null && store.storeState == PlayerStore.StoreState.MORNING &&
                StoreStation.GetDayCounter() == 1 && !store.endlessMode && service.IsTestModeEnabled(service.CurrentToken))
            {
                ReplayNewGame(store);
                day = 26;
            }
#endif
            if (store == null || store.storeState != PlayerStore.StoreState.MORNING ||
                store.currentClientInstance != null || store.endlessMode || day <= StoreStation.GetDayCounter() ||
                !service.IsTestModeEnabled(service.CurrentToken)) return;
            jump = service.CurrentToken;
            StoreStation.Instance.dayCounter = day;
            Dawn();
            Trace("debug jump only, skipped days not simulated");
        }

#if M3_REPLAY
        private void AttachSample(StoreClient c, SaveSessionToken token)
        {
            var last = c.mainDialogue;
            while (last.nextDialogue != null) last = last.nextDialogue;
            last.endAction += () =>
            {
                var store = PlayerStore.Instance;
                if (service.IsTestModeEnabled(token) && store.currentClientInstance?.GetClientBlueprint() == c &&
                    EmporiumEntry.Instance.backInvinvElement.childItems.Count == 0)
                {
                    store.AddDirectToWeightedTable(DirectoryMaster.Item("pink_injector"), true);
                    Trace("fixture placed pink_injector");
                }
            };
        }

        // Disposable D1 run only. Exercise native factories and delegates, never simulate money or inventory.
        private void ReplayNewGame(PlayerStore store)
        {
            var real = store.storeClientManager;
            try
            {
                var sample = DirectoryMaster.Item("pink_injector");
                if (sample == null || !sample.IsGameItemType("NARCOTIC")) throw new InvalidOperationException("sample");
                foreach (int day in new[]{11,12,13,16,19,20,LunSchedule.ThirdDay,23,24})
                {
                    StoreStation.Instance.dayCounter = day;
                    var m = new StoreClientManager();
                    store.storeClientManager = m;
                    BeforeStory(m);
                    m.CheckStoryLineOfficerLun();
                    Trace("fixture before=" + string.Join(",",m.clientStack.ConvertAll(c => c.identifier)));
                    Generate(m);
                    Generate(m);
                    Trace("fixture after=" + string.Join(",",m.clientStack.ConvertAll(c => c.identifier)));
                    if (day == 12 || day == 16 || day == LunSchedule.ThirdDay)
                    {
                        var c = m.clientStack[0];
                        c.OnItemBought(sample,1);
                        c.OnItemBought(sample,1);
                    }
                    Close();
                }
            }
            finally { store.storeClientManager = real; }
        }
#endif
    }
}
