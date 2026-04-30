using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class StringsBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "strings";
        public string HelpText => "strings [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var outputs = new List<string>();

            if (context.Arguments.Length == 0) {
                outputs.Add(Programtilities.ReadStringsFromText(stdinText ?? string.Empty));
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

                    outputs.Add(Programtilities.ReadStringsFromText(text));
                }
            }

            return ShellCommandResult.Ok(string.Join("\n", outputs));
        }
    }
}