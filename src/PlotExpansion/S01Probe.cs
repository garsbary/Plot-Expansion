#if S01
using System;
using System.Linq;
using UnityEngine;
using PlotExpansion.Core;

namespace PlotExpansion
{
    // Opt-in development build. Only a fresh game can arm the controls.
    public sealed class S01Probe : MonoBehaviour
    {
        static S01Probe active;
        PlayerStore store;
        int slot;
        StoreClient client;
        StoreClientInstance visit;
        LunVisit flow;
        string phase => client == null ? "idle" : flow == null ? "normal" :
            flow.Phase == LunVisit.Step.Closed ? "exit" : flow.Phase.ToString().ToLowerInvariant();
        int serial;
        bool Current(LunVisit owner) => owner != null && owner == flow && Same;
        bool direct;
        GameItem sample;

        internal static void Enable()
        {
            Disable();
            ModHook.OnNewGameStarted += Arm;
            ModHook.OnGameLoadedNormal += Clear;
            Debug.Log("[S01] enabled");
        }

        internal static void Disable()
        {
            ModHook.OnNewGameStarted -= Arm;
            ModHook.OnGameLoadedNormal -= Clear;
            Clear();
        }

        static void Clear()
        {
            if (active != null) Destroy(active.gameObject);
            active = null;
            Debug.Log("[S01] cleared");
        }

        static void Arm(string _)
        {
            Clear();
            var go = new GameObject("S01");
            DontDestroyOnLoad(go);
            active = go.AddComponent<S01Probe>();
            active.store = PlayerStore.Instance;
            active.slot = active.store.saveSlotId;
            Debug.Log("[S01] new slot=" + active.slot);
        }

        bool Live => active == this && slot >= 0 && store == PlayerStore.Instance && store.saveSlotId == slot;
        bool Same => Live && visit != null && store.currentClientInstance == visit &&
                     visit.GetClientBlueprint() == client;

        void Trace(string action)
        {
            var sec = store.secData;
            var manager = store.storeClientManager;
            Debug.Log($"[S01] f={Time.frameCount} n={serial} {phase} {action} same={Same} " +
                $"cash={store.playerCash} budget={client?.GetBudget()} crime={string.Join(",", sec.crimeAmount)} " +
                $"total={string.Join(",", sec.crimeAmountTotal)} evidence={sec.evidenceLevel} " +
                $"rep={string.Join(",",store.storeReputations.Select(x => x.GetReputationExact()))} " +
                $"future={string.Join(",", store.futurStoreClientIdQueue)} feedback={manager.chemicalFeedbackStack.Count} queue={manager.clientStack.Count}");
        }

        void OnGUI()
        {
            if (!Live) return;
            int y = 45;
            void Button(string label, Action action)
            {
                if (GUI.Button(new Rect(8, y, 155, 34), label))
                {
                    try { action(); }
                    catch (Exception e) { Debug.LogError("[S01] " + e); }
                }
                y += 36;
            }
            Button($"S01 {slot} {phase}", () => Trace("snapshot"));
            Button("Len", () => Spawn(false));
            Button("Normal", () => Spawn(true));
            Button("Food", () => Place(false));
            Button("Exact budget", () => Place(true));
            Button(direct && phase == "handoff" ? "Confirm sample" : "Sell", () => {
                if (!Same) return;
                if (direct && phase == "handoff") { TakeSample(); return; }
                // A double click can land here after the first click has returned to Menu.
                if (phase != "buy" && phase != "normal" && (direct || phase != "handoff" || flow.HandoffUsed))
                {
                    Trace("sell-blocked");
                    return;
                }
                store.SellItemFromTable();
                Trace("after-sell");
            });
            Button("Dust", () => Place(false, true));
            Button("Len C (no sale)", () => Spawn(false, true));
            Button("Bell", () => {
                if (!Same) return;
                var button = FindObjectOfType<StoreDismissButton>();
                if (button == null) return;
                if (flow == null) Trace("bell");
                button.OnClick();
            });
        }

