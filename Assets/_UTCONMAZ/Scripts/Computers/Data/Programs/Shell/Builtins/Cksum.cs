using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class CksumBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "cksum";
        public string HelpText => "cksum [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length == 0) {
                return ShellCommandResult.Ok(Programtilities.ComputeCksum(stdinText ?? string.Empty));
            }

            var lines = new List<string>();

            for (var i = 0; i < context.Arguments.Length; i++) {
                var argument = context.Arguments[i];
                string text;

                if (argument == "-") {
                    text = stdinText ?? string.Empty;
                } else {
                    try {
                        text = Programtilities.ReadAllText(context.Shell, argument);
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }

                lines.Add(Programtilities.ComputeCksum(text) + " " + argument);
            }

            return ShellCommandResult.Ok(string.Join("\n", lines));
        }
    }
}