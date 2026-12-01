using System;
using System.Collections;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MochiGrove.Gameplay.Tests.PlayMode
{
    public sealed class WorldObjectRegistryTests
    {
        [UnityTest]
        public IEnumerator SamePrefabHasIndependentIdentityPlacementAndLifetime()
        {
            var root = new GameObject("World");
            var template = new GameObject("Portable object");
            template.SetActive(false);
            var set = new WorldObjectRegistry(root.transform);
            try
            {
                var firstId = Guid.NewGuid();
                var otherId = Guid.NewGuid();
                var first = set.Spawn(firstId, template.transform, Vector3.right);
                var other = set.Spawn(otherId, template.transform, Vector3.left);
                Assert.Throws<InvalidOperationException>(() => set.Spawn(firstId, template.transform, Vector3.zero));
                set.SetPlacement(firstId, null);
                Assert.That(first.gameObject.activeSelf, Is.False);
                Assert.That(other.gameObject.activeSelf, Is.True);
                set.SetPlacement(firstId, Vector3.forward);
                Assert.That(first.position, Is.EqualTo(Vector3.forward));
                Assert.That(other.position, Is.EqualTo(Vector3.left));
                set.Despawn(firstId);
                yield return null;
                Assert.That(first == null, Is.True);
                Assert.That(other != null, Is.True);
                set.Dispose();
                yield return null;
                Assert.That(other == null, Is.True);
                Assert.Throws<ObjectDisposedException>(() => set.Spawn(Guid.NewGuid(), template.transform, Vector3.zero));
            }
            finally
            {
                set.Dispose();
                Object.Destroy(template);
                Object.Destroy(root);
            }
        }
    }
}
