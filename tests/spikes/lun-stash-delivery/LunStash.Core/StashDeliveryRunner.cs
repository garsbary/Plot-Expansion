using System;
using System.Collections.Generic;
using PlotExpansion.Core;

namespace PlotExpansion.Spike.Stash
{
    /// <summary>
    /// 周一（或任何已到期日）投递执行器。只使用正式 <see cref="ServiceOrder.StageDrop"/> 与真实
    /// <see cref="LunStateCodec"/> 克隆；对状态副本操作，全部成功记录后通过 commit 原子替换调用方状态。
    /// 不写任何正式存档字段、不引用 Unity；真实适配层负责把 commit 的结果交给现有 LunStateService.TryMutate。
    /// </summary>
    public sealed class StashDeliveryRunner
    {
        public static readonly string[] KindOrder = { "L3", "L5" };

        /// <summary>
        /// 执行一次投递扫描。返回 Changed 时调用方必须把 commit 成功落盘（见报告第五节保存事务建议）。
        /// 若 Changed 但 commit 失败/未持久化：调用方应使用 <paramref name="onAppliedItems"/> 记录的本批实例回滚库存，
        /// 保持待办未清，下次重试；不得让"库存已写入但待办仍在"落盘。
        /// </summary>
        public StashDeliveryRunResult Run(LunState current, int day, IStashDeliveryTarget target, IStashPoolSource pool,
            Action<LunState> commit, Action<IReadOnlyList<StashDropItem>> onAppliedItems = null)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            var result = new StashDeliveryRunResult();
            if (day <= 0 || current.StashDeliveries == null || current.StashDeliveries.Count == 0) return result;

            bool anyDue = false;
            foreach (var d in current.StashDeliveries)
            {
                if (d != null && IsKnownKind(d.Kind) && d.DeliverDay <= day) { anyDue = true; break; }
            }
            if (!anyDue) return result;

            result.ProbedStash = true;
            result.Availability = target.Probe();
            if (result.Availability != StashAvailability.Available)
            {
                // 未发现/未加载/未修复：保持待办，不扣费、不生成物品，等待下次扫描。
                foreach (var d in current.StashDeliveries)
                {
                    if (d == null || !IsKnownKind(d.Kind) || d.DeliverDay > day) continue;
                    result.Logs.Add(new StashDropLog
                    {
                        Kind = d.Kind, DeliverDay = d.DeliverDay, PoolVersion = d.PoolVersion, Seed = d.Seed,
                        Outcome = StashWriteOutcome.Unavailable, Detail = result.Availability.ToString()
                    });
                }
                return result;
            }

            if (!LunStateCodec.TrySerialize(current, out var json, out var serErr))
                throw new InvalidOperationException("formal state serialize failed: " + serErr);
            if (!LunStateCodec.TryDeserialize(json, out var working, out var deErr))
                throw new InvalidOperationException("formal state clone failed: " + deErr);

            var applied = new List<StashDropItem>();
            foreach (var kind in KindOrder)
            {
                // 同一 kind 可能有多条到期记录（例如上周投递失败遗留）；逐条处理直到无到期项或失败。
                while (true)
                {
                    // 正式 ServiceOrder.StageDrop 硬编码只匹配 PoolVersion == 1；其他版本的待办不会被处理也不得被静默删除。
                    StashDelivery formalDue = null, blocked = null;
                    foreach (var d in working.StashDeliveries)
                    {
                        if (d == null || d.Kind != kind || d.DeliverDay > day) continue;
                        if (d.PoolVersion == 1) { if (formalDue == null) formalDue = d; }
                        else if (blocked == null) blocked = d;
                    }
                    if (formalDue == null)
                    {
                        if (blocked != null)
                        {
                            result.Logs.Add(new StashDropLog
                            {
                                Kind = blocked.Kind, DeliverDay = blocked.DeliverDay, PoolVersion = blocked.PoolVersion, Seed = blocked.Seed,
                                Outcome = StashWriteOutcome.CreationFailed,
                                Detail = "formal StageDrop only accepts poolVersion 1; entry left pending"
                            });
                        }
                        break;
                    }
                    var due = formalDue;
                    var log = new StashDropLog { Kind = due.Kind, DeliverDay = due.DeliverDay, PoolVersion = due.PoolVersion, Seed = due.Seed };
                    result.Logs.Add(log);
                    bool ok;
                    try
                    {
                        ok = ServiceOrder.StageDrop(working, kind, day, entry =>
                        {
                            if (entry == null || entry.Kind != kind) { log.Detail = "entry mismatch"; return false; }
                            if (!pool.Supports(entry.PoolVersion))
                            {
                                log.Outcome = StashWriteOutcome.CreationFailed;
                                log.Detail = "unsupported pool version " + entry.PoolVersion + " (supported " + pool.Version + ")";
                                return false;
                            }
                            var plan = pool.Generate(entry);
                            if (plan == null || !plan.Supported)
                            {
                                log.Outcome = StashWriteOutcome.CreationFailed;
                                log.Detail = plan?.Reason ?? "pool plan unsupported";
                                return false;
                            }
                            if (plan.Items.Count == 0)
                            {
                                log.Outcome = StashWriteOutcome.CreationFailed;
                                log.Detail = "empty plan";
                                return false;
                            }
                            var write = target.TryAppend(plan.Items);
                            log.Outcome = write.Outcome;
                            log.ItemCount = write.AddedCount;
                            log.Detail = write.Detail;
                            if (!write.Succeeded) return false;
                            applied.AddRange(plan.Items);
                            return true;
                        });
                    }
                    catch (Exception ex)
                    {
                        // 适配层抛出异常：视为本次投递失败，待办保留（working 中未移除）。
                        log.Outcome = StashWriteOutcome.CreationFailed;
                        log.Detail = "exception: " + ex.GetType().Name + ": " + ex.Message;
                        ok = false;
                    }
                    if (!ok) break;
                }
            }

            int remaining = 0;
            foreach (var d in working.StashDeliveries) if (d != null) remaining++;
            result.RemovedDeliveries = current.StashDeliveries.Count - remaining;
            if (result.RemovedDeliveries > 0)
            {
                result.Changed = true;
                result.AddedItemStacks = applied.Count;
                commit?.Invoke(working);
                if (applied.Count > 0) onAppliedItems?.Invoke(applied);
            }
            return result;
        }

        private static bool IsKnownKind(string kind) => kind == "L3" || kind == "L5";
    }
}
