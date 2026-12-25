using System;

namespace PlotExpansion.Core
{
    /// <summary>
    /// 会话令牌（M1-B-2）：一次存档会话的不可变快照，绑定代次、runID、slotId 与 PlayerStore 引用。
    /// 由 <see cref="SaveSessionGuard.BeginSession"/> 签发；调用方（如延迟回调、M1-C 按钮）捕获后在
    /// 读写前交回 <see cref="SaveSessionGuard.IsCurrent"/> / <see cref="SaveSessionGuard.TryValidate"/> 校验。
    /// 本类不依赖游戏程序集，可离线测试；Store 在游戏侧即 PlayerStore 实例引用。
    /// </summary>
    public sealed class SaveSessionToken
    {
        /// <summary>
        /// 构造令牌。生产代码只应使用 <see cref="SaveSessionGuard.BeginSession"/> 返回的实例；
        /// 自行构造的令牌必须与当前会话（代次、store 引用、runID）完全一致才可能通过校验。
        /// </summary>
        public SaveSessionToken(long generation, string runId, int slotId, object store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            Generation = generation;
            RunId = runId ?? string.Empty;
            SlotId = slotId;
            Store = store;
        }

        /// <summary>签发时的会话代次（全局单调递增，仅日志/比对用）。</summary>
        public long Generation { get; }

        /// <summary>签发时绑定的 runID；新游戏 InitialSave 之前可为空串（不会为 null）。</summary>
        public string RunId { get; }

        /// <summary>签发时的存档槽编号（仅日志用，不参与隔离校验）。</summary>
        public int SlotId { get; }

        /// <summary>签发时绑定的存档对象引用（游戏侧为 PlayerStore 实例）。</summary>
        public object Store { get; }

        public override string ToString()
        {
            string runId = RunId.Length == 0 ? "<empty>" : RunId;
            return "SaveSessionToken(gen=" + Generation + ", runId=" + runId + ", slot=" + SlotId + ")";
        }
    }

    /// <summary>
    /// 会话防串档守卫（M1-B-2）：
    /// 每次 <see cref="BeginSession"/> 或 <see cref="Invalidate"/> 都使代次单调 +1，旧令牌立即失效；
    /// <see cref="IsCurrent"/> 同时校验：令牌非空、存在当前会话、代次一致、令牌 runID 与当前会话一致、
    /// 令牌 store 引用与当前会话一致、令牌 store 引用与当前 store 一致、令牌 runID 与当前 runID 严格一致（Ordinal）。
    /// 任一不满足即拒绝并给出拒绝原因（供服务层记录日志）。不依赖“清空状态”冒充隔离。
    /// 仅主线程调用；内部加锁仅作防御，不改变语义。
    /// </summary>
    public sealed class SaveSessionGuard
    {
        /// <summary>校验通过时的原因（空串）。</summary>
        public const string ReasonNone = "";

        /// <summary>令牌为 null。</summary>
        public const string ReasonNullToken = "令牌为空";

        /// <summary>守卫当前没有活动会话（尚未 BeginSession 或已 Invalidate）。</summary>
        public const string ReasonNoActiveSession = "当前没有活动会话";

        /// <summary>令牌代次与守卫当前代次不一致（旧会话令牌）。</summary>
        public const string ReasonGenerationMismatch = "令牌代次与当前会话不一致";

        /// <summary>令牌绑定的 store 与当前会话绑定的 store 不是同一引用。</summary>
        public const string ReasonStoreMismatch = "令牌绑定的存档对象与当前会话不一致";

        /// <summary>令牌绑定的 store 与调用时传入的当前 store 不是同一引用（或当前 store 为 null）。</summary>
        public const string ReasonStoreNowMismatch = "令牌绑定的存档对象与当前存档对象不一致";

        /// <summary>令牌绑定的 runID 与当前会话令牌的 runID 不一致。</summary>
        public const string ReasonTokenRunIdMismatch = "令牌绑定的 runID 与当前会话不一致";

