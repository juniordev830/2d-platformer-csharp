using System;
using System.Globalization;

namespace PlatformerGame
{
    internal static class Program
    {
        private const string Usage =
            "Usage: PlatformerGame [--frames N] [--jump-frame N] [--csv | --summary] or --help. " +
            "Frames: 1-600 (default 8). Jump frame: 0 to disable, otherwise a frame in the run (default 4).";

        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--help")
            {
                Console.WriteLine(Usage);
                return 0;
            }

            int? frameCount = null;
            int? jumpFrame = null;
            var format = SimulationFormat.Text;
            for (int i = 0; i < args.Length;)
            {
                if (args[i] is "--csv" or "--summary")
                {
                    if (format != SimulationFormat.Text) return InvalidArguments();
                    format = args[i] == "--csv" ? SimulationFormat.Csv : SimulationFormat.Summary;
                    i++;
                    continue;
                }
                if (i + 1 >= args.Length ||
                    !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                {
                    return InvalidArguments();
                }

                switch (args[i])
                {
                    case "--frames" when frameCount == null && number >= 1 && number <= GameSimulation.MaxFrameCount:
                        frameCount = number;
                        break;
                    case "--jump-frame" when jumpFrame == null:
                        jumpFrame = number;
                        break;
                    default:
                        return InvalidArguments();
                }
                i += 2;
            }

            var frames = frameCount ?? GameSimulation.DefaultFrameCount;
            if (jumpFrame > frames)
            {
                return InvalidArguments();
            }

            GameSimulation.Run(Console.Out, frames, jumpFrame ?? GameSimulation.DefaultJumpFrame, format);
            return 0;
        }

        private static int InvalidArguments()
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }
    }
}
