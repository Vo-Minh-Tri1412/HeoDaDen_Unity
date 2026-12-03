using System;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class PreparedSandboxCheckpointTests
    {
        [Test]
        public void PreparationResultRequiresCandidateIdentityAndNonnegativeTick()
        {
            var candidate = new MissionCheckpoint();

            Assert.Throws<ArgumentNullException>(() => new PreparedSandboxCheckpoint(null, "attempt", 0));
            Assert.Throws<ArgumentException>(() => new PreparedSandboxCheckpoint(candidate, " ", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PreparedSandboxCheckpoint(candidate, "attempt", -1));
        }
    }
}
