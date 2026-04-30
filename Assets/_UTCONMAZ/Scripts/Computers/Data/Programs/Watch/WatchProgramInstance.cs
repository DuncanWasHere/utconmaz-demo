using System;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class WatchProgramInstance : ProgramInstance {
        public WatchProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new WatchCommandLineAdapter();
        }

        private sealed class WatchCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "watch";
            public string HelpText => "watch [-n seconds] command [args ...]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                float refreshInterval = 2f;
                int commandStartIndex = -1;

                for (int i = 0; i < context.Arguments.Length; i++) {
                    string arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "watch [-n seconds] command [args ...]\n" +
                            "  -n  Refresh interval in seconds."
                        );
                    }

                    if (string.Equals(arg, "-n", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("watch: missing value for -n");
                        }

                        if (!float.TryParse(context.Arguments[++i], out refreshInterval)) {
                            return ShellCommandResult.Error("watch: invalid refresh interval");
                        }

                        if (refreshInterval <= 0f) {
                            return ShellCommandResult.Error("watch: refresh interval must be greater than zero");
                        }

                        continue;
                    }

                    commandStartIndex = i;
                    break;
                }

                if (commandStartIndex < 0 || commandStartIndex >= context.Arguments.Length) {
                    return ShellCommandResult.Error("watch: missing command");
                }

                if (instance is not WatchProgramInstance watchInstance) {
                    throw new InvalidOperationException("Watch command adapter requires a WatchProgramInstance.");
                }

                string commandLine = JoinArguments(context.Arguments, commandStartIndex);
                return ShellCommandResult.Ok(
                    new WatchTerminalProgram(watchInstance.RuntimeContext, commandLine, refreshInterval)
                );
            }

            private static string JoinArguments(string[] arguments, int startIndex) {
                StringBuilder builder = new StringBuilder();

                for (int i = startIndex; i < arguments.Length; i++) {
                    if (i > startIndex) {
                        builder.Append(' ');
                    }

                    string argument = arguments[i];
                    bool needsQuotes = argument.IndexOf(' ') >= 0;

                    if (needsQuotes) {
                        builder.Append('"');
                    }

                    builder.Append(argument);

                    if (needsQuotes) {
                        builder.Append('"');
                    }
                }

                return builder.ToString();
            }
        }

        private sealed class WatchTerminalProgram : ITerminalProgram {
            private readonly string commandLine;
            private readonly float refreshInterval;
            private readonly ShellSession shellSession;
            private string currentFrame = string.Empty;

            private float elapsed;

            public WatchTerminalProgram(
                ProgramRuntimeContext runtimeContext,
                string commandLine,
                float refreshInterval
            ) {
                shellSession = new ShellSession(
                    runtimeContext.ComputerWorld,
                    runtimeContext.SourceComputerDevice,
                    runtimeContext.SecurityContext,
                    runtimeContext.HostComputer
                );

                this.commandLine = commandLine ?? throw new ArgumentNullException(nameof(commandLine));
                this.refreshInterval = refreshInterval;
            }

            public bool IsFinished => false;

            public void Start() {
                elapsed = refreshInterval;
                currentFrame = string.Empty;
            }

            public void Update(float deltaTime) {
                elapsed += deltaTime;

                if (elapsed < refreshInterval) {
                    return;
                }

                elapsed = 0f;
                currentFrame = BuildFrame();
            }

            public string GetFrame() {
                return currentFrame;
            }

            private string BuildFrame() {
                ShellCommandResult result = shellSession.Execute(commandLine);

                StringBuilder builder = new StringBuilder();
                builder.Append("Every ").Append(refreshInterval.ToString("0.##")).Append("s: ").Append(commandLine).AppendLine();
                builder.AppendLine();

                if (result.HasProgram) {
                    builder.Append("watch: command returned an interactive terminal program, which is not supported inside watch");
                    return builder.ToString().TrimEnd();
                }

                if (!string.IsNullOrWhiteSpace(result.Output)) {
                    builder.Append(result.Output);
                }

                return builder.ToString().TrimEnd();
            }
        }
    }
}
