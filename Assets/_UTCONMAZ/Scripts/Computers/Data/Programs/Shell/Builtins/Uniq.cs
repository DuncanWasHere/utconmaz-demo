using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class UniqBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "uniq";
        public string HelpText => "uniq [INPUT [OUTPUT]]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length > 2) {
                return Programtilities.UsageError(Name, "uniq [INPUT [OUTPUT]]");
            }

            string inputText;

            if (context.Arguments.Length >= 1) {
                if (context.Arguments[0] == "-") {
                    inputText = stdinText ?? string.Empty;
                } else {
                    try {
                        inputText = Programtilities.ReadAllText(context.Shell, context.Arguments[0]);
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }
            } else {
                inputText = stdinText ?? string.Empty;
            }

            var lines = inputText.Replace("\r\n", "\n").Split('\n');
            var output = new List<string>();
            string previous = null;
            var first = true;

            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i];

                if (first || !string.Equals(line, previous, StringComparison.Ordinal)) {
                    output.Add(line);
                    first = false;
                }

                previous = line;
            }

            var outputText = string.Join("\n", output);

            if (context.Arguments.Length == 2) {
                return Programtilities.WriteTextFile(
                    context.Shell,
                    context.Arguments[1],
                    outputText,
                    true
                );
            }

            return ShellCommandResult.Ok(outputText);
        }
    }
}