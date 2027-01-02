using System;
using PlotExpansion.Core;

namespace PlotExpansion
{
    internal sealed partial class LunVisitor
    {
        private FridayReport arrival;
        private Func<LunState> read;
        private Func<Action<LunState>,bool> write;
        private int page;
        private bool isolated;
        private static readonly string[] Titles={"盘查替换","收缴物资","证据消除","治安部物资"};
        private static readonly string[] Requests={"下次盘查能由你来负责吗？","能给我弄些收缴来的东西吗？",
            "能帮我处理一些证据吗？","能给我弄些治安部的物资吗？"};
        private static readonly string[] Refusals={"盘查人员的安排，还轮不到我做主。","收缴的东西都有专人保管，我可没那个权限。",
            "那些档案，以我现在的警衔连看都看不到。","你知道治安部的物资管得有多严吗？我可弄不出来。"};

        private Dialogue SayPlayer(string text,Dialogue next) =>
            new Dialogue().SetText("PLAYER",text).SetNextDialogue(next);

        private void Help(Dialogue menu,int number)
        {
            bool grey=arrival.Line==LunLines.Grey;
            bool Active()=>Owns() && visit.Phase==LunVisit.Step.Help && visit.MenuNumber==number &&
                !visit.MenuPending && StoreStation.GetDayCounter()==arrival.Day;
            bool Allowed(int target)=>Active() && !isolated && ServiceOrder.Available(read(),arrival.Day,target);
            bool Stash(int target)=>target!=3 && target!=5 || store.dumpingGroundStashFound;
            Dialogue Back()=>Menu(number+1);
            void Return(bool success)
            {
                if(Active() && visit.ReturnFromChoice(number,LunVisit.Step.Help,success)) page++;
            }
            Dialogue Page()
            {
                var list=Line(grey?"什么事？":"什么事？说来听听。");
                list.SetStartAction(()=>{
                    if(!Active()) return;
                    int ticket=++page;
                    for(int i=2;i<=5;i++)
                    {
                        int target=i;
                        if(!LunRules.CanRequest(rank,arrival.Tier,grey,target)) continue;
                        int fee=LunRules.GetOverreachContrabandValue(rank,target);
                        string label=Titles[i-2]+"（好感 −"+LunRules.GetServiceFavorCost(i)+
                            (fee>0?"，越级 "+fee+" 信用点":"")+"）";
                        var request=SayPlayer(Requests[i-2],null);
                        bool started=false;
                        request.SetStartAction(()=>{
                            if(started || !Active() || ticket!=page) return;
                            started=true;
                            page++;
                            Trace("service request="+target);
                            if(!Allowed(target)) request.SetNextDialogue(Page());
                            else if(!Stash(target))
                            {
                                request.SetNextDialogue(ServiceLines.Chain("LEN-SERVICE-STASH",client.displayName,Page()));
                            }
                            else if(fee==0) request.SetNextDialogue(Finish(target,0,null));
                            else request.SetNextDialogue(read().OverreachOffered?Payment(target,fee):Proposal(target,fee));
                        });
                        Choice(list,"cat_bar",label,request,()=>{},()=>ticket==page && Allowed(target));
                    }
                    Choice(list,"cup_noodle","返回",SayPlayer("算了。",Back()),()=>{if(ticket==page) Return(false);});
                });
                return list;
            }

            Dialogue Proposal(int target,int fee)
            {
                var refusal=Line(Refusals[target-2]);
                var pause=Line("……");
                pause.NextDialogue().SetText(client.displayName,"你这是什么意思？")
                    .SetNextDialogue(SayPlayer("没什么意思。就当是谢谢你帮忙。",Payment(target,fee)));
                var offer=SayPlayer("要不，我再给你留点止痛药？",pause);
                int ticket=page;
                offer.SetStartAction(()=>{
                    if(!Active() || ticket!=page || !Allowed(target) || !Stash(target)) { offer.SetNextDialogue(Page()); return; }
                    page++;
                    if(!write(s=>s.OverreachOffered=true)) offer.SetNextDialogue(Page());
                    else Trace("LEN-OVER-OPT-OFFER");
                });
                Choice(refusal,"cat_bar","尝试用成瘾品贿赂",offer,()=>{},()=>ticket==page && Allowed(target) && Stash(target));
                Choice(refusal,"cup_noodle","算了",SayPlayer("那就算了。",Back()),()=>{if(ticket==page) Return(false);});
                return refusal;
            }

            Dialogue Payment(int target,int fee,string text="……先让我看看你准备了什么。")
            {
                var prompt=Line(text);
                var payment=new CounterPayment();
                prompt.SetStartAction(()=>{
                    if(!Active()) return;
                    int ticket=++page;
                    DialogUIManager.Instance.StartCoroutine(ObservePayment(()=>Active() && ticket==page));
                    Dialogue confirm=null;
                    confirm=Choice(prompt,"cat_bar","确定",null,()=>{
                        if(ticket!=page || !Active()) return;
                        page++;
                        confirm.SetNextDialogue(Finish(target,fee,payment));
                    },()=>ticket==page && Allowed(target) && Stash(target));
                    Choice(prompt,"cup_noodle","算了",Line("这样最好。").SetNextDialogue(Page()),()=>{
                        if(ticket!=page || !Active()) return;
                        payment.Cancel();
                        page++;
                    });
                });
                return prompt;
            }

            Dialogue Finish(int target,int fee,CounterPayment payment)
            {
                string feedback=null;
                bool fatal=false;
                bool Commit(long total,ServicePaymentEffect effect)
                {
                    if(!Allowed(target) || !Stash(target)) return false;
                    bool staged=false;
                    bool committed=write(s=>{
                        feedback=ServiceOrder.Feedback(s,target);
                        staged=ServiceOrder.Stage(s,arrival.Day,target,store.dumpingGroundStashFound,
                            total,unchecked(arrival.Day*31+target),effect);
                    }) && staged;
                    fatal=committed && effect==ServicePaymentEffect.Toxic;
                    return committed;
                }
                if(!Allowed(target) || !Stash(target)) return Page();
                if(payment==null)
                {
                    if(!Commit(0,ServicePaymentEffect.Ineffective)) return Page();
                }
                else
                {
                    var result=payment.ConfirmService(fee,Commit);
                    Trace("payment "+result);
                    if(result==Delivery<GameItem>.Result.Quarantined) isolated=true;
                    if(result!=Delivery<GameItem>.Result.Accepted)
                    {
                        if(!isolated)
                            return Payment(target,fee,result==Delivery<GameItem>.Result.Short?
                                "……这些还不够。":"[未完成，请检查柜台]");
                        Return(false);
                        return Line("[交付异常，已停止重试]").SetNextDialogue(Back());
                    }
                }
                if(fatal)
                {
                    Trace("LEN-OVER-PAYMENT-TERMINAL");
                    if(visit.EndHelp(number)) DialogUIManager.Instance.StartCoroutine(Leave());
                    return null;
                }

                Return(true);
                Trace(feedback);
                return ServiceLines.Chain(feedback,client.displayName,Back());
            }

            Choice(menu,"cat_bar","需要帮助",SayPlayer("有件事想请你帮忙。",Page()),
                ()=>{ if(Owns() && visit.BeginHelp(number,rank)) Trace("enter Help"); });
        }
    }
}
