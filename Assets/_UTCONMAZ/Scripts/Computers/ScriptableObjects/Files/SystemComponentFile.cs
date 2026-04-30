using UnityEngine;

namespace Utconmaz.Computers {
    public enum SystemComponentKind {
        BootKernel,
        BootInit,
        BootManifest,
        RootAuthority,
        RootRecovery,
        RootTrustStore
    }

    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/System Component")]
    public sealed class SystemComponentFile : File {
        [Tooltip("Stable internal identifier for this simulated system component.")]
        public string componentId = "sys.component";

        [Tooltip("What role this component serves in the simulated operating system.")]
        public SystemComponentKind componentKind = SystemComponentKind.BootKernel;

        [Tooltip("Whether deleting this component prevents the device from booting.")]
        public bool requiredForBoot = true;

        [Tooltip("Whether deleting this component prevents interactive shell access.")]
        public bool requiredForShell;

        [Tooltip("Whether deleting this component prevents privileged recovery or administration flows.")]
        public bool requiredForRecovery;

        [Tooltip("Human-readable description shown in debug output or repair flows.")] [TextArea]
        public string description = "Critical simulated operating system component.";
    }
}