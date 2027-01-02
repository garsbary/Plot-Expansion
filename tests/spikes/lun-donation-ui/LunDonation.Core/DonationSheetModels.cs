using System;
using System.Collections.Generic;
using System.Text;

namespace PlotExpansion.Spike.DonationUi
{
    /// <summary>
    /// 两种目标模式：主动上缴（免费交公，3级/5级留待后续）与越级交付（成瘾品足额全收）。
    /// 仅原型：不复制正式规则公式，requiredValue 由调用方按正式规则传入。
    /// </summary>
    public enum DonationSheetMode
    {
        Handoff,
        OverpayDelivery
    }

    public enum DonationRowStatus
    {
        Eligible,   // 计入本次公共价值/门槛
        Retained,   // 灰线私留：本次一并收走但不计公共价值/③
        Ineligible, // 留在柜台（非成瘾品、合法品等）
        Unreadable  // 估值或分类不可读：拒绝确认，保护实物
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
        /// <summary>由会话层拒绝：陈旧 epoch、已关闭、未就绪、重复提交等，未调用提交端口。</summary>
        Rejected
    }

    // 候选文案：全部可注入，不写入剧情表，不代表最终对白（等待创作者/剧情窗口裁决）。
    public sealed class DonationSheetTexts
    {
        public string Title = "";
        public string CategoryLabel = "";
        public string[] CategoryTags = new string[0];
        public string PublicTotalLabel = "";
        public string RetainedLabel = "";
        public string RequiredLabel = "";
        public string ShortfallLabel = "";
        public string ConfirmLabel = "";
        public string ConfirmBusyLabel = "";
        public string InsufficientNote = "";
        public string NonQualifyingNote = "";
        public string EmptyNote = "";
        public string UnreadableNote = "";
        public string CancelLabel = "";
        public string HiddenNote = "";
        public bool ShowRetainedRows = true;
        public bool ShowIneligibleRows = true;
        public bool ShowRetainedValue = false;

        public static DonationSheetTexts DefaultFor(DonationSheetMode mode)
        {
            return mode == DonationSheetMode.Handoff
                ? new DonationSheetTexts
                {
                    Title = "[候选] 主动上缴",
                    CategoryLabel = "上交范围",
                    CategoryTags = new[] { "违禁品", "赃物" },
                    PublicTotalLabel = "交公合计",
                    RetainedLabel = "私留（不计贡献）",
                    RequiredLabel = "需要",
                    ShortfallLabel = "差额",
                    ConfirmLabel = "确认上缴",
                    ConfirmBusyLabel = "处理中……",
                    InsufficientNote = "空台或没有可上缴的物品",
                    NonQualifyingNote = "合法商品，留在柜台",
                    EmptyNote = "柜台上没有可上缴的物品",
                    UnreadableNote = "物品无法核验，暂不能上缴",
                    CancelLabel = "取消",
                    HiddenNote = "面板已收起",
                    ShowRetainedRows = true,
                    ShowIneligibleRows = true,
                    ShowRetainedValue = false
                }
                : new DonationSheetTexts
                {
                    Title = "[候选] 越级交付",
                    CategoryLabel = "收取范围",
                    CategoryTags = new[] { "真实成瘾品" },
                    PublicTotalLabel = "当前价值",
                    RetainedLabel = "",
                    RequiredLabel = "要求价值",
                    ShortfallLabel = "差额",
                    ConfirmLabel = "交付",
                    ConfirmBusyLabel = "处理中……",
                    InsufficientNote = "价值不足，可继续补充",
                    NonQualifyingNote = "非成瘾品，留在柜台",
                    EmptyNote = "柜台上没有可计价的成瘾品",
                    UnreadableNote = "物品无法核验，暂不能交付",
                    CancelLabel = "取消",
                    HiddenNote = "面板已收起",
                    ShowRetainedRows = false,
                    ShowIneligibleRows = true,
                    ShowRetainedValue = false
                };
        }
    }

    /// <summary>由 Unity 适配层从背柜台 GameItem 计算后传入的不可变输入。</summary>
    public sealed class DonationCounterItem
    {
        public int InstanceId;
        public string Identifier = "";
        public string DisplayName = "";
        public int UnitCount = 1;
        public long Value;
        /// <summary>Handoff: 具备交公资格（违禁/赃物）；Overpay: 真实成瘾品且已计价。</summary>
        public bool Qualifies;
        /// <summary>仅 Handoff 灰线：真实成瘾且违禁，按 D-123 私留。</summary>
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
        public string Note { get; }
        public bool Qualifies => Status == DonationRowStatus.Eligible;
        public bool Retained => Status == DonationRowStatus.Retained;
        public bool Unreadable => Status == DonationRowStatus.Unreadable;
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
        public long PublicValue { get; }
        public long RetainedValue { get; }
        public int EligibleCount { get; }
        public int RetainedCount { get; }
        public int IneligibleCount { get; }
        public int UnreadableCount { get; }
        public long Shortfall => RequiredValue > PublicValue ? RequiredValue - PublicValue : 0;
        public bool HasUnreadable => UnreadableCount > 0;
        public bool IsEmpty => Rows.Count == 0;
        public string Signature { get; }

        public bool MeetsThreshold => Mode == DonationSheetMode.Handoff || PublicValue >= RequiredValue;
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
        public long PublicValue;
        public long RetainedValue;
        public IReadOnlyList<DonationRow> Rows;
    }

    /// <summary>注入的提交端口；正式接入时应由现有 CounterPayment（ConfirmService / Confirm）实现。</summary>
    public interface IDonationCommitPort
    {
        DonationCommitOutcome Commit(DonationCommitRequest request);
    }

    /// <summary>越级交付 D-122 的"每次实际摆上只评价一次"回调；刷新不会重复触发。</summary>
    public interface IDonationRemarkSink
    {
        void Remark(DonationRow row);
    }

    public struct DonationConfirmResult
    {
        public bool Submitted;
        public DonationCommitOutcome Outcome;
        public string Reason;
    }
}
