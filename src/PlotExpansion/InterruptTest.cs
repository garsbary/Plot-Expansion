#if P0_BATCH
using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator InterruptTest(SaveSessionToken t,PlayerStore p,StoreClient c)
        {
            var table = EmporiumEntry.Instance.backInvinvElement;
            var instance = p.currentClientInstance;
            bool Same() => Valid(t) && instance != null && p.currentClientInstance==instance &&
                instance.GetClientBlueprint()==c;
            if (!Same() || table.childItems.Count!=0) yield break;
            var ui = DialogUIManager.Instance;
            var neg = NegociationUIManager.Instance;
            var medicine = DirectoryMaster.Item("caffeine_pill");
            GeneralHelper.SetItemOwned(medicine,true);
            var intro = DirectoryMaster.Item("pink_alt_injector");
            GeneralHelper.SetItemOwned(intro,true);
            Record($"intro eligible={c.IsClientBuyingThisItem(intro)} purity={ChemicalProductHelper.GetPurity(intro)} ordinary={c.IsClientBuyingThisItem(medicine)}");
            if (c.IsClientBuyingThisItem(intro))
            {
                p.currentNegociatedItem=medicine;
                neg.OpenUI();
                Record("neg-before="+neg.IsOpen);
                GraphUtils.TryAcceptAll(table,intro,-1);
                yield return new WaitForSecondsRealtime(3);
                if (!Same() || ui.currentDialog?.choices?.Count!=1) { Record("intro missing"); yield break; }
                ui.InterruptDialog();
                yield return new WaitForSecondsRealtime(1);
                if (!Same() || !service.TryCopyState(t,out var state,out _)) yield break;
                Record($"aborted introduced={state.OkomoxiIntroduced} unlocked={c.IsClientBuyingThisItem(medicine)}");
                if (!table.Expel(intro) || state.OkomoxiIntroduced || !c.IsClientBuyingThisItem(medicine)) yield break;
                GraphUtils.TryAcceptAll(table,intro,-1);
                yield return new WaitForSecondsRealtime(3);
                if (!Same() || ui.currentDialog?.choices?.Count!=1) { Record("retry missing"); yield break; }
                p.TryPlayerDismissCurrentClient(false);
                p.TryPlayerDismissCurrentClient(false);
                Record($"locked same={Same()} neg={neg.IsOpen} accepts={c.IsClientBuyingThisItem(medicine)}");
                if (!Same()) yield break;
                ui.SelectChoice(0);
                yield return new WaitForSecondsRealtime(4);
                if (!Same() || !table.Expel(intro)) yield break;
                GraphUtils.TryAcceptAll(table,intro,-1);
                yield return new WaitForSecondsRealtime(2);
                if (!Same() || !table.Expel(intro)) yield break;
                Record($"replaced prompt={ui.currentDialog?.choices?.Count} resumed={c.IsClientBuyingThisItem(medicine)}");
            }
            intro.Destroy();
            GraphUtils.TryAcceptAll(table,medicine,-1);
            yield return new WaitForSecondsRealtime(2);
            if (!Same() || !table.childItems.Contains(medicine)) yield break;
            p.currentNegociatedItem=medicine;
            if (!p.CanSellThisItem(medicine,false)) { Record("cannot resume"); yield break; }
            p.SellItemFromTable();
            yield return new WaitForSecondsRealtime(3);
            if (!Same() || table.childItems.Count!=0) yield break;
            Record("sold budget="+c.GetBudget());
            var inspection=new VisitInspection();
            // The getter wraps the live preference. Assigning its return value back recurses.
            var policy=new LunPurchase(LunSchedule.ThirdDay,"",0,0);
            var bell=c.tryInterceptDismiss;
            bool Block() { c.tryInterceptDismiss=Block; return true; }
            try
            {
                c.tryInterceptDismiss=Block;
                c.willAcceptItem=item=>false;
                neg.CloseUI();
                var first=inspection.Begin(1,false);
                p.TryPlayerDismissCurrentClient(false);
                Record($"scan={first} repeat={inspection.Begin(1,false)} same={Same()} neg={neg.IsOpen}");
                if (!Same()) yield break;
                inspection.Resolve(1,false);
            }
            finally
            {
                c.tryInterceptDismiss=bell;
                c.willAcceptItem=item=>Evaluate(policy,item)==Offer.Buy;
            }
            var next=DirectoryMaster.Item("bandage_item");
            GeneralHelper.SetItemOwned(next,true);
            GraphUtils.TryAcceptAll(table,next,-1);
            yield return new WaitForSecondsRealtime(2);
            if (!Same() || !table.childItems.Contains(next)) yield break;
            p.currentNegociatedItem=next;
            Record($"clear same={Same()} budget={c.GetBudget()} can={p.CanSellThisItem(next,false)} duplicate={inspection.Begin(1,false)}");
            if (!p.CanSellThisItem(next,false)) yield break;
            p.SellItemFromTable();
            yield return new WaitForSecondsRealtime(3);
            if (!Same() || table.childItems.Count!=0) yield break;
            Record($"second={inspection.Begin(2,false)} repeat={inspection.Begin(2,false)} budget={c.GetBudget()}");
            if (!inspection.Closed) yield break;
            p.DismissCurrentClient(false,true,true);
            yield return new WaitForSecondsRealtime(4);
            if (!Valid(t) || p.currentClientInstance!=null) yield break;
            Record("forced exit");
            var normal=StoreClientList.CreateSpacerClientFoodVariety();
            p.storeClientManager.clientStack.Insert(0,normal);
            p.TryCallNextClient();
            yield return new WaitForSecondsRealtime(7);
            if (!Valid(t) || p.currentClientInstance?.GetClientBlueprint()!=normal || table.childItems.Count!=0) yield break;
            var food=DirectoryMaster.Item("cat_bar");
            GeneralHelper.SetItemOwned(food,true);
            GraphUtils.TryAcceptAll(table,food,-1);
            yield return new WaitForSecondsRealtime(2);
            if (!Valid(t) || p.currentClientInstance?.GetClientBlueprint()!=normal || !table.childItems.Contains(food)) yield break;
            p.currentNegociatedItem=food;
            Record($"control can={p.CanSellThisItem(food,false)} budget={normal.GetBudget()}");
            if (!p.CanSellThisItem(food,false)) yield break;
            p.SellItemFromTable();
            yield return new WaitForSecondsRealtime(3);
            if (!Valid(t) || p.currentClientInstance?.GetClientBlueprint()!=normal) yield break;
            Record($"control remains={table.childItems.Contains(food)} budget={normal.GetBudget()}");
            p.TryPlayerDismissCurrentClient(false);
            yield return new WaitForSecondsRealtime(4);
            if (Valid(t))
            {
                Record("control gone="+(p.currentClientInstance==null));
                if (neg.IsOpen) neg.CloseUI();
            }
        }
    }
}
#endif
