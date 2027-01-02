using System;
using System.Collections.Generic;
using System.Text;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 单次来访、单个面板的数据与会话状态机（无 Unity 依赖）。
    /// 只负责：按模式组合商品行、合计、门槛比较、确认/取消/隐藏的状态迁移与迟到回调隔离。
    /// 不复制正式规则数值：requiredValue 必须由调用方从正式规则取得（如 LunRules.GetOverreachContrabandValue）。
    /// 不做任何物品移除、存档写入或费用结算；真正提交由 IDonationCommitPort 承担。
    /// </summary>
    public sealed class DonationSheetSession
    {
        private readonly IDonationCommitPort port;
        private readonly IDonationRemarkSink remarks;
        private readonly HashSet<int> remarkedInstances = new HashSet<int>();
        private long epoch;
        private bool busy;
        private bool stale = true;

        public DonationSheetSession(DonationSheetMode mode, string visitorKey, long requiredValue,
            DonationSheetTexts texts, IDonationCommitPort port, IDonationRemarkSink remarks = null, string sessionId = null)
        {
            if (string.IsNullOrEmpty(visitorKey)) throw new ArgumentException("visitorKey required", nameof(visitorKey));
            if (port == null) throw new ArgumentNullException(nameof(port));
            if (requiredValue < 0) throw new ArgumentOutOfRangeException(nameof(requiredValue));
            if (mode == DonationSheetMode.OverpayDelivery && requiredValue <= 0)
                throw new ArgumentOutOfRangeException(nameof(requiredValue), "overpay delivery needs a positive threshold");
            if (mode == DonationSheetMode.Handoff && requiredValue != 0)
                throw new ArgumentOutOfRangeException(nameof(requiredValue), "handoff has no value threshold");
            Mode = mode;
            VisitorKey = visitorKey;
            RequiredValue = requiredValue;
            Texts = texts ?? DonationSheetTexts.DefaultFor(mode);
            this.port = port;
            this.remarks = remarks;
            SessionId = sessionId ?? Guid.NewGuid().ToString("N");
            State = DonationSheetState.Open;
            Current = DonationSnapshot.Empty(mode, requiredValue);
            epoch = 1;
        }

        public DonationSheetMode Mode { get; }
        public string VisitorKey { get; }
        public string SessionId { get; }
        public long RequiredValue { get; }
        public DonationSheetTexts Texts { get; }
        public DonationSheetState State { get; private set; }
        public DonationSnapshot Current { get; private set; }
        public long Epoch => epoch;
        public bool Busy => busy;
        public int RemarkCount { get; private set; }

        public bool IsOpen => State == DonationSheetState.Open;
        public bool CanConfirm => IsOpen && !busy && !stale && !Current.HasUnreadable && Current.HasAcceptableItems && Current.MeetsThreshold;

        // 仅用于展示：根据当前状态给出按钮/提示文本（不参与规则判定）。
        public string ConfirmButtonLabel => busy ? Texts.ConfirmBusyLabel : Texts.ConfirmLabel;

        public string SummaryLine()
        {
            var s = Current;
            var sb = new StringBuilder();
            if (Mode == DonationSheetMode.Handoff)
            {
                sb.Append(Texts.PublicTotalLabel).Append(' ').Append(s.PublicValue);
                if (Texts.ShowRetainedValue && s.RetainedCount > 0)
                    sb.Append(" | ").Append(Texts.RetainedLabel).Append(' ').Append(s.RetainedValue);
            }
            else
            {
                sb.Append(Texts.PublicTotalLabel).Append(' ').Append(s.PublicValue)
                  .Append(" / ").Append(Texts.RequiredLabel).Append(' ').Append(RequiredValue);
                if (s.Shortfall > 0) sb.Append(" | ").Append(Texts.ShortfallLabel).Append(' ').Append(s.Shortfall);
            }
            if (s.HasUnreadable) sb.Append(" | ").Append(Texts.UnreadableNote);
            else if (s.IsEmpty) sb.Append(" | ").Append(Texts.EmptyNote);
            else if (!CanConfirm && !busy) sb.Append(" | ").Append(Texts.InsufficientNote);
            return sb.ToString();
        }

        /// <summary>
        /// 用背柜台当前快照刷新面板。幂等、只读；返回内容是否变化（签名比较）。
        /// 仅 Open 状态接收刷新；Hidden 时保持旧快照，重新 Show 后应立刻再 Refresh。
        /// </summary>
        public bool Refresh(IReadOnlyList<DonationCounterItem> items)
        {
            if (State != DonationSheetState.Open) return false;
            stale = false;
            var rows = new List<DonationRow>();
            var seen = new HashSet<int>();
            long publicValue = 0, retainedValue = 0;
            int eligible = 0, retained = 0, ineligible = 0, unreadable = 0;
            var sb = new StringBuilder();
            sb.Append(Mode).Append('|').Append(RequiredValue).Append('|');
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item == null) continue;
                    DonationRowStatus status;
                    string note;
                    bool duplicate = !seen.Add(item.InstanceId);
                    if (duplicate || !item.ValueReadable || item.Value < 0)
                    {
                        status = DonationRowStatus.Unreadable;
                        note = duplicate ? "重复实例 " + Texts.UnreadableNote : Texts.UnreadableNote;
                    }
                    else if (item.Retained)
                    {
                        status = DonationRowStatus.Retained;
                        note = Texts.RetainedLabel;
                    }
                    else if (item.Qualifies)
                    {
                        status = DonationRowStatus.Eligible;
                        note = "";
                    }
                    else
                    {
                        status = DonationRowStatus.Ineligible;
                        note = Texts.NonQualifyingNote;
                    }
                    var row = new DonationRow(item, status, note);
                    rows.Add(row);
                    switch (status)
                    {
                        case DonationRowStatus.Eligible:
                            eligible++;
                            publicValue = checked(publicValue + item.Value);
                            break;
                        case DonationRowStatus.Retained:
                            retained++;
                            retainedValue = checked(retainedValue + item.Value);
                            break;
                        case DonationRowStatus.Ineligible:
                            ineligible++;
                            break;
                        default:
                            unreadable++;
                            break;
                    }
                    sb.Append(item.InstanceId).Append(':').Append(item.UnitCount).Append(':')
                      .Append(item.Value).Append(':').Append((int)status).Append(';');
                    if (remarks != null && status == DonationRowStatus.Eligible && remarkedInstances.Add(item.InstanceId))
                    {
                        RemarkCount++;
                        remarks.Remark(row);
                    }
                }
            }
            var signature = sb.ToString();
            bool changed = !string.Equals(signature, Current.Signature, StringComparison.Ordinal);
            Current = new DonationSnapshot(Mode, RequiredValue, rows, publicValue, retainedValue,
                eligible, retained, ineligible, unreadable, signature);
            return changed;
        }

        /// <summary>
        /// 由确认按钮回调触发。epoch 必须是按钮生成时的会话 epoch；陈旧/已关闭/隐藏后的回调一律拒绝，且不调用提交端口。
        /// 提交端口同步返回结果；端口内不得再次调用本会话。
        /// </summary>
        public DonationConfirmResult Confirm(string callbackSessionId,long callbackEpoch)
        {
            if (!string.Equals(callbackSessionId, SessionId, StringComparison.Ordinal))
                return Deny("foreign session callback");
            if (callbackEpoch != epoch)
                return Deny("stale callback");
            if (State != DonationSheetState.Open)
                return Deny("sheet not open");
            if (stale)
                return Deny("refresh required");
            if (busy)
                return Deny("confirm already in flight");
            if (Current.HasUnreadable)
                return Deny("unreadable item on counter");
            if (!Current.HasAcceptableItems)
                return Deny("no acceptable item");
            if (!Current.MeetsThreshold)
                return Deny("threshold not met");

            var snapshot = Current;
            var request = new DonationCommitRequest
            {
                VisitorKey = VisitorKey,
                SessionId = SessionId,
                Mode = Mode,
                RequiredValue = RequiredValue,
                PublicValue = snapshot.PublicValue,
                RetainedValue = snapshot.RetainedValue,
                Rows = snapshot.Rows
            };
            busy = true;
            DonationCommitOutcome outcome;
            try
            {
                outcome = port.Commit(request);
            }
            catch
            {
                outcome = DonationCommitOutcome.Failed;
            }
            finally
            {
                busy = false;
            }

            if (outcome == DonationCommitOutcome.Accepted)
            {
                State = DonationSheetState.Confirmed;
                epoch++;
            }
            else if (outcome == DonationCommitOutcome.Quarantined)
            {
                State = DonationSheetState.Quarantined;
                epoch++;
            }
            // Short / Invalid / Failed / Busy：面板保持打开、快照保留，等待下次刷新或重试；物品与状态由提交端口/现有 CounterPayment 恢复。
            return new DonationConfirmResult { Submitted = true, Outcome = outcome, Reason = outcome.ToString() };
        }

        /// <summary>仅隐藏面板（例如关闭按钮）。使旧按钮回调失效；不取消交易、不提交。</summary>
        public bool Hide()
        {
            if (State != DonationSheetState.Open) return false;
            State = DonationSheetState.Hidden;
            epoch++;
            return true;
        }

        /// <summary>重新显示被隐藏的面板；产生新 epoch，必须重新 Refresh 后再确认。</summary>
        public bool Show()
        {
            if (State != DonationSheetState.Hidden) return false;
            State = DonationSheetState.Open;
            stale = true;
            epoch++;
            return true;
        }

        /// <summary>真正的取消（对话中的"取消/算了"路径）。幂等；已确认/隔离/已失效后无效。</summary>
        public bool Cancel()
        {
            if (State != DonationSheetState.Open && State != DonationSheetState.Hidden) return false;
            State = DonationSheetState.Canceled;
            epoch++;
            return true;
        }

        /// <summary>访客离场或会话隔离时由适配层调用；终止任何后续回调。</summary>
        public void Invalidate()
        {
            if (State == DonationSheetState.Invalidated) return;
            State = DonationSheetState.Invalidated;
            epoch++;
        }

        /// <summary>仍可被面板接受、用于后续展示的行（按文案开关过滤）。</summary>
        public IEnumerable<DonationRow> VisibleRows()
        {
            foreach (var row in Current.Rows)
            {
                if (row.Status == DonationRowStatus.Retained && !Texts.ShowRetainedRows) continue;
                if (row.Status == DonationRowStatus.Ineligible && !Texts.ShowIneligibleRows) continue;
                yield return row;
            }
        }

        private static DonationConfirmResult Deny(string reason)
            => new DonationConfirmResult { Submitted = false, Outcome = DonationCommitOutcome.Rejected, Reason = reason };
    }
}
