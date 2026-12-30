#if P0_BATCH
using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator BudgetTest(SaveSessionToken t,PlayerStore p)
        {
            var table = EmporiumEntry.Instance.backInvinvElement;
            if (table.childItems.Count!=0) yield break;
            StoreStation.Instance.dayCounter=26;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if (!Valid(t) || !p.CanNextClient()) yield break;
            var queue=p.storeClientManager.clientStack;
            var c=queue.Find(x=>x.identifier==LunSchedule.Friday);
            if (c==null) yield break;
            queue.Remove(c);
            queue.Insert(0,c);
            p.TryCallNextClient();
            yield return new WaitForSecondsRealtime(7);
            bool Current()=>Valid(t) && p.currentClientInstance?.GetClientBlueprint()==c;
            if (!Current()) yield break;
            var item=DirectoryMaster.Item("caffeine_pill");
            GeneralHelper.SetItemOwned(item,true);
            int value=(int)item.GetNegociatedValue();
            if (value<2) yield break;
            c.OverrideBudget(value-1);
            int hit=0;
            c.onItemBought+=(sold,paid)=>Record($"callback frame={Time.frameCount} count={++hit} budget={c.GetBudget()} paid={paid}");
            GraphUtils.TryAcceptAll(table,item,-1);
            yield return new WaitForSecondsRealtime(2);
            if (!Current() || !table.childItems.Contains(item)) yield break;
            var neg=NegociationUIManager.Instance;
            p.currentNegociatedItem=item;
            neg.OpenUI();
            Record($"over price={value} budget={c.GetBudget()} can={p.CanSellThisItem(item,false)} ignoreBudget={p.CanSellThisItem(item,true)}");
            if (p.CanSellThisItem(item,false) || !p.CanSellThisItem(item,true)) yield break;
            p.SellItemFromTable();
            yield return new WaitForSecondsRealtime(1);
            if (!Current() || !table.childItems.Contains(item)) yield break;
            var panel=UnityEngine.Object.FindObjectOfType<NegotiationTabletFrame>();
            if (panel==null || !panel.confirmRoot.activeInHierarchy) { Record("no prompt");yield break; }
            neg.OnConfirmPanelNo();
            Record($"decline prompt={panel.confirmRoot.activeInHierarchy} count={hit} budget={c.GetBudget()}");
            p.SellItemFromTable();
            yield return new WaitForSecondsRealtime(1);
            if (!Current() || !panel.confirmRoot.activeInHierarchy || table.childItems.Count!=1 ||
                !table.childItems.Contains(item)) yield break;
            Record("accept frame="+Time.frameCount);
            neg.OnConfirmPanelYes();
            Record($"same frame={Time.frameCount} count={hit} budget={c.GetBudget()} remains={table.childItems.Contains(item)}");
            yield return new WaitForSecondsRealtime(6);
            if (!Current()) yield break;
            var ui=DialogUIManager.Instance;
            Record($"after choices={ui.currentDialog?.choices?.Count} count={hit}");
            if (ui.currentDialog?.choices?.Count==2) ui.SelectChoice(1);
            yield return new WaitForSecondsRealtime(5);
            if (!Valid(t)) yield break;
            Record("budget exit="+(p.currentClientInstance==null));
            if (neg.IsOpen) neg.CloseUI();
        }
    }
}
#endif
