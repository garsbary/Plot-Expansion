using System;
using System.Globalization;
using System.Text;
using PlotExpansion.Core;

namespace PlotExpansion
{
    /// <summary>
    /// 存档后端抽象（M1-B-3）：只负责与游戏存档存储交互。
    /// 游戏侧实现为 <c>ModHelperSaveBackend</c>（<c>Main.cs</c> 内，调用 ModHelper.HasModData/GetModData/SetModData）；
    /// 离线测试使用内存 <c>FakeSaveBackend</c>。本接口不依赖游戏程序集。
    /// 注意：<see cref="Set"/> 只把值写入当前存档对象（游戏内存 modData），不负责落盘；
    /// 返回 void，无成功/失败信号；磁盘落盘由游戏保存流程负责。
    /// </summary>
    public interface ISaveBackend
    {
        bool Has(string ns, string key);

        string Get(string ns, string key);

        void Set(string ns, string key, string value);
    }

    /// <summary>状态加载状态（M1-B-3）。</summary>
    public enum LunStateLoadStatus
    {
        /// <summary>尚未读档 / 未建立状态。</summary>
        NotLoaded = 0,

        /// <summary>已加载可操作状态（读档成功，或新游戏默认状态）。</summary>
        Loaded = 1,

        /// <summary>坏档锁定：读档/解析/校验失败或读取异常，原始文本保留，禁止修改与保存。</summary>
        BadLocked = 2
    }

    /// <summary>
    /// 原始状态键内容确认状态（M1-C-1，只读标记）：
    /// 用于区分“尚未成功读取（Unknown）/ 已确认键不存在（KeyAbsent）/ 键存在且成功读取为 null（ValueNull）/
    /// 键存在且成功读取为具体字符串（ValueString，含空串）”，禁止仅凭 <see cref="LunStateService.RawText"/> 为 null 判断原文可用性。
    /// </summary>
    public enum LunRawTextPresence
    {
        /// <summary>尚未成功读取（Has/Get 抛异常、未执行读取、读档异常等）；RawText 为 null 但不代表键不存在或值为 null。</summary>
        Unknown = 0,

        /// <summary>已确认状态键不存在（Has=false）。</summary>
        KeyAbsent = 1,

        /// <summary>已确认状态键存在且成功读取为 null（非读取失败）。</summary>
        ValueNull = 2,

        /// <summary>已确认状态键存在且成功读取为具体字符串（含空串 ""）。</summary>
        ValueString = 3
    }

    /// <summary>
    /// 伦警官线状态服务（M1-C-1，纯逻辑 + 注入访问器，可离线测试）：
    /// 负责读档/新游戏会话建立、坏档锁定（保留原文、禁止保存/修改）、事务式修改（克隆→副本修改→完整校验→成功才替换）、
    /// 手动保存（写前校验令牌；只写当前存档对象内存 modData，待游戏保存流程落盘）、会话令牌校验与停用。
    /// 不直接引用 ModHelper/PlayerStore；所有公开入口不向外抛异常。
    /// 正式状态对象为私有字段，不通过任何公开属性/字段暴露；外部只能通过 TryCopyState 取得独立副本，
    /// 一切修改必须经 TryMutate（克隆→副本修改→完整校验→独立提交对象→提交前会话/状态复核→成功才替换）。
    /// M1-C-1 新增只读 RawTextPresence（四态原始存储内容确认）与受控 TryForceReset（仅 Loaded/BadLocked；
    /// 重置前确认原始存储三态、写双段快照并读回校验、序列化当前内存状态、成功换发新令牌）；
    /// 按审查修订 R5，TryForceReset 实际写入前必须经 <see cref="TestModeGate"/> 复核（默认关闭，仅显式启用且会话绑定一致时可用），
    /// 门禁拒绝时不写任何存储、不改任何状态/令牌。
    /// 仍不启用自动保存、不订阅夜切钩子。
    /// </summary>
    public sealed class LunStateService
    {
        /// <summary>MOD 专属存档命名空间（配合 ModHelper 的 modId:key 键前缀隔离）。</summary>
        public const string ModDataNamespace = "plot_expansion_lun";

        /// <summary>状态 JSON 的存储键名。</summary>
        public const string StateKey = "lun_state_v1";

        /// <summary>强制重置前双段快照的存储键名（M1-C-1；同命名空间，状态读取逻辑不读取该键）。</summary>
        public const string PreResetSnapshotKey = "lun_state_v1_pre_reset_snapshot";

        /// <summary>强制重置前快照 payload 的固定前缀（M1-C-1）。</summary>
        public const string PreResetSnapshotPrefix = "M1C_PRE_RESET_SNAPSHOT_V1";

        private readonly ISaveBackend backend;
        private readonly Func<object> getStoreOrNull;
        private readonly Func<object, string> getRunId;
        private readonly Func<object, int> getSlotId;
        private readonly Action<string> logInfo;
        private readonly Action<string> logWarning;
        private readonly Action<string> logError;
        private readonly TestModeGate testModeGate;
        private readonly SaveSessionGuard guard = new SaveSessionGuard();

        private bool active;
        private LunStateLoadStatus status = LunStateLoadStatus.NotLoaded;
        private LunState state;
        private string rawText;
        private LunRawTextPresence rawTextPresence = LunRawTextPresence.Unknown;
        private bool dirty;
        private string loadError;

        public LunStateService(
            ISaveBackend backend,
            Func<object> getStoreOrNull,
            Func<object, string> getRunId,
            Func<object, int> getSlotId,
            Action<string> logInfo,
            Action<string> logWarning,
            Action<string> logError,
            TestModeGate testModeGate)
        {
            if (backend == null)
            {
                throw new ArgumentNullException(nameof(backend));
            }

            if (getStoreOrNull == null)
            {
                throw new ArgumentNullException(nameof(getStoreOrNull));
            }

            if (getRunId == null)
            {
                throw new ArgumentNullException(nameof(getRunId));
            }

            if (getSlotId == null)
            {
                throw new ArgumentNullException(nameof(getSlotId));
            }

            if (testModeGate == null)
            {
                throw new ArgumentNullException(nameof(testModeGate));
            }

            this.backend = backend;
            this.getStoreOrNull = getStoreOrNull;
            this.getRunId = getRunId;
            this.getSlotId = getSlotId;
            this.logInfo = logInfo;
            this.logWarning = logWarning;
            this.logError = logError;
            this.testModeGate = testModeGate;
            active = true;
        }

