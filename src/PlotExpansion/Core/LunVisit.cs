namespace PlotExpansion.Core
{
    // F-18/F-19/F-27. One object per visit. No Unity, save or story state.
    internal sealed class LunVisit
    {
        internal enum Step { Opening, Buy, Menu, Handoff, Exit, Closed }
        internal Step Phase { get; private set; } = Step.Opening;
        internal bool HandoffUsed { get; private set; }
        internal bool Confirming { get; private set; }
        internal bool MenuPending { get; private set; }
        internal int MenuNumber { get; private set; }

        internal bool Open()
        {
            if (Phase != Step.Opening) return false;
            Phase = Step.Buy;
            return true;
        }

        // A bell is always consumed by the owning visitor. This return value
        // only tells the adapter whether it should request a new dialogue.
        internal bool RequestMenu()
        {
            if (MenuPending || Confirming || (Phase != Step.Buy && Phase != Step.Handoff)) return false;
            MenuPending = true;
            return true;
        }

        internal void RequestFailed() => MenuPending = false;

        // The first menu can also arrive directly from allDoneDialogue.
        internal bool ShowMenu(int number)
        {
            if (Confirming || number != MenuNumber + 1 ||
                (Phase != Step.Buy && Phase != Step.Handoff)) return false;
            MenuPending = false;
            MenuNumber = number;
            Phase = Step.Menu;
            return true;
        }

        internal bool BeginHandoff(int number)
        {
            if (Phase != Step.Menu || number != MenuNumber || HandoffUsed) return false;
            Phase = Step.Handoff;
            return true;
        }

        internal bool BeginConfirmation()
        {
            if (Phase != Step.Handoff || Confirming || HandoffUsed || MenuPending) return false;
            Confirming = true;
            return true;
        }

        internal bool CompleteHandoff()
        {
            if (Phase != Step.Handoff || !Confirming) return false;
            Confirming = false;
            HandoffUsed = true;
            return true;
        }

        internal bool Leave(int number)
        {
            if (Phase != Step.Menu || number != MenuNumber) return false;
            Phase = Step.Exit;
            return true;
        }

        internal bool Finish()
        {
            if (Phase != Step.Exit) return false;
            Phase = Step.Closed;
            return true;
        }
    }
}
