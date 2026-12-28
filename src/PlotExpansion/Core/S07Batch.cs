#if S07
using System;
using System.Collections.Generic;

namespace PlotExpansion.Core
{
    // One confirmation per batch. A partial result is terminal, never replayed.
    internal sealed class S07Batch<T> where T : class
    {
        bool started, dust, pill, reported;
        internal int Taken { get; private set; }
        internal bool Failed { get; private set; }

        internal bool Run(IEnumerable<T> snapshot, Func<T, string> removeAndVerify)
        {
            if (started) return false;
            started = true;
            var seen = new List<T>();
            foreach (var item in snapshot)
            {
                if (seen.Exists(x => ReferenceEquals(x, item))) continue;
                seen.Add(item);
                string id;
                try { id = removeAndVerify(item); }
                catch { Failed = true; throw; }
                if (string.IsNullOrEmpty(id)) { Failed = true; break; }
                Taken++;
                dust |= id == "dream_dust";
                pill |= id == "fanta_pill";
            }
            return true;
        }

        internal string Feedback(bool grey)
        {
            if (!started || reported || Failed || Taken == 0) return null;
            reported = true;
            return !grey ? "ordinary" : dust && pill ? "both" : dust ? "dust" : pill ? "pill" : "ordinary";
        }
    }
}
#endif
