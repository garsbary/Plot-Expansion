using System;
using System.Diagnostics;
using System.IO;
using PlotExpansion.Core;

namespace PlotExpansion.Tests
{
    internal static partial class Program
    {
        private static int ReadWeek()
        {
            if (!LunStateCodec.TryDeserialize(Console.ReadLine(), out var s, out _) ||
                s.AddictionWeek != 4 || s.WeeklyAddictionGained != 2 || s.Addiction != 11 ||
                s.Exposure != 23.75 || s.ServiceCount != 7 || s.LastExposureTickDay != 26 ||
                LunRules.ApplyDailyExposureTick(s,26) ||
                !s.D12MedicalSold || s.D12RefusalSpoken || s.EarlyTradeMask != 1 ||
                s.LastEarlyDay != 23 || s.LastVisitDay != 26) return 1;
            s.Visit = new VisitSnapshot { Day = 28, Kind = "fri" };
            s.PendingAddictionReduction = 10;
            if (!LunRules.TryAccrueAddiction(s, AddictionSource.Purchase)) return 2;
            LunRules.CommitPendingAddiction(s);
            if (s.Addiction != 11 || s.PendingAddictionReduction != 0) return 3;
            for (int mask = 0; mask < 8; mask++)
            {
                if (!LunStateCodec.TryDeserialize(Console.ReadLine(), out var loaded, out _) ||
                    loaded.ServiceHistory != mask || loaded.D12RefusalSpoken != ((mask & 1) != 0) ||
                    loaded.D12MedicalSold != ((mask & 2) != 0) ||
                    loaded.AssailantReported != ((mask & 4) != 0)) return 4;
            }
            if (!LunStateCodec.TryDeserialize(Console.ReadLine(),out var snapshot,out _) ||
                snapshot.ReportedMask != 7 || snapshot.RoutineReview != null ||
                snapshot.Rank != 3 || snapshot.Opps[3].State != OpportunityStates.Earned ||
                new FridayReport(snapshot,40).Batch != 0 ||
                PromotionWindow.Open(snapshot,40).Batch != 8 || snapshot.Rank != 4) return 5;
            if(!LunStateCodec.TryDeserialize(Console.ReadLine(),out var retry,out _) ||
               !retry.PriorPending || retry.ThanksPending || retry.Favor!=40 ||
               PromotionWindow.Open(retry,33)!=null) return 6;
            var resumed=PromotionWindow.Open(retry,40);
            resumed.Progress(retry,"[LEN-FRI-RECOVER-PRIOR]");
            if(!resumed.Prior || resumed.Batch!=5 || retry.Favor!=40 || !resumed.Confirm(retry) ||
               retry.PriorPending || retry.ReportedMask!=5) return 7;
            if(PromotionWindow.Open(retry,47).Batch!=8 || retry.Favor!=60) return 8;
            foreach(bool warning in new[]{false,true})
            {
                if(!LunStateCodec.TryDeserialize(Console.ReadLine(),out var interrupted,out _) ||
                   interrupted.Favor!=80 || interrupted.Rank!=4 || interrupted.ReportedMask!=(warning?15:3) ||
                   interrupted.RoutineReview!=null) return 9;
                var follow=PromotionWindow.Open(interrupted,68);
                if(follow.Batch!=(warning?16:12) || interrupted.Favor!=(warning?100:80)) return 10;
            }
            return 0;
        }

