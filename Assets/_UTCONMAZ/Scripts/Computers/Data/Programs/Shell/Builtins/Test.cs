using System;

namespace Utconmaz.Computers {
    public sealed class TestBuiltin : IShellBuiltin {
        public string Name => "test";
        public string HelpText => "test EXPRESSION";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return ShellCommandResult.Error(string.Empty);
            }

            if (context.Arguments.Length == 2 && context.Arguments[0] == "-f") {
                var file = Programtilities.ResolveExistingFile(context.Shell, context.Arguments[1]);
                return file != null ? ShellCommandResult.Ok() : ShellCommandResult.Error(string.Empty);
            }

            if (context.Arguments.Length == 2 && context.Arguments[0] == "-d") {
                var directory = Programtilities.ResolveExistingDirectory(context.Shell, context.Arguments[1]);
                return directory != null ? ShellCommandResult.Ok() : ShellCommandResult.Error(string.Empty);
            }

            if (context.Arguments.Length == 3 && context.Arguments[1] == "=") {
                return string.Equals(context.Arguments[0], context.Arguments[2], StringComparison.Ordinal)
                    ? ShellCommandResult.Ok()
                    : ShellCommandResult.Error(string.Empty);
            }

            if (context.Arguments.Length == 3 && context.Arguments[1] == "!=") {
                return !string.Equals(context.Arguments[0], context.Arguments[2], StringComparison.Ordinal)
                    ? ShellCommandResult.Ok()
                    : ShellCommandResult.Error(string.Empty);
            }

            return !string.IsNullOrEmpty(context.Arguments[0])
                ? ShellCommandResult.Ok()
                : ShellCommandResult.Error(string.Empty);
        }
    }
}