#if S07
using System.Collections.Generic;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunVisitor
    {
        bool probeEnabled;
        int round;
        readonly List<GameItem> samples = new List<GameItem>();
        GameInventory Table => EmporiumEntry.Instance.backInvinvElement;
        bool Active(int n) => this == test && Owns() && visit.MenuNumber == n && visit.Phase == LunVisit.Step.Handoff;
        void Record(string text)
        {
            var sec = store.secData;
            Debug.Log($"[S07] f={Time.frameCount} round={round} {text} table={Table.childItems.Count} cash={store.playerCash} crime={string.Join(",",sec.crimeAmount)} evidence={sec.evidenceLevel} rep={string.Join(",",store.storeReputations.Select(x => x.GetReputationExact()))}");
        }

        GameItem Place(string id, bool stolen = false)
        {
            var item = DirectoryMaster.Item(id);
            if (stolen) StolenHelper.InitStolenItem(item, 60);
            GeneralHelper.SetItemOwned(item, true);
            samples.Add(item);
            GraphUtils.TryAcceptAll(Table, item, -1);
            Record($"place={item.identifier} owned={GeneralHelper.IsItemEffectivelyOwned(item)} direct={Table.childItems.Contains(item)} contraband={item.IsTag("CONTRABAND_ITEM_TAG")} stolen={item.IsTag("STOLEN_TAG")}");
            return item;
        }

        bool Eligible(GameItem item) => samples.Contains(item) && item.parentInventory == Table &&
            GeneralHelper.IsItemEffectivelyOwned(item) && item.FindAllChildItems().Count == 0 &&
            (item.IsTag("CONTRABAND_ITEM_TAG") || item.IsTag("STOLEN_TAG"));

        void Prepare()
        {
            samples.Clear();
            round++;
            Record("enter");
            if (Table.childItems.Count != 0) return;
            if (round == 2) Place("cat_bar");
            if (round == 3)
            {
                var bag = Place("backpack_small", true);
                var child = DirectoryMaster.Item("dream_dust");
                GeneralHelper.SetItemOwned(child, true);
                GraphUtils.TryAcceptAll(bag, child, -1);
                Record($"nested={bag.FindAllChildItems().Contains(child)} bagEligible={Eligible(bag)}");
            }
            if (round == 4) Place("dream_dust");
            if (round >= 5)
            {
                Place("dream_dust", true);
                Place("fanta_pill");
                Place("cup_noodle", true);
                Place("cat_bar");
            }
            NegociationUIManager.Instance?.CloseUI();
        }

        void ProbeBranch(Dialogue menu, int n)
        {
            var child = Line("[S07]");
            Choice(menu, "dream_dust", "交违禁品", child, () => {
                if (Owns() && visit.BeginHandoff(n)) Prepare();
            });
            var batch = new S07Batch<GameItem>();
            var result = Line("[S07]").SetNextDialogue(Menu(n + 1));
            void Confirm()
            {
                if (!Active(n) || visit.MenuPending) return;
                var rows = Table.childItems.ToArray();
                var targets = rows.Where(Eligible).ToArray();
                Record($"confirm targets={targets.Length}");
                if (!batch.Run(targets, item => {
                    if (!Active(n) || !Eligible(item)) return null;
                    var id = item.identifier;
                    item.Destroy();
                    bool removed = !Table.childItems.Contains(item) && item is GameItemElement e && e.IsDestroyed();
                    Record($"removed={id} verified={removed}");
                    return removed ? id : null;
                })) return;
                var feedback = batch.Failed ? "partial-stop" : batch.Feedback(true) ??
                    (rows.Length == 0 ? "empty" : targets.Length == 0 && rows.All(x => !x.IsTag("STOLEN_TAG") && !x.IsTag("CONTRABAND_ITEM_TAG")) ? "legal" : "blocked");
                result.SetText(client.displayName, "[" + feedback + "]");
                bool replay = batch.Run(targets, _ => { throw new System.Exception("duplicate"); });
                Record($"feedback={feedback} taken={batch.Taken} replay={replay} repeatFeedback={batch.Feedback(true) != null}");
                visit.ReturnFromChoice(n, LunVisit.Step.Handoff, batch.Failed || batch.Taken > 0);
                DialogUIManager.Instance.StartCoroutine(Audit(n));
            }
            Choice(child, "dream_dust", "确认上缴", result, Confirm);
            Choice(child, "cup_noodle", "算了", Menu(n + 1), () => {
                if (!Active(n) || visit.MenuPending) return;
                Record("cancel-before");
                foreach (var item in samples)
                    if (item.parentInventory == Table && GeneralHelper.IsItemEffectivelyOwned(item))
                        GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, item, -1);
                Record($"cancel-after inInventory={samples.Count(x => x.parentInventory == EmporiumEntry.Instance.invElement)}");
                visit.ReturnFromChoice(n, LunVisit.Step.Handoff, false);
            });
        }

        System.Collections.IEnumerator Audit(int n)
        {
            yield return null;
            if (Owns() && visit.MenuNumber == n)
                Record("next-frame remaining=" + string.Join(",",Table.childItems.Select(x => x.identifier)));
        }
    }
}
#endif
