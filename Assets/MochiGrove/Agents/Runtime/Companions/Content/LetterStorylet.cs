using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public sealed class LetterStorylet
    {
        public string Id { get; }
        public string TextKey { get; }
        public int Revision { get; }
        public int Priority { get; }
        public int CooldownDays { get; }
        public bool Once { get; }
        public IReadOnlyList<IReadOnlyList<LetterCondition>> ConditionGroups { get; }
        public IReadOnlyList<LetterMediaSlot> Media { get; }
        public IReadOnlyList<StoryletMapClaim> Claims { get; }
        public IReadOnlyList<LetterReplyChoice> Choices { get; }

        public LetterStorylet(string id, int revision, string textKey,
            IEnumerable<IEnumerable<LetterCondition>> conditionGroups = null, IEnumerable<LetterMediaSlot> media = null,
            IEnumerable<StoryletMapClaim> claims = null, IEnumerable<LetterReplyChoice> choices = null,
            int priority = 20, int cooldownDays = 1, bool once = false)
        {
            if (!InformationReadings.HasId(id) || !InformationReadings.HasId(textKey) || revision <= 0 ||
                priority < 0 || priority > 100 || cooldownDays < 0 || cooldownDays > 30)
                throw new ArgumentException("Invalid storylet identity or selection rules.");

            var groups = conditionGroups?.Select(group => (IReadOnlyList<LetterCondition>)Array.AsReadOnly(group.ToArray())).ToArray()
                ?? Array.Empty<IReadOnlyList<LetterCondition>>();
            if (groups.Length > 3 || groups.Any(group => group.Count == 0 || group.Count > 6))
                throw new ArgumentException("Invalid storylet condition groups.");
            ConditionGroups = Array.AsReadOnly(groups);

            Media = ReadItems(media, 3, slot => slot.Attachment.SlotId);
            Claims = ReadItems(claims, 4, claim => claim.Id);
            Choices = ReadItems(choices, 4, choice => choice.Id);
            int clips = Media.Count(slot => slot.Attachment.Kind == LetterMediaKind.AuthoredClip);
            if (clips > 1 || Media.Count - clips > 2)
                throw new ArgumentException("A storylet can carry two images and one clip.");
            (Id, Revision, TextKey, Priority, CooldownDays, Once) = (id, revision, textKey, priority, cooldownDays, once);
        }

        private static IReadOnlyList<T> ReadItems<T>(IEnumerable<T> source, int maximum, Func<T, string> id) where T : class
        {
            var items = source?.ToArray() ?? Array.Empty<T>();
            if (items.Length > maximum || items.Any(item => item == null) ||
                items.Select(id).Distinct(StringComparer.Ordinal).Count() != items.Length)
                throw new ArgumentException("Invalid storylet children.");
            return Array.AsReadOnly(items);
        }
    }
}
