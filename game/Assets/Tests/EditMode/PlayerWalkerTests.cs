using NUnit.Framework;
using Omut.Player;

namespace Omut.Tests
{
    public class PlayerWalkerTests
    {
        [Test]
        public void WalkFrameIndex_IdleWhenStopped()
        {
            Assert.AreEqual(0, PlayerWalker.WalkFrameIndex(0.5f, 5, false, true));
            Assert.AreEqual(0, PlayerWalker.WalkFrameIndex(0.5f, 3, false, false));
        }

        [Test]
        public void WalkFrameIndex_CyclesFourFramesWhenSideExpanded()
        {
            Assert.AreEqual(1, PlayerWalker.WalkFrameIndex(0.00f, 5, true, true));
            Assert.AreEqual(2, PlayerWalker.WalkFrameIndex(0.15f, 5, true, true));
            Assert.AreEqual(3, PlayerWalker.WalkFrameIndex(0.25f, 5, true, true));
            Assert.AreEqual(4, PlayerWalker.WalkFrameIndex(0.38f, 5, true, true));
            Assert.AreEqual(1, PlayerWalker.WalkFrameIndex(0.48f, 5, true, true));
        }

        [Test]
        public void WalkFrameIndex_LegacyThreeSideFrames_UsesIdlePassingBeat()
        {
            Assert.AreEqual(1, PlayerWalker.WalkFrameIndex(0.00f, 3, true, true));
            Assert.AreEqual(0, PlayerWalker.WalkFrameIndex(0.15f, 3, true, true));
            Assert.AreEqual(2, PlayerWalker.WalkFrameIndex(0.28f, 3, true, true));
            Assert.AreEqual(0, PlayerWalker.WalkFrameIndex(0.40f, 3, true, true));
        }

        [Test]
        public void WalkFrameIndex_DownAndUp_AlternatesTwoStepFrames()
        {
            Assert.AreEqual(1, PlayerWalker.WalkFrameIndex(0.00f, 3, true, false));
            Assert.AreEqual(2, PlayerWalker.WalkFrameIndex(0.20f, 3, true, false));
            Assert.AreEqual(1, PlayerWalker.WalkFrameIndex(0.35f, 3, true, false));
        }
    }
}
