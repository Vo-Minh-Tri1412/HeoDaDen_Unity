using MochiGrove.Gameplay.Runtime.Input;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class InputModeTests
    {
        [Test]
        public void DeltaHasExactlyOneRecipientAndTransitionsDiscardThePendingDelta()
        {
            var cursor = new MemoryCursorBackend();
            using (var router = new InputModeRouter(cursor))
            {
                router.Route(Vector2.zero);
                var camera = router.Route(new Vector2(8, 3));
                Assert.That(camera.Mode, Is.EqualTo(InputMode.Camera));
                Assert.That(camera.Delta, Is.EqualTo(new Vector2(8, 3)));
                var drawing = router.Acquire(InputMode.Drawing);
                Assert.That(router.Route(Vector2.one).Delta, Is.EqualTo(Vector2.zero));
                var stroke = router.Route(new Vector2(4, 5));
                Assert.That(stroke.Mode, Is.EqualTo(InputMode.Drawing));
                Assert.That(stroke.Delta, Is.EqualTo(new Vector2(4, 5)));
                Assert.That(cursor.Lock, Is.EqualTo(CursorLockMode.Locked));
                Assert.That(cursor.Visible, Is.False);
                drawing.Dispose();
                Assert.That(router.Route(Vector2.one).Delta, Is.EqualTo(Vector2.zero));
            }
            Assert.That(cursor.Lock, Is.EqualTo(CursorLockMode.Confined));
            Assert.That(cursor.Visible, Is.True);
        }

        [Test]
        public void CancellingDrawingDoesNotStealTheMenusCursorOrLeaveALease()
        {
            var cursor = new MemoryCursorBackend();
            using (var router = new InputModeRouter(cursor))
                for (int round = 0; round < 20; ++round)
                {
                    var drawing = router.Acquire(InputMode.Drawing);
                    var menu = router.Acquire(InputMode.UI);
                    drawing.Dispose(); drawing.Dispose();
                    Assert.That(router.Mode, Is.EqualTo(InputMode.UI));
                    Assert.That(cursor.Lock, Is.EqualTo(CursorLockMode.None));
                    Assert.That(router.Route(Vector2.one).Delta, Is.EqualTo(Vector2.zero));
                    menu.Dispose();
                    Assert.That(router.Mode, Is.EqualTo(InputMode.Camera));
                    Assert.That(router.ActiveLeaseCount, Is.Zero);
                }
        }
    }
}
