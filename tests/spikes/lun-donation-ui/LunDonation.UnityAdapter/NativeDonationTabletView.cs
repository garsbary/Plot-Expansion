using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 由接入方实现：按正式规则（编码 A 的 CounterPayment/分类器/估值）把背柜台 GameItem 映射为面板输入。
    /// 原型不复制正式估值/分类/扣除规则；这里只负责 UI 数据形状。
    /// 约定：DonationCounterItem.Value 是该堆叠的最终总价值（与正式 CounterPayment 一致：真实单价 × 实际 unitCount；
    /// 不可读/异常时置 ValueReadable=false，由会话灰显并禁止确认）。
    /// </summary>
    public interface INativeDonationItemMapper
    {
        IReadOnlyList<DonationCounterItem> Map(IReadOnlyList<GameItem> backCounterItems);
    }

    /// <summary>
    /// 方案 B 的 Unity 侧薄适配原型（仅编译校验，未实机运行）：
    /// - 复用原版 NegotiationTablet prefab（顶层 NegotiationTabletFrame）与 TabletUI 公共构件；
    /// - 独立窗口 id，不触碰 NegociationUIManager 的私有状态与正式访客 StoreClient；
    /// - 数据来自背柜台实时快照 + DonationSheetSession（纯 C# 会话状态机）；
    /// - 确认回调只调用 DonationSheetSession.Confirm，再由注入的 IDonationCommitPort 接入现有 CounterPayment。
    /// 显式不做的原版行为：SellMultiple、PlayerStore.SellItem、XmasHelper.TakeDonation/OnSantaDonationsFinished、
    /// TryReinspectBeforeSale、bribeDonation 特征。它们都会带来付款/售出袋/特征暴露/礼物声望等副作用。
    /// 作者裁决要点（2027-01-03）：右上角 × 只隐藏；真正取消在柜台旁独立人物对话选项；
    /// 不足可点击但只播 LEN-OVER-SHORT 不提交；隔离不得表现为成功。
    /// </summary>
    public sealed class NativeDonationTabletView
    {
        private const float RefreshInterval = 0.2f;

        private readonly DonationSheetSession session;
        private readonly INativeDonationItemMapper mapper;
        private readonly string windowId;

        private CustomUIWindow window;
        private NegotiationTabletFrame frame;
        private TabletButton confirmButton;
        private float refreshTimer;
        private long renderedEpoch = -1;
        private bool rendered;
        private bool pendingDispose;

        public NativeDonationTabletView(DonationSheetSession session, INativeDonationItemMapper mapper, string windowId = "plotlun_donation_tablet")
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            if (string.IsNullOrEmpty(windowId)) throw new ArgumentException(nameof(windowId));
            this.windowId = windowId;
        }

        /// <summary>提交返回 Accepted 且会话进入 Confirmed 时回调，接入方用于播放既有成功反馈/推进对话。</summary>
        public Action<DonationConfirmResult> Settled;
        /// <summary>提交返回 Quarantined 时回调：隔离不是成功，接入方走既有隔离分支，不得播成功反馈。</summary>
        public Action<DonationConfirmResult> Quarantined;
        /// <summary>每次点击确认的结果（含不足 LEN-OVER-SHORT、空台、不可读、失败、忙碌、陈旧令牌）。</summary>
        public Action<DonationConfirmResult> Feedback;

        public bool IsVisible => window != null && window.IsVisible;
        public DonationSheetSession Session => session;
        public bool CanShowAfterHide => session.State == DonationSheetState.Hidden;

        /// <summary>创建面板（从原版 NegotiationTablet prefab 克隆独立窗口）并开始首次渲染。</summary>
        public bool Open()
        {
            if (!session.IsOpen) return false;
            var customUIManager = CustomUIManager.Instance;
            var negotiation = NegociationUIManager.Instance;
            if (customUIManager == null || negotiation == null) return false;
            var template = negotiation.tabletPrefab;
            if (template == null)
            {
                Debug.LogWarning("[PlotExpansion][DonationUI] native negotiation tablet prefab is not assigned");
                return false;
            }
            // 与 NegociationUIManager.CreateWindow 相同的调用方式，但使用独立窗口 id，避免覆盖原版窗口。
            window = customUIManager.CreateWindow(windowId, null, "paper", template).SetDraggable(true).GetWindow();
            if (window == null || window.root == null) return false;
            window.root.name = "PlotLunDonationTablet";
            frame = window.root.GetComponent<NegotiationTabletFrame>();
            if (frame == null)
            {
                Debug.LogWarning("[PlotExpansion][DonationUI] tablet prefab has no NegotiationTabletFrame");
                DisposeNow();
                return false;
            }
            frame.closeButton.onClick.AddListener(OnCloseClicked);
            if (frame.resizeButton != null) frame.resizeButton.gameObject.SetActive(false);
            if (frame.bargainButton != null) frame.bargainButton.gameObject.SetActive(false);
            if (frame.confirmRoot != null) frame.confirmRoot.SetActive(false);
            frame.infoHost.gameObject.SetActive(true);
            renderedEpoch = -1;
            rendered = false;
            RefreshNow(true);
            window.Show();
            return true;
        }

        /// <summary>
        /// 重新显示被隐藏的面板（例如玩家在柜台新增商品后由接入方调用）。
        /// Show 后会话要求先重新读取快照；此处立即刷新，旧按钮回调已因隐藏/显示推进 epoch 而失效。
        /// </summary>
        public bool Show()
        {
            if (!session.Show()) return false;
            if (window == null || frame == null) return false;
            rendered = false;
            RefreshNow(true);
            window.Show();
            return true;
        }

        /// <summary>适配层 Update 调用：按 0.2s 节拍检查背柜台快照并刷新（不写状态、不提交）。</summary>
        public void Tick(float deltaTime)
        {
            if (frame == null || window == null || !window.IsVisible) return;
            if (!session.IsOpen) return;
            refreshTimer += deltaTime;
            if (refreshTimer < RefreshInterval) return;
            refreshTimer = 0f;
            RefreshNow(false);
        }

        private void RefreshNow(bool force)
        {
            if (frame == null || !session.IsOpen) return;
            var entry = EmporiumEntry.Instance;
            var items = entry == null ? null : mapper.Map(entry.backInvinvElement.childItems);
            bool changed = session.Refresh(items);
            bool epochChanged = renderedEpoch != session.Epoch;
            if (force || changed || !rendered || epochChanged)
            {
                Render();
                return;
            }
            SyncConfirmButton();
        }

        private void Render()
        {
            if (frame == null) return;
            var texts = session.Texts;
            var snapshot = session.Current;
            renderedEpoch = session.Epoch;
            rendered = true;

            // 标题与类别标签（不修改 LocHelper 表，不影响其他客户）。
            frame.sectionHeader.text = texts.Title;
            TabletUI.ClearChildren(frame.infoHost);
            float infoHeight = 0f;
            if (texts.CategoryTags != null && texts.CategoryTags.Length > 0 && !string.IsNullOrEmpty(texts.CategoryLabel))
            {
                var tags = new List<TabletUI.TagSpec>(texts.CategoryTags.Length);
                foreach (var tag in texts.CategoryTags)
                {
                    if (string.IsNullOrEmpty(tag)) continue;
                    tags.Add(new TabletUI.TagSpec(tag, TabletStyle.TAG_INTEREST_BG, TabletStyle.TAG_INTEREST_TEXT));
                }
                if (tags.Count > 0) infoHeight = TabletUI.InfoRow(frame, frame.infoHost, 0f, texts.CategoryLabel, tags);
            }

            // 清单区：保留全部柜台商品行；不符合条件/不可读灰显为 refused 并显示"不接受"提示，
            // 被收取的行（含灰线私留，对外与普通收取行一致，不出现任何私留标记）为普通样式。
            TabletUI.ClearChildren(frame.content);
            bool any = false;
            foreach (var row in session.VisibleRows())
            {
                any = true;
                string name = row.DisplayName + (row.UnitCount > 1 ? " ×" + row.UnitCount : "");
                string right = TabletUI.Credits(row.Value);
                bool refused = row.Rejected;
                string note = row.Note;
                TabletUI.ListRow(frame, frame.content, name, right, refused,
                    note.Length > 0 ? (Func<string>)(() => note) : null, null);
            }
            if (!any) TabletUI.TextRow(frame, frame.content, texts.EmptyNote, 18f, TabletStyle.INK);

            // 页脚：只显示裁决确认的公开口径；Handoff 仅一行"上缴总价值"（交公 + 灰线私留合并显示，不拆分）。
            TabletUI.ClearChildren(frame.footer);
            float y = 0f;
            TabletUI.FooterLine(frame, frame.footer, y, texts.TotalLabel, TabletUI.Credits(snapshot.DisplayTotalValue));
            y += 35f;
            if (session.Mode == DonationSheetMode.OverpayDelivery)
            {
                TabletUI.FooterLine(frame, frame.footer, y, texts.RequiredLabel, TabletUI.Credits(session.RequiredValue));
                y += 35f;
                if (snapshot.Shortfall > 0)
                {
                    TabletUI.FooterLine(frame, frame.footer, y, texts.FormatShortfall(snapshot.Shortfall), "", TabletStyle.RED);
                    y += 35f;
                }
                else if (snapshot.Overage > 0 && texts.ShowNoChangeNote)
                {
                    TabletUI.FooterLine(frame, frame.footer, y, texts.OverpayNoChangeNote, "", TabletStyle.RED);
                    y += 35f;
                }
            }

            // 确认按钮：捕获本次渲染的 epoch；隐藏/重开/柜台内容变化后旧按钮闭包会被会话拒绝。
            TabletUI.ClearChildren(frame.buttonHost);
            long epoch = session.Epoch;
            confirmButton = TabletUI.BigButton(frame, frame.buttonHost, 153f, 0f,
                session.ConfirmButtonLabel, () => OnConfirmClicked(epoch));
            if (confirmButton.button != null) TabletUI.NoKeyboardFocus(confirmButton.button);
            SyncConfirmButton();

            TabletUI.LayoutSection(frame, infoHeight, true, 432f);
        }

        private void SyncConfirmButton()
        {
            if (confirmButton == null) return;
            confirmButton.SetLabel(session.ConfirmButtonLabel);
            // 可点击性（CanClickConfirm）与真实提交资格（CanSubmit）分离：不足仍可点击以产生 LEN-OVER-SHORT。
            confirmButton.SetInteractable(session.CanClickConfirm);
        }

        private void OnConfirmClicked(long epoch)
        {
            if (frame == null || !session.IsOpen) return;
            var result = session.Confirm(session.SessionId, epoch);
            Feedback?.Invoke(result);

            if (result.Submitted && result.Outcome == DonationCommitOutcome.Accepted
                && session.State == DonationSheetState.Confirmed)
            {
                // 仅确认成功：隐藏面板；不在此处做任何原版交易后处理，由接入方沿既有成功流程推进。
                if (window != null) window.Hide();
                if (pendingDispose) DisposeNow();
                Settled?.Invoke(result);
                return;
            }
            if (result.Submitted && result.Outcome == DonationCommitOutcome.Quarantined
                && session.State == DonationSheetState.Quarantined)
            {
                // 隔离不是成功：不解锁重试、不播成功反馈；窗口保留显示终态由接入方按既有隔离流程处理。
                SyncConfirmButton();
                Quarantined?.Invoke(result);
                return;
            }

            // 提交期间被延后处理的隐藏/取消，以及强制失效：按会话最终状态收尾。
            if (session.State == DonationSheetState.Hidden)
            {
                if (window != null) window.Hide();
                if (pendingDispose) DisposeNow();
                return;
            }
            if (session.State == DonationSheetState.Canceled || session.State == DonationSheetState.Invalidated)
            {
                DisposeNow();
                return;
            }

            // 未提交（不足/空台/不可读/陈旧令牌/忙碌）或提交未成功（Failed/Short/Invalid/Busy）：保留面板并重绘。
            if (result.Feedback == DonationFeedbackKind.Short)
                Debug.Log("[PlotExpansion][DonationUI] feedback " + result.DialogueId + ": " + result.FeedbackText);
            RefreshNow(false);
        }

        private void OnCloseClicked()
        {
            // 只隐藏：隐藏会使旧按钮回调失效；不等于取消、不提交、不盘查、不退出人物对话。
            // 会话拒绝隐藏（如提交进行中）时，视图不得单方面隐藏。
            if (session.Hide() && window != null) window.Hide();
        }

        /// <summary>
        /// 真正取消（由柜台旁独立人物对话选项调用）。会话拒绝取消（例如提交进行中或已终态）时不销毁窗口。
        /// 返回是否已完成取消收尾。
        /// </summary>
        public bool CancelAndClose()
        {
            if (!session.Cancel()) return false;
            DisposeNow();
            return true;
        }

        /// <summary>访客离场、强制关闭或切换访客时调用：立即终止会话并销毁窗口（提交中亦生效）。</summary>
        public void ForceClose()
        {
            session.Invalidate();
            DisposeNow();
        }

        public void Dispose()
        {
            // 提交进行中只记录意图，待会话返回后由 OnConfirmClicked 收尾，避免界面提前销毁而交易仍在执行。
            if (session.Busy)
            {
                pendingDispose = true;
                return;
            }
            DisposeNow();
        }

        private void DisposeNow()
        {
            pendingDispose = false;
            if (frame != null && frame.closeButton != null) frame.closeButton.onClick.RemoveListener(OnCloseClicked);
            confirmButton = null;
            frame = null;
            if (window != null)
            {
                var w = window;
                window = null;
                w.Close();
            }
        }
    }
}
