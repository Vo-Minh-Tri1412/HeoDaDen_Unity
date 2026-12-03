using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using MochiGrove.TitanMission.Runtime.Betrayal;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.Betrayal
{
    public sealed class SecretDealTests
    {
        private static readonly AgentId Tuxedo = new("tuxedo");
        private static readonly AgentId RichMan = new("rich-man");
        private SecretDealDefinition definition;
        private SecretDealTestWorld world;
        private SecretDeal deal;

        [SetUp]
        public void SetUp()
        {
            world = new SecretDealTestWorld();
            definition = ScriptableObject.CreateInstance<SecretDealDefinition>();
            // TODO(author) Rich man fixture. IDs, keys, conditions, dates and reward are provisional.
            JsonUtility.FromJsonOverwrite(
                @"{""id"":""rich-man-deal"",""offerTextKey"":""TODO.rich-man.offer"",
                  ""acceptConditions"":[""introduction""],
                  ""handoverConditions"":[""village-result"",""village-paid"",""release-ready""],
                  ""alternateHandoverConditions"":[""rich-man-only"",""intercepted""],
                  ""requiredEvidence"":[{""typeId"":""buried-body"",""minimumConfidence"":0.8},
                                       {""typeId"":""footprint"",""minimumConfidence"":0.8}],
                  ""reward"":{""rewardId"":""TODO.reward"",""quantity"":1},
                  ""acceptByTick"":10,""deliverWithinTicks"":30}", definition);
            deal = Create();
            world.Conditions.Add("introduction");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(definition);

        [Test]
        public void VillageMustSucceedPayAndReleaseBeforeRichManReceivesProofAndPays()
        {
            Assert.That(deal.TryAccept("missing-meeting", 10), Is.False);
            world.Conditions.Clear();
            Assert.That(deal.TryAccept("met", 10), Is.False);
            world.Conditions.Add("introduction");
            Assert.That(deal.TryAccept("met", 10), Is.True);
            Assert.That(deal.TryPay(11), Is.False);

            var proofs = new[] { Proof("body", "buried-body"), Proof("track", "footprint") };
            world.Conditions.Add("village-result");
            Assert.That(deal.TryHandover("met", proofs, 20), Is.False);
            world.Conditions.Add("village-paid");
            Assert.That(deal.TryHandover("met", proofs, 20), Is.False);
            Assert.That(world.Handovers, Is.Zero);

            world.Conditions.Add("release-ready");
            Assert.That(deal.TryHandover("met", proofs, 20), Is.True);
            Assert.That(deal.ReadPhase(20), Is.EqualTo(SecretDealPhase.HandedOver));
            Assert.That(deal.TryPay(21), Is.True);
            Assert.That(deal.TryPay(21), Is.True);
            Assert.That(world.Handovers, Is.EqualTo(1));
            Assert.That(world.Rewards, Is.EqualTo(1));
        }

        [Test]
        public void AuthenticDistinctProofOfEachKindMustBelongToTheBeneficiary()
        {
            Assert.That(deal.TryAccept("met", 10), Is.True);
            world.Conditions.UnionWith(new[] { "rich-man-only", "intercepted" });
            var body = Proof("body", "buried-body");
            Assert.That(deal.TryHandover("met", new[] { body }, 20), Is.False);
            Assert.That(deal.TryHandover("met", new[] { body, Proof("body", "footprint") }, 20), Is.False);
            Assert.That(deal.TryHandover("met", new[] { body, Proof("track", "footprint", RichMan) }, 20), Is.False);
            Assert.That(deal.TryHandover("met", new[] { body, Proof("track", "footprint", confidence: 0.5f) }, 20), Is.False);
            world.AuthenticProof = false;
            Assert.That(deal.TryHandover("met", new[] { body, Proof("track", "footprint") }, 20), Is.False);
            Assert.That(world.Handovers, Is.Zero);
            world.AuthenticProof = true;
            Assert.That(deal.TryHandover("met", new[] { body, Proof("track", "footprint") }, 20), Is.True);
        }

        [Test]
        public void DeadlinesApplyBeforeDeliveryAndPendingRewardCanRetryAfterLoad()
        {
            var missedOffer = Create();
            Assert.That(missedOffer.TryAccept("met", 11), Is.False);
            Assert.That(missedOffer.ReadPhase(11), Is.EqualTo(SecretDealPhase.Expired));
            Assert.That(deal.TryAccept("met", 10), Is.True);
            var proofs = new[] { Proof("body", "buried-body"), Proof("track", "footprint") };
            world.Conditions.UnionWith(new[] { "rich-man-only", "intercepted" });
            Assert.That(deal.TryHandover("met", proofs, 41), Is.False);
            world.CanDeliver = false;
            Assert.That(deal.TryHandover("met", proofs, 40), Is.False);
            Assert.That(deal.TryPay(40), Is.False);
            world.CanDeliver = true;
            Assert.That(deal.TryHandover("met", proofs, 40), Is.True);
            world.CanPay = false;
            Assert.That(deal.TryPay(41), Is.False);

            deal = Load(deal, 41);
            Assert.That(deal.TryHandover("met", proofs, 40), Is.True);
            world.CanPay = true;
            Assert.That(deal.TryPay(42), Is.True);
            Assert.That(world.RewardTransaction, Is.EqualTo(deal.CaptureSection().transaction));
            deal = Load(deal, 42);
            Assert.That(deal.TryPay(43), Is.True);
            Assert.That(world.Handovers, Is.EqualTo(1));
            Assert.That(world.Rewards, Is.EqualTo(1));
        }

        private SecretDeal Create() => new("attempt", definition, RichMan, Tuxedo, world);

        private SecretDeal Load(SecretDeal before, long tick)
        {
            var after = Create();
            after.RestoreSection(JsonUtility.FromJson<SecretDealSaveSection>(JsonUtility.ToJson(before.CaptureSection())), tick);
            return after;
        }

        private static ReceivedClaimEvidence Proof(string id, string type, AgentId? recipient = null, float confidence = 1f)
        {
            var observation = new AgentEvidence(id, AgentEvidenceKind.IndirectClue, type, recipient ?? Tuxedo, default,
                new AgentWorldPoint("forest", Vector3.one), 0, StimulusChannel.Sight, confidence, 15, 18);
            Assert.That(ReceivedClaimEvidence.TryObserve(observation, Tuxedo, "rich-man-deal", 14, out var proof), Is.True);
            return proof;
        }
    }
}
