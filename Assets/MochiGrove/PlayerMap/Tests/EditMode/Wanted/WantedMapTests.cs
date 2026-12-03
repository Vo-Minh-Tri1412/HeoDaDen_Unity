using System;
using System.Collections.Generic;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using MochiGrove.PlayerMap.Runtime.Wanted;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.PlayerMap.Tests.EditMode.Wanted
{
    public sealed class WantedMapTests
    {
        [Test]
        public void HudAndHoverSeeCurrentPostEvenWithoutPlayerObservations()
        {
            var knowledge = new Dictionary<string, int> { ["north"] = 1, ["south"] = 0 };
            var map = new WantedMap<int>(new[] { Zone("north", 0), Zone("south", 10) }, post => knowledge[post]);
            Assert.That(map.TryReadAt("valley", new Vector2(4, 3), out var hud), Is.True);
            Assert.That(hud.Zone.PostId, Is.EqualTo("north"));
            Assert.That(hud.Knowledge, Is.EqualTo(1));

            knowledge["north"] = 2;
            Assert.That(map.TryReadAt("valley", new Vector2(4, 3), out var hover), Is.True);
            Assert.That(hover.Knowledge, Is.EqualTo(2));
            Assert.That(hover.Zone, Is.SameAs(hud.Zone));
            Assert.That(map.TryReadAt("valley", new Vector2(11, 3), out var nextHud), Is.True);
            Assert.That(nextHud.Zone.PostId, Is.EqualTo("south"));
            Assert.That(nextHud.Knowledge, Is.Zero);
            Assert.That(map.TryReadAt("valley", new Vector2(25, 3), out _), Is.False);
            Assert.That(map.TryReadAt("coast", new Vector2(4, 3), out _), Is.False);
        }

        [Test]
        public void SharedBoundaryUsesPriorityThenPostIdAndAgreesWithPaintOrder()
        {
            var outer = Zone("zeta", 0);
            var left = Zone("alpha", 0, priority: 2);
            var right = Zone("beta", 10, priority: 2);
            var map = new WantedMap<string>(new[] { right, left, outer }, post => post);
            var overlays = new List<PostZone>();

            map.CollectOverlays("valley", overlays);
            Assert.That(overlays, Is.EqualTo(new[] { outer, right, left }));
            Assert.That(map.TryReadAt("valley", new Vector2(10, 4), out var read), Is.True);
            Assert.That(read.Knowledge, Is.EqualTo("alpha"));
            Assert.That(read.Zone.Affiliation, Is.EqualTo(MapAffiliation.Guard));
            Assert.That(read.Zone.NameKey, Is.EqualTo("post.alpha"));
            Assert.That(read.Zone.VertexCount, Is.EqualTo(4));

            map.CollectOverlays("coast", overlays);
            Assert.That(overlays, Is.Empty);
        }

        [Test]
        public void ConcaveZoneExcludesTheEmptyPartOfItsBounds()
        {
            var concave = new PostZone("bend", "valley", "post.bend", MapAffiliation.Guard, 0,
                new[] { new Vector2(0, 0), new Vector2(6, 0), new Vector2(6, 2),
                    new Vector2(2, 2), new Vector2(2, 6), new Vector2(0, 6) });
            var map = new WantedMap<bool>(new[] { concave }, _ => true);

            Assert.That(map.TryReadAt("valley", new Vector2(1, 4), out _), Is.True);
            Assert.That(map.TryReadAt("valley", new Vector2(4, 1), out _), Is.True);
            Assert.That(map.TryReadAt("valley", new Vector2(4, 4), out _), Is.False);
            Assert.That(map.TryReadAt("valley", new Vector2(float.NaN, 0), out _), Is.False);
        }

        [Test]
        public void InvalidAndDuplicatePolygonsAreRejected()
        {
            var crossed = new PostZone("crossed", "valley", "post.crossed", MapAffiliation.Guard, 0,
                new[] { new Vector2(0, 0), new Vector2(4, 4), new Vector2(0, 4), new Vector2(3, 0) });

            Assert.Throws<ArgumentException>(() => new WantedMap<bool>(new[] { crossed }, _ => true));
            Assert.Throws<ArgumentException>(() => new WantedMap<bool>(new[] { Zone("post", 0), Zone("post", 5) },
                _ => true));
        }

        private static PostZone Zone(string post, float west, int priority = 0) =>
            new(post, "valley", "post." + post, MapAffiliation.Guard, priority,
                new[] { new Vector2(west, 0), new Vector2(west + 10, 0),
                    new Vector2(west + 10, 10), new Vector2(west, 10) });
    }
}
