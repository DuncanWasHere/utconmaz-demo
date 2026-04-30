namespace Utconmaz.Computers {
    public sealed class KillBuiltin : IShellBuiltin {
        public string Name => "kill";
        public string HelpText => "kill PID...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "kill PID...");
            }

            for (var i = 0; i < context.Arguments.Length; i++) {
                if (!int.TryParse(context.Arguments[i], out var pid) || pid <= 0) {
                    return Programtilities.Error(Name, "invalid pid '" + context.Arguments[i] + "'");
                }

                var process = context.Shell.LocalDeviceState.ProcessTable.GetProcess(pid);
                if (process == null) {
                    return Programtilities.Error(Name, "(" + context.Arguments[i] + ") - No such process");
                }

                if (!context.Shell.SecurityContext.IsRoot &&
                    !context.Shell.SecurityContext.Elevated &&
                    process.OwnerUser != context.Shell.SecurityContext.AuthenticatedUser &&
                    process.EffectiveUser != context.Shell.SecurityContext.EffectiveUser) {
                    return Programtilities.Error(Name, "(" + context.Arguments[i] + ") - Operation not permitted");
                }

                context.Shell.LocalDeviceState.ProcessTable.ExitProcess(pid);
            }

            context.Shell.LocalDeviceState.ProcessTable.PruneExitedProcesses();
            return ShellCommandResult.Ok();
        }
    }
}