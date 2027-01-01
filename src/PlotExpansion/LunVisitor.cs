using System;
using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    // The scheduler owns dates and opportunity consumption. Only actual arrival
    // data and the purchasing policy enter this Friday visit (D-62 / D-63).
    internal sealed partial class LunVisitor
    {
        private static LunVisitor test;
        private readonly PlayerStore store;
        private readonly int slot;
        private readonly string run;
        private readonly StoreClient client;
        private readonly LunVisit visit = new LunVisit();
        private int rank;
        private string farewell="[离场]";
        private bool helpAvailable = true;
        private Action<string> reportPhase;
        private StoreClientInstance instance;
        private bool retired;
        private bool samplePlaced;

        internal static void PlaceTestFood()
        {
            var t = test;
            if (t == null || !t.Owns() || t.visit.Phase != LunVisit.Step.Buy || t.samplePlaced ||
                EmporiumEntry.Instance.backInvinvElement.childItems.Count != 0) return;
            t.samplePlaced = true;
            var food = DirectoryMaster.Item("cat_bar");
            t.store.AddDirectToWeightedTable(food, true);
            int price = (int)food.GetNegociatedValue();
            if (t.rank == 0 && price > 0) t.client.OverrideBudget(price);
            t.Trace("sample price=" + price + " budget=" + t.client.GetBudget());
        }

        internal static void Reset()
        {
            if (test == null) return;
            test.retired = true;
            test.client.tryInterceptDismiss = null;
            test = null;
        }

        internal static void SpawnTest(bool generic, string route)
        {
            var s = PlayerStore.Instance;
            if (s == null || s.saveSlotId < 0 || s.storeState != PlayerStore.StoreState.OPEN ||
                s.currentClientInstance != null || StoreClientMono.Instance == null || StoreClientMono.Instance.IsMoving() ||
                s.storeClientManager?.clientStack == null || DialogUIManager.Instance == null ||
                EmporiumEntry.Instance.backInvinvElement.childItems.Count != 0)
            {
                Main.Instance.Log.Warning("测试伦需要营业中、无访客且柜台空闲");
                return;
            }
            var queue = s.storeClientManager.clientStack;
            if (test != null && queue.Contains(test.client)) return;
            Reset();
            // Deterministic food fixture. Actual item rules and budget belong to M4.
            test = new LunVisitor(s, route, generic ? 1 : 0, (c, line) => {
                c.SetBudget(generic ? 100 : 17);
                c.clientBuyingTagList.Add("FOOD");
            });
            queue.Insert(0, test.client);
            try
            {
                if (s.CanNextClient()) s.TryCallNextClient();
            }
            finally
            {
                if (queue.Remove(test.client))
                {
                    Reset();
                    Main.Instance.Log.Warning("测试伦未能立即进场，已撤销本次插队");
                }
            }
        }

        internal static StoreClient CreateFriday(PlayerStore store, string route,
            Func<StoreClient,FridayReport> arrive, Action<FridayReport,string> confirm, Action<string> reportPhase,
            Func<LunState> read,Func<Action<LunState>,bool> write)
        {
            var visitor = new LunVisitor(store, route, 0, (c, line) => c.SetBudget(1));
            visitor.reportPhase = reportPhase;
            visitor.read=read;
            visitor.write=write;
            var c = visitor.client;
            FridayReport report = null;
            var opening = c.mainDialogue;
            opening.SetEndAction(null);
            opening.SetStartAction(() =>
            {
                if (!visitor.Owns() || report != null) return;
                report = arrive(c);
                if (report == null) return;
                visitor.arrival=report;
                visitor.rank = report.Rank;
                visitor.helpAvailable = report.Help;
                visitor.Trace($"arrival day={report.Day} favor={report.Favor} rank={report.Rank} batch={report.Batch} budget={c.GetBudget()}");
                var tail = opening;
                bool first = true;
                string previous=null;
                void Append(string text)
                {
                    if (!first) tail = tail.NextDialogue();
                    first = false;
                    tail.SetText(c.displayName,text);
                    string finished=previous;
                    // InterruptDialog executes endAction even on an unfinished line.
                    // Only a successor starting proves the previous module completed.
                    if(report.Checkpoint(finished))
                        tail.SetStartAction(()=>{ if(visitor.Owns()) confirm(report,finished); });
                    previous=null;
                }
                foreach (var id in report.Lines())
                {
                    string lead=report.Lead(id);
                    foreach(string line in FridayText.Resolve(id,report.Rank))
                    {
                        Append(lead+line);
                        lead="";
                    }
                    previous=id;
                }
                if(report.Day==26)
                {
                    Append(report.Line == LunLines.Grey ? "[灰线开场]" : "[白线开场]");
                    Append(report.Line == LunLines.Grey ? "[灰线购买需求]" : "[白线购买需求]");
                }
                else
                {
                    var m=store.storeClientManager;
                    // An armed replacement alone cannot identify this inspection.
                    string warning=report.Warning(m.inspectionSeeded,store.secData.GetTotalTraffickingCrimes(),
                        m.dayUntilInspection,StoreReputation.IsPerkUnlocked("SEC_VIP"),false);
                    if(warning!=null) Append(FridayPool.Warning(warning,m.dayUntilInspection));
                    else if(first) Append(FridayPool.Pick(visitor.run,report,"HELLO"));
                    Append(FridayPool.Pick(visitor.run,report,"BUY"));
                    visitor.farewell=FridayPool.Pick(visitor.run,report,"LEAVE");
                }
                tail.SetEndAction(() =>
                {
                    if (!visitor.Owns() || !visitor.visit.Open()) return;
                    visitor.Trace("buy");
                    reportPhase("buy");
                });
            });
            return c;
        }

        private LunVisitor(PlayerStore store, string route, int rank, Action<StoreClient, string> purchase)
        {
            if (route != LunLines.White && route != LunLines.Grey) throw new ArgumentException(nameof(route));
            this.store = store;
            slot = store.saveSlotId;
            run = store.runID;
            this.rank = rank;
            helpAvailable = rank > 0;
            client = new StoreClient { identifier = "plotlun_fri", displayName = "伦警官",
                spriteName = "officer_lun", bubbleColor = "sec", clientIntent = StoreClient.ClientIntent.BUY };
            ModHelper.SetClientSource(client, Main.ModId);
            StoreClientFactionSetup.InitSecurity(client);
            purchase(client, route);
            client.mainDialogue.SetText(client.displayName, route == LunLines.Grey ? "[灰线开场]" : "[白线开场]")
                .SetEndAction(() => { if (Owns() && visit.Open()) { Trace("buy"); reportPhase?.Invoke("buy"); } });
            client.acceptDealDialogue = Line("[成交]");
            client.allDoneDialogue = Menu(1);
            client.onItemBought = (item, price) => { if (Owns()) Trace("bought=" + price + " budget=" + client.GetBudget()); };
            client.OnDismiss = () => { retired = true; Trace("dismiss"); reportPhase?.Invoke(null); };
            client.CompleteClientCreation(false);
            client.dismissable = true;
            client.CanReturn = client.CanReturnAsBuyer = false;
            client.isNoContributeToEvidence = true;
            client.tradeReputationMultiplier = 0;
            client.tryInterceptDismiss = Bell;
            Trace("created route=" + route + " rank=" + rank);
        }

        private bool Owns()
        {
            if (retired || PlayerStore.Instance != store || store.saveSlotId != slot || store.runID != run) return false;
            var current = store.currentClientInstance;
            if (current == null || current.GetClientBlueprint() != client) return false;
            if (instance == null) instance = current;
            return current == instance;
        }

        private void Trace(string action) => Debug.Log($"[M2] f={Time.frameCount} slot={slot} menu={visit.MenuNumber} {action}");
        private Dialogue Line(string text) => new Dialogue().SetText(client.displayName, text);

        // DisplayChoice reads Item2.plainText. SelectChoice advances to Item2.nextDialogue.
        private Dialogue Choice(Dialogue parent, string icon, string label, Dialogue next, Action action, Func<bool> enabled = null)
        {
            var caption = Line(label);
            caption.SetNextDialogue(next);
            parent.AddChoice(DirectoryMaster.Item(icon), label, label, caption, action, enabled);
            return caption;
        }

        private bool Bell()
        {
            if (!Owns()) return false;
            client.tryInterceptDismiss = Bell;
            Trace("bell " + visit.Phase);
            if (visit.Phase != LunVisit.Step.Buy || !visit.RequestMenu()) return true;
            bool started = false;
            try { started = DialogUIManager.Instance.StartDialogue(Menu(1), false); }
            finally { if (!started) visit.RequestFailed(); }
            return true;
        }

        // Populate on entry, after the previous choice has updated the visit.
        // This keeps "cancel" loops lazy and never replaces currentDialog in SelectChoice.
        private Dialogue Menu(int number)
        {
            var menu = Line(number == 1 ? "[最近怎么样？]" : "还有事吗？");
            return menu.SetStartAction(() => {
                if (!Owns() || !visit.ShowMenu(number)) return;
                if (number == 1) reportPhase?.Invoke("nearness");
                client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
                if(arrival!=null)
                {
                    client.willAcceptItem=_=>false;
                    client.onItemAddedToWeighted=_=>{};
                }
                NegociationUIManager.Instance?.CloseUI();
                if (helpAvailable && visit.CanOfferHelp(rank)) AddBranch(menu, number, LunVisit.Step.Help);
                if (!visit.HandoffUsed) AddBranch(menu, number, LunVisit.Step.Handoff);
                var goodbye = Line(farewell).SetEndAction(() => {
                    if (Owns() && visit.Phase == LunVisit.Step.Exit)
                        DialogUIManager.Instance.StartCoroutine(Leave());
                });
                Choice(menu, "cup_noodle", "没事", arrival==null?goodbye:SayPlayer("没什么事。",goodbye),
                    () => { if (Owns() && visit.Leave(number)) Trace("exit"); });
                Trace($"shown help={helpAvailable && visit.CanOfferHelp(rank)} handoff={!visit.HandoffUsed}");
            });
        }

        private void AddBranch(Dialogue menu, int number, LunVisit.Step step)
        {
            bool help = step == LunVisit.Step.Help;
            string name = help ? "需要帮助" : "交违禁品";
            if(arrival!=null)
            {
                if(help) Help(menu,number);
                else Submit(menu,number);
                return;
            }
            var child = Line("[" + name + " · 演示，无结算]");
            Choice(menu, help ? "cat_bar" : "dream_dust", name, arrival==null?child:SayPlayer("我这里有些违禁品想上交。",child), () => {
                if (!Owns()) return;
                if (help ? helpAvailable && visit.BeginHelp(number, rank) : visit.BeginHandoff(number)) Trace("enter " + step);
            });
            void Return(bool accept)
            {
                if (Owns() && visit.ReturnFromChoice(number, step, accept)) Trace((accept ? "preview " : "cancel ") + step);
            }
            Choice(child, "cat_bar", help ? "帮助演示" : "上缴演示", Menu(number + 1), () => Return(true));
            if (help)
                Choice(child, "dream_dust", "好感不足", Line("-"), null, () => false);
            Choice(child, "cup_noodle", "算了", Menu(number + 1), () => Return(false));
        }

        private IEnumerator Leave()
        {
            yield return null;
            if (Owns() && visit.Finish()) store.DismissCurrentClient(false, true, true);
        }
    }
}
