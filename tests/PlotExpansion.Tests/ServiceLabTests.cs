using PlotExpansion.Core;
namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestServiceLab()
        {
            TestDelivery();
            for(int rank=0;rank<=5;rank++)
            for(int tier=0;tier<=3;tier++)
            for(int target=2;target<=5;target++)
            {
                Check("white access",target<=rank,LunRules.CanRequest(rank,tier,false,target));
                Check("grey access",rank>0 && (target<=rank || tier>target-rank),LunRules.CanRequest(rank,tier,true,target));
            }
            Check("legacy prior success",true,LunStateCodec.TryDeserialize("{\"overreachHistory\":15}",out var prior,out _));
            Check("offer unknown",(false,15),(prior.OverreachOffered,prior.OverreachHistory));
            Check("invalid offer",false,LunStateCodec.TryDeserialize("{\"overreachOffered\":1}",out _,out _));
            var offeredState=Promotions(0);
            offeredState.OverreachOffered=true;
            Check("offer only",(true,0),(ReloadWindow(offeredState).OverreachOffered,offeredState.OverreachHistory));
            var silent=Promotions(0);
            silent.Opps[0].State="open";
            LunRules.CompleteOpportunity(silent,1,29);
            silent.Favor=10;
            var arrival=PromotionWindow.Open(silent,33);
            foreach(int days in new[]{-1,0,1,2,9,10})
            {
                Check("silent VIP",null,arrival.Warning(true,50,days,true,false));
                Check("silent missing seed",null,arrival.Warning(false,50,days,false,true));
                Check("silent threshold",null,arrival.Warning(true,49,days,false,false));
                Check("regular warning",days<1 || days>9 ? null : days==1?"TOMORROW-W":"DAYS",
                    arrival.Warning(true,50,days,false,false));
                Check("replacement warning",days<1 || days>9 ? null : days==1?"REPLACE-TOMORROW":"REPLACE-DAYS",
                    arrival.Warning(true,50,days,false,true));
            }
            string last=null;
            foreach(var line in arrival.Lines()) { arrival.Progress(silent,last); last=line; }
            Check("no warning before demand",0,silent.ReportedMask);
            arrival.Progress(silent,last);
            Check("demand confirms",1,ReloadWindow(silent).ReportedMask);
            var interrupted=Promotions(0);
            interrupted.ThanksPending=true;
            interrupted.OverreachHistory=1;
            var friday=PromotionWindow.Open(interrupted,33);
            friday.Progress(interrupted,"[LEN-FRI-RECOVER-THANKS]");
            interrupted=ReloadWindow(interrupted);
            var resumed=PromotionWindow.Open(interrupted,40);
            Check("prior only",(false,true),(resumed.Thanks,resumed.Prior));
            resumed.Progress(interrupted,"[LEN-FRI-RECOVER-PRIOR]");
            Check("prior once",false,PromotionWindow.Open(interrupted,47).Prior);
            Check("pre-history",true,LunStateCodec.TryDeserialize("{}",out var old,out _));
            Check("unknown stays unknown","unknown",LunRules.Introduction(ReloadWindow(old),2));
            foreach(var raw in new[]{"-1","16","true","1.2","\"1\""})
                Check("bad history",false,LunStateCodec.TryDeserialize("{\"overreachHistory\":"+raw+"}",out _,out _));
            foreach(var raw in new[]{"-1","16","2.5","0.0","false","01","1 ",""})
                Check("lab reject "+raw,false,ServiceLab.Parse(raw,out _));
            ServiceLab.Parse(null,out var legacy);
            Check("legacy unknown","unknown",legacy.Describe(2,true));
            for(int mask=0;mask<16;mask++)
            {
                var x=new ServiceLab();
                var state=new LunState {Line="grey"};
                for(int target=2;target<=5;target++)
                {
                    state.Visit=new VisitSnapshot{Day=61,Kind="fri",RankAtArrival=target-1,TierAtArrival=2};
                    int fee=LunRules.GetServiceFavorCost(target);
                    Check("rollback",false,LunRules.MarkAccepted(state,target,fee,50,true,false));
                    Check("invalid fee",false,LunRules.MarkAccepted(state,target,0,50,true,true));
                    Check("missing goods",false,LunRules.MarkAccepted(state,target,fee,0,true,true));
                    bool accepted=(mask & (1<<(target-2)))!=0;
                    Check("official history",accepted,LunRules.MarkAccepted(state,target,fee,50,accepted,true));
                    Check("grey intro",accepted?"B":"A",LunRules.Introduction(state,target));
                }
                state=ReloadWindow(state);
                state.Line="white";
                Check("white history",mask,state.OverreachHistory);
                for(int target=2;target<=5;target++)
                    Check("white intro",(mask & (1<<(target-2)))!=0?"C":"A",LunRules.Introduction(state,target));
                for(int i=2;i<=5;i++)
                {
                    bool expected=(mask & (1<<(i-2)))!=0;
                    Check("lab first","A",x.Describe(i,true));
                    if(!expected) continue;
                    Check("lab approve",true,x.Apply(i,i-1,2,i,true,true,true,true,true));
                    var before=(x.History,x.Pending,x.Favor,x.Goods);
                    Check("duplicate",false,x.Apply(i,i-1,2,i,true,true,true,true,true));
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
                Check("reject "+reason,false,x.Apply(1,1,reason==2?0:2,2,reason!=3,reason!=4,reason!=5,reason!=6,reason!=7));
                Check("no partial",(0,0,before),(x.History,x.Pending,(x.Favor,x.Goods)));
            }
        }
    }
}
