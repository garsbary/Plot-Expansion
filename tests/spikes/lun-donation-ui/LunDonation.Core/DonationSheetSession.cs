using System;
using System.Collections.Generic;
using System.Text;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 单次来访、单个面板的数据与会话状态机（无 Unity 依赖）。
    /// 只负责：按模式组合商品行、公开/后台两套金额口径、门槛比较、点击确认与真实提交资格的分离、
    /// 反馈事件、以及确认/取消/隐藏/失效的状态迁移与迟到回调隔离。
    /// 不复制正式规则数值：requiredValue 必须由调用方从正式规则取得（如 LunRules.GetOverreachContrabandValue）。
    /// 不做任何物品移除、存档写入或费用结算；真正提交由 IDonationCommitPort 承担。
    /// </summary>
    public sealed class DonationSheetSession
    {
        private readonly IDonationCommitPort port;
        private readonly IDonationRemarkSink remarks;
        private readonly IDonationFeedbackSink feedbackSink;
        private readonly HashSet<int> remarkedInstances = new HashSet<int>();
        private long epoch;
        private bool busy;
        private bool stale = true;
        private bool deferHide;
        private bool deferCancel;

        public DonationSheetSession(DonationSheetMode mode, string visitorKey, long requiredValue,
            DonationSheetTexts texts, IDonationCommitPort port, IDonationRemarkSink remarks = null,
            IDonationFeedbackSink feedback = null, string sessionId = null)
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
            this.feedbackSink = feedback;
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
        public int FeedbackCount { get; private set; }

        public bool IsOpen => State == DonationSheetState.Open;

        /// <summary>
        /// 确认按钮是否可点击（仅控制交互入口）。金额不足仍可点击，点击后产生 LEN-OVER-SHORT 反馈而不提交；
        /// 空台、无合格商品、不可读、未刷新或处理中不可点击。
        /// </summary>
        public bool CanClickConfirm => IsOpen && !busy && !stale && !Current.HasUnreadable && Current.HasAcceptableItems;

        /// <summary>
        /// 是否允许执行真实支付/服务提交（正式交易条件）。Handoff 需有可收项；Overpay 还要求足额。
        /// 与 <see cref="CanClickConfirm"/> 分离：不得因为可点击就放行不足的事务。
        /// </summary>
        public bool CanSubmit => CanClickConfirm && Current.MeetsThreshold;

        // 仅用于展示：根据当前状态给出按钮文本（不参与规则判定）。
        public string ConfirmButtonLabel => busy ? Texts.ConfirmBusyLabel : Texts.ConfirmLabel;

        /// <summary>第一行：上缴总价值 / 当前交付价值。</summary>
        public string TotalLine()
            => Texts.TotalLabel + " " + Texts.FormatValue(Current.DisplayTotalValue);

        /// <summary>第二行（仅越级交付）：要求价值。</summary>
        public string RequiredLine()
            => Mode == DonationSheetMode.OverpayDelivery
                ? Texts.RequiredLabel + " " + Texts.FormatValue(RequiredValue)
                : "";

        /// <summary>不足提示（仅越级交付且不足时）。</summary>
        public string ShortfallLine()
            => Mode == DonationSheetMode.OverpayDelivery && Current.Shortfall > 0
                ? Texts.FormatShortfall(Current.Shortfall)
                : "";

        /// <summary>超额提示（仅越级交付且超额时）。</summary>
        public string OverageLine()
            => Mode == DonationSheetMode.OverpayDelivery && Current.Overage > 0 && Texts.ShowNoChangeNote
                ? Texts.OverpayNoChangeNote
                : "";

        /// <summary>汇总文本（展示用；不含任何私留标记/拆分/后台数值）。</summary>
        public string SummaryLine()
        {
            var s = Current;
            var sb = new StringBuilder();
            sb.Append(Texts.TotalLabel).Append(' ').Append(Texts.FormatValue(s.DisplayTotalValue));
            if (Mode == DonationSheetMode.OverpayDelivery)
            {
                sb.Append(" / ").Append(Texts.RequiredLabel).Append(' ').Append(Texts.FormatValue(RequiredValue));
                if (s.Shortfall > 0) sb.Append(" | ").Append(Texts.FormatShortfall(s.Shortfall));
                if (s.Overage > 0 && Texts.ShowNoChangeNote) sb.Append(" | ").Append(Texts.OverpayNoChangeNote);
            }
            if (s.HasUnreadable) sb.Append(" | ").Append(Texts.UnreadableNote);
            else if (s.IsEmpty) sb.Append(" | ").Append(Texts.EmptyNote);
            else if (!s.HasAcceptableItems) sb.Append(" | ").Append(Texts.NoQualifyingNote);
            return sb.ToString();
        }

        /// <summary>
        /// 用背柜台当前快照刷新面板。幂等、只读；返回内容是否变化（签名比较）。
        /// 仅 Open 状态接收刷新；Hidden 时保持旧快照，重新 Show 后必须再 Refresh 才能确认。
        /// 内容（实例/数量/价值/标识/行状态）变化时推进 epoch，使此前渲染的确认回调失效。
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
                    bool valid = item.ValueReadable && item.Value >= 0 && item.UnitCount > 0;
                    if (duplicate || !valid)
                    {
                        status = DonationRowStatus.Unreadable;
                        note = duplicate ? "重复实例：" + Texts.UnreadableNote : Texts.UnreadableNote;
                    }
                    else if (Mode == DonationSheetMode.Handoff && item.Retained)
                    {
                        // 灰线私留：会被收走、计入公开总价值，但绝不作为"不接受"或单独标记显示。
                        status = DonationRowStatus.Retained;
                        note = "";
                    }
                    else if (item.Qualifies && (Mode == DonationSheetMode.OverpayDelivery || !item.Retained))
                    {
                        status = DonationRowStatus.Eligible;
                        note = "";
                    }
                    else
                    {
                        status = DonationRowStatus.Ineligible;
                        note = Texts.RejectedRowNote;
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
                      .Append(item.Value).Append(':').Append((int)status).Append(':')
                      .Append(item.Identifier ?? "").Append(':').Append(item.DisplayName ?? "").Append(';');
                    if (remarks != null && Mode == DonationSheetMode.OverpayDelivery
                        && status == DonationRowStatus.Eligible && remarkedInstances.Add(item.InstanceId))
                    {
                        RemarkCount++;
                        remarks.Remark(VisitorKey, row);
                    }
                }
            }
            var signature = sb.ToString();
            bool changed = !string.Equals(signature, Current.Signature, StringComparison.Ordinal);
            Current = new DonationSnapshot(Mode, RequiredValue, rows, publicValue, retainedValue,
                eligible, retained, ineligible, unreadable, signature);
            if (changed) epoch++;
            return changed;
        }

        /// <summary>
        /// 由确认按钮回调触发。callbackSessionId/callbackEpoch 必须是按钮生成时的会话令牌；
        /// 陈旧、已隐藏、已取消、未刷新、重复点击一律拒绝且不调用提交端口。
        /// 金额不足（Overpay）：不提交、不扣费、不推进 epoch，返回 LEN-OVER-SHORT 反馈，物品保留可补交。
        /// 提交端口同步返回结果；端口内不得再次调用本会话的提交入口。
        /// </summary>
        public DonationConfirmResult Confirm(string callbackSessionId, long callbackEpoch)
        {
            if (!string.Equals(callbackSessionId, SessionId, StringComparison.Ordinal))
                return Deny("foreign session callback", DonationFeedbackKind.StaleCallback);
            if (callbackEpoch != epoch)
                return Deny("stale callback", DonationFeedbackKind.StaleCallback);
            if (State != DonationSheetState.Open)
                return Deny("sheet not open", DonationFeedbackKind.NotOpen);
            if (stale)
                return Deny("refresh required", DonationFeedbackKind.NotReady);
            if (busy)
                return Deny("confirm already in flight", DonationFeedbackKind.Busy);
            if (Current.HasUnreadable)
                return Deny("unreadable item on counter", DonationFeedbackKind.Unreadable, Texts.UnreadableNote);
            if (!Current.HasAcceptableItems)
            {
                if (Current.IsEmpty)
                    return Deny("empty counter", DonationFeedbackKind.EmptyCounter, Texts.EmptyNote);
                return Deny("no acceptable item", DonationFeedbackKind.NoQualifyingItem, Texts.NoQualifyingNote);
            }
            if (!Current.MeetsThreshold)
            {
                // 不足：允许点击，但绝不进入提交事务；不扣好感、不增越界、不记次数、不写待办。
                return Deny("threshold not met", DonationFeedbackKind.Short,
                    Texts.ShortDialogueText, Texts.ShortDialogueId);
            }

            var snapshot = Current;
            var request = new DonationCommitRequest
            {
                VisitorKey = VisitorKey,
                SessionId = SessionId,
                Mode = Mode,
                RequiredValue = RequiredValue,
                PublicValue = snapshot.PublicValue,
                RetainedValue = snapshot.RetainedValue,
                SnapshotSignature = snapshot.Signature,
                SnapshotEpoch = epoch,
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

            // 提交期间会话可能被强制失效（访客离场/强制关闭）：不得再进入成功态。
            if (State == DonationSheetState.Invalidated)
            {
                return Emit(new DonationConfirmResult
                {
                    Submitted = true, Outcome = outcome, Feedback = DonationFeedbackKind.StaleCallback,
                    FeedbackText = "", Reason = "session invalidated during commit"
                });
            }

            if (outcome == DonationCommitOutcome.Accepted)
            {
                State = DonationSheetState.Confirmed;
                epoch++;
                deferHide = deferCancel = false;
                return Emit(new DonationConfirmResult
                {
                    Submitted = true, Outcome = outcome, Feedback = DonationFeedbackKind.Succeeded,
                    FeedbackText = "", Reason = "accepted"
                });
            }
            if (outcome == DonationCommitOutcome.Quarantined)
            {
                State = DonationSheetState.Quarantined;
                epoch++;
                deferHide = deferCancel = false;
                return Emit(new DonationConfirmResult
                {
                    Submitted = true, Outcome = outcome, Feedback = DonationFeedbackKind.Quarantined,
                    FeedbackText = "", Reason = "quarantined"
                });
            }

            // Short / Invalid：柜台在提交时已变化（如实物被取走/数量变化）；要求重新刷新，旧快照作废。
            if (outcome == DonationCommitOutcome.Short || outcome == DonationCommitOutcome.Invalid)
            {
                stale = true;
                epoch++;
            }
            // Failed / Busy：保留行与快照，可重试。
            ApplyDeferredIntent();
            var kind = outcome == DonationCommitOutcome.Short ? DonationFeedbackKind.Short
                : outcome == DonationCommitOutcome.Invalid ? DonationFeedbackKind.Invalid
                : outcome == DonationCommitOutcome.Busy ? DonationFeedbackKind.Busy
                : DonationFeedbackKind.Failed;
            bool shortFb = outcome == DonationCommitOutcome.Short;
            return Emit(new DonationConfirmResult
            {
                Submitted = true,
                Outcome = outcome,
                Feedback = kind,
                DialogueId = shortFb ? Texts.ShortDialogueId : "",
                FeedbackText = shortFb ? Texts.ShortDialogueText : "",
                Reason = outcome.ToString()
            });
        }

        /// <summary>
        /// 仅隐藏面板（右上角 ×）。使旧按钮回调失效；不取消交易、不提交。
        /// 提交进行中拒绝隐藏（返回 false），意图记入延后处理：若提交未成功则在返回后隐藏。
        /// </summary>
        public bool Hide()
        {
            if (State != DonationSheetState.Open) return false;
            if (busy) { deferHide = true; return false; }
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

        /// <summary>
        /// 真正的取消（柜台旁独立人物对话选项）。幂等；已确认/隔离/已失效后无效。
        /// 提交进行中拒绝取消（返回 false），意图记入延后处理：仅当提交未成功时在返回后转为 Canceled。
        /// </summary>
        public bool Cancel()
        {
            if (State != DonationSheetState.Open && State != DonationSheetState.Hidden) return false;
            if (busy) { deferCancel = true; return false; }
            State = DonationSheetState.Canceled;
            epoch++;
            return true;
        }

        /// <summary>访客离场、强制关闭或会话隔离时由适配层调用；立即终止一切后续回调（提交中亦生效）。</summary>
        public void Invalidate()
        {
            if (State == DonationSheetState.Invalidated) return;
            State = DonationSheetState.Invalidated;
            deferHide = deferCancel = false;
            epoch++;
        }

        /// <summary>展示用行：保留全部柜台商品行（含不符合条件灰显行）；Retained 行对外与普通收取行无异。</summary>
        public IEnumerable<DonationRow> VisibleRows() => Current.Rows;

        private void ApplyDeferredIntent()
        {
            if (State != DonationSheetState.Open) { deferHide = deferCancel = false; return; }
            if (deferCancel) { deferCancel = deferHide = false; Cancel(); }
            else if (deferHide) { deferHide = false; Hide(); }
        }

        private DonationConfirmResult Deny(string reason, DonationFeedbackKind kind,
            string feedbackText = null, string dialogueId = null)
        {
            return Emit(new DonationConfirmResult
            {
                Submitted = false,
                Outcome = DonationCommitOutcome.Rejected,
                Feedback = kind,
                DialogueId = dialogueId ?? "",
                FeedbackText = feedbackText ?? "",
                Reason = reason
            });
        }

        private DonationConfirmResult Emit(DonationConfirmResult result)
        {
            FeedbackCount++;
            if (feedbackSink != null && result.Feedback != DonationFeedbackKind.None)
            {
                feedbackSink.OnFeedback(new DonationFeedback
                {
                    Kind = result.Feedback,
                    DialogueId = result.DialogueId ?? "",
                    Text = result.FeedbackText ?? "",
                    IsSuccess = result.Feedback == DonationFeedbackKind.Succeeded
                });
            }
            return result;
        }
    }
}
