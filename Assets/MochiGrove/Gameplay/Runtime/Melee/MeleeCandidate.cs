using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    internal readonly struct MeleeCandidate : IComparable<MeleeCandidate>
    {
        internal readonly MeleeRun Run;
        internal readonly LandingRead? Landing;
        internal readonly ContactRead Contact;
        internal readonly ImpactKey Key;

        internal MeleeCandidate(MeleeRun run, MeleeWindow window, in ContactRead contact)
        {
            Run = run;
            Landing = null;
            Contact = contact;
            Key = new ImpactKey(run.Intent.Execution, window.Id, contact.Recipient,
                contact.Kind == ContactKind.Blocker ? contact.FeatureId : null);
        }

        internal MeleeCandidate(in LandingRead landing) =>
            (Run, Landing, Contact, Key) = (null, landing, landing.Contact, landing.Key);

        public int CompareTo(MeleeCandidate other)
        {
            int comparison = Contact.TimeOfImpact.CompareTo(other.Contact.TimeOfImpact);
            if (comparison != 0) return comparison;
            comparison = Order(Contact.Kind).CompareTo(Order(other.Contact.Kind));
            if (comparison != 0) return comparison;
            comparison = MeleeRules.CompareSubject(Key.Execution.Driver, other.Key.Execution.Driver);
            if (comparison != 0) return comparison;
            comparison = Key.Execution.Number.CompareTo(other.Key.Execution.Number);
            if (comparison != 0) return comparison;
            comparison = MeleeRules.CompareSubject(Key.Recipient, other.Key.Recipient);
            if (comparison != 0) return comparison;
            comparison = Contact.Priority.CompareTo(other.Contact.Priority);
            if (comparison != 0) return comparison;
            comparison = StringComparer.Ordinal.Compare(Contact.FeatureId, other.Contact.FeatureId);
            return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(Key.WindowId, other.Key.WindowId);
        }

        private static int Order(ContactKind kind) =>
            kind == ContactKind.Blocker ? 0 : kind == ContactKind.Guard ? 1 : 2;
    }
}
