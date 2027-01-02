using System;
using System.Collections.Generic;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 两种目标模式：主动上缴（免费交公）与越级交付（成瘾品足额全收）。
    /// 仅原型：不复制正式规则公式，requiredValue 由调用方按正式规则传入（如 LunRules.GetOverreachContrabandValue）。
    /// </summary>
    public enum DonationSheetMode
    {
        Handoff,
        OverpayDelivery
    }

    /// <summary>
    /// 行的后台口径（结算/审计）。公开 UI 只能通过 <see cref="DonationRow.Collected"/>/<see cref="DonationRow.Rejected"/>
    /// 判断灰显与是否收取，禁止把 Retained（灰线私留）当成"不接受"或单独公开。
    /// </summary>
    public enum DonationRowStatus
    {
        Eligible,   // 交公价值（Handoff 计入③）/ 越级门槛（Overpay 计入门槛）
        Retained,   // 灰线私留（D-75/D-123）：一并收走，计入公开总价值但不计入 PublicValue / ③
        Ineligible, // 留在柜台（合法品、非成瘾品等），公开界面灰显并标"不接受"
        Unreadable  // 估值/分类/实例异常：拒绝确认，保护实物
    }

    public enum DonationSheetState
    {
        Open,
        Hidden,
        Confirmed,
        Canceled,
        Quarantined,
        Invalidated
    }

    public enum DonationCommitOutcome
    {
        Accepted,
        Short,
        Invalid,
        Busy,
        Failed,
        Quarantined,
        /// <summary>由会话层拒绝：陈旧令牌、已隐藏、未刷新、重复点击、外来会话等，未调用提交端口。</summary>
        Rejected
    }

    /// <summary>点击确认后的反馈类别（用于接入方选择对白/提示；不修改正式剧情文件）。</summary>
    public enum DonationFeedbackKind
    {
        None,
        Succeeded,
        Short,
        EmptyCounter,
        NoQualifyingItem,
        Unreadable,
        Busy,
        NotReady,
        Invalid,
        Failed,
        Quarantined,
        StaleCallback,
        NotOpen
    }

    public struct DonationFeedback
    {
        public DonationFeedbackKind Kind;
        /// <summary>正式对白 ID；仅金额不足为 "LEN-OVER-SHORT"，其余为空（不编造正式台词）。</summary>
        public string DialogueId;
        /// <summary>展示/对白文本（可配置；正式对白由剧情窗口定稿）。</summary>
        public string Text;
        public bool IsSuccess;
    }

    public interface IDonationFeedbackSink
    {
        void OnFeedback(DonationFeedback feedback);
    }

    /// <summary>堆叠价值计算的统一入口：避免单价 × 数量口径分叉（原型不复制正式规则，只提供安全的乘法）。</summary>
    public static class DonationItemMath
    {
        public static bool TryStackTotal(long unitValue, int unitCount, out long total)
        {
            total = 0;
            if (unitValue < 0 || unitCount <= 0) return false;
            if (unitCount > 1 && unitValue > long.MaxValue / unitCount) return false;
            total = unitValue * unitCount;
            return true;
        }
    }

    /// <summary>
    /// 可配置界面文本。默认值来自创作者 2027-01-03 已确认的界面展示方案（第八节），
    /// 仍保持可替换，方便剧情窗口润色；不足反馈引用剧情分支既有对白 LEN-OVER-SHORT。
    /// 这里不写入剧情表，也不新增任何正式对白。
    /// </summary>
    public sealed class DonationSheetTexts
    {
        public string CharacterName = "";
        public string Title = "";
        public string CategoryLabel = "";
        public string[] CategoryTags = new string[0];
        /// <summary>Handoff："上缴总价值"；Overpay："当前交付价值"。</summary>
        public string TotalLabel = "";
        public string RequiredLabel = "";
        /// <summary>格式串，{0} 为差额数字，例如 "尚缺 {0}¢"。</summary>
        public string ShortfallFormat = "尚缺 {0}¢";
        /// <summary>超额时提示。</summary>
        public string OverpayNoChangeNote = "超额不返还";
        public string ConfirmLabel = "";
        public string ConfirmBusyLabel = "处理中……";
        /// <summary>柜台旁独立人物对话选项文案（不在面板内）。</summary>
        public string CancelLabel = "";
        /// <summary>不符合条件商品的灰显标记。</summary>
        public string RejectedRowNote = "不接受";
        public string EmptyNote = "";
        public string NoQualifyingNote = "";
        public string UnreadableNote = "";
        public string HiddenNote = "";
        /// <summary>剧情分支既有不足对白 ID，仅金额不足时使用。</summary>
        public string ShortDialogueId = "LEN-OVER-SHORT";
        public string ShortDialogueText = "……这些还不够。";
        public string CurrencySuffix = "¢";

        public string FormatShortfall(long shortfall) => string.Format(ShortfallFormat, shortfall);
        public string FormatValue(long value) => value + CurrencySuffix;

        public static DonationSheetTexts DefaultFor(DonationSheetMode mode)
        {
            return mode == DonationSheetMode.Handoff
                ? new DonationSheetTexts
                {
                    CharacterName = "伦警官",
                    Title = "上缴物品",
                    CategoryLabel = "接受类别",
                    CategoryTags = new[] { "违禁品", "赃物" },
                    TotalLabel = "上缴总价值",
                    RequiredLabel = "",
                    ConfirmLabel = "确认上缴",
                    ConfirmBusyLabel = "处理中……",
                    CancelLabel = "取消上缴",
                    RejectedRowNote = "不接受",
                    EmptyNote = "柜台上没有可上缴的物品",
                    NoQualifyingNote = "柜台上没有可上缴的物品",
                    UnreadableNote = "物品无法核验，暂不能上缴",
                    HiddenNote = "面板已收起，可在柜台旁继续操作",
                    ShowNoChangeNote = false
                }
                : new DonationSheetTexts
                {
                    CharacterName = "伦警官",
                    Title = "交付物品",
                    CategoryLabel = "接受类别",
                    CategoryTags = new[] { "成瘾品" },
                    TotalLabel = "当前交付价值",
                    RequiredLabel = "要求价值",
                    ConfirmLabel = "确认交付",
                    ConfirmBusyLabel = "处理中……",
                    CancelLabel = "取消交付",
                    RejectedRowNote = "不接受",
                    EmptyNote = "柜台上没有可计价的成瘾品",
                    NoQualifyingNote = "柜台上没有可计价的成瘾品",
                    UnreadableNote = "物品无法核验，暂不能交付",
                    HiddenNote = "面板已收起，可在柜台旁继续操作",
                    ShortDialogueId = "LEN-OVER-SHORT",
                    ShortDialogueText = "……这些还不够。"
                };
        }

        /// <summary>仅主动上缴使用（默认不适用）。保留字段避免接入方误用未初始化属性。</summary>
        public bool ShowNoChangeNote = true;
    }

    /// <summary>
    /// 由 Unity 适配层从背柜台 GameItem 计算后传入的不可变输入。
    /// Value 必须是该堆叠的**最终总价值**（与正式 CounterPayment 口径一致：逐件/逐堆栈结算后乘以真实 unitCount，
    /// 不得盲目沿用原版 GetDonationCreditValue 或未乘数量的 GetNegociatedValue）。
    /// </summary>
    public sealed class DonationCounterItem
    {
        public int InstanceId;
        public string Identifier = "";
        public string DisplayName = "";
        public int UnitCount = 1;
        public long Value;
        /// <summary>Handoff: 具备交公资格（违禁/赃物）或灰线私留；Overpay: 真实成瘾品且已计价。</summary>
        public bool Qualifies;
        /// <summary>仅 Handoff 灰线：真实成瘾且违禁，按 D-123 私留。属于"会被收走"，不得显示为不接受。</summary>
        public bool Retained;
        /// <summary>估值/分类读取失败时为 false。</summary>
        public bool ValueReadable = true;
    }

    public sealed class DonationRow
    {
        internal DonationRow(DonationCounterItem item, DonationRowStatus status, string note)
        {
            InstanceId = item.InstanceId;
            Identifier = item.Identifier ?? "";
            DisplayName = item.DisplayName ?? "";
            UnitCount = item.UnitCount;
            Value = item.Value;
            Status = status;
            Note = note ?? "";
        }

        public int InstanceId { get; }
        public string Identifier { get; }
        public string DisplayName { get; }
        public int UnitCount { get; }
        public long Value { get; }
        public DonationRowStatus Status { get; }
        /// <summary>公开提示（"不接受"等）。Retained 行的 Note 恒为空，不泄露私留。</summary>
        public string Note { get; }

        /// <summary>会被本次收取并计入公开总价值（Eligible 或 Retained）。</summary>
        public bool Collected => Status == DonationRowStatus.Eligible || Status == DonationRowStatus.Retained;
        /// <summary>公开界面应灰显（Ineligible/Unreadable），不收取。</summary>
        public bool Rejected => Status == DonationRowStatus.Ineligible || Status == DonationRowStatus.Unreadable;
        public bool Unreadable => Status == DonationRowStatus.Unreadable;
        /// <summary>后台语义，仅用于结算/审计；不得用于公开 UI 文案。</summary>
        public bool EligibleForPublicValue => Status == DonationRowStatus.Eligible;
        public bool RetainedInternal => Status == DonationRowStatus.Retained;
    }

    public sealed class DonationSnapshot
    {
        internal DonationSnapshot(DonationSheetMode mode, long requiredValue, List<DonationRow> rows,
            long publicValue, long retainedValue, int eligibleCount, int retainedCount, int ineligibleCount,
            int unreadableCount, string signature)
        {
            Mode = mode;
            RequiredValue = requiredValue;
            Rows = rows;
            PublicValue = publicValue;
            RetainedValue = retainedValue;
            EligibleCount = eligibleCount;
            RetainedCount = retainedCount;
            IneligibleCount = ineligibleCount;
            UnreadableCount = unreadableCount;
            Signature = signature;
        }

        public DonationSheetMode Mode { get; }
        public long RequiredValue { get; }
        public IReadOnlyList<DonationRow> Rows { get; }

        /// <summary>后台交公/门槛口径：Handoff 仅交公部分（③ 的输入），Overpay 仅真实成瘾品合计。</summary>
        public long PublicValue { get; }
        /// <summary>后台私留口径（D-75/D-123）。禁止直接展示，也不得与 PublicValue 混用。</summary>
        public long RetainedValue { get; }

        /// <summary>
        /// 公开面板显示的合计：Handoff = 本次实际收取的全部物品总价值（交公 + 灰线私留）；
        /// Overpay = 当前交付价值（仅真实成瘾品）。仅用于显示，不参与结算。
        /// </summary>
        public long DisplayTotalValue => Mode == DonationSheetMode.Handoff
            ? checked(PublicValue + RetainedValue)
            : PublicValue;

        public bool HasRetained => RetainedCount > 0;
        public int EligibleCount { get; }
        public int RetainedCount { get; }
        public int IneligibleCount { get; }
        public int UnreadableCount { get; }
        public long Shortfall => Mode != DonationSheetMode.OverpayDelivery || RequiredValue <= PublicValue
            ? 0
            : RequiredValue - PublicValue;
        /// <summary>Overpay 实际超额（用于"超额不返还"提示）；Handoff 恒为 0。</summary>
        public long Overage => Mode == DonationSheetMode.OverpayDelivery && PublicValue > RequiredValue
            ? PublicValue - RequiredValue
            : 0;
        public bool HasUnreadable => UnreadableCount > 0;
        public bool IsEmpty => Rows.Count == 0;
        public string Signature { get; }

        /// <summary>是否满足门槛：Handoff 无门槛；Overpay 要求 PublicValue ≥ RequiredValue。</summary>
        public bool MeetsThreshold => Mode == DonationSheetMode.Handoff || PublicValue >= RequiredValue;
        /// <summary>是否存在本次会收取的物品（交公或灰线私留均可）。</summary>
        public bool HasAcceptableItems => EligibleCount + RetainedCount > 0;

        internal static DonationSnapshot Empty(DonationSheetMode mode, long requiredValue)
            => new DonationSnapshot(mode, requiredValue, new List<DonationRow>(), 0, 0, 0, 0, 0, 0,
                mode + "|" + requiredValue + "|");
    }

    public sealed class DonationCommitRequest
    {
        public string VisitorKey;
        public string SessionId;
        public DonationSheetMode Mode;
        public long RequiredValue;
        /// <summary>后台交公/门槛合计（正式规则输入）。</summary>
        public long PublicValue;
        /// <summary>后台私留合计（正式规则输入；不得据此生成公开文案）。</summary>
        public long RetainedValue;
        /// <summary>提交时的快照签名，供正式交易逻辑复核"柜台实例集合未变化"。</summary>
        public string SnapshotSignature;
        public long SnapshotEpoch;
        public IReadOnlyList<DonationRow> Rows;
    }

    /// <summary>注入的提交端口；正式接入时应由现有 CounterPayment（ConfirmService / Confirm）实现。</summary>
    public interface IDonationCommitPort
    {
        DonationCommitOutcome Commit(DonationCommitRequest request);
    }

    /// <summary>越级交付 D-122 的"每次实际摆上只评价一次"回调；刷新/隐藏/重开不重播。按访客去重由接入方跨会话负责。</summary>
    public interface IDonationRemarkSink
    {
        void Remark(string visitorKey, DonationRow row);
    }

    public struct DonationConfirmResult
    {
        /// <summary>true 仅当真正调用了提交端口。不足、空台、不可读、陈旧令牌等一律为 false。</summary>
        public bool Submitted;
        public DonationCommitOutcome Outcome;
        public DonationFeedbackKind Feedback;
        /// <summary>仅金额不足时为 LEN-OVER-SHORT，其余为空。</summary>
        public string DialogueId;
        public string FeedbackText;
        public string Reason;
    }
}
