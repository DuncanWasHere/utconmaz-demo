using System;

namespace Utconmaz.Computers {
    public static class ShellBuiltins {
        public static void RegisterDefaults(ShellSession shell) {
            if (shell == null) {
                throw new ArgumentNullException(nameof(shell), "Cannot register builtins on a null shell session.");
            }

            ShellBuiltinRegistry.RegisterBuiltins(shell);
        }
    }
}