using System;
using System.Collections;
using System.Collections.Generic;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunVisitor
    {
        private IEnumerator ObservePayment(Func<bool> active)
        {
            var table=EmporiumEntry.Instance.backInvinvElement;
            var seen=new HashSet<GameItem>(table.childItems);
            while(active())
            {
                seen.RemoveWhere(x=>!table.childItems.Contains(x));
                foreach(var x in table.childItems.ToArray())
                {
                    if(x==null || !seen.Add(x)) continue;
                    try
                    {
                        var kind=LunScheduler.ClassifyDrug(x);
                        if(kind!=LunPurchase.Drug.General && kind!=LunPurchase.Drug.Strong) continue;
                        var f=x.FindItemFeatureByCategory("CATEGORY_CHEMICAL_PURITY");
                        bool mismatch=f?.realCondition!=null && f.GetCurrentItemCondition()!=null &&
                            f.realCondition.identifier!=f.GetCurrentItemCondition().identifier;
                        string id=mismatch?"LEN-BUY-LABEL":x.IsTag("CHEMICAL_PRODUCT_PURITY_TAG") &&
                            ChemicalProductHelper.GetPurity(x)==0?"LEN-BUY-PURITY":null;
                        if(id==null) continue;
                        Trace(id);
                        DialogUIManager.Instance.PlayClientSingleText(ServiceLines.Text(id));
                    }
                    catch(Exception ex) { UnityEngine.Debug.LogWarning("[PlotExpansion] remark "+ex.Message); }
                }
                yield return null;
            }
        }

        private void Submit(Dialogue menu,int number)
        {
            bool Active()=>Owns() && visit.Phase==LunVisit.Step.Handoff && visit.MenuNumber==number &&
                !visit.MenuPending && StoreStation.GetDayCounter()==arrival.Day;
            Dialogue Prompt(string text)
            {
                var prompt=Line(text);
                return prompt.SetStartAction(()=>{
                    if(!Active()) return;
                    int ticket=++page;
                    bool Current()=>ticket==page && Active();
                    Dialogue confirm=null;
                    confirm=Choice(prompt,"cat_bar","确认上缴",null,()=>{
                        if(!Current() || isolated) return;
                        long retained=0;
                        bool effective=false,weak=false;
                        var result=new CounterPayment().Confirm(0,total=>{
                            bool staged=false;
                            return Current() && write(s=>staged=LunRules.StageHandoff(s,arrival.Day,
                                checked((int)(total-retained)),effective,weak)) && staged;
                        },x=>x.IsTag("CONTRABAND_ITEM_TAG") || x.IsTag("STOLEN_TAG"),(x,value)=>{
                            if(!LunRules.KeepsHandoff(arrival.Line,arrival.Tier,LunScheduler.ClassifyDrug(x))) return;
                            if(!CounterPayment.ReadEffects(x,out bool model,out int effect,out bool toxic) || toxic)
                                throw new InvalidOperationException("unsafe private item");
                            retained=checked(retained+value);
                            effective|=!model || effect>=2;
                            weak|=model && effect==1;
                        });
                        Trace("handoff "+result);
                        page++;
                        bool ok=result==Delivery<GameItem>.Result.Accepted;
                        if(result==Delivery<GameItem>.Result.Quarantined) isolated=true;
                        if(ok || isolated)
                        {
                            visit.ReturnFromChoice(number,LunVisit.Step.Handoff,ok);
                            confirm.SetNextDialogue(Line(ok?"东西我带走了，感谢你的配合。":"[上缴异常，已停止重试]").SetNextDialogue(Menu(number+1)));
                        }
                        else confirm.SetNextDialogue(Prompt(result!=Delivery<GameItem>.Result.Short?"[上缴未完成，请检查柜台]":
                            EmporiumEntry.Instance.backInvinvElement.childItems.Count==0?"你总得先把东西拿出来吧？":"这些都是合法商品，你留着卖吧。"));
                    },()=>Current() && !isolated);
                    Choice(prompt,"cup_noodle","算了",Menu(number+1),()=>{
                        if(Current() && visit.ReturnFromChoice(number,LunVisit.Step.Handoff,false)) page++;
                    });
                });
            }
            Choice(menu,"dream_dust","交违禁品",SayPlayer("我这里有些违禁品想上交。",Prompt("行，放柜台上吧。")),
                ()=>{ if(Owns() && visit.BeginHandoff(number)) Trace("enter Handoff"); },()=>!isolated);
        }
    }
}
