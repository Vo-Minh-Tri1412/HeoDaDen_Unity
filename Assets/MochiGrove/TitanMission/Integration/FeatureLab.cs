using System.Collections;
using System.Collections.Generic;
using System.Text;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.TitanMission.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MochiGrove.TitanMission.Integration
{
    [RequireComponent(typeof(TitanMissionHost))]
    [DefaultExecutionOrder(-100)]
    public sealed class FeatureLab : MonoBehaviour
    {
        [SerializeField] private int index;
        [SerializeField] private Font font;
        [SerializeField] private TMP_Text header, readings;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private Transform[] markers;
        [SerializeField] private ReactiveMatter[] materials;
        [SerializeField] private Transform campfire;
        [SerializeField] private Transform torchTip, tabbyVisual;
        [SerializeField] private ThermalSourceProfile torchHeat;
        [SerializeField] private LineRenderer[] guides;
        private TitanMissionHost host;
        private TMP_FontAsset runtimeFont;
        private bool resetting;
        private float nextSample;
        private int marker = -1;
        private float windStrength;
        private readonly StringBuilder report = new();
        private readonly List<(Transform anchor, string text)> annotations = new();

        public bool OverlayVisible => readings.transform.parent.gameObject.activeSelf;
        public string OverlayText => readings.text;
        internal int Index => index;
        internal bool HasWindControls => index is 1 or 2 or 3 or 5 or 6;
        internal Transform TorchTip => torchTip;
        internal float TorchRadius => torchHeat ? torchHeat.Snapshot().Radius : 0;

        internal void AttachTabby(Transform standIn)
        {
            standIn.GetComponent<Renderer>().enabled = false;
            if (!tabbyVisual) return;
            tabbyVisual.SetParent(standIn, false);
            tabbyVisual.localScale = new Vector3(1 / standIn.localScale.x, 1 / standIn.localScale.y, 1 / standIn.localScale.z);
            tabbyVisual.gameObject.SetActive(true);
        }

        private void Awake()
        {
            host = GetComponent<TitanMissionHost>();
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            // A dynamic font uses the same shipped face as the game UI.
            runtimeFont = TMP_FontAsset.CreateFontAsset(font);
            header.font = readings.font = runtimeFont;
            foreach (var label in labels) label.font = runtimeFont;
            header.text = $"L{index + 1}  {FeatureLabScenes.Names[index]}   |   F9  Overlay   F10  Reset"
                + (index == 3 ? "   F8  Next waypoint" : "")
                + (HasWindControls ? "   F6/F7  Wind −/+" : "");
            SetOverlay(true);
        }

        internal void Seed(MissionSession session)
        {
            if (index == 1)
            {
                session.Data.sandbox.eggOwner = SandboxEggOwner.Ground;
                session.Data.sandbox.eggPosition = new Vector3(1, 0, -2);
            }
            if (campfire)
            {
                session.Data.sandbox.firePosition = campfire.position;
                session.Data.sandbox.fireUntil = 36;
                session.Data.sandbox.fireSequence = 1;
            }
            if (index == 4)
                session.Darken(new Vector3(8, 0, 5), 900);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || resetting) return;
            if (keyboard.f9Key.wasPressedThisFrame) SetOverlay(!OverlayVisible);
            if (keyboard.f10Key.wasPressedThisFrame && host.ShellReady) ResetLab();
            if (HasWindControls && host.ShellReady && (keyboard.f6Key.isPressed || keyboard.f7Key.isPressed))
            {
                var wind = host.Sandbox.Wind;
                float change = keyboard.f7Key.isPressed ? 1 : -1;
                windStrength = Mathf.Clamp01(windStrength + change * Time.unscaledDeltaTime * .75f);
                host.SetLabWind(Vector3.forward * (windStrength * wind.Tuning.MaximumSpeed));
            }
            if (index == 3 && host.ShellReady && keyboard.f8Key.wasPressedThisFrame)
            {
                marker++;
                if (marker == markers.Length)
                {
                    marker = -1;
                    host.ClearWaypoint();
                }
                else
                    host.SetWaypoint(host.Map.WorldToUv(markers[marker].position));
            }
        }

        public void SetOverlay(bool visible)
        {
            readings.transform.parent.gameObject.SetActive(visible);
            nextSample = 0;
            if (visible) return;
            foreach (var label in labels) label.transform.parent.gameObject.SetActive(false);
            foreach (var guide in guides) guide.enabled = false;
        }

        public void ResetLab()
        {
            if (resetting || !host.ShellReady) return;
            resetting = true;
            StartCoroutine(Reload());
        }

        private IEnumerator Reload()
        {
            string path = gameObject.scene.path;
            yield return host.CloseForShell();
            yield return Load(path);
        }

        public static AsyncOperation Load(string path)
        {
#if UNITY_EDITOR
            if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }

        private void LateUpdate()
        {
            if (!OverlayVisible || !host.ShellReady) return;
            if (Time.unscaledTime >= nextSample)
            {
                nextSample = Time.unscaledTime + .15f;
                report.Clear();
                annotations.Clear();
                foreach (var guide in guides) guide.enabled = false;
                host.DescribeLab(report, annotations, materials, guides);
                foreach (var target in markers)
                    annotations.Add((target, target.name));
                readings.text = report.ToString();
                var panel = (RectTransform)readings.transform.parent;
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, readings.preferredHeight + 10);
            }

            var camera = host.View.Camera;
            for (int i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                var box = (RectTransform)label.transform.parent;
                if (i >= annotations.Count || !annotations[i].anchor)
                {
                    box.gameObject.SetActive(false);
                    continue;
                }
                var (anchor, content) = annotations[i];
                var point = camera.WorldToViewportPoint(anchor.position + Vector3.up * .16f);
                bool visible = point.z > 0 && point.x > .07f && point.x < .93f &&
                    point.y > .12f && point.y < .90f;
                box.gameObject.SetActive(visible);
                if (!visible) continue;
                box.anchorMin = box.anchorMax = new Vector2(point.x, point.y);
                box.anchoredPosition = Vector2.zero;
                if (label.text == content) continue;
                label.text = content;
                box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, label.preferredHeight + 8);
            }
        }

        private void OnDestroy()
        {
            if (!runtimeFont) return;
            foreach (var atlas in runtimeFont.atlasTextures) Destroy(atlas);
            Destroy(runtimeFont.material);
            Destroy(runtimeFont);
        }
    }
}

