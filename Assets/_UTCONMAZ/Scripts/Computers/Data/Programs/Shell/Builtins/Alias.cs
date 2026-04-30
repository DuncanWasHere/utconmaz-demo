using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class AliasBuiltin : IShellBuiltin {
        public string Name => "alias";
        public string HelpText => "alias [name[=value] ...]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                var aliases = context.Shell.GetAliasesSnapshot();
                var names = new List<string>(aliases.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);

                var lines = new List<string>();
                for (var i = 0; i < names.Count; i++) {
                    var aliasName = names[i];
                    lines.Add("alias " + aliasName + "='" + (aliases[aliasName] ?? string.Empty).Replace("'", "'\\''") +
                              "'");
                }

                return ShellCommandResult.Ok(string.Join("\n", lines));
            }

            var output = new List<string>();

            for (var i = 0; i < context.Arguments.Length; i++) {
                var argument = context.Arguments[i];
                var equalsIndex = argument.IndexOf('=');

                if (equalsIndex >= 0) {
                    var aliasName = argument.Substring(0, equalsIndex);
                    var aliasValue = argument.Substring(equalsIndex + 1);

                    if (string.IsNullOrWhiteSpace(aliasName)) {
                        return Programtilities.Error(Name, "invalid alias name");
                    }

                    context.Shell.SetAlias(aliasName, aliasValue);
                    continue;
                }

                if (!context.Shell.TryGetAlias(argument, out var value)) {
                    return Programtilities.Error(Name, argument + ": not found");
                }

                output.Add("alias " + argument + "='" + (value ?? string.Empty).Replace("'", "'\\''") + "'");
            }

            return ShellCommandResult.Ok(string.Join("\n", output));
        }
    }
}