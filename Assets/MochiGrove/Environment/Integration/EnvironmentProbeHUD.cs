using System.Globalization;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentProbeHUD : MonoBehaviour
    {
        [SerializeField] private EnvironmentWorldHost host;
        [SerializeField] private EnvironmentBody probe;
        [SerializeField] private UnityEngine.UI.Text temperature;
        [SerializeField] private UnityEngine.UI.Text activeNodes;
        [SerializeField] private UnityEngine.UI.Text sources;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Slider liquidFraction;
        [SerializeField] private UnityEngine.UI.Button resetWorld;
        [SerializeField] private EnvironmentThermalEmitter heatEmitter, coldEmitter;
        [SerializeField] private UnityEngine.UI.Button toggleHeat, toggleCold;
        [SerializeField] private string liquidMessage = "Nước lỏng — thử bắn phép băng vào khay NƯỚC";
        [SerializeField] private string mixedMessage = "Đang chuyển pha — tiếp tục quan sát khay NƯỚC";
        [SerializeField] private string solidMessage = "Đã đóng băng — mở Esc để thử nguồn nóng";
        private string[] temperatures, integers;
        private void Awake()
        {
            // Formatting caches are presentation-owned startup allocations; no per-frame numeric strings.
            temperatures = new string[7733];
            for (int i = 0; i < temperatures.Length; ++i) temperatures[i] = ((i - 2732) / 10f).ToString("0.0", CultureInfo.InvariantCulture) + " °C";
        }
        private void Start()
        {
            integers = new string[host.Profile.Snapshot().MaximumActiveNodes + 1];
            for (int i = 0; i < integers.Length; ++i) integers[i] = i.ToString(CultureInfo.InvariantCulture);
        }
        private void OnEnable()
        {
            if (resetWorld != null) resetWorld.onClick.AddListener(ResetWorld);
            if (toggleHeat != null) toggleHeat.onClick.AddListener(ToggleHeat); if (toggleCold != null) toggleCold.onClick.AddListener(ToggleCold);
        }
        private void OnDisable()
        {
            if (resetWorld != null) resetWorld.onClick.RemoveListener(ResetWorld);
            if (toggleHeat != null) toggleHeat.onClick.RemoveListener(ToggleHeat); if (toggleCold != null) toggleCold.onClick.RemoveListener(ToggleCold);
        }
        private void LateUpdate()
        {
            if (host == null || temperature == null || activeNodes == null || sources == null || status == null || liquidFraction == null) return;
            if (!host.Ready) { status.text = host.LastError ?? "Đang chuẩn bị môi trường..."; return; }
            string message = host.LastPreparationError ?? "Quan sát nhiệt độ vật mẫu";
            activeNodes.text = Number(host.Simulation.ActiveNodeCount); sources.text = Number(host.Simulation.ActiveSourceCount);
            if (probe != null && host.TryReadBody(probe, out var state))
            {
                int index = Mathf.RoundToInt((float)state.TemperatureCelsius * 10) + 2732;
                temperature.text = index >= 0 && index < temperatures.Length ? temperatures[index] : "Ngoài khoảng hiển thị";
                liquidFraction.value = (float)state.LiquidFraction;
                if (host.LastPreparationError == null) message = state.Phase == ThermalPhase.Solid ? solidMessage : state.Phase == ThermalPhase.Mixed ? mixedMessage : liquidMessage;
            }
            status.text = message;
            if (resetWorld != null) resetWorld.interactable = host.CanResetWorld;
        }
        private string Number(int value) => value >= 0 && value < integers.Length ? integers[value] : "Vượt khoảng hiển thị";
        private void ResetWorld() { if (host != null && host.CanResetWorld) host.ResetOwnedWorld(); }
        private void ToggleHeat() { if (heatEmitter != null) heatEmitter.SetEmitting(!heatEmitter.Emitting); }
        private void ToggleCold() { if (coldEmitter != null) coldEmitter.SetEmitting(!coldEmitter.Emitting); }
    }
}
