using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    internal sealed class DamageNumberPool
    {
        private readonly TextMesh[] labels = new TextMesh[24];
        private readonly TextMesh[] outlines = new TextMesh[24];
        private readonly Vector3[] origins = new Vector3[24];
        private readonly float[] starts = new float[24];
        private readonly float[] scales = new float[24];
        private int next;

        internal void Show(Transform parent, Vector3 point, string value, Color color, bool lethal)
        {
            int index = next;
            next = (next + 1) % labels.Length;
            if (!labels[index])
            {
                // The sandbox has no HUD asset dependency in Gameplay.Runtime. Keep these world labels pooled.
                labels[index] = Label(parent, "Damage number");
                outlines[index] = Label(labels[index].transform, "Number shadow");
                outlines[index].transform.localPosition = new Vector3(.035f, -.035f, .01f);
            }
            var label = labels[index];
            label.text = outlines[index].text = value;
            label.color = color;
            origins[index] = point + new Vector3(Random.Range(-.25f, .25f), .3f, 0);
            label.transform.position = origins[index];
            starts[index] = Time.unscaledTime;
            scales[index] = lethal ? 1.25f : 1;
            label.gameObject.SetActive(true);
        }

        internal void Step(Transform camera)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                if (!label || !label.gameObject.activeSelf) continue;
                float age = Time.unscaledTime - starts[i];
                if (age >= .75f)
                {
                    label.gameObject.SetActive(false);
                    continue;
                }
                float t = 1 - age / .75f;
                label.transform.SetPositionAndRotation(origins[i] + Vector3.up * (.85f * (1 - t * t * t)), camera.rotation);
                label.transform.localScale = Vector3.one * (scales[i] * Mathf.Lerp(1.25f, 1, age / .11f));
                float alpha = Mathf.Clamp01((.75f - age) / .25f);
                Color color = label.color;
                color.a = alpha;
                label.color = color;
                outlines[i].color = new Color(.043f, .063f, .094f, alpha);
            }
        }

        internal void Hide()
        {
            foreach (var label in labels)
                if (label) label.gameObject.SetActive(false);
        }

        private static TextMesh Label(Transform parent, string name)
        {
            var label = new GameObject(name).AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.fontSize = 48;
            label.characterSize = .075f;
            label.fontStyle = FontStyle.Bold;
            label.anchor = TextAnchor.MiddleCenter;
            return label;
        }
    }
}
