using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class HelpBuiltin : IShellBuiltin {
        public string Name => "help";
        public string HelpText => "help [COMMAND]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length > 1) {
                return Programtilities.UsageError(Name, "help [COMMAND]");
            }

            if (context.Arguments.Length == 1) {
                var commandName = context.Arguments[0];

                foreach (var builtin in context.Shell.GetBuiltins()) {
                    if (!string.Equals(builtin.Name, commandName, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    return ShellCommandResult.Ok(builtin.HelpText);
                }

                return Programtilities.Error(Name, "no help topics match `" + commandName + "'");
            }

            var names = new List<string>();

            foreach (var builtin in context.Shell.GetBuiltins()) {
                names.Add(builtin.Name);
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            return ShellCommandResult.Ok(string.Join("\n", names));
        }
    }
}