using Utconmaz.Core;

namespace Utconmaz.Computers {
    public sealed class DateBuiltin : IShellBuiltin {
        public string Name => "date";
        public string HelpText => "date";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length > 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            return ShellCommandResult.Ok(GameTime.gameDateTime.ToString("ddd MMM dd HH:mm:ss yyyy"));
        }
    }
}
