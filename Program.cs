using System;
using System.Globalization;

namespace PlatformerGame
{
    internal static class Program
    {
        private const string Usage =
            "Usage: PlatformerGame [--frames N] (1-600, default 8) or --help.";

        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                GameSimulation.Run();
                return 0;
            }

            if (args.Length == 1 && args[0] == "--help")
            {
                Console.WriteLine(Usage);
                return 0;
            }

            if (args.Length == 2 && args[0] == "--frames" &&
                int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var frames) &&
                frames >= 1 && frames <= GameSimulation.MaxFrameCount)
            {
                GameSimulation.Run(Console.Out, frames);
                return 0;
            }

            Console.Error.WriteLine(Usage);
            return 2;
        }
    }
}
