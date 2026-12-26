using System;

namespace PlotExpansion.Core
{
    /// <summary>
    /// 破坏性测试操作门禁（M1-C-1 审查修订 R5，纯 C#、无游戏依赖、可离线测试）。
    /// 安全设计（无法可靠区分正式存档与测试副本时采用默认关闭 + 人工显式启用）：
    /// - 默认关闭（<see cref="IsEnabled"/> 初始为 false）；只有显式调用 <see cref="TryEnable"/> 且当前存在有效会话令牌与存档对象才启用；
    /// - 只存在于内存，不写入 modData、不落盘、不随存档保存/加载恢复；每次重新启用模组/创建服务都会回到默认关闭；
    /// - 启用时绑定当时存档对象引用、runID、slotId、令牌引用与令牌代次；此后任意一项变化（新游戏、重新读取、切换存档、
    ///   重置换发新令牌、服务停用）都会使门禁失效（<see cref="TryAuthorize"/> 返回 false 并立即清空启用状态）；
    /// - 强制重置与坏档注入必须在实际写入前各自调用 <see cref="TryAuthorize"/> / <see cref="TryAuthorizeTestWrite"/> 复核，
    ///   拒绝路径不得调用后端 Set；
    /// - 坏档注入只允许 <see cref="ApprovedBadPayload"/> 这一个固定非法载荷，不接受任意原始字符串。
    /// </summary>
    public sealed class TestModeGate
    {
        /// <summary>唯一允许的固定非法坏档注入载荷（创作者决定 D-C-7）。</summary>
        public const string ApprovedBadPayload = "{\"schema\":1,\"favor\":-1}";

        /// <summary>门禁默认关闭时的拒绝原因。</summary>
        public const string ReasonDisabled = "测试模式未启用（默认关闭；仅独立测试存档副本经人工显式启用后才可用，禁止在正式存档启用）";

        /// <summary>启用时目标无效（缺少存档对象或有效令牌，或令牌与存档身份不一致）。</summary>
        public const string ReasonInvalidTarget = "测试模式启用目标无效（需要当前有效会话令牌与存档对象，且令牌的 store/runID/slotId 与当前一致）";

        /// <summary>启用后会话身份/令牌已变化，门禁已自动失效。</summary>
        public const string ReasonSessionChanged = "测试模式已失效：当前会话/存档或令牌与启用时不一致（门禁已自动关闭；请确认处于测试副本后重新显式启用）";

        /// <summary>注入载荷不是已批准的固定非法载荷。</summary>
        public const string ReasonPayloadRejected = "测试写入载荷被拒绝：仅允许已批准的固定非法坏档载荷，不接受任意原始字符串";

        private bool enabled;
        private object boundStore;
        private string boundRunId = string.Empty;
        private int boundSlotId;
        private long boundGeneration;
        private SaveSessionToken boundToken;
        private int enableCount;

        /// <summary>当前是否处于启用状态（默认 false；会话变化后由 <see cref="TryAuthorize"/> 自动清为 false）。</summary>
        public bool IsEnabled
        {
            get { return enabled; }
        }

        /// <summary>当前启用绑定的 slotId；未启用时为 0。</summary>
        public int BoundSlotId
        {
            get { return enabled ? boundSlotId : 0; }
        }

        /// <summary>当前启用绑定的 runID；未启用时为空串。</summary>
        public string BoundRunId
        {
            get { return enabled ? boundRunId : string.Empty; }
        }

        /// <summary>当前启用绑定的令牌代次；未启用时为 0。</summary>
        public long BoundGeneration
        {
            get { return enabled ? boundGeneration : 0; }
        }

        /// <summary>累计成功启用次数（仅内存诊断用；禁用后仍保留计数，不代表当前已启用）。</summary>
        public int EnableCount
        {
            get { return enableCount; }
        }

        /// <summary>
        /// 显式启用门禁：要求存档对象、令牌非 null，且令牌的 Store 引用、runID、SlotId 与传入当前身份一致。
        /// 成功仅记录内存绑定字段，不读写存储、不修改服务状态；失败不改变原启用状态。
        /// </summary>
        public bool TryEnable(object store, string runId, int slotId, SaveSessionToken token, out string error)
        {
            if (store == null || token == null)
            {
                error = ReasonInvalidTarget;
                return false;
            }

            string normalizedRunId = runId ?? string.Empty;
            if (!ReferenceEquals(token.Store, store)
                || token.SlotId != slotId
                || !string.Equals(token.RunId ?? string.Empty, normalizedRunId, StringComparison.Ordinal))
            {
                error = ReasonInvalidTarget;
                return false;
            }

            enabled = true;
            boundStore = store;
            boundRunId = normalizedRunId;
            boundSlotId = slotId;
            boundGeneration = token.Generation;
            boundToken = token;
            enableCount++;
            error = null;
            return true;
        }

        /// <summary>
        /// 实际写入前复核（强制重置等路径）：必须已启用，且当前存档对象引用、runID、slotId、令牌引用/代次/字段
        /// 全部与启用时绑定一致。任一不满足立即自动关闭门禁并返回 false；不访问存储、不抛异常。
        /// </summary>
        public bool TryAuthorize(object store, string runId, int slotId, SaveSessionToken token, out string error)
        {
            if (!enabled)
            {
                error = ReasonDisabled;
                return false;
            }

            if (store == null
                || token == null
                || !ReferenceEquals(store, boundStore)
                || slotId != boundSlotId
                || !string.Equals(runId ?? string.Empty, boundRunId, StringComparison.Ordinal)
                || token.Generation != boundGeneration
                || !ReferenceEquals(token, boundToken)
                || !ReferenceEquals(token.Store, boundStore)
                || token.SlotId != boundSlotId
                || !string.Equals(token.RunId ?? string.Empty, boundRunId, StringComparison.Ordinal))
            {
                Disable();
                error = ReasonSessionChanged;
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>
        /// 坏档注入实际写入前的统一复核：先复核门禁与会话绑定（未启用/失效即拒绝），
        /// 再校验载荷必须逐字符等于 <see cref="ApprovedBadPayload"/>；拒绝时不改变载荷以外任何状态（门禁失效除外）。
        /// </summary>
        public bool TryAuthorizeTestWrite(
            object store,
            string runId,
            int slotId,
            SaveSessionToken token,
            string rawPayload,
            out string error)
        {
            if (!TryAuthorize(store, runId, slotId, token, out error))
            {
                return false;
            }

            if (!IsApprovedPayload(rawPayload))
            {
                error = ReasonPayloadRejected;
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>判断载荷是否逐字符等于唯一批准固定非法载荷（null/空串/任何其他内容均拒绝）。</summary>
        public static bool IsApprovedPayload(string rawPayload)
        {
            return string.Equals(rawPayload, ApprovedBadPayload, StringComparison.Ordinal);
        }

        /// <summary>关闭门禁并清空全部绑定字段（幂等）；不触碰存储、服务状态或令牌。</summary>
        public void Disable()
        {
            enabled = false;
            boundStore = null;
            boundRunId = string.Empty;
            boundSlotId = 0;
            boundGeneration = 0;
            boundToken = null;
        }
    }
}
