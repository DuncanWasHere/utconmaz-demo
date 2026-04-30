using System;

namespace Utconmaz.Computers {
    public sealed class DhcpClientProgram : IProgram {
        public string ProgramId => "DhcpClient";
        public string DisplayName => "DHCP Client";

        public ProgramInstance CreateInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed
        ) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (installed == null) {
                throw new ArgumentNullException(nameof(installed));
            }

            if (!context.HasSourceProcessId) {
                throw new InvalidOperationException("DHCP Client requires a source process ID.");
            }

            ComputerDeviceState localDeviceState = context.SourceComputerDevice;
            ProcessState process = localDeviceState.ProcessTable.GetProcess(context.SourceProcessId);

            if (process == null) {
                throw new InvalidOperationException(
                    "Could not resolve process '" +
                    context.SourceProcessId +
                    "' on computer device '" +
                    context.SourceComputerDevice.Id +
                    "'."
                );
            }

            return new DhcpClientProgramInstance(context, installed, process);
        }
    }
}
