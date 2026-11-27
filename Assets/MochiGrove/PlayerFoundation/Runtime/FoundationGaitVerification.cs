using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.PlayerFoundation.Runtime
{
    internal sealed class FoundationGaitVerification
    {
        private readonly PlayerFoundationHost host;
        private readonly Keyboard keyboard;
        private readonly ThirdPersonView view;
        private readonly string output;
        private readonly Func<bool, string, bool> check;
        private readonly List<string> rows = new List<string>
        {
            "phase,source,frame,dspSeconds,simulationSeconds,strideIndex,side,movementBlend,soleGap,grounded,x,y,z,bootMeshGap,footPixelX,footPixelY"
        };
        private readonly List<FootContact> contacts = new List<FootContact>();
        private readonly int[] counts = new int[3];
        private string phase = "start";
        private bool airborneCue;
        private bool framedWalk, framedRun;
        private int measuredBoots;
        private float maximumBootGap;
        private SkinnedMeshRenderer skin;
        private Mesh baked;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private int frames;

        internal FoundationGaitVerification(PlayerFoundationHost host, Keyboard keyboard, ThirdPersonView view, string output,
            Func<bool, string, bool> check)
        {
            this.host = host;
            this.keyboard = keyboard;
            this.view = view;
            this.output = output;
            this.check = check;
        }

        internal IEnumerator Run()
        {
            if (!check(host.AudioPresenter && host.FootstepVfx, "audio and VFX footstep presenters bound")) yield break;
            skin = host.Actor.ModelRoot.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!check(skin, "Knight skinned mesh available for boot support verification")) yield break;
            baked = new Mesh();
            host.Actor.FootPlanted += OnContact;
            host.AudioPresenter.FootstepPlayed += OnAudio;
            host.FootstepVfx.Shown += OnVfx;
            int width = Screen.width, height = Screen.height;
            FullScreenMode screenMode = Screen.fullScreenMode;
            try
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                view.Rotate(new Vector2(0, -75));
                yield return new WaitForSecondsRealtime(.35f);
                phase = "walk";
                SetKeys(Key.D);
                yield return CaptureFor(1.65);
                if (!check(contacts.Count >= 4 && contacts.Any(foot => foot.Side == FootSide.Left) &&
                    contacts.Any(foot => foot.Side == FootSide.Right), "walk emits contacts from both feet")) yield break;

                phase = "walk-to-run";
                SetKeys(Key.D, Key.LeftShift);
                int walking = contacts.Count;
                yield return CaptureFor(1.48);
                if (!check(contacts.Count - walking >= 4 &&
                    contacts.Zip(contacts.Skip(1), (first, second) => first.StrideIndex < second.StrideIndex).All(value => value) &&
                    contacts.All(foot => (foot.StrideIndex % 2 == 0) == (foot.Side == FootSide.Left)),
                    "walk/run blend preserves phase and alternation across presented steps")) yield break;

                phase = "pause";
                SetKeys(Key.I);
                yield return null;
                yield return null;
                int beforePause = contacts.Count;
                SetKeys();
                yield return new WaitForSecondsRealtime(.35f);
                if (!check(host.State.Panel == PlayerPanel.Inventory && contacts.Count == beforePause,
                        "pause suppresses foot contacts")) yield break;
                phase = "brake";
                SetKeys(Key.Escape);
                yield return null;
                yield return null;
                SetKeys();
                yield return new WaitForSecondsRealtime(.5f);
                phase = "idle";
                int stopped = contacts.Count;
                yield return new WaitForSecondsRealtime(.25f);
                if (!check(host.State.Panel == PlayerPanel.None && contacts.Count == stopped,
                        "idle after closing menu stays silent")) yield break;

                phase = "jump";
                SetKeys(Key.D, Key.Space);
                double timeout = Time.realtimeSinceStartupAsDouble + 2;
                while (host.Actor.Motor.Grounded && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
                if (!check(!host.Actor.Motor.Grounded, "jump leaves the ground")) yield break;
                int beforeAir = contacts.Count;
                SetKeys(Key.D);
                while (!host.Actor.Motor.Grounded && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
                if (!check(host.Actor.Motor.Grounded && !airborneCue && contacts.Count == beforeAir,
                        "airborne phase emits no contact")) yield break;

                phase = "land-and-resume";
                yield return CaptureFor(.9);
                if (!check(contacts.Count > beforeAir && counts.All(value => value == contacts.Count),
                        "grounded steps resume with exactly one audio and VFX cue per contact")) yield break;

                phase = "wall-approach";
                var barrier = new GameObject("Verification-only foot contact wall");
                barrier.transform.position = host.Actor.transform.position + Vector3.right * 1.5f + Vector3.up;
                barrier.AddComponent<BoxCollider>().size = new Vector3(.25f, 3, 8);
                try
                {
                    Physics.SyncTransforms();
                    yield return new WaitForSecondsRealtime(.9f);
                    phase = "wall-blocked";
                    int atWall = contacts.Count;
                    yield return new WaitForSecondsRealtime(.45f);
                    if (!check(host.Actor.Motor.HorizontalSpeed < .16f && contacts.Count == atWall,
                            "holding movement against a wall does not generate contacts")) yield break;
                }
                finally { UnityEngine.Object.Destroy(barrier); }
                if (!check(measuredBoots == contacts.Count && maximumBootGap <= .035f && framedWalk && framedRun,
                        $"visible boot contact within 35 mm ({measuredBoots}/{contacts.Count}, {maximumBootGap:F4} m)"))
                    yield break;
            }
            finally
            {
                SetKeys();
                Screen.SetResolution(width, height, screenMode);
                view.Rotate(new Vector2(0, 75));
                UnityEngine.Object.Destroy(baked);
                host.Actor.FootPlanted -= OnContact;
                host.AudioPresenter.FootstepPlayed -= OnAudio;
                host.FootstepVfx.Shown -= OnVfx;
                File.WriteAllLines(Path.Combine(output, "FootContacts.csv"), rows);
            }
        }

        private IEnumerator CaptureFor(double seconds)
        {
            double next = Time.realtimeSinceStartupAsDouble;
            double until = next + seconds;
            while (Time.realtimeSinceStartupAsDouble < until)
            {
                if (Time.realtimeSinceStartupAsDouble >= next)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, $"Gait-{frames++:000}.png"));
                    next = Time.realtimeSinceStartupAsDouble + .10;
                }
                yield return null;
            }
        }

        private void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        private void OnContact(FootContact value)
        {
            contacts.Add(value);
            skin.BakeMesh(baked);
            baked.GetVertices(vertices);
            float lowest = float.PositiveInfinity;
            foreach (var vertex in vertices)
            {
                Vector3 offset = skin.transform.TransformPoint(vertex) - value.Position;
                float vertical = Vector3.Dot(offset, value.Normal);
                if ((offset - value.Normal * vertical).sqrMagnitude < .10f * .10f)
                    lowest = Mathf.Min(lowest, vertical);
            }
            if (float.IsFinite(lowest))
            {
                measuredBoots++;
                maximumBootGap = Mathf.Max(maximumBootGap, Mathf.Abs(lowest));
            }
            Record(value, 0, "contact", lowest);
            if (phase == "walk" && !framedWalk && value.MovementBlend >= .45f)
            {
                framedWalk = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "Boot-Contact-Walk.png"));
            }
            if (phase == "walk-to-run" && !framedRun && value.MovementBlend >= .92f)
            {
                framedRun = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "Boot-Contact-Run.png"));
            }
        }
        private void OnAudio(FootContact value) => Record(value, 1, "audio");
        private void OnVfx(FootContact value) => Record(value, 2, "vfx");

        private void Record(FootContact value, int index, string source, float meshGap = float.NaN)
        {
            ++counts[index];
            var point = value.Position;
            bool grounded = host.Actor.Motor.Grounded;
            airborneCue |= !grounded;
            Vector3 pixel = view.Camera.WorldToScreenPoint(point);
            rows.Add(FormattableString.Invariant(
                $"{phase},{source},{Time.frameCount},{AudioSettings.dspTime:F5},{value.SimulationSeconds:F5},{value.StrideIndex},{value.Side},{value.MovementBlend:F3},{value.Sole.y - point.y:F4},{grounded},{point.x:F3},{point.y:F3},{point.z:F3},{meshGap:F4},{pixel.x:F1},{pixel.y:F1}"));
        }
    }
}
