using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestSchedule()
        {
            foreach (bool spoken in new[]{false,true})
            foreach (bool sold in new[]{false,true})
            {
                var d12 = new LunState { D12RefusalSpoken=spoken, D12MedicalSold=sold, EarlyTradeMask=1 };
                Check("D12 save",true,LunStateCodec.TrySerialize(d12,out string json,out _));
                Check("D12 load",true,LunStateCodec.TryDeserialize(json,out var copy,out _));
                Check("D12 refusal",spoken,copy.D12RefusalSpoken);
                Check("D12 medical",sold,copy.D12MedicalSold);
                Check("D16 eligible",LunSchedule.Duty,LunSchedule.Due(copy,16));
            }
            Check("D12 old",true,LunStateCodec.TryDeserialize("{\"earlyTradeMask\":1}",out var oldD12,out _));
            Check("D12 no inference",false,oldD12.D12RefusalSpoken || oldD12.D12MedicalSold);
            foreach (string keyName in new[]{"d12RefusalSpoken","d12MedicalSold"})
                Check("D12 strict",false,LunStateCodec.TryDeserialize("{\""+keyName+"\":1}",out _,out _));
            foreach (string id in new[]{"officerLunInspection","officerLunSurplus","officerLunShot","officerLunBackOnDuty","normal","officerLunVisit","lunCriminel","eleanor"})
                Check("M3 旧剧情过滤 " + id, id == "officerLunInspection" || id == "officerLunSurplus", LunSchedule.Suppress(24,id));
            foreach (string invalid in new[]{"8","-1","true","1.5","\"1\""})
                Check("M3 严格校验 " + invalid, false, LunStateCodec.TryDeserialize("{\"earlyTradeMask\":" + invalid + "}",out _,out _));
            for (int mask = 0; mask < 8; mask++)
            foreach (int level in new[]{0,1,13})
            {
                var s = new LunState();
                string key = $"M3 {mask}/{level} ";
                int favor = 0;
                for (int d = 1; d <= 48; d++)
                {
                    string id = d == 12 ? "officerLunShot" : d == 16 ? "officerLunBackOnDuty" :
                        d == 23 ? "plotlun_d23" : d == 26 || d == 33 || d == 40 || d == 47 ? "plotlun_fri" : null;
                    Check(key + d + " 日程", id, LunSchedule.Due(s,d));
                    if (id != null)
                    {
                        LunSchedule.Queued(s,d);
                        Check(key + d + " 周五记录", d < 26 ? 0 : d,s.LastVisitDay);
                        Check(key + d + " 去重", null, LunSchedule.Due(s,d));
                        if (d < 26 && (mask & (d == 12 ? 1 : d == 16 ? 2 : 4)) != 0)
                        {
                            Check(key + d + " 成交", true, LunSchedule.Trade(s,d));
                            favor += 10;
                        }
                        Check(key + d + " 序列化", true, LunStateCodec.TrySerialize(s,out string json,out _));
                        Check(key + d + " 读回", true, LunStateCodec.TryDeserialize(json,out s,out _));
                        Check(key + d + " 不再生成", null, LunSchedule.Due(s,d));
                        if (d < 26 && (mask & (d == 12 ? 1 : d == 16 ? 2 : 4)) != 0)
                            Check(key + d + " 回调", false, LunSchedule.Trade(s,d));
                        Check(key + d + " 好感", favor, s.Favor);
                    }
                    if (d == 23)
                    {
                        Check(key + "尚未关店", false, LunSchedule.Split(s,d,false,level));
                        Check(key + "定线", true, LunSchedule.Split(s,d,true,level));
                        Check(key + "锁定", false, LunSchedule.Split(s,24,false,0));
                    }
                    if (d == 26)
                    {
                        Check(key + "首访", 0,s.Rank);
                        Check(key + "首访好感快照", favor,s.Visit.FavorAtArrival);
                        Check(key + "首访成瘾快照", level == 0 ? 0 : level == 1 ? 1 : 3,s.Visit.TierAtArrival);
                        Check(key + "首访级别快照", 0,s.Visit.RankAtArrival);
                        Check(key + "路线", level == 0 ? "white" : "grey",s.Line);
                        Check(key + "迁移", System.Math.Min(level,12),s.Addiction);
                        Check(key + "成交记录", mask,s.EarlyTradeMask);
                    }
                }
            }
            Check("M3 拒绝非事件日", false,LunStateCodec.TryDeserialize("{\"lastEarlyDay\":19}",out _,out _));
            var old = new LunState { Rank = 2 };
            Check("M3 旧档补定线", true,LunSchedule.Split(old,26,false,-9));
            LunSchedule.Queued(old,26);
            Check("M3 D26 固定 0", 0,old.Visit.RankAtArrival);
            LunSchedule.Queued(old,33);
            Check("M3 D33 取实际等级", 2,old.Visit.RankAtArrival);
            old.LunDead = true;
            Check("M3 终局", null,LunSchedule.Due(old,40));
        }
    }
}
