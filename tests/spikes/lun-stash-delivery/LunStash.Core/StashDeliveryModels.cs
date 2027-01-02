using System;
using System.Collections.Generic;
using PlotExpansion.Core;

namespace PlotExpansion.Spike.Stash
{
    /// <summary>隐蔽储物格当前可写状态（由真实适配层从 HiddenStashHelper / PlayerStore 判定）。</summary>
    public enum StashAvailability
    {
        /// <summary>PlayerStore.dumpingGroundStashFound == false：未发现，不得投递。</summary>
        Undiscovered,
        /// <summary>场景/容器未初始化（EmporiumEntry 或 stash 实例不存在）。</summary>
        NotLoaded,
        /// <summary>储物格尚未修复（IsRepaired == false，mayInventoryAddItemFunc 拒绝放入）。</summary>
        LockedNotRepaired,
        Available
    }

    public sealed class StashDropItem
    {
        public StashDropItem(string identifier, int unitCount, long unitValue)
        {
            Identifier = identifier ?? "";
            UnitCount = unitCount;
            UnitValue = unitValue;
        }

        public string Identifier { get; }
        public int UnitCount { get; }
        public long UnitValue { get; }
        public long TotalValue => checked(UnitValue * UnitCount);
    }

    public enum StashWriteOutcome
    {
        Ok,
        Unavailable,
        CapacityExceeded,
        CreationFailed,
        InvalidItemId,
        /// <summary>写入中途失败，已回滚本批已加入项（append-only，旧物资保持不动）。</summary>
        PartialRolledBack
    }

    public sealed class StashWriteResult
    {
        public StashWriteOutcome Outcome;
        public int AddedCount;
        public int RolledBackCount;
        public string Detail = "";
        public bool Succeeded => Outcome == StashWriteOutcome.Ok;

        public static StashWriteResult Ok(int added) => new StashWriteResult { Outcome = StashWriteOutcome.Ok, AddedCount = added };
        public static StashWriteResult Fail(StashWriteOutcome outcome, string detail = "")
            => new StashWriteResult { Outcome = outcome, Detail = detail ?? "" };
    }

    /// <summary>
    /// 隐蔽储物格写入目标（真实实现由编码 A 包装 HiddenStashHelper.GetInventory + DirectoryMaster.Item + GraphUtils.TryAcceptAll）。
    /// 契约：只追加，不替换或清空已有物资；失败必须自行回滚本批已加入实例；成功返回实际加入件数。
    /// </summary>
    public interface IStashDeliveryTarget
    {
        StashAvailability Probe();
        StashWriteResult TryAppend(IReadOnlyList<StashDropItem> items);
    }

    public sealed class StashPoolPlan
    {
        public bool Supported;
        public string Reason = "";
        public IReadOnlyList<StashDropItem> Items = new StashDropItem[0];
    }

    /// <summary>确定性物资池：同一 (kind, poolVersion, seed) 必须生成完全相同的清单。</summary>
    public interface IStashPoolSource
    {
        int Version { get; }
        bool Supports(int poolVersion);
        StashPoolPlan Generate(StashDelivery delivery);
    }

    public sealed class StashDropLog
    {
        public string Kind = "";
        public int DeliverDay;
        public int PoolVersion;
        public int Seed;
        public StashWriteOutcome Outcome;
        public int ItemCount;
        public string Detail = "";
    }

    public sealed class StashDeliveryRunResult
    {
        public bool Changed;
        public bool ProbedStash;
        public StashAvailability Availability;
        public List<StashDropLog> Logs = new List<StashDropLog>();
        public int RemovedDeliveries;
        public int AddedItemStacks;
    }
}
