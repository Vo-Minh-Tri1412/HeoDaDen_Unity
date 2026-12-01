using System;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Presentation;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationFootstepVfx : MonoBehaviour
    {
        [SerializeField] private MeadowFootContactVfx left, right;
        private GameplayActor actor;
        internal event Action<FootContact> Shown;

        internal void Bind(GameplayActor target)
        {
            Unbind();
            if (!isActiveAndEnabled || !left || !right || left == right) return;
            actor = target;
            actor.FootPlanted += OnFootPlanted;
        }

        private void OnFootPlanted(FootContact contact)
        {
            (contact.Side == FootSide.Left ? left : right).Play(contact.Position, contact.Normal);
            Shown?.Invoke(contact);
        }

        internal void Unbind()
        {
            if (actor) actor.FootPlanted -= OnFootPlanted;
            actor = null;
            if (left) left.Stop();
            if (right) right.Stop();
        }

        private void OnDisable() => Unbind();
    }
}
