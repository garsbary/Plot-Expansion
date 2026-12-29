#if P0_BATCH
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        // One real shop session, synthetic dates. Never initiate an inspection.
        private IEnumerator ProbePurchase(SaveSessionToken t, PlayerStore p)
        {
            const string pill = "fanta_pill";
            var table = EmporiumEntry.Instance.backInvinvElement;
            if (table.childItems.Count != 0) yield break;
            StoreStation.Instance.dayCounter = 11;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(4);
            var m = p.storeClientManager;
            var ui = NegociationUIManager.Instance;
            foreach (var day in new[]{11,12,16,23})
            {
                if (!Valid(t) || p.currentClientInstance != null || table.childItems.Count != 0) yield break;
                StoreStation.Instance.dayCounter = day;
                if (day != 11)
                {
                    BeforeStory(m);
                    m.CheckStoryLineOfficerLun();
                    Generate(m);
                }
                string id = day==11 ? "officerLunVisit" : day==12 ? LunSchedule.Shot :
                    day==16 ? LunSchedule.Duty : LunSchedule.Medical;
                var c = m.clientStack.Find(x=>x.identifier==id);
                Record($"target={id} present={c!=null} next={p.CanNextClient()}");
                if (c==null || !p.CanNextClient()) yield break;
                var control=m.clientStack.FirstOrDefault(x=>x!=c && x.clientBlackIdList!=null);
                bool? original = control?.clientBlackIdList.Contains(pill);
                c.clientBlackIdList.Add(pill);
                m.clientStack.Remove(c);
                m.clientStack.Insert(0,c);
                bool opened=false, locked=false;
                var end=c.mainDialogue;
                while(end.nextDialogue!=null) end=end.nextDialogue;
                end.endAction+=()=>opened=true;
                p.TryCallNextClient();
                for (int n=0; n<350 && !opened && Valid(t); n++) yield return new WaitForSecondsRealtime(.1f);
                yield return new WaitForSecondsRealtime(.6f);
                var instance=p.currentClientInstance;
                bool Active()=>Valid(t) && instance!=null && p.currentClientInstance==instance &&
                    instance.GetClientBlueprint()==c && StoreStation.GetDayCounter()==day;
                if (!Active() || !opened) {Record("opening incomplete"); yield break;}
                int hits=0, bought=0;
                c.onItemBought+=(item,price)=>bought++;
                // CompleteSecClient appends a native inspection delegate. Appending our
                // observer after it would still start enforcement on this sample.
                var sample=DirectoryMaster.Item(pill);
                var weighted=c.onItemAddedToWeighted;
                var front=c.onItemAddedToClient;
                var showcase=c.OnItemAddedToShowcase;
                c.onItemAddedToClient=item=>{if(item!=sample) front?.Invoke(item);};
                c.OnItemAddedToShowcase=item=>{if(item!=sample) showcase?.Invoke(item);};
                c.onItemAddedToWeighted=item=>{
                    if(item!=sample) {weighted?.Invoke(item);return;}
                    if(!Active() || item.identifier!=pill) return;
                    hits++;
                    if(locked) return;
                    locked=true;
                    if(day==12)
                    {
                        var text=new Dialogue().SetText(c.displayName,"[D12 不感兴趣]");
                        text.SetStartAction(()=>{ if(Active()) Change(t,s=>s.D12RefusalSpoken=true); });
                        Record("refusal-start="+DialogUIManager.Instance.StartDialogue(text,false));
                    }
                    else Record("inspection-intent-only");
                };
                GeneralHelper.SetItemOwned(sample,true);
                Record($"before budget={c.GetBudget()} med={sample.IsGameItemType("MEDICAL")} narc={sample.IsGameItemType("NARCOTIC")}");
                for(int i=0;i<2;i++)
                {
                    if(!Active()) yield break;
                    GraphUtils.TryAcceptAll(table,sample,-1);
                    if(!table.childItems.Contains(sample)) {Record("placement failed");yield break;}
                    p.currentNegociatedItem=sample;
                    var frame=Time.frameCount;
                    bool refuse=c.IsClientRefusingItem(sample,false);
                    bool buys=c.IsClientBuyingThisItem(sample);
                    bool can=p.CanSellThisItem(sample,false);
                    if(can || buys || !refuse) {Record("guard failed");yield break;}
                    p.SellItemFromTable();
                    if(i==1)
                    {
                        ui.SellMultiple(new List<GameItem>{sample},true);
                        ui.TrySellItem();
                    }
                    Record($"attempt={i} hits={hits} sameFrame={Time.frameCount==frame} refused={refuse} buys={buys} can={can} budget={c.GetBudget()} bought={bought} remains={table.childItems.Contains(sample)} other={control?.identifier} unchanged={control!=null && original==control.clientBlackIdList.Contains(pill)}");
                    if(!table.childItems.Contains(sample) || bought!=0) yield break;
                    yield return new WaitForSecondsRealtime(1.8f);
                    if(!Active() || !table.Expel(sample)) yield break;
                    ui.CloseUI();
                    Record("withdrawn="+!table.childItems.Contains(sample));
                    yield return null;
                }
                sample.Destroy();
                c.onItemAddedToWeighted=weighted;
                c.onItemAddedToClient=front;
                c.OnItemAddedToShowcase=showcase;
                if(day==12)
                {
                    foreach(var name in new[]{"caffeine_pill","bandage_item"})
                    {
                        if(!Active()) yield break;
                        var drug=DirectoryMaster.Item(name);
                        if(drug.identifier!=name || !drug.IsGameItemType("MEDICAL")) yield break;
                        GeneralHelper.SetItemOwned(drug,true);
                        GraphUtils.TryAcceptAll(table,drug,-1);
                        yield return new WaitForSecondsRealtime(.6f);
                        if(!Active() || !table.childItems.Contains(drug) || !p.CanSellThisItem(drug,false)) {Record("medical blocked "+name);yield break;}
                        p.currentNegociatedItem=drug;
                        p.SellItemFromTable();
                        if(service.TryCopyState(t,out var facts,out _))
                            Record($"sold={name} bought={bought} budget={c.GetBudget()} spoken={facts.D12RefusalSpoken} medical={facts.D12MedicalSold}");
                        yield return new WaitForSecondsRealtime(2);
                    }
                }
                if(!Active()) yield break;
                ui.CloseUI();
                p.TryPlayerDismissCurrentClient(false);
                yield return new WaitForSecondsRealtime(3);
                if(!Valid(t)) yield break;
                Close();
                Record("done="+id);
            }
            StoreStation.Instance.dayCounter=26;
            Generate(m);
            Record("white-queue");
        }
    }
}
#endif
