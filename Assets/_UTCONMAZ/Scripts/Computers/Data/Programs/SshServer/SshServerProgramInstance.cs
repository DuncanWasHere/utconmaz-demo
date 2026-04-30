using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class SshServerProgramInstance : ProgramInstance {
        private const int DefaultPort = 22;

        public SshServerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public int Port { get; private set; } = DefaultPort;

        public override IEnumerable<PortBindingState> CreatePortBindings() {
            yield return new PortBindingState(
                PacketProtocol.Tcp,
                Port,
                Process.Pid,
                InstalledProgram.ProgramId,
                Process.ExecutableName
            );
        }

        public override ProgramResponse HandleNetworkPacket(Packet packet) {
            if (packet == null) {
                throw new ArgumentNullException(nameof(packet));
            }

            SshRequest request;
            try {
                request = SshRequest.Deserialize(packet.Payload ?? string.Empty);
            } catch (Exception exception) {
                return ProgramResponse.Error("bad_request", "SSH request payload was invalid. " + exception.Message, new List<string>());
            }

            if (string.IsNullOrWhiteSpace(request.UserName)) {
                return ProgramResponse.Error("bad_request", "SSH request did not include a username.", new List<string>());
            }

            ComputerDeviceState localDeviceState = RuntimeContext.SourceComputerDevice;

            if (!localDeviceState.Security.TryGetAccount(request.UserName, out UserAccountState account)) {
                return ProgramResponse.Error("auth_failed", "Authentication failed. Unknown user '" + request.UserName + "'.", new List<string>());
            }

            if (account.Disabled) {
                return ProgramResponse.Error("auth_failed", "Authentication failed. Account '" + account.UserName + "' is disabled.", new List<string>());
            }

            if (!account.RemoteLoginAllowed) {
                return ProgramResponse.Error("auth_failed", "Authentication failed. Account '" + account.UserName + "' is not allowed to log in remotely.", new List<string>());
            }

            bool authenticated = false;

            if (request.HasPublicKey) {
                authenticated = AuthenticateByPublicKey(localDeviceState, account, request.PublicKeyText);
            }

            if (!authenticated && request.HasPassword) {
                try {
                    localDeviceState.Security.VerifyCredentials(
                        account.UserName,
                        request.PasswordToken,
                        SessionOrigin.Remote
                    );
                    authenticated = true;
                } catch {
                    authenticated = false;
                }
            }

            if (!authenticated) {
                return ProgramResponse.Error("auth_failed", "SSH authentication failed for '" + account.UserName + "'.", new List<string>());
            }

            SecurityContext remoteSecurityContext = new SecurityContext(
                account,
                account.Groups,
                SessionOrigin.Remote,
                account.IsRoot,
                account.Administrator ? SecurityCapability.ElevatePrivileges : SecurityCapability.None
            );

            ShellSession shell = new ShellSession(
                RuntimeContext.ComputerWorld,
                localDeviceState,
                remoteSecurityContext
            );

            try {
                ShellCommandResult result;
                if (string.IsNullOrWhiteSpace(request.CommandLine)) {
                    result = ShellCommandResult.Ok(shell.GetPrompt());
                } else {
                    result = shell.Execute(request.CommandLine);
                }

                SshResponse response = new SshResponse(
                    result.Success,
                    result.ExitCode,
                    result.Output,
                    shell.GetPrompt()
                );

                return ProgramResponse.Ok(response.Serialize(), new List<string>());
            } catch (Exception exception) {
                return ProgramResponse.Error("ssh_exec_failed", exception.Message, new List<string>());
            }
        }

        private static bool AuthenticateByPublicKey(
            ComputerDeviceState localDeviceState,
            UserAccountState account,
            string publicKeyText
        ) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState));
            }

            if (account == null) {
                throw new ArgumentNullException(nameof(account));
            }

            if (string.IsNullOrWhiteSpace(publicKeyText)) {
                return false;
            }

            if (localDeviceState.StorageDevices.Count == 0) {
                return false;
            }

            StorageDeviceState storageDevice = localDeviceState.GetPrimaryStorageDeviceOrThrow();

            if (!SshKey.TryFindAuthorizedKeys(storageDevice, account, out FileEntryState authorizedKeysFile)) {
                return false;
            }

            if (authorizedKeysFile.File is not TextFile textFile) {
                return false;
            }

            string authorizedKeysText = textFile.textContent ?? string.Empty;
            return SshKey.PublicKeyExistsInAuthorizedKeys(authorizedKeysText, publicKeyText);
        }
    }
}
