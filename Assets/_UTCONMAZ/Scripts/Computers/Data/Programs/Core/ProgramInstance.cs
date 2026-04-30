using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    public abstract class ProgramInstance {
        protected ProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) {
            RuntimeContext = context ?? throw new ArgumentNullException(nameof(context));
            InstalledProgram = installed ?? throw new ArgumentNullException(nameof(installed));
            Process = process ?? throw new ArgumentNullException(nameof(process));
        }

        public ProgramRuntimeContext RuntimeContext { get; }
        public InstalledProgramState InstalledProgram { get; }
        public ProcessState Process { get; }

        protected Computer Computer => RuntimeContext.HostComputer;

        public virtual void Start() { }

        public virtual void Stop() { }

        public virtual ICommandLineAdapter CreateCommandLineAdapter() {
            return null;
        }

        public virtual IEnumerable<PortBindingState> CreatePortBindings() {
            yield break;
        }

        public virtual ProgramResponse HandleNetworkPacket(Packet packet) {
            return ProgramResponse.Error(
                "port_unhandled",
                "Program '" + InstalledProgram.ProgramId + "' does not handle network packets.",
                new List<string>()
            );
        }
    }
}
