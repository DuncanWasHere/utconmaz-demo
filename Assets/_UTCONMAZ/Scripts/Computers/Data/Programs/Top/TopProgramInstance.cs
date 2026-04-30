using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class TopProgramInstance : ProgramInstance {
        public TopProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new TopCommandLineAdapter();
        }

        private sealed class TopCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "top";
            public string HelpText => "top [-n seconds]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                float refreshInterval = 1f;

                for (int i = 0; i < context.Arguments.Length; i++) {
                    string arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "top [-n seconds]\n" +
                            "  -n  Refresh interval in seconds."
                        );
                    }

                    if (string.Equals(arg, "-n", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("top: missing value for -n");
                        }

                        if (!float.TryParse(context.Arguments[++i], out refreshInterval)) {
                            return ShellCommandResult.Error("top: invalid refresh interval");
                        }

                        if (refreshInterval <= 0f) {
                            return ShellCommandResult.Error("top: refresh interval must be greater than zero");
                        }

                        continue;
                    }

                    return ShellCommandResult.Error("top: invalid option '" + arg + "'");
                }

                return ShellCommandResult.Ok(new TopTerminalProgram(instance.RuntimeContext, refreshInterval));
            }
        }

        private sealed class TopTerminalProgram : ITerminalProgram {
            private readonly ProgramRuntimeContext context;
            private readonly float refreshInterval;
            private string currentFrame = string.Empty;

            private float elapsed;

            public TopTerminalProgram(ProgramRuntimeContext context, float refreshInterval) {
                this.context = context ?? throw new ArgumentNullException(nameof(context));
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

                ComputerDeviceState localDeviceState = context.SourceComputerDevice;
                NetworkNodeState node = localDeviceState.TryGetNetworkNode(out NetworkNodeState resolvedNode)
                    ? resolvedNode
                    : null;

                currentFrame = BuildFrame(localDeviceState, node, context, refreshInterval);
            }

            public string GetFrame() {
                return currentFrame;
            }

            private static string BuildFrame(
                ComputerDeviceState localDeviceState,
                NetworkNodeState node,
                ProgramRuntimeContext context,
                float refreshInterval
            ) {
                StringBuilder builder = new StringBuilder();

                string host;
                if (node != null) {
                    host = string.IsNullOrWhiteSpace(node.HostName) ? node.Id : node.HostName;
                } else {
                    host = localDeviceState.Id;
                }

                IReadOnlyList<ProcessState> processes = localDeviceState.ProcessTable.Processes;

                int runningCount = 0;
                int elevatedCount = 0;

                for (int i = 0; i < processes.Count; i++) {
                    if (processes[i].Running) {
                        runningCount++;
                    }

                    if (processes[i].Elevated) {
                        elevatedCount++;
                    }
                }

                builder.Append("top - ").Append(host).Append("  ");
                builder.Append("user=").Append(context.SourceUserName).AppendLine();
                builder.Append("device=").Append(localDeviceState.Id);

                if (node != null) {
                    builder.Append("  node=").Append(node.Id);
                }

                builder.Append("  tasks=").Append(processes.Count).Append(" total, ");
                builder.Append(runningCount).Append(" running, ");
                builder.Append(elevatedCount).Append(" elevated").AppendLine();
                builder.AppendLine();
                builder.AppendLine(" PID  PPID USER         ORIGIN   PRI STATE CMD");
                builder.AppendLine(" ---- ---- ------------ -------- --- ----- ------------------------------");

                List<ProcessState> sorted = new List<ProcessState>(processes);
                sorted.Sort((a, b) => a.Pid.CompareTo(b.Pid));

                for (int i = 0; i < sorted.Count; i++) {
                    ProcessState process = sorted[i];

                    string user = Programtilities.Fit(process.EffectiveUserName, 12);
                    string origin = Programtilities.Fit(process.Origin.ToString(), 8);
                    string privilege = process.Elevated ? "yes" : "no";
                    string state = process.Running ? "run" : "exit";
                    string command = !string.IsNullOrWhiteSpace(process.CommandLine)
                        ? process.CommandLine
                        : process.ExecutableName;

                    builder.Append(Programtilities.PadLeft(process.Pid.ToString(), 4)).Append(' ');
                    builder.Append(Programtilities.PadLeft(process.ParentPid.ToString(), 4)).Append(' ');
                    builder.Append(Programtilities.PadRight(user, 12)).Append(' ');
                    builder.Append(Programtilities.PadRight(origin, 8)).Append(' ');
                    builder.Append(Programtilities.PadRight(privilege, 3)).Append(' ');
                    builder.Append(Programtilities.PadRight(state, 5)).Append(' ');
                    builder.Append(Programtilities.Fit(command, 30)).AppendLine();
                }

                builder.AppendLine();
                builder.Append("refresh=").Append(refreshInterval.ToString("0.0")).Append("s");

                return builder.ToString();
            }
        }
    }
}
