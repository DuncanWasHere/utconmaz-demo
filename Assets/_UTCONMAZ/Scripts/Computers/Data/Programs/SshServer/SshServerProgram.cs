using System;

namespace Utconmaz.Computers {
    public sealed class SshServerProgram : IProgram {
        public string ProgramId => "SshServer";
        public string DisplayName => "SSH Server";

        public ProgramInstance CreateInstance(ProgramRuntimeContext context,
            InstalledProgramState installed) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (installed == null) {
                throw new ArgumentNullException(nameof(installed));
            }

            if (!context.HasSourceProcessId) {
                throw new InvalidOperationException("SshServer requires a source process ID.");
            }

            var localDeviceState = context.SourceComputerDevice;
            var process = localDeviceState.ProcessTable.GetProcess(context.SourceProcessId);

            if (process == null) {
                throw new InvalidOperationException(
                    "Could not resolve process '" +
                    context.SourceProcessId +
                    "' on computer device '" +
                    context.SourceComputerDevice +
                    "'."
                );
            }

            return new SshServerProgramInstance(context, installed, process);
        }
    }
}