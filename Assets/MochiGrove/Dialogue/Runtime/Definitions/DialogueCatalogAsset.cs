using System;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [CreateAssetMenu(menuName = "MochiGrove/Dialogue/Catalog")]
    public sealed class DialogueCatalogAsset : ScriptableObject
    {
        [SerializeField] private DialogueHookDefinition[] hooks = Array.Empty<DialogueHookDefinition>();
        [SerializeField] private DialogueDefinition[] variants = Array.Empty<DialogueDefinition>();
        [SerializeField] private DialogueVoice[] voices = Array.Empty<DialogueVoice>();
        [SerializeField] private DialogueCommand[] commands = Array.Empty<DialogueCommand>();
        [SerializeField] private DialogueAlias[] historyAliases = Array.Empty<DialogueAlias>();

        private void OnValidate()
        {
            // Inspector edits replace the serialized data observed by the next bake.
            var errors = DialogueCatalog.FindErrors(hooks, variants, voices, commands, historyAliases);
            foreach (var error in errors)
                Debug.LogError(error, this);
        }

        public DialogueCatalog Bake() => new DialogueCatalog(hooks, variants, voices, commands, historyAliases);
    }
}
