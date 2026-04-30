using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class SlProgramInstance : ProgramInstance {
        public SlProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SlCommandLineAdapter();
        }

        private sealed class SlCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "sl";
            public string HelpText => "sl [-l] [-a] [-F]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                var little = false;
                var accident = false;
                var fly = false;

                for (var i = 0; i < context.Arguments.Length; i++) {
                    var arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "sl [-l] [-a] [-F]\n" +
                            "  -l  little train\n" +
                            "  -a  accident mode\n" +
                            "  -F  flying train"
                        );
                    }

                    if (!arg.StartsWith("-")) {
                        return ShellCommandResult.Error("sl: unexpected operand '" + arg + "'");
                    }

                    for (var j = 1; j < arg.Length; j++) {
                        var flag = arg[j];

                        if (flag == 'l') {
                            little = true;
                            continue;
                        }

                        if (flag == 'a') {
                            accident = true;
                            continue;
                        }

                        if (flag == 'F') {
                            fly = true;
                            continue;
                        }

                        return ShellCommandResult.Error("sl: invalid option -- '" + flag + "'");
                    }
                }

                return ShellCommandResult.Ok(new SlTerminalProgram(little, accident, fly));
            }
        }

        private sealed class SlTerminalProgram : ITerminalProgram {
            private readonly float frameDuration;
            private readonly List<string> frames;

            private int frameIndex;
            private float frameTimer;

            public SlTerminalProgram(bool little, bool accident, bool fly) {
                frames = BuildFrames(little, accident, fly);
                frameDuration = 0.045f;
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
                if (frames.Count == 0) {
                    return string.Empty;
                }

                if (frameIndex >= frames.Count) {
                    return string.Empty;
                }

                return frames[frameIndex];
            }

            private static List<string> BuildFrames(bool little, bool accident, bool fly) {
                var trainLines = (little ? GetLittleTrain(accident, fly) : GetSteamTrain(accident, fly)).Split('\n');
                var trainWidth = 0;

                for (var i = 0; i < trainLines.Length; i++) {
                    if (trainLines[i].Length > trainWidth) {
                        trainWidth = trainLines[i].Length;
                    }
                }

                const int viewportWidth = 72;
                var startOffset = viewportWidth;
                var endOffset = -trainWidth;
                List<string> result = new();

                for (var offset = startOffset; offset >= endOffset; offset--) {
                    var builder = new StringBuilder();

                    for (var i = 0; i < trainLines.Length; i++) {
                        builder.AppendLine(CropShiftedLine(trainLines[i], offset, viewportWidth));
                    }

                    result.Add(builder.ToString().TrimEnd('\n', '\r'));
                }

                return result;
            }

            private static string CropShiftedLine(string line, int offset, int viewportWidth) {
                var buffer = new char[viewportWidth];

                for (var i = 0; i < buffer.Length; i++) {
                    buffer[i] = ' ';
                }

                for (var i = 0; i < line.Length; i++) {
                    var x = offset + i;

                    if (x < 0 || x >= viewportWidth) {
                        continue;
                    }

                    buffer[x] = line[i];
                }

                return new string(buffer).TrimEnd();
            }

            private static string GetSteamTrain(bool accident, bool fly) {
                var builder = new StringBuilder();

                if (fly) {
                    builder.AppendLine("            ~~  ~~");
                    builder.AppendLine("         ~~         ~~");
                } else {
                    builder.AppendLine("      ====        ________");
                    builder.AppendLine("  _D _|  |_______/        \\__I_I_____===__|_________|");
                }

                builder.AppendLine("   |(_)---  |   H\\________/ |   |        =|___ ___|      _________________");
                builder.AppendLine(
                    "   /     |  |   H  |  |     |   |         ||_| |_||     _|                \\_____A");
                builder.AppendLine("  |      |  |   H  |__--------------------| [___] |   =|                        |");
                builder.AppendLine(
                    "  | ________|___H__/__|_____/[][]~\\_______|       |   -|                        |");
                builder.AppendLine(
                    "  |/ |   |-----------I_____I [][] []  D   |=======|____|________________________|_");
                builder.AppendLine(
                    "__/ =| o |=-~~\\  /~~\\  /~~\\  /~~\\ ____Y___________|__|__________________________|_");
                builder.AppendLine(
                    " |/-=|___|=O=====O=====O=====O   |_____/~\\___/        |_|   |_|                |_|");
                builder.Append("  \\_/      \\__/  \\__/  \\__/  \\__/      \\_/");

                if (accident) {
                    builder.AppendLine();
                    builder.AppendLine("     (x_x)   (O_O)   (x_x)");
                    builder.Append("     /|_|\\   /|_|\\   /|_|\\");
                }

                return builder.ToString();
            }

            private static string GetLittleTrain(bool accident, bool fly) {
                var builder = new StringBuilder();

                if (fly) {
                    builder.AppendLine("          ~~");
                    builder.AppendLine("       ~~    ~~");
                }

                builder.AppendLine("      ++      +------");
                builder.AppendLine("      ||      |+-+ |");
                builder.AppendLine("    /---------|| | |");
                builder.AppendLine("   + ========  +-+ |");
                builder.AppendLine(" _|--O========O~\\-+");
                builder.Append("//// \\_/      \\_/");

                if (accident) {
                    builder.AppendLine();
                    builder.AppendLine("    (x_x)  (O_O)");
                    builder.Append("    /|_|\\  /|_|\\");
                }

                return builder.ToString();
            }
        }
    }
}