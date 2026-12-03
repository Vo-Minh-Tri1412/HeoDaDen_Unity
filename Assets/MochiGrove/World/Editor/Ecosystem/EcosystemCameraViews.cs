using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    internal sealed class EcosystemCameraViews
    {
        private readonly Camera camera;
        private readonly TerrainField field;
        private readonly EcosystemScatter scatter;
        private readonly bool validateEyeLevel;
        private readonly string folder;
        private readonly Dictionary<string, float[]> baseline = new(StringComparer.Ordinal);
        private readonly List<string> poses = new();

        public EcosystemCameraViews(Camera camera, TerrainField field, EcosystemScatter scatter, bool validateEyeLevel, string folder)
        {
            this.camera = camera;
            this.field = field;
            this.scatter = scatter;
            this.validateEyeLevel = validateEyeLevel;
            this.folder = folder;
            string path = System.Environment.GetEnvironmentVariable("MOCHI_ECOSYSTEM_CAMERAS");
            if (string.IsNullOrWhiteSpace(path)) return;
            foreach (string row in File.ReadLines(path))
            {
                var columns = row.Split(',');
                if (columns.Length != 10) throw new InvalidDataException("Invalid camera pose in " + path);
                baseline.Add(columns[0], columns.Skip(1).Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray());
            }
        }

        public void Shot(string name, Vector3 position, Vector3 target, float projection, bool eyeLevel = false, bool orthographic = false)
        {
            var rotation = orthographic ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.LookRotation(target - position);
            if (baseline.TryGetValue(name, out var original))
            {
                position = new Vector3(original[0], original[1], original[2]);
                rotation = new Quaternion(original[3], original[4], original[5], original[6]);
                orthographic = original[7] == 1f;
                projection = original[8];
            }
            if (eyeLevel && validateEyeLevel) FindClearView(ref position, ref rotation);
            camera.orthographic = orthographic;
            if (orthographic) camera.orthographicSize = projection;
            else camera.fieldOfView = projection;
            camera.transform.SetPositionAndRotation(position, rotation);
            float[] values = { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w,
                orthographic ? 1 : 0, projection };
            poses.Add(name + "," + string.Join(",", values.Select(v => v.ToString("R", CultureInfo.InvariantCulture))));
            EcosystemSliceBuilder.Capture(camera, Path.Combine(folder, name), orthographic ? 1400 : 1920, orthographic ? 1400 : 1080);
        }

        public void WriteCameraPoses() => File.WriteAllLines(Path.Combine(folder, "cameras.csv"), poses);

        private void FindClearView(ref Vector3 position, ref Quaternion rotation)
        {
            Vector3 anchor = position;
            var desired = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
            float bestScore = float.NegativeInfinity;
            for (int z = -32; z <= 32; z += 4)
            for (int x = -32; x <= 32; x += 4)
            {
                var candidate = anchor + new Vector3(x, 0, z);
                float slope = Vector3.Angle(Vector3.up, field.Normal(candidate.x, candidate.z));
                if (slope > 34f || scatter.HasSolidFootprint(candidate.x, candidate.z, 1.5f)) continue;
                candidate.y = field.Height(candidate.x, candidate.z) + 1.75f;
                for (int turn = -3; turn <= 3; turn++)
                {
                    var direction = Quaternion.Euler(0, turn * 24f, 0) * desired;
                    var middle = candidate + direction * 25f;
                    float pitch = Mathf.Clamp((field.Height(middle.x, middle.z) + 2f - candidate.y) / 25f, -0.21f, 0.17f);
                    direction.y = pitch;
                    float reach = 6f;
                    for (; reach <= 34f; reach += 2f)
                    {
                        var p = candidate + direction * reach;
                        if (p.y < field.Height(p.x, p.z) + 0.45f || scatter.HasSolidFootprint(p.x, p.z, 0.35f)) break;
                    }
                    if (reach < 12f) continue;
                    float score = reach - Mathf.Abs(turn) * 3f - new Vector2(x, z).magnitude * 0.42f - slope * 0.1f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    position = candidate;
                    rotation = Quaternion.LookRotation(direction);
                }
            }
            if (!float.IsNegativeInfinity(bestScore)) return;
            position.y = field.Height(anchor.x, anchor.z) + 2f;
            rotation = Quaternion.LookRotation(desired);
            Debug.LogWarning("Could not find a clear eye-level ecosystem review view near " + anchor);
        }
    }
}
