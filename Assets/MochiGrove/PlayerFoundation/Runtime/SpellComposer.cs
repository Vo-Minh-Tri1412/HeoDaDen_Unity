using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Runtime.Burst;

namespace MochiGrove.PlayerFoundation.Runtime
{
    /// <summary>A point/area delivery composed from an element and a placed or channelled method.</summary>
    public readonly struct PlacedCast
    {
        public string SkillId { get; }
        public IReadOnlyList<WorldInfluenceProfile> Influences { get; }
        public float Radius { get; }
        public float Range { get; }
        public double Seconds { get; }
        public float Mana { get; }
        public float ManaPerSecond { get; }
        public int CooldownTicks { get; }
        public bool Channelled { get; }

        public PlacedCast(string skillId, IReadOnlyList<WorldInfluenceProfile> influences, float radius, float range, double seconds,
            float mana, float manaPerSecond, int cooldownTicks, bool channelled)
        {
            SkillId = skillId; Influences = influences; Radius = radius; Range = range; Seconds = seconds;
            Mana = mana; ManaPerSecond = manaPerSecond; CooldownTicks = cooldownTicks; Channelled = channelled;
        }
    }

    /// <summary>
    /// Element x cast method → concrete delivery. Pure rule, no state: the same element properties are used for
    /// every method so results stay systemic (fire placed on fuel ignites it, cold drawn across water freezes it).
    /// </summary>
    public static class SpellComposer
    {
        public static string SkillId(MagicElement element, CastMethod method) => element.Id + "." + method.Id;

        /// <summary>A data override (special skill) for this pair, if its flag requirement is met.</summary>
        public static bool TryOverride(MagicElement element, CastMethod method, Func<string, bool> hasFlag, out FoundationSpell spell)
        {
            foreach (var entry in element.Overrides)
            {
                if (entry.method != method || !entry.spell) continue;
                if (!string.IsNullOrEmpty(entry.requiredFlag) && (hasFlag == null || !hasFlag(entry.requiredFlag))) continue;
                spell = entry.spell;
                return true;
            }
            spell = null;
            return false;
        }

        /// <summary>Resolve the same authored pairing for prediction, validation and execution.</summary>
        public static AbilityFailure ResolveBurst(MagicElement element, CastMethod method, Func<string, bool> hasFlag,
            out BurstOutcomeProfile outcome)
        {
            outcome = null;
            if (!element || !method || !BurstId.Valid(element.Id) || method.Delivery != CastDelivery.Burst ||
                !method.HasValidBurstSettings)
                return AbilityFailure.InvalidRequest;

            bool requiresOverride = element.PureMana;
            foreach (var entry in element.Overrides)
            {
                if (entry.method != method) continue;
                requiresOverride |= entry.requireBurstOverride;
                if (!entry.burst || entry.spell || !entry.burst.IsValid(method) ||
                    element.PureMana != entry.burst.IsPureMana)
                    return AbilityFailure.InvalidRequest;
                if (!string.IsNullOrEmpty(entry.requiredFlag) && (hasFlag == null || !hasFlag(entry.requiredFlag)))
                    continue;
                if (outcome) return AbilityFailure.InvalidRequest;
                outcome = entry.burst;
            }
            if (outcome) return AbilityFailure.None;
            if (requiresOverride || element.Influences.Count == 0)
                return AbilityFailure.InvalidRequest;
            foreach (var influence in element.Influences)
                if (!influence) return AbilityFailure.InvalidRequest;
            outcome = method.BurstSettings.Radial;
            return AbilityFailure.None;
        }

        public static ProjectileSettings? Projectile(MagicElement element, CastMethod method)
        {
            if (!element || !method || method.Delivery is not (CastDelivery.Drawn or CastDelivery.Aimed) ||
                !element.Drawing || !element.Drawing.Ability) return null;
            return element.CreateDrawing().With(SkillId(element, method), method.BaseMana, method.ManaPerMetre, method.CooldownTicks,
                element.PureMana);
        }

        public static PlacedCast? Placed(MagicElement element, CastMethod method)
        {
            if (!element || !method || method.Delivery is not (CastDelivery.Placed or CastDelivery.Channelled) ||
                element.Influences.Count == 0) return null;
            bool channelled = method.Delivery == CastDelivery.Channelled;
            return new PlacedCast(SkillId(element, method), element.Influences, method.Radius, method.Range,
                method.Seconds, method.BaseMana, channelled ? method.ManaPerSecond : 0, method.CooldownTicks, channelled);
        }
    }
}
