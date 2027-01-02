using System;
using System.Collections.Generic;
using System.Linq;
using PlotExpansion.Core;
using PlotExpansion.Spike.Stash;

namespace PlotExpansion.Spike.Stash.Tests
{
    internal static class Program
    {
        private static int assertions, passed, failed;

        private static void True(bool cond, string msg) { assertions++; if (!cond) throw new Exception("assert failed: " + msg); }
        private static void Eq<T>(T exp, T act, string msg)
        {
            assertions++;
            if (!EqualityComparer<T>.Default.Equals(exp, act))
                throw new Exception($"assert failed: {msg} (expected={exp}, actual={act})");
        }
        private static void Run(string name, Action test)
        {
            try { test(); passed++; Console.WriteLine("[PASS] " + name); }
            catch (Exception ex) { failed++; Console.WriteLine("[FAIL] " + name + " :: " + ex.Message); }
        }

        private static LunState Fresh() => new LunState();
        private static string Json(LunState s) { if (!LunStateCodec.TrySerialize(s, out var j, out var e)) throw new Exception("serialize: " + e); return j; }
        private static LunState Clone(LunState s) { if (!LunStateCodec.TryDeserialize(Json(s), out var c, out var e)) throw new Exception("deserialize: " + e); return c; }
        private static LunState With(string kind, int deliverDay, int poolVersion, int seed)
        {
            var s = Fresh();
            s.StashDeliveries.Add(new StashDelivery { Kind = kind, DeliverDay = deliverDay, PoolVersion = poolVersion, Seed = seed });
            return s;
        }
        private static (LunState next, StashDeliveryRunResult r) Exec(LunState s, int day, SimulatedStashTarget t, IStashPoolSource p = null)
        {
            var runner = new StashDeliveryRunner();
            LunState committed = null;
            var r = runner.Run(s, day, t, p ?? new CandidatePoolV1(), x => committed = x);
            return (committed ?? s, r);
        }
        private static string PlanSig(IReadOnlyList<StashDropItem> items)
            => string.Join(",", items.Select(i => i.Identifier + "x" + i.UnitCount + "@" + i.UnitValue));

        private static void Main()
        {
            Console.WriteLine("Lun stash delivery spike tests (offline; formal Core linked read-only; no Unity/real save)");

            // ── 正式核心行为核对 ──────────────────────────────────────
            Run("formal Stage: L3/L5 set DeliverDay = Friday+3 (Monday=36) and require stash found", () =>
            {
                foreach (int target in new[] { 3, 5 })
                {
                    var s = Fresh();
                    s.Favor = 100;
                    s.Visit = new VisitSnapshot { Kind = "fri", Day = 33, RankAtArrival = target, TierAtArrival = 3 };
                    True(!ServiceOrder.Stage(s, 33, target, false, 0, 7, ServicePaymentEffect.Ineffective), "stash precondition blocks acceptance");
                    True(s.StashDeliveries.Count == 0 && s.Favor == 100, "no fee/no pending when stash missing");
                    True(ServiceOrder.Stage(s, 33, target, true, 0, 7, ServicePaymentEffect.Ineffective), "accepted with stash");
                    Eq(1, s.StashDeliveries.Count, "one pending");
                    Eq("L" + target, s.StashDeliveries[0].Kind, "kind");
                    Eq(36, s.StashDeliveries[0].DeliverDay, "DeliverDay = 33+3 = 36");
                    Eq(1, s.StashDeliveries[0].PoolVersion, "pool version 1");
                    Eq(7, s.StashDeliveries[0].Seed, "seed");
                }
            });

            Run("formal codec: old save without stashDeliveries loads empty, not null", () =>
            {
                True(LunStateCodec.TryDeserialize("{}", out var legacy, out var err), "deserialize {} : " + err);
                True(legacy.StashDeliveries != null && legacy.StashDeliveries.Count == 0, "default empty list");
                var t = new SimulatedStashTarget();
                var (_, r) = Exec(legacy, 36, t);
                True(!r.Changed && !r.ProbedStash && r.Logs.Count == 0, "nothing to deliver, no probe");
                Eq(0, t.AppendCalls, "stash untouched");
            });

            // ── 基本投递 ────────────────────────────────────────────
            Run("L3 alone on due Monday delivers once and consumes the pending entry", () =>
            {
                var t = new SimulatedStashTarget();
                var s = With("L3", 36, 1, 11);
                var before = Json(s);
                var (next, r) = Exec(s, 36, t);
                True(r.Changed && r.RemovedDeliveries == 1, "changed, one removed");
                Eq(1, r.Logs.Count, "one log");
                Eq(StashWriteOutcome.Ok, r.Logs[0].Outcome, "ok");
                Eq(0, next.StashDeliveries.Count, "pending consumed");
                True(t.Items.Count >= 2, "fixture pool appended >= 2 stacks");
                Eq(1, t.AppendCalls, "single append call");
                Eq(before, Json(s), "input state object untouched (working copy only)");
                True(r.Logs[0].ItemCount == t.Items.Count, "log reports appended stacks");
            });

            Run("L5 alone on due Monday delivers independent pool", () =>
            {
                var t = new SimulatedStashTarget();
                var (next, r) = Exec(With("L5", 36, 1, 11), 36, t);
                True(r.Changed, "changed");
                Eq(1, r.Logs.Count, "one log");
                Eq("L5", r.Logs[0].Kind, "kind");
                True(t.Items.All(i => i.Identifier.StartsWith("fixture_l5_")), "only L5 pool items");
                Eq(0, next.StashDeliveries.Count, "pending consumed");
            });

            Run("both L3 and L5 due same Monday: both delivered, deterministic order, both consumed", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var s = With("L3", 36, 1, 21);
                s.StashDeliveries.Add(new StashDelivery { Kind = "L5", DeliverDay = 36, PoolVersion = 1, Seed = 22 });
                var (next, r) = Exec(s, 36, t);
                True(r.Changed, "changed");
                Eq(2, r.Logs.Count, "two logs");
                Eq("L3", r.Logs[0].Kind, "L3 first");
                Eq("L5", r.Logs[1].Kind, "L5 second");
                Eq(0, next.StashDeliveries.Count, "both consumed");
                True(t.Contains("fixture_l3_household_a") || t.Items.Any(i => i.Identifier.StartsWith("fixture_l3_")), "L3 items present");
                True(t.Items.Any(i => i.Identifier.StartsWith("fixture_l5_")), "L5 items present");
            });

