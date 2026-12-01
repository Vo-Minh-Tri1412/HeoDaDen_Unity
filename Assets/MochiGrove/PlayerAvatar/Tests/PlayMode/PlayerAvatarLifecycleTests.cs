using System.Collections;
using MochiGrove.PlayerAvatar.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace MochiGrove.PlayerAvatar.Tests.PlayMode
{
    public sealed class PlayerAvatarLifecycleTests
    {
        [UnityTest]
        public IEnumerator RepeatedEquipSwapAndResetKeepOnlyOneVisualPerSlot()
        {
            var host = new GameObject("Avatar test host");
            var coat = new GameObject("Field Coat");
            var replacement = new GameObject("Winter Coat");
            try
            {
                var chest = new GameObject("chest").transform;
                chest.SetParent(host.transform, false);
                var view = host.AddComponent<PlayerAvatarView>();
                view.Bind(host.transform);

                Assert.That(view.SetSlot("body", coat), Is.True);
                Assert.That(view.SetSlot("body", coat), Is.True);
                Assert.That(chest.childCount, Is.EqualTo(1));
                var first = chest.GetChild(0).gameObject;

                Assert.That(view.SetSlot("body", replacement), Is.True);
                Assert.That(first.activeSelf, Is.False);
                yield return null;
                Assert.That(chest.childCount, Is.EqualTo(1));
                Assert.That(chest.GetChild(0).name, Is.EqualTo("Winter Coat(Clone)"));

                Assert.That(view.SetSlot("body", null), Is.True);
                yield return null;
                Assert.That(chest.childCount, Is.Zero);

                Assert.That(view.SetSlot("body", coat), Is.True);
                view.ResetVisuals();
                view.ResetVisuals();
                yield return null;
                Assert.That(chest.childCount, Is.Zero);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(coat);
                Object.Destroy(replacement);
            }
        }

        [UnityTest]
        public IEnumerator PreviewCloseAndDisableReleaseTextureAndAllowReopen()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Equipment preview requires a graphics device.");

            var host = new GameObject("Equipment preview test host");
            var model = new GameObject("Preview test model");
            var coat = new GameObject("Preview test coat");
            try
            {
                var chest = new GameObject("chest").transform;
                chest.SetParent(model.transform, false);
                var preview = host.AddComponent<EquipmentAvatarPreview>();
                var first = preview.Open(model, null, 31);
                Assert.That(first, Is.Not.Null);
                Assert.That(first.IsCreated(), Is.True);
                Assert.That(preview.Open(model, null, 31), Is.SameAs(first));
                Assert.That(preview.SetSlot("body", coat), Is.True);

                preview.Close();
                preview.Close();
                Assert.That(first.IsCreated(), Is.False);
                Assert.That(preview.Texture, Is.Null);
                Assert.That(preview.SetSlot("body", null), Is.False);
                yield return null;
                Assert.That(first == null, Is.True);

                var reopened = preview.Open(model, null, 31);
                Assert.That(reopened, Is.Not.Null);
                Assert.That(reopened.IsCreated(), Is.True);
                host.SetActive(false);
                Assert.That(reopened.IsCreated(), Is.False);
                Assert.That(preview.Texture, Is.Null);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(model);
                Object.Destroy(coat);
            }
        }
    }
}
