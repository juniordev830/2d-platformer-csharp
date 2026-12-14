using System.IO;
using Xunit;

namespace PlatformerGame.Tests
{
    public class StackedPlatformTests
    {
        [Fact]
        public void DemoLandsOnTheHigherPlatformFirst()
        {
            using var output = new StringWriter();

            GameSimulation.Run(output);

            var frame = Assert.Single(output.ToString().Split('\n'), line => line.StartsWith("Frame 3:"));
            Assert.Contains($"Position=({100f:F2}, {240f:F2})", frame);
            Assert.Contains("Grounded=True, Landed=True", frame);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FirstSurfaceWinsInEitherOrder(bool higherFirst)
        {
            var player = new Player(10f, 0f);
            var higher = new Rect(0f, 35f, 100f, 10f);
            var lower = new Rect(0f, 38f, 100f, 10f);
            Rect[] platforms = higherFirst ? [higher, lower] : [lower, higher];
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.1f);

            Assert.True(player.TryLandOnFirst(platforms, previousBottom));
            Assert.Equal(higher.Y, player.BoundingBox.Bottom);
            Assert.True(player.IsGrounded);
        }

        [Fact]
        public void PlatformTouchingOnlyTheHorizontalEdgeDoesNotBlockLandingBelow()
        {
            var player = new Player(10f, 0f);
            Rect[] platforms = [new Rect(30f, 35f, 100f, 10f), new Rect(0f, 38f, 100f, 10f)];
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.1f);

            Assert.True(player.TryLandOnFirst(platforms, previousBottom));
            Assert.Equal(platforms[1].Y, player.BoundingBox.Bottom);
        }

        [Fact]
        public void ZeroWidthSurfaceDoesNotInterceptFallOntoPlatform()
        {
            var player = new Player(10f, 0f);
            var marker = new Rect(20f, 35f, 0f, 10f);
            var surface = new Rect(0f, 38f, 100f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.1f);

            Assert.False(player.TryLandOn(in marker, previousBottom));
            Assert.False(player.IsGrounded);
            Assert.True(player.TryLandOnFirst([marker, surface], previousBottom));
            Assert.Equal(surface.Y, player.BoundingBox.Bottom);
        }

        [Fact]
        public void BufferedJumpFiresOnlyFromTheFirstCrossedSurface()
        {
            var player = new Player(10f, 0f);
            Rect[] platforms = [new Rect(0f, 38f, 100f, 10f), new Rect(0f, 35f, 100f, 10f)];
            var previousBottom = player.BoundingBox.Bottom;
            player.Jump();
            player.ApplyGravity(0.1f);

            Assert.True(player.TryLandOnFirst(platforms, previousBottom));
            Assert.Equal(platforms[1].Y, player.BoundingBox.Bottom);
            Assert.True(player.Velocity.Y < 0f);
            Assert.False(player.HasBufferedJump);
            Assert.False(player.IsGrounded);
            Assert.False(player.TryLandOnFirst(platforms, previousBottom));
        }
    }
}