        /// <summary>服务是否处于活动状态（OnEnable 创建后为 true；Shutdown 后为 false 且不再恢复）。</summary>
        public bool IsActive
        {
            get { return active; }
        }

        /// <summary>当前加载状态。</summary>
        public LunStateLoadStatus Status
        {
            get { return status; }
        }

        /// <summary>原始存档文本（读档失败/坏档锁定时保留原文；写档成功后为最新写入的 JSON；新游戏未写前为 null）。</summary>
        public string RawText
        {
            get { return rawText; }
        }

        /// <summary>
        /// 原始状态键内容的确认状态（M1-C-1 只读标记，全路径维护；不持久化，重启/重新读档后按读档路径重建）。
        /// RawText 为 null 时不得仅凭其判断“键不存在/值为 null”：以本属性区分 Unknown/KeyAbsent/ValueNull/ValueString。
        /// </summary>
        public LunRawTextPresence RawTextPresence
        {
            get { return rawTextPresence; }
        }

        /// <summary>内存状态是否相对已写入/已加载状态有未保存修改（true 仅表示尚未交给游戏存档对象，不代表磁盘未落盘）。</summary>
        public bool IsDirty
        {
            get { return dirty; }
        }

        /// <summary>最近一次读档失败/锁定原因（成功时为 null）。</summary>
        public string LoadError
        {
            get { return loadError; }
        }

        /// <summary>当前会话令牌；无活动会话、已停用或未进档时为 null。</summary>
        public SaveSessionToken CurrentToken
        {
            get { return active ? guard.Current : null; }
        }

