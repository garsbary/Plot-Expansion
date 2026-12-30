#if P0_BATCH || LUN_LAB
using PlotExpansion.Core;

namespace PlotExpansion
{
    // Isolated model. No store writes, real services or player inventory.
    internal sealed class ServiceLab
    {
        internal int History, Pending, Favor=100, Goods=200;
        internal bool Legacy;
        private int last;
        internal string Describe(int level,bool grey)
        {
            if (level<2 || level>5) return "unknown";
            if ((History & (1<<(level-2)))!=0) return grey?"B":"C";
            return Legacy?"unknown":"A";
        }

        internal bool Apply(int op,int rank,int tier,int target,bool grey,bool confirmed,bool eligible,bool effectOk,bool commit)
        {
            if(op<=last || rank<1 || rank>5 || target<2 || target>5 || !eligible || !confirmed) return false;
            int fee=LunRules.GetServiceFavorCost(target);
            int goods=LunRules.GetOverreachContrabandValue(rank,target);
            int bit=1<<(target-2);
            if((Pending & bit)!=0 || (target>rank && (!grey || tier<target-rank)) || Favor<fee || Goods<goods) return false;
            var staged=(Favor:Favor-fee,Goods:Goods-goods,Pending:Pending|bit,History:target>rank?History|bit:History);
            if (!effectOk || !commit) return false;
            (Favor,Goods,Pending,History)=staged;
            last=op;
            return true;
        }
        internal static bool Parse(string raw,out ServiceLab result)
        {
            result=null;
            if(raw==null) { result=new ServiceLab { Legacy=true }; return true; }
            if (!int.TryParse(raw,out int mask) || mask<0 || mask>15 || mask.ToString()!=raw) return false;
            result=new ServiceLab {History=mask};
            return true;
        }
    }
}
#endif
#if P0_BATCH
namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private const string LabKey="spike_history_v1";
        private void WriteHistory(SaveSessionToken t,PlayerStore p)
        {
            if(!Valid(t) || ModHelper.HasModData(Main.ModId,LabKey)) return;
            var x=new ServiceLab();
            for(int i=2;i<=5;i++)
            {
                if (!x.Apply(i,i-1,1,i,true,true,true,true,true)) return;
                UnityEngine.Debug.Log($"[lab] target={i} history={x.History} pending={x.Pending} favor={x.Favor} goods={x.Goods}");
            }
            StoreStation.Instance.dayCounter=61;
            Dawn();
            if(!Change(t,s=>{
                s.Line="grey";s.Addiction=2;
                for(int i=1;i<=3;i++)
                {
                    s.Opps[i-1].State="open";
                    LunRules.CompleteOpportunity(s,i,54);
                }
                var report=new FridayReport(s,54);
                report.Freeze(s);
                report.Confirm(s);
                s.Visit=null;
                s.Line="white";s.Addiction=0;
            })) return;
            ModHelper.SetModData(Main.ModId,LabKey,x.History.ToString());
            p.SaveGame();
            CheckHistory(t);
        }
        private void CheckHistory(SaveSessionToken t)
        {
            if(!Valid(t) || !service.TryCopyState(t,out var s,out _)) return;
            string raw=ModHelper.GetModData(Main.ModId,LabKey,null);
            if(!ServiceLab.Parse(raw,out var x)) { UnityEngine.Debug.Log("[lab] invalid");return; }
            UnityEngine.Debug.Log($"[lab] history={x.History} grey={x.Describe(5,true)} white={x.Describe(5,false)} line={s.Line} rank={s.Rank} reported={s.ReportedMask} thirdGrey={s.ThirdReachedGrey} batch={new FridayReport(s,61).Batch}");
        }
    }
}
#endif
