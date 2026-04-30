namespace Utconmaz.Computers {
    public sealed class SuBuiltin : IShellBuiltin {
        public string Name => "su";
        public string HelpText => "su USER PASSWORD";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "su USER PASSWORD");
            }

            string userName = UserAccountState.NormalizePrincipal(context.Arguments[0]);
            string password = context.Arguments[1];

            ComputerDeviceState localDeviceState = context.Shell.LocalDeviceState;
            UserAccountState account = localDeviceState.Security.VerifyCredentials(userName, password, SessionOrigin.Local);
            SessionState session = localDeviceState.Security.CreateSessionForAccount(account, SessionOrigin.Local, -1);

            context.Shell.ReplaceSecurityContext(session.CreateSecurityContext());
            return ShellCommandResult.Ok("Switched to user '" + account.UserName + "'.");
        }
    }
}
