using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class SortBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "sort";
        public string HelpText => "sort [-r] [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var reverse = false;
            var argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                var argument = context.Arguments[argumentIndex];

                if (argument == "--") {
                    argumentIndex++;
                    break;
                }

                if (argument == "-r") {
                    reverse = true;
                    argumentIndex++;
                    continue;
                }

                if (argument.StartsWith("-", StringComparison.Ordinal) && argument != "-") {
                    return Programtilities.Error(Name, "invalid option -- '" + argument + "'");
                }

                break;
            }

            var lines = new List<string>();

            if (argumentIndex >= context.Arguments.Length) {
                lines.AddRange((stdinText ?? string.Empty).Replace("\r\n", "\n").Split('\n'));
            } else {
                for (var i = argumentIndex; i < context.Arguments.Length; i++) {
                    var fileArgument = context.Arguments[i];
                    string text;

                    if (fileArgument == "-") {
                        text = stdinText ?? string.Empty;
                    } else {
                        try {
                            text = Programtilities.ReadAllText(context.Shell, fileArgument);
                        } catch (Exception exception) {
                            return Programtilities.Error(Name, exception.Message);
                        }
                    }

                    lines.AddRange(text.Replace("\r\n", "\n").Split('\n'));
                }
            }

            lines.Sort(StringComparer.Ordinal);
            if (reverse) {
                lines.Reverse();
            }

            return ShellCommandResult.Ok(string.Join("\n", lines));
        }
    }
}