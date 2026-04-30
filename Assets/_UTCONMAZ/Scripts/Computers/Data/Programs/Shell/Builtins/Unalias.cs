namespace Utconmaz.Computers {
    public sealed class UnaliasBuiltin : IShellBuiltin {
        public string Name => "unalias";
        public string HelpText => "unalias [-a] name [name ...]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "unalias [-a] name [name ...]");
            }

            if (context.Arguments.Length == 1 && context.Arguments[0] == "-a") {
                context.Shell.ClearAliases();
                return ShellCommandResult.Ok();
            }

            for (var i = 0; i < context.Arguments.Length; i++) {
                var argument = context.Arguments[i];

                if (argument == "-a") {
                    context.Shell.ClearAliases();
                    continue;
                }

                if (!context.Shell.RemoveAlias(argument)) {
                    return Programtilities.Error(Name, argument + ": not found");
                }
            }

            return ShellCommandResult.Ok();
        }
    }
}