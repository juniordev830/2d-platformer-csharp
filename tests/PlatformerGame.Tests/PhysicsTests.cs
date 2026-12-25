using System;
using PlatformerGame;
using Xunit;

namespace PlatformerGame.Tests
{
    public class PhysicsTests
    {
        [Fact]
        public void LargeFiniteVectorsNormalizeWithoutOverflow()
        {
            var unit = new Vector2D(float.MaxValue, float.MaxValue).Normalize();
            Assert.InRange(unit.X, 0.7070f, 0.7072f);
            Assert.InRange(unit.Y, 0.7070f, 0.7072f);
            Assert.True(float.IsFinite(new Vector2D(1e20f, 1e20f).Magnitude));
        }
        [Fact]
        public void VectorAdditionAndMagnitudeAreCorrect()
        {
            var vector = new Vector2D(3f, 4f) + new Vector2D(1f, 2f);

            Assert.Equal(new Vector2D(4f, 6f), vector);
            Assert.Equal(MathF.Sqrt(52f), vector.Magnitude, 4);
        }

        [Fact]
        public void RectanglesIntersectOnlyWhenTheirAreasOverlap()
        {
            var first = new Rect(0f, 0f, 10f, 10f);
            var overlapping = new Rect(9f, 9f, 5f, 5f);
            var touching = new Rect(10f, 0f, 5f, 5f);

            Assert.True(first.Intersects(in overlapping));
            Assert.False(first.Intersects(in touching));
        }

        [Theory]
        [InlineData(0f, 4f)]
        [InlineData(4f, 0f)]
        [InlineData(0f, 0f)]
        public void RectanglesWithNoAreaNeverIntersect(float width, float height)
        {
            var outer = new Rect(0f, 0f, 10f, 10f);
            var marker = new Rect(3f, 3f, width, height);
            Assert.False(outer.Intersects(in marker));
            Assert.False(marker.Intersects(in outer));
        }

        [Fact]
        public void RoundedBoundsWithNoRepresentableAreaNeverIntersect()
        {
            var outer = new Rect(1e10f - 4096f, 0f, 8192f, 10f);
            var collapsed = new Rect(1e10f, 3f, 1f, 2f);
            Assert.Equal(collapsed.X, collapsed.Right);
            Assert.False(outer.Intersects(in collapsed));
            Assert.False(collapsed.Intersects(in outer));
        }

        [Fact]
        public void RectangleRejectsNegativeDimensions()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Rect(0f, 0f, -1f, 10f));
        }

        [Fact]
        public void JumpAppliesUpwardVelocityAndGravityChangesIt()
        {
            var player = new Player(10f, 20f);

            player.ApplyGravity(0.1f);
            Assert.True(player.Velocity.Y > 0f);

            var platform = new Rect(-10f, 80f, 100f, 20f);
            for (var i = 0; i < 10 && !player.IsGrounded; i++)
            {
                var previousBottom = player.BoundingBox.Bottom;
                player.ApplyGravity(0.1f);
                player.TryLandOn(in platform, previousBottom);
            }

            Assert.True(player.IsGrounded);
            player.Jump();
            Assert.True(player.Velocity.Y < 0f);
            Assert.False(player.IsGrounded);
        }

        [Fact]
        public void HorizontalMovementClampsInputAndKeepsBoundingBoxInSync()
        {
            var player = new Player(10f, 20f);

            player.MoveHorizontal(2f, 0.5f);
            Assert.Equal(130f, player.Position.X);
            Assert.Equal(player.Position.X, player.BoundingBox.X);

            player.MoveHorizontal(-2f, 0.25f);
            Assert.Equal(70f, player.Position.X);
        }

        [Fact]
        public void HorizontalMovementRejectsInvalidDeltaTime()
        {
            var player = new Player(0f, 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => player.MoveHorizontal(1f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => player.MoveHorizontal(float.NaN, 0.1f));
        }

        [Fact]
        public void NegativeDeltaTimeIsRejected()
        {
            var player = new Player(0f, 0f);

            Assert.Throws<ArgumentOutOfRangeException>(() => player.ApplyGravity(-0.1f));
        }
        [Fact]
        public void PhysicsOverflowIsRejectedWithoutMutatingPlayerState()
        {
            var player = new Player(1f, 2f);
            var originalPosition = player.Position;
            var originalVelocity = player.Velocity;

            Assert.Throws<OverflowException>(() => player.ApplyGravity(float.MaxValue));
            Assert.Equal(originalPosition, player.Position);
            Assert.Equal(originalVelocity, player.Velocity);
        }

        [Fact]
        public void RectangleRejectsOverflowingBounds()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Rect(float.MaxValue, 0f, float.MaxValue, 1f));
        }

        [Fact]
        public void BoundingBoxReflectsPositionUpdates()
        {
            var player = new Player(10f, 20f);
            Assert.Equal(10f, player.BoundingBox.X);
            Assert.Equal(20f, player.BoundingBox.Y);

            player.ApplyGravity(0.1f);
            Assert.Equal(player.Position.X, player.BoundingBox.X);
            Assert.Equal(player.Position.Y, player.BoundingBox.Y);

            var platform = new Rect(0f, 50f, 100f, 20f);
            var previousBottom = player.BoundingBox.Bottom;
            player.ApplyGravity(0.1f);
            player.TryLandOn(in platform, previousBottom);

            Assert.Equal(player.Position.X, player.BoundingBox.X);
            Assert.Equal(player.Position.Y, player.BoundingBox.Y);
        }
    }
}
