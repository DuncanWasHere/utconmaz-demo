using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class AsciimationProgramInstance : ProgramInstance {
        public AsciimationProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new AsciiMovieCommandLineAdapter();
        }

        private sealed class AsciiMovieCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "asciimation";
            public string HelpText => "asciimation [--fps value] [--scene intro|crawl|battle|all]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                var fps = 12;
                var scene = "all";

                for (var i = 0; i < context.Arguments.Length; i++) {
                    var arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "asciimation [--fps value] [--scene intro|crawl|battle|all]\n" +
                            "  --fps    Set playback speed.\n" +
                            "  --scene  Choose which sequence to play."
                        );
                    }

                    if (string.Equals(arg, "--fps", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("asciimation: missing value for --fps");
                        }

                        if (!int.TryParse(context.Arguments[++i], out fps)) {
                            return ShellCommandResult.Error("asciimation: invalid fps");
                        }

                        fps = Math.Clamp(fps, 1, 60);
                        continue;
                    }

                    if (string.Equals(arg, "--scene", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("asciimation: missing value for --scene");
                        }

                        scene = context.Arguments[++i];
                        continue;
                    }

                    return ShellCommandResult.Error("asciimation: invalid option '" + arg + "'");
                }

                if (
                    !string.Equals(scene, "intro", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(scene, "crawl", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(scene, "battle", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(scene, "all", StringComparison.OrdinalIgnoreCase)
                ) {
                    return ShellCommandResult.Error("asciimation: unknown scene '" + scene + "'");
                }

                return ShellCommandResult.Ok(new AsciiMovieTerminalProgram(scene, fps));
            }
        }

        private sealed class AsciiMovieTerminalProgram : ITerminalProgram {
            private readonly float frameDuration;
            private readonly List<string> frames;

            private int frameIndex;
            private float frameTimer;

            public AsciiMovieTerminalProgram(string scene, int fps) {
                frames = BuildFrames(scene);
                frameDuration = 1f / Math.Max(1, fps);
            }

            public bool IsFinished => frameIndex >= frames.Count;

            public void Start() {
                frameIndex = 0;
                frameTimer = 0f;
            }

            public void Update(float deltaTime) {
                if (IsFinished) {
                    return;
                }

                frameTimer += deltaTime;

                while (frameTimer >= frameDuration && !IsFinished) {
                    frameTimer -= frameDuration;
                    frameIndex++;
                }
            }

            public string GetFrame() {
                if (frameIndex < 0 || frameIndex >= frames.Count) {
                    return string.Empty;
                }

                return frames[frameIndex];
            }

            private static List<string> BuildFrames(string scene) {
                List<string> builtFrames = new();

                if (string.Equals(scene, "intro", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(scene, "all", StringComparison.OrdinalIgnoreCase)) {
                    builtFrames.AddRange(BuildIntroFrames());
                }

                if (string.Equals(scene, "crawl", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(scene, "all", StringComparison.OrdinalIgnoreCase)) {
                    builtFrames.AddRange(BuildCrawlFrames());
                }

                if (string.Equals(scene, "battle", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(scene, "all", StringComparison.OrdinalIgnoreCase)) {
                    builtFrames.AddRange(BuildBattleFrames());
                }

                return builtFrames;
            }

            private static IEnumerable<string> BuildIntroFrames() {
                const int viewportWidth = 72;
                const int viewportHeight = 20;

                string[] logo = {
                    " █████╗ ███████╗ ██████╗██╗██╗    ███╗   ███╗ ██████╗ ██╗   ██╗██╗███████╗",
                    "██╔══██╗██╔════╝██╔════╝██║██║    ████╗ ████║██╔═══██╗██║   ██║██║██╔════╝",
                    "███████║███████╗██║     ██║██║    ██╔████╔██║██║   ██║██║   ██║██║█████╗  ",
                    "██╔══██║╚════██║██║     ██║██║    ██║╚██╔╝██║██║   ██║╚██╗ ██╔╝██║██╔══╝  ",
                    "██║  ██║███████║╚██████╗██║██║    ██║ ╚═╝ ██║╚██████╔╝ ╚████╔╝ ██║███████╗",
                    "╚═╝  ╚═╝╚══════╝ ╚═════╝╚═╝╚═╝    ╚═╝     ╚═╝ ╚═════╝   ╚═══╝  ╚═╝╚══════╝"
                };

                for (var hold = 0; hold < 8; hold++) {
                    {
                        var builder = new StringBuilder();

                        for (var y = 0; y < viewportHeight; y++) {
                            if (y == 6 || y == 7 || y == 8 || y == 9 || y == 10 || y == 11) {
                                var line = logo[y - 6];
                                var left = Math.Max(0, (viewportWidth - line.Length) / 2);
                                builder.Append(' ', left);
                                builder.Append(line);
                            }

                            if (y < viewportHeight - 1) {
                                builder.Append('\n');
                            }
                        }

                        yield return builder.ToString();
                    }
                }
            }

            private static IEnumerable<string> BuildCrawlFrames() {
                const int viewportWidth = 72;
                const int viewportHeight = 20;

                string[] crawlLines = {
                    "A LONG TIME FROM NOW",
                    "IN A VERY NOISY TERMINAL",
                    "",
                    "THE MESH IS FRACTURED.",
                    "NODES FALL SILENT.",
                    "PACKETS VANISH INTO STATIC.",
                    "",
                    "ONE OPERATOR REMAINS",
                    "GLUED TO A DEAD CRT",
                    "AND GUIDED ONLY BY",
                    "BAD COFFEE AND WORSE",
                    "INSTINCTS.",
                    "",
                    "DEEP IN THE DIRTNET,",
                    "A RELAY FLICKERS.",
                    "A PROMPT APPEARS.",
                    "",
                    "SOMETHING ANSWERS BACK."
                };

                var totalFrames = crawlLines.Length + viewportHeight + 6;

                for (var frame = 0; frame < totalFrames; frame++) {
                    var builder = new StringBuilder();

                    for (var y = 0; y < viewportHeight; y++) {
                        var sourceIndex = frame - (viewportHeight - 1 - y);

                        if (sourceIndex >= 0 && sourceIndex < crawlLines.Length) {
                            var line = crawlLines[sourceIndex];
                            var left = Math.Max(0, (viewportWidth - line.Length) / 2);
                            builder.Append(' ', left);
                            builder.Append(line);
                        }

                        if (y < viewportHeight - 1) {
                            builder.Append('\n');
                        }
                    }

                    yield return builder.ToString();
                }
            }

            private static IEnumerable<string> BuildBattleFrames() {
                const int viewportWidth = 72;
                const int viewportHeight = 20;

                string[] shipA = {
                    "       /\\",
                    " _____/  \\_____",
                    "<____        ___>",
                    "     \\____/"
                };

                string[] shipB = {
                    "              __",
                    "      _______/ /",
                    "=====/_______ /==>",
                    "          /_/"
                };

                for (var frame = 0; frame < 56; frame++) {
                    var shipAX = 4 + frame;
                    var shipBX = 64 - frame;
                    var laserX = 22 + frame;
                    var laserY = 10;

                    var builder = new StringBuilder();

                    for (var y = 0; y < viewportHeight; y++) {
                        var row = new string(' ', viewportWidth).ToCharArray();

                        if (y == 2 || y == 5 || y == 8 || y == 14 || y == 16) {
                            var starX = (y * 11 + frame * 3) % viewportWidth;
                            row[starX] = '.';
                        }

                        for (var i = 0; i < shipA.Length; i++) {
                            var targetY = 6 + i;
                            if (y != targetY) {
                                continue;
                            }

                            Overlay(row, shipAX, shipA[i]);
                        }

                        for (var i = 0; i < shipB.Length; i++) {
                            var targetY = 10 + i;
                            if (y != targetY) {
                                continue;
                            }

                            Overlay(row, shipBX, shipB[i]);
                        }

                        if (frame > 10 && frame < 44 && y == laserY) {
                            for (var x = laserX; x < Math.Min(laserX + 10, viewportWidth); x++) {
                                if (x >= 0) {
                                    row[x] = '-';
                                }
                            }
                        }

                        if (frame > 34 && frame < 42 && y >= 9 && y <= 13) {
                            var blastCenterX = Math.Clamp(shipBX - 2, 0, viewportWidth - 1);
                            var radius = 1 + (frame - 35);

                            for (var x = Math.Max(0, blastCenterX - radius);
                                 x <= Math.Min(viewportWidth - 1, blastCenterX + radius);
                                 x++) {
                                row[x] = '*';
                            }
                        }

                        builder.Append(row);

                        if (y < viewportHeight - 1) {
                            builder.Append('\n');
                        }
                    }

                    yield return builder.ToString();
                }
            }

            private static void Overlay(char[] row, int left, string text) {
                for (var i = 0; i < text.Length; i++) {
                    var x = left + i;

                    if (x < 0 || x >= row.Length) {
                        continue;
                    }

                    var c = text[i];
                    if (c == ' ') {
                        continue;
                    }

                    row[x] = c;
                }
            }
        }
    }
}