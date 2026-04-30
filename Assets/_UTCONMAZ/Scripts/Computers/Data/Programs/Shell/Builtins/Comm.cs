using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class CommBuiltin : IShellBuiltin {
        public string Name => "comm";
        public string HelpText => "comm FILE1 FILE2";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "comm FILE1 FILE2");
            }

            string leftText;
            string rightText;

            try {
                leftText = Programtilities.ReadAllText(context.Shell, context.Arguments[0]);
                rightText = Programtilities.ReadAllText(context.Shell, context.Arguments[1]);
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message);
            }

            var leftLines = leftText.Replace("\r\n", "\n").Split('\n');
            var rightLines = rightText.Replace("\r\n", "\n").Split('\n');

            var output = new List<string>();
            var i = 0;
            var j = 0;

            while (i < leftLines.Length || j < rightLines.Length) {
                if (i >= leftLines.Length) {
                    output.Add("\t" + rightLines[j]);
                    j++;
                    continue;
                }

                if (j >= rightLines.Length) {
                    output.Add(leftLines[i]);
                    i++;
                    continue;
                }

                var comparison = string.Compare(leftLines[i], rightLines[j], StringComparison.Ordinal);

                if (comparison == 0) {
                    output.Add("\t\t" + leftLines[i]);
                    i++;
                    j++;
                    continue;
                }

                if (comparison < 0) {
                    output.Add(leftLines[i]);
                    i++;
                    continue;
                }

                output.Add("\t" + rightLines[j]);
                j++;
            }

            return ShellCommandResult.Ok(string.Join("\n", output));
        }
    }
}