using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class ProgramRuntimeContext {
        public ProgramRuntimeContext(
            ComputerWorldState computerWorld,
            ComputerDeviceState sourceComputerDevice,
            SecurityContext securityContext,
            Computer hostComputer = null,
            int sourceProcessId = -1,
            string sourceSessionId = ""
        ) {
            ComputerWorld = computerWorld ?? throw new ArgumentNullException(nameof(computerWorld));
            SourceComputerDevice = sourceComputerDevice ?? throw new ArgumentNullException(nameof(sourceComputerDevice));
            SecurityContext = securityContext ?? throw new ArgumentNullException(nameof(securityContext));
            HostComputer = hostComputer;
            SourceProcessId = sourceProcessId;
            SourceSessionId = sourceSessionId ?? string.Empty;
        }

        public ComputerWorldState ComputerWorld { get; }
        public ComputerDeviceState SourceComputerDevice { get; }
        public SecurityContext SecurityContext { get; }
        public Computer HostComputer { get; }
        public int SourceProcessId { get; }
        public string SourceSessionId { get; }

        public string SourceUserName => SecurityContext.EffectiveUserName;

        public bool HasHostComputer => HostComputer != null;
        public bool HasSourceProcessId => SourceProcessId > 0;
        public bool HasSourceSessionId => !string.IsNullOrWhiteSpace(SourceSessionId);

        public string RuntimeAudioOwnerId {
            get {
                if (HasSourceProcessId) {
                    return "process:" + SourceProcessId;
                }

                if (HasSourceSessionId) {
                    return "session:" + SourceSessionId;
                }

                return "runtime";
            }
        }
    }
}
