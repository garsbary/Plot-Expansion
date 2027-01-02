using System;
using System.Collections.Generic;
using System.Linq;

namespace PlotExpansion.Spike.DonationUi.Tests
{
    internal static class Program
    {
        private static int assertions;
        private static int failedTests;
        private static int passedTests;

        private static void True(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new Exception("assert failed: " + message);
        }

        private static void Eq<T>(T expected, T actual, string message)
        {
            assertions++;
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"assert failed: {message} (expected={expected}, actual={actual})");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passedTests++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                failedTests++;
                Console.WriteLine("[FAIL] " + name + " :: " + ex.Message);
            }
        }

        private static DonationCounterItem Item(int id, long value, bool qualifies, bool retained = false,
            bool readable = true, string identifier = "item", string name = "Item", int units = 1)
            => new DonationCounterItem
            {
                InstanceId = id, Identifier = identifier, DisplayName = name, UnitCount = units,
                Value = value, Qualifies = qualifies, Retained = retained, ValueReadable = readable
            };

        private static DonationSheetSession Handoff(IDonationCommitPort port, IDonationRemarkSink remark = null, DonationSheetTexts texts = null)
            => new DonationSheetSession(DonationSheetMode.Handoff, "visit-A", 0, texts, port, remark, "sess-1");

        private static DonationSheetSession Overpay(long required, IDonationCommitPort port, IDonationRemarkSink remark = null, DonationSheetTexts texts = null)
            => new DonationSheetSession(DonationSheetMode.OverpayDelivery, "visit-A", required, texts, port, remark, "sess-1");

        private static DonationConfirmResult Ok(DonationSheetSession s)
            => s.Confirm(s.SessionId, s.Epoch);

        private static void Main()
        {
            Console.WriteLine("Lun Donation UI spike tests (offline prototype, no Unity/Assembly-CSharp runtime)");

            // ── 两种模式的数据模型与合计 ─────────────────────────────
            Run("handoff builds rows, public/retained totals and confirm state", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[]
                {
                    Item(1, 30, true, identifier: "dream_dust", name: "梦尘"),
                    Item(2, 20, true, identifier: "stolen_watch", name: "赃物"),
                    Item(3, 100, false, identifier: "cat_bar", name: "猫粮"),
                    Item(4, 80, true, retained: true, identifier: "fanta_pill", name: "芬太片")
                });
                var snap = s.Current;
                Eq(50L, snap.PublicValue, "public total only counts eligible non-retained");
                Eq(80L, snap.RetainedValue, "retained total tracked separately");
                Eq(2, snap.EligibleCount, "eligible rows");
                Eq(1, snap.RetainedCount, "retained rows");
                Eq(1, snap.IneligibleCount, "ineligible rows");
                True(snap.Rows.First(r => r.InstanceId == 1).Status == DonationRowStatus.Eligible, "row 1 eligible");
                True(snap.Rows.First(r => r.InstanceId == 4).Status == DonationRowStatus.Retained, "row 4 retained");
                True(snap.Rows.First(r => r.InstanceId == 3).Status == DonationRowStatus.Ineligible, "row 3 ineligible");
                True(s.CanConfirm, "handoff with public eligible items can confirm");
                Eq(0L, snap.Shortfall, "handoff has no shortfall");
                True(!s.SummaryLine().Contains("80"), "default handoff summary hides private-keep value");
            });

            Run("handoff legal-only counter disables confirm and does not submit", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 100, false, identifier: "cat_bar") });
                True(!s.CanConfirm, "no eligible/retained row -> cannot confirm");
                var r = Ok(s);
                True(!r.Submitted && r.Outcome == DonationCommitOutcome.Rejected, "rejected by session");
                Eq(0, port.Calls.Count, "port not called");
                True(s.SummaryLine().Contains("没有"), "summary shows empty/insufficient note");
            });

            Run("handoff empty counter disables confirm", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new DonationCounterItem[0]);
                True(!s.CanConfirm, "empty cannot confirm");
                True(s.SummaryLine().Contains("没有"), "empty note present");
            });

            Run("handoff retained-only counter still acceptable but public value zero", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 80, true, retained: true) });
                True(s.CanConfirm, "retained item still accepted/removed");
                Eq(0L, s.Current.PublicValue, "retained not counted as public/③");
                Eq(80L, s.Current.RetainedValue, "retained value tracked");
                var r = Ok(s);
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "accepted");
                Eq(1, port.Calls.Count, "one commit");
                Eq(0L, port.Calls[0].PublicValue, "request public value");
                Eq(80L, port.Calls[0].RetainedValue, "request retained value");
            });

            Run("handoff readable=false blocks confirm (protect item)", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true, readable: false) });
                True(s.Current.HasUnreadable, "unreadable flag");
                True(!s.CanConfirm, "cannot confirm with unreadable item");
                True(!Ok(s).Submitted, "rejected");
                Eq(0, port.Calls.Count, "port untouched");
            });

            Run("handoff duplicate instance id marks unreadable and blocks confirm", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(7, 30, true), Item(7, 30, true) });
                Eq(1, s.Current.UnreadableCount, "duplicate flagged");
                True(!s.CanConfirm, "blocked");
            });

            Run("overpay short threshold: totals, shortfall, disabled confirm", () =>
            {
                var port = new FakePort();
                var s = Overpay(100, port);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 40, true), Item(3, 90, false, identifier: "coffee") });
                Eq(70L, s.Current.PublicValue, "only real addictive qualifies");
                Eq(30L, s.Current.Shortfall, "shortfall = required - public");
                True(!s.CanConfirm, "short -> disabled");
                True(s.SummaryLine().Contains("70") && s.SummaryLine().Contains("100") && s.SummaryLine().Contains("30"), "summary shows current/required/shortfall");
                True(!Ok(s).Submitted, "rejected without submit");
                Eq(0, port.Calls.Count, "port not called");
            });

            Run("overpay exact 50 threshold enables confirm and consumes once", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true), Item(3, 70, false) });
                Eq(50L, s.Current.PublicValue, "public total");
                Eq(0L, s.Current.Shortfall, "no shortfall");
                True(s.CanConfirm, "enabled at exact threshold");
                var r = Ok(s);
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "accepted");
                Eq(1, port.Calls.Count, "counted once");
                Eq(3, port.Calls[0].Rows.Count, "request carries all rows (adapter decides what to remove)");
                Eq(50L, port.Calls[0].RequiredValue, "required passed to port");
                s.Refresh(new[] { Item(1, 30, true) });
                True(s.State == DonationSheetState.Confirmed, "confirmed terminal");
                True(!s.CanConfirm, "cannot confirm again");
            });

            Run("overpay 99 then top-up 2 => 101 full collection, no change", () =>
            {
                var port = new FakePort();
                var s = Overpay(100, port);
                s.Refresh(new[] { Item(1, 99, true) });
                True(!s.CanConfirm, "99 short");
                Eq(1L, s.Current.Shortfall, "shortfall 1");
                bool changed = s.Refresh(new[] { Item(1, 99, true), Item(2, 2, true) });
                True(changed, "signature changed when item added");
                Eq(101L, s.Current.PublicValue, "101 collected");
                True(s.CanConfirm, "full");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted");
                Eq(101L, port.Calls[0].PublicValue, "overpay full value recorded, no change returned by model");
            });

            Run("overpay non-addictive only disables confirm", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 500, false, identifier: "pure_white") });
                True(!s.CanConfirm, "no qualifying row");
                Eq(0, s.Current.EligibleCount, "eligible 0");
                Eq(1, s.Current.IneligibleCount, "ineligible 1");
            });

            Run("overpay requires positive threshold; handoff must be zero", () =>
            {
                bool threw = false;
                try { Overpay(0, new FakePort()); } catch (ArgumentOutOfRangeException) { threw = true; }
                True(threw, "overpay 0 rejected");
                threw = false;
                try { new DonationSheetSession(DonationSheetMode.Handoff, "v", 50, null, new FakePort()); }
                catch (ArgumentOutOfRangeException) { threw = true; }
                True(threw, "handoff nonzero rejected");
            });

            // ── 刷新、签名、评价去重 ────────────────────────────────
            Run("refresh is idempotent: stable signature, no remark replay, no commit", () =>
            {
                var port = new FakePort();
                var sink = new FakeRemarkSink();
                var s = Overpay(100, port, sink);
                var items = new[] { Item(1, 30, true), Item(2, 70, false) };
                True(s.Refresh(items), "first refresh changes");
                True(!s.Refresh(items), "same snapshot -> unchanged");
                Eq(1, sink.Rows.Count, "remark once for placed qualifying item");
                Eq(1, s.RemarkCount, "remark count");
                Eq(0, port.Calls.Count, "refresh never commits");
                True(s.State == DonationSheetState.Open, "still open");
            });

            Run("remark not replayed for same instance, replayed for fresh placement id", () =>
            {
                var port = new FakePort();
                var sink = new FakeRemarkSink();
                var s = Overpay(100, port, sink);
                s.Refresh(new[] { Item(1, 60, true) });
                s.Refresh(new[] { Item(1, 60, true) });
                s.Refresh(new[] { Item(1, 60, true), Item(2, 10, false) });
                Eq(1, sink.Rows.Count, "still one remark for instance 1");
                s.Refresh(new[] { Item(1, 60, true), Item(3, 20, true) });
                Eq(2, sink.Rows.Count, "new placement id 3 gets evaluated once");
                True(sink.Rows.All(r => r.InstanceId != 4), "no phantom rows");
            });

            Run("stack count change updates signature and totals", () =>
            {
                var port = new FakePort();
                var s = Overpay(100, port);
                s.Refresh(new[] { Item(1, 20, true, units: 1) });
                Eq(20L, s.Current.PublicValue, "single unit value");
                True(s.Refresh(new[] { Item(1, 60, true, units: 3) }), "count/value change changes signature");
                Eq(60L, s.Current.PublicValue, "stack value per adapter pricing");
                Eq(3, s.Current.Rows[0].UnitCount, "unit count visible in row");
            });

            // ── 确认：单飞、失败保留、重试、隔离 ──────────────────────
            Run("double click after accepted is rejected; port called once", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                long ep = s.Epoch;
                var first = s.Confirm(s.SessionId, ep);
                var second = s.Confirm(s.SessionId, ep);
                Eq(DonationCommitOutcome.Accepted, first.Outcome, "first accepted");
                True(!second.Submitted && second.Outcome == DonationCommitOutcome.Rejected, "second stale rejected");
                Eq(1, port.Calls.Count, "single commit");
            });

            Run("reentrant confirm from inside port is rejected as busy", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                port.OnCommit = req => { var nested = s.Confirm(s.SessionId, s.Epoch); Eq(DonationCommitOutcome.Rejected, nested.Outcome, "nested rejected"); Eq("confirm already in flight", nested.Reason, "busy reason"); };
                var r = s.Confirm(s.SessionId, s.Epoch);
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "outer accepted");
                Eq(1, port.Calls.Count, "only outer reached port");
                True(!s.Busy, "busy cleared");
            });

            Run("failed commit keeps rows and open state; retry succeeds once", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Failed);
                var s = Overpay(50, port);
                var items = new[] { Item(1, 50, true) };
                s.Refresh(items);
                long ep = s.Epoch;
                var failed = s.Confirm(s.SessionId, ep);
                Eq(DonationCommitOutcome.Failed, failed.Outcome, "reported failure");
                True(s.IsOpen && s.CanConfirm, "still open and retryable");
                Eq(1, s.Current.Rows.Count, "rows retained after failure");
                Eq(50L, s.Current.PublicValue, "totals retained after failure");
                Eq(ep, s.Epoch, "failure does not invalidate epoch");
                var retry = s.Confirm(s.SessionId, ep);
                Eq(DonationCommitOutcome.Accepted, retry.Outcome, "retry accepted");
                Eq(2, port.Calls.Count, "two attempts total");
                Eq(DonationSheetState.Confirmed, s.State, "confirmed after retry");
            });

            Run("short result keeps sheet open and retryable", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Short);
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Short, r.Outcome, "short");
                True(s.IsOpen && s.CanConfirm, "open for another attempt");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "second succeeds");
            });

            Run("quarantined result locks sheet permanently", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Quarantined);
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                long before = s.Epoch;
                var r = Ok(s);
                Eq(DonationCommitOutcome.Quarantined, r.Outcome, "quarantined");
                Eq(DonationSheetState.Quarantined, s.State, "state locked");
                True(s.Epoch > before, "epoch bumped");
                True(!s.CanConfirm, "cannot confirm");
                True(!s.Refresh(new[] { Item(1, 30, true) }), "refresh ignored after quarantine");
                True(!Ok(s).Submitted, "later confirm rejected");
                Eq(1, port.Calls.Count, "only one commit attempt");
            });

            Run("port exception maps to Failed and keeps sheet open", () =>
            {
                var port = new FakePort();
                port.ThrowOnCommit = true;
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Failed, r.Outcome, "exception -> Failed");
                True(s.IsOpen && !s.Busy, "open, not busy");
                Eq(1, port.Calls.Count, "one attempt");
            });

            Run("busy returned by port leaves sheet open and retryable", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Busy);
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                Eq(DonationCommitOutcome.Busy, Ok(s).Outcome, "busy");
                True(s.IsOpen && s.CanConfirm, "can retry");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "retry accepted");
                Eq(2, port.Calls.Count, "two attempts");
            });

            // ── 关闭、取消、隐藏与迟到回调 ───────────────────────────
            Run("hide invalidates old callbacks; show requires refresh and new epoch", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                long oldEpoch = s.Epoch;
                True(s.Hide(), "hide succeeds");
                Eq(DonationSheetState.Hidden, s.State, "hidden state");
                True(s.Epoch > oldEpoch, "epoch advances on hide");
                var stale = s.Confirm(s.SessionId, oldEpoch);
                True(!stale.Submitted && stale.Reason == "stale callback", "old epoch callback rejected");
                var hiddenConfirm = Ok(s);
                True(!hiddenConfirm.Submitted && hiddenConfirm.Reason == "sheet not open", "confirm while hidden rejected");
                Eq(0, port.Calls.Count, "no commit from hidden panel");
                True(!s.Refresh(new[] { Item(1, 50, true) }), "refresh ignored while hidden");
                True(s.Show(), "show succeeds");
                long shownEpoch = s.Epoch;
                True(shownEpoch > oldEpoch, "show advances epoch again");
                True(!s.Confirm(s.SessionId, oldEpoch).Submitted, "pre-hide epoch still rejected");
                True(!s.CanConfirm, "must refresh after show before confirm");
                s.Refresh(new[] { Item(1, 50, true) });
                True(s.CanConfirm, "ready after refresh");
                var accepted = s.Confirm(s.SessionId, shownEpoch);
                Eq(DonationCommitOutcome.Accepted, accepted.Outcome, "new epoch accepted");
                Eq(1, port.Calls.Count, "single commit");
            });

            Run("cancel is idempotent and blocks commit", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                long ep = s.Epoch;
                True(s.Cancel(), "first cancel");
                True(!s.Cancel(), "second cancel is no-op");
                Eq(DonationSheetState.Canceled, s.State, "canceled");
                var r = s.Confirm(s.SessionId, ep);
                True(!r.Submitted, "no commit after cancel");
                Eq(0, port.Calls.Count, "port untouched");
                True(!s.Hide() && !s.Show() && !s.Refresh(new[] { Item(1, 30, true) }), "no transitions after cancel");
            });

            Run("cancel while hidden works; cancel after confirmed ignored", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                True(s.Hide(), "hide");
                True(s.Cancel(), "cancel from hidden");
                Eq(DonationSheetState.Canceled, s.State, "canceled");

                var s2 = Handoff(new FakePort());
                s2.Refresh(new[] { Item(1, 30, true) });
                Eq(DonationCommitOutcome.Accepted, Ok(s2).Outcome, "confirmed");
                True(!s2.Cancel(), "cannot cancel confirmed");
                Eq(DonationSheetState.Confirmed, s2.State, "stays confirmed");
            });

            Run("invalidate blocks refresh/confirm/cancel/hide/show", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                long ep = s.Epoch;
                s.Invalidate();
                s.Invalidate();
                Eq(DonationSheetState.Invalidated, s.State, "invalidated");
                True(!s.Confirm(s.SessionId, ep).Submitted, "confirm blocked");
                True(!s.Cancel() && !s.Hide() && !s.Show() && !s.Refresh(new[] { Item(1, 30, true) }), "all transitions blocked");
                Eq(0, port.Calls.Count, "port untouched");
            });

            Run("cross-visitor and cross-session callbacks rejected even with same epoch number", () =>
            {
                var portA = new FakePort();
                var portB = new FakePort();
                var a = Handoff(portA);
                var b = new DonationSheetSession(DonationSheetMode.Handoff, "visit-B", 0, null, portB, null, "sess-2");
                a.Refresh(new[] { Item(1, 30, true) });
                b.Refresh(new[] { Item(1, 30, true) });
                Eq(a.Epoch, b.Epoch, "fresh sessions share epoch number");
                var fromA = b.Confirm(a.SessionId, a.Epoch);
                True(!fromA.Submitted && fromA.Reason == "foreign session callback", "foreign session rejected");
                Eq(0, portB.Calls.Count, "B untouched");
                var fromB = a.Confirm(b.SessionId, b.Epoch);
                True(!fromB.Submitted && fromB.Reason == "foreign session callback", "reverse rejected");
                Eq(0, portA.Calls.Count, "A untouched");
                Eq(DonationCommitOutcome.Accepted, Ok(a).Outcome, "own callback works");
                Eq(1, portA.Calls.Count, "own port got it");
                Eq(0, portB.Calls.Count, "B still untouched");
            });

            Run("two visitors keep independent rows/totals/state", () =>
            {
                var pa = new FakePort();
                var pb = new FakePort();
                var a = Overpay(50, pa, null, null);
                var b = new DonationSheetSession(DonationSheetMode.OverpayDelivery, "visit-B", 100, null, pb, null, "sess-2");
                a.Refresh(new[] { Item(1, 50, true) });
                b.Refresh(new[] { Item(9, 60, true) });
                Eq(50L, a.Current.PublicValue, "A total");
                Eq(60L, b.Current.PublicValue, "B total");
                True(a.CanConfirm && !b.CanConfirm, "A full, B short");
                Eq(DonationCommitOutcome.Accepted, Ok(a).Outcome, "A accepted");
                True(b.IsOpen && !b.CanConfirm, "B unaffected by A commit");
                Eq(1, pa.Calls.Count, "A port once");
                Eq(0, pb.Calls.Count, "B port zero");
                True(!b.Current.Rows.Any(r => r.InstanceId == 1), "B rows not polluted");
            });

            Run("visitor key and session id are carried into commit request", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                Ok(s);
                Eq("visit-A", port.Calls[0].VisitorKey, "visitor key");
                Eq("sess-1", port.Calls[0].SessionId, "session id");
                Eq(DonationSheetMode.OverpayDelivery, port.Calls[0].Mode, "mode");
            });

            // ── 展示辅助：可替换文案与行过滤 ─────────────────────────
            Run("texts are injectable: title/category/footer/button without touching rules", () =>
            {
                var port = new FakePort();
                var texts = new DonationSheetTexts
                {
                    Title = "T", CategoryLabel = "C", CategoryTags = new[] { "X", "Y" },
                    PublicTotalLabel = "合计", RequiredLabel = "门槛", ShortfallLabel = "差",
                    ConfirmLabel = "就这些", ConfirmBusyLabel = "等等", CancelLabel = "回"
                };
                var s = Overpay(100, port, null, texts);
                s.Refresh(new[] { Item(1, 40, true) });
                Eq("T", s.Texts.Title, "title replaced");
                Eq(2, s.Texts.CategoryTags.Length, "category tags replaced");
                Eq("就这些", s.ConfirmButtonLabel, "button label replaced");
                True(s.SummaryLine().Contains("合计 40") && s.SummaryLine().Contains("门槛 100") && s.SummaryLine().Contains("差 60"), "footer labels replaced");
                Eq(DonationSheetMode.OverpayDelivery, s.Mode, "mode unchanged");
                Eq(100L, s.RequiredValue, "threshold not derived from texts");
            });

            Run("default candidate texts are marked as candidates and not story lines", () =>
            {
                var h = DonationSheetTexts.DefaultFor(DonationSheetMode.Handoff);
                var o = DonationSheetTexts.DefaultFor(DonationSheetMode.OverpayDelivery);
                True(h.Title.StartsWith("[候选]") && o.Title.StartsWith("[候选]"), "texts flagged as candidate");
                True(h.ConfirmLabel.Length > 0 && o.ConfirmLabel.Length > 0, "labels present");
            });

            Run("visible rows can hide ineligible or retained rows by configuration", () =>
            {
                var texts = DonationSheetTexts.DefaultFor(DonationSheetMode.Handoff);
                texts.ShowIneligibleRows = false;
                texts.ShowRetainedRows = false;
                var s = new DonationSheetSession(DonationSheetMode.Handoff, "v", 0, texts, new FakePort(), null, "s");
                s.Refresh(new[] { Item(1, 30, true), Item(2, 10, false), Item(3, 50, true, retained: true) });
                var visible = s.VisibleRows().ToList();
                Eq(1, visible.Count, "only eligible row visible");
                Eq(1, visible[0].InstanceId, "eligible row is instance 1");
                Eq(3, s.Current.Rows.Count, "underlying model still keeps all rows");
            });

            Run("showRetainedValue only toggles display, never public total", () =>
            {
                var texts = DonationSheetTexts.DefaultFor(DonationSheetMode.Handoff);
                texts.ShowRetainedValue = true;
                var s = new DonationSheetSession(DonationSheetMode.Handoff, "v", 0, texts, new FakePort(), null, "s");
                s.Refresh(new[] { Item(1, 30, true), Item(2, 70, true, retained: true) });
                Eq(30L, s.Current.PublicValue, "public total unchanged");
                True(s.SummaryLine().Contains("70") && !s.SummaryLine().Contains("30 | 私留 100"), "retained displayed separately only when configured");
            });

            Console.WriteLine();
            Console.WriteLine($"tests passed={passedTests} failed={failedTests} assertions={assertions}");
            Environment.Exit(failedTests == 0 ? 0 : 1);
        }

        private sealed class FakePort : IDonationCommitPort
        {
            public readonly Queue<DonationCommitOutcome> Queue = new Queue<DonationCommitOutcome>();
            public readonly List<DonationCommitRequest> Calls = new List<DonationCommitRequest>();
            public bool ThrowOnCommit;
            public Action<DonationCommitRequest> OnCommit;

            public DonationCommitOutcome Commit(DonationCommitRequest request)
            {
                Calls.Add(request);
                OnCommit?.Invoke(request);
                if (ThrowOnCommit) throw new InvalidOperationException("simulated commit failure");
                return Queue.Count > 0 ? Queue.Dequeue() : DonationCommitOutcome.Accepted;
            }
        }

        private sealed class FakeRemarkSink : IDonationRemarkSink
        {
            public readonly List<DonationRow> Rows = new List<DonationRow>();
            public void Remark(DonationRow row) => Rows.Add(row);
        }
    }
}
