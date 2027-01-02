using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static void TestSchedule()
        {
            { int level=0;
            foreach(int day in new[]{12,16,21})
            {
                var visit=new EarlyGain();
                var item=new object();
                Check("first sale callback",true,visit.BeginSale(item));
                Check("same object callback",false,visit.BeginSale(item));
                Check("different physical item",true,visit.BeginSale(new object()));
                Check("ordinary",level,visit.Apply(level,level));
                int increment=day==16?2:1;
                Check("first",level+1,visit.Apply(level,level+increment));
                level++;
                Check("another real sale",level,visit.Apply(level,level+increment));
                Check("treatment",level-1,visit.Apply(level,level-1));
                Check("no refresh",level-1,visit.Apply(level-1,level));
                visit.Close();
                visit.Close();
                Check("late unseen item after dismissal",false,visit.BeginSale(new object()));
                Check("late duplicate after dismissal",false,visit.BeginSale(item));
            }
            Check("old save retained",11,new EarlyGain().Apply(11,11)); }
            foreach (string json in new[] { "{\"lastEarlyDay\":23}", "{\"lastEarlyDay\":21}", "{\"earlyTradeMask\":4}", "{\"lastExposureTickDay\":22}" })
            {
                Check("migration " + json, true, LunStateCodec.TryDeserialize(json, out var saved, out _));
                Check("no rollback repeat", null, LunSchedule.Due(saved,21));
                Check("no former visit", null, LunSchedule.Due(saved,23));
                Check("catch up", true, LunSchedule.Split(saved,22,false,2));
                Check("no second split", false, LunSchedule.Split(saved,23,true,0));
                Check("no invented trade", (0,2), (saved.Favor,saved.Addiction));
            }
            var healing = new LunState { ThanksPending = true };
            LunSchedule.Queued(healing,21);
            Check("queued only", LunPhases.Pre, healing.Phase);
            LunSchedule.Split(healing,21,true,0);
            Check("first white", (LunLines.White,false), (healing.Line,healing.ThanksPending));
            var grey = new LunState();
            LunSchedule.Split(grey,21,true,4);
            for (int d = 21; d <= 25; d++)
            {
                Check("water only " + d,false,LunRules.ApplyDailyExposureTick(grey,d));
                Check("persist " + d,true,LunStateCodec.TrySerialize(grey,out var data,out _));
                Check("reload " + d,true,LunStateCodec.TryDeserialize(data,out grey,out _));
                Check("before D26", (d,0.0), (grey.LastExposureTickDay,grey.Exposure));
            }
            Check("no visitor required",true,LunRules.ApplyDailyExposureTick(grey,26));
            grey.Addiction = 5;
            Check("arrival tier locked",false,LunRules.ApplyDailyExposureTick(grey,26));
            Check("first day",1.0,grey.Exposure);
            Check("post trade forecast",7.25,LunRules.ExpectedExposure(grey));
            LunRules.ApplyDailyExposureTick(grey,27);
            Check("next day",2.25,grey.Exposure);
            foreach (bool spoken in new[]{false,true})
            foreach (bool sold in new[]{false,true})
            {
                var d12 = new LunState { D12RefusalSpoken=spoken, D12MedicalSold=sold, EarlyTradeMask=1 };
                Check("D12 save",true,LunStateCodec.TrySerialize(d12,out string json,out _));
                Check("D12 load",true,LunStateCodec.TryDeserialize(json,out var copy,out _));
                Check("D12 refusal",spoken,copy.D12RefusalSpoken);
                Check("D12 medical",sold,copy.D12MedicalSold);
                Check("legacy",spoken,copy.D12RefusalSpoken);
                Check("medicine thanks",sold,LunSchedule.DutyOpening(copy)?.Contains("SALE-THANKS")==true);
                Check("D16 eligible",LunSchedule.Duty,LunSchedule.Due(copy,16));
            }
            Check("D12 old",true,LunStateCodec.TryDeserialize("{\"earlyTradeMask\":1}",out var oldD12,out _));
            Check("D12 no inference",false,oldD12.D12RefusalSpoken || oldD12.D12MedicalSold);
            Check("D12 dust alone",true,LunSchedule.HealingSale("dream_dust",false));
            Check("D12 ordinary",true,LunSchedule.HealingSale("bandage_item",true));
            Check("D12 paid dual tag",true,LunSchedule.HealingSale("fanta_pill",true));
            Check("legacy report",false,oldD12.AssailantReported);
            foreach (string keyName in new[]{"d12RefusalSpoken","d12MedicalSold","assailantReported"})
                Check("D12 strict",false,LunStateCodec.TryDeserialize("{\""+keyName+"\":1}",out _,out _));
            foreach (string id in new[]{"officerLunInspection","officerLunSurplus","officerLunShot","officerLunBackOnDuty","normal","officerLunVisit","lunCriminel","eleanor"})
                Check("M3 旧剧情过滤 " + id, id == "officerLunInspection" || id == "officerLunSurplus", LunSchedule.Suppress(24,id));
            foreach (string invalid in new[]{"8","-1","true","1.5","\"1\""})
                Check("M3 严格校验 " + invalid, false, LunStateCodec.TryDeserialize("{\"earlyTradeMask\":" + invalid + "}",out _,out _));
            var cured=Promotions(0,false,"grey");
            LunSchedule.BatteryBoundary(cured,36,false);
            cured=ReloadWindow(cured);
            cured.Line="white";
            cured.ThanksPending=true;
            LunSchedule.BatteryBoundary(cured,41,false);
            Check("D40 cured keeps D41",LunSchedule.Battery,LunSchedule.Due(cured,41));
            LunSchedule.Queued(cured,41);
            Check("defer thanks",true,cured.ThanksPending);
            Check("battery sale",true,LunRules.CompleteOpportunity(cured,2,41));
            Check("battery duplicate",false,LunRules.CompleteOpportunity(cured,2,41));
            Check("battery capacity",true,LunSchedule.BatteryTarget(true,true,250));
            Check("remaining only",false,LunSchedule.BatteryTarget(true,true,1000));
            Check("wrong type",false,LunSchedule.BatteryTarget(false,true,250));
            for (int mask = 0; mask < 8; mask++)
            foreach (int level in new[]{0,1,13})
            {
                var s = new LunState();
                string key = $"M3 {mask}/{level} ";
                int favor = 0;
                for (int d = 1; d <= 48; d++)
                {
                    LunSchedule.BatteryBoundary(s,d,false);
                    string id = d==(level==0?36:41) ? LunSchedule.Battery : d == 12 ? "officerLunShot" : d == 16 ? "officerLunBackOnDuty" :
                        d == 21 ? "plotlun_medical" : d == 29 ? "plotlun_night" : d == 26 || d == 33 || d == 40 || d == 47 ? "plotlun_fri" : null;
                    Check(key + d + " 日程", id, LunSchedule.Due(s,d));
                    if (id != null)
                    {
                        LunSchedule.Queued(s,d);
                        Check(key + d + " 周五记录", d < 26 ? 0 : d == 29 ? 26 : d,s.LastVisitDay);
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
                    if (d == 21)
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
