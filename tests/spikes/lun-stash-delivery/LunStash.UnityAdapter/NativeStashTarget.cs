using System.Collections.Generic;
using UnityEngine;

namespace PlotExpansion.Spike.Stash
{
    /// <summary>
    /// 方案草案（仅编译校验，未实机运行）：把隐蔽储物格的真实接口适配成 <see cref="IStashDeliveryTarget"/>。
    /// 只使用原版公开成员：PlayerStore.dumpingGroundStashFound、EmporiumEntry.Instance.afterhourInventory /
    /// stashHolderElement、HiddenStashHelper.IsStash / IsRepaired / GetParkedItems、GameItem.contentWindow、
    /// DirectoryMaster.Has&lt;GameItem&gt; / Item、GraphUtils.CanAccept / TryAcceptAll、GameInventory.Expel。
    /// 注意：DirectoryMaster.Item 对未知 ID 会返回占位 dummy 物品而非 null，必须先 Has 校验，否则无效 ID 会被静默变成垃圾物品。
    /// </summary>
    public sealed class NativeStashTarget : IStashDeliveryTarget
    {
        public StashAvailability Probe()
        {
            var store = PlayerStore.Instance;
            if (store == null || !store.dumpingGroundStashFound) return StashAvailability.Undiscovered;
            var entry = EmporiumEntry.Instance;
            if (entry == null) return StashAvailability.NotLoaded;
            var stash = FindStash(entry);
            if (stash == null) return StashAvailability.NotLoaded;
            return HiddenStashHelper.IsRepaired(stash) ? StashAvailability.Available : StashAvailability.LockedNotRepaired;
        }

        public StashWriteResult TryAppend(IReadOnlyList<StashDropItem> items)
        {
            if (items == null || items.Count == 0) return StashWriteResult.Fail(StashWriteOutcome.CreationFailed, "empty batch");
            var entry = EmporiumEntry.Instance;
            var stash = entry == null ? null : FindStash(entry);
            var inventory = stash?.contentWindow?.child as GameInventory;
            if (inventory == null) return StashWriteResult.Fail(StashWriteOutcome.Unavailable, "stash inventory not available");

            // 1) 先只读校验全部 ID（避免创建一半才发现无效 ID）。
            foreach (var drop in items)
            {
                if (drop == null || string.IsNullOrEmpty(drop.Identifier) || !DirectoryMaster.Has<GameItem>(drop.Identifier))
                    return StashWriteResult.Fail(StashWriteOutcome.InvalidItemId, drop?.Identifier ?? "");
                if (drop.UnitCount <= 0) return StashWriteResult.Fail(StashWriteOutcome.InvalidItemId, "bad unit count");
            }

            // 2) 逐件创建与放入；任一失败则撤回本批已加入实例，旧物资保持不动（append-only）。
            var added = new List<GameItem>();
            try
            {
                foreach (var drop in items)
                {
                    for (int n = 0; n < drop.UnitCount; n++)
                    {
                        var item = DirectoryMaster.Item(drop.Identifier, isOwned: true);
                        if (item == null || !DirectoryMaster.Has<GameItem>(drop.Identifier))
                            return Rollback(inventory, added, StashWriteOutcome.CreationFailed, "create failed: " + drop.Identifier);
                        if (!GraphUtils.CanAccept(inventory, item))
                        {
                            item.Destroy();
                            return Rollback(inventory, added, StashWriteOutcome.CapacityExceeded, "no room for " + drop.Identifier);
                        }
                        int remaining = GraphUtils.TryAcceptAll(inventory, item);
                        if (remaining != 0 || item.parentInventory != inventory)
                        {
                            item.Destroy();
                            return Rollback(inventory, added, StashWriteOutcome.PartialRolledBack, "placement failed: " + drop.Identifier);
                        }
                        added.Add(item);
                    }
                }
                return StashWriteResult.Ok(added.Count);
            }
            catch (System.Exception ex)
            {
                return Rollback(inventory, added, StashWriteOutcome.PartialRolledBack, "exception: " + ex.GetType().Name);
            }
        }

        private static StashWriteResult Rollback(GameInventory inventory, List<GameItem> added, StashWriteOutcome outcome, string detail)
        {
            int removed = 0;
            for (int i = added.Count - 1; i >= 0; i--)
            {
                var item = added[i];
                if (item == null) continue;
                try
                {
                    if (item.parentInventory == inventory && inventory.Expel(item)) { item.Destroy(); removed++; }
                }
                catch { /* 保留隔离依据：未能撤回的实例数与详情由 detail 记录，交上层隔离处理 */ }
            }
            return new StashWriteResult { Outcome = outcome, RolledBackCount = removed, Detail = detail + " (rolled back " + removed + ")" };
        }

        private static GameItem FindStash(EmporiumEntry entry)
        {
            var ground = entry.afterhourInventory;
            if (ground != null)
            {
                foreach (var item in ground.childItems)
                    if (item != null && HiddenStashHelper.IsStash(item)) return item;
            }
            var holder = entry.stashHolderElement;
            if (holder != null)
            {
                foreach (var item in holder.childItems)
                    if (item != null && HiddenStashHelper.IsStash(item)) return item;
            }
            foreach (var parked in HiddenStashHelper.GetParkedItems())
                if (parked != null && HiddenStashHelper.IsStash(parked)) return parked;
            return null;
        }
    }
}
