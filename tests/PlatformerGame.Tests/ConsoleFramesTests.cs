using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace PlatformerGame.Tests
{
    public sealed class ConsoleFramesTests
    {
        [Theory]
        [InlineData(0, 8)]
        [InlineData(1, 1)]
        [InlineData(12, 12)]
        [InlineData(600, 600)]
        public async Task ConsoleRunsRequestedNumberOfFrames(int requested, int expected)
        {
            var args = requested == 0 ? Array.Empty<string>() : new[] { "--frames", requested.ToString() };
            var result = await RunConsole(args);
            Assert.Equal(0, result.ExitCode);
            Assert.Empty(result.Error);
            Assert.Equal(expected, Regex.Matches(result.Output, @"(?m)^Frame [0-9]+:").Count);
            Assert.Contains($"Frame {expected}:", result.Output);
        }

        [Fact]
        public async Task HelpDoesNotRunSimulation()
        {
            var result = await RunConsole("--help");
            Assert.Equal(0, result.ExitCode);
            Assert.Empty(result.Error);
            Assert.Contains("--frames", result.Output);
            Assert.DoesNotContain("Initial Position", result.Output);
        }

        [Theory]
        [InlineData("--frames", "0")]
        [InlineData("--frames", "601")]
        [InlineData("--frames", "1.5")]
        [InlineData("--frames")]
        [InlineData("--other")]
        [InlineData("--frames", "1", "--extra")]
        public async Task InvalidArgumentsDoNotRunSimulation(params string[] args)
        {
            var result = await RunConsole(args);
            Assert.Equal(2, result.ExitCode);
            Assert.Empty(result.Output);
            Assert.Contains("--frames", result.Error);
        }

        [Fact]
        public async Task JumpFrameCanDemonstrateBufferingAndDisableJump()
        {
            var buffered = await RunConsole("--jump-frame", "3", "--frames", "4");
            Assert.Equal(0, buffered.ExitCode);
            Assert.Empty(buffered.Error);
            Assert.Matches(@"(?m)^Frame 3: .*VerticalVelocity=-360[.,]00, Grounded=False, Landed=True\r?$", buffered.Output.TrimEnd());

            var noJump = await RunConsole("--frames", "4", "--jump-frame", "0");
            Assert.Equal(0, noJump.ExitCode);
            Assert.Empty(noJump.Error);
            Assert.Matches(@"(?m)^Frame 4: .*VerticalVelocity=0[.,]00, Grounded=True, Landed=True$", noJump.Output.TrimEnd());

            var defaultJump = await RunConsole("--frames", "4");
            Assert.Matches(@"(?m)^Frame 4: .*VerticalVelocity=-262[.,]00, Grounded=False, Landed=False$", defaultJump.Output.TrimEnd());
        }

        [Theory]
        [InlineData("--frames", "2", "--jump-frame", "3")]
        [InlineData("--jump-frame", "-1")]
        [InlineData("--jump-frame", "9")]
        [InlineData("--jump-frame", "1", "--jump-frame", "2")]
        [InlineData("--frames", "2", "--frames", "2")]
        [InlineData("--jump-frame")]
        [InlineData("--jump-frame", "1", "--help")]
        public async Task InvalidJumpOptionsDoNotRunSimulation(params string[] args)
        {
            var result = await RunConsole(args);
            Assert.Equal(2, result.ExitCode);
            Assert.Empty(result.Output);
            Assert.Contains("--jump-frame", result.Error);
        }

        private static async Task<(int ExitCode, string Output, string Error)> RunConsole(params string[] args)
        {
            var app = typeof(GameSimulation).Assembly.Location;
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            start.ArgumentList.Add("exec");
            start.ArgumentList.Add("--runtimeconfig");
            start.ArgumentList.Add(Path.ChangeExtension(typeof(ConsoleFramesTests).Assembly.Location, "runtimeconfig.json"));
            start.ArgumentList.Add(app);
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Console did not start.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            try
            {
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
            }
            catch (TimeoutException)
            {
                try
                {
                    if (!process.HasExited) process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (Exception cleanupError) when (
                    cleanupError is InvalidOperationException or Win32Exception or
                        NotSupportedException or TimeoutException)
                {
                    // The child may exit during cleanup. Keep the original test timeout.
                }
                throw;
            }
            return (process.ExitCode, await output, await error);
        }
    }
}
