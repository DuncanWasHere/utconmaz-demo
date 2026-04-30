using System.Text;

namespace Utconmaz.Computers {
    public sealed class HistoryBuiltin : IShellBuiltin {
        public string Name => "history";
        public string HelpText => "history";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            var history = context.Shell.History;
            var builder = new StringBuilder();

            for (var i = 0; i < history.Count; i++) {
                builder.Append(i + 1);
                builder.Append("  ");
                builder.Append(history[i]);

                if (i < history.Count - 1) {
                    builder.Append('\n');
                }
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}