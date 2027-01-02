using System;
using Newtonsoft.Json.Linq;
using PlotExpansion.Core;
using W=PlotExpansion.Core.PromotionWindow;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static LunState ReloadWindow(LunState s)
        {
            if(!LunStateCodec.TrySerialize(s,out var json,out var why) ||
               !LunStateCodec.TryDeserialize(json,out var copy,out why)) throw new Exception(why);
            return copy;
        }

        private static void TestDeferral()
        {
            var x=Promotions(0);
            Check("investigate",true,W.Record(x,4,18));
            Check("repeat",false,W.Record(x,4,19));
            Check("D26",(0,0,0),(W.Open(x,26).Batch,x.Rank,x.Favor));
            x=ReloadWindow(x);
            x.Opps[0].State="open";
            LunRules.CompleteOpportunity(x,1,29);
            Check("D33",(9,2,40),(W.Open(x,33).Batch,x.Rank,x.Favor));
            Check("repeat opening",true,W.Open(x,33)==null);
            var old=JObject.Parse(SerializeOrNull(x));
            foreach(var key in new[]{"peace","peaceDays","patrolDay","lastOpening"}) old.Remove(key);
            Check("old paid",true,LunStateCodec.TryDeserialize(old.ToString(),out var prior,out _));
            Check("no retro",(9,40),(W.Open(prior,40).Batch,prior.Favor));
            var grey=Promotions(7,false,"grey");
            grey.Line="white"; grey.ThanksPending=true; grey.ReportedMask=7;
            W.Open(grey,47).Progress(grey,"[LEN-FRI-RECOVER-THANKS]");
            Check("return white without review",(false,0),(grey.ThanksPending,grey.RoutineReview?.ScheduledDay??0));
            foreach(bool opened in new[]{false,true})
            foreach(bool delivered in new[]{false,true})
            foreach(bool sale in new[]{false,true})
            foreach(int days in System.Linq.Enumerable.Range(0,8))
            foreach(int patrol in new[]{61,68})
            {
                var s=Promotions(1);
                s.ReportedMask=1;
                if(opened) W.Open(s,54).Confirm(s);
                s.Favor+=10;
                s.Opps[2].State="open";
                LunRules.CompleteOpportunity(s,3,54);
                Check("hold boundary",30,s.Favor);
                W.Record(s,4,55);
                var bad=JObject.Parse(SerializeOrNull(s));
                bad["reportedMask"]=9;
                Check("unpaid report blocked",false,LunStateCodec.TryDeserialize(bad.ToString(),out _,out _));
                s=ReloadWindow(s);
                if(delivered) Check("deliver",true,W.Deliver(s,56));
                W.Boundary(s,56,true);
                Check("D56 safe",false,W.Sold(s,56,true,false,false));
                if(!delivered)
                {
                    Check("skipped",("skipped",30,1,12,70),(s.Peace,s.Favor,s.Rank,W.Open(s,61).Batch,s.Favor));
                    continue;
                }
                Check("part",false,W.Sold(s,57,true,true,true));
                if(sale)
                {
                    Check("sale",true,W.Sold(s,58,false,true,false));
                    Check("sale again",false,W.Sold(s,58,true,false,false));
                }
                for(int i=0;i<3;i++)
                {
                    if((days & (1<<i))!=0) W.Boundary(s,57+i,true);
                    s=ReloadWindow(s);
                }
                W.Boundary(s,60,false);
                Check("repeat close",false,W.Boundary(s,59,true));
                if(!sale)
                {
                    if(days==7) Check("success",("success",30,1,36,70),(s.Peace,s.Favor,s.Rank,W.Open(s,61).Batch,s.Favor));
                    else {
                        Check("unknown","unknown",s.Peace);
                        Check("only sixth isolated",12,W.Open(s,61).Batch);
                    }
                    continue;
                }
                Check("priority",("failed","missed",true),(s.Peace,s.Opps[5].State,W.Open(s,61)==null));
                s.ThanksPending=true;
                if(patrol==68) W.Record(s,5,62);
                s=ReloadWindow(s);
                Check("single patrol",true,W.Patrol(s,patrol));
                if(patrol==61) W.Record(s,5,62);
                Check("repeat patrol",false,W.Patrol(s,patrol));
                Check("untouched",(1,true,30,true),(s.ReportedMask,s.ThanksPending,s.Favor,W.Open(s,patrol)==null));
                s=ReloadWindow(s);
                var r=W.Open(s,patrol+7);
                Check("release",(20,3,70,true),(r.Batch,r.Rank,r.Favor,r.Thanks));
                Check("consume",true,r.Confirm(s));
                Check("next",8,W.Open(ReloadWindow(s),patrol+14).Batch);
            }
            var cap=Promotions(55);
            W.Record(cap,4,50);
            cap.Favor=40; cap.ReportedMask=55;
            Check("paid at cap",(8,5,60),(W.Open(cap,54).Batch & 8,cap.Rank,cap.Favor));
            Check("no double pay",false,W.Record(cap,4,56));
        }
    }
}
