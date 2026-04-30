using System;

namespace Utconmaz.Computers {
    public sealed class GorillaDesktopJungleAssistantProgram : IProgram {
        public string ProgramId => "GorillaDesktopJungleAssistant";
        public string DisplayName => "Gorilla Desktop Jungle Assistant";

        public ProgramInstance CreateInstance(ProgramRuntimeContext context,
            InstalledProgramState installed) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (installed == null) {
                throw new ArgumentNullException(nameof(installed));
            }

            if (!context.HasSourceProcessId) {
                throw new InvalidOperationException("Gorilla Desktop Jungle Assistant requires a source process ID.");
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

            return new GorillaDesktopJungleAssistantProgramInstance(context, installed, process);
        }
    }
}