using System.Collections.Generic;
using Newtonsoft.Json;

namespace PlotExpansion.Core
{
    /// <summary>
    /// 伦警官线自有存档状态（v0.1）。
    /// 字段名与含义严格对应实现规格 §5.1「统一状态表」；只是内存数据模型，
    /// 不读写存档、不访问任何游戏对象。JSON 序列化与校验在 M1-B（LunStateCodec）实现。
    /// 所有属性的 JSON 字段名由 [JsonProperty] 显式冻结（与 §5.1 camelCase 一致）。
    /// </summary>
    public sealed class LunState
    {
        /// <summary>当前状态版本号（§5.1 `schema` 默认 1）。</summary>
        public const int CurrentSchema = 1;

        /// <summary>v0.1 只有六个晋升机会（①–⑥）；⑦ 不加入（Q-04），留作以后扩展。</summary>
        public const int OpportunityCount = 6;

        /// <summary>预留字段 `patrolOpp7` 的默认文本（不读写、不参与计算）。</summary>
        public const string DefaultPatrolOpp7 = "disabled";

        /// <summary>状态版本；以后迁移用。</summary>
        [JsonProperty("schema")]
        public int Schema { get; set; } = CurrentSchema;

        /// <summary>阶段：`pre`（D11–D21，原版成瘾为准）/ `post`（D21 后，本 mod 接管）。</summary>
        [JsonProperty("phase")]
        public string Phase { get; set; } = LunPhases.Pre;

        /// <summary>分线：空（未定线）/ `white` / `grey`。</summary>
        [JsonProperty("line")]
        public string Line { get; set; } = LunLines.Unset;

        /// <summary>好感（0–100，初始 0，Q-01）。</summary>
        [JsonProperty("favor")]
        public int Favor { get; set; }

        /// <summary>本 mod 的成瘾值（0–12；D21 后接管）。</summary>
        [JsonProperty("addiction")]
        public int Addiction { get; set; }

        /// <summary>越界值（0–30，最小步长 0.25）。</summary>
        [JsonProperty("exposure")]
        public double Exposure { get; set; }

        /// <summary>本轮成功受理的服务次数。旧档缺少此字段时从零开始。</summary>
        [JsonProperty("serviceCount")]
        public int ServiceCount { get; set; }

        /// <summary>每日越界 tick 冻结到哪一天（清查周三结束日）；0 = 未冻结。</summary>
        [JsonProperty("frozenUntilDay")]
        public int FrozenUntilDay { get; set; }

        /// <summary>
        /// 每日越界 tick 已处理的最高游戏日（持久化去重水位）；0 = 尚未处理（D1 起可处理）。
        /// 仅当传入 day &gt; 本字段时执行当日处理并写回 day；白线 / pre / 冻结日 / 已达 30 也推进水位。
        /// </summary>
        [JsonProperty("lastExposureTickDay")]
        public int LastExposureTickDay { get; set; }

        /// <summary>当前警衔 0–5；= min(5, 机会 1..6 中 `done` 的数量)。</summary>
        [JsonProperty("rank")]
        public int Rank { get; set; }

        /// <summary>晋升机会 1..6（数组下标 0..5 依次对应机会 ①..⑥）；默认全部 locked、day=0。</summary>
        [JsonProperty("opps")]
        public Opportunity[] Opps { get; set; } = CreateDefaultOpps();

        /// <summary>待下周五开场解释的晋升：`{oppId, weekday}`；默认 null。</summary>
        [JsonProperty("pendingReport")]
        public PendingReport PendingReport { get; set; }

        [JsonProperty("reportedMask")]
        public int ReportedMask { get; set; }

        /// <summary>D-128 停用后的历史字段，仅为旧档保留。</summary>
        [JsonProperty("thirdReachedGrey")]
        public bool ThirdReachedGrey { get; set; }

        [JsonProperty("peace")]
        public string Peace { get; set; } = "idle";
        [JsonProperty("peaceDays")]
        public int PeaceDays { get; set; }
        [JsonProperty("patrolDay")]
        public int PatrolDay { get; set; }
        [JsonProperty("lastOpening")]
        public int LastOpening { get; set; }
        [JsonProperty("overreachOffered")]
        public bool OverreachOffered { get; set; }

        [JsonProperty("overreachHistory")]
        public int OverreachHistory { get; set; }
        [JsonProperty("serviceHistory")]
        public int ServiceHistory { get; set; }
        [JsonProperty("historyUnknown")]
        public bool HistoryUnknown { get; set; }
        [JsonProperty("riotPlanned")]
        public bool RiotPlanned { get; set; }

        /// <summary>D12、D16、D21 已成交位，最低位对应 D12。</summary>
        [JsonProperty("earlyTradeMask")]
        public int EarlyTradeMask { get; set; }

        [JsonProperty("lastEarlyDay")]
        public int LastEarlyDay { get; set; }

