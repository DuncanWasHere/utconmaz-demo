using System;
using System.Text;

namespace Utconmaz.Computers {
    public interface ISecureLineInputTerminalProgram : ILineInputTerminalProgram {
        bool HideSubmittedInput { get; }
        bool IsPasswordInput { get; }
    }

    public sealed class SudoBuiltin : IShellBuiltin {
        public string Name => "sudo";
        public string HelpText => "sudo COMMAND [ARG]...\nsudo -u USER COMMAND [ARG]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "sudo COMMAND [ARG]...");
            }

            ComputerDeviceState localDeviceState = context.Shell.LocalDeviceState;
            UserAccountState invokingAccount = GetCurrentAccount(context.Shell);

            if (!invokingAccount.Administrator && !context.Shell.SecurityContext.Elevated) {
                return Programtilities.Error(
                    Name,
                    "user '" + invokingAccount.UserName + "' is not allowed to sudo"
                );
            }

            string targetUserName = "root";
            int commandIndex = 0;

            if (context.Arguments.Length >= 3 &&
                string.Equals(context.Arguments[0], "-u", StringComparison.Ordinal)) {
                targetUserName = UserAccountState.NormalizePrincipal(context.Arguments[1]);
                commandIndex = 2;
            }

            if (commandIndex >= context.Arguments.Length) {
                return Programtilities.Error(Name, "missing command");
            }

            if (!localDeviceState.Security.TryGetAccount(targetUserName, out UserAccountState targetAccount)) {
                return Programtilities.Error(Name, "unknown user '" + targetUserName + "'");
            }

            string commandLine = JoinArguments(context.Arguments, commandIndex);
            return ShellCommandResult.Ok(
                new SudoPasswordPromptProgram(
                    context.Shell,
                    invokingAccount,
                    targetAccount,
                    commandLine
                )
            );
        }

        private static UserAccountState GetCurrentAccount(ShellSession shell) {
            if (!shell.LocalDeviceState.Security.TryGetAccount(shell.AuthenticatedUserName, out UserAccountState account)) {
                throw new InvalidOperationException(
                    "sudo: current shell user '" + shell.AuthenticatedUserName + "' does not exist on this device."
                );
            }

            return account;
        }

        private static string JoinArguments(string[] arguments, int startIndex) {
            StringBuilder builder = new StringBuilder();

            for (int i = startIndex; i < arguments.Length; i++) {
                if (i > startIndex) {
                    builder.Append(' ');
                }

                string value = arguments[i] ?? string.Empty;
                bool needsQuotes = value.IndexOf(' ') >= 0;

                if (needsQuotes) {
                    builder.Append('"');
                }

                builder.Append(value);

                if (needsQuotes) {
                    builder.Append('"');
                }
            }

            return builder.ToString();
        }

        private sealed class SudoPasswordPromptProgram : ITerminalProgram, ILineInputTerminalProgram,
            IRichTextTerminalProgram, IStoppableTerminalProgram, ISecureLineInputTerminalProgram {
            private readonly string commandLine;
            private readonly UserAccountState invokingAccount;
            private readonly ShellSession shell;
            private readonly UserAccountState targetAccount;
            private bool finished;
            private string frame = string.Empty;

            private bool started;
            private bool stopped;

            public SudoPasswordPromptProgram(
                ShellSession shell,
                UserAccountState invokingAccount,
                UserAccountState targetAccount,
                string commandLine
            ) {
                this.shell = shell ?? throw new ArgumentNullException(nameof(shell));
                this.invokingAccount = invokingAccount ?? throw new ArgumentNullException(nameof(invokingAccount));
                this.targetAccount = targetAccount ?? throw new ArgumentNullException(nameof(targetAccount));
                this.commandLine = commandLine ?? throw new ArgumentNullException(nameof(commandLine));
            }

            public ShellCommandResult Submit(string input) {
                if (!started) {
                    Start();
                }

                if (finished || stopped) {
                    return ShellCommandResult.Ok();
                }

                string password = input ?? string.Empty;
                ComputerDeviceState localDeviceState = shell.LocalDeviceState;

                try {
                    localDeviceState.Security.VerifyCredentials(invokingAccount.UserName, password, SessionOrigin.Local);
                } catch (Exception) {
                    finished = true;
                    frame = string.Empty;
                    return Programtilities.Error("sudo", "incorrect password");
                }

                SessionState elevatedSession =
                    localDeviceState.Security.CreateSessionForAccount(targetAccount, SessionOrigin.Local, -1);
                SecurityContext elevatedContext = elevatedSession.CreateSecurityContext();
                elevatedContext.SetElevated(true);

                finished = true;
                frame = string.Empty;
                return shell.ExecuteWithSecurityContext(elevatedContext, commandLine);
            }

            public string GetRichTextFrame() {
                return frame;
            }

            public bool HideSubmittedInput => true;
            public bool IsPasswordInput => true;

            public void Stop() {
                stopped = true;
                finished = true;
                frame = string.Empty;
            }

            public bool IsFinished => finished || stopped;

            public void Start() {
                started = true;
                stopped = false;
                finished = false;
                frame = BuildPromptFrame();
            }

            public void Update(float deltaTime) { }

            public string GetFrame() {
                return "password required";
            }

            private string BuildPromptFrame() {
                return "<color=#c0c0c0><noparse>[sudo] password for " +
                       shell.AuthenticatedUserName +
                       ": </noparse></color>";
            }
        }
    }
}
