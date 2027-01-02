using System.Collections.Generic;

namespace PlotExpansion.Spike.Stash
{
    /// <summary>
    /// 仅测试替身：模拟隐蔽储物格容器的追加行为（不是原版实现，不能证明实机可行性）。
    /// 支持容量上限、创建失败、无效 ID、中途失败回滚、旧物资保留校验。
    /// </summary>
    public sealed class SimulatedStashTarget : IStashDeliveryTarget
    {
        public StashAvailability Availability = StashAvailability.Available;
        public int CapacityUnits = 40;
        public readonly List<StashDropItem> Items = new List<StashDropItem>();
        public readonly HashSet<string> InvalidIdentifiers = new HashSet<string>();
        public readonly HashSet<string> UncreatableIdentifiers = new HashSet<string>();
        /// <summary>>=0 时在加入该序号（0 起）物品时模拟写入失败并回滚本批。</summary>
        public int FailAtIndex = -1;
        public int AppendCalls;

        public int UsedUnits
        {
            get { int n = 0; foreach (var i in Items) n += i.UnitCount; return n; }
        }

        public bool Contains(string identifier)
        {
            foreach (var i in Items) if (i.Identifier == identifier) return true;
            return false;
        }

        public StashAvailability Probe() => Availability;

        public StashWriteResult TryAppend(IReadOnlyList<StashDropItem> items)
        {
            AppendCalls++;
            if (Availability != StashAvailability.Available)
                return StashWriteResult.Fail(StashWriteOutcome.Unavailable, Availability.ToString());
            if (items == null || items.Count == 0)
                return StashWriteResult.Fail(StashWriteOutcome.CreationFailed, "empty batch");

            int need = 0;
            foreach (var it in items)
            {
                if (it == null || string.IsNullOrEmpty(it.Identifier)) return StashWriteResult.Fail(StashWriteOutcome.InvalidItemId, "empty identifier");
                if (InvalidIdentifiers.Contains(it.Identifier)) return StashWriteResult.Fail(StashWriteOutcome.InvalidItemId, it.Identifier);
                if (UncreatableIdentifiers.Contains(it.Identifier)) return StashWriteResult.Fail(StashWriteOutcome.CreationFailed, it.Identifier);
                if (it.UnitCount <= 0 || it.UnitValue < 0) return StashWriteResult.Fail(StashWriteOutcome.InvalidItemId, "bad count/value");
                if (it.UnitCount > int.MaxValue - need) return StashWriteResult.Fail(StashWriteOutcome.CapacityExceeded, "overflow");
                need += it.UnitCount;
            }
            if (UsedUnits + need > CapacityUnits)
                return StashWriteResult.Fail(StashWriteOutcome.CapacityExceeded, "need " + need + " used " + UsedUnits + " cap " + CapacityUnits);

            var added = new List<StashDropItem>();
            for (int i = 0; i < items.Count; i++)
            {
                if (FailAtIndex == i)
                {
                    for (int k = added.Count - 1; k >= 0; k--) Items.RemoveAt(Items.Count - 1);
                    return new StashWriteResult { Outcome = StashWriteOutcome.PartialRolledBack, RolledBackCount = added.Count, Detail = "simulated failure at index " + i };
                }
                Items.Add(items[i]);
                added.Add(items[i]);
            }
            return StashWriteResult.Ok(added.Count);
        }

        /// <summary>模拟"本批已加入的实例被撤回"（用于 Save 失败的补偿路径）。</summary>
        public int RollbackLast(int count)
        {
            int n = 0;
            for (int i = 0; i < count && Items.Count > 0; i++) { Items.RemoveAt(Items.Count - 1); n++; }
            return n;
        }
    }
}
