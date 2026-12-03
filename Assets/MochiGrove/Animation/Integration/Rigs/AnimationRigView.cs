using System;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Presentation;
using UnityEngine;

namespace MochiGrove.Animation.Integration.Rigs
{
    public sealed class AnimationRigView
    {
        private readonly IActionAnimation timeline;
        private readonly SubjectRef subject;
        private CharacterPresentation view;
        private bool near;

        public AnimationRigView(IActionAnimation timeline, SubjectRef subject, CharacterPresentation view)
        {
            this.timeline = timeline ?? throw new ArgumentNullException(nameof(timeline));
            this.subject = subject;
            this.view = view ? view : throw new ArgumentNullException(nameof(view));
        }

        public void SetNear(bool value, long tick)
        {
            if (!view || near == value) return;
            near = value;
            view.SetDetail(value);
            timeline.SetCueDemand(subject, value, tick);
        }

        public void Present(CharacterPose pose, double seconds)
        {
            if (near && view) view.Evaluate(pose, seconds);
        }

        public void Detach(long tick)
        {
            if (!view) return;
            timeline.SetCueDemand(subject, false, tick);
            view.SetDetail(false);
            view.ReadTargets(null, null, null);
            view = null;
        }
    }
}
