namespace PlotExpansion.Core
{
    // F-18/F-19/F-27. One object per visit. No Unity, save or story state.
    internal sealed class LunVisit
    {
        internal enum Step { Opening, Buy, Menu, Help, Handoff, Exit, Closed }
        internal bool HelpUsed { get; private set; }
        internal bool CanOfferHelp(int rank) => rank > 0 && !HelpUsed;

        internal bool BeginHelp(int number, int rank)
        {
            if (Phase != Step.Menu || number != MenuNumber || !CanOfferHelp(rank)) return false;
            Phase = Step.Help;
            return true;
        }

        // M2 only marks the preview choice. A cancellation leaves both quotas intact.
        internal bool ReturnFromChoice(int number, Step choice, bool accept)
        {
            if (number != MenuNumber || Phase != choice || MenuPending || Confirming ||
                (choice != Step.Help && choice != Step.Handoff)) return false;
            if (accept)
            {
                if (choice == Step.Help) HelpUsed = true;
                else if (!BeginConfirmation() || !CompleteHandoff()) return false;
            }
            return RequestMenu();
        }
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
            if (MenuPending || Confirming || (Phase != Step.Buy && Phase != Step.Handoff && Phase != Step.Help)) return false;
            MenuPending = true;
            return true;
        }

        internal void RequestFailed() => MenuPending = false;

        // The first menu can also arrive directly from allDoneDialogue.
        internal bool ShowMenu(int number)
        {
            if (Confirming || number != MenuNumber + 1 ||
                (Phase != Step.Buy && Phase != Step.Handoff && Phase != Step.Help)) return false;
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

#if P0_BATCH
        internal bool ProbeEndHandoff(int number)
        {
            if (Phase!=Step.Handoff || Confirming || MenuPending || MenuNumber!=number) return false;
            Phase=Step.Exit;
            return true;
        }
#endif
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
