using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class WhoBuiltin : IShellBuiltin {
        public string Name => "who";
        public string HelpText => "who";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            var sessions = context.Shell.LocalDeviceState.Security.Sessions.Sessions;
            var lines = new List<string>();

            for (var i = 0; i < sessions.Count; i++) {
                var session = sessions[i];
                if (session == null || !session.Active || session.User == null) {
                    continue;
                }

                var origin = session.Origin == SessionOrigin.Remote ? "remote" : "local";
                lines.Add(session.User.username + " " + origin + " " + session.SessionId);
            }

            return ShellCommandResult.Ok(string.Join("\n", lines));
        }
    }
}