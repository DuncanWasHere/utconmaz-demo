using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class HashBuiltin : IShellBuiltin {
        public string Name => "hash";
        public string HelpText => "hash [-r] [name ...]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 1 && context.Arguments[0] == "-r") {
                context.Shell.ClearCommandHash();
                return ShellCommandResult.Ok();
            }

            if (context.Arguments.Length == 0) {
                var snapshot = context.Shell.GetCommandHashSnapshot();
                var names = new List<string>(snapshot.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);

                var lines = new List<string>();
                for (var i = 0; i < names.Count; i++) {
                    var commandName = names[i];
                    lines.Add(commandName + "=" + snapshot[commandName]);
                }

                return ShellCommandResult.Ok(string.Join("\n", lines));
            }

            var output = new List<string>();

            for (var i = 0; i < context.Arguments.Length; i++) {
                var commandName = context.Arguments[i];
                var resolvedPath = context.Shell.ResolveCommandPath(commandName);

                if (string.IsNullOrWhiteSpace(resolvedPath)) {
                    return Programtilities.Error(Name, commandName + ": not found");
                }

                context.Shell.RememberCommandHash(commandName, resolvedPath);
                output.Add(commandName + "=" + resolvedPath);
            }

            return ShellCommandResult.Ok(string.Join("\n", output));
        }
    }
}