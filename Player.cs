using System;

namespace PlatformerGame
{
    /// <summary>Player state and simple frame-based physics for the console prototype.</summary>
    public sealed class Player
    {
        private const float Gravity = 980f;
        private const float JumpVelocity = 360f;
        private const float JumpBufferDuration = 0.12f;
        private const float Width = 20f;
        private const float Height = 30f;

        private Rect _boundingBox;
        private Rect _supportingPlatform;
        private float _jumpBufferRemaining;

        public Vector2D Position { get; private set; }
        public Vector2D Velocity { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool HasBufferedJump => _jumpBufferRemaining > 0f;

        // Cache the bounding box and return by readonly reference to avoid redundant Rect construction
        // and validation overhead on every collision and physics check in the hot path.
        public ref readonly Rect BoundingBox => ref _boundingBox;

        public Player(float x, float y)
        {
            if (!float.IsFinite(x)) throw new ArgumentOutOfRangeException(nameof(x));
            if (!float.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(y));
            Position = new Vector2D(x, y);
            Velocity = Vector2D.Zero;
            _boundingBox = new Rect(x, y, Width, Height);
        }

        /// <summary>
        /// Jumps immediately from a platform. When airborne, buffers the request
        /// briefly so pressing Jump just before landing still triggers a jump.
        /// </summary>
        public void Jump()
        {
            if (!IsGrounded)
            {
                _jumpBufferRemaining = JumpBufferDuration;
                return;
            }
            _jumpBufferRemaining = 0f;
            Velocity = new Vector2D(Velocity.X, -JumpVelocity);
            IsGrounded = false;
        }

        public void MoveHorizontal(float input, float deltaTime)
        {
            if (!float.IsFinite(input) || !float.IsFinite(deltaTime) || deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Input and delta time must be finite; delta time cannot be negative.");
            }

            var direction = Math.Clamp(input, -1f, 1f);
            var nextX = Position.X + direction * 240f * deltaTime;
            if (!float.IsFinite(nextX))
            {
                throw new OverflowException("Horizontal movement produced a non-finite player state.");
            }

            Position = new Vector2D(nextX, Position.Y);
            _boundingBox = Rect.CreateUnchecked(Position.X, Position.Y, Width, Height);
            // Horizontal movement can leave the last resolved support before the next gravity update.
            if (IsGrounded && !OverlapsHorizontally(in _supportingPlatform))
            {
                IsGrounded = false;
            }
        }

        public void ApplyGravity(float deltaTime)
        {
            if (!float.IsFinite(deltaTime) || deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must be finite and non-negative.");
            }

            if (deltaTime == 0f) return;

            var nextVelocityY = Velocity.Y + Gravity * deltaTime;
            var nextY = Position.Y + nextVelocityY * deltaTime;
            if (!float.IsFinite(nextVelocityY) || !float.IsFinite(nextY))
            {
                throw new OverflowException("Physics update produced a non-finite player state.");
            }

            // Consume the buffer only after physics has passed its overflow
            // checks; a rejected frame must not change the player state.
            _jumpBufferRemaining = MathF.Max(0f, _jumpBufferRemaining - deltaTime);
            // Support belongs to the current frame and is restored only by a landing.
            IsGrounded = false;
            Velocity = new Vector2D(Velocity.X, nextVelocityY);
            Position = new Vector2D(Position.X, nextY);
            // Use CreateUnchecked since nextY/Position.X are validated finite and Width/Height are positive constants.
            // Eliminates 8 redundant float validations on every physics step.
            _boundingBox = Rect.CreateUnchecked(Position.X, Position.Y, Width, Height);
        }

        /// <summary>Resolve a landing on a platform when the player's feet cross its top.</summary>
        public bool TryLandOn(in Rect platform, float previousBottom)
        {
            if (!CanLandOn(in platform, previousBottom)) return false;

            LandOn(in platform);
            return true;
        }

        /// <summary>Resolve only the first platform crossed while falling, regardless of collection order.</summary>
        public bool TryLandOnFirst(ReadOnlySpan<Rect> platforms, float previousBottom)
        {
            var first = -1;
            for (var i = 0; i < platforms.Length; i++)
            {
                ref readonly var platform = ref platforms[i];
                if (CanLandOn(in platform, previousBottom) &&
                    (first < 0 || platform.Y < platforms[first].Y))
                {
                    first = i;
                }
            }

            if (first < 0) return false;

            LandOn(in platforms[first]);
            return true;
        }

        private bool CanLandOn(in Rect platform, float previousBottom) =>
            Velocity.Y >= 0f &&
            previousBottom <= platform.Y &&
            _boundingBox.Bottom >= platform.Y &&
            OverlapsHorizontally(in platform);

        private bool OverlapsHorizontally(in Rect platform) =>
            MathF.Min(_boundingBox.Right, platform.Right) >
            MathF.Max(_boundingBox.X, platform.X);

        private void LandOn(in Rect platform)
        {
            Position = new Vector2D(Position.X, platform.Y - Height);
            Velocity = new Vector2D(Velocity.X, 0f);
            // Use CreateUnchecked since platform bounds and player coordinates are already finite and valid.
            _boundingBox = Rect.CreateUnchecked(Position.X, Position.Y, Width, Height);
            _supportingPlatform = platform;
            IsGrounded = true;
            if (_jumpBufferRemaining > 0f)
            {
                // Landing resolves the pending input exactly once, from the
                // platform's top (avoids teleporting below the surface).
                Jump();
            }
        }
    }
}
