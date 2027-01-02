using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PlotExpansion.Core
{
    /// <summary>
    /// M1-B 状态 JSON 编解码（严格 fail-closed）。
    /// TryDeserialize 三层防线：
    ///   1) StrictJsonText：自带严格 RFC 8259 文法扫描（拒绝注释、尾随逗号、单引号/无引号属性名、
    ///      NaN/Infinity、同对象重复成员名（含转义等价）、根值后多余内容、嵌套超深）；
    ///   2) Newtonsoft.Json 13.0.0.0 纵深防御：JsonTextReader(SupportMultipleContent=false) +
    ///      JsonLoadSettings{ CommentHandling=Load, DuplicatePropertyNameHandling=Error } +
    ///      ContainsComment + reader.Read() 复查 + 捕获 JsonException；
    ///   3) 逐字段白名单 / 严格类型 / 范围 / 枚举 / 集合校验（默认值仅用于“缺失”，显式 null 一律拒绝，
    ///      规格标注“对象/空”的 5 个顶层对象除外）。
    /// TrySerialize 先序列化再用同一解析校验器做一次完整往返校验；失败时不返回任何 JSON。
    /// 本类不接触存储、不修改入参字符串、不产生任何副作用。
    /// </summary>
    public static class LunStateCodec
    {
        /// <summary>允许的最大 JSON 嵌套深度（本模型最深 3 层：根 → visit → reductionItemIds）。</summary>
        public const int MaxJsonDepth = 16;


        private static readonly string[] PhaseValues = { LunPhases.Pre, LunPhases.Post };
        private static readonly string[] LineValues = { LunLines.Unset, LunLines.White, LunLines.Grey };
        private static readonly string[] OppStateValues = { OpportunityStates.Locked, OpportunityStates.Open, OpportunityStates.Done, OpportunityStates.Earned, OpportunityStates.Missed };
        private static readonly string[] VisitPhaseValues = { "", "buy", "nearness" };
        private static readonly string[] StashKindValues = { "L3", "L5" };
        private static readonly string[] InspectionStatusValues = { "none", "paper", "auditor", "done" };
        private static readonly string[] InspectionResultValues = { "", "pretty", "barely", "fail", "betray" };
        private static readonly string[] RoutineReviewResultValues = { "", "good", "neutral", "warn" };
        private static readonly string[] PatrolOpp7Values = { LunState.DefaultPatrolOpp7 };

        private static readonly HashSet<string> TopLevelFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "schema", "phase", "line", "favor", "addiction", "exposure", "serviceCount", "frozenUntilDay",
            "lastExposureTickDay", "rank", "opps", "pendingReport", "earlyTradeMask", "lastEarlyDay",
            "addictionWeek", "weeklyAddictionGained",
            "reportedMask", "thirdReachedGrey",
            "peace", "peaceDays", "patrolDay", "lastOpening",
            "overreachHistory", "overreachOffered", "serviceHistory", "historyUnknown",
            "riotPlanned",
            "d12RefusalSpoken", "d12MedicalSold", "assailantReported",
            "sanapusSeen", "sanapusDenied", "okomoxiIntroduced", "lastVisitDay", "visit",
            "pendingAddictionDelta", "pendingAddictionReduction", "thanksPending", "priorPending",
            "lowPotencyFeedbackPending", "inspectionReplaceArmed", "evidenceRemoveDay",
            "stashDeliveries", "contrabandTotal", "inspection", "routineReview", "reviewFlags",
            "patrolOpp7", "deathPending", "lunDead"
        };

        private static readonly HashSet<string> OppFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "state", "day"
        };

        private static readonly HashSet<string> PendingReportFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "oppId", "weekday"
        };

        private static readonly HashSet<string> VisitFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "day", "kind", "phase", "rankAtArrival", "tierAtArrival", "favorAtArrival",
            "serviceUsed", "contrabandUsed", "purchaseAddiction", "contrabandAddiction",
            "overturnAddiction", "reductionItemIds", "weeklyFavorGained"
        };

        private static readonly HashSet<string> StashDeliveryFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "kind", "deliverDay", "poolVersion", "seed"
        };

        private static readonly HashSet<string> InspectionFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "triggeredDay", "paperDay", "auditorDay", "status", "result", "bountyPaid"
        };

        private static readonly HashSet<string> RoutineReviewFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "scheduledDay", "done", "result", "applied"
        };

        private static readonly HashSet<string> ReviewFlagsFields = new HashSet<string>(StringComparer.Ordinal)
        {
            "lunReviewGood", "lunReviewWarn", "lunReviewedAtRank"
        };

        // ───────────────────────── 序列化 ─────────────────────────

        /// <summary>
        /// 序列化并做一次完整解析校验。失败时 json=null、error 非空，不改动 state。
        /// 输出为单行 JSON（含全部 27 个顶层字段与各自嵌套字段，可空对象输出 null）。
        /// </summary>
        public static bool TrySerialize(LunState state, out string json, out string error)
        {
            json = null;
            error = null;
            if (state == null)
            {
                error = "状态对象为空";
                return false;
            }

            string text;
            try
            {
                text = JsonConvert.SerializeObject(state, Formatting.None);
            }
            catch (Exception ex)
            {
                error = "序列化失败：" + ex.Message;
                return false;
            }

            if (!TryDeserialize(text, out _, out string verifyError))
            {
                error = "序列化校验失败：" + verifyError;
                return false;
            }

            json = text;
            return true;
        }

        // ───────────────────────── 反序列化 ─────────────────────────

        /// <summary>
        /// 严格反序列化。失败时 state=null、error 非空（含字段路径或字符位置），不修改入参，不接触存储。
        /// </summary>
        public static bool TryDeserialize(string json, out LunState state, out string error)
        {
            state = null;
            error = null;
            if (json == null)
            {
                error = "JSON 文本为空";
                return false;
            }

            if (json.Trim().Length == 0)
            {
                error = "JSON 文本为空";
                return false;
            }

            var scanner = new StrictJsonText(json);
            if (!scanner.Validate(out error))
            {
                return false;
            }

            JObject root;
            try
            {
                using (var sr = new StringReader(json))
                using (var reader = new JsonTextReader(sr)
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Double,
                    MaxDepth = MaxJsonDepth + 4,
                    SupportMultipleContent = false
                })
                {
                    var settings = new JsonLoadSettings
                    {
                        CommentHandling = CommentHandling.Load,
                        LineInfoHandling = LineInfoHandling.Ignore,
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    };
                    root = JObject.Load(reader, settings);
                    if (reader.Read())
                    {
                        error = "根对象之后存在多余内容";
                        return false;
                    }
                }
            }
            catch (JsonException ex)
            {
                error = "JSON 解析失败：" + ex.Message;
                return false;
            }

            if (ContainsComment(root))
            {
                error = "不允许 JSON 注释";
                return false;
            }

            if (!TryReadRoot(root, out LunState parsed, out error))
            {
                return false;
            }

            state = parsed;
            return true;
        }

        private static bool ContainsComment(JToken token)
        {
            if (token == null)
            {
                return false;
            }

            if (token.Type == JTokenType.Comment)
            {
                return true;
            }

            if (token is JContainer container)
            {
                foreach (JToken child in container.Children())
                {
                    if (ContainsComment(child))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // ───────────────────────── 字段读取（顶层） ─────────────────────────

        private static bool TryReadRoot(JObject root, out LunState state, out string error)
        {
            state = null;
            error = null;
            if (!CheckNoUnknown(root, "根对象", TopLevelFields, out error))
            {
                return false;
            }

            var s = new LunState();

            if (TryGetProperty(root, "schema", out JToken t))
            {
                if (!TryInt(t, "schema", int.MinValue, int.MaxValue, out int schema, out error))
                {
                    return false;
                }

                if (schema != LunState.CurrentSchema)
                {
                    error = "schema: 未知 schema 版本 " + schema + "（仅支持 " + LunState.CurrentSchema + "，拒绝读取）";
                    return false;
                }

                s.Schema = schema;
            }

            if (TryGetProperty(root, "phase", out t))
            {
                if (!TryEnumString(t, "phase", PhaseValues, out string v, out error))
                {
                    return false;
                }

                s.Phase = v;
            }

            if (TryGetProperty(root, "line", out t))
            {
                if (!TryEnumString(t, "line", LineValues, out string v, out error))
                {
                    return false;
                }

                s.Line = v;
            }

            if (TryGetProperty(root, "favor", out t))
            {
                if (!TryInt(t, "favor", 0, 100, out int v, out error))
                {
                    return false;
                }

                s.Favor = v;
            }

            if (TryGetProperty(root, "addiction", out t))
            {
                if (!TryInt(t, "addiction", 0, 12, out int v, out error))
                {
                    return false;
                }

                s.Addiction = v;
            }

            if (TryGetProperty(root, "exposure", out t))
            {
                if (!TryExposure(t, "exposure", out double v, out error))
                {
                    return false;
                }

                s.Exposure = v;
            }

            if (TryGetProperty(root, "serviceCount", out t))
            {
                if (!TryInt(t, "serviceCount", 0, int.MaxValue, out int count, out error)) return false;
                s.ServiceCount = count;
            }

            if (TryGetProperty(root, "frozenUntilDay", out t))
            {
                if (!TryInt(t, "frozenUntilDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.FrozenUntilDay = v;
            }

            if (TryGetProperty(root, "lastExposureTickDay", out t))
            {
                if (!TryInt(t, "lastExposureTickDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.LastExposureTickDay = v;
            }

            if (TryGetProperty(root, "rank", out t))
            {
                if (!TryInt(t, "rank", 0, 5, out int v, out error))
                {
                    return false;
                }

                s.Rank = v;
            }

            if (TryGetProperty(root, "opps", out t))
            {
                if (!TryReadOpps(t, out Opportunity[] opps, out error))
                {
                    return false;
                }

                s.Opps = opps;
            }

            if (TryGetProperty(root, "pendingReport", out t))
            {
                if (!TryReadPendingReport(t, out PendingReport report, out error))
                {
                    return false;
                }

                s.PendingReport = report;
            }

            if (TryGetProperty(root, "earlyTradeMask", out t))
            {
                if (!TryInt(t, "earlyTradeMask", 0, 7, out int bits, out error)) return false;
                s.EarlyTradeMask = bits;
            }
            if (TryGetProperty(root, "addictionWeek", out t))
            {
                if (!TryInt(t, "addictionWeek", 0, (int.MaxValue - 1) / 7 + 1, out int week, out error)) return false;
                s.AddictionWeek = week;
            }
            if (TryGetProperty(root, "weeklyAddictionGained", out t))
            {
                int limit = s.AddictionWeek == 0 ? 0 : LunRules.WeeklyAddictionCap;
                if (!TryInt(t, "weeklyAddictionGained", 0, limit, out int gained, out error)) return false;
                s.WeeklyAddictionGained = gained;
            }
            if (TryGetProperty(root, "lastEarlyDay", out t))
            {
                if (!TryInt(t, "lastEarlyDay", 0, 23, out int day, out error)) return false;
                if (day != 0 && day != 12 && day != 16 && day != LunSchedule.ThirdDay && day != 23)
                {
                    error = "lastEarlyDay 必须是 0、12、16、21 或旧值 23";
                    return false;
                }
                s.LastEarlyDay = day;
            }
            if (TryGetProperty(root, "d12RefusalSpoken", out t))
            {
                if (!TryBool(t, "d12RefusalSpoken", out bool spoken, out error)) return false;
                s.D12RefusalSpoken = spoken;
            }
            if (TryGetProperty(root, "d12MedicalSold", out t))
            {
                if (!TryBool(t, "d12MedicalSold", out bool sold, out error)) return false;
                s.D12MedicalSold = sold;
            }
            if (TryGetProperty(root, "assailantReported", out t))
            {
                if (!TryBool(t, "assailantReported", out bool reported, out error)) return false;
                s.AssailantReported = reported;
            }
            if (TryGetProperty(root, "sanapusSeen", out t))
            {
                if (!TryBool(t, "sanapusSeen", out bool seen, out error)) return false;
                s.SanapusSeen = seen;
            }
            if (TryGetProperty(root, "sanapusDenied", out t))
            {
                if (!TryBool(t, "sanapusDenied", out bool denied, out error)) return false;
                s.SanapusDenied = denied;
            }
            if (TryGetProperty(root, "okomoxiIntroduced", out t))
            {
                if (!TryBool(t, "okomoxiIntroduced", out bool introduced, out error)) return false;
                s.OkomoxiIntroduced = introduced;
            }
            if (TryGetProperty(root, "lastVisitDay", out t))
            {
                if (!TryInt(t, "lastVisitDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.LastVisitDay = v;
            }

            if (TryGetProperty(root, "visit", out t))
            {
                if (!TryReadVisit(t, out VisitSnapshot visit, out error))
                {
                    return false;
                }

                s.Visit = visit;
            }

            if (TryGetProperty(root, "pendingAddictionDelta", out t))
            {
                if (!TryInt(t, "pendingAddictionDelta", 0, 3, out int v, out error))
                {
                    return false;
                }

                s.PendingAddictionDelta = v;
            }

            if (TryGetProperty(root, "pendingAddictionReduction", out t))
            {
                if (!TryInt(t, "pendingAddictionReduction", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.PendingAddictionReduction = v;
            }

            if (TryGetProperty(root, "thanksPending", out t))
            {
                if (!TryBool(t, "thanksPending", out bool v, out error))
                {
                    return false;
                }

                s.ThanksPending = v;
            }

            if (TryGetProperty(root,"priorPending",out t))
            {
                if(!TryBool(t,"priorPending",out bool prior,out error)) return false;
                s.PriorPending=prior;
            }
            if (TryGetProperty(root, "lowPotencyFeedbackPending", out t))
            {
                if (!TryBool(t, "lowPotencyFeedbackPending", out bool v, out error))
                {
                    return false;
                }

                s.LowPotencyFeedbackPending = v;
            }

            if (TryGetProperty(root, "inspectionReplaceArmed", out t))
            {
                if (!TryBool(t, "inspectionReplaceArmed", out bool v, out error))
                {
                    return false;
                }

                s.InspectionReplaceArmed = v;
            }

            if (TryGetProperty(root, "evidenceRemoveDay", out t))
            {
                if (!TryInt(t, "evidenceRemoveDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.EvidenceRemoveDay = v;
            }

            if (TryGetProperty(root, "stashDeliveries", out t))
            {
                if (!TryReadStashDeliveries(t, out List<StashDelivery> list, out error))
                {
                    return false;
                }

                s.StashDeliveries = list;
            }

            if (TryGetProperty(root, "contrabandTotal", out t))
            {
                if (!TryInt(t, "contrabandTotal", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                s.ContrabandTotal = v;
            }

            if (TryGetProperty(root, "inspection", out t))
            {
                if (!TryReadInspection(t, out InspectionState inspection, out error))
                {
                    return false;
                }

                s.Inspection = inspection;
            }

            if (TryGetProperty(root, "routineReview", out t))
            {
                if (!TryReadRoutineReview(t, out RoutineReviewState routineReview, out error))
                {
                    return false;
                }

                s.RoutineReview = routineReview;
            }

            if (TryGetProperty(root, "reviewFlags", out t))
            {
                if (!TryReadReviewFlags(t, out ReviewFlags reviewFlags, out error))
                {
                    return false;
                }

                s.ReviewFlags = reviewFlags;
            }

            if (TryGetProperty(root, "patrolOpp7", out t))
            {
                if (!TryEnumString(t, "patrolOpp7", PatrolOpp7Values, out string v, out error))
                {
                    return false;
                }

                s.PatrolOpp7 = v;
            }

            if (TryGetProperty(root, "deathPending", out t))
            {
                if (!TryBool(t, "deathPending", out bool v, out error))
                {
                    return false;
                }

                s.DeathPending = v;
            }

            if (TryGetProperty(root, "lunDead", out t))
            {
                if (!TryBool(t, "lunDead", out bool v, out error))
                {
                    return false;
                }

                s.LunDead = v;
            }

            if (TryGetProperty(root,"peace",out t))
            {
                if (!TryEnumString(t,"peace",PromotionWindow.Stages,out string stage,out error)) return false;
                s.Peace=stage;
            }
            if (TryGetProperty(root,"peaceDays",out t))
            {
                if (!TryInt(t,"peaceDays",0,7,out int days,out error)) return false;
                s.PeaceDays=days;
            }
            if (TryGetProperty(root,"patrolDay",out t))
            {
                if (!TryInt(t,"patrolDay",0,int.MaxValue,out int day,out error)) return false;
                s.PatrolDay=day;
            }
            if (TryGetProperty(root,"lastOpening",out t))
            {
                if (!TryInt(t,"lastOpening",0,int.MaxValue,out int day,out error)) return false;
                s.LastOpening=day;
            }
            if (TryGetProperty(root,"overreachOffered",out t))
            {
                if (!TryBool(t,"overreachOffered",out bool offered,out error)) return false;
                s.OverreachOffered=offered;
            }
            if (TryGetProperty(root,"overreachHistory",out t))
            {
                if (!TryInt(t,"overreachHistory",0,15,out int history,out error)) return false;
                s.OverreachHistory=history;
                if (TryGetProperty(root,"historyUnknown",out t))
                {
                    if (!TryBool(t,"historyUnknown",out bool unknown,out error)) return false;
                    s.HistoryUnknown=unknown;
                }
            }
            else
            {
                if(TryGetProperty(root,"historyUnknown",out t)) { error="historyUnknown 缺少历史位"; return false; }
                s.HistoryUnknown=true;
            }
            if(TryGetProperty(root,"serviceHistory",out t))
            {
                if(!TryInt(t,"serviceHistory",0,7,out int accepted,out error)) return false;
                s.ServiceHistory=accepted;
            }
            else s.ServiceHistory=s.OverreachHistory>>1;
            if (TryGetProperty(root,"riotPlanned",out t))
            {
                if (!TryBool(t,"riotPlanned",out bool planned,out error)) return false;
                s.RiotPlanned=planned;
            }
            if(s.PriorPending && (s.ThanksPending || s.Line!=LunLines.White || s.OverreachHistory==0))
            { error="回白追加说明缺少确证历史"; return false; }
            if (!PromotionWindow.Valid(s)) { error="晋升延期或维稳状态不一致"; return false; }
            int done = FridayReport.Done(s);
            if (TryGetProperty(root, "reportedMask", out t))
            {
                if (!TryInt(t,"reportedMask",0,63,out int mask,out error)) return false;
                if ((mask & ~done) != 0) { error = "reportedMask 包含未完成事件"; return false; }
                s.ReportedMask = mask;
            }
            else if (done != 0)
            {
                if (s.PendingReport == null || s.Rank != 1 || done != (1 << (s.PendingReport.OppId - 1)))
                { error = "旧档晋升播报历史不完整，保留原文等待核对"; return false; }
                s.PendingReport = null;
            }
            int pendingCount=0;
            for(int bits=done & ~s.ReportedMask;bits!=0;bits&=bits-1) pendingCount++;
            if(pendingCount>2)
            {
                error="O-24 旧档超过两项已付未播，已保留原文，禁止写回，请另开新版新档";
                return false;
            }
            if (TryGetProperty(root,"thirdReachedGrey",out t))
            {
                if (!TryBool(t,"thirdReachedGrey",out bool grey,out error)) return false;
                s.ThirdReachedGrey = grey;
            }
            state = s;
            return true;
        }

        // ───────────────────────── 子对象读取 ─────────────────────────

        private static bool TryReadOpps(JToken token, out Opportunity[] opps, out string error)
        {
            opps = null;
            error = null;
            if (token.Type != JTokenType.Array)
            {
                error = "opps: 必须是数组";
                return false;
            }

            var array = (JArray)token;
            if (array.Count != LunState.OpportunityCount)
            {
                error = "opps: 长度必须恰为 " + LunState.OpportunityCount + "（实际 " + array.Count + "）";
                return false;
            }

            var result = new Opportunity[array.Count];
            for (int i = 0; i < array.Count; i++)
            {
                string path = "opps[" + i + "]";
                JToken item = array[i];
                if (item.Type != JTokenType.Object)
                {
                    error = path + ": 必须是对象";
                    return false;
                }

                var obj = (JObject)item;
                if (!CheckNoUnknown(obj, path, OppFields, out error))
                {
                    return false;
                }

                var opp = new Opportunity();
                if (TryGetProperty(obj, "state", out JToken t))
                {
                    if (!TryEnumString(t, path + ".state", OppStateValues, out string state, out error))
                    {
                        return false;
                    }

                    opp.State = state;
                }

                if (TryGetProperty(obj, "day", out t))
                {
                    if (!TryInt(t, path + ".day", 0, int.MaxValue, out int day, out error))
                    {
                        return false;
                    }

                    opp.Day = day;
                }

                result[i] = opp;
            }

            opps = result;
            return true;
        }

        private static bool TryReadPendingReport(JToken token, out PendingReport report, out string error)
        {
            report = null;
            error = null;
            if (token.Type == JTokenType.Null)
            {
                return true;
            }

            if (token.Type != JTokenType.Object)
            {
                error = "pendingReport: 必须是对象或 null";
                return false;
            }

            var obj = (JObject)token;
            if (!CheckNoUnknown(obj, "pendingReport", PendingReportFields, out error))
            {
                return false;
            }

            var result = new PendingReport();
            if (TryGetProperty(obj, "oppId", out JToken t))
            {
                if (!TryInt(t, "pendingReport.oppId", 1, 6, out int oppId, out error))
                {
                    return false;
                }

                result.OppId = oppId;
            }
            else
            {
                error = "pendingReport.oppId: 必须在 1–6 之间（字段缺失时默认 0 不在合法范围内）";
                return false;
            }

            if (TryGetProperty(obj, "weekday", out t))
            {
                if (!TryAnyInt(t, "pendingReport.weekday", out int weekday, out error))
                {
                    return false;
                }

                result.Weekday = weekday;
            }

            report = result;
            return true;
        }

        private static bool TryReadVisit(JToken token, out VisitSnapshot visit, out string error)
        {
            visit = null;
            error = null;
            if (token.Type == JTokenType.Null)
            {
                return true;
            }

            if (token.Type != JTokenType.Object)
            {
                error = "visit: 必须是对象或 null";
                return false;
            }

            var obj = (JObject)token;
            if (!CheckNoUnknown(obj, "visit", VisitFields, out error))
            {
                return false;
            }

            var v = new VisitSnapshot();

            if (TryGetProperty(obj, "day", out JToken t))
            {
                if (!TryInt(t, "visit.day", 0, int.MaxValue, out int value, out error))
                {
                    return false;
                }

                v.Day = value;
            }

            if (TryGetProperty(obj, "kind", out t))
            {
                if (!TryString(t, "visit.kind", out string value, out error))
                {
                    return false;
                }

                v.Kind = value;
            }

            if (TryGetProperty(obj, "phase", out t))
            {
                if (!TryEnumString(t, "visit.phase", VisitPhaseValues, out string value, out error))
                {
                    return false;
                }

                v.Phase = value;
            }

            if (TryGetProperty(obj, "rankAtArrival", out t))
            {
                if (!TryInt(t, "visit.rankAtArrival", 0, 5, out int value, out error))
                {
                    return false;
                }

                v.RankAtArrival = value;
            }

            if (TryGetProperty(obj, "tierAtArrival", out t))
            {
                if (!TryInt(t, "visit.tierAtArrival", 0, 3, out int value, out error))
                {
                    return false;
                }

                v.TierAtArrival = value;
            }

            if (TryGetProperty(obj, "favorAtArrival", out t))
            {
                if (!TryInt(t, "visit.favorAtArrival", 0, 100, out int value, out error))
                {
                    return false;
                }

                v.FavorAtArrival = value;
            }

            if (TryGetProperty(obj, "serviceUsed", out t))
            {
                if (!TryBool(t, "visit.serviceUsed", out bool value, out error))
                {
                    return false;
                }

                v.ServiceUsed = value;
            }

            if (TryGetProperty(obj, "contrabandUsed", out t))
            {
                if (!TryBool(t, "visit.contrabandUsed", out bool value, out error))
                {
                    return false;
                }

                v.ContrabandUsed = value;
            }

            if (TryGetProperty(obj, "purchaseAddiction", out t))
            {
                if (!TryBool(t, "visit.purchaseAddiction", out bool value, out error))
                {
                    return false;
                }

                v.PurchaseAddiction = value;
            }

            if (TryGetProperty(obj, "contrabandAddiction", out t))
            {
                if (!TryBool(t, "visit.contrabandAddiction", out bool value, out error))
                {
                    return false;
                }

                v.ContrabandAddiction = value;
            }

            if (TryGetProperty(obj, "overturnAddiction", out t))
            {
                if (!TryBool(t, "visit.overturnAddiction", out bool value, out error))
                {
                    return false;
                }

                v.OverturnAddiction = value;
            }

            if (TryGetProperty(obj, "reductionItemIds", out t))
            {
                if (!TryReadReductionItemIds(t, "visit.reductionItemIds", out List<string> ids, out error))
                {
                    return false;
                }

                v.ReductionItemIds = ids;
            }

            if (TryGetProperty(obj, "weeklyFavorGained", out t))
            {
                if (!TryInt(t, "visit.weeklyFavorGained", 0, 20, out int value, out error))
                {
                    return false;
                }

                v.WeeklyFavorGained = value;
            }

            visit = v;
            return true;
        }

        private static bool TryReadReductionItemIds(JToken token, string path, out List<string> ids, out string error)
        {
            ids = null;
            error = null;
            if (token.Type != JTokenType.Array)
            {
                error = path + ": 必须是数组";
                return false;
            }

            var array = (JArray)token;
            var result = new List<string>(array.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < array.Count; i++)
            {
                string itemPath = path + "[" + i + "]";
                JToken item = array[i];
                if (item.Type != JTokenType.String)
                {
                    error = itemPath + ": 元素必须是非空字符串";
                    return false;
                }

                string value = (string)((JValue)item).Value;
                if (value == null || value.Trim().Length == 0)
                {
                    error = itemPath + ": 元素必须是非空字符串";
                    return false;
                }

                if (!seen.Add(value))
                {
                    error = itemPath + ": 重复的物品 ID \"" + value + "\"（同次来访同一物品 ID 最多计一次）";
                    return false;
                }

                result.Add(value);
            }

            ids = result;
            return true;
        }

        private static bool TryReadStashDeliveries(JToken token, out List<StashDelivery> list, out string error)
        {
            list = null;
            error = null;
            if (token.Type != JTokenType.Array)
            {
                error = "stashDeliveries: 必须是数组";
                return false;
            }

            var array = (JArray)token;
            var result = new List<StashDelivery>(array.Count);
            for (int i = 0; i < array.Count; i++)
            {
                string path = "stashDeliveries[" + i + "]";
                JToken item = array[i];
                if (item.Type != JTokenType.Object)
                {
                    error = path + ": 必须是对象";
                    return false;
                }

                var obj = (JObject)item;
                if (!CheckNoUnknown(obj, path, StashDeliveryFields, out error))
                {
                    return false;
                }

                var delivery = new StashDelivery();
                if (TryGetProperty(obj, "kind", out JToken t))
                {
                    if (!TryEnumString(t, path + ".kind", StashKindValues, out string kind, out error))
                    {
                        return false;
                    }

                    delivery.Kind = kind;
                }
                else
                {
                    error = path + ".kind: 缺失时默认空字符串不在合法取值（L3 / L5）内";
                    return false;
                }

                if (TryGetProperty(obj, "deliverDay", out t))
                {
                    if (!TryInt(t, path + ".deliverDay", 0, int.MaxValue, out int deliverDay, out error))
                    {
                        return false;
                    }

                    delivery.DeliverDay = deliverDay;
                }

                if (TryGetProperty(obj, "poolVersion", out t))
                {
                    if (!TryAnyInt(t, path + ".poolVersion", out int poolVersion, out error))
                    {
                        return false;
                    }

                    delivery.PoolVersion = poolVersion;
                }

                if (TryGetProperty(obj, "seed", out t))
                {
                    if (!TryAnyInt(t, path + ".seed", out int seed, out error))
                    {
                        return false;
                    }

                    delivery.Seed = seed;
                }

                result.Add(delivery);
            }

            list = result;
            return true;
        }

        private static bool TryReadInspection(JToken token, out InspectionState inspection, out string error)
        {
            inspection = null;
            error = null;
            if (token.Type == JTokenType.Null)
            {
                return true;
            }

            if (token.Type != JTokenType.Object)
            {
                error = "inspection: 必须是对象或 null";
                return false;
            }

            var obj = (JObject)token;
            if (!CheckNoUnknown(obj, "inspection", InspectionFields, out error))
            {
                return false;
            }

            var result = new InspectionState();
            if (TryGetProperty(obj, "triggeredDay", out JToken t))
            {
                if (!TryInt(t, "inspection.triggeredDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                result.TriggeredDay = v;
            }

            if (TryGetProperty(obj, "paperDay", out t))
            {
                if (!TryInt(t, "inspection.paperDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                result.PaperDay = v;
            }

            if (TryGetProperty(obj, "auditorDay", out t))
            {
                if (!TryInt(t, "inspection.auditorDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                result.AuditorDay = v;
            }

            if (TryGetProperty(obj, "status", out t))
            {
                if (!TryEnumString(t, "inspection.status", InspectionStatusValues, out string v, out error))
                {
                    return false;
                }

                result.Status = v;
            }

            if (TryGetProperty(obj, "result", out t))
            {
                if (!TryEnumString(t, "inspection.result", InspectionResultValues, out string v, out error))
                {
                    return false;
                }

                result.Result = v;
            }

            if (TryGetProperty(obj, "bountyPaid", out t))
            {
                if (!TryBool(t, "inspection.bountyPaid", out bool v, out error))
                {
                    return false;
                }

                result.BountyPaid = v;
            }

            inspection = result;
            return true;
        }

        private static bool TryReadRoutineReview(JToken token, out RoutineReviewState review, out string error)
        {
            review = null;
            error = null;
            if (token.Type == JTokenType.Null)
            {
                return true;
            }

            if (token.Type != JTokenType.Object)
            {
                error = "routineReview: 必须是对象或 null";
                return false;
            }

            var obj = (JObject)token;
            if (!CheckNoUnknown(obj, "routineReview", RoutineReviewFields, out error))
            {
                return false;
            }

            var result = new RoutineReviewState();
            if (TryGetProperty(obj, "scheduledDay", out JToken t))
            {
                if (!TryInt(t, "routineReview.scheduledDay", 0, int.MaxValue, out int v, out error))
                {
                    return false;
                }

                result.ScheduledDay = v;
            }

            if (TryGetProperty(obj, "done", out t))
            {
                if (!TryBool(t, "routineReview.done", out bool v, out error))
                {
                    return false;
                }

                result.Done = v;
            }

            if (TryGetProperty(obj, "result", out t))
            {
                if (!TryEnumString(t, "routineReview.result", RoutineReviewResultValues, out string v, out error))
                {
                    return false;
                }

                result.Result = v;
            }

            if (TryGetProperty(obj, "applied", out t))
            {
                if (!TryBool(t, "routineReview.applied", out bool v, out error))
                {
                    return false;
                }

                result.Applied = v;
            }

            review = result;
            return true;
        }

        private static bool TryReadReviewFlags(JToken token, out ReviewFlags flags, out string error)
        {
            flags = null;
            error = null;
            if (token.Type == JTokenType.Null)
            {
                return true;
            }

            if (token.Type != JTokenType.Object)
            {
                error = "reviewFlags: 必须是对象或 null";
                return false;
            }

            var obj = (JObject)token;
            if (!CheckNoUnknown(obj, "reviewFlags", ReviewFlagsFields, out error))
            {
                return false;
            }

            var result = new ReviewFlags();
            if (TryGetProperty(obj, "lunReviewGood", out JToken t))
            {
                if (!TryBool(t, "reviewFlags.lunReviewGood", out bool v, out error))
                {
                    return false;
                }

                result.LunReviewGood = v;
            }

            if (TryGetProperty(obj, "lunReviewWarn", out t))
            {
                if (!TryBool(t, "reviewFlags.lunReviewWarn", out bool v, out error))
                {
                    return false;
                }

                result.LunReviewWarn = v;
            }

            if (TryGetProperty(obj, "lunReviewedAtRank", out t))
            {
                if (!TryInt(t, "reviewFlags.lunReviewedAtRank", 0, 5, out int v, out error))
                {
                    return false;
                }

                result.LunReviewedAtRank = v;
            }

            flags = result;
            return true;
        }

        // ───────────────────────── 基础校验工具 ─────────────────────────

        private static bool TryGetProperty(JObject obj, string name, out JToken token)
        {
            foreach (JProperty property in obj.Properties())
            {
                if (string.Equals(property.Name, name, StringComparison.Ordinal))
                {
                    token = property.Value;
                    return true;
                }
            }

            token = null;
            return false;
        }

        private static bool CheckNoUnknown(JObject obj, string path, HashSet<string> allowed, out string error)
        {
            error = null;
            foreach (JProperty property in obj.Properties())
            {
                if (!allowed.Contains(property.Name))
                {
                    error = path + ": 未知字段 \"" + property.Name + "\"";
                    return false;
                }
            }

            return true;
        }

        private static bool TryInt(JToken token, string path, int min, int max, out int value, out string error)
        {
            value = 0;
            error = null;
            if (token == null || token.Type != JTokenType.Integer)
            {
                error = path + ": 必须是整数";
                return false;
            }

            object raw = ((JValue)token).Value;
            if (raw is BigInteger big)
            {
                if (big < min || big > max)
                {
                    error = path + ": 数值超出范围（" + RangeText(min, max) + "）";
                    return false;
                }

                value = (int)big;
                return true;
            }

            long l;
            try
            {
                l = Convert.ToInt64(raw, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                error = path + ": 必须是整数";
                return false;
            }

            if (l < min || l > max)
            {
                error = path + ": 数值超出范围（" + RangeText(min, max) + "）";
                return false;
            }

            value = (int)l;
            return true;
        }

        private static bool TryAnyInt(JToken token, string path, out int value, out string error)
        {
            return TryInt(token, path, int.MinValue, int.MaxValue, out value, out error);
        }

        private static string RangeText(int min, int max)
        {
            if (min == int.MinValue && max == int.MaxValue)
            {
                return "int 范围";
            }

            if (min == 0 && max == int.MaxValue)
            {
                return "≥0";
            }

            return min + "–" + max;
        }

        private static bool TryExposure(JToken token, string path, out double value, out string error)
        {
            value = 0;
            if (!TryDouble(token, path, out double d, out error))
            {
                return false;
            }

            if (d < 0.0 || d > 30.0)
            {
                error = path + ": 数值超出范围（0–30）";
                return false;
            }

            double steps = d / LunRules.ExposureStep;
            if (steps != Math.Truncate(steps))
            {
                error = path + ": 必须是 0.25 的整数倍";
                return false;
            }

            value = d;
            return true;
        }

        private static bool TryDouble(JToken token, string path, out double value, out string error)
        {
            value = 0;
            error = null;
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float))
            {
                error = path + ": 必须是数值";
                return false;
            }

            double d;
            try
            {
                d = Convert.ToDouble(((JValue)token).Value, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                error = path + ": 必须是数值";
                return false;
            }

            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                error = path + ": 数值必须有限";
                return false;
            }

            value = d;
            return true;
        }

        private static bool TryBool(JToken token, string path, out bool value, out string error)
        {
            value = false;
            error = null;
            if (token == null || token.Type != JTokenType.Boolean)
            {
                error = path + ": 必须是布尔值（true / false）";
                return false;
            }

            value = (bool)((JValue)token).Value;
            return true;
        }

        private static bool TryString(JToken token, string path, out string value, out string error)
        {
            value = null;
            error = null;
            if (token == null || token.Type != JTokenType.String)
            {
                error = path + ": 必须是字符串";
                return false;
            }

            value = (string)((JValue)token).Value;
            return true;
        }

        private static bool TryEnumString(JToken token, string path, string[] allowed, out string value, out string error)
        {
            if (!TryString(token, path, out value, out error))
            {
                return false;
            }

            for (int i = 0; i < allowed.Length; i++)
            {
                if (string.Equals(allowed[i], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            var builder = new StringBuilder();
            for (int i = 0; i < allowed.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(" / ");
                }

                builder.Append(allowed[i].Length == 0 ? "\"\"" : allowed[i]);
            }

            error = path + ": 非法取值 \"" + value + "\"（允许：" + builder + "）";
            value = null;
            return false;
        }

        // ───────────────────────── 严格 JSON 文本扫描（第一层） ─────────────────────────

        /// <summary>
        /// 严格 RFC 8259 文法扫描：只做验证、不建树、不修改原文。
        /// 拒绝注释、尾随逗号、单引号/无引号属性名、NaN/Infinity、前导零/加号、未转义控制字符、
        /// 同对象重复成员名（解码后按 Ordinal 比较）、根值后任何非空白、超过 MaxJsonDepth 的嵌套。
        /// </summary>
        private sealed class StrictJsonText
        {
            private readonly string _text;
            private int _pos;
            private string _error;

            public StrictJsonText(string text)
            {
                _text = text;
                _pos = 0;
            }

            public bool Validate(out string error)
            {
                SkipWhitespace();
                if (!ParseValue(0))
                {
                    error = _error;
                    return false;
                }

                SkipWhitespace();
                if (_pos != _text.Length)
                {
                    error = FailMessage("根值之后存在多余内容");
                    return false;
                }

                error = null;
                return true;
            }

            private bool Fail(string message)
            {
                if (_error == null)
                {
                    _error = "位置 " + _pos + ": " + message;
                }

                return false;
            }

            private string FailMessage(string message)
            {
                return "位置 " + _pos + ": " + message;
            }

            private void SkipWhitespace()
            {
                while (_pos < _text.Length)
                {
                    char c = _text[_pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    {
                        _pos++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            private bool ParseValue(int depth)
            {
                if (depth > MaxJsonDepth)
                {
                    return Fail("嵌套深度超过上限 " + MaxJsonDepth);
                }

                if (_pos >= _text.Length)
                {
                    return Fail("JSON 意外结束");
                }

                char c = _text[_pos];
                switch (c)
                {
                    case '{':
                        return ParseObject(depth);
                    case '[':
                        return ParseArray(depth);
                    case '"':
                        return ParseString(out _);
                    case 't':
                        return ParseLiteral("true");
                    case 'f':
                        return ParseLiteral("false");
                    case 'n':
                        return ParseLiteral("null");
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            return ParseNumber();
                        }

                        return Fail("意外的字符 '" + c + "'");
                }
            }

            private bool ParseObject(int depth)
            {
                _pos++;
                SkipWhitespace();
                if (_pos >= _text.Length)
                {
                    return Fail("对象未闭合");
                }

                if (_text[_pos] == '}')
                {
                    _pos++;
                    return true;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                while (true)
                {
                    if (_pos >= _text.Length)
                    {
                        return Fail("对象未闭合");
                    }

                    if (_text[_pos] != '"')
                    {
                        return Fail("对象成员名必须是双引号字符串");
                    }

                    if (!ParseString(out string key))
                    {
                        return false;
                    }

                    if (!seen.Add(key))
                    {
                        return Fail("对象成员名重复：\"" + key + "\"");
                    }

                    SkipWhitespace();
                    if (_pos >= _text.Length || _text[_pos] != ':')
                    {
                        return Fail("对象成员名后缺少 ':'");
                    }

                    _pos++;
                    SkipWhitespace();
                    if (!ParseValue(depth + 1))
                    {
                        return false;
                    }

                    SkipWhitespace();
                    if (_pos >= _text.Length)
                    {
                        return Fail("对象未闭合");
                    }

                    char c = _text[_pos];
                    if (c == ',')
                    {
                        _pos++;
                        SkipWhitespace();
                        if (_pos < _text.Length && _text[_pos] == '}')
                        {
                            return Fail("对象成员后出现多余的逗号");
                        }

                        continue;
                    }

                    if (c == '}')
                    {
                        _pos++;
                        return true;
                    }

                    return Fail("对象成员之间缺少 ',' 或 '}'");
                }
            }

            private bool ParseArray(int depth)
            {
                _pos++;
                SkipWhitespace();
                if (_pos >= _text.Length)
                {
                    return Fail("数组未闭合");
                }

                if (_text[_pos] == ']')
                {
                    _pos++;
                    return true;
                }

                while (true)
                {
                    if (!ParseValue(depth + 1))
                    {
                        return false;
                    }

                    SkipWhitespace();
                    if (_pos >= _text.Length)
                    {
                        return Fail("数组未闭合");
                    }

                    char c = _text[_pos];
                    if (c == ',')
                    {
                        _pos++;
                        SkipWhitespace();
                        if (_pos < _text.Length && _text[_pos] == ']')
                        {
                            return Fail("数组元素后出现多余的逗号");
                        }

                        continue;
                    }

                    if (c == ']')
                    {
                        _pos++;
                        return true;
                    }

                    return Fail("数组元素之间缺少 ',' 或 ']'");
                }
            }

            private bool ParseString(out string value)
            {
                value = null;
                if (_pos >= _text.Length || _text[_pos] != '"')
                {
                    return Fail("字符串必须以双引号开始");
                }

                _pos++;
                var builder = new StringBuilder();
                while (true)
                {
                    if (_pos >= _text.Length)
                    {
                        return Fail("字符串未闭合");
                    }

                    char c = _text[_pos++];
                    if (c == '"')
                    {
                        value = builder.ToString();
                        return true;
                    }

                    if (c == '\\')
                    {
                        if (_pos >= _text.Length)
                        {
                            return Fail("字符串转义不完整");
                        }

                        char esc = _text[_pos++];
                        switch (esc)
                        {
                            case '"':
                                builder.Append('"');
                                break;
                            case '\\':
                                builder.Append('\\');
                                break;
                            case '/':
                                builder.Append('/');
                                break;
                            case 'b':
                                builder.Append('\b');
                                break;
                            case 'f':
                                builder.Append('\f');
                                break;
                            case 'n':
                                builder.Append('\n');
                                break;
                            case 'r':
                                builder.Append('\r');
                                break;
                            case 't':
                                builder.Append('\t');
                                break;
                            case 'u':
                                if (_pos + 4 > _text.Length)
                                {
                                    return Fail("\\u 转义需要 4 位十六进制数字");
                                }

                                int code = 0;
                                for (int i = 0; i < 4; i++)
                                {
                                    int h = HexValue(_text[_pos + i]);
                                    if (h < 0)
                                    {
                                        return Fail("\\u 转义包含非十六进制字符");
                                    }

                                    code = (code << 4) | h;
                                }

                                _pos += 4;
                                builder.Append((char)code);
                                break;
                            default:
                                return Fail("非法转义字符 '\\" + esc + "'");
                        }

                        continue;
                    }

                    if (c < 0x20)
                    {
                        return Fail("字符串中存在未转义的控制字符");
                    }

                    builder.Append(c);
                }
            }

            private static int HexValue(char c)
            {
                if (c >= '0' && c <= '9')
                {
                    return c - '0';
                }

                if (c >= 'a' && c <= 'f')
                {
                    return c - 'a' + 10;
                }

                if (c >= 'A' && c <= 'F')
                {
                    return c - 'A' + 10;
                }

                return -1;
            }

            private bool ParseNumber()
            {
                if (_text[_pos] == '-')
                {
                    _pos++;
                    if (_pos >= _text.Length)
                    {
                        return Fail("数字不完整");
                    }
                }

                if (_text[_pos] < '0' || _text[_pos] > '9')
                {
                    return Fail("数字格式非法");
                }

                if (_text[_pos] == '0')
                {
                    _pos++;
                    if (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9')
                    {
                        return Fail("数字不能有前导零");
                    }
                }
                else
                {
                    while (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9')
                    {
                        _pos++;
                    }
                }

                if (_pos < _text.Length && _text[_pos] == '.')
                {
                    _pos++;
                    int fracStart = _pos;
                    while (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9')
                    {
                        _pos++;
                    }

                    if (_pos == fracStart)
                    {
                        return Fail("小数点后必须有数字");
                    }
                }

                if (_pos < _text.Length && (_text[_pos] == 'e' || _text[_pos] == 'E'))
                {
                    _pos++;
                    if (_pos < _text.Length && (_text[_pos] == '+' || _text[_pos] == '-'))
                    {
                        _pos++;
                    }

                    int expStart = _pos;
                    while (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9')
                    {
                        _pos++;
                    }

                    if (_pos == expStart)
                    {
                        return Fail("指数部分必须有数字");
                    }
                }

                if (_pos < _text.Length && !IsNumberTerminator(_text[_pos]))
                {
                    return Fail("数字后存在非法字符 '" + _text[_pos] + "'");
                }

                return true;
            }

            private static bool IsNumberTerminator(char c)
            {
                return c == ',' || c == '}' || c == ']' || c == ' ' || c == '\t' || c == '\r' || c == '\n';
            }

            private bool ParseLiteral(string literal)
            {
                if (_pos + literal.Length > _text.Length
                    || string.CompareOrdinal(_text, _pos, literal, 0, literal.Length) != 0)
                {
                    return Fail("非法字面量（仅允许 true / false / null）");
                }

                _pos += literal.Length;
                if (_pos < _text.Length)
                {
                    char c = _text[_pos];
                    if (!(c == ',' || c == '}' || c == ']' || c == ' ' || c == '\t' || c == '\r' || c == '\n'))
                    {
                        return Fail("字面量后存在非法字符 '" + c + "'");
                    }
                }

                return true;
            }
        }
    }
}
