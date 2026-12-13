using System;
using System.IO;

namespace PlatformerGame
{
    public static class GameSimulation
    {
        internal const int DefaultFrameCount = 8;
        internal const int MaxFrameCount = 600;
        internal const int DefaultJumpFrame = 4;

        public static void Run() => Run(Console.Out);

        public static void Run(TextWriter output) => Run(output, DefaultFrameCount, DefaultJumpFrame);

        internal static void Run(TextWriter output, int frameCount, int jumpFrame)
        {
            output.WriteLine("2D Platformer C# simulation starting...");

            var player = new Player(100f, 200f);
            Rect[] platforms =
            {
                new(80f, 280f, 100f, 20f),
                new(80f, 270f, 100f, 20f)
            };

            output.WriteLine($"Initial Position: ({player.Position.X:F2}, {player.Position.Y:F2})");

            for (int frame = 1; frame <= frameCount; frame++)
            {
                if (frame == jumpFrame)
                {
                    player.Jump();
                }

                var previousBottom = player.BoundingBox.Bottom;
                player.ApplyGravity(0.1f);
                var landed = player.TryLandOnFirst(platforms, previousBottom);

                output.WriteLine(
                    $"Frame {frame}: Position=({player.Position.X:F2}, {player.Position.Y:F2}), " +
                    $"VerticalVelocity={player.Velocity.Y:F2}, Grounded={player.IsGrounded}, Landed={landed}");
            }
        }
    }
}
