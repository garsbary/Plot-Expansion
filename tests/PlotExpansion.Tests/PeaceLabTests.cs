namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestPeaceLab()
        {
            for(int day=56;day<=60;day++)
            for(int mask=0;mask<16;mask++)
            {
                var x=new PeaceLab {Requested=true};
                bool Sale()=>x.Sale(day,(mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0);
                bool bad=day>=57 && day<=59 && (mask==3 || mask==5 || mask==7);
                Check("sale "+day+"/"+mask,bad,Sale());
                Check("duplicate sale",false,Sale());
                Check("close",(false,false,false,true,false),(x.End(57),x.End(57),x.End(58),x.End(59),x.End(59)));
                Check("late sale",false,x.Sale(59,true,true,false,false));
                var loaded=new PeaceLab {Closed=x.Closed,FailurePending=x.FailurePending};
                Check("miss, defer, confirm",(false,false,bad,false),
                    (loaded.Acknowledge(61,false),loaded.Acknowledge(62,true),loaded.Acknowledge(68,true),loaded.Acknowledge(68,true)));
            }
            var gap=new PeaceLab {Requested=true};
            gap.End(57);
            Check("gap",false,gap.End(59));
            var missed=new PeaceLab();
            Check("no request",(false,false,false,false),(missed.Sale(57,true,true,false,false),missed.End(57),missed.End(58),missed.End(59)));
        }
    }
}
