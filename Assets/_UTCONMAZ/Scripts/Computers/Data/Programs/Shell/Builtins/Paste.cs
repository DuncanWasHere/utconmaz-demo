using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class PasteBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "paste";
        public string HelpText => "paste [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var inputTexts = new List<string>();

            if (context.Arguments.Length == 0) {
                inputTexts.Add(stdinText ?? string.Empty);
            } else {
                for (var i = 0; i < context.Arguments.Length; i++) {
                    var argument = context.Arguments[i];

                    if (argument == "-") {
                        inputTexts.Add(stdinText ?? string.Empty);
                        continue;
                    }

                    try {
                        inputTexts.Add(Programtilities.ReadAllText(context.Shell, argument));
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }
            }

            var splitInputs = new List<string[]>();
            var maxLines = 0;

            for (var i = 0; i < inputTexts.Count; i++) {
                var lines = (inputTexts[i] ?? string.Empty).Replace("\r\n", "\n").Split('\n');
                splitInputs.Add(lines);

                if (lines.Length > maxLines) {
                    maxLines = lines.Length;
                }
            }

            var outputLines = new List<string>();

            for (var lineIndex = 0; lineIndex < maxLines; lineIndex++) {
                var columns = new List<string>();

                for (var inputIndex = 0; inputIndex < splitInputs.Count; inputIndex++) {
                    var lines = splitInputs[inputIndex];
                    columns.Add(lineIndex < lines.Length ? lines[lineIndex] : string.Empty);
                }

                outputLines.Add(string.Join("\t", columns));
            }

            return ShellCommandResult.Ok(string.Join("\n", outputLines));
        }
    }
}