        private static void TestWeekly()
        {
            foreach (int value in new[] { 4, 5, 8, 9 })
            {
                int tier = LunRules.GetAddictionTier(LunLines.Grey, value);
                Check("tier " + value, value == 4 ? 1 : value == 9 ? 3 : 2, tier);
                foreach (var id in new[]{LunPurchase.Drug.None,LunPurchase.Drug.General,LunPurchase.Drug.Strong,LunPurchase.Drug.Conflict})
                {
                    Check("white public " + id, false, LunRules.KeepsHandoff(LunLines.White, tier, id));
                    Check("grey " + value + id, id==LunPurchase.Drug.Strong,
                        LunRules.KeepsHandoff(LunLines.Grey, tier, id));
                }
            }
            foreach (int e in new[] { 749, 750, 999, 1000 })
            foreach (int t in new[] { 749, 750 })
                Check("actual " + e + "/" + t, (e == 1000, e == 750 || e == 999, t == 750),
                    LunRules.ChemicalEffects(e, t));

            var mixed = GreyPost(4, 0);
            mixed.Visit = new VisitSnapshot { Day = 26, TierAtArrival = 1 };
            int publicCount = 0;
            foreach (string id in new[] { "fanta_pill", "dream_dust", "other", "dream_dust" })
            {
                if (LunRules.KeepsHandoff(mixed.Line, mixed.Visit.TierAtArrival, id=="other"?LunPurchase.Drug.None:LunPurchase.Drug.Strong))
                    LunRules.TryAccrueAddiction(mixed, AddictionSource.Contraband);
                else publicCount++;
            }
            Check("mixed public and private", (1, 1), (publicCount, mixed.PendingAddictionDelta));
            LunRules.CommitPendingAddiction(mixed);
            mixed.Visit = new VisitSnapshot { Day = 27, TierAtArrival = 2 };
            LunRules.TryAccrueAddiction(mixed, AddictionSource.Purchase);
            LunRules.TryAccrueAddiction(mixed, AddictionSource.Overreach);
            LunRules.CommitPendingAddiction(mixed);
            Check("two visits share one cap", (6, 2), (mixed.Addiction, mixed.WeeklyAddictionGained));

            foreach (bool pillFirst in new[] { false, true })
            {
                var s = GreyPost(9, 0);
                s.Visit = new VisitSnapshot { Day = 26, TierAtArrival = 3, Kind = "fri" };
                bool Acquire(bool pill, int potency) =>
                    LunRules.RecordChemicalPurchase(s, pill ? "fanta_pill" : "dream_dust", potency);
                Check("weak pill", false, Acquire(true, 999));
                Check("first purchase source", true, Acquire(pillFirst, 1000));
                Check("shared purchase source", false, Acquire(!pillFirst, 1000));
                Check("handoff independent", true, LunRules.TryAccrueAddiction(s, AddictionSource.Contraband));
                Check("overreach independent", true, LunRules.TryAccrueAddiction(s, AddictionSource.Overreach));
                Check("pending", 3, s.PendingAddictionDelta);
                LunRules.CommitPendingAddiction(s);
                LunRules.CommitPendingAddiction(s);
                Check("weekly cap", (11, 4, 2), (s.Addiction, s.AddictionWeek, s.WeeklyAddictionGained));
                s.Visit = null;
                s.EarlyTradeMask = 1;
                s.D12MedicalSold = true;
                s.LastEarlyDay = 23;
                s.LastVisitDay = 26;
                s.Exposure = 23.75;
                s.ServiceCount = 7;
                s.LastExposureTickDay = 26;
                Check("week save", true, LunStateCodec.TrySerialize(s, out var json, out _));
                if (pillFirst)
                {
                    var start = new ProcessStartInfo(Environment.ProcessPath)
                        { UseShellExecute = false, RedirectStandardInput = true };
                    if (string.Equals(Path.GetFileNameWithoutExtension(start.FileName), "dotnet", StringComparison.OrdinalIgnoreCase))
                        start.ArgumentList.Add(typeof(Program).Assembly.Location);
                    start.ArgumentList.Add("--read-week");
                    using var process = Process.Start(start);
                    process.StandardInput.WriteLine(json);
                    for (int mask = 0; mask < 8; mask++)
                    {
                        var flags = new LunState { ServiceHistory=mask, D12RefusalSpoken = (mask & 1) != 0,
                            D12MedicalSold = (mask & 2) != 0, AssailantReported = (mask & 4) != 0 };
                        Check("D12-13 child fixture " + mask, true, LunStateCodec.TrySerialize(flags,out var line,out _));
                        process.StandardInput.WriteLine(line);
                    }
                    process.StandardInput.WriteLine(SerializeOrNull(ReportFixture()));
                    var retry=Contributions((1,29),(3,26),(4,27));
                    retry.OverreachHistory=2;
                    retry.ThanksPending=true;
                    PromotionWindow.Open(retry,33).Progress(retry,"[LEN-FRI-RECOVER-THANKS]");
                    process.StandardInput.WriteLine(SerializeOrNull(retry));
                    foreach(bool warning in new[]{false,true})
                    {
                        var interrupted=Promotions(3);
                        interrupted.ReportedMask=3;
                        interrupted.Opps[2].State="open";
                        LunRules.CompleteOpportunity(interrupted,3,54);
                        PromotionWindow.Record(interrupted,4,57);
                        var f=PromotionWindow.Open(interrupted,61);
                        f.Progress(interrupted,"[LEN-FRI-RANK-DOUBLE-W]");
                        if(warning) f.Progress(interrupted,"[LEN-FRI-RANK4-INFO]");
                        LunRules.FinishFriday(interrupted);
                        PromotionWindow.Record(interrupted,5,63);
                        process.StandardInput.WriteLine(SerializeOrNull(interrupted));
                    }
                    process.StandardInput.Close();
                    process.WaitForExit();
                    Check("fresh process Sunday suppresses reduction", 0, process.ExitCode);
                }
                s.Visit = new VisitSnapshot { Day = 29 };
                LunRules.TryAccrueAddiction(s, AddictionSource.Purchase);
                LunRules.TryAccrueAddiction(s, AddictionSource.Contraband);
                LunRules.CommitPendingAddiction(s);
                Check("Monday counts actual gain", (12, 5, 1), (s.Addiction, s.AddictionWeek, s.WeeklyAddictionGained));
                s.Visit = new VisitSnapshot { Day = 28 };
                s.PendingAddictionReduction = 10;
                LunRules.CommitPendingAddiction(s);
                Check("stale day", (12, 5, 1), (s.Addiction, s.AddictionWeek, s.WeeklyAddictionGained));
            }
            Check("legacy", true, LunStateCodec.TryDeserialize("{}", out var old, out _));
            Check("legacy budget", (0, 0), (old.AddictionWeek, old.WeeklyAddictionGained));
            foreach (string json in new[] { "{\"addictionWeek\":true}", "{\"weeklyAddictionGained\":1}",
                "{\"addictionWeek\":4,\"weeklyAddictionGained\":3}", "{\"weeklyAddictionGained\":\"0\"}" })
                Check("reject " + json, false, LunStateCodec.TryDeserialize(json, out _, out _));

            var guard = new SaveSessionGuard();
            var a = GreyPost(5, 0);
            a.AddictionWeek = 4;
            a.WeeklyAddictionGained = 2;
            a.Exposure = 20.25;
            a.ServiceCount = 7;
            var first = guard.BeginSession(a, "one", 1);
            foreach (int slot in new[] { 2, 1 })
            {
                var fresh = GreyPost(5, 0);
                guard.BeginSession(fresh, "new" + slot, slot);
                Check("reject previous run " + slot, false, guard.IsCurrent(first, fresh, "new" + slot));
                fresh.Visit = new VisitSnapshot { Day = 26 };
                LunRules.TryAccrueAddiction(fresh, AddictionSource.Purchase);
                LunRules.CommitPendingAddiction(fresh);
                Check("isolated " + slot, (1,2,0.0,0,20.25,7),
                    (fresh.WeeklyAddictionGained,a.WeeklyAddictionGained,fresh.Exposure,fresh.ServiceCount,a.Exposure,a.ServiceCount));
            }
        }
    }
}
