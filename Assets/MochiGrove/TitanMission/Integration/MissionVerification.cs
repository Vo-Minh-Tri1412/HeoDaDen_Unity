using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class MissionVerification : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private Keyboard keyboard;
        private Mouse mouse;
        private string directory;
        private bool failed;
        private bool spare;

        private void Start()
        {
            directory = TitanMissionHost.VerifyPath();
            if (directory == null) return;
            spare = System.Environment.GetCommandLineArgs().Contains("-titanSpare");
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            StartCoroutine(Verify());
        }

        private IEnumerator Verify()
        {
            bool reloading = System.Environment.GetCommandLineArgs().Contains("-titanReload");
            yield return Wait(() => host.Ready && (reloading || host.Actor.Motor.Grounded), 12, "mission startup");
            if (failed) yield break;
            var mission = host.Session;
            if (reloading)
            {
                if (ForageRun)
                {
                    if (VerifyReloadedExpedition()) Finish("reload");
                    yield break;
                }
                if (!Check(mission.Data.stage == MissionStage.Recorded && mission.Data.hasSummoning &&
                    (spare ? mission.Data.wonDuel && mission.Data.duelLosses == 1 && mission.Data.helpedKingdom : mission.Deaths >= 1),
                    "reload preserves branch, results and reward")) yield break;
                Finish("reload");
                yield break;
            }

            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            host.ScopeDevices(keyboard, mouse);
            yield return At(MissionSiteKind.Market);
            yield return Tap(Key.E);
            yield return Tap(Key.Digit1);
            yield return Tap(Key.Digit2);
            yield return Tap(Key.Digit3);
            yield return At(MissionSiteKind.Neon);
            yield return Tap(Key.Digit3);
            yield return At(MissionSiteKind.Library);
            yield return Tap(Key.E);
            yield return At(MissionSiteKind.ScheduleBoard);
            yield return Tap(Key.E);
            if (!Check(mission.Data.lessons == MissionLesson.All && mission.Data.knowsSchedules &&
                !mission.Data.hasSummoning, "three stations and schedule before reward")) yield break;
            yield return Shot("Hub.png");

            yield return At(MissionSiteKind.Tabby);
            yield return Tap(Key.E);
            yield return Tap(Key.F);
            yield return Tap(Key.M);
            if (!Check(mission.Data.trialMapRead, "scope through camera and inspect observation")) yield break;
            yield return Shot("Scout.png");
            yield return Tap(Key.M);
            yield return Tap(Key.E);
            yield return At(MissionSiteKind.Briefing);
            for (int i = 0; i < 4; i++) yield return Tap(Key.E);
            if (!Check(mission.Data.stage == MissionStage.Campaign && !mission.Data.hasSummoning &&
                mission.Data.lastObservedAt < 0, "start campaign clears trial beacon observation")) yield break;
            if (ForageRun)
            {
                yield return VerifyExpedition();
                if (!failed) Finish("play");
                yield break;
            }

            yield return At(MissionSiteKind.Egg, 0);
            yield return Tap(Key.E);
            host.Place(new Vector3(14, .10f, 35));
            yield return Wait(() => mission.PendingGuard != null, 24, "actual guard sight from NpcReaction sensor");
            if (failed) yield break;
            var guard = Array.Find(host.Witnesses, value => value.Identity == mission.PendingGuard.id);
            if (!Check(!mission.SearchActive && mission.PendingGuard.reportedAt < 0 && mission.Data.titan.z > 12,
                "witness separate from search and lure motion")) yield break;
            StandNear(guard.transform);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(spare ? Key.Digit2 : Key.Digit1);

            if (spare)
            {
                if (!Check(mission.Data.stage == MissionStage.Duel, "spare starts duel")) yield break;
                yield return Wait(() => mission.Data.stage == MissionStage.Respawn, 21, "duel loss and respawn");
                if (failed) yield break;
                yield return Tap(Key.E);
                if (!Check(mission.Data.stage == MissionStage.Duel && mission.Data.duelLosses == 1 && host.Vitals.Health > 0,
                    "resurrection keeps facts")) yield break;
                var tabby = host.transform.Find("Mèo mướp · opponent");
                yield return Fight(tabby, () => mission.Data.wonDuel, 16, "win rematch by melee");
                if (failed) yield break;
                yield return At(MissionSiteKind.Gate);
                yield return Tap(Key.E);
                if (!Check(mission.Data.helpedKingdom && mission.Data.stage == MissionStage.ReturnToKingdom,
                    "returns with kingdom after winning")) yield break;
            }
            else
            {
                yield return Fight(guard.transform, () => mission.Deaths > 0, 9, "kill guard by melee");
                if (failed) yield break;
                if (!Check(mission.Data.stage == MissionStage.Campaign, "kill does not stop campaign")) yield break;
            }

            for (int slot = 1; slot < mission.Tuning.eggSlots.Length; slot++)
            {
                if (slot == 2)
                {
                    yield return At(MissionSiteKind.River);
                    yield return Tap(Key.E);
                    if (!Check(mission.Data.riverFrozen && mission.Data.clues.Any(clue => clue.kind == MissionClue.IceBridge),
                        "ice bridge leaves a clue")) yield break;
                }
                yield return At(MissionSiteKind.Egg, slot);
                yield return Tap(Key.E);
                if (!Check(mission.Data.eggSlot == slot, "hide egg at authored site " + slot)) yield break;
                Vector3 point = mission.Tuning.eggSlots[slot];
                host.Place(new Vector3(-19, .1f, Mathf.Max(10, point.z)));
                yield return Wait(() => mission.Data.titan.z >= point.z - 1.1f, 20, "The Blue reaches lure " + slot);
                if (failed) yield break;
            }
            yield return Wait(() => mission.PublicKnown, 12, "outer wall direct sight or other confirmed source");
            if (failed) yield break;
            if (!spare)
            {
                yield return Wait(() => mission.PendingGuard == null, 38, "guard decisions remain available until scouts actually leave");
                if (failed) yield break;
            }
            yield return Shot("Field.png");
            yield return At(MissionSiteKind.Defense);
            yield return Tap(Key.E);
            if (!Check(mission.Data.stage == MissionStage.Intercept, "intercept gate opens")) yield break;
            var blue = host.transform.Find("The Blue");
            var body = blue.GetChild(0);
            yield return Fight(body, () => mission.Data.stage == MissionStage.Recorded, 30, "intercept uses real damage");
            if (failed) yield break;
            if (!Check(mission.Data.hasSummoning && host.Save(), "record facts and save")) yield break;
            yield return Shot("Recorded.png");
            Finish("play");
        }

        private IEnumerator Fight(Transform target, Func<bool> done, float timeout, string label)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!done() && Time.realtimeSinceStartupAsDouble < until)
            {
                StandNear(target, target.GetComponent<WildlifeActor>() ? .75f : target.localScale.x > 3 ? 2.62f : 1.15f);
                yield return new WaitForSecondsRealtime(.13f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return new WaitForSecondsRealtime(1.0f);
            }
            Check(done(), label);
        }

        private void StandNear(Transform target, float distance = 1.15f)
        {
            host.Place(new Vector3(target.position.x - distance, .065f, target.position.z));
            host.Actor.transform.rotation = Quaternion.LookRotation(Vector3.right);
        }

        private IEnumerator At(MissionSiteKind kind, int slot = 0)
        {
            var site = host.Sites.Single(value => value.Kind == kind && (kind != MissionSiteKind.Egg || value.EggSlot == slot));
            host.Place(new Vector3(site.transform.position.x, .09f, site.transform.position.z - .5f));
            yield return new WaitForSecondsRealtime(.24f);
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Shot(string file)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, file));
            yield return null;
            yield return null;
        }

        private IEnumerator Wait(Func<bool> condition, float timeout, string label)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!condition() && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Check(condition(), label);
        }

        private bool Check(bool value, string label)
        {
            if (value) return true;
            failed = true;
            File.WriteAllText(Path.Combine(directory, "failed.txt"), label);
            Debug.LogError("[Titan Verify] " + label, this);
            Application.Quit(3);
            return false;
        }

        private void Finish(string phase)
        {
            var session = host.Session;
            File.WriteAllText(Path.Combine(directory, phase + "-pass.txt"),
                $"stage={session.Data.stage} public={session.Data.publicCause} search={session.Data.searchCause} deaths={session.Deaths} wonDuel={session.Data.wonDuel} losses={session.Data.duelLosses}");
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
    }
}
