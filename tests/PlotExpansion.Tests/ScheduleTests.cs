using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestSchedule()
        {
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
                        s.LastVisitDay = d;
                        Check(key + d + " 去重", null, LunSchedule.Due(s,d));
                        if (d < 26 && (mask & (d == 12 ? 1 : d == 16 ? 2 : 4)) != 0)
                        {
                            Check(key + d + " 成交", true, LunSchedule.Trade(s,d));
                            favor += 10;
                        }
                        Check(key + d + " 序列化", true, LunStateCodec.TrySerialize(s,out string json,out _));
                        Check(key + d + " 读回", true, LunStateCodec.TryDeserialize(json,out s,out _));
                        Check(key + d + " 不再生成", null, LunSchedule.Due(s,d));
                        if (s.Favor == favor && d < 26 && (s.EarlyTradeMask & (d == 12 ? 1 : d == 16 ? 2 : 4)) != 0)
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
                        Check(key + "路线", level == 0 ? "white" : "grey",s.Line);
                        Check(key + "迁移", System.Math.Min(level,12),s.Addiction);
                        Check(key + "成交记录", mask,s.EarlyTradeMask);
                    }
                }
            }
        }
    }
}
