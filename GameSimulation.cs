using System;
using System.IO;
using System.Text.Json;

namespace PlatformerGame
{
    internal enum SimulationFormat { Text, Csv, Summary }

    public static class GameSimulation
    {
        internal const int DefaultFrameCount = 8;
        internal const int MaxFrameCount = 600;
        internal const int DefaultJumpFrame = 4;

        public static void Run() => Run(Console.Out);

        public static void Run(TextWriter output) => Run(output, DefaultFrameCount, DefaultJumpFrame);

        internal static void Run(TextWriter output, int frameCount, int jumpFrame, SimulationFormat format = SimulationFormat.Text)
        {
            if (format == SimulationFormat.Csv)
                output.WriteLine("frame,x,y,vertical_velocity,grounded,landed");
            else if (format == SimulationFormat.Text)
                output.WriteLine("2D Platformer C# simulation starting...");

            var player = new Player(100f, 200f);
            Rect[] platforms =
            {
                new(80f, 280f, 100f, 20f),
                new(80f, 270f, 100f, 20f)
            };

            if (format == SimulationFormat.Text) output.WriteLine($"Initial Position: ({player.Position.X:F2}, {player.Position.Y:F2})");

            int contactFrames = 0;
            for (int frame = 1; frame <= frameCount; frame++)
            {
                if (frame == jumpFrame)
                {
                    player.Jump();
                }

                var previousBottom = player.BoundingBox.Bottom;
                player.ApplyGravity(0.1f);
                var landed = player.TryLandOnFirst(platforms, previousBottom);

                if (landed) contactFrames++;
                if (format == SimulationFormat.Summary) continue;
                if (format == SimulationFormat.Csv)
                {
                    output.WriteLine(FormattableString.Invariant(
                        $"{frame},{player.Position.X:F2},{player.Position.Y:F2},{player.Velocity.Y:F2},{(player.IsGrounded ? "true" : "false")},{(landed ? "true" : "false")}"));
                    continue;
                }
                output.WriteLine(
                    $"Frame {frame}: Position=({player.Position.X:F2}, {player.Position.Y:F2}), " +
                    $"VerticalVelocity={player.Velocity.Y:F2}, Grounded={player.IsGrounded}, Landed={landed}");
            }
            if (format == SimulationFormat.Summary)
            {
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    frames = frameCount, contactFrames,
                    x = player.Position.X, y = player.Position.Y,
                    verticalVelocity = player.Velocity.Y, grounded = player.IsGrounded
                }));
            }
        }
    }
}
