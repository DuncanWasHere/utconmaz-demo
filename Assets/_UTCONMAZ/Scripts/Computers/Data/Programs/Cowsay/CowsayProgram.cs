using System;

namespace Utconmaz.Computers.Programs.Cowsay {
    namespace Utconmaz.Computers {
        public sealed class CowsayProgram : IProgram {
            public string ProgramId => "Cowsay";
            public string DisplayName => "Cowsay";

            public ProgramInstance CreateInstance(ProgramRuntimeContext context,
                InstalledProgramState installed) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (installed == null) {
                    throw new ArgumentNullException(nameof(installed));
                }

                if (!context.HasSourceProcessId) {
                    throw new InvalidOperationException("Cowsay requires a source process ID.");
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

                return new CowsayProgramInstance(context, installed, process);
            }
        }
    }
}