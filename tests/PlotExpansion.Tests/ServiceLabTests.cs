namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestServiceLab()
        {
            foreach(var raw in new[]{"-1","16","2.5","0.0","false","01","1 ",""})
                Check("lab reject "+raw,false,ServiceLab.Parse(raw,out _));
            ServiceLab.Parse(null,out var legacy);
            Check("legacy unknown","unknown",legacy.Describe(2,true));
            for(int mask=0;mask<16;mask++)
            {
                var x=new ServiceLab();
                for(int i=2;i<=5;i++)
                {
                    bool expected=(mask & (1<<(i-2)))!=0;
                    Check("lab first","A",x.Describe(i,true));
                    if(!expected) continue;
                    Check("lab approve",true,x.Apply(i,i-1,1,i,true,true,true,true,true));
                    var before=(x.History,x.Pending,x.Favor,x.Goods);
                    Check("duplicate",false,x.Apply(i,i-1,1,i,true,true,true,true,true));
                    Check("no extra fee",before,(x.History,x.Pending,x.Favor,x.Goods));
                }
                Check("history and pending",(mask,mask),(x.History,x.Pending));
                Check("load",true,ServiceLab.Parse(x.History.ToString(),out var copy));
                for(int i=2;i<=5;i++)
                {
                    bool done=(mask & (1<<(i-2)))!=0;
                    Check("grey",done?"B":"A",copy.Describe(i,true));
                    Check("white",done?"C":"A",copy.Describe(i,false));
                    Check("ordinary",true,copy.Apply(i,5,0,i,false,true,true,true,true));
                    Check("retain history",mask,copy.History);
                }
            }
            for(int reason=0;reason<8;reason++)
            {
                var x=new ServiceLab { Favor=reason==0?0:100, Goods=reason==1?0:200 };
                var before=(x.Favor,x.Goods);
                Check("reject "+reason,false,x.Apply(1,1,reason==2?0:1,2,reason!=3,reason!=4,reason!=5,reason!=6,reason!=7));
                Check("no partial",(0,0,before),(x.History,x.Pending,(x.Favor,x.Goods)));
            }
        }
    }
}
