using System;
using System.Collections.Generic;
using System.Globalization;
using PlotExpansion.Core;

namespace PlotExpansion
{
    /// <summary>
    /// 仅供 F9 测试分类“注入坏档并重新读取”使用的受控测试写入委托（由 Main 提供，经同一 ModHelperSaveBackend 写固定非法载荷）。
    /// </summary>
    internal delegate bool RawTestWriter(string rawText, out string error);

    /// <summary>
    /// M1-C 调试面板（M1 版）：四分类（状态 / 修改 / 存档 / 测试）。
    /// 所有按钮回调内部 try/catch；每次点击重新读取 CurrentToken 并经 <see cref="F9EntryToken"/> 入口校验；
    /// 状态读取/修改/保存/强制重置/重新读取全部经 <see cref="LunStateService"/> 公开方法，不直接访问后端或 PlayerStore.modData。
    /// 仅“注入坏档”经 Main 的测试写入委托写固定非法载荷，随后立即走服务正式读取/锁定路径。
    /// R5 门禁：强制重置与坏档注入默认拒绝；必须在“测试”分类显式启用测试模式（连续点击两次确认，仅内存、绑定当前会话令牌，
    /// 会话切换/重新读取/重置成功/停用后自动关闭），且服务/Main 在实际写入前还会各自再次校验门禁。
    /// 需连续点击两次确认的动作（强制重置 / Dirty 重新读取 / 注入坏档 / 启用测试模式）各自独立武装，共用 <see cref="F9ConfirmState"/>（15 秒窗口）。
    /// </summary>
    internal sealed class DebugPanel
    {
        private const string PanelId = "m1";
        private const string PanelTitle = "Plot Expansion · M3";
        private const string CategoryState = "状态";
        private const string CategoryEdit = "修改";
        private const string CategorySave = "存档";
        private const string CategoryTest = "测试";
        private const string FixedBadPayload = TestModeGate.ApprovedBadPayload;
        private const string ButtonEnableTestMode = "启用测试模式（仅测试副本，默认关闭；连续点击两次确认）";
        private const string ButtonDisableTestMode = "关闭测试模式（立即生效）";
        private const string ButtonForceReset = "强制重置本模组数据（连续点击两次确认）";
        private const string ButtonInjectBad = "注入坏档并重新读取（仅测试副本，需先启用测试模式；连续点击两次确认）";

        private readonly string modId;
        private readonly ModLog log;
        private readonly LunStateService service;
        private readonly RawTestWriter rawWriter;
        private readonly F9ConfirmState confirm = new F9ConfirmState();

        private readonly Action<bool, string> spawnLun;
        private readonly Action placeFood;
        internal DebugPanel(string modId, ModLog log, LunStateService service, RawTestWriter rawWriter,
            Action<bool, string> spawnLun = null, Action placeFood = null, Action<int> jump = null)
        {
            this.modId = modId;
            this.log = log;
            this.service = service;
            this.rawWriter = rawWriter;
            this.spawnLun = spawnLun;
            this.placeFood = placeFood;
            this.jump = jump;
        }

