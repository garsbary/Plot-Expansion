using System;
using System.Linq;
using Newtonsoft.Json;
using PlotExpansion.Core;
using W=PlotExpansion.Core.PromotionWindow;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static LunState Contributions(params (int id,int day)[] list)
        {
            var s=Promotions(0);
            foreach(var p in list)
            {
                s.Opps[p.id-1].State="open";
                LunRules.CompleteOpportunity(s,p.id,p.day);
            }
            return s;
        }

        private static void TestUnifiedWindow()
        {
            for(int code=0;code<4096;code++)
            {
                int paid=0,told=0,earned=0;
                for(int i=0;i<6;i++)
                {
                    int v=(code>>(2*i))&3;
                    if(v==1) earned|=1<<i;
                    if(v>=2) paid|=1<<i;
                    if(v==3) told|=1<<i;
                }
                var s=Promotions(paid);
                s.ReportedMask=told;
                for(int i=0;i<6;i++)
                    if((earned&(1<<i))!=0){ s.Opps[i].State="earned"; s.Opps[i].Day=29; }
                var raw=JsonConvert.SerializeObject(s);
                bool isolated=Count(paid & ~told)>2;
                bool valid=LunStateCodec.TryDeserialize(raw,out var loaded,out string error);
                Check("decode "+code,!isolated,valid);
                if(isolated) { Check("O24",true,error?.Contains("O-24")==true); continue; }
                if(!valid) throw new Exception(error);
                s=loaded;
                int target=earned|paid;
                for(int day=33;day<=54;day+=7)
                {
                    int batch=paid & ~told;
                    int before=s.Favor;
                    bool resume=batch!=0;
                    if(!resume)
                        foreach(int bit in new[]{32,2,1,16,4,8})
                            if((earned&bit)!=0 && Count(batch)<2) batch|=bit;
                    var r=W.Open(s,day);
                    Check("paid and batch "+code,(batch,Math.Min(100,before+(resume?0:20*Count(batch)))),(r.Batch,s.Favor));
                    Check("repeat or rollback",true,W.Open(s,day)==null && W.Open(s,day-7)==null);
                    Check("finish",true,r.Confirm(s));
                    Check("stale",false,r.Confirm(s));
                    told|=batch; paid|=batch; earned&=~batch;
                    if(told==target) break;
                }
                Check("all done",(target,target),(FridayReport.Done(s),s.ReportedMask));
            }
            var bad=Promotions(1);
            bad.Rank=5; bad.ReportedMask=1;
            Check("rank mismatch",false,LunStateCodec.TryDeserialize(JsonConvert.SerializeObject(bad),out _,out _));
            var zero=Contributions((1,29)); zero.Opps[0].Day=0;
            Check("missing day",false,LunStateCodec.TrySerialize(zero,out _,out _));
            foreach(int id in new[]{4,5})
            {
                var s=Contributions((id,68));
                Check("morning",0,W.Open(s,68).Batch);
                s=ReloadWindow(s);
                Check("empty batch locked",true,W.Open(s,68)==null);
                Check("next week",1<<(id-1),W.Open(s,75).Batch);
            }
            var tie=Contributions((5,40),(1,29),(6,50),(2,40));
            Check("date then tie",3,W.Open(tie,54).Batch);
            foreach(bool skip in new[]{false,true})
            {
                var s=Contributions((3,54));
                W.Deliver(s,56); W.Boundary(s,57,true); W.Boundary(s,59,true);
                Check("missing D58","unknown",s.Peace);
                if(!skip) W.Open(s,61).Confirm(s);
                W.Record(s,5,62); W.Record(s,4,63);
                var r=W.Open(s,68);
                Check("missing evidence",skip?20:24,r.Batch);
                s=ReloadWindow(s);
                Check("interrupt",true,W.Open(s,68)==null);
                var retry=W.Open(s,75);
                Check("resume no payment",(r.Batch,r.Favor),(retry.Batch,retry.Favor));
                Check("old callback",false,r.Confirm(s));
                retry.Confirm(s);
                Check("remaining",skip?8:0,W.Open(s,82).Batch);
            }
        }
    }
}