            Run("before due day: nothing probed, nothing appended, pending kept", () =>
            {
                var t = new SimulatedStashTarget();
                var s = With("L3", 36, 1, 11);
                var (next, r) = Exec(s, 35, t);
                True(!r.Changed && !r.ProbedStash && r.Logs.Count == 0, "no-op before Monday");
                Eq(0, t.AppendCalls, "no append");
                Eq(1, next.StashDeliveries.Count, "pending kept");
            });

            Run("late catch-up (day 38 with due 36) still delivers once", () =>
            {
                var t = new SimulatedStashTarget();
                var (next, r) = Exec(With("L3", 36, 1, 11), 38, t);
                True(r.Changed && r.Logs[0].Outcome == StashWriteOutcome.Ok, "late delivery ok");
                Eq(0, next.StashDeliveries.Count, "consumed");
            });

            Run("repeat call same Monday is idempotent (no duplicate items, no extra append)", () =>
            {
                var t = new SimulatedStashTarget();
                var (s1, r1) = Exec(With("L5", 36, 1, 33), 36, t);
                int count = t.Items.Count;
                var (s2, r2) = Exec(s1, 36, t);
                True(r1.Changed && !r2.Changed, "second run no-op");
                Eq(0, r2.Logs.Count, "no logs");
                Eq(count, t.Items.Count, "no duplicate items");
                Eq(1, t.AppendCalls, "append called once");
                Eq(0, s1.StashDeliveries.Count + s2.StashDeliveries.Count, "no pending");
            });

            Run("reload after delivery: persisted state has no pending, items stay", () =>
            {
                var t = new SimulatedStashTarget();
                var (s1, _) = Exec(With("L3", 36, 1, 44), 36, t);
                var reloaded = Clone(s1); // JSON roundtrip through formal codec
                var (s2, r2) = Exec(reloaded, 36, t);
                True(!r2.Changed, "no redelivery after reload");
                Eq(s1.StashDeliveries.Count, reloaded.StashDeliveries.Count, "pending state preserved");
                True(t.Items.Count > 0 && t.Items.Any(i => i.Identifier.StartsWith("fixture_l3_")), "items still in stash");
            });

