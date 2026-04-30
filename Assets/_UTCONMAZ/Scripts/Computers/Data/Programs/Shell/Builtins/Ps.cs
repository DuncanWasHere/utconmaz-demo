using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class PsBuiltin : IShellBuiltin {
        public string Name => "ps";
        public string HelpText => "ps";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            var processes = context.Shell.LocalDeviceState.ProcessTable.Processes;
            var sorted = new List<ProcessState>(processes);
            sorted.Sort((a, b) => a.Pid.CompareTo(b.Pid));

            var builder = new StringBuilder();
            builder.AppendLine("  PID  PPID USER         STAT CMD");
            builder.AppendLine(" ---- ----- ------------ ---- ------------------------------");

            for (var i = 0; i < sorted.Count; i++) {
                var process = sorted[i];
                var state = process.Running ? "R" : "X";
                var command = !string.IsNullOrWhiteSpace(process.CommandLine)
                    ? process.CommandLine
                    : process.ExecutableName;

                if (i > 0) {
                    builder.AppendLine();
                }

                builder.Append(Programtilities.PadLeft(process.Pid.ToString(), 4)).Append(' ');
                builder.Append(Programtilities.PadLeft(process.ParentPid.ToString(), 5)).Append(' ');
                builder.Append(Programtilities.PadRight(Programtilities.Fit(process.EffectiveUserName, 12),
                    12)).Append(' ');
                builder.Append(Programtilities.PadRight(state, 4)).Append(' ');
                builder.Append(Programtilities.Fit(command, 30));
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}