using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Input.Burst
{
    public sealed class BurstInputArbiter
    {
        private readonly int windowMicroseconds;
        private BurstInputIntent? pending;
        private bool suppressed, locked, drawDispatched;
        private int? revision;
        private long lastTime;

        public BurstInputArbiter(int windowMilliseconds)
        {
            if (windowMilliseconds is < 0 or > 200) throw new ArgumentOutOfRangeException(nameof(windowMilliseconds));
            windowMicroseconds = windowMilliseconds * 1000;
        }

        public void Step(in BurstInputFrame frame, List<BurstInputIntent> destination)
        {
            if (frame.TimeMicroseconds < lastTime) throw new ArgumentException("Input time moved backwards.");
            lastTime = frame.TimeMicroseconds;
            bool changed = revision.HasValue && revision.Value != frame.BindingContextRevision;
            revision = frame.BindingContextRevision;
            bool released = !frame.DrawHeld && !frame.InteractHeld && !frame.DedicatedHeld;
            if (!frame.Enabled || changed)
            {
                pending = null;
                locked = drawDispatched = false;
                suppressed = !released;
                return;
            }
            if (locked || suppressed)
            {
                if (locked && drawDispatched && frame.DrawReleased) EmitDrawRelease(frame, destination);
                if (released) locked = suppressed = false;
                return;
            }

            bool drawEdge = frame.DrawPressed;
            bool interactEdge = frame.InteractPressed;
            bool expiredOrReleased = false;
            if (pending.HasValue)
            {
                var first = pending.Value;
                bool firstWasDraw = first.Command == BurstInputCommand.DrawPressed;
                bool firstHeld = firstWasDraw ? frame.DrawHeld && !frame.DrawReleased : frame.InteractHeld;
                expiredOrReleased = !frame.Modifier || !firstHeld ||
                    frame.TimeMicroseconds - first.EdgeTimeMicroseconds > windowMicroseconds;
                if (!expiredOrReleased && frame.DrawHeld && frame.InteractHeld &&
                    (firstWasDraw ? interactEdge : drawEdge))
                {
                    EmitBurst(frame, destination);
                    return;
                }
                if (expiredOrReleased)
                {
                    EmitSingle(first, destination);
                    pending = null;
                }
            }

            if (frame.DedicatedPressed)
            {
                if (drawDispatched && frame.DrawReleased) EmitDrawRelease(frame, destination);
                EmitBurst(frame, destination);
                return;
            }
            if (frame.DrawReleased && drawDispatched && (frame.DrawHeld || !drawEdge || expiredOrReleased))
                EmitDrawRelease(frame, destination);

            if (frame.Modifier && !drawDispatched && !pending.HasValue)
            {
                if (drawEdge && interactEdge && frame.DrawHeld && frame.InteractHeld)
                {
                    EmitBurst(frame, destination);
                    return;
                }
                if (drawEdge && frame.DrawHeld)
                {
                    pending = new BurstInputIntent(BurstInputCommand.DrawPressed, frame.TimeMicroseconds);
                    drawEdge = false;
                }
                else if (interactEdge && frame.InteractHeld)
                {
                    pending = new BurstInputIntent(BurstInputCommand.Interact, frame.TimeMicroseconds);
                    interactEdge = false;
                }
            }

            if (drawEdge)
                EmitSingle(new BurstInputIntent(BurstInputCommand.DrawPressed, frame.TimeMicroseconds), destination);
            if (frame.DrawReleased && !frame.DrawHeld && drawDispatched)
                EmitDrawRelease(frame, destination);
            if (interactEdge)
                EmitSingle(new BurstInputIntent(BurstInputCommand.Interact, frame.TimeMicroseconds), destination);
        }

        private void EmitBurst(in BurstInputFrame frame, List<BurstInputIntent> destination)
        {
            pending = null;
            locked = frame.DrawHeld || frame.InteractHeld || frame.DedicatedHeld;
            destination.Add(new BurstInputIntent(BurstInputCommand.Burst, frame.TimeMicroseconds, frame.ElementId));
        }

        private void EmitSingle(in BurstInputIntent intent, List<BurstInputIntent> destination)
        {
            if (intent.Command == BurstInputCommand.DrawPressed) drawDispatched = true;
            destination.Add(intent);
        }

        private void EmitDrawRelease(in BurstInputFrame frame, List<BurstInputIntent> destination)
        {
            drawDispatched = false;
            destination.Add(new BurstInputIntent(BurstInputCommand.DrawReleased, frame.TimeMicroseconds));
        }
    }
}