        /// <summary>
        /// 注册 M1 面板与全部按钮。面板注册返回 false 时只记 warning 并跳过全部按钮注册（避免按钮回退进官方 Special 列）；
        /// 面板注册成功后才逐个注册按钮。
        /// </summary>
        internal bool Register()
        {
            bool panelOk = ModHelper.AddDebugPanel(
                modId,
                PanelId,
                PanelTitle,
                new[] { CategoryState, CategoryEdit, CategorySave, CategoryTest });

            if (!panelOk)
            {
                log.Warning("F9 调试面板注册失败（AddDebugPanel 返回 false）；按设计不再注册任何按钮（避免按钮回退进官方 Special 列）。");
                return false;
            }

            // 状态
            ModHelper.AddDebugFunction(modId, CategoryState, "打印模组信息", Wrap("打印模组信息", PrintModInfo), tall: true);
            ModHelper.AddDebugFunction(modId, CategoryState, "打印当前日期", Wrap("打印当前日期", PrintCurrentDay));
            ModHelper.AddDebugFunction(modId, CategoryState, "打印服务状态与完整状态", Wrap("打印服务状态与完整状态", PrintServiceAndState), tall: true);

            // 修改
            ModHelper.AddDebugFunction(modId, CategoryEdit, "好感 +10", Wrap("好感 +10", () => EditFavor(10)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "好感 -10", Wrap("好感 -10", () => EditFavor(-10)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "成瘾 +1", Wrap("成瘾 +1", () => EditAddiction(1)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "成瘾 -1", Wrap("成瘾 -1", () => EditAddiction(-1)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "越界 +0.5", Wrap("越界 +0.5", () => EditExposure(0.5)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "越界 -1", Wrap("越界 -1", () => EditExposure(-1.0)));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "切换白线/灰线", Wrap("切换白线/灰线", ToggleLine));
            ModHelper.AddDebugFunction(modId, CategoryEdit, "推进一个晋升机会", Wrap("推进一个晋升机会", AdvanceOpportunity));

            // 存档
            ModHelper.AddDebugFunction(modId, CategorySave, "保存状态（写入当前存档对象内存）", Wrap("保存状态（写入当前存档对象内存）", SaveState));
            ModHelper.AddDebugFunction(modId, CategorySave, "从当前存档对象内存重新读取（不重读磁盘）", Wrap("从当前存档对象内存重新读取（不重读磁盘）", ReReadFromMemory));
            ModHelper.AddDebugFunction(modId, CategorySave, "打印存储原文与长度", Wrap("打印存储原文与长度", PrintRawAndLength));
            ModHelper.AddDebugFunction(modId, CategorySave, "强制重置本模组数据（需先启用测试模式；连续点击两次确认）", Wrap("强制重置本模组数据（需先启用测试模式；连续点击两次确认）", ForceReset), tall: true);

            // 测试
            ModHelper.AddDebugFunction(modId, CategoryTest, "写一条测试日志", Wrap("写一条测试日志", WriteTestLog));
            ModHelper.AddDebugFunction(modId, CategoryTest, "运行规则自检（纯函数，不改状态/不写存储）", Wrap("运行规则自检（纯函数，不改状态/不写存储）", RunRuleSelfCheck));
            ModHelper.AddDebugFunction(modId, CategoryTest, "旧会话令牌写入测试（预期被拒绝）", Wrap("旧会话令牌写入测试（预期被拒绝）", LegacyTokenWriteTest));
            ModHelper.AddDebugFunction(modId, CategoryTest, ButtonEnableTestMode, Wrap(ButtonEnableTestMode, EnableTestMode), tall: true);
            ModHelper.AddDebugFunction(modId, CategoryTest, ButtonDisableTestMode, Wrap(ButtonDisableTestMode, DisableTestMode));
#if M3_REPLAY
            if (jump != null) AddVisitor("仅新测试档 D1 模拟前三次成交并跳 D26", () => jump(-1));
#endif
            if (jump != null)
                foreach (int day in new[]{12,16,19,20,LunSchedule.ThirdDay,23,24,26,33})
                    AddVisitor("测试档早晨跳至 D" + day + "（跳过中间日程，伦优先）", () => jump(day));
            if (spawnLun != null)
            {
                AddVisitor("生成测试伦（三选项）", () => spawnLun(true, LunLines.White));
                AddVisitor("生成测试伦（D26 白线 0级）", () => spawnLun(false, LunLines.White));
                AddVisitor("生成测试伦（D26 灰线 0级）", () => spawnLun(false, LunLines.Grey));
                if (placeFood != null) AddVisitor("测试伦：放一件测试食品", placeFood);
            }
            ModHelper.AddDebugFunction(modId, CategoryTest, ButtonInjectBad, Wrap(ButtonInjectBad, InjectBadAndReread), tall: true);

            return true;
        }

        /// <summary>移除本模组的所有按钮与面板（官方接口一并清理）。</summary>
        internal void Unregister()
        {
            confirm.Cancel();
            int removed = ModHelper.RemoveDebugFunctions(modId);
            log.Log("已移除 F9 调试面板与按钮，共 " + removed + " 项。");
        }

        // ───────────────────────── 通用入口 / 包装 ─────────────────────────

        /// <summary>统一回调包装：任何按钮回调异常均捕获并记 Error；异常时保守解除确认武装。</summary>
        private void AddVisitor(string name, Action action)
        {
            ModHelper.AddDebugFunction(modId, CategoryTest, name, Wrap(name, () =>
            {
                confirm.Cancel();
                if (!TryEntry(name, out var token)) return;
                if (!service.IsTestModeEnabled(token))
                {
                    log.Warning("生成测试伦需先启用本会话测试模式");
                    return;
                }
                action();
            }));
        }

        private readonly Action<int> jump;
        private Action Wrap(string buttonName, Action body)
        {
            return () =>
            {
                try
                {
                    body();
                }
                catch (Exception ex)
                {
                    confirm.Cancel();
                    log.Error("F9 按钮「" + buttonName + "」异常（已捕获）：" + ex.Message);
                }
            };
        }

        /// <summary>
        /// 先排除无会话，再处理新游戏编号生成。打印、确认和实际操作使用同一份入口令牌。
        /// </summary>
        private bool TryEntry(string buttonName, out SaveSessionToken token)
        {
            token = null;
            bool active = service != null && service.IsActive;
            SaveSessionToken current = active ? service.CurrentToken : null;
            string error;
            if (!F9EntryToken.TryResolveEntryToken(active, current, out var observed, out error))
            {
                log.Warning("F9 按钮「" + buttonName + "」已拒绝：" + error + "（未调用服务、未写存储、未武装确认）");
                return false;
            }

            if (!service.TryBeginPanelAction(observed, out token))
            {
                confirm.Cancel();
                service.DisableTestMode();
                log.Warning("F9 按钮「" + buttonName + "」已拒绝：存档对象不可用或会话已变化，已取消确认并关闭测试模式，未执行操作。");
                return false;
            }

            return true;
        }

        private static string DescribeToken(SaveSessionToken token)
        {
            return token == null ? "null" : token.ToString();
        }

        private static string Fmt(double value)
        {
            return value.ToString("0.0##", CultureInfo.InvariantCulture);
        }

        private static string DisplayLine(string line)
        {
            if (line == null)
            {
                return "<null>";
            }

            if (line.Length == 0)
            {
                return "（未定线）";
            }

            return line;
        }

        private static string DisplayString(string text)
        {
            if (text == null)
            {
                return "<null>";
            }

            return text.Length == 0 ? "\"\"（空串）" : text;
        }

        // ───────────────────────── 状态分类 ─────────────────────────

        private void PrintModInfo()
        {
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry("打印模组信息", out token))
            {
                return;
            }

            ModManifest manifest = Main.Instance != null ? Main.Instance.Manifest : null;
            log.Log("===== 模组信息（M1-C 调试面板） =====");
            log.Log("模组 ID：" + (manifest != null ? manifest.ID : "(未知)"));
            log.Log("模组名称：" + (manifest != null ? manifest.Name : "(未知)"));
            log.Log("模组版本：" + (manifest != null ? manifest.ModVersion : "(未知)"));
            log.Log("游戏版本：" + ModHelper.GetGameVersion());
            log.Log("当前阶段：M1-C 调试面板（M1-B 状态服务已接入，强制重置与 Dirty 重新读取确认已实现；M1-C 尚未验收、尚未实机验证）。");
            log.Log("测试模式：默认关闭（仅内存、不持久化）；强制重置与坏档注入必须先在本“测试”分类连续点击两次“启用测试模式”，且仅限独立测试存档副本。");
            log.Log("自动保存：未启用（不订阅夜切钩子）。");
            log.Log("====================================");
        }

        private void PrintCurrentDay()
        {
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry("打印当前日期", out token))
            {
                return;
            }

            int day = StoreStation.GetDayCounter();
            if (day <= 0)
            {
                log.Log("当前没有进行中的存档天数（dayCounter=" + day + "）；请进入存档后再按此按钮。");
                return;
            }

            log.Log("当前游戏天数：D" + day + "（只读，不修改任何状态）");
        }

        private void PrintServiceAndState()
        {
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry("打印服务状态与完整状态", out token))
            {
                return;
            }

            log.Log("===== F9 服务状态 =====");
            log.Log("IsActive=" + service.IsActive + "；Status=" + service.Status + "；IsDirty=" + service.IsDirty);
            log.Log("RawText=" + (service.RawText == null ? "null" : "长度 " + service.RawText.Length)
                + "；RawTextPresence=" + service.RawTextPresence);
            log.Log("LoadError=" + (service.LoadError ?? "<none>") + "；CurrentToken=" + DescribeToken(token));
            log.Log("测试模式已启用（当前令牌/会话绑定有效）=" + service.IsTestModeEnabled(token)
                + "（默认关闭；强制重置与坏档注入仅在启用且会话绑定一致时允许，写入前服务/Main 再次校验）");

            LunState copy;
            string error;
            if (!service.TryCopyState(token, out copy, out error) || copy == null)
            {
                if (service.Status == LunStateLoadStatus.BadLocked)
                {
                    log.Warning("完整状态不可读：坏档锁定（原文与 LoadError 已保留，禁止读取/修改/保存；仅允许连续点击两次“强制重置本模组数据”）。原因：" + error);
                }
                else
                {
                    log.Warning("完整状态不可读（状态尚未加载或无有效会话令牌）：" + error);
                }

                log.Log("========================");
                return;
            }

            log.Log("===== 完整状态（TryCopyState 独立副本） =====");
            log.Log("schema=" + copy.Schema + "；phase=" + copy.Phase + "；line=" + DisplayLine(copy.Line)
                + "；favor=" + copy.Favor + "；addiction=" + copy.Addiction + "；exposure=" + Fmt(copy.Exposure));
            log.Log("frozenUntilDay=" + copy.FrozenUntilDay + "；lastExposureTickDay=" + copy.LastExposureTickDay
                + "；rank=" + copy.Rank + "；lastVisitDay=" + copy.LastVisitDay);
            log.Log("pendingAddictionDelta=" + copy.PendingAddictionDelta
                + "；pendingAddictionReduction=" + copy.PendingAddictionReduction
                + "；thanksPending=" + copy.ThanksPending
                + "；lowPotencyFeedbackPending=" + copy.LowPotencyFeedbackPending);
            log.Log("inspectionReplaceArmed=" + copy.InspectionReplaceArmed
                + "；evidenceRemoveDay=" + copy.EvidenceRemoveDay
                + "；contrabandTotal=" + copy.ContrabandTotal
                + "；patrolOpp7=" + copy.PatrolOpp7
                + "；deathPending=" + copy.DeathPending
                + "；lunDead=" + copy.LunDead);

            if (copy.Opps == null)
            {
                log.Log("opps=null");
            }
            else
            {
                string oppSummary = "";
                for (int i = 0; i < copy.Opps.Length; i++)
                {
                    Opportunity opp = copy.Opps[i];
                    if (i > 0)
                    {
                        oppSummary += " | ";
                    }

                    oppSummary += "#" + (i + 1) + "=" + (opp == null ? "<null>" : opp.State + "/day=" + opp.Day);
                }

                log.Log("opps(" + copy.Opps.Length + ")：" + oppSummary);
            }

            log.Log("pendingReport=" + (copy.PendingReport == null
                ? "null"
                : "{oppId=" + copy.PendingReport.OppId + ", weekday=" + copy.PendingReport.Weekday + "}"));
            if (copy.Visit == null)
            {
                log.Log("visit=null");
            }
            else
            {
                VisitSnapshot v = copy.Visit;
                log.Log("visit={day=" + v.Day + ", kind=" + DisplayString(v.Kind) + ", phase=" + DisplayString(v.Phase)
                    + ", rankAtArrival=" + v.RankAtArrival + ", tierAtArrival=" + v.TierAtArrival
                    + ", favorAtArrival=" + v.FavorAtArrival + ", serviceUsed=" + v.ServiceUsed
                    + ", contrabandUsed=" + v.ContrabandUsed + ", purchaseAddiction=" + v.PurchaseAddiction
                    + ", contrabandAddiction=" + v.ContrabandAddiction + ", overturnAddiction=" + v.OverturnAddiction
                    + ", reductionItemIds=[" + (v.ReductionItemIds == null ? "<null>" : string.Join(",", v.ReductionItemIds)) + "]"
                    + ", weeklyFavorGained=" + v.WeeklyFavorGained + "}");
            }

            if (copy.StashDeliveries == null)
            {
                log.Log("stashDeliveries=null");
            }
            else
            {
                string stashSummary = "";
                for (int i = 0; i < copy.StashDeliveries.Count; i++)
                {
                    StashDelivery d = copy.StashDeliveries[i];
                    if (i > 0)
                    {
                        stashSummary += " | ";
                    }

                    stashSummary += d == null
                        ? "<null>"
                        : "{kind=" + d.Kind + ", deliverDay=" + d.DeliverDay + ", poolVersion=" + d.PoolVersion + ", seed=" + d.Seed + "}";
                }

                log.Log("stashDeliveries(" + copy.StashDeliveries.Count + ")：" + stashSummary);
            }

            log.Log("inspection=" + (copy.Inspection == null
                ? "null"
                : "{triggeredDay=" + copy.Inspection.TriggeredDay + ", paperDay=" + copy.Inspection.PaperDay
                    + ", auditorDay=" + copy.Inspection.AuditorDay + ", status=" + copy.Inspection.Status
                    + ", result=" + DisplayString(copy.Inspection.Result) + ", bountyPaid=" + copy.Inspection.BountyPaid + "}"));
            log.Log("routineReview=" + (copy.RoutineReview == null
                ? "null"
                : "{scheduledDay=" + copy.RoutineReview.ScheduledDay + ", done=" + copy.RoutineReview.Done
                    + ", result=" + DisplayString(copy.RoutineReview.Result) + ", applied=" + copy.RoutineReview.Applied + "}"));
            log.Log("reviewFlags=" + (copy.ReviewFlags == null
                ? "null"
                : "{lunReviewGood=" + copy.ReviewFlags.LunReviewGood + ", lunReviewWarn=" + copy.ReviewFlags.LunReviewWarn
                    + ", lunReviewedAtRank=" + copy.ReviewFlags.LunReviewedAtRank + "}"));

            int tier = LunRules.GetAddictionTier(copy.Line, copy.Addiction);
            double rate = LunRules.GetDailyExposureRate(tier);
            double expected = LunRules.ExpectedExposure(copy);
            int calculatedRank = LunRules.CalculateRank(copy);
            bool inspectionTriggered = LunRules.IsInspectionTriggered(copy);
            log.Log("派生值：addictionTier=" + tier + "；dailyExposureRate=" + Fmt(rate)
                + "；E(ExpectedExposure)=" + Fmt(expected)
                + "；rank(CalculateRank)=" + calculatedRank
                + "；isInspectionTriggered=" + inspectionTriggered);
            log.Log("========================");
        }

        // ───────────────────────── 修改分类 ─────────────────────────

        private void EditFavor(int delta)
        {
            confirm.Cancel();
            string buttonName = delta > 0 ? "好感 +10" : "好感 -10";
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            int oldValue = 0;
            int newValue = 0;
            string error;
            bool ok = service.TryMutate(token, s =>
            {
                oldValue = s.Favor;
                newValue = LunRules.ApplyFavorDelta(s.Favor, delta);
                s.Favor = newValue;
            }, out error);
            if (!ok)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 修改成功（" + buttonName + "，仅内存，Dirty=true，未写存储）：好感 " + oldValue + "→" + newValue
                + (oldValue == newValue ? "（夹取后未变化；TryMutate 仍置 Dirty=true）" : ""));
        }