        [JsonProperty("addictionWeek")]
        public int AddictionWeek { get; set; }

        [JsonProperty("weeklyAddictionGained")]
        public int WeeklyAddictionGained { get; set; }

        [JsonProperty("d12RefusalSpoken")]
        public bool D12RefusalSpoken { get; set; }

        [JsonProperty("d12MedicalSold")]
        public bool D12MedicalSold { get; set; }

        [JsonProperty("assailantReported")]
        public bool AssailantReported { get; set; }

        [JsonProperty("sanapusSeen")]
        public bool SanapusSeen { get; set; }

        [JsonProperty("sanapusDenied")]
        public bool SanapusDenied { get; set; }

        [JsonProperty("okomoxiIntroduced")]
        public bool OkomoxiIntroduced { get; set; }

        /// <summary>最近已调度的周五定访日。0 表示尚未定访。</summary>
        [JsonProperty("lastVisitDay")]
        public int LastVisitDay { get; set; }

        /// <summary>当前进行中的到访快照；默认 null，来访结束清空。</summary>
        [JsonProperty("visit")]
        public VisitSnapshot Visit { get; set; }

        /// <summary>
        /// 本次对话中累计、等对话结束才并入 `addiction` 的正向成瘾增加（≥0）。
        /// 购买 / 上缴 / 越权三个来源各最多 +1（单次来访临时记录最多 3）；
        /// 按 D-61，每个自然周实际并入成瘾度的累计增加最多 +2（增加优先于减少，结算时应用）。
        /// </summary>
        [JsonProperty("pendingAddictionDelta")]
        public int PendingAddictionDelta { get; set; }

        /// <summary>
        /// 本次对话中累计、等对话结束才结算的成瘾减少总量（正数表示减多少）；
        /// 赛纳普斯 10、合规 `pink_alt_injector` 1；仅在没有有效正向增加时生效。
        /// </summary>
        [JsonProperty("pendingAddictionReduction")]
        public int PendingAddictionReduction { get; set; }

        /// <summary>上次灰线已治好回白，下次周五开场补“戒瘾感谢”。</summary>
        [JsonProperty("thanksPending")]
        public bool ThanksPending { get; set; }
        [JsonProperty("priorPending")]
        public bool PriorPending { get; set; }

        /// <summary>
        /// 低药效待反馈（跨来访标记，默认 false，旧档缺字段取 false）：
        /// 上次购买 dream_dust / fanta_pill 且实际欣快度 750–999 时置 true；
        /// 下一次伦到访播专门反馈台词后清 false。M1-B 仅数据模型与 JSON 编解码，
        /// 购买触发 / 反馈台词 / 清理属 M4。
        /// </summary>
        [JsonProperty("lowPotencyFeedbackPending")]
        public bool LowPotencyFeedbackPending { get; set; }

        /// <summary>盘查替换已说好、尚未消耗。</summary>
        [JsonProperty("inspectionReplaceArmed")]
        public bool InspectionReplaceArmed { get; set; }

        /// <summary>证据消除生效日（次日）；0 = 无待生效。</summary>
        [JsonProperty("evidenceRemoveDay")]
        public int EvidenceRemoveDay { get; set; }

        /// <summary>待投递的物资（L3 / L5）；周一执行后移除。</summary>
        [JsonProperty("stashDeliveries")]
        public List<StashDelivery> StashDeliveries { get; set; } = new List<StashDelivery>();

        /// <summary>晋升③累计价值；只增不减、不过期、不设上限（Q-08）。</summary>
        [JsonProperty("contrabandTotal")]
        public int ContrabandTotal { get; set; }

        /// <summary>内部清查对象（triggeredDay / paperDay / auditorDay / status / result / bountyPaid）；默认 null。</summary>
        [JsonProperty("inspection")]
        public InspectionState Inspection { get; set; }

        /// <summary>D-128 停用后的例行评查记录，仅为旧档保留。</summary>
        [JsonProperty("routineReview")]
        public RoutineReviewState RoutineReview { get; set; }

        /// <summary>D-128 停用后的评查反馈标记，仅为旧档保留。</summary>
        [JsonProperty("reviewFlags")]
        public ReviewFlags ReviewFlags { get; set; }

        /// <summary>⑦ 预留字段：v0.1 不读写、不加入、不计错过（Q-04），保持 `disabled`。</summary>
        [JsonProperty("patrolOpp7")]
        public string PatrolOpp7 { get; set; } = DefaultPatrolOpp7;

        /// <summary>误事致死触发占位；v0.1 只写标志与日志，不做事件本体（Q-10）。</summary>
        [JsonProperty("deathPending")]
        public bool DeathPending { get; set; }

        /// <summary>致死占位：当前是否已死（v0.1 不自动写、不自动断线）。</summary>
        [JsonProperty("lunDead")]
        public bool LunDead { get; set; }

