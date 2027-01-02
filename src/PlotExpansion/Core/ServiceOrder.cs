using System;
using System.Collections.Generic;

namespace PlotExpansion.Core
{
    internal enum ServicePaymentEffect { Ineffective, Effective, Toxic }

    internal static class ServiceOrder
    {
        internal static ServicePaymentEffect PaymentEffect(bool chemical,int euphoriaLevel,bool toxic)
        {
            if(toxic) return ServicePaymentEffect.Toxic;
            return !chemical || euphoriaLevel>=2 ? ServicePaymentEffect.Effective : ServicePaymentEffect.Ineffective;
        }

        internal static int ReduceEvidence(int raw,int percent,int flat)
        {
            if(raw<=0) return 0;
            return Math.Max(0,raw-(int)(raw*(percent/100f))-flat);
        }

        // On a working copy only. The inventory adapter must stage an append, never replace old loot.
        internal static bool StageDrop(LunState s,string kind,int day,Func<StashDelivery,bool> append)
        {
            if(kind!="L3" && kind!="L5") return false;
            var due=s.StashDeliveries.Find(x=>x.Kind==kind && x.DeliverDay<=day && x.PoolVersion==1);
            return due!=null && append(due) && s.StashDeliveries.Remove(due);
        }

        internal static string Feedback(LunState s,int target)
        {
            if(target<2 || target>5) throw new ArgumentOutOfRangeException(nameof(target));
            bool first=target>2 && ((s.ServiceHistory | (s.OverreachHistory>>1)) & (1<<(target-3)))==0;
            if(target==2 || (target==4 && !first)) return "LEN-SERVICE-DONE";
            if(!first) return "LEN-SERVICE-PICKUP";
            if(target==4) return "LEN-EVIDENCE-FIRST-"+(s.Line==LunLines.Grey?"G":"W");
            return target==3?"LEN-SEIZED-FIRST":"LEN-SUPPLY-FIRST";
        }

        internal static bool Available(LunState s,int day,int target)
        {
            var v=s?.Visit;
            if(v==null || v.Kind!="fri" || v.Day!=day || day<33 || (day-26)%7!=0 ||
               v.ServiceUsed || s.LunDead || s.DeathPending || s.Favor<LunRules.GetServiceFavorCost(target) ||
               !LunRules.CanRequest(v.RankAtArrival,v.TierAtArrival,s.Line==LunLines.Grey,target)) return false;
            switch(target)
            {
                case 2:return !s.InspectionReplaceArmed;
                case 4:return s.EvidenceRemoveDay==0;
                default:return !s.StashDeliveries.Exists(x=>x.Kind=="L"+target);
            }
        }

        // Mutate only a transaction copy, after the counter has been revalidated.
        internal static bool Stage(LunState s,int day,int target,bool stash,long paid,int seed,ServicePaymentEffect effect)
        {
            if(!Available(s,day,target) || ((target==3 || target==5) && !stash)) return false;
            var v=s.Visit;
            int required=LunRules.GetOverreachContrabandValue(v.RankAtArrival,target);
            if(paid<required || (required==0 && (paid!=0 || effect!=ServicePaymentEffect.Ineffective)) ||
               (required>0 && (!s.OverreachOffered || v.OverturnAddiction))) return false;
            if(effect==ServicePaymentEffect.Toxic)
            {
                s.DeathPending=true;
                s.InspectionReplaceArmed=false;
                s.EvidenceRemoveDay=0;
                s.StashDeliveries.Clear();
                return true;
            }

            int serviceCount=checked(s.ServiceCount+1);
            int fee=LunRules.GetServiceFavorCost(target);
            switch(target)
            {
                case 2:s.InspectionReplaceArmed=true; break;
                case 4:s.EvidenceRemoveDay=checked(day+1); break;
                default:s.StashDeliveries.Add(new StashDelivery{Kind="L"+target,
                    DeliverDay=checked(day+3),PoolVersion=1,Seed=seed}); break;
            }
            s.Favor-=fee;
            s.ServiceCount=serviceCount;
            s.Exposure=LunRules.AddExposure(s.Exposure,LunRules.GetTotalServiceExposureGain(v.RankAtArrival,target));
            if(required>0)
            {
                if(effect==ServicePaymentEffect.Effective)
                    LunRules.TryAccrueAddiction(s,AddictionSource.Overreach);
                s.OverreachHistory|=1<<(target-2);
            }
            if(target>=3) s.ServiceHistory|=1<<(target-3);
            v.ServiceUsed=true;
            return true;
        }
    }

    // Counter items remain intact until the durable effect has been staged successfully.
    internal sealed class Delivery<T> where T:class
    {
        internal enum Result { Short, Invalid, Busy, Failed, Quarantined, Accepted }
        private bool busy,closed;
        internal readonly List<T> Unrestored=new List<T>();
        internal Result Confirm(IEnumerable<T> items,int required,Func<T,long?> price,
            Func<T,bool> remove,Func<T,bool> present,Func<T,bool> restore,Func<long,bool> commit,
            Func<T,bool> include=null,Action<long> quote=null)
        {
            if(closed || busy) return Result.Busy;
            busy=true;
            var batch=new List<(T Item,long Value)>();
            var attempted=new List<T>();
            long total=0;
            try
            {
                if(required!=50 && required!=100 && !(required==0 && include!=null)) return Result.Invalid;
                foreach(var item in items)
                {
                    if(item==null || batch.Exists(x=>ReferenceEquals(x.Item,item))) return Result.Invalid;
                    if(include!=null && !include(item)) continue;
                    long? amount=price(item);
                    if(amount==null || amount<0) return Result.Invalid;
                    if(amount==0 && include==null) continue;
                    total=checked(total+amount.Value);
                    batch.Add((item,amount.Value));
                }
                if(batch.Count==0 || total<required) return Result.Short;
                quote?.Invoke(total);
                // Verify the entire quote before any item leaves the counter.
                foreach(var entry in batch)
                    if(!present(entry.Item) || (include!=null && !include(entry.Item)) || price(entry.Item)!=entry.Value)
                        return Result.Invalid;
                foreach(var entry in batch)
                {
                    if((include!=null && !include(entry.Item)) || !present(entry.Item) || price(entry.Item)!=entry.Value) throw new InvalidOperationException();
                    attempted.Add(entry.Item);
                    if(!remove(entry.Item) || present(entry.Item)) throw new InvalidOperationException();
                }
                if(!commit(total)) throw new InvalidOperationException();
                closed=true;
                return Result.Accepted;
            }
            catch(Exception)
            {
                attempted.Reverse();
                foreach(var item in attempted)
                {
                    try { if(present(item) || (restore(item) && present(item))) continue; }
                    catch(Exception) { }
                    Unrestored.Add(item);
                }
                if(Unrestored.Count==0) return Result.Failed;
                closed=true;
                return Result.Quarantined;
            }
            finally { busy=false; }
        }
        internal void Cancel() { if(!busy) closed=true; }
    }
}
