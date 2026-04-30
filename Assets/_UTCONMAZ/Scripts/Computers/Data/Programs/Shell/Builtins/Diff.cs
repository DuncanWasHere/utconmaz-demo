using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class DiffBuiltin : IShellBuiltin {
        public string Name => "diff";
        public string HelpText => "diff FILE1 FILE2";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "diff FILE1 FILE2");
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
            var max = Math.Max(leftLines.Length, rightLines.Length);

            for (var i = 0; i < max; i++) {
                var left = i < leftLines.Length ? leftLines[i] : null;
                var right = i < rightLines.Length ? rightLines[i] : null;

                if (string.Equals(left, right, StringComparison.Ordinal)) {
                    continue;
                }

                if (left != null) {
                    output.Add("< " + left);
                }

                if (right != null) {
                    output.Add("> " + right);
                }
            }

            if (output.Count == 0) {
                return ShellCommandResult.Ok();
            }

            return ShellCommandResult.Error(string.Join("\n", output));
        }
    }
}