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

        private static DonationSheetSession Handoff(IDonationCommitPort port, IDonationRemarkSink remark = null,
            IDonationFeedbackSink feedback = null, DonationSheetTexts texts = null)
            => new DonationSheetSession(DonationSheetMode.Handoff, "visit-A", 0, texts, port, remark, feedback, "sess-1");

        private static DonationSheetSession Overpay(long required, IDonationCommitPort port, IDonationRemarkSink remark = null,
            IDonationFeedbackSink feedback = null, DonationSheetTexts texts = null)
            => new DonationSheetSession(DonationSheetMode.OverpayDelivery, "visit-A", required, texts, port, remark, feedback, "sess-1");

        private static DonationConfirmResult Ok(DonationSheetSession s)
            => s.Confirm(s.SessionId, s.Epoch);

        private static void Main()
        {
            Console.WriteLine("Lun Donation UI spike tests (offline prototype, no Unity/Assembly-CSharp runtime)");

            // ── 主动上缴：展示总价值与后台口径分离 ─────────────────────
            Run("handoff: 400 public + 100 retained shows 500, backend keeps 400/100", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[]
                {
                    Item(1, 400, true, identifier: "dream_dust", name: "梦尘"),
                    Item(2, 100, true, retained: true, identifier: "fanta_pill", name: "芬太片")
                });
                var snap = s.Current;
                Eq(500L, snap.DisplayTotalValue, "display total = 400 + 100");
                Eq(400L, snap.PublicValue, "backend public/③ input unchanged (400)");
                Eq(100L, snap.RetainedValue, "backend retained input unchanged (100)");
                Eq("上缴总价值 500¢", s.TotalLine(), "single merged total line");
                True(!s.SummaryLine().Contains("私留"), "no private-keep wording in summary");
                True(!s.SummaryLine().Contains("100"), "no split of 400/100 in summary");
                True(s.CanClickConfirm && s.CanSubmit, "can confirm with 400 public");
                var r = Ok(s);
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "accepted");
                Eq(400L, port.Calls[0].PublicValue, "commit public value = 400");
                Eq(100L, port.Calls[0].RetainedValue, "commit retained value = 100");
            });

            Run("handoff: retained-only item shows its value and still submit", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 100, true, retained: true) });
                Eq(100L, s.Current.DisplayTotalValue, "retained-only display is 100, not 0");
                Eq(0L, s.Current.PublicValue, "backend public is 0");
                Eq("上缴总价值 100¢", s.TotalLine(), "line shows 100, not zero");
                True(s.CanClickConfirm, "clickable");
                True(s.CanSubmit, "submit allowed (existing eligibility still met)");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted");
                Eq(0L, port.Calls[0].PublicValue, "public stays 0");
                Eq(100L, port.Calls[0].RetainedValue, "retained 100 handed over");
            });

            Run("handoff: legal/non-qualifying rows kept, greyed, marked not accepted, excluded from total", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[]
                {
                    Item(1, 30, true, name: "赃物"),
                    Item(2, 100, false, identifier: "cat_bar", name: "猫粮"),
                    Item(3, 100, false, identifier: "stolen_watch", name: "合法表")
                });
                var rows = s.Current.Rows;
                Eq(3, rows.Count, "all counter rows kept");
                Eq(3, s.VisibleRows().Count(), "all rows visible");
                True(rows[0].Collected && !rows[0].Rejected && rows[0].Note == "", "qualifying row collected, plain");
                True(rows[1].Rejected && !rows[1].Collected && rows[1].Note == "不接受", "legal row greyed + 不接受");
                True(rows[2].Rejected && rows[2].Note == "不接受", "second ineligible greyed");
                Eq(30L, s.Current.DisplayTotalValue, "ineligible excluded from total");
                Eq(30L, s.Current.PublicValue, "public total only eligible");
                Eq(2, s.Current.IneligibleCount, "ineligible count");
            });

            Run("handoff: public text never leaks private-keep labels or split", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[]
                {
                    Item(1, 400, true),
                    Item(2, 100, true, retained: true),
                    Item(3, 50, false)
                });
                foreach (var row in s.VisibleRows())
                {
                    True(!row.Note.Contains("私留") && !row.Note.Contains("保留"), "row note never mentions private-keep");
                }
                var retainedRow = s.Current.Rows.First(r => r.InstanceId == 2);
                True(retainedRow.Collected && !retainedRow.Rejected, "retained row looks collected, not rejected");
                Eq("", retainedRow.Note, "retained row has no public note");
                var publicText = s.TotalLine() + " | " + s.SummaryLine() + " | " + s.RequiredLine() + " | " +
                                 s.ShortfallLine() + " | " + s.OverageLine();
                True(!publicText.Contains("私留") && !publicText.Contains("交公") && !publicText.Contains("贡献"),
                    "public text has no retained/public split wording");
                True(publicText.Contains("500"), "merged total 500 shown");
                True(!publicText.Contains("100"), "retained part 100 not exposed");
            });

            Run("handoff: unreadable item blocks click and submit with feedback", () =>
            {
                var port = new FakePort();
                var fb = new FakeFeedback();
                var s = Handoff(port, feedback: fb);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true, readable: false) });
                True(s.Current.HasUnreadable, "unreadable flag");
                True(!s.CanClickConfirm && !s.CanSubmit, "click and submit blocked");
                var r = Ok(s);
                True(!r.Submitted && r.Feedback == DonationFeedbackKind.Unreadable, "rejected with Unreadable feedback");
                Eq(0, port.Calls.Count, "port untouched");
                Eq(DonationFeedbackKind.Unreadable, fb.Items.Last().Kind, "feedback sink notified");
                True(!fb.Items.Last().IsSuccess, "not success");
            });

            Run("duplicate instance id marks unreadable and blocks confirm", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(7, 30, true), Item(7, 30, true) });
                Eq(1, s.Current.UnreadableCount, "duplicate flagged");
                True(!s.CanClickConfirm && !s.CanSubmit, "blocked");
            });

            Run("invalid stack (units<=0 / negative value) marks unreadable", () =>
            {
                var s1 = Overpay(50, new FakePort());
                s1.Refresh(new[] { Item(1, 50, true, units: 0) });
                Eq(1, s1.Current.UnreadableCount, "units 0 unreadable");
                True(!s1.CanSubmit, "blocked");
                var s2 = Overpay(50, new FakePort());
                s2.Refresh(new[] { Item(1, -5, true) });
                Eq(1, s2.Current.UnreadableCount, "negative value unreadable");
                True(!s2.CanSubmit, "blocked");
            });

            Run("stack math helper: exact totals only", () =>
            {
                True(DonationItemMath.TryStackTotal(30, 3, out var t) && t == 90, "30 x 3 = 90");
                True(!DonationItemMath.TryStackTotal(-1, 2, out _), "negative unit rejected");
                True(!DonationItemMath.TryStackTotal(10, 0, out _), "zero units rejected");
                True(!DonationItemMath.TryStackTotal(long.MaxValue, 2, out _), "overflow rejected");
            });

            // ── 越级交付：门槛、差额、可点击 vs 可提交 ─────────────────
            Run("overpay 49/50/51 lifecycle: short feedback then accept at 50; overage shows note", () =>
            {
                var port = new FakePort();
                var fb = new FakeFeedback();
                var s = Overpay(50, port, feedback: fb);
                s.Refresh(new[] { Item(1, 49, true) });
                Eq(49L, s.Current.PublicValue, "current 49");
                Eq(1L, s.Current.Shortfall, "shortfall 1");
                Eq("尚缺 1¢", s.ShortfallLine(), "shortfall line");
                True(s.CanClickConfirm, "short button still clickable");
                True(!s.CanSubmit, "short cannot submit");
                long epochBefore = s.Epoch;
                var shortR = Ok(s);
                True(!shortR.Submitted, "no submission when short");
                Eq(DonationCommitOutcome.Rejected, shortR.Outcome, "session rejected");
                Eq(DonationFeedbackKind.Short, shortR.Feedback, "Short feedback");
                Eq("LEN-OVER-SHORT", shortR.DialogueId, "dialogue id");
                Eq("……这些还不够。", shortR.FeedbackText, "existing short text");
                Eq(0, port.Calls.Count, "no commit: no fee/exposure/count/history/mandate");
                True(s.IsOpen && s.Current.Rows.Count == 1, "items kept, sheet open");
                Eq(epochBefore, s.Epoch, "short click does not invalidate button token");

                // 补交至 50
                s.Refresh(new[] { Item(1, 49, true), Item(2, 1, true) });
                Eq(50L, s.Current.PublicValue, "exactly 50");
                Eq(0L, s.Current.Shortfall, "no shortfall");
                True(s.CanSubmit, "submit allowed at 50");
                Eq("", s.OverageLine(), "no overage note at exact threshold");
                var ok = Ok(s);
                Eq(DonationCommitOutcome.Accepted, ok.Outcome, "accepted at 50");
                Eq(1, port.Calls.Count, "single commit");
                Eq(50L, port.Calls[0].PublicValue, "public 50");

                // 51：超额
                var port2 = new FakePort();
                var s2 = Overpay(50, port2);
                s2.Refresh(new[] { Item(1, 51, true) });
                Eq(1L, s2.Current.Overage, "overage 1");
                True(s2.OverageLine().Contains("超额不返还"), "overage note shown");
                True(s2.CanSubmit, "51 submits");
                Eq(DonationCommitOutcome.Accepted, Ok(s2).Outcome, "accepted at 51");
                Eq(51L, port2.Calls[0].PublicValue, "51 collected in full, no change returned");
            });

            Run("overpay 99/100/101: top-up collects all, no change, no subset", () =>
            {
                var port = new FakePort();
                var s = Overpay(100, port);
                s.Refresh(new[] { Item(1, 99, true) });
                Eq(1L, s.Current.Shortfall, "99 short by 1");
                True(!Ok(s).Submitted, "short click not submitted");
                Eq(0, port.Calls.Count, "no commit at 99");
                True(s.Refresh(new[] { Item(1, 99, true), Item(2, 2, true) }), "added item changes snapshot");
                Eq(101L, s.Current.PublicValue, "101");
                True(s.CanSubmit, "submit at 101");
                True(s.Current.Overage > 0 && s.OverageLine() == "超额不返还", "overage note");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted");
                Eq(1, port.Calls.Count, "single commit");
                Eq(101L, port.Calls[0].PublicValue, "all 101 collected, no change");
                Eq(2, port.Calls[0].Rows.Count, "request carries every row; no minimal subset selection");
            });

            Run("overpay: non-addictive mixed in stays on counter and is excluded", () =>
            {
                var port = new FakePort();
                var fb = new FakeFeedback();
                var s = Overpay(50, port, feedback: fb);
                s.Refresh(new[]
                {
                    Item(1, 30, true, name: "成瘾A"),
                    Item(2, 200, false, identifier: "coffee", name: "咖啡"),
                    Item(3, 25, true, name: "成瘾B")
                });
                Eq(55L, s.Current.PublicValue, "only real addictive counted");
                Eq(0L, s.Current.Shortfall, "reached threshold");
                var nonAddictive = s.Current.Rows.First(r => r.InstanceId == 2);
                True(nonAddictive.Rejected && nonAddictive.Note == "不接受", "non-addictive greyed + 不接受");
                True(!nonAddictive.Collected, "non-addictive not collected");
                True(s.CanSubmit, "can submit");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted");
                var req = port.Calls[0];
                Eq(55L, req.PublicValue, "requested public value excludes non-addictive");
                True(req.Rows.First(r => r.InstanceId == 2).Rejected, "port receives row status so it leaves the item on counter");
                True(req.Rows.First(r => r.InstanceId == 1).Collected && req.Rows.First(r => r.InstanceId == 3).Collected,
                    "only addictive rows collected");
            });

            Run("overpay: non-addictive only cannot click or submit and reports no qualifying item", () =>
            {
                var port = new FakePort();
                var fb = new FakeFeedback();
                var s = Overpay(50, port, feedback: fb);
                s.Refresh(new[] { Item(1, 500, false, identifier: "pure_white") });
                True(!s.CanClickConfirm && !s.CanSubmit, "disabled");
                var r = Ok(s);
                True(!r.Submitted, "not submitted");
                Eq(DonationFeedbackKind.NoQualifyingItem, r.Feedback, "no qualifying feedback");
                Eq("", r.DialogueId, "no fabricated dialogue id");
                Eq(0, port.Calls.Count, "port untouched");
                True(s.SummaryLine().Contains("没有"), "existing note shown");
            });

            Run("overpay: empty counter cannot click; real cancel still works", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new DonationCounterItem[0]);
                True(!s.CanClickConfirm && !s.CanSubmit, "empty disabled");
                var r = Ok(s);
                True(!r.Submitted && r.Feedback == DonationFeedbackKind.EmptyCounter, "empty feedback");
                Eq(0, port.Calls.Count, "port untouched");
                True(s.Cancel(), "real cancel from empty counter");
                Eq(DonationSheetState.Canceled, s.State, "canceled");
                Eq(DonationSheetState.Canceled, s.State, "still canceled");
            });

            Run("overpay: short click keeps items; later top-up submits once", () =>
            {
                var port = new FakePort();
                var s = Overpay(100, port);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true) });
                var r = Ok(s);
                Eq(DonationFeedbackKind.Short, r.Feedback, "short feedback");
                Eq(0, port.Calls.Count, "no commit");
                Eq(2, s.Current.Rows.Count, "rows kept after short");
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true), Item(3, 50, true) });
                Eq(100L, s.Current.PublicValue, "topped up to 100");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted after top-up");
                Eq(1, port.Calls.Count, "exactly one commit in this session");
                Eq(100L, port.Calls[0].PublicValue, "public 100");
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

            // ── 刷新、签名、epoch、评价去重 ────────────────────────────
            Run("refresh is idempotent: stable signature, no remark replay, no commit, no epoch change", () =>
            {
                var port = new FakePort();
                var sink = new FakeRemarkSink();
                var s = Overpay(100, port, sink);
                var items = new[] { Item(1, 30, true), Item(2, 70, false) };
                True(s.Refresh(items), "first refresh changes");
                long epoch = s.Epoch;
                True(!s.Refresh(items), "same snapshot -> unchanged");
                Eq(epoch, s.Epoch, "same snapshot keeps epoch");
                Eq(1, sink.Rows.Count, "remark once for placed qualifying item");
                True(sink.VisitorKeys.All(k => k == "visit-A"), "remark keyed by visitor");
                Eq(1, s.RemarkCount, "remark count");
                Eq(0, port.Calls.Count, "refresh never commits");
                True(s.State == DonationSheetState.Open, "still open");
            });

            Run("counter change invalidates previous confirm token (epoch bump)", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 40, true) });
                long oldEpoch = s.Epoch;
                s.Refresh(new[] { Item(1, 40, true), Item(2, 20, true) });
                True(s.Epoch > oldEpoch, "content change bumps epoch");
                var stale = s.Confirm(s.SessionId, oldEpoch);
                True(!stale.Submitted && stale.Reason == "stale callback", "old token rejected");
                Eq(0, port.Calls.Count, "no commit from stale token");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "fresh token accepted");
                Eq(60L, port.Calls[0].PublicValue, "committed fresh snapshot");
            });

            Run("unit/name/identifier change also bumps epoch", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 20, true, units: 1) });
                long e1 = s.Epoch;
                True(s.Refresh(new[] { Item(1, 60, true, units: 3) }), "units/value change detected");
                True(s.Epoch > e1, "epoch bumped for stack change");
                Eq(3, s.Current.Rows[0].UnitCount, "unit count visible");
                long e2 = s.Epoch;
                True(s.Refresh(new[] { Item(1, 60, true, units: 3, name: "改名") }), "display name change detected");
                True(s.Epoch > e2, "epoch bumped for name change");
                long e3 = s.Epoch;
                True(s.Refresh(new[] { Item(1, 60, true, units: 3, name: "改名", identifier: "other_id") }), "identifier change detected");
                True(s.Epoch > e3, "epoch bumped for identifier change");
            });

            Run("D-122 remark: not replayed on refresh/hide/show, replayed only for new placement id", () =>
            {
                var port = new FakePort();
                var sink = new FakeRemarkSink();
                var s = Overpay(100, port, sink);
                s.Refresh(new[] { Item(1, 60, true) });
                s.Refresh(new[] { Item(1, 60, true) });
                s.Hide();
                s.Show();
                s.Refresh(new[] { Item(1, 60, true) });
                Eq(1, sink.Rows.Count, "refresh/hide/show never re-evaluate");
                s.Refresh(new[] { Item(1, 60, true), Item(2, 10, false) });
                Eq(1, sink.Rows.Count, "ineligible row not evaluated");
                s.Refresh(new[] { Item(1, 60, true), Item(3, 20, true) });
                Eq(2, sink.Rows.Count, "new placement id evaluated once");
            });

            Run("handoff never triggers overpay remark sink", () =>
            {
                var sink = new FakeRemarkSink();
                var s = Handoff(new FakePort(), sink);
                s.Refresh(new[] { Item(1, 30, true), Item(2, 20, true) });
                Eq(0, sink.Rows.Count, "no remark in handoff mode");
                Eq(0, s.RemarkCount, "remark count zero");
            });

            Run("texts are injectable: title/category/footer/button without touching rules", () =>
            {
                var port = new FakePort();
                var texts = new DonationSheetTexts
                {
                    CharacterName = "N", Title = "T", CategoryLabel = "C", CategoryTags = new[] { "X", "Y" },
                    TotalLabel = "合计", RequiredLabel = "门槛", ShortfallFormat = "差 {0}",
                    ConfirmLabel = "就这些", ConfirmBusyLabel = "等等", CancelLabel = "回"
                };
                var s = Overpay(100, port, null, null, texts);
                s.Refresh(new[] { Item(1, 40, true) });
                Eq("T", s.Texts.Title, "title replaced");
                Eq(2, s.Texts.CategoryTags.Length, "category tags replaced");
                Eq("就这些", s.ConfirmButtonLabel, "button label replaced");
                True(s.SummaryLine().Contains("合计 40") && s.SummaryLine().Contains("门槛 100") && s.SummaryLine().Contains("差 60"),
                    "footer labels replaced");
                True(s.SummaryLine().Contains("尚缺") == false, "custom shortfall format applied");
                Eq(100L, s.RequiredValue, "threshold not derived from texts");
            });

            Run("default texts follow confirmed display scheme and cite LEN-OVER-SHORT", () =>
            {
                var h = DonationSheetTexts.DefaultFor(DonationSheetMode.Handoff);
                var o = DonationSheetTexts.DefaultFor(DonationSheetMode.OverpayDelivery);
                Eq("伦警官", h.CharacterName, "handoff character");
                Eq("上缴物品", h.Title, "handoff title");
                Eq("确认上缴", h.ConfirmLabel, "handoff confirm");
                Eq("取消上缴", h.CancelLabel, "handoff cancel option");
                True(h.CategoryTags.Contains("违禁品") && h.CategoryTags.Contains("赃物"), "handoff tags");
                Eq("上缴总价值", h.TotalLabel, "handoff total label");
                Eq("伦警官", o.CharacterName, "overpay character");
                Eq("交付物品", o.Title, "overpay title");
                Eq("确认交付", o.ConfirmLabel, "overpay confirm");
                Eq("取消交付", o.CancelLabel, "overpay cancel option");
                True(o.CategoryTags.SequenceEqual(new[] { "成瘾品" }), "overpay tags");
                Eq("当前交付价值", o.TotalLabel, "overpay current label");
                Eq("要求价值", o.RequiredLabel, "overpay required label");
                Eq("LEN-OVER-SHORT", o.ShortDialogueId, "short dialogue id");
                Eq("……这些还不够。", o.ShortDialogueText, "short dialogue text");
                Eq("超额不返还", o.OverpayNoChangeNote, "no-change note");
                True(!h.Title.Contains("候选") && !o.Title.Contains("候选"), "confirmed text no longer placeholder");
            });

            Run("overage note can be hidden by config without changing overage accounting", () =>
            {
                var texts = DonationSheetTexts.DefaultFor(DonationSheetMode.OverpayDelivery);
                texts.ShowNoChangeNote = false;
                var s = new DonationSheetSession(DonationSheetMode.OverpayDelivery, "v", 50, texts, new FakePort(), null, null, "s");
                s.Refresh(new[] { Item(1, 55, true) });
                Eq(5L, s.Current.Overage, "overage still computed");
                Eq("", s.OverageLine(), "note suppressed");
                Eq(55L, s.Current.PublicValue, "public value unchanged");
            });

            // ── 确认：单飞、失败保留、重试、隔离、并发意图 ────────────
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

            Run("rapid reentrant confirm from inside port is rejected as busy", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                port.OnCommit = req =>
                {
                    var nested = s.Confirm(s.SessionId, s.Epoch);
                    Eq(DonationCommitOutcome.Rejected, nested.Outcome, "nested rejected");
                    Eq("confirm already in flight", nested.Reason, "busy reason");
                    Eq(DonationFeedbackKind.Busy, nested.Feedback, "busy feedback");
                };
                var r = s.Confirm(s.SessionId, s.Epoch);
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "outer accepted");
                Eq(1, port.Calls.Count, "only outer reached port");
                True(!s.Busy, "busy cleared");
            });

            Run("failed commit keeps rows, epoch and open state; retry succeeds once", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Failed);
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                long ep = s.Epoch;
                var failed = Ok(s);
                Eq(DonationCommitOutcome.Failed, failed.Outcome, "reported failure");
                Eq(DonationFeedbackKind.Failed, failed.Feedback, "Failed feedback");
                True(failed.Submitted, "submitted flag true once port called");
                True(s.IsOpen && s.CanSubmit, "still open and retryable");
                Eq(1, s.Current.Rows.Count, "rows retained after failure");
                Eq(50L, s.Current.PublicValue, "totals retained after failure");
                Eq(ep, s.Epoch, "failure does not invalidate token");
                var retry = s.Confirm(s.SessionId, ep);
                Eq(DonationCommitOutcome.Accepted, retry.Outcome, "retry accepted");
                Eq(2, port.Calls.Count, "two attempts total");
                Eq(DonationSheetState.Confirmed, s.State, "confirmed after retry");
            });

            Run("port exception maps to Failed and keeps sheet open", () =>
            {
                var port = new FakePort { ThrowOnCommit = true };
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Failed, r.Outcome, "exception -> Failed");
                True(s.IsOpen && !s.Busy, "open, not busy");
                Eq(1, port.Calls.Count, "one attempt");
            });

            Run("port Busy keeps sheet retryable", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Busy);
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Busy, r.Outcome, "busy");
                Eq(DonationFeedbackKind.Busy, r.Feedback, "busy feedback");
                True(s.IsOpen && s.CanSubmit, "can retry");
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "retry accepted");
                Eq(2, port.Calls.Count, "two attempts");
            });

            Run("port Short (counter changed at commit) forces refresh and yields LEN-OVER-SHORT", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Short);
                var fb = new FakeFeedback();
                var s = Overpay(50, port, feedback: fb);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Short, r.Outcome, "short");
                Eq(DonationFeedbackKind.Short, r.Feedback, "Short feedback");
                Eq("LEN-OVER-SHORT", r.DialogueId, "short dialogue");
                True(s.IsOpen && !s.CanSubmit, "must refresh before retry");
                True(Ok(s).Reason == "refresh required", "stale snapshot rejected until refresh");
                s.Refresh(new[] { Item(1, 30, true) });
                True(s.CanClickConfirm && !s.CanSubmit, "still short at 30");
                Eq(DonationFeedbackKind.Short, Ok(s).Feedback, "short click again without port");
                Eq(1, port.Calls.Count, "port not called twice");
                s.Refresh(new[] { Item(1, 50, true) });
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "accepted after refresh");
                Eq(2, port.Calls.Count, "second port call only after refresh");
                True(fb.Items.Any(f => f.Kind == DonationFeedbackKind.Short && f.DialogueId == "LEN-OVER-SHORT"),
                    "feedback sink saw LEN-OVER-SHORT");
            });

            Run("port Invalid requires refresh; Failed does not", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Invalid);
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                var r = Ok(s);
                Eq(DonationCommitOutcome.Invalid, r.Outcome, "invalid");
                Eq(DonationFeedbackKind.Invalid, r.Feedback, "Invalid feedback");
                Eq("refresh required", Ok(s).Reason, "must refresh after Invalid");
                s.Refresh(new[] { Item(1, 50, true) });
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "retry accepted after refresh");
            });

            Run("quarantined result locks sheet and is not reported as success", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Quarantined);
                var fb = new FakeFeedback();
                var s = Handoff(port, feedback: fb);
                s.Refresh(new[] { Item(1, 30, true) });
                long before = s.Epoch;
                var r = Ok(s);
                Eq(DonationCommitOutcome.Quarantined, r.Outcome, "quarantined");
                Eq(DonationFeedbackKind.Quarantined, r.Feedback, "quarantine feedback");
                True(!fb.Items.Last().IsSuccess, "quarantine is not success");
                Eq(DonationSheetState.Quarantined, s.State, "state locked");
                True(s.Epoch > before, "epoch bumped");
                True(!s.CanClickConfirm && !s.CanSubmit, "cannot confirm");
                True(!s.Refresh(new[] { Item(1, 30, true) }), "refresh ignored after quarantine");
                True(!Ok(s).Submitted, "later confirm rejected");
                Eq(1, port.Calls.Count, "only one commit attempt");
                True(!s.Cancel() && !s.Hide() && !s.Show(), "no transitions after quarantine");
            });

            Run("cancel requested during commit: rejected while busy, deferred only if commit fails", () =>
            {
                var port1 = new FakePort();
                var s1 = Overpay(50, port1);
                s1.Refresh(new[] { Item(1, 50, true) });
                bool cancelResult = true;
                port1.OnCommit = req => { cancelResult = s1.Cancel(); };
                Eq(DonationCommitOutcome.Accepted, Ok(s1).Outcome, "accepted");
                True(!cancelResult, "cancel refused while busy");
                Eq(DonationSheetState.Confirmed, s1.State, "success wins over deferred cancel");
                Eq(1, port1.Calls.Count, "single commit");

                var port2 = new FakePort();
                port2.Queue.Enqueue(DonationCommitOutcome.Failed);
                var s2 = Overpay(50, port2);
                s2.Refresh(new[] { Item(1, 50, true) });
                port2.OnCommit = req => { cancelResult = s2.Cancel(); };
                var r2 = Ok(s2);
                True(!cancelResult, "cancel refused while busy (fail path)");
                Eq(DonationCommitOutcome.Failed, r2.Outcome, "failed");
                Eq(DonationSheetState.Canceled, s2.State, "deferred cancel applied after failure");
            });

            Run("hide requested during commit: rejected while busy, deferred only if commit fails", () =>
            {
                var port = new FakePort();
                port.Queue.Enqueue(DonationCommitOutcome.Failed);
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                bool hideResult = true;
                port.OnCommit = req => { hideResult = s.Hide(); };
                Eq(DonationCommitOutcome.Failed, Ok(s).Outcome, "failed");
                True(!hideResult, "hide refused while busy");
                Eq(DonationSheetState.Hidden, s.State, "deferred hide applied after failure");
                True(!s.CanClickConfirm, "hidden cannot confirm");
            });

            Run("invalidate during commit (forced leave) never yields Confirmed", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                port.OnCommit = req => s.Invalidate();
                var r = Ok(s);
                True(r.Submitted, "port was reached");
                Eq(DonationCommitOutcome.Accepted, r.Outcome, "port reported accepted");
                Eq(DonationFeedbackKind.StaleCallback, r.Feedback, "not surfaced as success");
                Eq(DonationSheetState.Invalidated, s.State, "session stays invalidated");
                True(!s.Cancel() && !s.Hide() && !s.Show() && !s.Refresh(new[] { Item(1, 50, true) }), "all transitions blocked");
            });

            // ── 隐藏 / 取消 / 失效 / 隔离 ──────────────────────────────
            Run("hide invalidates old callbacks; show requires fresh refresh and new token", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                long oldEpoch = s.Epoch;
                True(s.Hide(), "hide succeeds");
                Eq(DonationSheetState.Hidden, s.State, "hidden (not canceled)");
                True(s.Epoch > oldEpoch, "epoch advances on hide");
                var stale = s.Confirm(s.SessionId, oldEpoch);
                True(!stale.Submitted && stale.Reason == "stale callback", "old epoch callback rejected");
                var hiddenConfirm = Ok(s);
                True(!hiddenConfirm.Submitted && hiddenConfirm.Feedback == DonationFeedbackKind.NotOpen, "confirm while hidden rejected");
                Eq(0, port.Calls.Count, "no commit from hidden panel");
                True(!s.Refresh(new[] { Item(1, 50, true) }), "refresh ignored while hidden");
                True(s.Show(), "show succeeds");
                long shownEpoch = s.Epoch;
                True(shownEpoch > oldEpoch, "show advances epoch again");
                True(!s.Confirm(s.SessionId, oldEpoch).Submitted, "pre-hide epoch still rejected");
                True(!s.CanClickConfirm && !s.CanSubmit, "must refresh after show before confirm");
                s.Refresh(new[] { Item(1, 80, true) });
                True(s.CanSubmit, "ready after fresh refresh");
                Eq(80L, s.Current.PublicValue, "re-read newly placed item value, not stale 50");
                Eq(DonationCommitOutcome.Accepted, s.Confirm(s.SessionId, s.Epoch).Outcome, "new token accepted");
                Eq(1, port.Calls.Count, "single commit");
                Eq(80L, port.Calls[0].PublicValue, "commit uses refreshed snapshot");
            });

            Run("hide does not cancel; cancel works while hidden and is idempotent", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                True(s.Hide(), "hide");
                True(s.State == DonationSheetState.Hidden, "hidden, not canceled");
                True(s.Cancel(), "cancel from hidden");
                True(!s.Cancel(), "second cancel no-op");
                Eq(DonationSheetState.Canceled, s.State, "canceled");
                True(!s.Hide() && !s.Show() && !s.Refresh(new[] { Item(1, 30, true) }), "no transitions after cancel");
                True(!Ok(s).Submitted, "no commit after cancel");
                Eq(0, port.Calls.Count, "port untouched");
            });

            Run("cancel after confirmed is ignored", () =>
            {
                var s = Handoff(new FakePort());
                s.Refresh(new[] { Item(1, 30, true) });
                Eq(DonationCommitOutcome.Accepted, Ok(s).Outcome, "confirmed");
                True(!s.Cancel() && !s.Hide() && !s.Show(), "terminal");
                Eq(DonationSheetState.Confirmed, s.State, "stays confirmed");
            });

            Run("invalidate blocks refresh/confirm/cancel/hide/show and is idempotent", () =>
            {
                var port = new FakePort();
                var s = Handoff(port);
                s.Refresh(new[] { Item(1, 30, true) });
                long ep = s.Epoch;
                s.Invalidate();
                s.Invalidate();
                Eq(DonationSheetState.Invalidated, s.State, "invalidated");
                True(!Ok(s).Submitted, "confirm blocked");
                True(!s.Cancel() && !s.Hide() && !s.Show() && !s.Refresh(new[] { Item(1, 30, true) }), "all transitions blocked");
                Eq(0, port.Calls.Count, "port untouched");
            });

            // ── 访客/会话隔离 ─────────────────────────────────────────
            Run("cross-visitor and cross-session callbacks rejected even with same epoch", () =>
            {
                var portA = new FakePort();
                var portB = new FakePort();
                var a = Handoff(portA);
                var b = new DonationSheetSession(DonationSheetMode.Handoff, "visit-B", 0, null, portB, null, null, "sess-2");
                a.Refresh(new[] { Item(1, 30, true) });
                b.Refresh(new[] { Item(1, 30, true) });
                Eq(a.Epoch, b.Epoch, "fresh sessions share epoch number");
                var fromA = b.Confirm(a.SessionId, a.Epoch);
                True(!fromA.Submitted && fromA.Reason == "foreign session callback", "foreign session rejected");
                Eq(DonationFeedbackKind.StaleCallback, fromA.Feedback, "stale feedback kind");
                Eq(0, portB.Calls.Count, "B untouched");
                var fromB = a.Confirm(b.SessionId, b.Epoch);
                True(!fromB.Submitted && fromB.Reason == "foreign session callback", "reverse rejected");
                Eq(0, portA.Calls.Count, "A untouched");
                Eq(DonationCommitOutcome.Accepted, Ok(a).Outcome, "own callback works");
                Eq(1, portA.Calls.Count, "own port got it");
                Eq(0, portB.Calls.Count, "B still untouched");
            });

            Run("same visitor re-entering gets new session; old session invalidated and stale callback rejected", () =>
            {
                var port1 = new FakePort();
                var oldSession = new DonationSheetSession(DonationSheetMode.Handoff, "visit-A", 0, null, port1, null, null, "sess-old");
                oldSession.Refresh(new[] { Item(1, 30, true) });
                long oldEpoch = oldSession.Epoch;
                oldSession.Invalidate();

                var port2 = new FakePort();
                var newSession = new DonationSheetSession(DonationSheetMode.Handoff, "visit-A", 0, null, port2, null, null, "sess-new");
                newSession.Refresh(new[] { Item(2, 50, true) });
                var replay = newSession.Confirm("sess-old", oldEpoch);
                True(!replay.Submitted && replay.Reason == "foreign session callback", "old session callback cannot hit new session");
                Eq(0, port2.Calls.Count, "new port untouched by old callback");
                var own = Ok(newSession);
                Eq(DonationCommitOutcome.Accepted, own.Outcome, "new session works");
                Eq(50L, port2.Calls[0].PublicValue, "new session commits own snapshot");
                Eq(1, port2.Calls.Count, "single commit");
                Eq(0, port1.Calls.Count, "old port never called");
                True(!Ok(oldSession).Submitted, "old session stays invalidated");
            });

            Run("two visitors keep independent rows, totals and state", () =>
            {
                var pa = new FakePort();
                var pb = new FakePort();
                var a = Overpay(50, pa);
                var b = new DonationSheetSession(DonationSheetMode.OverpayDelivery, "visit-B", 100, null, pb, null, null, "sess-2");
                a.Refresh(new[] { Item(1, 50, true) });
                b.Refresh(new[] { Item(9, 60, true) });
                Eq(50L, a.Current.PublicValue, "A total");
                Eq(60L, b.Current.PublicValue, "B total");
                True(a.CanSubmit && !b.CanSubmit, "A full, B short");
                Eq(DonationCommitOutcome.Accepted, Ok(a).Outcome, "A accepted");
                True(b.IsOpen && !b.CanSubmit, "B unaffected by A commit");
                Eq(1, pa.Calls.Count, "A port once");
                Eq(0, pb.Calls.Count, "B port zero");
                True(!b.Current.Rows.Any(r => r.InstanceId == 1), "B rows not polluted");
            });

            Run("commit request carries visitor, session, mode, snapshot signature and epoch", () =>
            {
                var port = new FakePort();
                var s = Overpay(50, port);
                s.Refresh(new[] { Item(1, 50, true) });
                long epoch = s.Epoch;
                string sig = s.Current.Signature;
                Ok(s);
                Eq("visit-A", port.Calls[0].VisitorKey, "visitor key");
                Eq("sess-1", port.Calls[0].SessionId, "session id");
                Eq(DonationSheetMode.OverpayDelivery, port.Calls[0].Mode, "mode");
                Eq(sig, port.Calls[0].SnapshotSignature, "snapshot signature carried for formal re-verification");
                Eq(epoch, port.Calls[0].SnapshotEpoch, "snapshot epoch carried");
            });

            Run("feedback sink receives each click result exactly once and only success flagged", () =>
            {
                var fb = new FakeFeedback();
                var s = Overpay(50, new FakePort(), feedback: fb);
                s.Refresh(new[] { Item(1, 30, true) });
                Ok(s);
                Eq(1, fb.Items.Count, "short click emits one feedback");
                Eq(DonationFeedbackKind.Short, fb.Items[0].Kind, "short kind");
                Eq("LEN-OVER-SHORT", fb.Items[0].DialogueId, "dialogue id");
                True(!fb.Items[0].IsSuccess, "not success");
                s.Refresh(new[] { Item(1, 50, true) });
                Ok(s);
                Eq(2, fb.Items.Count, "second feedback emitted");
                Eq(DonationFeedbackKind.Succeeded, fb.Items[1].Kind, "success kind");
                True(fb.Items[1].IsSuccess, "success flagged");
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
            public readonly List<string> VisitorKeys = new List<string>();
            public void Remark(string visitorKey, DonationRow row)
            {
                VisitorKeys.Add(visitorKey);
                Rows.Add(row);
            }
        }

        private sealed class FakeFeedback : IDonationFeedbackSink
        {
            public readonly List<DonationFeedback> Items = new List<DonationFeedback>();
            public void OnFeedback(DonationFeedback feedback) => Items.Add(feedback);
        }
    }
}