        /// <summary>令牌绑定的 runID 与调用时传入的当前 runID 不一致（Ordinal 比较）。</summary>
        public const string ReasonRunIdMismatch = "令牌绑定的 runID 与当前存档不一致";

        private readonly object _gate = new object();
        private long _generation;
        private SaveSessionToken _current;

        /// <summary>当前代次；初值 0，每次 BeginSession / Invalidate 单调 +1。</summary>
        public long Generation
        {
            get
            {
                lock (_gate)
                {
                    return _generation;
                }
            }
        }

        /// <summary>当前会话令牌；无活动会话时为 null。</summary>
        public SaveSessionToken Current
        {
            get
            {
                lock (_gate)
                {
                    return _current;
                }
            }
        }

        /// <summary>
        /// 开始一个新会话（新游戏、读档、切换存档均调用）：store 必须非 null（否则抛 ArgumentNullException 且状态不变）；
        /// runId 为 null 时按空串处理；代次 +1，替换当前令牌并返回。旧令牌立即失效。
        /// </summary>
        public SaveSessionToken BeginSession(object store, string runId, int slotId)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            lock (_gate)
            {
                _generation++;
                _current = new SaveSessionToken(_generation, runId, slotId, store);
                return _current;
            }
        }

        /// <summary>
        /// 失效当前会话（OnDisable/Shutdown 等）：代次 +1 且清空当前令牌；可重复调用（每次仍使代次 +1）。
        /// 不接触任何存储、不保存、不清除存储数据。
        /// </summary>
        public void Invalidate()
        {
            lock (_gate)
            {
                _generation++;
                _current = null;
            }
        }

        /// <summary>
        /// 判断令牌对“当前会话 + 当前 store + 当前 runID”是否仍然有效。
        /// runIdNow 为 null 时按空串处理（与令牌 runId 规范化一致）；比较使用 Ordinal（大小写敏感、不去空白）。
        /// </summary>
        public bool IsCurrent(SaveSessionToken token, object storeNow, string runIdNow)
        {
            string reason;
            return TryValidate(token, storeNow, runIdNow, out reason);
        }

        /// <summary>
        /// 同 <see cref="IsCurrent"/>，并输出拒绝原因（通过时 reason 为 <see cref="ReasonNone"/>）。
        /// 校验顺序：令牌非空 → 有活动会话 → 代次 → 令牌 store 与当前会话 store → 令牌 runID 与当前会话 runID
        /// → 令牌 store 与传入 storeNow → 令牌 runID 与传入 runIdNow。
        /// </summary>
        public bool TryValidate(SaveSessionToken token, object storeNow, string runIdNow, out string reason)
        {
            lock (_gate)
            {
                if (token == null)
                {
                    reason = ReasonNullToken;
                    return false;
                }

                if (_current == null)
                {
                    reason = ReasonNoActiveSession;
                    return false;
                }

                if (token.Generation != _generation || token.Generation != _current.Generation)
                {
                    reason = ReasonGenerationMismatch;
                    return false;
                }

                if (!ReferenceEquals(token.Store, _current.Store))
                {
                    reason = ReasonStoreMismatch;
                    return false;
                }

                if (!string.Equals(token.RunId, _current.RunId, StringComparison.Ordinal))
                {
                    reason = ReasonTokenRunIdMismatch;
                    return false;
                }

                if (storeNow == null || !ReferenceEquals(token.Store, storeNow))
                {
                    reason = ReasonStoreNowMismatch;
                    return false;
                }

                string runIdNowNormalized = runIdNow ?? string.Empty;
                if (!string.Equals(token.RunId, runIdNowNormalized, StringComparison.Ordinal))
                {
                    reason = ReasonRunIdMismatch;
                    return false;
                }

                reason = ReasonNone;
                return true;
            }
        }
    }
}
