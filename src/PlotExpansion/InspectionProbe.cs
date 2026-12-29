#if P0_BATCH
using System.Collections;
using System.Linq;
using PlotExpansion.Core;
using UnityEngine;

namespace PlotExpansion
{
    internal sealed partial class LunVisitor
    {
        internal bool inspectionTest, found;
        internal int started, settled;
        internal LunVisit.Step ProbePhase => visit.Phase;
        private void InspectionBranch(Dialogue menu, int n)
        {
            var child=Line("[上缴模拟]");
            Choice(menu,"dream_dust","交违禁品",child,()=>{
                if(Owns() && started==0 && visit.BeginHandoff(n)) Trace("probe handoff");
            },()=>started==0);
            if(started!=0) return;
            bool Begin()
            {
                if(!Owns() || started!=0 || visit.Phase!=LunVisit.Step.Handoff || n!=visit.MenuNumber) return false;
                ++started;
                NegociationUIManager.Instance.CloseUI();
                return true;
            }
            bool Resolve()
            {
                if(!Owns() || started!=1 || settled!=0) return false;
                if(!(found ? visit.ProbeEndHandoff(n) : visit.ReturnFromChoice(n,LunVisit.Step.Handoff,false))) return false;
                settled++;
                return true;
            }
            var result=Line(found ? "[模拟查获，免处罚]" : "[模拟查无]");
            result.SetStartAction(()=>{
                if(!Owns() || started!=1) return;
                store.TryPlayerDismissCurrentClient(false);
                Trace($"sim found={found} same={Owns()} negotiation={NegociationUIManager.Instance.IsOpen} retry={Begin()}");
                if(!Resolve()) return;
                Trace($"sim settled={settled} repeat={Resolve()} success={visit.HandoffUsed}");
            });
            if(found) result.SetEndAction(()=>{
                if(Owns() && settled==1 && visit.Phase==LunVisit.Step.Exit)
                    DialogUIManager.Instance.StartCoroutine(Leave());
            });
            if(!found) result.SetNextDialogue(Menu(n+1));
            Choice(child,"cup_noodle","算了",result,()=>Begin());
        }
    }

    internal sealed partial class LunScheduler
    {
        private IEnumerator ProbeInspection(SaveSessionToken t, PlayerStore p)
        {
            // Synthetic outcomes only, no vanilla enforcement entry or real inventory scan.
            StoreStation.Instance.dayCounter=26;
            StoreShutterButton.Instance.OnClick();
            yield return new WaitForSecondsRealtime(4);
            var m=p.storeClientManager;
            var ui=DialogUIManager.Instance;
            if(!Valid(t) || !Change(t,s=>s.InspectionReplaceArmed=true)) yield break;
            foreach(int d in new[]{26,33})
            {
                if(!Valid(t) || p.currentClientInstance!=null) yield break;
                if(d==33)
                {
                    StoreStation.Instance.dayCounter=d;
                    Generate(m);
                }
                var c=m.clientStack.Find(x=>x.identifier==LunSchedule.Friday);
                if(!(c?.tryInterceptDismiss?.Target is LunVisitor v) || !p.CanNextClient()) { Record("visitor missing"); yield break; }
                v.inspectionTest=true;
                v.found=d==33;
                m.clientStack.Remove(c);
                m.clientStack.Insert(0,c);
                int dismiss=0;
                c.OnDismiss+=()=>dismiss++;
                p.TryCallNextClient();
                yield return new WaitForSecondsRealtime(4);
                var initial=p.currentClientInstance;
                var queue=m.clientStack.ToArray();
                bool Same()=>Valid(t) && initial!=null && p.currentClientInstance==initial && initial.GetClientBlueprint()==c;
                void Snapshot(string step)
                {
                    if(!Valid(t) || !service.TryCopyState(t,out var state,out _)) return;
                    Record($"sim={step} phase={v.ProbePhase} same={Same()} queueSame={queue.SequenceEqual(m.clientStack)} loss={p.lastInspectionLossDay}/{p.lastInspectionLossValue} armed={state.InspectionReplaceArmed} audit={state.Inspection?.TriggeredDay} review={state.RoutineReview?.ScheduledDay} public={state.ContrabandTotal} rep={string.Join(",",p.storeReputations.Select(x=>x.GetReputationExact()))} started={v.started} settled={v.settled} dismiss={dismiss}");
                }
                Snapshot("buy");
                if(!Same() || v.ProbePhase!=LunVisit.Step.Buy) yield break;
                p.TryPlayerDismissCurrentClient(false);
                yield return new WaitForSecondsRealtime(2);
                if(!Same() || v.ProbePhase!=LunVisit.Step.Menu || ui.currentDialog?.choices?.Count!=2) {Snapshot("menu-missing");yield break;}
                Snapshot("menu");
                ui.SelectChoice(0);
                yield return new WaitForSecondsRealtime(2);
                if(!Same() || v.ProbePhase!=LunVisit.Step.Handoff || ui.currentDialog?.choices?.Count!=1) {Snapshot("handoff-missing");yield break;}
                Snapshot("cancel");
                ui.SelectChoice(0);
                yield return new WaitForSecondsRealtime(4);
                Snapshot("result");
                if(!v.found)
                {
                    if(!Same() || v.ProbePhase!=LunVisit.Step.Menu || ui.currentDialog?.choices?.Count!=2) yield break;
                    Record($"handoffEnabled={ui.currentDialog.IsChoiceEnabledAt(0)} exitEnabled={ui.currentDialog.IsChoiceEnabledAt(1)}");
                    ui.SelectChoice(1);
                    yield return new WaitForSecondsRealtime(4);
                }
                Snapshot("end");
                if(!Valid(t) || dismiss!=1 || v.settled!=1) yield break;
                Close();
            }
            // O-09/10 candidate outputs only. No writeback or payment.
            var seen=new[]{"A","B"};
            var seized=new[]{"B","C"};
            Record($"model-only clear=buy found=exit seen={seen.Length} seized={seized.Length} overlap={seen.Intersect(seized).Count()} union={seen.Union(seized).Count()}");
        }
    }
}
#endif