            Run("multiple same-kind pending (legacy state) both delivered in one run", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 300 };
                var s = Fresh();
                s.StashDeliveries.Add(new StashDelivery { Kind = "L3", DeliverDay = 29, PoolVersion = 1, Seed = 1 });
                s.StashDeliveries.Add(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = 2 });
                var (next, r) = Exec(s, 36, t);
                True(r.Changed, "changed");
                Eq(2, r.Logs.Count, "both due entries processed");
                Eq(2, r.RemovedDeliveries, "both removed");
                Eq(0, next.StashDeliveries.Count, "none left");
            });

            // ── 失败保留 ────────────────────────────────────────────
            Run("stash unavailable states keep pending and append nothing", () =>
            {
                foreach (var avail in new[] { StashAvailability.Undiscovered, StashAvailability.NotLoaded, StashAvailability.LockedNotRepaired })
                {
                    var t = new SimulatedStashTarget { Availability = avail };
                    var s = With("L3", 36, 1, 11);
                    var (next, r) = Exec(s, 36, t);
                    True(!r.Changed && r.ProbedStash, "probed but unchanged");
                    Eq(1, r.Logs.Count, "one failure log");
                    Eq(StashWriteOutcome.Unavailable, r.Logs[0].Outcome, "unavailable logged");
                    Eq(avail.ToString(), r.Logs[0].Detail, "detail carries state");
                    Eq(0, t.AppendCalls, "append not attempted");
                    Eq(1, next.StashDeliveries.Count, "pending kept");
                }
            });

            Run("capacity insufficient keeps pending, then retry succeeds once", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 3 };
                var s = With("L5", 36, 1, 11);
                var (next, r) = Exec(s, 36, t);
                True(!r.Changed, "failed");
                Eq(StashWriteOutcome.CapacityExceeded, r.Logs[0].Outcome, "capacity failure");
                Eq(0, t.Items.Count, "nothing added");
                Eq(1, next.StashDeliveries.Count, "pending kept");
                t.CapacityUnits = 100;
                var (next2, r2) = Exec(next, 36, t);
                True(r2.Changed && r2.Logs[0].Outcome == StashWriteOutcome.Ok, "retry ok");
                Eq(0, next2.StashDeliveries.Count, "consumed after retry");
                int afterFirst = t.Items.Count;
                var (_, r3) = Exec(next2, 36, t);
                True(!r3.Changed && t.Items.Count == afterFirst, "no duplicate on third call");
            });

            Run("existing unclaimed items are preserved (append-only)", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var oldItem = new StashDropItem("unclaimed_old_item", 2, 15);
                t.Items.Add(oldItem);
                var (_, r) = Exec(With("L3", 36, 1, 11), 36, t);
                True(r.Changed, "delivered");
                True(ReferenceEquals(t.Items[0], oldItem), "old item instance remains first");
                Eq("unclaimed_old_item", t.Items[0].Identifier, "old item untouched");
                True(t.Items.Count > 1, "new items appended");
            });

            Run("partial append failure rolls back and keeps pending; retry yields exactly one batch", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200, FailAtIndex = 1 };
                var s = With("L3", 36, 1, 11);
                var (next, r) = Exec(s, 36, t);
                True(!r.Changed, "not committed");
                Eq(StashWriteOutcome.PartialRolledBack, r.Logs[0].Outcome, "partial rolled back");
                Eq(0, t.Items.Count, "no leftovers from failed batch");
                Eq(1, next.StashDeliveries.Count, "pending kept");
                t.FailAtIndex = -1;
                var (next2, r2) = Exec(next, 36, t);
                True(r2.Changed && r2.Logs[0].Outcome == StashWriteOutcome.Ok, "retry ok");
                var sig = PlanSig(t.Items);
                var (_, r3) = Exec(next2, 36, t);
                True(!r3.Changed && PlanSig(t.Items) == sig, "no duplicate after retry");
            });

            Run("item creation failure keeps pending and adds nothing", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var plan = new CandidatePoolV1().Generate(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = 11 });
                t.UncreatableIdentifiers.Add(plan.Items[0].Identifier);
                var (next, r) = Exec(With("L3", 36, 1, 11), 36, t);
                True(!r.Changed, "failed");
                Eq(StashWriteOutcome.CreationFailed, r.Logs[0].Outcome, "creation failed");
                Eq(0, t.Items.Count, "nothing added");
                Eq(1, next.StashDeliveries.Count, "pending kept");
            });

            Run("invalid item id keeps pending and adds nothing", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var plan = new CandidatePoolV1().Generate(new StashDelivery { Kind = "L5", DeliverDay = 36, PoolVersion = 1, Seed = 12 });
                t.InvalidIdentifiers.Add(plan.Items[0].Identifier);
                var (next, r) = Exec(With("L5", 36, 1, 12), 36, t);
                True(!r.Changed, "failed");
                Eq(StashWriteOutcome.InvalidItemId, r.Logs[0].Outcome, "invalid id");
                Eq(0, t.Items.Count, "nothing added");
                Eq(1, next.StashDeliveries.Count, "pending kept");
            });

            Run("adapter exception keeps pending (no partial state change)", () =>
            {
                var s = With("L3", 36, 1, 11);
                var runner = new StashDeliveryRunner();
                LunState committed = null;
                var r = runner.Run(s, 36, new ThrowingTarget(), new CandidatePoolV1(), x => committed = x);
                True(!r.Changed && committed == null, "no commit");
                Eq(StashWriteOutcome.CreationFailed, r.Logs[0].Outcome, "exception mapped to failure");
                True(r.Logs[0].Detail.Contains("InvalidOperationException"), "detail keeps exception type");
                Eq(1, s.StashDeliveries.Count, "pending kept");
            });

            // ── 种子、版本 ──────────────────────────────────────────
            Run("same seed + version + kind produces identical plan; different seeds differ", () =>
            {
                var pool = new CandidatePoolV1();
                var a = pool.Generate(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = 99 });
                var b = pool.Generate(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = 99 });
                Eq(PlanSig(a.Items), PlanSig(b.Items), "identical for same seed");
                var sigs = new HashSet<string>();
                for (int seed = 0; seed < 20; seed++)
                    sigs.Add(PlanSig(pool.Generate(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = seed }).Items));
                True(sigs.Count > 3, "different seeds vary (" + sigs.Count + " distinct)");
                var c = pool.Generate(new StashDelivery { Kind = "L5", DeliverDay = 36, PoolVersion = 1, Seed = 99 });
                True(c.Items.All(i => i.Identifier.StartsWith("fixture_l5_")), "kind selects pool");
            });

            Run("pool version change: v2 entry is blocked by formal StageDrop filter and stays pending", () =>
            {
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var s = With("L3", 36, 2, 11);
                var (next, r) = Exec(s, 36, t, new CandidatePoolV1());
                True(!r.Changed, "not delivered");
                Eq(1, r.Logs.Count, "one blocked log");
                Eq(StashWriteOutcome.CreationFailed, r.Logs[0].Outcome, "logged unsupported");
                True(r.Logs[0].Detail.Contains("poolVersion 1"), "detail mentions formal filter");
                Eq(0, t.Items.Count, "no items");
                Eq(1, next.StashDeliveries.Count, "pending kept (not silently dropped)");
                Eq(2, next.StashDeliveries[0].PoolVersion, "pool version preserved");
                // 即使接入方声明支持 v2，正式 StageDrop 仍只匹配 v1 → 仍不会投递（需正式源码/迁移策略，见报告）。
                var (next2, r2) = Exec(next, 36, t, new FakePoolV2());
                True(!r2.Changed, "formal filter still blocks v2");
                Eq(1, next2.StashDeliveries.Count, "still pending");
                Eq(0, t.Items.Count, "still no items");
            });

            // ── 死亡终止 / 清查 / 隔离 ────────────────────────────────
            Run("D-127 death: pending cleared at accept, already-delivered stash items remain", () =>
            {
                // 已投递一批到储物格
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var (delivered, _) = Exec(With("L3", 29, 1, 5), 29, t);
                int kept = t.Items.Count;
                True(kept > 0, "delivered items exist");
                // 越级交付触发 D-127（Toxic）：Stage 清空待办、置 DeathPending
                delivered.Favor = 100;
                delivered.Line = LunLines.Grey;
                delivered.StashDeliveries.Add(new StashDelivery { Kind = "L3", DeliverDay = 36, PoolVersion = 1, Seed = 6 });
                delivered.OverreachOffered = true;
                delivered.Visit = new VisitSnapshot { Kind = "fri", Day = 33, RankAtArrival = 3, TierAtArrival = 3 };
                True(ServiceOrder.Stage(delivered, 33, 5, true, 100, 8, ServicePaymentEffect.Toxic), "toxic overreach accepted");
                True(delivered.DeathPending, "death pending flag");
                Eq(0, delivered.StashDeliveries.Count, "pending deliveries cleared");
                var (_, r) = Exec(delivered, 36, t);
                True(!r.Changed && r.Logs.Count == 0, "nothing delivered after death");
                Eq(kept, t.Items.Count, "already delivered items retained");
            });

            Run("internal audit / inspection state does not clear legitimate pending", () =>
            {
                var s = With("L5", 36, 1, 31);
                s.Inspection = new InspectionState { TriggeredDay = 30, PaperDay = 32, AuditorDay = 35, Status = "done", Result = "pretty", BountyPaid = false };
                s.FrozenUntilDay = 0;
                var t = new SimulatedStashTarget { CapacityUnits = 200 };
                var (next, r) = Exec(s, 36, t);
                True(r.Changed && r.Logs[0].Outcome == StashWriteOutcome.Ok, "delivered despite audit history");
                Eq(0, next.StashDeliveries.Count, "consumed normally");
            });

            Run("cross-slot / runId isolation: two worlds do not share pending or items", () =>
            {
                var tA = new SimulatedStashTarget { CapacityUnits = 200 };
                var tB = new SimulatedStashTarget { CapacityUnits = 200 };
                var a = With("L3", 36, 1, 101);
                var b = With("L5", 36, 1, 202);
                var (a2, ra) = Exec(a, 36, tA);
                var (b2, rb) = Exec(b, 36, tB);
                True(ra.Changed && rb.Changed, "both delivered independently");
                True(tA.Items.All(i => i.Identifier.StartsWith("fixture_l3_")), "A only L3");
                True(tB.Items.All(i => i.Identifier.StartsWith("fixture_l5_")), "B only L5");
                Eq(0, a2.StashDeliveries.Count, "A consumed");
                Eq(0, b2.StashDeliveries.Count, "B consumed");
                var (_, rAgain) = Exec(a2, 37, tA);
                True(!rAgain.Changed, "A stays done; B unrelated");
            });

            // ── 保存事务模拟：候选恢复方案对比（独立场景，不是已定机制） ──
            Run("scenario S1 crash before save: reload replays pending, delivered exactly once", () =>
            {
                var persisted = With("L3", 36, 1, 11);
                var runtime = new SimulatedStashTarget { CapacityUnits = 200 };
                var (memState, r1) = Exec(persisted, 36, runtime); // 内存投递成功但未保存
                True(r1.Changed && runtime.Items.Count > 0, "in-memory delivery happened");
                // 崩溃：内存丢失，磁盘仍是 persisted（pending + 空库存）
                var t2 = new SimulatedStashTarget { CapacityUnits = 200 };
                var (s2, r2) = Exec(Clone(persisted), 36, t2);
                True(r2.Changed, "replayed after reload");
                Eq(0, s2.StashDeliveries.Count, "pending consumed after replay");
                Eq(runtime.Items.Count, t2.Items.Count, "same batch exactly once");
                True(!Exec(s2, 36, t2).r.Changed, "no further duplicate");
            });

            Run("scenario S2 inventory persisted but state save failed (no guard): duplicate risks", () =>
            {
                // 真实风险模型：SaveGame 中 mod TrySave 失败，但原版库存随后仍编码进存档。
                var persistedState = With("L3", 36, 1, 11);
                var persistedItems = new List<StashDropItem>();
                var runtime = new SimulatedStashTarget { CapacityUnits = 400 };
                var (memState, _) = Exec(persistedState, 36, runtime);
                persistedItems.AddRange(runtime.Items); // 只有库存落盘
                // 重载：磁盘状态仍是 pending，磁盘库存已有物品
                var t2 = new SimulatedStashTarget { CapacityUnits = 400 };
                t2.Items.AddRange(persistedItems);
                var (_, r2) = Exec(Clone(persistedState), 36, t2);
                True(r2.Changed, "pending replayed on top of existing items");
                Eq(persistedItems.Count * 2, t2.Items.Count, "duplicate batch: demonstrates hazard");
            });

            Run("scenario S3 rollback on failed state save (recommended compensation): exactly once", () =>
            {
                var persistedState = With("L3", 36, 1, 11);
                var persistedItems = new List<StashDropItem> { new StashDropItem("unclaimed_old", 1, 9) };
                var runtime = new SimulatedStashTarget { CapacityUnits = 400 };
                runtime.Items.AddRange(persistedItems);
                IReadOnlyList<StashDropItem> applied = null;
                bool stateSaved = false;
                var runner = new StashDeliveryRunner();
                var r1 = runner.Run(persistedState, 36, runtime, new CandidatePoolV1(), _ => stateSaved = false, a => applied = a);
                True(r1.Changed && applied != null && applied.Count > 0, "delivery applied in memory");
                if (!stateSaved) runtime.RollbackLast(applied.Count); // 失败补偿：撤回本批实例
                // 重载：磁盘库存无新物资，状态仍 pending → 重试
                var t2 = new SimulatedStashTarget { CapacityUnits = 400 };
                t2.Items.AddRange(persistedItems);
                var (s2, r2) = Exec(Clone(persistedState), 36, t2);
                True(r2.Changed && r2.Logs[0].Outcome == StashWriteOutcome.Ok, "retry once");
                Eq(1, s2.StashDeliveries.Count == 0 ? 1 : 0, "pending consumed only after successful retry");
                int fresh = t2.Items.Count - persistedItems.Count;
                Eq(applied.Count, fresh, "exactly one batch in final inventory");
                True(t2.Items[0].Identifier == "unclaimed_old", "old item preserved");
            });

            Run("scenario S4 state persisted without inventory (must not happen): item loss", () =>
            {
                var persistedState = With("L5", 36, 1, 11);
                var runtime = new SimulatedStashTarget { CapacityUnits = 400 };
                var (memState, _) = Exec(persistedState, 36, runtime);
                var savedStateOnly = Clone(memState); // 只保存了状态，库存丢失
                var t2 = new SimulatedStashTarget { CapacityUnits = 400 };
                var (_, r2) = Exec(savedStateOnly, 36, t2);
                True(!r2.Changed, "no pending remains");
                Eq(0, t2.Items.Count, "items lost: demonstrates why inventory and state must share one save");
            });

            Run("scenario S5 delivered-marker candidate (needs new field): prevents duplicate", () =>
            {
                // 候选方案：新增“已投递指纹”字段后，库存已含该批指纹则跳过（演示需字段变更）。
                var persistedState = With("L3", 36, 1, 11);
                var runtime = new SimulatedStashTarget { CapacityUnits = 400 };
                var (memState, _) = Exec(persistedState, 36, runtime);
                var marker = "L3/36/1/11"; // 不是正式字段，仅演示
                var persistedItems = new List<StashDropItem>(runtime.Items);
                // 重载：pending 仍在但来看见库存中已有本次指纹 → skip
                bool skip = marker == "L3/36/1/11" && persistedItems.Count > 0;
                var t2 = new SimulatedStashTarget { CapacityUnits = 400 };
                t2.Items.AddRange(persistedItems);
                if (!skip)
                {
                    var (state2, _) = Exec(Clone(persistedState), 36, t2);
                    True(state2.StashDeliveries.Count == 0, "delivered");
                }
                Eq(runtime.Items.Count, t2.Items.Count, "no duplicate with marker");
                True(persistedState.StashDeliveries.Count == 1, "formal state unchanged (candidate only)");
            });

            Console.WriteLine();
            Console.WriteLine($"tests passed={passed} failed={failed} assertions={assertions}");
            Environment.Exit(failed == 0 ? 0 : 1);
        }

        private sealed class FakePoolV2 : IStashPoolSource
        {
            public int Version => 2;
            public bool Supports(int poolVersion) => poolVersion == 2;
            public StashPoolPlan Generate(StashDelivery delivery)
                => new StashPoolPlan
                {
                    Supported = true,
                    Items = new[] { new StashDropItem("fixture_v2_item", 1, 20) }
                };
        }

        private sealed class ThrowingTarget : IStashDeliveryTarget
        {
            public StashAvailability Probe() => StashAvailability.Available;
            public StashWriteResult TryAppend(IReadOnlyList<StashDropItem> items) => throw new InvalidOperationException("simulated IO failure");
        }
    }
}
