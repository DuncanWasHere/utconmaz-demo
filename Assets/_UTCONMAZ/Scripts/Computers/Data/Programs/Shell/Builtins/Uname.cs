using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class UnameBuiltin : IShellBuiltin {
        public string Name => "uname";
        public string HelpText => "uname [-a] [-s] [-n] [-r] [-m]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            var printKernelName = false;
            var printNodeName = false;
            var printKernelRelease = false;
            var printMachine = false;

            if (context.Arguments.Length == 0) {
                printKernelName = true;
            } else {
                for (var i = 0; i < context.Arguments.Length; i++) {
                    var argument = context.Arguments[i];

                    if (argument == "-a") {
                        printKernelName = true;
                        printNodeName = true;
                        printKernelRelease = true;
                        printMachine = true;
                        continue;
                    }

                    if (argument == "-s") {
                        printKernelName = true;
                        continue;
                    }

                    if (argument == "-n") {
                        printNodeName = true;
                        continue;
                    }

                    if (argument == "-r") {
                        printKernelRelease = true;
                        continue;
                    }

                    if (argument == "-m") {
                        printMachine = true;
                        continue;
                    }

                    return Programtilities.Error(Name, "invalid option -- '" + argument + "'");
                }
            }

            var host = string.IsNullOrWhiteSpace(context.Shell.LocalDeviceState.HostName)
                ? context.Shell.LocalDeviceState.Id
                : context.Shell.LocalDeviceState.HostName;

            var kernelName = "Utconmaz";
            var kernelRelease = "6.1.3a";
            var machine = "x86";

            var parts = new List<string>();

            if (printKernelName) {
                parts.Add(kernelName);
            }

            if (printNodeName) {
                parts.Add(host);
            }

            if (printKernelRelease) {
                parts.Add(kernelRelease);
            }

            if (printMachine) {
                parts.Add(machine);
            }

            return ShellCommandResult.Ok(string.Join(" ", parts));
        }
    }
}