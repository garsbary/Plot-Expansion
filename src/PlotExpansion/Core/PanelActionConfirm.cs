using System;

namespace PlotExpansion.Core
{
    /// <summary>
    /// F9 调试面板中需要“连续点击两次确认”的动作（M1-C-1，纯枚举，无游戏依赖）。
    /// </summary>
    public enum F9ConfirmAction
    {
        /// <summary>无线条/未武装。</summary>
        None = 0,

        /// <summary>强制重置本模组数据（默认状态 JSON）。</summary>
        ForceReset = 1,

        /// <summary>注入坏档载荷并重新读取（仅测试存档副本）。</summary>
        InjectBad = 2,

        /// <summary>Dirty=true 时从当前存档对象内存 modData 重新读取（放弃未保存修改）。</summary>
        ReRead = 3,

        /// <summary>启用破坏性测试门禁（R5：默认关闭，仅独立测试存档副本连续点击两次确认后启用）。</summary>
        EnableTestMode = 4
    }

    /// <summary>
    /// F9 按钮入口令牌解析 helper（M1-C-1，纯函数，无游戏依赖）。
    /// 所有面板按钮在调用服务前先经此校验：服务必须处于活动状态且存在当前会话令牌；
    /// 失败时不输出令牌、不调用任何服务读写方法、不写存储、不武装确认。
    /// </summary>
    public static class F9EntryToken
    {
        /// <summary>服务未活动（未启用 / 已 Shutdown）时的拒绝原因。</summary>
        public const string ReasonNotActive = "服务未启用或已停用（当前无活动会话令牌）；请先进入存档";

        /// <summary>没有当前会话令牌时的拒绝原因。</summary>
        public const string ReasonNoToken = "当前无活动会话令牌；请先进入存档";

        /// <summary>
        /// 入口令牌解析：<paramref name="isActive"/> 为 false 或 <paramref name="currentToken"/> 为 null 时返回 false，
        /// 不输出令牌并给出明确原因；成功时输出当前令牌的同一引用。
        /// </summary>
        public static bool TryResolveEntryToken(bool isActive, SaveSessionToken currentToken, out SaveSessionToken token, out string error)
        {
            token = null;
            if (!isActive)
            {
                error = ReasonNotActive;
                return false;
            }

            if (currentToken == null)
            {
                error = ReasonNoToken;
                return false;
            }

            token = currentToken;
            error = null;
            return true;
        }
    }

    /// <summary>
    /// F9 限时两次点击确认状态机（M1-C-1，纯 C#，不依赖游戏程序集、不触碰服务或存储）。
    /// 规则：
    /// - 第一次点击只 <see cref="TryArm"/>（记录动作 + 当前 SaveSessionToken 引用/代次/runID/slot/store 引用 + UTC 武装时间），不执行操作；
    /// - 第二次点击同一动作且窗口内（默认 15 秒，按创作者决定 D-C-3）经 <see cref="TryConfirm"/> 重新校验：
    ///   动作匹配、时间未超时且未倒退、武装令牌仍为当前有效令牌、当前令牌字段与武装记录一致；
    /// - 任一失败或成功后状态机立即解除武装（一次性消费）；失败原因写入 <paramref name="error"/>；
    /// - 超时/时间倒退/失败/取消后不保留可再次确认的武装态。
    /// 绑定字段通过只读属性暴露，供面板在调用服务前作二次比较与日志记录。
    /// </summary>
    public sealed class F9ConfirmState
    {
        /// <summary>确认窗口秒数（创作者决定 D-C-3：统一 15 秒）。</summary>
        public const int ConfirmWindowSeconds = 15;

        /// <summary>确认窗口（与 <see cref="ConfirmWindowSeconds"/> 一致）。</summary>
        public static readonly TimeSpan ConfirmWindow = TimeSpan.FromSeconds(ConfirmWindowSeconds);

        /// <summary>未武装时确认的拒绝原因。</summary>
        public const string ReasonNotArmed = "当前没有待确认操作";

        private bool armed;
        private F9ConfirmAction armedAction = F9ConfirmAction.None;
        private SaveSessionToken armedToken;
        private string armedRunId = string.Empty;
        private int armedSlotId;
        private long armedGeneration;
        private object armedStore;
        private DateTime armedAtUtc;

        /// <summary>当前是否处于武装（等待第二次点击）状态。</summary>
        public bool IsArmed
        {
            get { return armed; }
        }

        /// <summary>已武装动作；未武装时为 <see cref="F9ConfirmAction.None"/>。</summary>
        public F9ConfirmAction ArmedAction
        {
            get { return armed ? armedAction : F9ConfirmAction.None; }
        }

        /// <summary>已武装时绑定的会话令牌引用；未武装时为 null。</summary>
        public SaveSessionToken ArmedToken
        {
            get { return armed ? armedToken : null; }
        }

        /// <summary>已武装时记录的令牌 runID（空 runID 记为空串）。</summary>
        public string ArmedRunId
        {
            get { return armed ? armedRunId : string.Empty; }
        }

        /// <summary>已武装时记录的令牌 slotId。</summary>
        public int ArmedSlotId
        {
            get { return armed ? armedSlotId : 0; }
        }

