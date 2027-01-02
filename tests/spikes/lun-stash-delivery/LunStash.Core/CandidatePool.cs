using System;
using System.Collections.Generic;
using System.Text;
using PlotExpansion.Core;

namespace PlotExpansion.Spike.Stash
{
    /// <summary>
    /// 【临时夹具，不是正式物资池】确定性候选池 v1，仅用于验证"相同版本+种子 → 相同清单"的机制。
    /// 正式 L3/L5 商品、数量、概率、价值均未由创作者定稿（O-06/Q-09 R-03），真实池须由接入方替换实现。
    /// </summary>
    public sealed class CandidatePoolV1 : IStashPoolSource
    {
        public const int CurrentVersion = 1;

        public sealed class Entry
        {
            public string Identifier;
            public long UnitValue;
            public int MinCount;
            public int MaxCount;
        }

        // 夹具物品 ID 使用 fixture_ 前缀，避免被误当成真实原版商品 ID 或正式池内容。
        public static readonly Entry[] L3Fixture =
        {
            new Entry { Identifier = "fixture_l3_household_a", UnitValue = 18, MinCount = 1, MaxCount = 2 },
            new Entry { Identifier = "fixture_l3_household_b", UnitValue = 24, MinCount = 1, MaxCount = 2 },
            new Entry { Identifier = "fixture_l3_tool_c", UnitValue = 31, MinCount = 1, MaxCount = 1 },
            new Entry { Identifier = "fixture_l3_material_d", UnitValue = 12, MinCount = 1, MaxCount = 3 },
        };

        public static readonly Entry[] L5Fixture =
        {
            new Entry { Identifier = "fixture_l5_security_a", UnitValue = 78, MinCount = 1, MaxCount = 2 },
            new Entry { Identifier = "fixture_l5_security_b", UnitValue = 110, MinCount = 1, MaxCount = 1 },
            new Entry { Identifier = "fixture_l5_medical_c", UnitValue = 64, MinCount = 1, MaxCount = 2 },
        };

        public int Version => CurrentVersion;
        public bool Supports(int poolVersion) => poolVersion == CurrentVersion;

        public StashPoolPlan Generate(StashDelivery delivery)
        {
            if (delivery == null) return new StashPoolPlan { Supported = false, Reason = "null delivery" };
            if (!Supports(delivery.PoolVersion))
                return new StashPoolPlan { Supported = false, Reason = "unsupported pool version " + delivery.PoolVersion };
            Entry[] table;
            if (delivery.Kind == "L3") table = L3Fixture;
            else if (delivery.Kind == "L5") table = L5Fixture;
            else return new StashPoolPlan { Supported = false, Reason = "unknown kind " + delivery.Kind };

            ulong state = SeedFor(delivery);
            int want = Next(ref state, 0, 2) + 2; // 2..3 种
            var picked = new List<int>();
            while (picked.Count < want && picked.Count < table.Length)
            {
                int idx = Next(ref state, 0, table.Length - 1);
                if (!picked.Contains(idx)) picked.Add(idx);
            }
            var items = new List<StashDropItem>();
            foreach (int i in picked)
            {
                var e = table[i];
                int count = Next(ref state, e.MinCount, e.MaxCount);
                items.Add(new StashDropItem(e.Identifier, count, e.UnitValue));
            }
            return new StashPoolPlan { Supported = true, Items = items };
        }

        public static ulong SeedFor(StashDelivery d)
        {
            // 版本 + 类型 + 种子 的稳定混合：不依赖 string.GetHashCode（跨进程随机化）。
            ulong h = 1469598103934665603UL;
            foreach (char c in d.Kind ?? "") { h ^= c; h *= 1099511628211UL; }
            h ^= (ulong)(uint)d.PoolVersion; h *= 1099511628211UL;
            h ^= (ulong)(uint)d.Seed; h *= 1099511628211UL;
            h ^= (ulong)(uint)d.DeliverDay; h *= 1099511628211UL;
            return h == 0 ? 0x9E3779B97F4A7C15UL : h;
        }

        private static int Next(ref ulong state, int min, int max)
        {
            // splitmix64
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            if (max <= min) return min;
            return min + (int)(z % (ulong)(max - min + 1));
        }
    }
}
