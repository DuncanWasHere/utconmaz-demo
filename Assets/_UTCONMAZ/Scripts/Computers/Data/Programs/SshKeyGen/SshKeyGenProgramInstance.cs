using System;

namespace Utconmaz.Computers {
    public sealed class SshKeyGenProgramInstance : ProgramInstance {
        public SshKeyGenProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SshKeyGenCommandLineAdapter();
        }

        private sealed class SshKeyGenCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "ssh-keygen";
            public string HelpText => "ssh-keygen";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not SshKeyGenProgramInstance sshKeyGen) {
                    throw new InvalidOperationException(
                        "ssh-keygen command adapter requires an SshKeyGenProgramInstance.");
                }

                var user = Programtilities.GetAuthenticatedUser(sshKeyGen.RuntimeContext);
                var device = sshKeyGen.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();

                var privateKeyPath = Programtilities.GetUserHomePath(user) + "/.ssh/id_ed25519";
                var publicKeyPath = Programtilities.GetUserHomePath(user) + "/.ssh/id_ed25519.pub";

                if (device.GetFile(privateKeyPath) != null || device.GetFile(publicKeyPath) != null) {
                    return ShellCommandResult.Error("ssh-keygen: key files already exist");
                }

                SshKey.EnsureDefaultKeyPair(device, user);

                return ShellCommandResult.Ok(
                    "Generated SSH keypair.\n" +
                    "Private key: " + privateKeyPath + "\n" +
                    "Public key: " + publicKeyPath
                );
            }
        }
    }
}