        void Spawn(bool normal, bool noSale = false)
        {
            if (client != null || store.currentClientInstance != null || StoreClientMono.Instance.IsMoving()) return;
            serial++;
            direct = noSale;
            visit = null;
            flow = normal ? null : new LunVisit();
            sample = null;

            client = normal ? StoreClientList.CreateSpacerClientFood() : MakeLen();
            store.storeClientManager.clientStack.Insert(0, client);
            Trace("queued");
            store.TryCallNextClient();
        }

        void Update()
        {
            if (active == this && store == PlayerStore.Instance && slot < 0 && store.saveSlotId >= 0)
            {
                slot = store.saveSlotId;
                Debug.Log("[S01] assigned=" + slot);
            }
            if (!Live || client == null) return;
            if (visit == null && store.currentClientInstance?.GetClientBlueprint() == client)
            {
                visit = store.currentClientInstance;
                Trace("bound");
            }
            else if (visit != null && !Same)
            {
                Trace("detached");
                visit = null;
                client = null;
                flow = null;
            }
        }

        StoreClient MakeLen()
        {
            var owner = flow;
            var c = new StoreClient { identifier = "plot_expansion_s01", displayName = "S01 伦",
                spriteName = "officer_lun", bubbleColor = "sec", clientIntent = StoreClient.ClientIntent.BUY };
            ModHelper.SetClientSource(c, Main.ModId);
            StoreClientFactionSetup.InitSecurity(c);
            c.SetBudget(100);
            c.clientBuyingTagList.Add("FOOD");
            c.mainDialogue.SetText(c.displayName, "[开场] FOOD").SetEndAction(() => {
                if (Current(owner) && owner.Open()) Trace("opened");
            });
            c.acceptDealDialogue = Line("[成交]");
            c.allDoneDialogue = Menu();
            c.onItemBought = (item, price) => {
                if (!Current(owner)) return;
                if (phase == "handoff" && !direct && owner.BeginConfirmation() && owner.CompleteHandoff())
                    StartCoroutine(ReturnToMenu(owner));
                Trace($"bought={price} done={StoreClientInstance.IsClientBusinessDone(visit)}");
            };
            c.OnDismiss = () => { if (owner == flow) Trace("dismiss"); };
            c.CompleteClientCreation(false);
            c.CanReturn = c.CanReturnAsBuyer = false;
            c.isNoContributeToEvidence = true;
            c.tradeReputationMultiplier = 0;
            c.tryInterceptDismiss = () => Intercept(owner);
            return c;
        }

        System.Collections.IEnumerator ReturnToMenu(LunVisit owner)
        {
            // Let vanilla finish its sale and any existing dialogue chain first.
            yield return new WaitForSeconds(2f);
            if (Current(owner) && phase == "handoff") StartMenu("explicit-return");
        }

        Dialogue Line(string text) => new Dialogue().SetText("S01 伦", text);

        void StartMenu(string reason)
        {
            if (!flow.RequestMenu()) return;
            var owner = flow;
            bool started = false;
            try
            {
                started = DialogUIManager.Instance.StartDialogue(Menu(), false);
                Trace(reason + "=" + started);
            }
            finally
            {
                if (!started) owner.RequestFailed();
            }
        }

        bool Intercept(LunVisit owner)
        {
            if (!Current(owner)) return false;
            client.tryInterceptDismiss = () => Intercept(owner);
            Trace("bell");
            if (phase == "handoff" && direct && !owner.Confirming && !owner.HandoffUsed &&
                EmporiumEntry.Instance.backInvinvElement.childItems.Count == 0)
                Trace("empty-cancel");
            if (phase == "buy" || (phase == "handoff" && EmporiumEntry.Instance.backInvinvElement.childItems.Count == 0))
                StartMenu("start");
            return true;
        }

