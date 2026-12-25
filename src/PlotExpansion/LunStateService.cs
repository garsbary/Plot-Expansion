using System;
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
    /// 伦警官线状态服务（M1-B-3，纯逻辑 + 注入访问器，可离线测试）：
    /// 负责读档/新游戏会话建立、坏档锁定（保留原文、禁止保存/修改）、事务式修改（克隆→副本修改→完整校验→成功才替换）、
    /// 手动保存（写前校验令牌；只写当前存档对象内存 modData，待游戏保存流程落盘）、会话令牌校验与停用。
    /// 不直接引用 ModHelper/PlayerStore；所有公开入口不向外抛异常。
    /// 正式状态对象为私有字段，不通过任何公开属性/字段暴露；外部只能通过 TryCopyState 取得独立副本，
    /// 一切修改必须经 TryMutate（克隆→副本修改→完整校验→独立提交对象→提交前会话/状态复核→成功才替换）。
    /// M1-B 不实现 F9 交互、不提供强制重置入口、不启用自动保存、不订阅夜切钩子。
    /// </summary>
    public sealed class LunStateService
    {
        /// <summary>MOD 专属存档命名空间（配合 ModHelper 的 modId:key 键前缀隔离）。</summary>
        public const string ModDataNamespace = "plot_expansion_lun";

        /// <summary>状态 JSON 的存储键名。</summary>
        public const string StateKey = "lun_state_v1";

        private readonly ISaveBackend backend;
        private readonly Func<object> getStoreOrNull;
        private readonly Func<object, string> getRunId;
        private readonly Func<object, int> getSlotId;
        private readonly Action<string> logInfo;
        private readonly Action<string> logWarning;
        private readonly Action<string> logError;
        private readonly SaveSessionGuard guard = new SaveSessionGuard();

        private bool active;
        private LunStateLoadStatus status = LunStateLoadStatus.NotLoaded;
        private LunState state;
        private string rawText;
        private bool dirty;
        private string loadError;

        public LunStateService(
            ISaveBackend backend,
            Func<object> getStoreOrNull,
            Func<object, string> getRunId,
            Func<object, int> getSlotId,
            Action<string> logInfo,
            Action<string> logWarning,
            Action<string> logError)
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

            this.backend = backend;
            this.getStoreOrNull = getStoreOrNull;
            this.getRunId = getRunId;
            this.getSlotId = getSlotId;
            this.logInfo = logInfo;
            this.logWarning = logWarning;
            this.logError = logError;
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
                dirty = false;
                loadError = null;

                bool has;
                try
                {
                    has = backend.Has(ModDataNamespace, StateKey);
                }
                catch (Exception ex)
                {
                    LockWithError("读取存档标记异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, rawText);
                    return;
                }

                if (!has)
                {
                    state = new LunState();
                    status = LunStateLoadStatus.Loaded;
                    rawText = null;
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
                    rawText = null;
                    LockWithError("读取模组状态异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, null);
                    return;
                }

                rawText = raw;

                LunState parsed;
                string error;
                if (LunStateCodec.TryDeserialize(raw, out parsed, out error) && parsed != null)
                {
                    state = parsed;
                    status = LunStateLoadStatus.Loaded;
                    dirty = false;
                    loadError = null;
                    Info("读档完成：模组状态校验通过（schema=" + parsed.Schema + "）；" + token);
                }
                else
                {
                    LockWithError("坏档锁定：模组状态 JSON 解析/校验失败，已保留原文并禁止修改/保存（" + (error ?? "未知错误") + "）", raw);
                }
            }
            catch (Exception ex)
            {
                LockWithError("OnGameLoadedNormal 异常，已进入坏档锁定（禁止保存/修改）：" + ex.Message, rawText);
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
                dirty = false;
                loadError = null;
                Info("新游戏会话已建立：使用默认内存状态（不读取旧存档数据、不写存档）；" + token);
            }
            catch (Exception ex)
            {
                guard.Invalidate();
                state = null;
                rawText = null;
                dirty = false;
                status = LunStateLoadStatus.BadLocked;
                loadError = "OnNewGameStarted 异常：" + ex.Message;
                Error("OnNewGameStarted 异常，已锁定并禁止保存/修改：" + ex.Message);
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
        /// 停用（OnDisable 调用）：活跃置 false、令牌失效、清空内存状态与引用；**不调用 backend.Set**、不自动保存；幂等。
        /// 停用后旧令牌不可用、任何读档/修改/保存/副本调用均被拒绝；服务对象不可复活。
        /// </summary>
        public void Shutdown()
        {
            try
            {
                active = false;
                guard.Invalidate();
                state = null;
                rawText = null;
                dirty = false;
                loadError = null;
                status = LunStateLoadStatus.NotLoaded;
                Info("服务已停用：会话令牌已失效，内存状态已清空；未写入存档（OnDisable 不自动保存）");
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

            EnsureRunIdRefreshed(store);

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
        /// 空 runID 过渡：仅当当前令牌 RunId 为空串、当前令牌绑定的 store 与传入 store 为同一引用、
        /// 且 store 的 runID 已非空（新游戏 InitialSave 生成 GUID 后）时，以同一 store + 新 runID 重签令牌
        /// （代次 +1，旧空 runID 令牌全部失效）。调用方需重新读取 <see cref="CurrentToken"/>。
        /// 不读写存档数据；不修改游戏状态。
        /// </summary>
        private void EnsureRunIdRefreshed(object store)
        {
            SaveSessionToken current = guard.Current;
            if (current == null || current.RunId.Length != 0)
            {
                return;
            }

            if (!ReferenceEquals(current.Store, store))
            {
                return;
            }

            string runIdNow = NormalizeRunId(getRunId(store));
            if (runIdNow.Length == 0)
            {
                return;
            }

            int slotId = getSlotId(store);
            SaveSessionToken refreshed = guard.BeginSession(store, runIdNow, slotId);
            Info("检测到 runID 已生成：已重签会话令牌（旧空 runID 令牌作废）；" + refreshed);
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

        private void LockWithError(string message, string preservedRaw)
        {
            state = null;
            status = LunStateLoadStatus.BadLocked;
            rawText = preservedRaw;
            dirty = false;
            loadError = message;
            Error(message);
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
