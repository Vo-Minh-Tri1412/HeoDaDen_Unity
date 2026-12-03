using System;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueCondition
    {
        [SerializeField] private DialoguePredicate predicate;
        [SerializeField] private string operandId;
        [SerializeField] private DialogueRole subjectRole;
        [SerializeField] private bool negated;

        public DialoguePredicate Predicate => predicate;
        public string OperandId => operandId;
        public DialogueRole SubjectRole => subjectRole;
        public bool Negated => negated;

        public DialogueCondition(DialoguePredicate predicate, string operandId, DialogueRole subjectRole = DialogueRole.Initiator, bool negated = false)
        {
            this.predicate = predicate;
            this.operandId = operandId;
            this.subjectRole = subjectRole;
            this.negated = negated;
        }
    }
}
