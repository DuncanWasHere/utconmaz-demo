using System;

namespace Utconmaz.Computers {
    public sealed class SshClientProgramInstance : ProgramInstance {
        public SshClientProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SshCommandLineAdapter();
        }

        private sealed class SshCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "ssh";
            public string HelpText => "ssh <user>@<host> <command>";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not SshClientProgramInstance ssh) {
                    throw new InvalidOperationException(
                        "SSH command adapter requires an SshClientProgramInstance.");
                }

                if (context.Arguments.Length < 2) {
                    return ShellCommandResult.Error("ssh: usage: ssh <user>@<host> <command>");
                }

                string target = context.Arguments[0];
                int atIndex = target.IndexOf('@');
                if (atIndex <= 0 || atIndex == target.Length - 1) {
                    return ShellCommandResult.Error("ssh: target must be in the form <user>@<host>");
                }

                string userName = target.Substring(0, atIndex);
                string hostName = target.Substring(atIndex + 1);
                string commandLine = string.Join(" ", context.Arguments, 1, context.Arguments.Length - 1);

                DnsLookupResult dnsResult = ResolveHost(ssh.RuntimeContext, hostName);
                if (!dnsResult.Success) {
                    return ShellCommandResult.Error("ssh: could not resolve host '" + hostName + "'");
                }

                ResolveClientCredentials(ssh.RuntimeContext, out string publicKeyText, out string fingerprint,
                    out string passwordToken);

                SshRequest request = new SshRequest(
                    userName,
                    passwordToken,
                    commandLine,
                    publicKeyText,
                    fingerprint
                );

                ProgramResponse response = SendPacket(
                    ssh.RuntimeContext,
                    dnsResult.IpAddress,
                    22,
                    PacketProtocol.Tcp,
                    "exec",
                    request.Serialize()
                );

                if (!response.Success) {
                    return ShellCommandResult.Error("ssh: " + response.Payload);
                }

                SshResponse sshResponse;
                try {
                    sshResponse = SshResponse.Deserialize(response.Payload ?? string.Empty);
                } catch (Exception exception) {
                    throw new InvalidOperationException("ssh: invalid response payload. " + exception.Message,
                        exception);
                }

                if (sshResponse.Success) {
                    return ShellCommandResult.Ok(sshResponse.Output);
                }

                return ShellCommandResult.Error(
                    string.IsNullOrWhiteSpace(sshResponse.Output) ? "ssh: remote command failed" : sshResponse.Output,
                    sshResponse.ExitCode
                );
            }

            private static DnsLookupResult ResolveHost(ProgramRuntimeContext runtimeContext, string hostName) {
                DnsClient dnsClient = new DnsClient(runtimeContext, "dns");
                return dnsClient.Resolve(hostName);
            }

            private static ProgramResponse SendPacket(
                ProgramRuntimeContext runtimeContext,
                IpAddress destinationIp,
                int destinationPort,
                PacketProtocol protocol,
                string requestType,
                string payload
            ) {
                NetworkNodeState sourceNode = runtimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
                int sourcePort = ResolveEphemeralPort(runtimeContext.SourceProcessId);

                Packet packet = new Packet(
                    ResolveSourceIp(sourceNode, destinationIp),
                    destinationIp,
                    protocol,
                    sourcePort,
                    destinationPort,
                    requestType,
                    payload
                );

                if (IsLocalAddress(sourceNode, destinationIp)) {
                    RouteEntry localRoute = sourceNode.ResolveRoute(destinationIp);
                    string ingressInterfaceId = localRoute != null ? localRoute.InterfaceId : string.Empty;
                    return sourceNode.ReceivePacket(packet, ingressInterfaceId);
                }

                return sourceNode.SendPacket(packet);
            }

            private static bool IsLocalAddress(NetworkNodeState sourceNode, IpAddress destinationIp) {
                if (destinationIp.IsLoopback) {
                    return true;
                }

                return sourceNode.GetInterfaceByIp(destinationIp) != null;
            }

            private static IpAddress ResolveSourceIp(NetworkNodeState sourceNode, IpAddress destinationIp) {
                if (destinationIp.IsLoopback) {
                    return IpAddress.FromBytes(127, 0, 0, 1);
                }

                RouteEntry route = sourceNode.ResolveRoute(destinationIp);
                if (route != null) {
                    NetworkInterfaceState egress = sourceNode.GetInterfaceById(route.InterfaceId);
                    if (egress != null && !egress.IpAddress.IsZero) {
                        return egress.IpAddress;
                    }
                }

                for (int i = 0; i < sourceNode.Interfaces.Count; i++) {
                    NetworkInterfaceState networkInterface = sourceNode.Interfaces[i];
                    if (networkInterface != null && !networkInterface.IpAddress.IsZero && !networkInterface.IpAddress.IsLoopback) {
                        return networkInterface.IpAddress;
                    }
                }

                return IpAddress.FromBytes(127, 0, 0, 1);
            }

            private static int ResolveEphemeralPort(int processId) {
                int safeProcessId = Math.Max(1, processId);
                return 32768 + (safeProcessId % 28232);
            }

            private static void ResolveClientCredentials(
                ProgramRuntimeContext runtimeContext,
                out string publicKeyText,
                out string fingerprint,
                out string passwordToken
            ) {
                publicKeyText = string.Empty;
                fingerprint = string.Empty;
                passwordToken = string.Empty;

                if (runtimeContext == null || runtimeContext.SecurityContext == null) {
                    return;
                }

                UserAccountState user = Programtilities.GetAuthenticatedUser(runtimeContext);
                passwordToken = user.PasswordToken ?? string.Empty;

                StorageDeviceState device = runtimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                if (!SshKey.TryFindDefaultPrivateKey(device, user, out FileEntryState privateKeyFile)) {
                    return;
                }

                if (!SshKey.TryReadPrivateKey(privateKeyFile, out SshKey.ParsedPrivateKey privateKey)) {
                    return;
                }

                publicKeyText = SshKey.GetPublicKeyLineFromPrivateKey(privateKey);
                fingerprint = privateKey.Fingerprint;
            }
        }
    }
}
