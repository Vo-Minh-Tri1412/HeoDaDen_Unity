using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MochiGrove.Gameplay.Runtime.Input
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Input Bindings")]
    public sealed class GameplayInputBindings : ScriptableObject
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference look;
        [SerializeField] private InputActionReference attack;
        [SerializeField] private InputActionReference aim;
        [SerializeField] private InputActionReference draw;
        [SerializeField] private InputActionReference jump;
        [SerializeField] private InputActionReference sprint;
        [SerializeField] private InputActionReference pause;
        [SerializeField] private InputActionReference dodge;
        public InputActionAsset Actions => actions;
        public InputActionReference Move => move;
        public InputActionReference Look => look;
        public InputActionReference Attack => attack;
        public InputActionReference Aim => aim;
        public InputActionReference Draw => draw;
        public InputActionReference Jump => jump;
        public InputActionReference Sprint => sprint;
        public InputActionReference Pause => pause;
        public InputActionReference Dodge => dodge;
        public void Validate()
        {
            if (actions == null) throw new InvalidOperationException("Input action asset required.");
            foreach (var reference in new[] { move, look, attack, aim, draw, jump, sprint, pause })
                if (reference == null || reference.action == null || reference.action.actionMap.asset != actions)
                    throw new InvalidOperationException("All action references must belong to the configured input asset.");
            if (move.action.actionMap == pause.action.actionMap) throw new InvalidOperationException("Pause must use an always-enabled system map.");
            foreach (var reference in new[] { look, attack, aim, draw, jump, sprint })
                if (reference.action.actionMap != move.action.actionMap) throw new InvalidOperationException("Gameplay actions must share their mode-controlled map.");
            if (dodge && (dodge.action == null || dodge.action.actionMap != move.action.actionMap ||
                dodge.action.type != InputActionType.Button))
                throw new InvalidOperationException("Dodge must be a button in the gameplay action map.");
        }
    }
}
