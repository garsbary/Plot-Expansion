#if P0_BATCH
using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator StoryTest(SaveSessionToken t, PlayerStore p)
        {
            var table = EmporiumEntry.Instance.backInvinvElement;
            if (table.childItems.Count != 0) yield break;
            StoreStation.Instance.dayCounter = 12;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            var m = p.storeClientManager;
            void Facts(string label)
            {
                if (service.TryCopyState(t,out var s,out _))
                    Record($"{label} spoken={s.D12RefusalSpoken} drug={s.D12MedicalSold} report={s.AssailantReported}");
            }
            foreach (int day in new[]{12,13,16})
            {
                if (!Valid(t) || p.currentClientInstance != null || table.childItems.Count!=0) yield break;
                if (day != 12)
                {
                    StoreStation.Instance.dayCounter = day;
                    m.CheckStoryLineOfficerLun();
                    Generate(m);
                }
                var id = day==12 ? LunSchedule.Shot : day==13 ? "lunCriminel" : LunSchedule.Duty;
                var c = m.clientStack.Find(x=>x.identifier==id);
                Facts($"story={id} present={c!=null}");
                if (c==null) yield break;
                if (day==13)
                {
                    // Synthetic signals only. Never call OnCustomerReported or award/penalize.
                    c.onCaptureAction?.Invoke();
                    Facts("capture-only");
                    if (scenario=="story")
                    {
                        c.reported=true;
                        c.onReportAction?.Invoke();
                        Facts("report-only");
                        c.onCaptureAction?.Invoke();
                        Facts("report-capture");
                    }
                    continue;
                }
                if (!p.CanNextClient()) yield break;
                m.clientStack.Remove(c);
                m.clientStack.Insert(0,c);
                bool opened=false;
                var end=c.mainDialogue;
                while(end.nextDialogue!=null) end=end.nextDialogue;
                end.endAction+=()=>opened=true;
                p.TryCallNextClient();
                for (int n=0;n<350 && !opened && Valid(t);n++) yield return new WaitForSecondsRealtime(.1f);
                yield return new WaitForSecondsRealtime(.6f);
                bool Active()=>Valid(t) && p.currentClientInstance?.GetClientBlueprint()==c;
                if (!Active() || !opened) yield break;
                Facts("opening-complete");
                if (day==12 && scenario=="story")
                {
                    foreach (var name in new[]{"dream_dust","fanta_pill"})
                    {
                        var item=DirectoryMaster.Item(name);
                        GeneralHelper.SetItemOwned(item,true);
                        GraphUtils.TryAcceptAll(table,item,-1);
                        yield return new WaitForSecondsRealtime(3);
                        if (!Active() || !table.childItems.Contains(item)) yield break;
                        p.currentNegociatedItem=item;
                        bool can=p.CanSellThisItem(item,false);
                        Facts($"item={name} can={can} budget={c.GetBudget()}");
                        if (can!=(name=="dream_dust")) yield break;
                        p.SellItemFromTable();
                        yield return new WaitForSecondsRealtime(3);
                        if (!Active()) yield break;
                        Facts($"after={name} remains={table.childItems.Contains(item)}");
                        if (!can && table.Expel(item)) item.Destroy();
                        if (table.childItems.Count!=0) yield break;
                    }
                }
                p.TryPlayerDismissCurrentClient(false);
                yield return new WaitForSecondsRealtime(6);
                if (!Valid(t)) yield break;
                Facts("after bell active="+Active());
                if (Active()) yield break;
            }
        }
    }
}
#endif
