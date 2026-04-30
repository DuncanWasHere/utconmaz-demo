using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class NlBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "nl";
        public string HelpText => "nl [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var outputs = new List<string>();

            if (context.Arguments.Length == 0) {
                outputs.Add(NumberLines(stdinText ?? string.Empty));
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

                    outputs.Add(NumberLines(text));
                }
            }

            return ShellCommandResult.Ok(string.Join("\n", outputs));
        }

        private static string NumberLines(string text) {
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            var output = new List<string>();

            for (var i = 0; i < lines.Length; i++) {
                output.Add((i + 1).ToString().PadLeft(6) + "\t" + lines[i]);
            }

            return string.Join("\n", output);
        }
    }
}