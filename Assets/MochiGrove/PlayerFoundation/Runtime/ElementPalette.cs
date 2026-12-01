using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Element Palette")]
    public sealed class ElementPalette : ScriptableObject
    {
        [SerializeField] private MagicElement[] slots = Array.Empty<MagicElement>();

        public int Count => slots.Length;
        public MagicElement Get(int slot) => slot >= 1 && slot <= slots.Length ? slots[slot - 1] : null;

        public bool Contains(FoundationSpell spell)
        {
            foreach (var element in slots)
                if (element.Drawing == spell || element.Alternate == spell) return true;
            return false;
        }

        public void Validate(IReadOnlyDictionary<string, FoundationSpell> spells)
        {
            if (slots.Length is < 1 or > 7) throw new InvalidOperationException("Choose one to seven ordered elements.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (!slot || string.IsNullOrEmpty(slot.Id) || string.IsNullOrEmpty(slot.DisplayName) || !ids.Add(slot.Id))
                    throw new InvalidOperationException("Element slots need distinct IDs and names.");
                ValidateSpell(slot.Drawing, spells, utility: false);
                ValidateSpell(slot.Alternate, spells, utility: true);
                if (slot.Drawing && slot.CreateDrawing().WorldInfluences.Count == 0)
                    throw new InvalidOperationException("The drawing needs a world influence: " + slot.name);
            }
        }

        private static void ValidateSpell(FoundationSpell spell, IReadOnlyDictionary<string, FoundationSpell> spells, bool utility)
        {
            if (!spell) return;
            if (string.IsNullOrEmpty(spell.Id) || !spells.TryGetValue(spell.Id, out var known) ||
                known != spell || spell.IsUtility != utility)
                throw new InvalidOperationException("Element action must bind to a compatible catalogue entry: " + spell.name);
        }
    }
}
