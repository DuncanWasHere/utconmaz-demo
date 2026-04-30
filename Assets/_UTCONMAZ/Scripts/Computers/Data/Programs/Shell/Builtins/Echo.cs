using System.Text;

namespace Utconmaz.Computers {
    public sealed class EchoBuiltin : IShellBuiltin {
        public string Name => "echo";
        public string HelpText => "echo [-n] [STRING]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            var suppressTrailingNewline = false;
            var argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                var argument = context.Arguments[argumentIndex];

                if (argument == "-n") {
                    suppressTrailingNewline = true;
                    argumentIndex++;
                    continue;
                }

                break;
            }

            var builder = new StringBuilder();

            for (var i = argumentIndex; i < context.Arguments.Length; i++) {
                if (i > argumentIndex) {
                    builder.Append(' ');
                }

                builder.Append(context.Arguments[i]);
            }

            if (!suppressTrailingNewline) {
                builder.Append('\n');
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}