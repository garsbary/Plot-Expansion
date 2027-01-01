using PlotExpansion.Core;
using Move = PlotExpansion.Core.VisitInspection.Movement;
using Result = PlotExpansion.Core.VisitInspection.Result;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestOffers()
        {
            foreach (string field in new[]{"okomoxiIntroduced","sanapusDenied","sanapusSeen"})
            {
                Check("memory strict " + field,false,LunStateCodec.TryDeserialize("{\""+field+"\":1}",out _,out _));
            }
            var memory = new LunState { SanapusSeen=true, OkomoxiIntroduced=true };
            Check("memory save",true,LunStateCodec.TrySerialize(memory,out var data,out _));
            Check("memory load",true,LunStateCodec.TryDeserialize(data,out var copy,out _));
            Check("seen without denial",(true,false,true),(copy.SanapusSeen,copy.SanapusDenied,copy.OkomoxiIntroduced));
            Check("legacy memory",true,LunStateCodec.TryDeserialize("{}",out var legacy,out _));
            Check("legacy defaults",false,legacy.SanapusSeen || legacy.SanapusDenied || legacy.OkomoxiIntroduced);
            for(int bits=0;bits<32;bits++)
            {
                bool Flag(int i)=>(bits&(1<<i))!=0;
                var expected=(bits&3)==0 ? LunPurchase.Drug.None : bits==3 ? LunPurchase.Drug.General :
                    bits==31 ? LunPurchase.Drug.Strong : LunPurchase.Drug.Conflict;
                Check("type and modified flags "+bits,expected,LunPurchase.Classify(Flag(0),Flag(1),Flag(2),Flag(3),Flag(4)));
            }
            var early = new LunPurchase(21,"",0,0);
            Check("uninjured denial",Offer.Refuse,early.Decide("black_injector",true,false,false,false));
            var dependent = new LunPurchase(16,"",0,1);
            Check("preexisting dependency",false,dependent.BeginLongReaction(LunPurchase.Drug.Strong));
            Check("dependent denial",Offer.Buy,dependent.Decide("black_injector",true,false,false,false));
            Check("fake before purity",Offer.FakeLabel,early.Decide("dream_dust",true,false,false,false,false,0));
            Check("starch example",Offer.LowPurity,early.Decide("dream_dust",true,false,false,false,true,0));
            Check("cut example",Offer.Buy,early.Decide("dream_dust",true,false,false,false,true,45));
            foreach (int day in new[]{11,12,16,21})
            {
                var policy = new LunPurchase(day,"",0,0);
                Check("dual pill " + day, day==11 ? Offer.Inspect : Offer.FakeLabel,
                    policy.Decide("fanta_pill",true,true,false,false,false,0));
                Check("paid pill "+day,day==11?Offer.Inspect:Offer.Buy,policy.Decide("fanta_pill",true,false,false,false,true,100));
                if (day != 16 && day != 21) continue;
                foreach (string id in new[]{"dream_dust","pure_white_injector","pink_injector"})
                {
                    Check("strong " + day + id,Offer.Buy,policy.Decide(id,true,false,false,false,true,100));
                    Check("one long " + day + id,id=="dream_dust",policy.BeginLongReaction(LunPurchase.Drug.Strong));
                    Check("replace",false,policy.BeginLongReaction(LunPurchase.Drug.Strong));
                }
            }
            foreach (var line in new[]{"white","grey"})
            foreach (int rank in new[]{0,1,2})
            foreach (int tier in new[]{1,2,3})
            {
                var p = new LunPurchase(26,line,rank,tier);
                bool white = line == "white";
                Offer special = rank<2 ? Offer.Inspect : Offer.Warn;
                Check("pill",white ? special : Offer.FakeLabel,
                    p.Decide("fanta_pill",true,true,true,true,false,0));
                Check("paid",white?special:Offer.Buy,p.Decide("fanta_pill",false,false,false,false,true,100));
                Check("dust",white ? special : Offer.FakeLabel,p.Decide("dream_dust",true,true,true,true,false,0));
                Check("medical",white ? Offer.Buy : Offer.RefuseMedical,p.Decide("bandage_item",true,false,false,false));
                Check("alcohol",white ? Offer.Refuse : Offer.Buy,p.Decide("drink",false,true,false,true));
                Check("cigarette",Offer.Buy,p.Decide("smoke",false,false,true,false));
                Check("no match",Offer.Refuse,p.Decide("unknown",false,false,false,false));
                Check("no water",Offer.Refuse,p.Decide("water_tank",true,true,true,true));
                Check("label priority",Offer.FakeLabel,p.Decide("pink_alt_injector",true,false,false,false,false,0));
                Check("purchase separate",Offer.Buy,p.Decide("pink_alt_injector",true,false,false,false,true,44));
                Check("unknown chemistry",Offer.MissingData,p.Decide("pink_alt_injector",true,false,false,false));
                foreach (string id in new[]{"black_injector","pink_injector","pure_white_injector"})
                    Check("specific " + id,white ? Offer.Refuse : Offer.Buy,p.Decide(id,true,true,false,false));
                foreach (Move action in System.Enum.GetValues<Move>())
                    Check("withdrawal " + action,white && (rank==0 && action==Move.Cancel ||
                        rank<2 && (action==Move.AutoReturnIllegal || action==Move.TakeIllegal)),
                        VisitInspection.Violation(line,rank,action));
            }
            var visit = new VisitInspection();
            Check("pause",Result.Scan,visit.Begin(1,false));
            Check("busy",Result.Ignore,visit.Begin(2,false));
            Check("stale",false,visit.Resolve(2,false));
            Check("resume",true,visit.Resolve(1,false));
            Check("repeat",false,visit.Resolve(1,true));
            Check("same operation",Result.Ignore,visit.Begin(1,true));
            Check("second violation",Result.Exit,visit.Begin(2,true));
            Check("end once",Result.Ignore,visit.Begin(3,true));
            var clear = new VisitInspection();
            clear.Begin(1,true);
            clear.Resolve(1,false);
            Check("handoff locked",true,clear.HandoffLocked);
            Check("no reputation on clear",false,clear.TakeNativeLoss());
            Check("disabled",Result.Ignore,clear.Begin(2,true));
            var found = new VisitInspection();
            found.Begin(1,false);
            found.Resolve(1,true);
            Check("force exit",true,found.Closed);
            Check("loss once",(true,false,false),(found.TakeNativeLoss(),found.Resolve(1,true),found.TakeNativeLoss()));
            TestReceipts();
            Check("no second scan",Result.Ignore,found.Begin(2,false));
        }
    }
}
