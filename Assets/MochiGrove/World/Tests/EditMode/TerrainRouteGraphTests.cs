using System.Collections.Generic;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class TerrainRouteGraphTests
    {
        [Test]
        public void BuildsDetourWhenDirectEdgeBecomesBlockedOrUnloaded()
        {
            var start = new Vector3(-5, 0, 0);
            var goal = new Vector3(5, 0, 0);
            var near = new Vector3(-4, 0, 4);
            var far = new Vector3(4, 0, 4);
            var graph = new TerrainRouteGraph(new[] { near, far });
            var route = new List<Vector3>();
            bool direct = true, farLoaded = true;
            bool Traversable(Vector3 a, Vector3 b)
            {
                if (a == start && b == goal) return direct;
                return a == start && b == near || farLoaded && (a == near && b == far || a == far && b == goal);
            }

            Assert.That(graph.TryFind(start, goal, Traversable, route, localDetours: false), Is.True);
            Assert.That(route, Is.EqualTo(new[] { goal }));
            direct = false;
            Assert.That(graph.TryFind(start, goal, Traversable, route, localDetours: false), Is.True);
            Assert.That(route, Is.EqualTo(new[] { near, far, goal }));
            farLoaded = false;
            Assert.That(graph.TryFind(start, goal, Traversable, route, localDetours: false), Is.False);
            Assert.That(route, Is.Empty);
        }
    }
}
