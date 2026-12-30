using System.Collections;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunScheduler
    {
        private void BindReport(StoreClient c, SaveSessionToken t)
        {
            // Successful report invokes both callbacks synchronously. A shot invokes capture alone.
            int reportFrame = -1;
            bool completed = false;
            bool Current() => scheduled == c && service.IsTokenCurrent(t) &&
                StoreStation.GetDayCounter() == 13 && c.identifier == "lunCriminel" && c.isWanted;
            c.onReportAction += () => { if (Current() && c.reported) reportFrame = Time.frameCount; };
            c.onCaptureAction += () =>
            {
                if (!completed && Current() && c.reported && reportFrame == Time.frameCount)
                {
                    completed = Change(t,s => s.AssailantReported = true);
                    if (completed) Trace("assailant report confirmed");
                }
            };
        }

        private void BindRefusal(StoreClient c, PlayerStore store, SaveSessionToken t)
        {
            const string pill = "fanta_pill";
            if (!c.clientBlackIdList.Contains(pill)) c.clientBlackIdList.Add(pill);
            var weighted = c.onItemAddedToWeighted;
            var front = c.onItemAddedToClient;
            var showcase = c.OnItemAddedToShowcase;
            int day = StoreStation.GetDayCounter();
            bool Current() => service.IsTokenCurrent(t) && scheduled == c && StoreStation.GetDayCounter() == day &&
                store.currentClientInstance?.GetClientBlueprint() == c;
            c.onItemAddedToClient = item => { if (item?.identifier != pill) front?.Invoke(item); };
            c.OnItemAddedToShowcase = item => { if (item?.identifier != pill) showcase?.Invoke(item); };
            c.onItemAddedToWeighted = item =>
            {
                if (item?.identifier != pill) { weighted?.Invoke(item); return; }
                if (!Current()) return;
                if (day == 11) { Trace("intent only=Inspect"); return; }
                if (!service.TryCopyState(t,out var s,out _) || s.D12RefusalSpoken) return;
                var line = new Dialogue().SetText(c.displayName,"[不感兴趣，拒收芬太片]");
                line.SetStartAction(() =>
                {
                    if (Current() && Change(t,x => x.D12RefusalSpoken = true)) Trace("D12 refusal spoken");
                });
                DialogUIManager.Instance.StartDialogue(line,false);
            };
        }

        private void BindDuty(StoreClient c, PlayerStore p, SaveSessionToken t, LunState state)
        {
            string opening = LunSchedule.DutyOpening(state);
            if (opening != null)
            {
                var terminal = c.mainDialogue;
                while (terminal.nextDialogue != null) terminal = terminal.nextDialogue;
                c.mainDialogue = new Dialogue().SetText(c.displayName,opening).SetEndAction(terminal.endAction);
            }
            if (!state.AssailantReported) return;
            bool leaving = false;
            bool Active() => scheduled == c && service.IsTokenCurrent(t) && StoreStation.GetDayCounter() == 16 &&
                p.currentClientInstance?.GetClientBlueprint() == c;
            IEnumerator Leave()
            {
                yield return null;
                if (Active() && leaving) p.DismissCurrentClient(false,true,true);
            }
            var thanks = new Dialogue().SetText(c.displayName,"[感谢举报袭击者]")
                .SetStartAction(() => { if (Active()) { leaving = true; Trace("report thanks"); } })
                .SetEndAction(() => { if (Active()) DialogUIManager.Instance.StartCoroutine(Leave()); });
            c.allDoneDialogue = thanks;
            // Only the player bell and normal budget completion qualify. Forced dismissal bypasses both.
            bool Bell()
            {
                if (!Active()) return false;
                c.tryInterceptDismiss = Bell;
                if (!leaving) DialogUIManager.Instance.StartDialogue(thanks,false);
                return true;
            }
            c.tryInterceptDismiss = Bell;
        }
    }
}