        /// <summary>生成一组全新的默认晋升机会（六个，全部 locked / day=0）。</summary>
        public static Opportunity[] CreateDefaultOpps()
        {
            var opps = new Opportunity[OpportunityCount];
            for (int i = 0; i < opps.Length; i++)
            {
                opps[i] = new Opportunity();
            }

            return opps;
        }
    }

    /// <summary>§5.1 晋升机会单项：状态 + 完成日（v0.1 不使用 day=7）。</summary>
    public sealed class Opportunity
    {
        [JsonProperty("state")]
        public string State { get; set; } = OpportunityStates.Locked;

        [JsonProperty("day")]
        public int Day { get; set; }
    }

    /// <summary>旧档单项记录，仅用于迁移。D-89 使用已完成与已播集合的差集。</summary>
    public sealed class PendingReport
    {
        [JsonProperty("oppId")]
        public int OppId { get; set; }

        [JsonProperty("weekday")]
        public int Weekday { get; set; }
    }

    /// <summary>§5.1 当前到访快照；每次都从默认值新建，来访结束清空为 null。</summary>
    public sealed class VisitSnapshot
    {
        [JsonProperty("day")]
        public int Day { get; set; }

        [JsonProperty("kind")]
        public string Kind { get; set; } = "";

        [JsonProperty("phase")]
        public string Phase { get; set; } = "";

        [JsonProperty("rankAtArrival")]
        public int RankAtArrival { get; set; }

        [JsonProperty("tierAtArrival")]
        public int TierAtArrival { get; set; }

        [JsonProperty("favorAtArrival")]
        public int FavorAtArrival { get; set; }

        [JsonProperty("serviceUsed")]
        public bool ServiceUsed { get; set; }

        [JsonProperty("contrabandUsed")]
        public bool ContrabandUsed { get; set; }

        [JsonProperty("purchaseAddiction")]
        public bool PurchaseAddiction { get; set; }

        [JsonProperty("contrabandAddiction")]
        public bool ContrabandAddiction { get; set; }

        [JsonProperty("overturnAddiction")]
        public bool OverturnAddiction { get; set; }

        /// <summary>本次来访已计入成瘾减少的物品 ID（按 Ordinal 去重）；只属当前来访，随 Visit 清空。</summary>
        [JsonProperty("reductionItemIds")]
        public List<string> ReductionItemIds { get; set; } = new List<string>();

        [JsonProperty("weeklyFavorGained")]
        public int WeeklyFavorGained { get; set; }
    }

    /// <summary>§5.1 待投递物资记录（周一执行后移除）。</summary>
    public sealed class StashDelivery
    {
        [JsonProperty("kind")]
        public string Kind { get; set; } = "";

        [JsonProperty("deliverDay")]
        public int DeliverDay { get; set; }

        [JsonProperty("poolVersion")]
        public int PoolVersion { get; set; }

        [JsonProperty("seed")]
        public int Seed { get; set; }
    }

    /// <summary>§5.1 内部清查状态对象。</summary>
    public sealed class InspectionState
    {
        [JsonProperty("triggeredDay")]
        public int TriggeredDay { get; set; }

        [JsonProperty("paperDay")]
        public int PaperDay { get; set; }

        [JsonProperty("auditorDay")]
        public int AuditorDay { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; } = "none";

        [JsonProperty("result")]
        public string Result { get; set; } = "";

        [JsonProperty("bountyPaid")]
        public bool BountyPaid { get; set; }
    }

    /// <summary>§5.1 例行评查状态对象。</summary>
    public sealed class RoutineReviewState
    {
        [JsonProperty("scheduledDay")]
        public int ScheduledDay { get; set; }

        [JsonProperty("done")]
        public bool Done { get; set; }

        [JsonProperty("result")]
        public string Result { get; set; } = "";

        [JsonProperty("applied")]
        public bool Applied { get; set; }
    }

    /// <summary>§5.1 评查后的后续台词标记。</summary>
    public sealed class ReviewFlags
    {
        [JsonProperty("lunReviewGood")]
        public bool LunReviewGood { get; set; }

        [JsonProperty("lunReviewWarn")]
        public bool LunReviewWarn { get; set; }

        [JsonProperty("lunReviewedAtRank")]
        public int LunReviewedAtRank { get; set; }
    }

    /// <summary>§5.1 `phase` 的合法取值。</summary>
    public static class LunPhases
    {
        public const string Pre = "pre";
        public const string Post = "post";
    }

    /// <summary>§5.1 `line` 的合法取值（空 = 尚未定线）。</summary>
    public static class LunLines
    {
        public const string Unset = "";
        public const string White = "white";
        public const string Grey = "grey";
    }

    /// <summary>§5.1 晋升机会状态取值。</summary>
    public static class OpportunityStates
    {
        public const string Locked = "locked";
        public const string Open = "open";
        public const string Done = "done";
        public const string Earned = "earned";
        public const string Missed = "missed";
    }
}
