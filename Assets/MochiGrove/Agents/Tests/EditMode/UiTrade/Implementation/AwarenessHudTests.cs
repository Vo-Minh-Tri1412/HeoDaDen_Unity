using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Awareness;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Agents.Tests.EditMode.UiTrade
{
    public sealed class AwarenessHudTests
    {
        private static readonly AgentId Player = new("player");
        private static readonly AgentId Other = new("other");
        private static readonly Vector3 PlayerPosition = new(20, 4, 30);
        private const string Region = "test.region";

        private GameObject root;
        private Camera camera;
        private AwarenessHud hud;
        private Image first;
        private Image second;
        private Image firstFill;
        private Image hit;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Fixture", typeof(RectTransform));
            var edge = (RectTransform)root.transform;
            edge.sizeDelta = new Vector2(200, 100);
            var cameraObject = new GameObject("Camera", typeof(Camera));
            cameraObject.transform.SetParent(edge, false);
            camera = cameraObject.GetComponent<Camera>();
            hud = root.AddComponent<AwarenessHud>();

            first = CreateImage("First", edge);
            firstFill = CreateImage("Detection", first.transform);
            firstFill.type = Image.Type.Filled;
            second = CreateImage("Second", edge);
            var secondFill = CreateImage("Detection", second.transform);
            secondFill.type = Image.Type.Filled;
            hit = CreateImage("Hit", edge);
            hit.rectTransform.sizeDelta = new Vector2(32, 8);
            hud.Bind(camera, edge, new[]
            {
                new AwarenessHudSlot(first.rectTransform, first, firstFill),
                new AwarenessHudSlot(second.rectTransform, second, secondFill)
            }, new AwarenessHudSlot(hit.rectTransform, hit));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [TestCase(0, 1, 0, 50)]
        [TestCase(1, 0, 100, 0)]
        [TestCase(0, -1, 0, -50)]
        public void ObserverProjectsToTheCameraRelativeEdge(int x, int z, int edgeX, int edgeY)
        {
            camera.transform.rotation = Quaternion.Euler(25, 60, 0);
            var point = Quaternion.Euler(0, 60, 0) * new Vector3(x, 0, z);

            Render(10, Attention("watcher", point, AgentAttitude.Normal));

            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(first.rectTransform.localPosition.x, Is.EqualTo(edgeX).Within(0.001f));
            Assert.That(first.rectTransform.localPosition.y, Is.EqualTo(edgeY).Within(0.001f));
            var rotation = first.rectTransform.localRotation * Vector3.up;
            Assert.That(rotation.x, Is.EqualTo(x).Within(0.001f));
            Assert.That(rotation.y, Is.EqualTo(z).Within(0.001f));
        }

        [TestCase(AgentAttitude.Normal)]
        [TestCase(AgentAttitude.Attentive)]
        [TestCase(AgentAttitude.Suspicious)]
        [TestCase(AgentAttitude.Alarmed)]
        [TestCase(AgentAttitude.Hostile)]
        public void AttitudesUseTheirColorAndOnlySuspicionShowsDetectionFill(AgentAttitude attitude)
        {
            Render(10, Attention("watcher", Vector3.forward, attitude));

            var expected = attitude == AgentAttitude.Suspicious ? Color.yellow :
                attitude >= AgentAttitude.Alarmed ? Color.red : Color.white;
            Assert.That(first.color, Is.EqualTo(expected));
            Assert.That(firstFill.fillAmount, Is.EqualTo(attitude == AgentAttitude.Suspicious ? 0.4f : 0f));
        }

        [Test]
        public void SimultaneousObserversRemainVisibleUntilTheirOwnExpiry()
        {
            var calm = Attention("calm", Vector3.left, AgentAttitude.Attentive, expires: 12);
            var suspicious = Attention("suspicious", Vector3.right, AgentAttitude.Suspicious, expires: 11);
            var unrelated = new AgentAttention(new AgentId("unrelated"), Other, Point(Vector3.back),
                AgentAttitude.Hostile, 1f, 10, 100);

            Render(10, calm, unrelated, suspicious);
            Assert.That(first.color, Is.EqualTo(Color.yellow));
            Assert.That(first.rectTransform.localPosition.x, Is.GreaterThan(0));
            Assert.That(second.gameObject.activeSelf, Is.True);
            Assert.That(second.color, Is.EqualTo(Color.white));
            Assert.That(second.rectTransform.localPosition.x, Is.LessThan(0));

            Render(11, calm, unrelated, suspicious);
            Assert.That(first.color, Is.EqualTo(Color.white));
            Assert.That(second.gameObject.activeSelf, Is.False);
            Render(12, calm, unrelated, suspicious);
            Assert.That(first.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void HitTakesPrecedenceAtItsBearingAndFadesWithoutObservers()
        {
            hud.ShowHit(new AwarenessHit(Player, Point(Vector3.left), 10));
            Render(10, Attention("aligned", Vector3.left, AgentAttitude.Hostile),
                Attention("other-bearing", Vector3.right, AgentAttitude.Attentive));

            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(first.rectTransform.localPosition.x, Is.GreaterThan(0));
            Assert.That(second.gameObject.activeSelf, Is.False);
            Assert.That(hit.gameObject.activeSelf, Is.True);
            Assert.That(hit.rectTransform.localPosition.x, Is.LessThan(0));
            Assert.That(hit.rectTransform.sizeDelta.y, Is.EqualTo(8));
            Assert.That(hit.color, Is.EqualTo(new Color(0.55f, 0, 0)));

            Render(25);
            Assert.That(hit.gameObject.activeSelf, Is.True);
            Assert.That(hit.color.a, Is.EqualTo(0.5f).Within(0.001f));
            Render(40);
            Assert.That(hit.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ClearAndDisabledRenderRemoveStaleFeedback()
        {
            var watcher = Attention("watcher", Vector3.forward, AgentAttitude.Suspicious);
            hud.ShowHit(new AwarenessHit(Player, Point(Vector3.back), 10));
            Render(10, watcher);
            hud.Clear();
            Assert.That(hit.gameObject.activeSelf, Is.False);
            Assert.That(first.gameObject.activeSelf, Is.False);
            Render(11);
            Assert.That(hit.gameObject.activeSelf, Is.False);

            hud.ShowHit(new AwarenessHit(Player, Point(Vector3.back), 11));
            Render(11, watcher);
            Assert.That(hit.gameObject.activeSelf, Is.True);
            hud.enabled = false;
            hud.ShowHit(new AwarenessHit(Player, Point(Vector3.back), 12));
            Render(12, watcher);
            Assert.That(hit.gameObject.activeSelf, Is.False);
            Assert.That(first.gameObject.activeSelf, Is.False);

            hud.enabled = true;
            hud.ShowHit(new AwarenessHit(Other, Point(Vector3.back), 12));
            Render(12);
            Assert.That(hit.gameObject.activeSelf, Is.False);
        }

        private void Render(long tick, params AgentAttention[] observers) =>
            hud.Render(Player, Point(Vector3.zero), tick, observers);

        private static AgentAttention Attention(string observer, Vector3 position, AgentAttitude attitude, long expires = 20) =>
            new(new AgentId(observer), Player, Point(position), attitude, 0.4f, 10, expires);

        private static AgentWorldPoint Point(Vector3 offset) => new(Region, PlayerPosition + offset);

        private static Image CreateImage(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            return obj.GetComponent<Image>();
        }
    }
}
