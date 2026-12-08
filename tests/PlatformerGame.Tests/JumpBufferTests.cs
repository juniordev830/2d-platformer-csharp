using System;
using PlatformerGame;
using Xunit;

namespace PlatformerGame.Tests
{
    public sealed class JumpBufferTests
    {
        private static readonly Rect Platform = new(0f, 50f, 100f, 15f);

        [Fact]
        public void AirborneJumpShortlyBeforeLandingFiresAfterContact()
        {
            var player = new Player(10f, 0f);
            player.ApplyGravity(0.1f);
            Assert.False(player.IsGrounded);

            player.Jump();
            Assert.True(player.HasBufferedJump);

            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.1f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));

            Assert.False(player.IsGrounded);
            Assert.False(player.HasBufferedJump);
            Assert.True(player.Velocity.Y < 0f);
            Assert.Equal(Platform.Y, player.BoundingBox.Bottom, 3);
        }

        [Fact]
        public void BufferedJumpExpiresBeforeLanding()
        {
            var player = new Player(10f, 0f);
            player.Jump();
            Assert.True(player.HasBufferedJump);

            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.False(player.HasBufferedJump);
            Assert.True(player.TryLandOn(in Platform, previousBottom));

            Assert.True(player.IsGrounded);
            Assert.Equal(0f, player.Velocity.Y);
            Assert.Equal(Platform.Y, player.BoundingBox.Bottom, 3);
        }

        [Fact]
        public void JumpWhileGroundedStillWorksImmediately()
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));
            Assert.True(player.IsGrounded);

            player.Jump();

            Assert.False(player.IsGrounded);
            Assert.False(player.HasBufferedJump);
            Assert.True(player.Velocity.Y < 0f);
        }

        [Fact]
        public void WalkingOffPlatformDoesNotLeaveASecondJumpAvailable()
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));
            Assert.True(player.IsGrounded);

            player.MoveHorizontal(1f, 0.5f);
            previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.05f);
            Assert.False(player.TryLandOn(in Platform, previousBottom));
            Assert.False(player.IsGrounded);

            var fallingSpeed = player.Velocity.Y;
            player.Jump();
            Assert.True(fallingSpeed > 0f);
            Assert.Equal(fallingSpeed, player.Velocity.Y);
            Assert.True(player.HasBufferedJump);
        }

        [Theory]
        [InlineData(0.35f, true)]
        [InlineData(0.375f, false)]
        [InlineData(0.5f, false)]
        public void HorizontalMoveRechecksSupportBeforeSameFrameJump(float step, bool grounded)
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOnFirst(new[] { Platform }, previousBottom));

            var surfaceY = player.Position.Y;
            player.MoveHorizontal(1f, step);

            Assert.Equal(grounded, player.IsGrounded);
            Assert.Equal(surfaceY, player.Position.Y);
            Assert.Equal(0f, player.Velocity.Y);
            player.Jump();

            Assert.Equal(!grounded, player.HasBufferedJump);
            Assert.Equal(grounded, player.Velocity.Y < 0f);
        }

        [Fact]
        public void RejectedMovePreservesSupportAndReturningNeedsALanding()
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));
            var supportedPosition = player.Position;
            Assert.Throws<OverflowException>(() => player.MoveHorizontal(1f, float.MaxValue));
            Assert.Equal(supportedPosition, player.Position);
            Assert.True(player.IsGrounded);

            player.MoveHorizontal(1f, 0.5f);
            player.Jump();
            player.MoveHorizontal(-1f, 0.5f);
            Assert.False(player.IsGrounded);
            Assert.True(player.HasBufferedJump);
            Assert.True(player.TryLandOn(in Platform, player.BoundingBox.Bottom));
            Assert.False(player.HasBufferedJump);
            Assert.True(player.Velocity.Y < 0f);
        }

        [Fact]
        public void StandingStillReestablishesSupportEveryFrame()
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));

            previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.05f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));
            Assert.True(player.IsGrounded);
            Assert.Equal(0f, player.Velocity.Y);
            Assert.Equal(Platform.Y, player.BoundingBox.Bottom, 3);
        }

        [Fact]
        public void ZeroOrRejectedFrameDoesNotClearSupport()
        {
            var player = new Player(10f, 0f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.2f);
            Assert.True(player.TryLandOn(in Platform, previousBottom));
            player.ApplyGravity(0f);
            Assert.True(player.IsGrounded);
            Assert.Throws<OverflowException>(() => player.ApplyGravity(float.MaxValue));
            Assert.True(player.IsGrounded);
        }

        [Fact]
        public void FailedPhysicsUpdateDoesNotConsumePendingInput()
        {
            var player = new Player(10f, 0f);
            player.Jump();
            var originalPosition = player.Position;
            var originalVelocity = player.Velocity;

            Assert.Throws<OverflowException>(() => player.ApplyGravity(float.MaxValue));

            Assert.Equal(originalPosition, player.Position);
            Assert.Equal(originalVelocity, player.Velocity);
            Assert.True(player.HasBufferedJump);
        }

        [Fact]
        public void ZeroDeltaTimeDoesNotConsumeJumpBuffer()
        {
            var player = new Player(10f, 0f);
            player.Jump();
            player.ApplyGravity(0f);
            Assert.True(player.HasBufferedJump);
        }

        [Fact]
        public void BufferedInputDoesNotMovePlayerUntilPlatformContact()
        {
            var player = new Player(10f, 0f);
            var originalPosition = player.Position;
            player.Jump();
            Assert.Equal(originalPosition, player.Position);
            Assert.Equal(0f, player.Velocity.Y);
            Assert.False(player.IsGrounded);
        }
    }
}
