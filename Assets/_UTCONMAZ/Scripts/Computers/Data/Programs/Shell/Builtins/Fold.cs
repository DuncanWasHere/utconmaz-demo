using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class FoldBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "fold";
        public string HelpText => "fold [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var blocks = new List<string>();

            if (context.Arguments.Length == 0) {
                blocks.Add(FoldText(stdinText ?? string.Empty, 80));
            } else {
                for (var i = 0; i < context.Arguments.Length; i++) {
                    string text;

                    try {
                        text = context.Arguments[i] == "-"
                            ? stdinText ?? string.Empty
                            : Programtilities.ReadAllText(context.Shell, context.Arguments[i]);
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }

                    blocks.Add(FoldText(text, 80));
                }
            }

            return ShellCommandResult.Ok(string.Join("\n", blocks));
        }

        private static string FoldText(string text, int width) {
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            var output = new List<string>();

            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i] ?? string.Empty;

                if (line.Length == 0) {
                    output.Add(string.Empty);
                    continue;
                }

                var index = 0;
                while (index < line.Length) {
                    var length = Math.Min(width, line.Length - index);
                    output.Add(line.Substring(index, length));
                    index += length;
                }
            }

            return string.Join("\n", output);
        }
    }
}