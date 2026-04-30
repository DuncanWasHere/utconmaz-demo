using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class ManBuiltin : IShellBuiltin {
        public string Name => "man";
        public string HelpText => "man COMMAND";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 1) {
                return Programtilities.UsageError(Name, "man COMMAND");
            }

            var commandName = context.Arguments[0];

            foreach (var builtin in context.Shell.GetBuiltins()) {
                if (!string.Equals(builtin.Name, commandName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var lines = new List<string>();
                lines.Add("NAME");
                lines.Add("    " + builtin.Name);
                lines.Add(string.Empty);
                lines.Add("SYNOPSIS");
                lines.Add("    " + builtin.HelpText);

                return ShellCommandResult.Ok(string.Join("\n", lines));
            }

            return Programtilities.Error(Name, "no manual entry for " + commandName);
        }
    }
}