        Dialogue Menu()
        {
            var owner = flow;
            int number = owner.MenuNumber + 1;
            var menu = Line("[近况]");
            menu.SetStartAction(() => {
                if (!Current(owner) || !owner.ShowMenu(number)) return;
                client.noAcceptingContraband = true;
                client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
                Trace("shown");
            });
            menu.AddChoice(DirectoryMaster.Item("dream_dust"), "交违禁品", "[占位]", Line("交违禁品"), () => {
                if (!Current(owner) || !owner.BeginHandoff(number)) return;
                if (direct)
                {
                    sample = null;
                    Trace("direct-ready");
                    return;
                }
                client.ReopenBusiness();
                client.clientIntent = StoreClient.ClientIntent.BUY;
                client.clientBuyingTagList.Clear();
                client.clientBuyingTagList.Add("SUBSTANCE");
                Trace("previousRefusal=" + client.noAcceptingContraband);
                client.noAcceptingContraband = false;
                client.SetBudget(100);
                client.acceptDealDialogue = Line("[交接]");
                client.acceptDealDialoguePlayed = false;
                client.allDoneDialogue = Menu();
                Trace("reopen");
            }, () => !owner.HandoffUsed);
            menu.AddChoice(DirectoryMaster.Item("cat_bar"), "占位", "-", Line("-"), null, () => false);
            menu.AddChoice(DirectoryMaster.Item("cup_noodle"), "没事", "[离场]", Line("没事"), () => {
                if (!Current(owner) || !owner.Leave(number)) return;
                Trace("option");
                StartCoroutine(Leave(owner));
            }, null);
            return menu;
        }

        System.Collections.IEnumerator Leave(LunVisit owner)
        {
            // SelectChoice still reads currentDialog after the action returns.
            yield return new WaitForSeconds(0.8f);
            if (Current(owner) && owner.Finish()) store.DismissCurrentClient(false, true, true);
        }

        // C is scoped to the exact disposable fixture, never arbitrary inventory.
        void TakeSample()
        {
            if (!Same || phase != "handoff" || sample == null) return;
            var items = EmporiumEntry.Instance.backInvinvElement.childItems;
            if (items.Count != 1 || items[0] != sample || !sample.IsTag("CONTRABAND_ITEM_TAG")) return;
            if (!flow.BeginConfirmation()) return;
            Trace("direct-before");
            sample.Destroy();
            sample = null;
            StartCoroutine(CheckCounter(flow));
        }

        System.Collections.IEnumerator CheckCounter(LunVisit owner)
        {
            yield return null;
            if (!Current(owner) || !owner.Confirming) yield break;
            var count = EmporiumEntry.Instance.backInvinvElement.childItems.Count;
            Trace("direct-after count=" + count);
            if (count != 0)
            {
                Debug.LogError("[S01] Error: counter not clear after confirmation");
                // Wait for an empty counter without attempting a second removal.
                while (Current(owner) && EmporiumEntry.Instance.backInvinvElement.childItems.Count != 0)
                    yield return null;
            }
            if (Current(owner) && owner.CompleteHandoff()) StartMenu("direct-return");
        }

        void Place(bool exact, bool dust = false)
        {
            if (!Same || (dust ? phase != "handoff" : phase != "buy" && phase != "normal")) return;
            if (dust && (flow.Confirming || flow.MenuPending || flow.HandoffUsed)) return;
            if (EmporiumEntry.Instance.backInvinvElement.childItems.Count != 0) return;
            var item = DirectoryMaster.Item(dust ? "dream_dust" : "cat_bar");
            sample = item;
            store.AddDirectToWeightedTable(item, true);
            if (direct && dust)
            {
                Trace($"direct-placed contraband={item.IsTag("CONTRABAND_ITEM_TAG")} intent={client.clientIntent}");
                return;
            }
            var price = (int)item.GetNegociatedValue();
            if ((exact || dust) && price > 0 && phase != "normal") client.OverrideBudget(price);
            Trace($"placed canSell={store.CanSellItemFromTable(false)} price={price} contraband={item.IsTag("CONTRABAND_ITEM_TAG")} selected={store.currentNegociatedItem == item}");
        }
    }
}
#endif