        /// <summary>
        /// 读档完成回调（订阅 <c>OnGameLoadedNormal</c>）：取当前存档对象并签发新会话令牌；
        /// 无模组数据 → 内存默认状态、不写回；有数据 → 严格解析/校验；失败 → 坏档锁定（保留原文、内部状态清空、禁止修改与保存）。
        /// 所有异常内部捕获，不向外抛出。
        /// </summary>
        public void OnGameLoadedNormal()
        {
            try
            {
                if (!active)
                {
                    Warn("读档通知被忽略：服务已停用（不会读写任何存档）");
                    return;
                }

                // R5：任何读档/重新读取都视为会话切换，测试模式一律回到默认关闭。
                DisableTestModeOnSessionChange("重新读取/读档");
                object store = GetStoreOrNullSafe();
                if (store == null)
                {
                    Warn("读档通知被忽略：当前没有存档对象（请先进入存档）");
                    return;
                }

                string runId = NormalizeRunId(getRunId(store));
                int slotId = getSlotId(store);
                SaveSessionToken token = guard.BeginSession(store, runId, slotId);

                status = LunStateLoadStatus.NotLoaded;
                state = null;
                rawText = null;
                rawTextPresence = LunRawTextPresence.Unknown;
                dirty = false;
                loadError = null;

                bool has;
                try
                {
                    has = backend.Has(ModDataNamespace, StateKey);
                }
                catch (Exception ex)
                {
                    // 键存在性与值均未知：RawText=null 且 RawTextPresence=Unknown。
                    LockWithError("读取存档标记异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, null, LunRawTextPresence.Unknown);
                    return;
                }

                if (!has)
                {
                    state = new LunState();
                    status = LunStateLoadStatus.Loaded;
                    rawText = null;
                    rawTextPresence = LunRawTextPresence.KeyAbsent;
                    dirty = false;
                    loadError = null;
                    Info("读档完成：未发现模组状态键，使用内存默认状态（不写回存档）；" + token);
                    return;
                }

                string raw;
                try
                {
                    raw = backend.Get(ModDataNamespace, StateKey);
                }
                catch (Exception ex)
                {
                    // 键存在已知，但值读取失败未知：RawText=null 且 RawTextPresence=Unknown。
                    rawText = null;
                    rawTextPresence = LunRawTextPresence.Unknown;
                    LockWithError("读取模组状态异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, null, LunRawTextPresence.Unknown);
                    return;
                }

                rawText = raw;
                rawTextPresence = raw == null ? LunRawTextPresence.ValueNull : LunRawTextPresence.ValueString;

                LunState parsed;
                string error;
                if (LunStateCodec.TryDeserialize(raw, out parsed, out error) && parsed != null)
                {
                    if (parsed.PendingReport != null && FridayReport.Done(parsed) == 0)
                    {
                        LockWithError("旧档待播记录没有对应完成事实，保留原文并禁止回写", raw, rawTextPresence);
                        return;
                    }
                    state = parsed;
                    status = LunStateLoadStatus.Loaded;
                    dirty = false;
                    loadError = null;
                    Info("读档完成：模组状态校验通过（schema=" + parsed.Schema + "）；" + token);
                }
                else
                {
                    LockWithError("坏档锁定：模组状态 JSON 解析/校验失败，已保留原文并禁止修改/保存（" + (error ?? "未知错误") + "）", raw, rawTextPresence);
                }
            }
            catch (Exception ex)
            {
                // 外层异常：保守落 Unknown/null（fail-closed），须重试读取确认后才允许重置。
                LockWithError("OnGameLoadedNormal 异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, null, LunRawTextPresence.Unknown);
            }
        }

        /// <summary>
        /// 新游戏开始回调（订阅 <c>OnNewGameStarted</c>）：签发新会话令牌，内存置默认状态；
        /// 不读取旧存档数据、不写存档；参数内容不用于身份判断。此时 runID 可能为空串（InitialSave 之前），
        /// 后续由 <see cref="EnsureRunIdRefreshed"/> 在 runID 生成后重签令牌。所有异常内部捕获。
        /// </summary>
        public void OnNewGameStarted(string arg)
        {
            try
            {
                if (!active)
                {
                    Warn("新游戏通知被忽略：服务已停用（不会读写任何存档）");
                    return;
                }

                // R5：新游戏属于会话切换，测试模式必须重新人工显式启用。
                DisableTestModeOnSessionChange("新游戏");
                object store = GetStoreOrNullSafe();
                if (store == null)
                {
                    Warn("新游戏通知被忽略：当前没有存档对象（请先进入存档）");
                    return;
                }

                string runId = NormalizeRunId(getRunId(store));
                int slotId = getSlotId(store);
                SaveSessionToken token = guard.BeginSession(store, runId, slotId);

                state = new LunState();
                status = LunStateLoadStatus.Loaded;
                rawText = null;
                rawTextPresence = LunRawTextPresence.Unknown;
                dirty = false;
                loadError = null;
                Info("新游戏会话已建立：使用默认内存状态（不读取旧存档数据、不写存档；原始状态键存在性未确认，标记 Unknown）；" + token);
            }
            catch (Exception ex)
            {
                guard.Invalidate();
                state = null;
                rawText = null;
                rawTextPresence = LunRawTextPresence.Unknown;
                dirty = false;
                status = LunStateLoadStatus.BadLocked;
                loadError = "OnNewGameStarted 异常：" + ex.Message;
                Error("OnNewGameStarted 异常，已锁定并禁止保存/修改：" + ex.Message);
            }
        }

        /// <summary>
        /// 显式启用破坏性测试门禁（M1-C-1 审查修订 R5；默认关闭、仅内存、不持久化）：
        /// 要求服务活动、存在存档对象、令牌为当前有效令牌（含空 runID 过渡刷新）、状态为 Loaded 或 BadLocked；
        /// 成功仅把门禁绑定到当前存档对象引用/runID/slotId/令牌引用与代次，不修改状态/存储/令牌。
        /// 任何失败不改变门禁原状态（未启用则保持未启用）。不向外抛异常。
        /// </summary>
        public bool TryEnableTestMode(SaveSessionToken token, out string error)
        {
            error = null;
            try
            {
                object store;
                string guardError;
                if (!TryPrepareWriteAccess(token, out store, out guardError))
                {
                    error = guardError;
                    Warn("拒绝启用测试模式：" + guardError);
                    return false;
                }

                if (status != LunStateLoadStatus.Loaded && status != LunStateLoadStatus.BadLocked)
                {
                    error = "状态尚未加载，无法启用测试模式（当前 " + status + "）";
                    Warn("拒绝启用测试模式：" + error);
                    return false;
                }

                string runId = NormalizeRunId(getRunId(store));
                int slotId = getSlotId(store);
                string gateError;
                if (!testModeGate.TryEnable(store, runId, slotId, token, out gateError))
                {
                    error = gateError;
                    Warn("拒绝启用测试模式：" + gateError);
                    return false;
                }

                Warn("测试模式已启用（仅内存、不持久化、默认关闭）：绑定 slotId=" + slotId
                    + "，runID=" + (runId.Length == 0 ? "<empty>" : runId)
                    + "，令牌代次=" + token.Generation
                    + "；仅限独立测试存档副本！强制重置与坏档注入每次实际写入前都会再次校验门禁；"
                    + "会话切换/重新读取/新游戏/重置换发令牌/停用后自动关闭。");
                return true;
            }
            catch (Exception ex)
            {
                error = "TryEnableTestMode 异常：" + ex.Message;
                Error(error);
                return false;
            }
        }

        /// <summary>关闭破坏性测试门禁（幂等，不修改状态/令牌/存储）；返回调用前是否处于启用状态。</summary>
        public bool DisableTestMode()
        {
            try
            {
                bool wasEnabled = testModeGate.IsEnabled;
                testModeGate.Disable();
                if (wasEnabled)
                {
                    Warn("测试模式已关闭（仅内存门禁，未修改任何状态/令牌/存储）。");
                }

                return wasEnabled;
            }
            catch (Exception ex)
            {
                Error("DisableTestMode 异常（已忽略）：" + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 只读查询：当前令牌对当前存档是否满足测试模式门禁（含门禁启用、会话绑定一致与令牌仍为当前令牌）。
        /// 不写存储、不修改服务状态/令牌；门禁已失效时由门禁内部自动关闭。不向外抛异常。
        /// </summary>
        public bool IsTestModeEnabled(SaveSessionToken token)
        {
            try
            {
                if (!active || token == null)
                {
                    return false;
                }

                if (!ReferenceEquals(guard.Current, token))
                {
                    return false;
                }

                object store = GetStoreOrNullSafe();
                if (store == null)
                {
                    return false;
                }

                string runId = NormalizeRunId(getRunId(store));
                int slotId = getSlotId(store);
                string gateError;
                return testModeGate.TryAuthorize(store, runId, slotId, token, out gateError);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>判断令牌对当前会话 / 当前存档对象 / 当前 runID 是否有效；任何异常返回 false。</summary>
        public bool IsTokenCurrent(SaveSessionToken token)
        {
            try
            {
                if (!active)
                {
                    return false;
                }

                object store = GetStoreOrNullSafe();
                if (store == null)
                {
                    return false;
                }

                return guard.IsCurrent(token, store, NormalizeRunId(getRunId(store)));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 事务式修改：克隆当前状态 → 在副本上执行 mutate → 完整序列化/校验通过后，
        /// 由已校验 JSON 再反序列化出独立提交对象；正式提交前复核会话/存档对象/runID/加载状态与正式状态引用未被替换，
        /// 通过后才替换正式状态并置 Dirty=true（不直接赋值传入委托的 working 引用）。
        /// 任何失败或异常：原 State / Dirty 完全不变。须活动、已加载、非坏档锁定且令牌有效。
        /// 重入语义：允许外部委托内调用其他公开方法；若期间发生新会话/读档/停用或内层 TryMutate 替换了正式状态，
        /// 外层提交前复核失败并拒绝提交，不覆盖新状态、不改动当前 Dirty、不写存储。
        /// </summary>
        public bool TryMutate(SaveSessionToken token, Action<LunState> mutate, out string error)
        {
            error = null;
            try
            {
                if (mutate == null)
                {
                    error = "修改委托为空";
                    return false;
                }

                object store;
                string guardError;
                if (!TryPrepareWriteAccess(token, out store, out guardError))
                {
                    error = guardError;
                    Warn("拒绝修改：" + guardError);
                    return false;
                }

                if (status == LunStateLoadStatus.BadLocked)
                {
                    error = "坏档锁定：禁止修改（原文已保留）";
                    Warn("拒绝修改：" + error);
                    return false;
                }

                if (status != LunStateLoadStatus.Loaded || state == null)
                {
                    error = "状态尚未加载，无法修改";
                    return false;
                }

                string runIdAtStart = NormalizeRunId(getRunId(store));
                LunState stateAtStart = state;

                LunState working;
                string cloneError;
                if (!TryCloneState(state, out working, out cloneError))
                {
                    error = "创建状态副本失败：" + cloneError;
                    Error(error);
                    return false;
                }

                try
                {
                    mutate(working);
                }
                catch (Exception ex)
                {
                    error = "修改委托异常，已回滚（原状态未变）：" + ex.Message;
                    Warn(error);
                    return false;
                }

                string validatedJson;
                string validateError;
                if (!LunStateCodec.TrySerialize(working, out validatedJson, out validateError))
                {
                    error = "修改后状态校验失败，已回滚（原状态未变）：" + validateError;
                    Warn(error);
                    return false;
                }

                // 校验通过后，从已校验 JSON 再创建独立提交对象再替换正式状态；
                // 不直接赋值 working：外部委托可保存 working 及其嵌套对象/集合的引用，直接赋值会绕过后续校验与 Dirty 标记修改正式状态。
                LunState commit;
                string commitError;
                if (!LunStateCodec.TryDeserialize(validatedJson, out commit, out commitError) || commit == null)
                {
                    error = "提交状态副本创建失败，已回滚（原状态未变）：" + (commitError ?? "未知错误");
                    Warn(error);
                    return false;
                }

                // 外部 mutate 委托执行期间可能调用服务其他公开方法（OnNewGameStarted/OnGameLoadedNormal/Shutdown/嵌套 TryMutate），
                // 正式提交前完整复核；任一条件变化即拒绝提交，避免旧会话/旧副本覆盖当前有效状态。
                string recheckError;
                if (!TryVerifyCommitPreconditions(token, store, runIdAtStart, stateAtStart, out recheckError))
                {
                    error = "提交前复核失败，已拒绝提交（正式状态未变）：" + recheckError;
                    Warn(error);
                    return false;
                }

                // 全部成功才替换正式状态；原 State 在失败路径从未被触碰。
                state = commit;
                dirty = true;
                error = null;
                Info("状态修改已应用（仅内存副本生效，Dirty=true，尚未写入存档对象）");
                return true;
            }
            catch (Exception ex)
            {
                error = "TryMutate 异常，已回滚（原状态未变）：" + ex.Message;
                Error(error);
                return false;
            }
        }

        /// <summary>
        /// TryMutate 正式提交前复核：服务仍活动、存档对象引用与 runID 未变、原令牌仍有效、
        /// 状态仍为 Loaded 且非坏档锁定，并且正式状态仍是本次修改开始时捕获的原对象引用
        /// （若发生内层 TryMutate 或生命周期事件替换状态则拒绝外层提交）。
        /// 复核只读，不修改状态/Dirty/存储；不抛异常。
        /// </summary>
        private bool TryVerifyCommitPreconditions(
            SaveSessionToken token,
            object storeAtStart,
            string runIdAtStart,
            LunState stateAtStart,
            out string error)
        {
            error = null;

            if (!active)
            {
                error = "服务已停用";
                return false;
            }

            object storeNow = GetStoreOrNullSafe();
            if (storeNow == null)
            {
                error = "当前没有存档对象";
                return false;
            }

            if (!ReferenceEquals(storeNow, storeAtStart))
            {
                error = "当前存档对象引用已变化";
                return false;
            }

            string runIdNow;
            try
            {
                runIdNow = NormalizeRunId(getRunId(storeNow));
            }
            catch (Exception ex)
            {
                error = "读取当前 runID 异常：" + ex.Message;
                return false;
            }

            if (!string.Equals(runIdNow, runIdAtStart, StringComparison.Ordinal))
            {
                error = "当前 runID 已变化";
                return false;
            }

            string guardReason;
            if (!guard.TryValidate(token, storeNow, runIdNow, out guardReason))
            {
                error = "原会话令牌已失效（" + guardReason + "）";
                return false;
            }

            if (status == LunStateLoadStatus.BadLocked)
            {
                error = "当前状态已坏档锁定";
                return false;
            }

            if (status != LunStateLoadStatus.Loaded || state == null)
            {
                error = "当前状态未处于已加载状态";
                return false;
            }

            if (!ReferenceEquals(state, stateAtStart))
            {
                error = "正式状态已被其他操作替换（检测到嵌套 TryMutate 或生命周期事件）";
                return false;
            }

            return true;
        }

        /// <summary>
        /// 只读副本：校验令牌/活跃/Loaded 后，用编解码往返深拷贝当前状态返回；
        /// 调用方修改副本不影响正式状态。坏档锁定、未加载、令牌无效均拒绝。
        /// </summary>
        public bool TryCopyState(SaveSessionToken token, out LunState copy, out string error)
        {
            copy = null;
            error = null;
            try
            {
                object store;
                string guardError;
                if (!TryPrepareWriteAccess(token, out store, out guardError))
                {
                    error = guardError;
                    Warn("拒绝读取副本：" + guardError);
                    return false;
                }

                if (status == LunStateLoadStatus.BadLocked)
                {
                    error = "坏档锁定：禁止读取/修改（原文已保留）";
                    return false;
                }

                if (status != LunStateLoadStatus.Loaded || state == null)
                {
                    error = "状态尚未加载，无法读取副本";
                    return false;
                }

                LunState cloned;
                string cloneError;
                if (!TryCloneState(state, out cloned, out cloneError))
                {
                    error = "复制状态失败：" + cloneError;
                    Error(error);
                    return false;
                }

                copy = cloned;
                return true;
            }
            catch (Exception ex)
            {
                copy = null;
                error = "TryCopyState 异常：" + ex.Message;
                Error(error);
                return false;
            }
        }

        /// <summary>
        /// 手动保存（M1-B 仅提供 API，不接 UI、不自动调用）：
        /// 校验活跃/存档对象/令牌（含空 runID 刷新）、非坏档锁定、状态可序列化；写前再次校验令牌；调用 backend.Set。
        /// 返回 true 仅表示：校验通过、backend.Set 未抛异常、JSON 已写入当前游戏存档对象的 modData 内存字典，
        /// 等待游戏保存流程落盘；**不代表磁盘存档已写入**。Set 抛异常时返回 false，RawText 不变、Dirty 保持。
        /// </summary>
        public bool TrySave(SaveSessionToken token, out string error)
        {
            error = null;
            try
            {
                object store;
                string guardError;
                if (!TryPrepareWriteAccess(token, out store, out guardError))
                {
                    error = guardError;
                    Warn("拒绝保存：" + guardError);
                    return false;
                }

                if (status == LunStateLoadStatus.BadLocked)
                {
                    error = "坏档锁定：禁止保存/覆盖（原文已保留）";
                    Warn("拒绝保存：" + error);
                    return false;
                }

                if (status != LunStateLoadStatus.Loaded || state == null)
                {
                    error = "状态尚未加载，无法保存";
                    return false;
                }

                string json;
                string serializeError;
                if (!LunStateCodec.TrySerialize(state, out json, out serializeError))
                {
                    error = "状态序列化/校验失败，未写入存档：" + serializeError;
                    Error(error);
                    return false;
                }

                // 写前再次校验令牌（与写入对象、runID 一致）。
                string reasonBeforeWrite;
                string runIdBeforeWrite = NormalizeRunId(getRunId(store));
                if (!guard.TryValidate(token, store, runIdBeforeWrite, out reasonBeforeWrite))
                {
                    error = "写入前会话令牌校验失败：" + reasonBeforeWrite;
                    Warn("拒绝保存：" + error);
                    return false;
                }

                try
                {
                    backend.Set(ModDataNamespace, StateKey, json);
                }
                catch (Exception ex)
                {
                    error = "写入当前存档对象异常（未确认写入，Dirty 保持，RawText 不变）：" + ex.Message;
                    Error(error);
                    return false;
                }

                rawText = json;
                rawTextPresence = LunRawTextPresence.ValueString;
                dirty = false;
                error = null;
                Info("已写入当前存档对象（内存 modData）：ns=" + ModDataNamespace + ", key=" + StateKey
                    + ", 字符数=" + json.Length + "；待游戏保存流程落盘（未验证磁盘持久化）");
                return true;
            }
            catch (Exception ex)
            {
                error = "TrySave 异常（未确认写入）：" + ex.Message;
                Error(error);
                return false;
            }
        }

        /// <summary>
        /// 受控强制重置（M1-C-1，调试/测试用途）：按创作者决定 D-C-2=B，仅允许 <see cref="LunStateLoadStatus.Loaded"/>
        /// 与 <see cref="LunStateLoadStatus.BadLocked"/>，重置目标为经 <see cref="LunStateCodec"/> 校验的默认状态 JSON。
        /// 流程：入口前置（活跃/store/空 runID 刷新/令牌校验）→ 生成默认 JSON 并反序列化出独立提交对象 →
        /// Loaded 时先用 <see cref="LunStateCodec.TrySerialize"/> 序列化当前内存状态（失败即拒绝；BadLocked 记 not_applicable）→
        /// 原始存储内容三态确认（RawTextPresence=Unknown 时只读重试 Has/Get，失败即拒绝且不改任何字段）→
        /// 写入双段快照键（存储原文段三态 + 内存状态段）并读回逐字符校验（失败即拒绝）→ 记录取证日志 →
        /// 写前再次校验令牌 → 写入状态键默认 JSON → 成功才更新字段（Loaded/defaultJson/ValueString/Dirty=false/LoadError=null）
        /// 并换发新会话令牌（旧令牌立即失效）。
        /// 任何失败/异常：内部 state、Status、RawText、RawTextPresence、LoadError、Dirty 与当前令牌保持调用前值；不向外部抛异常。
        /// 成功仅表示已写入当前存档对象内存 modData（快照另做读回校验），待游戏保存流程落盘（未验证磁盘持久化）。
        /// </summary>
        public bool TryForceReset(SaveSessionToken token, out string replacedRawText, out string error)
        {
            replacedRawText = null;
            error = null;
            try
            {
                object store;
                string guardError;
                if (!TryPrepareWriteAccess(token, out store, out guardError))
                {
                    error = guardError;
                    Warn("拒绝强制重置：" + guardError);
                    return false;
                }

                // R5 门禁（实际写入路径再次检查，默认关闭）：必须已显式启用且绑定会话完全一致；
                // 拒绝时尚未发生任何后端读写，状态/原文信息/Dirty/LoadError/令牌保持调用前值。
                string gateRunId = NormalizeRunId(getRunId(store));
                int gateSlotId = getSlotId(store);
                string gateError;
                if (!testModeGate.TryAuthorize(store, gateRunId, gateSlotId, token, out gateError))
                {
                    error = "测试模式门禁拒绝：" + gateError;
                    Error(error);
                    Warn("拒绝强制重置：" + error + "；未写存储（Set=0），原Status=" + status
                        + "，原RawTextPresence=" + rawTextPresence + "，原Dirty=" + dirty + "，当前令牌未变（未换令牌）");
                    return false;
                }

                LunStateLoadStatus statusBefore = status;
                string rawTextBefore = rawText;
                LunRawTextPresence presenceBefore = rawTextPresence;
                bool dirtyBefore = dirty;
                string loadErrorBefore = loadError;

                if (!IsPresenceConsistent(presenceBefore, rawTextBefore))
                {
                    return RejectReset("状态不变量异常：原始存储内容标记与原文不一致，已拒绝强制重置",
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                if (statusBefore == LunStateLoadStatus.Loaded && state == null)
                {
                    return RejectReset("状态不变量异常：Loaded 时内存状态为空，已拒绝强制重置",
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                if (statusBefore == LunStateLoadStatus.BadLocked && state != null)
                {
                    return RejectReset("状态不变量异常：BadLocked 时仍存在内存状态，已拒绝强制重置",
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                if (statusBefore != LunStateLoadStatus.Loaded && statusBefore != LunStateLoadStatus.BadLocked)
                {
                    error = "状态尚未加载，无法强制重置";
                    Warn("拒绝强制重置：" + error);
                    return false;
                }

                DateTime nowUtc = DateTime.UtcNow;
                string runIdAtStart;
                int slotIdAtStart;
                try
                {
                    runIdAtStart = NormalizeRunId(getRunId(store));
                    slotIdAtStart = getSlotId(store);
                }
                catch (Exception ex)
                {
                    return RejectReset("读取当前存档身份异常，已拒绝强制重置：" + ex.Message,
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                long generationAtStart = token.Generation;

                // 默认目标：经 LunStateCodec 完整校验，并反序列化为独立提交对象（不暴露给外部）。
                string defaultJson;
                string defaultSerializeError;
                if (!LunStateCodec.TrySerialize(new LunState(), out defaultJson, out defaultSerializeError))
                {
                    return RejectReset("默认状态 JSON 生成/校验失败，已拒绝强制重置：" + (defaultSerializeError ?? "未知错误"),
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                LunState commit;
                string defaultParseError;
                if (!LunStateCodec.TryDeserialize(defaultJson, out commit, out defaultParseError) || commit == null)
                {
                    return RejectReset("默认状态 JSON 无法创建独立提交对象，已拒绝强制重置：" + (defaultParseError ?? "未知错误"),
                        statusBefore, rawTextBefore, presenceBefore, dirtyBefore, loadErrorBefore, token, out error);
                }

                // 内存状态段（R2）：Loaded 时序列化当前内存状态（含未保存修改），失败立即拒绝（此前无任何存储写入）；
                // BadLocked 时无内存状态，记 not_applicable。
                string memoryStatePresence;
                string memoryStateJson;
                if (statusBefore == LunStateLoadStatus.Loaded)
                {
                    string memorySerializeError;
                    if (!LunStateCodec.TrySerialize(state, out memoryStateJson, out memorySerializeError))
                    {
                        error = "当前内存状态序列化失败，无法记录重置前内存状态，已拒绝重置：" + (memorySerializeError ?? "未知错误");
                        Error(error);
                        Warn("强制重置失败：" + error + "；未写快照键/状态键，原Status=" + statusBefore
                            + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                        return false;
                    }

                    memoryStatePresence = "present";
                }
                else
                {
                    memoryStatePresence = "not_applicable";
                    memoryStateJson = null;
                }

                // 原始存储内容确认（R1）：已确认三态直接映射；Unknown 必须只读重试 Has/Get，失败即拒绝且不改任何字段。
                string storagePresence;
                string storageRaw;
                if (presenceBefore == LunRawTextPresence.KeyAbsent)
                {
                    storagePresence = "absent";
                    storageRaw = null;
                }
                else if (presenceBefore == LunRawTextPresence.ValueNull)
                {
                    storagePresence = "value_null";
                    storageRaw = null;
                }
                else if (presenceBefore == LunRawTextPresence.ValueString)
                {
                    storagePresence = "value_string";
                    storageRaw = rawTextBefore;
                }
                else
                {
                    bool hasAfterRetry;
                    try
                    {
                        hasAfterRetry = backend.Has(ModDataNamespace, StateKey);
                    }
                    catch (Exception ex)
                    {
                        error = "原始存档内容未能确认（读取状态键存在性异常），已拒绝重置：" + ex.Message;
                        Error(error);
                        Warn("强制重置失败：" + error + "；未写快照键/状态键，原Status=" + statusBefore
                            + "，原RawTextPresence=" + presenceBefore + "，原RawText=null（未知），原LoadError=" + (loadErrorBefore ?? "<none>")
                            + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                        return false;
                    }

                    if (!hasAfterRetry)
                    {
                        storagePresence = "absent";
                        storageRaw = null;
                    }
                    else
                    {
                        string rawAfterRetry;
                        try
                        {
                            rawAfterRetry = backend.Get(ModDataNamespace, StateKey);
                        }
                        catch (Exception ex)
                        {
                            error = "原始存档内容未能确认（读取状态键值异常），已拒绝重置：" + ex.Message;
                            Error(error);
                            Warn("强制重置失败：" + error + "；未写快照键/状态键，原Status=" + statusBefore
                                + "，原RawTextPresence=" + presenceBefore + "，原RawText=null（未知），原LoadError=" + (loadErrorBefore ?? "<none>")
                                + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                            return false;
                        }

                        if (rawAfterRetry == null)
                        {
                            storagePresence = "value_null";
                            storageRaw = null;
                        }
                        else
                        {
                            storagePresence = "value_string";
                            storageRaw = rawAfterRetry;
                        }
                    }
                }

                // 双段快照 payload：存储原文段（三态）+ 内存状态段（present/not_applicable）+ 元数据。
                int storageLength = storageRaw != null ? storageRaw.Length : 0;
                int memoryLength = memoryStateJson != null ? memoryStateJson.Length : 0;
                string snapshotPayload = BuildPreResetSnapshot(
                    nowUtc.ToString("o", CultureInfo.InvariantCulture),
                    statusBefore == LunStateLoadStatus.Loaded ? "Loaded" : "BadLocked",
                    dirtyBefore ? "true" : "false",
                    slotIdAtStart,
                    runIdAtStart,
                    generationAtStart,
                    storagePresence,
                    storageLength,
                    storageRaw,
                    memoryStatePresence,
                    memoryLength,
                    memoryStateJson);

                // 快照写入 + 读回逐字符校验（失败即拒绝；此前未写状态键）。
                try
                {
                    backend.Set(ModDataNamespace, PreResetSnapshotKey, snapshotPayload);
                }
                catch (Exception ex)
                {
                    error = "重置前快照记录失败，已拒绝重置（快照写入异常）：" + ex.Message;
                    Error(error);
                    Warn("强制重置失败：" + error + "；未写状态键，原Status=" + statusBefore
                        + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                string snapshotReadBack;
                try
                {
                    snapshotReadBack = backend.Get(ModDataNamespace, PreResetSnapshotKey);
                }
                catch (Exception ex)
                {
                    error = "重置前快照记录失败，已拒绝重置（快照读回异常）：" + ex.Message;
                    Error(error);
                    Warn("强制重置失败：" + error + "；未写状态键，原Status=" + statusBefore
                        + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                if (!string.Equals(snapshotReadBack, snapshotPayload, StringComparison.Ordinal))
                {
                    error = "重置前快照记录失败，已拒绝重置（快照读回校验不一致）";
                    Error(error);
                    Warn("强制重置失败：" + error + "；未写状态键，原Status=" + statusBefore
                        + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                // 取证日志：两段标签分明，分别记录原文/内存状态全文与长度（成功与后续失败时均保留此证据）。
                string storageDescription;
                if (storagePresence == "absent")
                {
                    storageDescription = "storagePresence=absent（已确认状态键不存在；长度 0）";
                }
                else if (storagePresence == "value_null")
                {
                    storageDescription = "storagePresence=value_null（键存在且成功读取为 null，非读取失败；长度 0）";
                }
                else
                {
                    storageDescription = "storagePresence=value_string（长度=" + storageLength + "；原文全文："
                        + (storageRaw ?? string.Empty) + (storageLength == 0 ? "（空串）" : string.Empty) + "）";
                }

                string memoryDescription = memoryStatePresence == "present"
                    ? "memoryStatePresence=present（长度=" + memoryLength + "；内存状态 JSON 全文：" + (memoryStateJson ?? string.Empty) + "）"
                    : "memoryStatePresence=not_applicable（坏档锁定无内存状态；长度 0）";

                Info("强制重置前取证：UTC=" + nowUtc.ToString("o", CultureInfo.InvariantCulture)
                    + "，slotId=" + slotIdAtStart
                    + "，runID=" + (runIdAtStart.Length == 0 ? "<empty>" : runIdAtStart)
                    + "，令牌代次=" + generationAtStart
                    + "，原Status=" + statusBefore
                    + "，原Dirty=" + dirtyBefore
                    + "，原LoadError=" + (loadErrorBefore ?? "<none>")
                    + "；[存储原文段] " + storageDescription
                    + "；[内存状态段] " + memoryDescription
                    + "；快照键=" + PreResetSnapshotKey + "（写入+读回逐字符校验一致；仅写当前存档对象内存 modData，不代表落盘）");

                // 写前再次校验令牌与当前存档身份（与 TrySave 语义一致）。
                string runIdAfter;
                int slotIdAfter;
                try
                {
                    runIdAfter = NormalizeRunId(getRunId(store));
                    slotIdAfter = getSlotId(store);
                }
                catch (Exception ex)
                {
                    error = "读取当前存档身份异常，已拒绝重置（未写状态键，快照保留作证据）：" + ex.Message;
                    Error(error);
                    Warn("强制重置失败：" + error + "；原Status=" + statusBefore + "，原RawTextPresence=" + presenceBefore
                        + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                string reasonBeforeWrite;
                if (!guard.TryValidate(token, store, runIdAfter, out reasonBeforeWrite))
                {
                    error = "写入前会话令牌校验失败：" + reasonBeforeWrite;
                    Warn("拒绝强制重置：" + error + "；未写状态键，快照保留作证据；原Status=" + statusBefore
                        + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                // 写入状态键：失败时不改动任何服务字段/令牌；已写快照保留作为证据。
                try
                {
                    backend.Set(ModDataNamespace, StateKey, defaultJson);
                }
                catch (Exception ex)
                {
                    error = "写入默认状态 JSON 到当前存档对象异常（未确认写入；原状态/锁定/原文信息/Dirty/令牌保持）：" + ex.Message;
                    Error(error);
                    Warn("强制重置失败：" + error + "；不假装成功；已写快照保留作证据；原Status=" + statusBefore
                        + "，原RawTextPresence=" + presenceBefore + "，原Dirty=" + dirtyBefore + "，当前令牌未变（未换令牌）");
                    return false;
                }

                // 成功提交：先换发新令牌（旧令牌立即失效），门禁因令牌换代自动关闭（需重新人工显式启用），
                // 再统一更新状态字段。
                SaveSessionToken newToken = guard.BeginSession(store, runIdAfter, slotIdAfter);
                bool gateWasEnabled = testModeGate.IsEnabled;
                testModeGate.Disable();
                state = commit;
                status = LunStateLoadStatus.Loaded;
                rawText = defaultJson;
                rawTextPresence = LunRawTextPresence.ValueString;
                dirty = false;
                loadError = null;
                replacedRawText = storagePresence == "value_string" ? storageRaw : null;
                error = null;

                string dirtyNote = statusBefore == LunStateLoadStatus.Loaded && dirtyBefore
                    ? "（重置前存在未保存修改（Dirty=true），已按两击确认放弃未保存修改）"
                    : string.Empty;
                Info("强制重置完成（调试/测试用途）：" + dirtyNote
                    + "重置前双段快照已写入快照键并读回逐字符校验一致（[存储原文段] " + storagePresence + "，长度=" + storageLength
                    + "；[内存状态段] " + memoryStatePresence + "，长度=" + memoryLength + "）；"
                    + "已把默认状态 JSON 写入当前存档对象内存 modData（字符数=" + defaultJson.Length
                    + "），待游戏保存流程落盘（未验证磁盘持久化）；旧令牌已失效，已签发新令牌：" + newToken
                    + (gateWasEnabled ? "；测试模式已随重置换发令牌自动关闭（如需再次测试请重新显式启用）" : string.Empty));
                return true;
            }
            catch (Exception ex)
            {
                replacedRawText = null;
                error = "TryForceReset 异常（未确认完成；失败不变量尽力保持）：" + ex.Message;
                Error(error);
                return false;
            }
        }

        /// <summary>
        /// 停用（OnDisable 调用）：活跃置 false、令牌失效、清空内存状态与引用；**不调用 backend.Set**、不自动保存；幂等。
        /// 停用后旧令牌不可用、任何读档/修改/保存/副本调用均被拒绝；服务对象不可复活。
        /// </summary>
        public void Shutdown()
        {
            try
            {
                active = false;
                guard.Invalidate();
                testModeGate.Disable();
                state = null;
                rawText = null;
                rawTextPresence = LunRawTextPresence.Unknown;
                dirty = false;
                loadError = null;
                status = LunStateLoadStatus.NotLoaded;
                Info("服务已停用：会话令牌已失效，测试模式已回到默认关闭，内存状态已清空；未写入存档（OnDisable 不自动保存）");
            }
            catch (Exception ex)
            {
                Error("Shutdown 异常（已尽力停用，不会写入存档）：" + ex.Message);
            }
        }

        /// <summary>
        /// 公共写入口前置检查：活跃 → 存在 store → 空 runID 过渡刷新 → 令牌校验。
        /// 成功返回 true 并输出 store；失败返回 false 并输出原因。
        /// </summary>
        private bool TryPrepareWriteAccess(SaveSessionToken token, out object store, out string error)
        {
            store = null;
            error = null;

            if (!active)
            {
                error = "服务已停用";
                return false;
            }

            store = GetStoreOrNullSafe();
            if (store == null)
            {
                error = "当前没有存档对象（请先进入存档）";
                return false;
            }

            EnsureRunIdRefreshed(store, guard.Current);

            string reason;
            string runId = NormalizeRunId(getRunId(store));
            if (!guard.TryValidate(token, store, runId, out reason))
            {
                error = "会话令牌无效：" + reason;
                return false;
            }

            return true;
        }

        /// <summary>
        /// 仅供 F9 在新点击开始时使用。检查入口捕获的令牌，只允许同一对象首次获得 runID。
        /// 已经发出的请求和二次确认仍须校验各自的原令牌，不能在失败后用此方法重试。
        /// </summary>
        internal bool TryBeginPanelAction(SaveSessionToken observed, out SaveSessionToken token)
        {
            token = null;
            if (!active || observed == null || !ReferenceEquals(observed, guard.Current))
            {
                return false;
            }

            object store = GetStoreOrNullSafe();
            if (!ReferenceEquals(store, observed.Store) || !ReferenceEquals(observed, guard.Current))
            {
                return false;
            }

            // 只接受本次检查返回的令牌。重签日志等回调可能重入，不能直接拿最新会话接手本次点击。
            SaveSessionToken candidate = EnsureRunIdRefreshed(store, observed);
            if (!IsTokenCurrent(candidate))
            {
                return false;
            }

            token = candidate;
            return true;
        }

        /// <summary>
        /// 同一存档从空 runID 过渡到正式编号时重签，返回本次签发的令牌；否则返回原令牌。
        /// TryPrepareWriteAccess 仍校验调用方传入的令牌，旧令牌立即失效。不读写存档数据。
        /// </summary>
        private SaveSessionToken EnsureRunIdRefreshed(object store, SaveSessionToken current)
        {
            if (current == null || current.RunId.Length != 0 || !ReferenceEquals(current.Store, store))
            {
                return current;
            }

            string runIdNow = NormalizeRunId(getRunId(store));
            if (runIdNow.Length == 0)
            {
                return current;
            }

            int slotId = getSlotId(store);
            if (!ReferenceEquals(current, guard.Current))
            {
                return null;
            }

            SaveSessionToken refreshed = guard.BeginSession(store, runIdNow, slotId);
            DisableTestModeOnSessionChange("新游戏 runID 已生成");
            Info("检测到 runID 已生成：已重签会话令牌（旧空 runID 令牌作废）；" + refreshed);
            return refreshed;
        }

        private void DisableTestModeOnSessionChange(string reason)
        {
            if (testModeGate.IsEnabled)
            {
                testModeGate.Disable();
                Warn("测试模式已自动关闭（" + reason + "）：会话/令牌已变化，破坏性测试写入恢复默认拒绝；"
                    + "请确认处于独立测试存档副本后重新人工显式启用。");
            }
        }

        private bool TryCloneState(LunState source, out LunState copy, out string error)
        {
            copy = null;
            error = null;

            if (source == null)
            {
                error = "源状态为空";
                return false;
            }

            string json;
            if (!LunStateCodec.TrySerialize(source, out json, out error))
            {
                return false;
            }

            LunState cloned;
            if (!LunStateCodec.TryDeserialize(json, out cloned, out error) || cloned == null)
            {
                if (string.IsNullOrEmpty(error))
                {
                    error = "反序列化副本失败";
                }

                return false;
            }

            copy = cloned;
            return true;
        }

        private void LockWithError(string message, string preservedRaw, LunRawTextPresence preservedPresence)
        {
            state = null;
            status = LunStateLoadStatus.BadLocked;
            rawText = preservedRaw;
            rawTextPresence = preservedPresence;
            dirty = false;
            loadError = message;
            Error(message);
        }

        /// <summary>不变量：ValueString ⇔ RawText 非 null；KeyAbsent/ValueNull/Unknown ⇔ RawText 为 null。</summary>
        private static bool IsPresenceConsistent(LunRawTextPresence presence, string raw)
        {
            switch (presence)
            {
                case LunRawTextPresence.Unknown:
                case LunRawTextPresence.KeyAbsent:
                case LunRawTextPresence.ValueNull:
                    return raw == null;
                case LunRawTextPresence.ValueString:
                    return raw != null;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 拒绝强制重置的统一失败记录：字段/存储/令牌保持调用前值；仅写错误与警告日志（不假装成功）。
        /// </summary>
        private bool RejectReset(
            string message,
            LunStateLoadStatus statusBefore,
            string rawTextBefore,
            LunRawTextPresence presenceBefore,
            bool dirtyBefore,
            string loadErrorBefore,
            SaveSessionToken token,
            out string error)
        {
            error = message;
            Error(message);
            Warn("强制重置失败：" + message
                + "；原Status=" + statusBefore
                + "，原RawTextPresence=" + presenceBefore
                + "，原RawText=" + (rawTextBefore == null ? "<null>" : "长度 " + rawTextBefore.Length + "「" + rawTextBefore + "」")
                + "，原Dirty=" + dirtyBefore
                + "，原LoadError=" + (loadErrorBefore ?? "<none>")
                + "，当前令牌代次=" + (token == null ? "<null>" : token.Generation.ToString(CultureInfo.InvariantCulture))
                + "；存储/当前令牌未变（未换令牌，未假装成功）");
            return false;
        }

        /// <summary>
        /// 构造重置前双段快照 payload：固定前缀信封 + 固定标签换行分隔；存储原文段（三态）与内存状态段（present/not_applicable）
        /// 使用 UTF-8 Base64 编码正文，避免 null/空串/换行/分隔符歧义。
        /// </summary>
        private static string BuildPreResetSnapshot(
            string capturedUtc,
            string statusBefore,
            string dirtyBefore,
            int slotId,
            string runId,
            long tokenGeneration,
            string storagePresence,
            int storageRawLength,
            string storageRaw,
            string memoryStatePresence,
            int memoryStateLength,
            string memoryStateJson)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(PreResetSnapshotPrefix).Append('\n');
            sb.Append("capturedUtc=").Append(capturedUtc).Append('\n');
            sb.Append("statusBefore=").Append(statusBefore).Append('\n');
            sb.Append("dirtyBefore=").Append(dirtyBefore).Append('\n');
            sb.Append("slotId=").Append(slotId.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("runId=").Append(runId ?? string.Empty).Append('\n');
            sb.Append("tokenGeneration=").Append(tokenGeneration.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("storagePresence=").Append(storagePresence).Append('\n');
            sb.Append("storageRawLength=").Append(storageRawLength.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("storageRawBase64=").Append(EncodeBase64Utf8(storageRaw)).Append('\n');
            sb.Append("memoryStatePresence=").Append(memoryStatePresence).Append('\n');
            sb.Append("memoryStateLength=").Append(memoryStateLength.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("memoryStateBase64=").Append(EncodeBase64Utf8(memoryStateJson));
            return sb.ToString();
        }

        private static string EncodeBase64Utf8(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        }

        private object GetStoreOrNullSafe()
        {
            try
            {
                return getStoreOrNull();
            }
            catch (Exception ex)
            {
                Error("获取当前存档对象异常：" + ex.Message);
                return null;
            }
        }

        private static string NormalizeRunId(string runId)
        {
            return runId ?? string.Empty;
        }

        private void Info(string message)
        {
            SafeLog(logInfo, message);
        }

        private void Warn(string message)
        {
            SafeLog(logWarning, message);
        }

        private void Error(string message)
        {
            SafeLog(logError, message);
        }

        private static void SafeLog(Action<string> logger, string message)
        {
            if (logger == null)
            {
                return;
            }

            try
            {
                logger(message);
            }
            catch (Exception)
            {
                // 日志回调异常不得影响服务状态与存档保护。
            }
        }
    }
}
