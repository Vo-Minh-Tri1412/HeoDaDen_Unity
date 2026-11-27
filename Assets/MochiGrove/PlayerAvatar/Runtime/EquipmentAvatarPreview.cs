using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MochiGrove.PlayerAvatar.Runtime
{
    [DisallowMultipleComponent]
    public sealed class EquipmentAvatarPreview : MonoBehaviour
    {
        private const float DefaultYaw = 28f;
        private const uint PreviewLightMask = 1u << 7;
        private static readonly Vector3 StagePosition = new(0f, -2048f, 0f);
        private GameObject stage;
        private Camera previewCamera;
        private PlayerAvatarView view;
        private RenderTexture target;
        private Vector3 center;
        private float fittedSize;
        private float yaw;
        private float zoom;

        public RenderTexture Texture => target;

        public RenderTexture Open(GameObject modelPrefab, AnimationClip idleClip, int previewLayer,
            GameObject podiumPrefab = null)
        {
            if (target)
                return target;
            if (!modelPrefab || previewLayer < 0 || previewLayer > 31 || !isActiveAndEnabled)
                return null;

            target = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32)
            {
                name = "Equipment Avatar",
                filterMode = FilterMode.Bilinear
            };
            if (!target.Create())
            {
                Close();
                return null;
            }

            // Small point lights and a reserved rendering layer isolate the stage from gameplay.
            stage = new GameObject("Equipment Preview Stage");
            stage.SetActive(false);
            stage.transform.position = StagePosition;
            var model = Instantiate(modelPrefab, stage.transform, false);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (animator)
            {
                animator.enabled = false;
                if (idleClip && idleClip.length > 0f)
                    idleClip.SampleAnimation(animator.gameObject, idleClip.length * .2f);
            }

            stage.SetActive(true);
            PrepareStageObject(model, previewLayer);
            if (podiumPrefab)
                PrepareStageObject(Instantiate(podiumPrefab, stage.transform, false), previewLayer);
            view = stage.AddComponent<PlayerAvatarView>();
            view.Bind(model.transform, PreviewLightMask);

            var bounds = new Bounds(StagePosition + new Vector3(0f, .925f, 0f),
                new Vector3(1.1f, 1.85f, .5f));
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                if (renderer.enabled) bounds.Encapsulate(renderer.bounds);
            center = new Vector3(StagePosition.x, bounds.center.y + .03f, StagePosition.z);
            fittedSize = Mathf.Max(bounds.extents.y * 1.18f, bounds.extents.x * 1.5f);

            var cameraObject = new GameObject("Equipment Camera");
            cameraObject.transform.SetParent(stage.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.cameraType = CameraType.Game;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.cullingMask = 1 << previewLayer;
            previewCamera.nearClipPlane = .1f;
            previewCamera.farClipPlane = 10f;
            previewCamera.orthographic = true;
            previewCamera.targetTexture = target;
            var cameraData = previewCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;

            AddLight("Key", new Vector3(-1.2f, 2.5f, 2f), new Color(1f, .88f, .95f), 4f, previewLayer);
            AddLight("Fill", new Vector3(1.5f, 1.25f, 1.5f), new Color(.55f, .86f, 1f), 2f, previewLayer);
            AddLight("Rim", new Vector3(.7f, 2f, -1.3f), new Color(.92f, .35f, 1f), 3f, previewLayer);
            ResetView();
            return target;
        }

        public bool SetSlot(string slot, GameObject attachmentPrefab) =>
            view && view.SetSlot(slot, attachmentPrefab);

        public void Rotate(float deltaDegrees)
        {
            yaw = Mathf.Repeat(yaw + deltaDegrees, 360f);
            UpdateCamera();
        }

        public void SetZoom(float scale)
        {
            zoom = Mathf.Clamp(scale, .8f, 1.65f);
            UpdateCamera();
        }

        public void ResetView()
        {
            yaw = DefaultYaw;
            zoom = 1f;
            UpdateCamera();
        }

        public void Close()
        {
            if (previewCamera)
            {
                previewCamera.enabled = false;
                previewCamera.targetTexture = null;
            }
            if (stage)
            {
                stage.SetActive(false);
                Destroy(stage);
            }
            if (target)
            {
                target.Release();
                Destroy(target);
            }
            view = null;
            previewCamera = null;
            stage = null;
            target = null;
        }

        private static void PrepareStageObject(GameObject instance, int previewLayer)
        {
            foreach (var node in instance.GetComponentsInChildren<Transform>(true))
                node.gameObject.layer = previewLayer;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.renderingLayerMask = PreviewLightMask;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void AddLight(string label, Vector3 position, Color color, float intensity, int previewLayer)
        {
            var lightObject = new GameObject(label);
            lightObject.transform.SetParent(stage.transform, false);
            lightObject.transform.localPosition = position;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = color;
            light.intensity = intensity;
            light.range = 5f;
            light.cullingMask = 1 << previewLayer;
            light.GetUniversalAdditionalLightData().renderingLayers = PreviewLightMask;
        }

        private void UpdateCamera()
        {
            if (!previewCamera)
                return;
            var direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            previewCamera.transform.position = center + direction * 4f + Vector3.up * .16f;
            previewCamera.transform.LookAt(center, Vector3.up);
            previewCamera.orthographicSize = fittedSize / zoom;
        }

        private void OnDisable() => Close();
    }
}
