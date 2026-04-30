using System;

namespace Utconmaz.Computers {
    public sealed class CliSoundPlayerProgram : IProgram {
        public string ProgramId => "CliSoundPlayer";
        public string DisplayName => "Sound Player";

        public ProgramInstance CreateInstance(ProgramRuntimeContext context,
            InstalledProgramState installed) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (installed == null) {
                throw new ArgumentNullException(nameof(installed));
            }

            if (!context.HasSourceProcessId) {
                throw new InvalidOperationException("Sound player requires a source process ID.");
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

            return new CliSoundPlayerProgramInstance(context, installed, process);
        }
    }
}