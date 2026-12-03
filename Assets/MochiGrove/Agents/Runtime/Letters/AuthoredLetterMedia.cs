using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Letters
{
    public static class AuthoredLetterMedia
    {
        /// <summary>Bind an authored asset catalogue. Storylet conditions select the prepared slots at composition.</summary>
        public static CompanionLetters CreateCorrespondence(string attemptId, SubjectRef author, SubjectRef recipient,
            IEnumerable<LetterStorylet> storylets, int lifetimeTicks, Func<LetterMediaKind, string, bool> hasAsset,
            Func<string, string, string> fallbackImageId = null)
        {
            if (storylets == null)
                throw new ArgumentNullException(nameof(storylets));
            if (hasAsset == null)
                throw new ArgumentNullException(nameof(hasAsset));

            var ready = new List<LetterStorylet>();
            var storyletIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var storylet in storylets)
            {
                if (storylet == null || !storyletIds.Add(storylet.Id))
                    throw new ArgumentException("Duplicate or missing storylet.", nameof(storylets));
                if (!TryBindSlots(storylet, hasAsset, fallbackImageId, out var slots))
                    continue;
                ready.Add(new LetterStorylet(storylet.Id, storylet.Revision, storylet.TextKey, storylet.ConditionGroups,
                    slots, storylet.Claims, storylet.Choices, storylet.Priority, storylet.CooldownDays, storylet.Once));
            }
            return new CompanionLetters(attemptId, author, recipient, ready, lifetimeTicks);
        }

        private static bool TryBindSlots(LetterStorylet storylet, Func<LetterMediaKind, string, bool> hasAsset,
            Func<string, string, string> fallbackImageId, out List<LetterMediaSlot> slots)
        {
            slots = new List<LetterMediaSlot>(storylet.Media.Count);
            LetterMediaSlot clipFallback = null;
            foreach (var slot in storylet.Media)
            {
                var attachment = slot.Attachment;
                if (attachment.Kind != LetterMediaKind.LiveSnapshot && hasAsset(attachment.Kind, attachment.MediaId))
                {
                    slots.Add(slot);
                    continue;
                }

                string fallback = fallbackImageId?.Invoke(storylet.Id, attachment.SlotId);
                if (!HasImage(fallback, hasAsset))
                    fallback = HasImage(slot.FallbackImageId, hasAsset) ? slot.FallbackImageId : null;
                if (fallback != null)
                {
                    var illustration = new LetterAttachment(attachment.SlotId, LetterMediaKind.AuthoredImage, fallback, attachment.CaptionKey);
                    var bound = new LetterMediaSlot(illustration, slot.Required);
                    slots.Add(bound);
                    if (attachment.Kind == LetterMediaKind.AuthoredClip)
                        clipFallback = bound;
                }
                else if (slot.Required)
                    return false;
            }

            // W4b allows two images. A clip's illustration can take a spare image position.
            if (clipFallback != null && slots.Count > 2)
            {
                var optional = clipFallback.Required ? slots.FindLast(slot => !slot.Required) : clipFallback;
                return optional != null && slots.Remove(optional);
            }
            return true;
        }

        private static bool HasImage(string id, Func<LetterMediaKind, string, bool> hasAsset) =>
            InformationReadings.HasId(id) && hasAsset(LetterMediaKind.AuthoredImage, id);
    }
}
