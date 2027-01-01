namespace PlotExpansion.Core
{
    internal enum Offer
    {
        Refuse, Buy, RefuseMedical, Warn, Inspect, FakeLabel, LowPurity, MissingData
    }

    // Immutable arrival facts. Eligibility never implies a sale or a treatment.
    internal sealed class LunPurchase
    {
        internal readonly int Day, Rank, Tier;
        internal readonly string Line;
        private bool longReaction;
        internal LunPurchase(int day, string line, int rank, int tier)
        {
            Day = day;
            Line = line;
            Rank = rank;
            Tier = tier;
        }

        internal enum Drug { None, General, Strong, Conflict }
        internal static Drug Classify(bool type,bool tag,bool illegalType,bool illegalTag,bool crime)
        {
            if(type!=tag) return Drug.Conflict;
            if(!type) return Drug.None;
            if(illegalType!=illegalTag || illegalType!=crime) return Drug.Conflict;
            return crime ? Drug.Strong : Drug.General;
        }

        internal bool CanPlayLong(Drug kind) => !longReaction && Tier == 0 &&
            (Day == 12 || Day == 16 || Day == LunSchedule.ThirdDay) && kind==Drug.Strong;

        internal bool BeginLongReaction(Drug kind)
        {
            if (!CanPlayLong(kind)) return false;
            return longReaction = true;
        }

        internal Offer Decide(string id, bool medical, bool food, bool smoke, bool alcohol,
            bool? labelMatches = null, double? purity = null, double? dustMinimum = null)
        {
            bool early = Day == 12 || Day == 16 || Day == LunSchedule.ThirdDay;
            bool grey = !early && Line == LunLines.Grey;
            bool white = !early && Line == LunLines.White;
            if (Day == 29)
            {
                if (id == "caffeine_pill") return Offer.Buy;
                if (white && (id == "dream_dust" || id == "fanta_pill"))
                    return Rank <= 1 ? Offer.Inspect : Offer.Warn;
                return Offer.Refuse;
            }
            if (Day == 11 && id == "fanta_pill") return Offer.Inspect;
            if (!early && !white && !grey) return Offer.Refuse;
            switch (id)
            {
                case "mini_bottle": case "small_bottled_water": case "bottled_water":
                case "large_bottled_water": case "water_pitcher": case "water_jug": case "water_tank":
                    return Offer.Refuse;
                case "black_injector":
                    return grey || (early && Day != 12 && Tier > 0) ? Offer.Buy : Offer.Refuse;
                case "pink_injector": case "pure_white_injector":
                    return white ? Offer.Refuse : Offer.Buy;
                case "dream_dust": case "fanta_pill":
                    if (white) return Rank <= 1 ? Offer.Inspect : Offer.Warn;
                    goto case "pink_alt_injector";
                case "pink_alt_injector":
                    if (labelMatches == false) return Offer.FakeLabel;
                    if (!labelMatches.HasValue || !(purity >= 0 && purity <= 100)) return Offer.MissingData;
                    // The D-60 treatment threshold is not a purchase threshold.
                    if (id != "pink_alt_injector" && (purity == 0 || purity < dustMinimum)) return Offer.LowPurity;
                    return Offer.Buy;
            }
            if (early) return Day != 16 && medical ? Offer.Buy : Offer.Refuse;
            if (alcohol) return grey ? Offer.Buy : Offer.Refuse;
            if (medical) return grey ? Offer.RefuseMedical : Offer.Buy;
            return smoke || food ? Offer.Buy : Offer.Refuse;
        }
    }

    // A placement lasts until the actual item leaves the table. No economic writes here.
    internal sealed class TobaccoPlacement<T> where T:class
    {
        private readonly System.Collections.Generic.HashSet<T> present =
            new System.Collections.Generic.HashSet<T>();

        internal (int Reputation,int Favor,bool Speak) Observe(T instance,bool onTable,
            bool mismatchedTobacco,bool nativeCharged,bool nativeSpoke)
        {
            if(instance==null) return default;
            if(!onTable) { present.Remove(instance); return default; }
            if(!present.Add(instance) || !mismatchedTobacco) return default;
            // 102-REV2 StoreClient.ClientExposeFeature, not the bargaining penalty.
            const int exposure=-4;
            return (nativeCharged?0:exposure,exposure,!nativeSpoke);
        }
    }

    // One instance per visit, shared across menu transitions. A logical operation
    // keeps its number until removal/replacement, including all duplicate callbacks.
    internal sealed class VisitInspection
    {
        // D-96: a cleared inspection never pays or charges reputation.
        internal bool TakeNativeLoss()
        {
            if(!lossPending) return false;
            lossPending=false;
            return true;
        }
        private bool lossPending;
        internal enum Result { Ignore, Scan, Exit }
        private long last;
        internal bool Scanning { get; private set; }
        internal bool Cleared { get; private set; }
        internal bool Closed { get; private set; }
        internal bool HandoffLocked { get; private set; }
        private bool handoff;

        internal Result Begin(long operation, bool fromHandoff)
        {
            if (Closed || Scanning || operation <= last || (fromHandoff && HandoffLocked)) return Result.Ignore;
            last = operation;
            if (Cleared) { Closed = true; return Result.Exit; }
            Scanning = true;
            handoff = fromHandoff;
            return Result.Scan;
        }

        internal bool Resolve(long operation, bool found)
        {
            if (!Scanning || operation != last) return false;
            Scanning = false;
            Closed = found;
            lossPending = found;
            Cleared = !found;
            HandoffLocked = handoff;
            return true;
        }

        internal enum Movement { Cancel, TakeIllegal, AutoReturnIllegal, Legal, Rearrange, Cleanup, Accepted }
        internal static bool Violation(string line, int rank, Movement action) =>
            line == LunLines.White && (rank == 0 || rank == 1) &&
            ((rank == 0 && action == Movement.Cancel) || action == Movement.TakeIllegal || action == Movement.AutoReturnIllegal);
    }
}
