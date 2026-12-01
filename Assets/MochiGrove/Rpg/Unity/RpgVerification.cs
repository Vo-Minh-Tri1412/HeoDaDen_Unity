using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Rpg.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.Rpg.Unity
{
    // Opt-in development player smoke test. Uses a separate save directory across two processes.
    public sealed class RpgVerification : MonoBehaviour
    {
        [SerializeField] private RpgEntry entry;
        private Keyboard keyboard;
        private Mouse mouse;

        internal static string SaveDirectory()
        {
            if (!Debug.isDebugBuild || !System.Environment.GetCommandLineArgs().Contains("-rpgVerify")) return null;
            string path = System.Environment.GetEnvironmentVariable("MOCHI_RPG_VERIFY_DIR");
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
                throw new InvalidOperationException("Verification needs an absolute MOCHI_RPG_VERIFY_DIR.");
            return path;
        }

        private void Start()
        {
            var directory = SaveDirectory();
            if (directory == null) { enabled = false; return; }
            StartCoroutine(Verify(directory));
        }

        private IEnumerator Verify(string directory)
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 120;
            while ((!entry.Ready || !entry.World.IsSettled) && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (!entry.Ready || !entry.World.IsSettled) { Fail("Scene did not become ready."); yield break; }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            entry.ScopeVerificationInput(keyboard, mouse);
            if (System.Environment.GetCommandLineArgs().Contains("-rpgQuest"))
            {
                yield return VerifyQuest(directory);
                yield break;
            }
            bool reload = System.Environment.GetCommandLineArgs().Contains("-rpgReload");
            var pickup = FindAnyObjectByType<ItemPickup>();
            if (!pickup) { Fail("Authored pickup is missing."); yield break; }
            // Profile existence alone cannot prove that the scene restored the consumed presentation.
            if (reload != entry.Profile.HasCollected(pickup.SourceId) || pickup.Presentation.activeSelf == reload)
            { Fail("Restored pickup presentation does not match the profile."); yield break; }

            double actionFrameMs = 0;
            if (!reload)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); 
                yield return new WaitForSecondsRealtime(0.45f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null; yield return null;
                actionFrameMs = Time.unscaledDeltaTime * 1000;
                if (!entry.Profile.HasCollected(pickup.SourceId) || pickup.Presentation.activeSelf)
                { Fail("E did not grant the nearby item."); yield break; }
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I));
            yield return null; yield return null;
            double openFrameMs = Time.unscaledDeltaTime * 1000;
            if (!entry.InventoryOpen || entry.Profile.Slots.Count != 1 || entry.Profile.Slots[0].Quantity != 1 ||
                entry.Profile.Slots[0].ItemId != pickup.Item.Id || Time.timeScale != 0)
            { Fail("Inventory did not present the correct paused profile."); yield break; }
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, reload ? "ReloadInventory.png" : "FirstInventory.png"));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I)); yield return null; yield return null;
            if (entry.InventoryOpen || Time.timeScale <= 0) { Fail("Closing inventory did not restore time."); yield break; }
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return null; yield return null;
            if (!entry.Actor.Interaction.IsCapturing) { Fail("Q did not begin drawing."); yield break; }
            float mana = entry.Actor.Mana;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q, Key.I)); yield return null; yield return null;
            if (!entry.InventoryOpen || entry.Actor.Interaction.IsCapturing || Time.timeScale != 0)
            { Fail("Inventory did not cancel drawing before pausing."); yield break; }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q, Key.I)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
            if (entry.InventoryOpen || entry.Actor.Interaction.IsCapturing || entry.Actor.ActiveProjectiles != 0 || entry.Actor.Mana < mana)
            { Fail("Releasing an old Q gesture after closing inventory must never fire."); yield break; }
            timeout = Time.realtimeSinceStartupAsDouble + 10;
            while (entry.Saving && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (entry.Saving || !File.Exists(Path.Combine(directory, "profile.json")))
            { Fail("Save did not complete."); yield break; }

            var metrics = System.Globalization.CultureInfo.InvariantCulture;
            File.WriteAllText(Path.Combine(directory, reload ? "reload-pass.txt" : "collect-pass.txt"),
                string.Format(metrics, "item={0} quantity=1 collectFrameMs={1:F3} firstOpenFrameMs={2:F3}",
                    pickup.Item.Id, actionFrameMs, openFrameMs));
            Application.Quit(0);
        }

        private IEnumerator VerifyQuest(string directory)
        {
            var npc = FindAnyObjectByType<NpcQuestGiver>();
            var pickup = FindAnyObjectByType<ItemPickup>();
            if (!npc || !pickup) { Fail("Missing authored talk or pickup target."); yield break; }
            bool reload = System.Environment.GetCommandLineArgs().Contains("-rpgReload");
            bool legacy = System.Environment.GetCommandLineArgs().Contains("-rpgLegacy");
            var quest = npc.Quest;
            PlaceNear(npc.ConversationPoint, Vector3.right * 1.2f);
            yield return Tap(Key.E);
            if (!entry.ConversationOpen || Time.timeScale != 0)
            { Fail("E did not open the NPC conversation and pause input."); yield break; }
            if (!reload)
            {
                if (entry.Profile.GetQuestState(quest.Id) != QuestState.NotStarted)
                { Fail("Expected a new quest before talking to NPC."); yield break; }
                if (legacy && (!entry.Profile.HasCollected(pickup.SourceId) || !entry.Profile.HasItems(pickup.Item.Id, 1)))
                { Fail("Version 1 inventory and collected source must load together."); yield break; }
                yield return Tap(Key.E);
                if (entry.Profile.GetQuestState(quest.Id) != QuestState.Active)
                { Fail("NPC did not accept the quest choice."); yield break; }
                if (!legacy)
                {
                    yield return Tap(Key.E);
                    if (entry.Profile.GetQuestState(quest.Id) != QuestState.Active || entry.Profile.Slots.Count != 0)
                    { Fail("Missing item must leave the quest active."); yield break; }
                    yield return Tap(Key.Escape);
                    if (entry.ConversationOpen || Time.timeScale <= 0)
                    { Fail("Conversation close did not restore controls."); yield break; }
                    PlaceNear(pickup.transform, Vector3.back * 1.5f);
                    yield return Tap(Key.E);
                    if (!entry.Profile.HasCollected(pickup.SourceId) || pickup.Presentation.activeSelf ||
                        !entry.Profile.HasItems(pickup.Item.Id, 1))
                    { Fail("Pickup did not grant exactly the required item."); yield break; }
                    PlaceNear(npc.ConversationPoint, Vector3.right * 1.2f);
                    yield return Tap(Key.E);
                    if (!entry.ConversationOpen) { Fail("Could not resume the active quest."); yield break; }
                }
                yield return Tap(Key.E);
            }

            yield return Tap(Key.E);
            if (!entry.ConversationOpen || entry.Profile.GetQuestState(quest.Id) != QuestState.Completed ||
                entry.Profile.Slots.Count != 0 || pickup.Presentation.activeSelf)
            { Fail("Expected completed quest and one consumed blessing after repeated interaction."); yield break; }
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, reload ? "QuestReload.png" : "QuestCompleted.png"));
            yield return Tap(Key.Escape);
            yield return Tap(Key.I);
            if (!entry.InventoryOpen || entry.Profile.Slots.Count != 0)
            { Fail("Inventory must show the post-delivery snapshot."); yield break; }
            yield return Tap(Key.I);
            double timeout = Time.realtimeSinceStartupAsDouble + 10;
            while (entry.Saving && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (entry.Saving) { Fail("Quest save did not complete."); yield break; }
            File.WriteAllText(Path.Combine(directory, reload ? "quest-reload-pass.txt" : "quest-pass.txt"),
                "quest=" + quest.Id + " state=Completed remaining=0 legacy=" + legacy);
            Application.Quit(0);
        }

        private void PlaceNear(Transform target, Vector3 offset)
        {
            // Position the test actor at a reachable location. Interaction and dialogue still use input.
            var actor = entry.Actor;
            actor.Motor.Controller.enabled = false;
            Vector3 position = target.position + offset;
            position.y = actor.transform.position.y;
            actor.transform.position = position;
            actor.Motor.Controller.enabled = true;
            Physics.SyncTransforms();
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private void OnDestroy()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
        private static void Fail(string message) { Debug.LogError("[RPG smoke] " + message); Application.Quit(1); }
    }
}
