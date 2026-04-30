using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class DhcpClientProgramInstance : ProgramInstance {
        private bool started;

        public DhcpClientProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override void Start() {
            if (started) {
                return;
            }

            started = true;
            AcquireLeases();
        }

        public override void Stop() {
            started = false;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new DhcpCommandLineAdapter();
        }

        private void AcquireLeases() {
            ComputerDeviceState device = RuntimeContext.SourceComputerDevice;
            NetworkNodeState node = device.GetNetworkNodeOrThrow();
            DhcpClient client = new DhcpClient(device);

            for (int i = 0; i < node.Interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = node.Interfaces[i];
                if (networkInterface == null) {
                    continue;
                }

                if (!networkInterface.DhcpEnabled || !networkInterface.IsUp) {
                    continue;
                }

                if (networkInterface.IpAddress.IsLoopback) {
                    continue;
                }

                if (string.Equals(networkInterface.SegmentId, "loopback", StringComparison.Ordinal)) {
                    continue;
                }

                if (!client.TryAcquireLease(networkInterface, out DhcpLeaseState lease, out string errorMessage)) {
                    Debug.LogWarning(
                        "DhcpClientProgramInstance: DHCP acquisition failed for interface '" +
                        networkInterface.Name +
                        "' on device '" +
                        device.Id +
                        "'. " +
                        errorMessage
                    );
                    continue;
                }

                node.ApplyDhcpLease(networkInterface, lease);

                Debug.Log(
                    "DhcpClientProgramInstance: Acquired lease " +
                    lease.AssignedIpAddress +
                    "/" +
                    lease.PrefixLength +
                    " for interface '" +
                    networkInterface.Name +
                    "' on device '" +
                    device.Id +
                    "'."
                );
            }
        }

        private sealed class DhcpCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "dhcp";
            public string HelpText => "dhcp [renew]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not DhcpClientProgramInstance dhcp) {
                    throw new InvalidOperationException(
                        "DHCP command adapter requires a DhcpClientProgramInstance."
                    );
                }

                if (context.Arguments.Length > 1) {
                    return ShellCommandResult.Error("dhcp: usage: dhcp [renew]");
                }

                if (context.Arguments.Length == 1 &&
                    !string.Equals(context.Arguments[0], "renew", StringComparison.OrdinalIgnoreCase)) {
                    return ShellCommandResult.Error("dhcp: usage: dhcp [renew]");
                }

                dhcp.AcquireLeases();
                return ShellCommandResult.Ok("dhcp: lease acquisition complete");
            }
        }
    }
}
