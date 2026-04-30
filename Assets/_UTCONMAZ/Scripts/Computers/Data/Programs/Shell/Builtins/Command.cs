using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class CommandBuiltin : IShellBuiltin {
        public string Name => "command";
        public string HelpText => "command [-vV] name [name ...]\ncommand COMMAND [ARG]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "command [-vV] name [name ...]");
            }

            if (context.Arguments[0] == "-v" || context.Arguments[0] == "-V") {
                var verbose = context.Arguments[0] == "-V";

                if (context.Arguments.Length < 2) {
                    return Programtilities.UsageError(Name, "command [-vV] name [name ...]");
                }

                var lines = new List<string>();

                for (var i = 1; i < context.Arguments.Length; i++) {
                    var commandName = context.Arguments[i];

                    if (context.Shell.TryGetAlias(commandName, out var aliasValue)) {
                        lines.Add(verbose
                            ? commandName + " is aliased to `" + aliasValue + "'"
                            : commandName);
                        continue;
                    }

                    if (context.Shell.TryGetBuiltin(commandName, out _)) {
                        lines.Add(verbose
                            ? commandName + " is a shell builtin"
                            : commandName);
                        continue;
                    }

                    var resolvedPath = context.Shell.ResolveCommandPath(commandName);
                    if (!string.IsNullOrWhiteSpace(resolvedPath)) {
                        lines.Add(verbose
                            ? commandName + " is " + resolvedPath
                            : resolvedPath);
                        continue;
                    }

                    return ShellCommandResult.Error(string.Empty);
                }

                return ShellCommandResult.Ok(string.Join("\n", lines));
            }

            var commandNameToRun = context.Arguments[0];
            var args = new string[context.Arguments.Length - 1];
            Array.Copy(context.Arguments, 1, args, 0, args.Length);

            return context.Shell.ExecuteExpandedCommand(
                context.Shell.SecurityContext,
                string.Join(" ", context.Arguments),
                commandNameToRun,
                args
            );
        }
    }
}