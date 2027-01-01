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
                bool Pay(bool stash,long price)=>ServiceOrder.Stage(s,33,target,stash,price,123);
                if(target==3 || target==5) Check("stash guard",false,Pay(false,100));
                if(gap>0) Check("short",false,Pay(true,50*gap-1));
                Check("no premature fee",100,s.Favor);
                Check("accept",true,Pay(true,50*gap));
                Check("double",false,Pay(true,50*gap));
                var copy=ReloadWindow(s);
                Check("cost",100-LunRules.GetServiceFavorCost(target),copy.Favor);
                Check("service marked",true,copy.Visit.ServiceUsed);
                Check("overreach bit",gap==0?0:1<<(target-2),copy.OverreachHistory);
                Check("source",gap>0,copy.Visit.OverturnAddiction);
                Check("pending",false,ServiceOrder.Available(copy,33,target));
            }
        }
    }
}