        /// <summary>已武装时记录的令牌代次。</summary>
        public long ArmedGeneration
        {
            get { return armed ? armedGeneration : 0; }
        }

        /// <summary>已武装时绑定的令牌 store 引用（仅作同一引用比较）。</summary>
        public object ArmedStore
        {
            get { return armed ? armedStore : null; }
        }

        /// <summary>已武装时的 UTC 时间；未武装时为 <see cref="DateTime"/> 默认值。</summary>
        public DateTime ArmedAtUtc
        {
            get { return armed ? armedAtUtc : default(DateTime); }
        }

        /// <summary>
        /// 进入确认态（第一次点击）：已武装时必须先 <see cref="Cancel"/>，不允许静默覆盖；
        /// 动作不能为 <see cref="F9ConfirmAction.None"/>，令牌不能为 null。
        /// 成功仅记录绑定字段，不执行任何外部操作。
        /// </summary>
        public bool TryArm(F9ConfirmAction action, SaveSessionToken token, DateTime armedAtUtc, out string error)
        {
            if (armed)
            {
                error = "已有待确认操作，请先取消或完成确认后再试";
                return false;
            }

            if (action == F9ConfirmAction.None)
            {
                error = "确认动作无效（None 不可武装）";
                return false;
            }

            if (token == null)
            {
                error = "会话令牌为空，无法进入确认状态";
                return false;
            }

            this.armed = true;
            this.armedAction = action;
            this.armedToken = token;
            this.armedRunId = token.RunId ?? string.Empty;
            this.armedSlotId = token.SlotId;
            this.armedGeneration = token.Generation;
            this.armedStore = token.Store;
            this.armedAtUtc = armedAtUtc;
            error = null;
            return true;
        }

        /// <summary>
        /// 尝试确认（第二次点击）：仅在已武装、动作一致、窗口内（<c>0 &lt;= now - ArmedAtUtc &lt;= ConfirmWindow</c>）、
        /// <paramref name="isTokenStillCurrent"/> 对武装令牌返回 true、且 <paramref name="currentToken"/> 非空并与武装记录
        /// （store 同一引用、Generation、runID Ordinal、SlotId）完全一致时成功；成功输出武装时令牌并解除武装（一次性）。
        /// 任一失败立即解除武装、不输出可执行令牌并给出原因。状态机不缓存也不复用成功令牌。
        /// </summary>
        public bool TryConfirm(
            F9ConfirmAction action,
            DateTime nowUtc,
            SaveSessionToken currentToken,
            Func<SaveSessionToken, bool> isTokenStillCurrent,
            out SaveSessionToken confirmedToken,
            out string error)
        {
            confirmedToken = null;
            if (!armed)
            {
                error = ReasonNotArmed;
                return false;
            }

            if (action == F9ConfirmAction.None || action != armedAction)
            {
                Cancel();
                error = "确认动作不匹配，旧确认已取消";
                return false;
            }

            // 先捕获武装绑定字段，任何失败都解除武装且不再保留旧字段。
            SaveSessionToken tokenAtArm = armedToken;
            string runIdAtArm = armedRunId;
            int slotIdAtArm = armedSlotId;
            long generationAtArm = armedGeneration;
            object storeAtArm = armedStore;
            DateTime armedAt = armedAtUtc;

            if (nowUtc < armedAt)
            {
                Cancel();
                error = "确认时间异常（早于武装时间），已取消";
                return false;
            }

            TimeSpan elapsed = nowUtc - armedAt;
            if (elapsed > ConfirmWindow)
            {
                Cancel();
                error = "确认已超时（超过 " + ConfirmWindowSeconds + " 秒），已取消";
                return false;
            }

            bool stillCurrent;
            if (isTokenStillCurrent == null)
            {
                Cancel();
                error = "缺少令牌有效性校验，已取消";
                return false;
            }

            try
            {
                stillCurrent = isTokenStillCurrent(tokenAtArm);
            }
            catch (Exception)
            {
                Cancel();
                error = "令牌有效性校验异常，已取消";
                return false;
            }

            if (!stillCurrent)
            {
                Cancel();
                error = "会话令牌已失效，已取消";
                return false;
            }

            if (currentToken == null)
            {
                Cancel();
                error = "当前无有效会话令牌，已取消";
                return false;
            }

            if (!ReferenceEquals(currentToken.Store, storeAtArm)
                || currentToken.Generation != generationAtArm
                || !string.Equals(currentToken.RunId ?? string.Empty, runIdAtArm, StringComparison.Ordinal)
                || currentToken.SlotId != slotIdAtArm)
            {
                Cancel();
                error = "当前令牌与确认绑定的会话不一致，已取消";
                return false;
            }

            // 成功：输出武装时令牌（与通过字段比较的当前令牌一致），并一次性解除武装。
            confirmedToken = tokenAtArm;
            Cancel();
            error = null;
            return true;
        }

        /// <summary>解除武装并清空全部绑定字段（幂等）。</summary>
        public void Cancel()
        {
            armed = false;
            armedAction = F9ConfirmAction.None;
            armedToken = null;
            armedRunId = string.Empty;
            armedSlotId = 0;
            armedGeneration = 0;
            armedStore = null;
            armedAtUtc = default(DateTime);
        }
    }
}
