using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 由接入方实现：按正式规则（编码 A 的 CounterPayment/分类器/估值）把背柜台 GameItem 映射为面板输入。
    /// 原型不复制正式估值/分类/扣除规则；这里只负责 UI 数据形状。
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

        public NativeDonationTabletView(DonationSheetSession session, INativeDonationItemMapper mapper, string windowId = "plotlun_donation_tablet")
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            if (string.IsNullOrEmpty(windowId)) throw new ArgumentException(nameof(windowId));
            this.windowId = windowId;
        }

        /// <summary>提交返回 Accepted 或 Quarantined 时回调，接入方用于推进对话/返回菜单。失败与不足不回调。</summary>
        public Action<DonationConfirmResult> Settled;

        public bool IsVisible => window != null && window.IsVisible;
        public DonationSheetSession Session => session;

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
                Dispose();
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

            // 清单区：每次签名变化重建（原型从简；数据量大时可参考原版 cachedRows 复用行）。
            TabletUI.ClearChildren(frame.content);
            bool any = false;
            foreach (var row in session.VisibleRows())
            {
                any = true;
                string name = row.DisplayName + (row.UnitCount > 1 ? " ×" + row.UnitCount : "");
                string right = TabletUI.Credits(row.Value);
                bool refused = row.Status == DonationRowStatus.Ineligible || row.Status == DonationRowStatus.Unreadable;
                string note = row.Note;
                TabletUI.ListRow(frame, frame.content, name, right, refused,
                    note.Length > 0 ? (Func<string>)(() => note) : null, null);
            }
            if (!any) TabletUI.TextRow(frame, frame.content, texts.EmptyNote, 18f, TabletStyle.INK);

            // 页脚：当前模式自己的口径；不显示后台隐藏数值（由 DonationSheetTexts 开关决定）。
            TabletUI.ClearChildren(frame.footer);
            float y = 0f;
            if (session.Mode == DonationSheetMode.Handoff)
            {
                TabletUI.FooterLine(frame, frame.footer, y, texts.PublicTotalLabel, TabletUI.Credits(snapshot.PublicValue));
                y += 35f;
                if (texts.ShowRetainedValue && snapshot.RetainedCount > 0)
                {
                    TabletUI.FooterLine(frame, frame.footer, y, texts.RetainedLabel, TabletUI.Credits(snapshot.RetainedValue));
                    y += 35f;
                }
            }
            else
            {
                TabletUI.FooterLine(frame, frame.footer, y, texts.PublicTotalLabel, TabletUI.Credits(snapshot.PublicValue));
                y += 35f;
                TabletUI.FooterLine(frame, frame.footer, y, texts.RequiredLabel, TabletUI.Credits(session.RequiredValue));
                y += 35f;
                if (snapshot.Shortfall > 0)
                    TabletUI.FooterLine(frame, frame.footer, y, texts.ShortfallLabel, TabletUI.Credits(snapshot.Shortfall), TabletStyle.RED);
            }

            // 确认按钮：捕获本次渲染的 epoch；隐藏/重开后旧按钮的闭包会被会话拒绝。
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
            confirmButton.SetInteractable(session.CanConfirm);
        }

        private void OnConfirmClicked(long epoch)
        {
            if (frame == null || !session.IsOpen) return;
            var result = session.Confirm(session.SessionId, epoch);
            if (!result.Submitted)
            {
                // 陈旧/隐藏/重复点击/未就绪：静默忽略，不触碰物品或存档。
                SyncConfirmButton();
                return;
            }
            if (result.Outcome == DonationCommitOutcome.Accepted || result.Outcome == DonationCommitOutcome.Quarantined)
            {
                // 提交成功或隔离：面板并由接入方推进对话；不在此处做任何原版交易后处理。
                window.Hide();
                Settled?.Invoke(result);
                return;
            }
            // Short / Invalid / Failed / Busy：保留面板与行；现有 CounterPayment 已负责恢复/隔离语义，下一拍刷新。
            SyncConfirmButton();
            RefreshNow(false);
        }

        private void OnCloseClicked()
        {
            // 只隐藏：隐藏会使旧按钮回调失效；不等于取消，也不提交。
            if (session.IsOpen) session.Hide();
            if (window != null) window.Hide();
        }

        /// <summary>取消按钮（由接入方放到对话选项中）或访客离场时调用：彻底终止会话并销毁窗口。</summary>
        public void CancelAndClose()
        {
            session.Cancel();
            Dispose();
        }

        public void Dispose()
        {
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