        private void EditAddiction(int delta)
        {
            confirm.Cancel();
            string buttonName = delta > 0 ? "成瘾 +1" : "成瘾 -1";
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            int oldValue = 0;
            int newValue = 0;
            string error;
            bool ok = service.TryMutate(token, s =>
            {
                oldValue = s.Addiction;
                int next = oldValue + delta;
                if (next < LunRules.AddictionMin)
                {
                    next = LunRules.AddictionMin;
                }
                else if (next > LunRules.AddictionMax)
                {
                    next = LunRules.AddictionMax;
                }

                newValue = next;
                s.Addiction = newValue;
            }, out error);
            if (!ok)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 修改成功（" + buttonName + "，仅内存，Dirty=true，未写存储）：成瘾 " + oldValue + "→" + newValue
                + (oldValue == newValue ? "（夹取后未变化；TryMutate 仍置 Dirty=true）" : ""));
        }

        private void EditExposure(double delta)
        {
            confirm.Cancel();
            string buttonName = delta > 0 ? "越界 +0.5" : "越界 -1";
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            double oldValue = 0.0;
            double newValue = 0.0;
            string error;
            bool ok = service.TryMutate(token, s =>
            {
                oldValue = s.Exposure;
                newValue = LunRules.AddExposure(s.Exposure, delta);
                s.Exposure = newValue;
            }, out error);
            if (!ok)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 修改成功（" + buttonName + "，仅内存，Dirty=true，未写存储）：越界 " + Fmt(oldValue) + "→" + Fmt(newValue)
                + (Math.Abs(oldValue - newValue) < 0.0000001 ? "（夹取/取整后未变化；TryMutate 仍置 Dirty=true）" : ""));
        }

        private void ToggleLine()
        {
            const string buttonName = "切换白线/灰线";
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            string oldLine = null;
            string newLine = null;
            string error;
            bool ok = service.TryMutate(token, s =>
            {
                oldLine = s.Line;
                newLine = string.Equals(s.Line, LunLines.White, StringComparison.Ordinal) ? LunLines.Grey : LunLines.White;
                s.Line = newLine;
            }, out error);
            if (!ok)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 修改成功（" + buttonName + "，仅内存，Dirty=true，未写存储）：分线 " + DisplayLine(oldLine) + "→" + DisplayLine(newLine)
                + "（不修改成瘾值）");
        }

        private void AdvanceOpportunity()
        {
            const string buttonName = "推进一个晋升机会";
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            LunState snapshot;
            string copyErr;
            if (!service.TryCopyState(token, out snapshot, out copyErr) || snapshot == null)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：无法读取当前状态（" + copyErr + "）；未改动状态/Dirty/存储");
                return;
            }

            int oppId = 0;
            string stateBefore = null;
            int dayBefore = 0;
            Opportunity[] opps = snapshot.Opps;
            if (opps != null)
            {
                int limit = Math.Min(opps.Length, LunRules.AdvancementOpportunityCount);
                for (int i = 0; i < limit; i++)
                {
                    Opportunity opp = opps[i];
                    if (opp == null)
                    {
                        continue;
                    }

                    if (string.Equals(opp.State, OpportunityStates.Locked, StringComparison.Ordinal)
                        || string.Equals(opp.State, OpportunityStates.Open, StringComparison.Ordinal))
                    {
                        oppId = i + 1;
                        stateBefore = opp.State;
                        dayBefore = opp.Day;
                        break;
                    }
                }
            }

            if (oppId == 0)
            {
                log.Log("F9 修改未执行（" + buttonName + "）：没有可推进的机会（1..6 均为 done 或不可推进状态）；未调用 TryMutate、未改动状态/Dirty/存储。");
                return;
            }

            int day;
            try
            {
                day = StoreStation.GetDayCounter();
            }
            catch (Exception ex)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "）：读取当前天数失败（" + ex.Message + "）；未改动状态/Dirty/存储");
                return;
            }

            int oppIdLocal = oppId;
            int dayLocal = day;
            string newState = null;
            int newDay = 0;
            int favorBefore = 0;
            int favorAfter = 0;
            int rankBefore = 0;
            int rankAfter = 0;
            string error;
            bool ok = service.TryMutate(token, s =>
            {
                favorBefore = s.Favor;
                rankBefore = LunRules.CalculateRank(s);
                Opportunity opp = s.Opps[oppIdLocal - 1];
                if (opp == null)
                {
                    throw new InvalidOperationException("机会 " + oppIdLocal + " 为空");
                }

                if (string.Equals(opp.State, OpportunityStates.Locked, StringComparison.Ordinal))
                {
                    opp.State = OpportunityStates.Open;
                }
                else if (string.Equals(opp.State, OpportunityStates.Open, StringComparison.Ordinal))
                {
                    if (!LunRules.CompleteOpportunity(s, oppIdLocal, dayLocal))
                    {
                        throw new InvalidOperationException("CompleteOpportunity 返回 false（机会 " + oppIdLocal + "）");
                    }
                }
                else
                {
                    throw new InvalidOperationException("机会 " + oppIdLocal + " 状态不可推进：" + opp.State);
                }

                newState = opp.State;
                newDay = opp.Day;
                favorAfter = s.Favor;
                rankAfter = s.Rank;
            }, out error);
            if (!ok)
            {
                log.Warning("F9 修改被拒绝（" + buttonName + "，机会 #" + oppIdLocal + "）：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 修改成功（" + buttonName + "，机会 #" + oppIdLocal + "，仅内存，Dirty=true，未写存储）：状态 "
                + stateBefore + "→" + newState + "；day " + dayBefore + "→" + newDay
                + "；好感 " + favorBefore + "→" + favorAfter + "；rank " + rankBefore + "→" + rankAfter);
        }

        // ───────────────────────── 存档分类 ─────────────────────────

        private void SaveState()
        {
            const string buttonName = "保存状态（写入当前存档对象内存）";
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            string error;
            bool ok = service.TrySave(token, out error);
            if (!ok)
            {
                log.Warning("F9 保存失败：" + error + "；未改动状态/Dirty/存储");
                return;
            }

            log.Log("F9 保存成功：已写入当前存档对象（内存 modData），待游戏保存流程落盘；未验证磁盘持久化。"
                + "若要让改动写入磁盘，请在游戏内执行保存（ESC 菜单保存/保存热键）或结束一天。"
                + "RawText 长度=" + (service.RawText == null ? 0 : service.RawText.Length)
                + "；RawTextPresence=" + service.RawTextPresence + "；IsDirty=" + service.IsDirty);
        }

        private void ReReadFromMemory()
        {
            const string buttonName = "从当前存档对象内存重新读取（不重读磁盘）";
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                confirm.Cancel();
                return;
            }

            if (!service.IsDirty)
            {
                // Dirty=false：直接读取，不要求确认；同时解除其他已武装动作。
                confirm.Cancel();
                ExecuteReRead(token, false);
                return;
            }

            // Dirty=true：必须同一按钮限时两次点击确认。
            if (!confirm.IsArmed)
            {
                if (service.Status != LunStateLoadStatus.Loaded)
                {
                    log.Warning("F9 按钮「" + buttonName + "」已拒绝：当前状态为 " + service.Status + " 且存在未保存标记，无法重新读取；未执行读取、未改动状态/Dirty/存储。");
                    return;
                }

                if (TryArmReRead(token))
                {
                    LogReReadArmWarning(buttonName);
                }

                return;
            }

            if (confirm.ArmedAction != F9ConfirmAction.ReRead)
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已取消其他动作的旧确认；本次未执行，请重新连续点击两次。");
                return;
            }

            SaveSessionToken confirmedToken;
            string confirmErr;
            bool confirmed = confirm.TryConfirm(
                F9ConfirmAction.ReRead,
                DateTime.UtcNow,
                token,
                t => service.IsTokenCurrent(t),
                out confirmedToken,
                out confirmErr);
            if (!confirmed)
            {
                log.Warning("F9 按钮「" + buttonName + "」的确认已失效（" + confirmErr + "），本次未执行；将按新的第一次点击处理。");
                if (service.IsDirty && service.Status == LunStateLoadStatus.Loaded && TryArmReRead(token))
                {
                    LogReReadArmWarning(buttonName);
                }

                return;
            }

            // 第二次点击前状态前置复核（确认通过后若前提已变化，不执行、不自动改走直接读取）
            if (!service.IsDirty || service.Status != LunStateLoadStatus.Loaded)
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：当前已无未保存修改或状态不再是 Loaded（IsDirty=" + service.IsDirty
                    + "，Status=" + service.Status + "）；本次未执行读取、未改动状态/Dirty/存储。若已无未保存修改，请重新点击以直接读取。");
                return;
            }

            ExecuteReRead(confirmedToken, true);
        }

        private bool TryArmReRead(SaveSessionToken token)
        {
            string armErr;
            if (!confirm.TryArm(F9ConfirmAction.ReRead, token, DateTime.UtcNow, out armErr))
            {
                log.Warning("F9 按钮「从当前存档对象内存重新读取（不重读磁盘）」无法进入确认状态：" + armErr);
                return false;
            }

            return true;
        }

        private void LogReReadArmWarning(string buttonName)
        {
            log.Warning("【确认】" + buttonName + "：当前有未保存修改（Dirty=true）；" + F9ConfirmState.ConfirmWindowSeconds
                + " 秒内再次点击同一按钮将放弃这些未保存修改，并从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）。"
                + "点击其他按钮、超时、令牌失效、切换存档、新游戏、重新加载或停用均会取消确认。本次点击未执行读取、未改动状态/Dirty/存储。");
        }

        private void ExecuteReRead(SaveSessionToken tokenBefore, bool fromDirtyConfirm)
        {
            string oldTokenText = DescribeToken(tokenBefore);
            // OnGameLoadedNormal() 为无参方法（不接收令牌）；面板在调用前已完成入口令牌与确认校验。
            service.OnGameLoadedNormal();
            SaveSessionToken newToken = service.CurrentToken;

            string stateSummary;
            if (service.Status == LunStateLoadStatus.BadLocked)
            {
                stateSummary = "状态=BadLocked（内存 modData 中的状态内容非法或读取异常；原文已保留；禁止修改/保存）";
            }
            else if (service.Status == LunStateLoadStatus.Loaded)
            {
                stateSummary = "状态=Loaded；IsDirty=" + service.IsDirty;
            }
            else
            {
                stateSummary = "状态=" + service.Status;
            }

            log.Log("F9 重新读取完成（" + (fromDirtyConfirm ? "已按限时两次点击确认放弃未保存修改" : "Dirty=false 直接读取")
                + "）：仅从当前存档对象内存 modData 重新读取（不读取磁盘 .es3）；旧令牌已失效，新令牌已签发；未写入存储。"
                + "旧令牌=" + oldTokenText + "；新令牌=" + DescribeToken(newToken) + "；" + stateSummary
                + "；RawTextPresence=" + service.RawTextPresence
                + "；RawText=" + (service.RawText == null ? "null" : "长度 " + service.RawText.Length));
        }

        private void PrintRawAndLength()
        {
            const string buttonName = "打印存储原文与长度";
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            LunRawTextPresence presence = service.RawTextPresence;
            string raw = service.RawText;
            string prefix = service.Status == LunStateLoadStatus.BadLocked
                ? "存储原文信息（坏档锁定保留的原始存储文本；"
                : "存储原文信息（";

            if (presence == LunRawTextPresence.Unknown)
            {
                log.Log(prefix + "RawTextPresence=Unknown）：尚未成功读取：原始内容未知（如读档读取异常/未完成读取）；RawText=null 不代表键不存在或值为 null。");
                return;
            }

            if (presence == LunRawTextPresence.KeyAbsent)
            {
                log.Log(prefix + "RawTextPresence=KeyAbsent）：已确认状态键不存在（RawText=null）；未写入任何数据。");
                return;
            }

            if (presence == LunRawTextPresence.ValueNull)
            {
                log.Log(prefix + "RawTextPresence=ValueNull）：键存在且成功读取为 null（非读取失败、非键不存在）。");
                return;
            }

            if (presence == LunRawTextPresence.ValueString)
            {
                if (raw == null)
                {
                    log.Warning(prefix + "RawTextPresence=ValueString）：内部不变量异常（标记为具体字符串但 RawText=null）。");
                    return;
                }

                log.Log(prefix + "RawTextPresence=ValueString）：具体字符串，长度=" + raw.Length + "；"
                    + (raw.Length == 0 ? "全文：\"\"（空串，长度 0，不等同于 null/键不存在）" : "全文：" + raw));
                return;
            }

            log.Warning("未知的 RawTextPresence 值：" + presence);
        }

        private void ForceReset()
        {
            const string buttonName = ButtonForceReset;
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                confirm.Cancel();
                return;
            }

            // R5：默认关闭；未启用/已失效时在武装前即拒绝（服务 TryForceReset 写入路径还会再次独立校验）。
            if (!service.IsTestModeEnabled(token))
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已拒绝：测试模式未启用或已失效（默认关闭）；未武装、未调用服务、未写存储。"
                    + "请先确认当前是独立测试存档副本，再到“测试”分类连续点击两次“启用测试模式”。");
                return;
            }

            bool statusAllowsReset = service.Status == LunStateLoadStatus.Loaded || service.Status == LunStateLoadStatus.BadLocked;

            if (!confirm.IsArmed)
            {
                if (!statusAllowsReset)
                {
                    log.Warning("F9 按钮「" + buttonName + "」已拒绝：当前状态为 " + service.Status
                        + "（仅 Loaded / BadLocked 允许强制重置）；未武装、未调用服务、未写存储。");
                    return;
                }

                if (TryArmForceReset(token))
                {
                    LogForceResetArmWarning(buttonName);
                }

                return;
            }

            if (confirm.ArmedAction != F9ConfirmAction.ForceReset)
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已取消其他动作的旧确认；本次未执行，请重新连续点击两次。");
                return;
            }

            SaveSessionToken confirmedToken;
            string confirmErr;
            bool confirmed = confirm.TryConfirm(
                F9ConfirmAction.ForceReset,
                DateTime.UtcNow,
                token,
                t => service.IsTokenCurrent(t),
                out confirmedToken,
                out confirmErr);
            if (!confirmed)
            {
                log.Warning("F9 按钮「" + buttonName + "」的确认已失效（" + confirmErr + "），本次未执行；将按新的第一次点击处理。");
                if (statusAllowsReset && TryArmForceReset(token))
                {
                    LogForceResetArmWarning(buttonName);
                }

                return;
            }

            if (!statusAllowsReset)
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：当前状态为 " + service.Status + "；本次未执行、未写存储。");
                return;
            }

            // 第二次点击：确认通过后再次复核门禁（服务 TryForceReset 仍会在实际写入前再次校验）。
            if (!service.IsTestModeEnabled(confirmedToken))
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：测试模式未启用或已失效（默认关闭）；本次未执行、未写存储。");
                return;
            }

            string replacedRaw;
            string error;
            bool ok = service.TryForceReset(confirmedToken, out replacedRaw, out error);
            if (!ok)
            {
                log.Warning("F9 强制重置失败：" + error + "；原状态/原文信息/存储/令牌均未改变（未假装成功）。");
                return;
            }

            string replacedDescription;
            if (replacedRaw != null)
            {
                replacedDescription = "长度=" + replacedRaw.Length + "；全文=" + (replacedRaw.Length == 0 ? "\"\"（空串）" : replacedRaw);
            }
            else
            {
                replacedDescription = "null（存储原文段为 absent 或 value_null，见上方服务快照日志的 storagePresence 标记）";
            }

            log.Log("F9 强制重置成功：默认状态 JSON 已写入当前存档对象内存 modData（字符数=" + (service.RawText == null ? 0 : service.RawText.Length)
                + "），待游戏保存流程落盘（未验证磁盘持久化）；旧令牌已失效，新令牌=" + DescribeToken(service.CurrentToken)
                + "；重置前原始存储原文：" + replacedDescription
                + "；RawTextPresence=" + service.RawTextPresence + "；IsDirty=" + service.IsDirty);
        }

        private bool TryArmForceReset(SaveSessionToken token)
        {
            string armErr;
            if (!confirm.TryArm(F9ConfirmAction.ForceReset, token, DateTime.UtcNow, out armErr))
            {
                log.Warning("F9 按钮「" + ButtonForceReset + "」无法进入确认状态：" + armErr);
                return false;
            }

            return true;
        }

        private void LogForceResetArmWarning(string buttonName)
        {
            log.Warning("【确认】" + buttonName + "：测试模式已启用（仅内存、会话绑定），当前状态=" + service.Status + "，IsDirty=" + service.IsDirty + "；"
                + F9ConfirmState.ConfirmWindowSeconds + " 秒内再次点击同一按钮将放弃当前状态/未保存修改，并把本模组状态重置为默认状态 JSON（仅测试存档副本；成功后测试模式因换发令牌自动关闭）。"
                + "点击其他按钮、超时、令牌失效、切换存档、新游戏、重新加载或停用均会取消确认。本次点击未执行任何写入。");
        }

        // ───────────────────────── 测试模式门禁（R5） ─────────────────────────

        private void EnableTestMode()
        {
            const string buttonName = ButtonEnableTestMode;
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                confirm.Cancel();
                return;
            }

            if (!confirm.IsArmed)
            {
                if (service.Status != LunStateLoadStatus.Loaded && service.Status != LunStateLoadStatus.BadLocked)
                {
                    log.Warning("F9 按钮「" + buttonName + "」已拒绝：当前状态为 " + service.Status
                        + "（仅 Loaded / BadLocked 允许启用测试模式）；未武装、未启用、未写存储。");
                    return;
                }

                if (TryArmEnableTestMode(token))
                {
                    LogEnableTestModeArmWarning(buttonName);
                }

                return;
            }

            if (confirm.ArmedAction != F9ConfirmAction.EnableTestMode)
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已取消其他动作的旧确认；本次未执行，请重新连续点击两次。");
                return;
            }

            SaveSessionToken confirmedToken;
            string confirmErr;
            bool confirmed = confirm.TryConfirm(
                F9ConfirmAction.EnableTestMode,
                DateTime.UtcNow,
                token,
                t => service.IsTokenCurrent(t),
                out confirmedToken,
                out confirmErr);
            if (!confirmed)
            {
                log.Warning("F9 按钮「" + buttonName + "」的确认已失效（" + confirmErr + "），本次未执行；将按新的第一次点击处理。");
                if (service.Status == LunStateLoadStatus.Loaded || service.Status == LunStateLoadStatus.BadLocked)
                {
                    if (TryArmEnableTestMode(token))
                    {
                        LogEnableTestModeArmWarning(buttonName);
                    }
                }

                return;
            }

            if (service.Status != LunStateLoadStatus.Loaded && service.Status != LunStateLoadStatus.BadLocked)
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：当前状态为 " + service.Status + "；本次未启用、未写存储。");
                return;
            }

            string error;
            bool ok = service.TryEnableTestMode(confirmedToken, out error);
            if (!ok)
            {
                log.Warning("F9 启用测试模式失败：" + error + "；测试模式保持未启用/原状态，未改状态/存储。");
                return;
            }

            int slotId = confirmedToken.SlotId;
            string runId = confirmedToken.RunId ?? string.Empty;
            log.Warning("F9 测试模式已启用（仅内存、不持久化）：slotId=" + slotId + "，runID=" + (runId.Length == 0 ? "<empty>" : runId)
                + "，令牌代次=" + confirmedToken.Generation + "；仅限独立测试存档副本！"
                + "强制重置与坏档注入现在才允许执行（实际写入前服务/Main 仍会各自再次校验门禁）；"
                + "重新读取/新游戏/切换存档/重置成功换发令牌/停用均会自动关闭，需要重新人工启用。");
        }

        private bool TryArmEnableTestMode(SaveSessionToken token)
        {
            string armErr;
            if (!confirm.TryArm(F9ConfirmAction.EnableTestMode, token, DateTime.UtcNow, out armErr))
            {
                log.Warning("F9 按钮「" + ButtonEnableTestMode + "」无法进入确认状态：" + armErr);
                return false;
            }

            return true;
        }

        private void LogEnableTestModeArmWarning(string buttonName)
        {
            log.Warning("【确认】" + buttonName + "：测试模式默认关闭且不持久化；" + F9ConfirmState.ConfirmWindowSeconds
                + " 秒内再次点击同一按钮将为当前存档会话启用测试模式，使“强制重置”“注入坏档”在本次会话可用。"
                + "仅限独立测试存档副本使用，严禁在正式存档启用！点击其他按钮、超时、令牌失效、切换存档、新游戏、重新加载或停用均会取消确认。本次点击未启用任何门禁、未写存储。");
        }

        private void DisableTestMode()
        {
            const string buttonName = ButtonDisableTestMode;
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                return;
            }

            bool wasEnabled = service.DisableTestMode();
            log.Log("F9 按钮「" + buttonName + "」：测试模式" + (wasEnabled ? "已关闭" : "原本未启用（幂等）")
                + "；未修改状态/令牌/存储，强制重置与坏档注入恢复默认拒绝。");
        }

        // ───────────────────────── 测试分类 ─────────────────────────

        private void WriteTestLog()
        {
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry("写一条测试日志", out token))
            {
                return;
            }

            log.Log("F9 测试日志正常：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        private void RunRuleSelfCheck()
        {
            confirm.Cancel();
            SaveSessionToken token;
            if (!TryEntry("运行规则自检（纯函数，不改状态/不写存储）", out token))
            {
                return;
            }

            log.Log("===== 规则自检（纯函数，不改服务状态/不写存储） =====");
            log.Log("规则层口径：M1-A rev2 验收口径（旧 +3 / 旧 item_* ID）；不含 D-61 每周上限 +2 与 2026-12-25 购买/检测修订。");
            int pass = 0;
            int fail = 0;

            // 成瘾档边界
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 0→0", LunRules.GetAddictionTier(LunLines.Grey, 0) == 0, LunRules.GetAddictionTier(LunLines.Grey, 0));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 1→1", LunRules.GetAddictionTier(LunLines.Grey, 1) == 1, LunRules.GetAddictionTier(LunLines.Grey, 1));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 4→1", LunRules.GetAddictionTier(LunLines.Grey, 4) == 1, LunRules.GetAddictionTier(LunLines.Grey, 4));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 5→2", LunRules.GetAddictionTier(LunLines.Grey, 5) == 2, LunRules.GetAddictionTier(LunLines.Grey, 5));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 8→2", LunRules.GetAddictionTier(LunLines.Grey, 8) == 2, LunRules.GetAddictionTier(LunLines.Grey, 8));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 9→3", LunRules.GetAddictionTier(LunLines.Grey, 9) == 3, LunRules.GetAddictionTier(LunLines.Grey, 9));
            SelfCheck(ref pass, ref fail, "addictionTier 灰线 12→3", LunRules.GetAddictionTier(LunLines.Grey, 12) == 3, LunRules.GetAddictionTier(LunLines.Grey, 12));
            SelfCheck(ref pass, ref fail, "addictionTier 白线 12→0", LunRules.GetAddictionTier(LunLines.White, 12) == 0, LunRules.GetAddictionTier(LunLines.White, 12));
            SelfCheck(ref pass, ref fail, "addictionTier 未定线 12→0", LunRules.GetAddictionTier(LunLines.Unset, 12) == 0, LunRules.GetAddictionTier(LunLines.Unset, 12));

            // 每日越界增量表
            SelfCheck(ref pass, ref fail, "dailyExposureRate 档0→0", Math.Abs(LunRules.GetDailyExposureRate(0) - 0.0) < 1e-9, Fmt(LunRules.GetDailyExposureRate(0)));
            SelfCheck(ref pass, ref fail, "dailyExposureRate 档1→1", Math.Abs(LunRules.GetDailyExposureRate(1) - 1.0) < 1e-9, Fmt(LunRules.GetDailyExposureRate(1)));
            SelfCheck(ref pass, ref fail, "dailyExposureRate 档2→1.5", Math.Abs(LunRules.GetDailyExposureRate(2) - 1.5) < 1e-9, Fmt(LunRules.GetDailyExposureRate(2)));
            SelfCheck(ref pass, ref fail, "dailyExposureRate 档3→2", Math.Abs(LunRules.GetDailyExposureRate(3) - 2.0) < 1e-9, Fmt(LunRules.GetDailyExposureRate(3)));

            // E 公式与 ≥30 判定
            double e1 = LunRules.ExpectedExposure(10.0, 3);
            SelfCheck(ref pass, ref fail, "E=V+5×rate（V=10,档3→20）", Math.Abs(e1 - 20.0) < 1e-9, Fmt(e1));
            SelfCheck(ref pass, ref fail, "清查判定 V=19.5,档3→E=29.5 不触发", !LunRules.IsInspectionTriggered(19.5, 3), LunRules.IsInspectionTriggered(19.5, 3));
            SelfCheck(ref pass, ref fail, "清查判定 V=20,档3→E=30 触发（含等号）", LunRules.IsInspectionTriggered(20.0, 3), LunRules.IsInspectionTriggered(20.0, 3));
            SelfCheck(ref pass, ref fail, "清查判定 V=30,档0→触发", LunRules.IsInspectionTriggered(30.0, 0), LunRules.IsInspectionTriggered(30.0, 0));

            // 越界夹取与 0.5 步长
            SelfCheck(ref pass, ref fail, "AddExposure(29.5,+1)=30", Math.Abs(LunRules.AddExposure(29.5, 1.0) - 30.0) < 1e-9, Fmt(LunRules.AddExposure(29.5, 1.0)));
            SelfCheck(ref pass, ref fail, "AddExposure(0,-1)=0", Math.Abs(LunRules.AddExposure(0.0, -1.0) - 0.0) < 1e-9, Fmt(LunRules.AddExposure(0.0, -1.0)));
            SelfCheck(ref pass, ref fail, "AddExposure(1,+0.5)=1.5", Math.Abs(LunRules.AddExposure(1.0, 0.5) - 1.5) < 1e-9, Fmt(LunRules.AddExposure(1.0, 0.5)));

            // 每日 tick 同日去重与水位推进
            LunState tickState = new LunState { Phase = LunPhases.Post, Line = LunLines.Grey, Addiction = 3, Exposure = 10.0, LastExposureTickDay = 0 };
            bool tickDay5 = LunRules.ApplyDailyExposureTick(tickState, 5);
            int day5Water = tickState.LastExposureTickDay;
            bool tickDay5Repeat = LunRules.ApplyDailyExposureTick(tickState, 5);
            bool tickDay6 = LunRules.ApplyDailyExposureTick(tickState, 6);
            SelfCheck(ref pass, ref fail, "tick D5 只推水位", !tickDay5 && day5Water == 5,
                tickDay5 + "|E=" + Fmt(tickState.Exposure));
            SelfCheck(ref pass, ref fail, "tick 同日重复去重（false、不再加）", !tickDay5Repeat && Math.Abs(tickState.Exposure - 10.0) < 1e-9, tickDay5Repeat + "|E=" + Fmt(tickState.Exposure));
            SelfCheck(ref pass, ref fail, "tick D6 只推水位", !tickDay6 && Math.Abs(tickState.Exposure - 10.0) < 1e-9 && tickState.LastExposureTickDay == 6,
                tickDay6 + "|E=" + Fmt(tickState.Exposure));
            LunState whiteTick = new LunState { Phase = LunPhases.Post, Line = LunLines.White, Addiction = 5, Exposure = 4.0, LastExposureTickDay = 0 };
            bool whiteTickResult = LunRules.ApplyDailyExposureTick(whiteTick, 3);
            SelfCheck(ref pass, ref fail, "tick 白线不加越界但水位推进", !whiteTickResult && Math.Abs(whiteTick.Exposure - 4.0) < 1e-9 && whiteTick.LastExposureTickDay == 3,
                whiteTickResult + "|E=" + Fmt(whiteTick.Exposure) + "|water=" + whiteTick.LastExposureTickDay);

            // 好感夹取
            SelfCheck(ref pass, ref fail, "ApplyFavorDelta(95,+10)=100", LunRules.ApplyFavorDelta(95, 10) == 100, LunRules.ApplyFavorDelta(95, 10));
            SelfCheck(ref pass, ref fail, "ApplyFavorDelta(5,-10)=0", LunRules.ApplyFavorDelta(5, -10) == 0, LunRules.ApplyFavorDelta(5, -10));

            // 晋升机会：先置 open，再完成 +20 与 rank 重算
            LunState oppState = new LunState();
            oppState.Opps[0].State = OpportunityStates.Open;
            bool oppDone = LunRules.CompleteOpportunity(oppState, 1, 7);
            PromotionWindow.Open(oppState,33);
            SelfCheck(ref pass, ref fail, "CompleteOpportunity：open→done、day=7、favor 0→20、rank 0→1",
                oppDone && oppState.Opps[0].State == OpportunityStates.Done && oppState.Opps[0].Day == 7 && oppState.Favor == 20 && oppState.Rank == 1 && LunRules.CalculateRank(oppState) == 1,
                oppDone + "|" + oppState.Opps[0].State + "|day=" + oppState.Opps[0].Day + "|favor=" + oppState.Favor + "|rank=" + oppState.Rank);

            // 服务价格与越权表
            SelfCheck(ref pass, ref fail, "服务扣好感 2 级=10、5 级=40、1 级=0",
                LunRules.GetServiceFavorCost(2) == 10 && LunRules.GetServiceFavorCost(5) == 40 && LunRules.GetServiceFavorCost(1) == 0,
                LunRules.GetServiceFavorCost(2) + "/" + LunRules.GetServiceFavorCost(5) + "/" + LunRules.GetServiceFavorCost(1));
            SelfCheck(ref pass, ref fail, "服务总越界增量(当前2→目标4)=3+1=4",
                LunRules.GetTotalServiceExposureGain(2, 4) == 4, LunRules.GetTotalServiceExposureGain(2, 4));
            SelfCheck(ref pass, ref fail, "越权违禁品价值(2→4)=2×50=100",
                LunRules.GetOverreachContrabandValue(2, 4) == 100, LunRules.GetOverreachContrabandValue(2, 4));

            log.Log("规则自检汇总：" + (fail == 0 ? "全部通过" : "存在失败") + "（PASS=" + pass + " / FAIL=" + fail + "）；未读写服务状态与存档。");
            log.Log("================================================");
        }

        private void SelfCheck(ref int pass, ref int fail, string name, bool ok, object actual)
        {
            if (ok)
            {
                pass++;
                log.Log("[PASS] 规则自检·" + name + "（实际=" + actual + "）");
            }
            else
            {
                fail++;
                log.Warning("[FAIL] 规则自检·" + name + "（实际=" + actual + "）");
            }
        }

        private void LegacyTokenWriteTest()
        {
            const string buttonName = "旧会话令牌写入测试（预期被拒绝）";
            confirm.Cancel();
            SaveSessionToken tokenA;
            if (!TryEntry(buttonName, out tokenA))
            {
                return;
            }

            if (service.IsDirty)
            {
                log.Warning("F9 按钮「" + buttonName + "」已拒绝：当前有未保存修改（Dirty=true），不执行该测试以免丢弃未保存修改；"
                    + "请先保存或使用已带确认的“从当前存档对象内存重新读取”。未改变状态/Dirty/存储/令牌。");
                return;
            }

            string oldRaw = service.RawText;
            LunState stateBefore;
            string copyErr;
            bool beforeOk = service.TryCopyState(tokenA, out stateBefore, out copyErr) && stateBefore != null;
            if (!beforeOk)
            {
                log.Warning("F9 按钮「" + buttonName + "」无法读取当前状态（" + copyErr + "）；未执行，未改动状态/Dirty/存储。");
                return;
            }

            // OnGameLoadedNormal() 为无参方法：仅从当前存档对象内存 modData 重新读取并重签令牌（不写存储）。
            service.OnGameLoadedNormal();
            SaveSessionToken tokenB = service.CurrentToken;
            if (service.Status != LunStateLoadStatus.Loaded || tokenB == null)
            {
                log.Warning("F9 按钮「" + buttonName + "」：重新读取后状态=" + service.Status + "，无有效新令牌；测试中止（未写存储）。");
                return;
            }

            string mutateErr;
            bool mutateAccepted = service.TryMutate(tokenA, s => { s.Favor = s.Favor + 1; }, out mutateErr);
            string saveErr;
            bool saveAccepted = service.TrySave(tokenA, out saveErr);

            LunState stateAfter;
            string copyAfterErr;
            bool afterOk = service.TryCopyState(tokenB, out stateAfter, out copyAfterErr) && stateAfter != null;
            bool stateUnchanged = afterOk
                && stateBefore.Favor == stateAfter.Favor
                && stateBefore.Exposure == stateAfter.Exposure
                && stateBefore.Addiction == stateAfter.Addiction
                && string.Equals(oldRaw, service.RawText, StringComparison.Ordinal)
                && !service.IsDirty;
            bool oldRejected = !mutateAccepted && !saveAccepted
                && (mutateErr ?? string.Empty).Contains("会话令牌无效")
                && (saveErr ?? string.Empty).Contains("会话令牌无效");
            bool tokenChanged = !service.IsTokenCurrent(tokenA) && service.IsTokenCurrent(tokenB) && tokenB.Generation > tokenA.Generation;
            bool pass = oldRejected && stateUnchanged && tokenChanged;

            log.Log((pass ? "【PASS】" : "【FAIL】") + " " + buttonName + "：旧令牌=" + DescribeToken(tokenA)
                + "；新令牌=" + DescribeToken(tokenB)
                + "；TryMutate(旧)=" + mutateAccepted + "（" + (mutateErr ?? "") + "）"
                + "；TrySave(旧)=" + saveAccepted + "（" + (saveErr ?? "") + "）"
                + "；状态/原文未变=" + stateUnchanged
                + "；旧令牌已失效且新令牌有效=" + tokenChanged
                + "；未新增存储写入（重新读取仅写内存 modData 之外无写入）。");
            if (!pass)
            {
                log.Warning("【警告】旧会话令牌写入测试未达预期，请检查日志（未绕过服务改写状态）。");
            }
        }

        private void InjectBadAndReread()
        {
            const string buttonName = ButtonInjectBad;
            SaveSessionToken token;
            if (!TryEntry(buttonName, out token))
            {
                confirm.Cancel();
                return;
            }

            // R5：默认关闭；未启用/已失效时在武装前拒绝（Main 测试写入委托还会独立校验门禁与固定载荷）。
            if (!service.IsTestModeEnabled(token))
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已拒绝：测试模式未启用或已失效（默认关闭）；未武装、未调用测试写入、未写存储。"
                    + "请先确认当前是独立测试存档副本，再到“测试”分类连续点击两次“启用测试模式”。");
                return;
            }

            if (!confirm.IsArmed)
            {
                if (service.Status != LunStateLoadStatus.Loaded)
                {
                    log.Warning("F9 按钮「" + buttonName + "」已拒绝：当前状态为 " + service.Status
                        + "（仅 Loaded 允许注入坏档；坏档/未加载请先处理）；未武装、未写存储。");
                    return;
                }

                if (TryArmInjectBad(token))
                {
                    LogInjectBadArmWarning(buttonName);
                }

                return;
            }

            if (confirm.ArmedAction != F9ConfirmAction.InjectBad)
            {
                confirm.Cancel();
                log.Warning("F9 按钮「" + buttonName + "」已取消其他动作的旧确认；本次未执行，请重新连续点击两次。");
                return;
            }

            SaveSessionToken confirmedToken;
            string confirmErr;
            bool confirmed = confirm.TryConfirm(
                F9ConfirmAction.InjectBad,
                DateTime.UtcNow,
                token,
                t => service.IsTokenCurrent(t),
                out confirmedToken,
                out confirmErr);
            if (!confirmed)
            {
                log.Warning("F9 按钮「" + buttonName + "」的确认已失效（" + confirmErr + "），本次未执行；将按新的第一次点击处理。");
                if (service.Status == LunStateLoadStatus.Loaded && TryArmInjectBad(token))
                {
                    LogInjectBadArmWarning(buttonName);
                }

                return;
            }

            if (service.Status != LunStateLoadStatus.Loaded)
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：当前状态为 " + service.Status + "（仅 Loaded 允许注入）；本次未执行、未写存储。");
                return;
            }

            if (!service.IsTestModeEnabled(confirmedToken))
            {
                log.Warning("F9 按钮「" + buttonName + "」已取消确认：测试模式未启用或已失效（默认关闭）；本次未执行、未写存储。");
                return;
            }

            if (rawWriter == null)
            {
                log.Error("F9 按钮「" + buttonName + "」失败：测试写入委托不可用；未写入任何数据、未改变状态。");
                return;
            }

            string writeErr;
            bool written;
            try
            {
                written = rawWriter(FixedBadPayload, out writeErr);
            }
            catch (Exception ex)
            {
                written = false;
                writeErr = ex.Message;
            }

            if (!written)
            {
                log.Error("F9 按钮「" + buttonName + "」失败：注入坏档写入失败（" + (writeErr ?? "未知错误") + "）；未改变服务状态/令牌。");
                return;
            }

            // 写后立即走服务正式读取/锁定路径（OnGameLoadedNormal 无参；不提供跳过校验的入口）。
            service.OnGameLoadedNormal();
            bool rawMatches = string.Equals(service.RawText, FixedBadPayload, StringComparison.Ordinal);
            bool pass = service.Status == LunStateLoadStatus.BadLocked
                && rawMatches
                && service.RawTextPresence == LunRawTextPresence.ValueString;
            log.Log((pass ? "【PASS】" : "【FAIL】") + " 注入坏档并重新读取（仅测试副本）：载荷=" + FixedBadPayload
                + "（长度 " + FixedBadPayload.Length + "）；Status=" + service.Status
                + "；RawText 逐字符一致=" + rawMatches
                + "；RawTextPresence=" + service.RawTextPresence
                + "；LoadError=" + (service.LoadError ?? "<none>")
                + "；新令牌=" + DescribeToken(service.CurrentToken)
                + "；测试模式已随重新读取自动关闭（当前=" + service.IsTestModeEnabled(service.CurrentToken) + "）"
                + "；仅写入当前存档对象内存 modData，未验证磁盘持久化。");
            if (!pass)
            {
                log.Warning("注入坏档后未进入预期的坏档锁定/原文保留状态，请检查日志与当前状态；未自动执行任何修复或覆盖。");
            }
        }

        private bool TryArmInjectBad(SaveSessionToken token)
        {
            string armErr;
            if (!confirm.TryArm(F9ConfirmAction.InjectBad, token, DateTime.UtcNow, out armErr))
            {
                log.Warning("F9 按钮「" + ButtonInjectBad + "」无法进入确认状态：" + armErr);
                return false;
            }

            return true;
        }

        private void LogInjectBadArmWarning(string buttonName)
        {
            string dirtyWarning = service.IsDirty ? "当前有未保存修改（Dirty=true），注入坏档将覆盖并丢弃这些未保存修改；" : string.Empty;
            log.Warning("【确认】" + buttonName + "：测试模式已启用（仅内存、会话绑定）；仅限测试存档副本使用！" + dirtyWarning
                + "固定非法载荷=" + FixedBadPayload + "；" + F9ConfirmState.ConfirmWindowSeconds
                + " 秒内再次点击同一按钮将向当前存档对象内存 modData 的状态键写入该固定载荷并立即重新读取（进入坏档锁定并保留原文；只写内存不写磁盘；Main 测试写入委托会独立复核门禁与固定载荷）。"
                + "点击其他按钮、超时、令牌失效、切换存档、新游戏、重新加载或停用均会取消确认。本次点击未执行任何写入。");
        }
    }
}
