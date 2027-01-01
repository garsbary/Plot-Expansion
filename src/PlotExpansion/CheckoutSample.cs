#if P0_BATCH
using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator Checkout(SaveSessionToken t,PlayerStore p)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            if(!Valid(t) || p.devMode || table.childItems.Count!=0) yield break;
            GameItem Put(string id)
            {
                var item=DirectoryMaster.Item(id);
                GeneralHelper.SetItemOwned(item,true);
                GraphUtils.TryAcceptAll(table,item,-1);
                return item;
            }
            int cash=p.playerCash;
            var legal=Put("caffeine_pill");
            var a=Put("pink_injector");
            var b=Put("pure_white_injector");
            bool Here(GameItem x)=>table.childItems.Contains(x) && x.unitCount==1;
            if(!Here(a) || !Here(b) || !Here(legal)) yield break;
            var tx=new CounterPayment();
            int calls=0;
            bool Commit(long total)
            {
                Debug.Log($"[svc] amount={total} legal={Here(legal)} a={Here(a)} b={Here(b)}");
                return ++calls==2 && Valid(t);
            }
            void Run(int price)
            {
                var result=tx.Confirm(price,Commit);
                Debug.Log($"[svc] need={price} result={result} count={table.childItems.Count} a={Here(a)} b={Here(b)} legal={Here(legal)} calls={calls} cash={p.playerCash-cash}");
            }
            Run(100);
            Run(50);
            yield return new WaitForSecondsRealtime(1);
            if(!Valid(t) || !Here(a) || !Here(b) || !Here(legal) || calls!=1) yield break;
            Run(50);
            Run(50);
            if(!Here(legal) || table.childItems.Count!=1 || !table.Expel(legal)) yield break;
            legal.Destroy();
            if(!Valid(t) || table.childItems.Count!=0) yield break;

            var station=StoreStation.Instance;
            station.dayCounter=21;
            Dawn();
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(5);
            if(!Valid(t) || scheduled?.identifier!=LunSchedule.Medical || p.currentClientInstance!=null) yield break;
            var c=scheduled;
            var m=p.storeClientManager;
            if(!m.clientStack.Remove(c)) yield break;
            m.clientStack.Insert(0,c);
            p.TryCallNextClient();
            var ui=DialogUIManager.Instance;
            bool Current()=>Valid(t) && p.currentClientInstance?.GetClientBlueprint()==c;
            for(int i=0;i<40;i++)
            {
                yield return new WaitForSecondsRealtime(.35f);
                if(!Valid(t)) yield break;
                if(Current() && ui.currentDialog!=null) ui.OnAdvancePressed();
            }
            if(!Current() || table.childItems.Count!=0) yield break;
            for(int i=0;i<24;i++)
            {
                var item=DirectoryMaster.Item("fanta_pill");
                if(ChemicalFeedbackHelper.IsToxic(item) || !c.IsClientBuyingThisItem(item)) continue;
                GeneralHelper.SetItemOwned(item,true);
                GraphUtils.TryAcceptAll(table,item,-1);
                if(!Here(item) || !table.Expel(item)) yield break;
                GraphUtils.TryAcceptAll(table,item,-1);
                for(int f=0;f<15;f++)
                {
                    yield return new WaitForSecondsRealtime(.35f);
                    if(!Current()) yield break;
                    if(ui.currentDialog!=null) ui.OnAdvancePressed();
                }
                p.currentNegociatedItem=item;
                if(!Here(item) || !p.CanSellThisItem(item,false) || ChemicalFeedbackHelper.IsToxic(item)) yield break;
                int money=p.playerCash,old=c.GetBudget();
                p.SellItemFromTable();
                if(!Current() || Here(item) || money>=p.playerCash) yield break;
                p.DismissCurrentClient(false,true,true);
                if(service.TryCopyState(t,out var state,out _))
                    Debug.Log($"[svc] D21 safe pill cash={p.playerCash-money} debit={old-c.GetBudget()} line={state.Line} addiction={state.Addiction} mask={state.EarlyTradeMask}");
                yield break;
            }
        }
    }
}
#endif
