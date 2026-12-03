using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Agents.Runtime.Letters;
using MochiGrove.Agents.Runtime.Letters.Transport;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Letters
{
    internal sealed class LetterTestWorld : IOrbRouteWorld, ILetterKnowledge, ILetterSnapshotCapture, IWriterRoomLetterBindings
    {
        internal static readonly SubjectRef Tabby = new(SubjectKind.Agent, "tabby", 1);
        internal static readonly SubjectRef Tuxedo = new(SubjectKind.Agent, "tuxedo", 1);
        internal static AgentWorldPoint Point(float x) => new("region", new Vector3(x, 0, 0));
        internal readonly List<LetterCaptureRequest> Captures = new();
        internal readonly Dictionary<string, OrbPayload> Knowledge = new(StringComparer.Ordinal);
        internal readonly List<KnownChoice> Choices = new();
        internal OrbRouteStatus RouteStatus = OrbRouteStatus.Ready;
        internal LetterTruth Condition = LetterTruth.True;
        internal float TargetX = 3;
        internal float? DetourX;
        internal bool Disclose = true, CaptureReady, AllowSharing = true, DeferKnowledge;

        internal CompanionLetters Content(params LetterStorylet[] storylets) => new("attempt", Tabby, Tuxedo, storylets, 30, this);

        internal OrbTransitLane Transit(int delay = 2, int capacity = 16)
        {
            // TODO(author) Fixture route speeds and latency.
            var profile = new OrbTransitProfile(60, 0, delay);
            return new OrbTransitLane("attempt", Tabby, Tuxedo, this, profile, profile, profile, capacity);
        }

        internal LetterInbox Inbox(CompanionLetters content, IOrbDelivery delivery) =>
            new(content, delivery, this, (_, _, _, _) => Condition, Choices.Add, 20);

        internal OrbRouteRead ReadRoute(in OrbMessageRef message, AgentWorldPoint? position)
        {
            float start = message.Sender.Equals(Tabby) ? 0 : TargetX;
            float target = message.Sender.Equals(Tabby) ? TargetX : 0;
            float current = position?.Position.x ?? start;
            float waypoint = DetourX.HasValue && current > DetourX.Value ? DetourX.Value : target;
            return new OrbRouteRead(RouteStatus, Point(start), Point(waypoint), Point(target),
                Math.Abs((double)current - waypoint) + Math.Abs((double)waypoint - target), true);
        }

        public OrbRouteRead Read(in OrbMessageRef message, AgentWorldPoint? position, long tick) => ReadRoute(message, position);
        public bool CanDisclosePosition(in OrbMessageRef message, in SubjectRef viewer, in AgentWorldPoint position, long tick) => Disclose;

        public LetterWriteResult Apply(in OrbReceipt receipt, OrbPayload payload)
        {
            if (DeferKnowledge)
                return LetterWriteResult.Deferred;
            return Knowledge.TryAdd(receipt.Message.MessageId, payload) ? LetterWriteResult.Accepted : LetterWriteResult.AlreadyApplied;
        }

        public bool TryFreeze(in SubjectRef sender, in SubjectRef recipient, IReadOnlyList<string> allowedKinds,
            IReadOnlyList<string> entryIds, long tick, out IReadOnlyList<LetterMapClaim> claims)
        {
            claims = entryIds.Select(id => new LetterMapClaim(id, "patrol", null, Point(4), 2, 0.5f)).ToArray();
            return AllowSharing;
        }

        public bool Request(in LetterCaptureRequest request)
        {
            Captures.Add(request);
            return true;
        }

        public bool IsReady(string captureId) => CaptureReady && Captures.Any(capture => capture.CaptureId == captureId);

        public string TextKey(string storyletId, string text)
        {
            Assert.That(text, Is.EqualTo("TODO(author)"));
            return "letter." + storyletId;
        }

        public LetterCondition ConditionFromId(string value) => new(LetterConditionKind.Mission, value);
        LetterCondition IWriterRoomLetterBindings.Condition(string expression) => ConditionFromId(expression);
        public LetterMediaSlot Media(string reference, LetterMediaKind kind, int index) =>
            new(new LetterAttachment(kind + index.ToString(), kind, reference));
        public StoryletMapClaim Claim(string id, string playerText, string provenance) =>
            new(id, authoredClaim: new LetterMapClaim(id, "patrol", null, Point(8), 2, 0.5f));
        public LetterReplyChoice Reply(string id, string text, string condition, string consequence) =>
            new(id, "letter.reply." + id, condition, consequence);
    }
}
