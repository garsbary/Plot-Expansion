#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private IEnumerator Reoffer(SaveSessionToken t,PlayerStore p)
        {
            var ui=DialogUIManager.Instance;
            var station=StoreStation.Instance;
            var table=EmporiumEntry.Instance.backInvinvElement;
            if(p.devMode || p.storeClientData.lunAddictionLevel!=0 || table.childItems.Count!=0) yield break;
            void Note(string stage)
            {
                if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) return;
                Debug.Log($"[retry] D{station.dayCounter} {stage} native={p.storeClientData.lunAddictionLevel} healing={s.D12MedicalSold} mask={s.EarlyTradeMask} favor={s.Favor} line={s.Line} addiction={s.Addiction} low={s.LowPotencyFeedbackPending} table={table.childItems.Count}");
            }
            bool pills=scenario=="offers120";
            if(pills)
            {
                foreach(string name in new[]{"energy_credit_ext","energy_credit_dis","pink_injector","pure_white_injector","dream_dust","fanta_pill","caffeine_pill"})
                {
                    var sample=DirectoryMaster.Item(name);
                    int Power(string tag)=>sample.GetTagReadonly("power_source_item_"+tag).GetInt();
                    if(sample.IsTag("power_source_item"))
                    {
                        sample.ModifyTag("power_source_item_energy",v=>v.SetInt(name=="energy_credit_dis"?250:42),false);
                        Note($"cell={name} max={Power("max_energy")} remaining={Power("energy")} type={sample.IsGameItemType("ENERGY_CELL")}");
                        continue;
                    }
                    long before=sample.GetCurrentValue();
                    sample.SetUnitCount(2);
                    Note($"model={name} kind={ClassifyDrug(sample)} cost={before} count={sample.unitCount} new={sample.GetCurrentValue()} negotiated={sample.GetNegociatedValue()}");
                    sample.DisableTag("NARCOTIC",false);
                    Note($"modified={name} type={sample.IsGameItemType("NARCOTIC")} label={sample.IsTag("NARCOTIC")} kind={ClassifyDrug(sample)}");
                }
            }
            foreach(int d in pills?new[]{12,16,21}:new[]{12,16,21,29})
            {
                if(!Valid(t) || p.currentClientInstance!=null || table.childItems.Count!=0) yield break;
                station.dayCounter=d;
                Dawn();
                if(d==12)
                {
                    StoreShutterButton.Instance.OnClick();
                    yield return new WaitForSecondsRealtime(5);
                }
                if(!Valid(t) || p.storeState!=PlayerStore.StoreState.OPEN || station.dayCounter!=d) yield break;
                var m=p.storeClientManager;
                if(d==29 && !Change(t,s=>s.LowPotencyFeedbackPending=true)) yield break;
                if(d==16) m.CheckStoryLineOfficerLun();
                if(d!=12) Generate(m);
                var id=d==12?LunSchedule.Shot:d==16?LunSchedule.Duty:d==21?LunSchedule.Medical:LunSchedule.Night;
                var c=scheduled;
                if(c==null || c.identifier!=id || !p.CanNextClient() || !m.clientStack.Remove(c))
                { Note("absent "+id); yield break; }
                m.clientStack.Insert(0,c);
                p.TryCallNextClient();
                bool Current()=>Valid(t) && station.dayCounter==d && p.currentClientInstance?.GetClientBlueprint()==c;
                int quiet=0;
                bool seen=false;
                for(int i=0;i<100 && quiet<5;i++)
                {
                    yield return new WaitForSecondsRealtime(.35f);
                    if(!Valid(t)) yield break;
                    if(!Current()) continue;
                    if(ui.currentDialog==null) { if(d!=29 || seen) quiet++; }
                    else if(ui.currentDialog.choices?.Count>0) { Note("choice"); yield break; }
                    else { seen=true; quiet=0; ui.OnAdvancePressed(); }
                }
                if(!Current() || quiet<5) { Note("not-ready"); yield break; }
                Note("ready "+id);
                if(d==29)
                {
                    Resources.FindObjectsOfTypeAll<StoreBell>().First(x=>x.gameObject.scene.isLoaded).OnClick();
                    for(int i=0;i<24 && Current();i++)
                    {
                        yield return new WaitForSecondsRealtime(.4f);
                        if(Current() && ui.currentDialog!=null) ui.OnAdvancePressed();
                    }
                    yield return new WaitForSecondsRealtime(3);
                    if(Valid(t) && p.currentClientInstance==null) { Generate(m); Note("departed repeat="+m.clientStack.Any(x=>x.identifier==id)); }
                    else Note("departure-unconfirmed");
                    yield break;
                }
                var x=DirectoryMaster.Item(pills?"fanta_pill":"pure_white_injector");
                if(pills)
                {
                    Note($"pill allowed={c.IsClientBuyingThisItem(x)} price={x.GetNegociatedValue()} budget={c.GetBudget()} purity={ChemicalProductHelper.GetPurity(x)} toxic={ChemicalFeedbackHelper.IsToxic(x)}");
                    if(ChemicalFeedbackHelper.IsToxic(x)) yield break;
                }
                GeneralHelper.SetItemOwned(x,true);
                int cash=p.playerCash,budget=c.GetBudget();
                GraphUtils.TryAcceptAll(table,x,-1);
                if(!table.childItems.Contains(x) || !table.Expel(x)) yield break;
                yield return new WaitForSecondsRealtime(.6f);
                if(!Current() || table.childItems.Count!=0 || cash!=p.playerCash || budget!=c.GetBudget()) yield break;
                Note("withdrawn");
                GraphUtils.TryAcceptAll(table,x,-1);
                yield return new WaitForSecondsRealtime(.6f);
                if(!Current() || !table.childItems.Contains(x)) yield break;
                for(int i=0;pills && i<25 && Current() && ui.currentDialog!=null;i++)
                {
                    ui.OnAdvancePressed();
                    yield return new WaitForSecondsRealtime(.4f);
                }
                if(!Current()) yield break;
                p.currentNegociatedItem=x;
                var neg=NegociationUIManager.Instance;
                neg.OpenUI();
                yield return new WaitForSecondsRealtime(1);
                if(!Current() || !neg.IsOpen || !table.childItems.Contains(x)) yield break;
                Note("neg-open frame="+Time.frameCount);
                if(!p.CanSellThisItem(x,false)) { Note("refused"); yield break; }
                p.SellItemFromTable();
                if(!Current() || table.childItems.Count!=0 || p.playerCash<=cash) { Note("sale-incomplete"); yield break; }
                Note($"sold cash={p.playerCash-cash} debit={budget-c.GetBudget()}");
                neg.OnSellAllClick();
                if(!Current()) yield break;
                Note($"sell-all frame={Time.frameCount} cash={p.playerCash-cash} debit={budget-c.GetBudget()}");
                if(neg.IsOpen) neg.CloseUI();
                p.DismissCurrentClient(false,true,true);
                if(!Valid(t)) yield break;
                c.OnItemBought(DirectoryMaster.Item(x.identifier),30);
                Note($"force-late cash={p.playerCash-cash} debit={budget-c.GetBudget()}");
                yield return new WaitForSecondsRealtime(4);
            }
        }
    }
}
#endif
