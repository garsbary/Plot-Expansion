using PlotExpansion.Core;
using System.Collections.Generic;
using Tx=PlotExpansion.Core.Delivery<object>;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestDelivery()
        {
            TestChemicalAlternatives();
            foreach(var n in new[]{-1,0,1,2,3,20,101})
                Check("II rounding",System.Math.Max(0,n-n/2-3),ServiceOrder.ReduceEvidence(n,50,3));
            var parcel=Promotions(0);
            foreach(string k in new[]{"L3","L5"})
                parcel.StashDeliveries.Add(new StashDelivery{Kind=k,DeliverDay=36,PoolVersion=1,Seed=9});
            var loot=new List<string>{"unclaimed"};
            foreach(string k in new[]{"L3","L5"})
            {
                bool Send(int d,bool space)=>ServiceOrder.StageDrop(parcel,k,d,x=>{
                    if(!space) return false;
                    loot.Add(x.Kind);
                    return true;
                });
                Check("before Monday",false,Send(35,true));
                Check("no capacity",false,Send(36,false));
                parcel=ReloadWindow(parcel);
                Check("retry",true,Send(36,true));
                parcel=ReloadWindow(parcel);
                Check("after reload",false,Send(37,true));
            }
            Check("append only","unclaimed,L3,L5",string.Join(",",loot));
            foreach(bool grey in new[]{false,true})
            foreach(bool narc in new[]{false,true})
            foreach(bool illegal in new[]{false,true})
            foreach(int tier in new[]{1,2,3})
            {
                var kind=LunPurchase.Classify(narc,narc,illegal,illegal,illegal);
                Check("mod item routing",grey && narc && illegal,LunRules.KeepsHandoff(grey?"grey":"white",tier,kind));
            }
            var hand=Promotions(0,false,"grey");
            hand.ContrabandTotal=499;
            hand.Visit=new VisitSnapshot{Day=33,Kind="fri"};
            Check("mixed handoff",true,LunRules.StageHandoff(hand,33,1,true,false));
            Check("no repeat handoff",false,LunRules.StageHandoff(hand,33,90,true,false));
            Check("only public",(500,1,10,"earned",33),(hand.ContrabandTotal,hand.PendingAddictionDelta,hand.Favor,hand.Opps[2].State,hand.Opps[2].Day));
            Check("defer",0,hand.Rank);
            Check("first white 4","LEN-EVIDENCE-FIRST-W",ServiceOrder.Feedback(Promotions(0),4));
            for(int mask=0;mask<16;mask++)
            {
                Check("legacy service",true,LunStateCodec.TryDeserialize("{\"overreachHistory\":"+mask+"}",out var legacy,out _));
                Check("service evidence",mask>>1,legacy.ServiceHistory);
            }
            foreach(string raw in new[]{"8","-1","true","null","1.1","\"1\""})
                Check("service range",false,LunStateCodec.TryDeserialize("{\"serviceHistory\":"+raw+"}",out _,out _));
            foreach(int cost in new[]{50,100})
            foreach(int value in new[]{49,50,51,99,100,101})
            foreach(int fault in new[]{0,1,2,3,4})
            {
                var tx=new Tx();
                object a=new object(),b=new object(),other=new object();
                var items=new[]{a,other,b};
                var table=new HashSet<object>(items);
                int commits=0;
                Tx.Result Run()=>tx.Confirm(items,cost,x=>x==a?20:x==other?0:value-20,
                    x=>table.Remove(x) && !(x==b && (fault==1 || fault==3)),table.Contains,
                    x=>fault!=3 && table.Add(x),sum=>{
                        Check("reentry",Tx.Result.Busy,Run());
                        if(fault==2) return false;
                        if(fault==4) throw new System.Exception();
                        commits++;
                        return sum==value;
                    });
                bool success=value>=cost && fault==0;
                var expected=value<cost?Tx.Result.Short:success?Tx.Result.Accepted:
                    fault==3?Tx.Result.Quarantined:Tx.Result.Failed;
                Check("transaction "+cost+"/"+value+"/"+fault,expected,Run());
                Check("legal stays",true,table.Contains(other));
                Check("one charge",success?1:0,commits);
                if(expected==Tx.Result.Quarantined) Check("isolated",2,tx.Unrestored.Count);
                else Check("same objects",!success,table.Contains(a) && table.Contains(b));
                tx.Cancel();
                Check("late",Tx.Result.Busy,Run());
            }
            for(int target=2;target<=5;target++)
            foreach(int gap in new[]{0,1,2})
            {
                if(target-gap<1) continue;
                var s=Promotions((1<<(target-gap))-1,false,"grey");
                s.ReportedMask=FridayReport.Done(s);
                s.Favor=100;
                s.Addiction=9;
                s.OverreachOffered=true;
                s.Visit=new VisitSnapshot { Kind="fri",Day=33,RankAtArrival=target-gap,TierAtArrival=3 };
                bool Pay(bool stash,long price)=>ServiceOrder.Stage(s,33,target,stash,price,123,gap==0?ServicePaymentEffect.Ineffective:ServicePaymentEffect.Effective);
                if(target==3 || target==5) Check("stash guard",false,Pay(false,100));
                if(gap>0) Check("short",false,Pay(true,50*gap-1));
                Check("no premature fee or count",(100,0),(s.Favor,s.ServiceCount));
                Check("not consumed",0,s.ServiceHistory);
                Check("first",new[]{"LEN-SERVICE-DONE","LEN-SEIZED-FIRST","LEN-EVIDENCE-FIRST-G","LEN-SUPPLY-FIRST"}[target-2],
                    ServiceOrder.Feedback(s,target));
                Check("accept",true,Pay(true,50*gap));
                Check("double",false,Pay(true,50*gap));
                var copy=ReloadWindow(s);
                Check("durable history",target==2?0:1<<(target-3),copy.ServiceHistory);
                copy.Line="white";
                Check("shared repeat",target==2 || target==4?"LEN-SERVICE-DONE":"LEN-SERVICE-PICKUP",ServiceOrder.Feedback(copy,target));
                Check("cost",100-LunRules.GetServiceFavorCost(target),copy.Favor);
                Check("service marked and counted", (true,1),(copy.Visit.ServiceUsed,copy.ServiceCount));
                Check("overreach bit",gap==0?0:1<<(target-2),copy.OverreachHistory);
                Check("source",gap>0,copy.Visit.OverturnAddiction);
                Check("pending",false,ServiceOrder.Available(copy,33,target));
            }
        }
    }
}
