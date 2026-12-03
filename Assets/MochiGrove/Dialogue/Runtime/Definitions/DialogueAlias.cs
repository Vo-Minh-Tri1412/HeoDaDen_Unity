using System;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueAlias
    {
        [SerializeField] private string retiredId;
        [SerializeField] private string currentId;

        public string RetiredId => retiredId;
        public string CurrentId => currentId;

        public DialogueAlias(string retiredId, string currentId)
        {
            this.retiredId = retiredId;
            this.currentId = currentId;
        }
    }
}
