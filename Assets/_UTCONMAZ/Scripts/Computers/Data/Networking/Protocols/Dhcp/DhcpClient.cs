using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class DhcpClient {
        private readonly ComputerDeviceState sourceDevice;

        public DhcpClient(ComputerDeviceState sourceDevice) {
            this.sourceDevice = sourceDevice ?? throw new ArgumentNullException(nameof(sourceDevice));
        }

        public bool TryAcquireLease(
            NetworkInterfaceState networkInterface,
            out DhcpLeaseState lease,
            out string errorMessage
        ) {
            if (networkInterface == null) {
                throw new ArgumentNullException(nameof(networkInterface));
            }

            ComputerWorldState computerWorld = sourceDevice.GetComputerWorldOrThrow();
            NetworkNodeState clientNode = sourceDevice.GetNetworkNodeOrThrow();
            NetworkSegmentState localSegment = computerWorld.GetSegmentById(networkInterface.SegmentId);

            if (localSegment == null) {
                lease = null;
                errorMessage = "Interface segment '" + networkInterface.SegmentId + "' does not exist.";
                return false;
            }

            List<(NetworkNodeState Node, PortBindingState Binding, DhcpServerProgramInstance Server)> candidates =
                FindDhcpServersOnSegment(computerWorld, localSegment);

            if (candidates.Count == 0) {
                lease = null;
                errorMessage = "No DHCP process is listening on segment '" + localSegment.Name + "'.";
                return false;
            }

            bool prefersPublicAddress = sourceDevice.SourceDevice != null && sourceDevice.SourceDevice.prefersPublicAddress;
            errorMessage = string.Empty;

            for (int i = 0; i < candidates.Count; i++) {
                DhcpServerProgramInstance server = candidates[i].Server;
                if (server.TryIssueLease(
                        clientNode,
                        networkInterface,
                        prefersPublicAddress,
                        out lease,
                        out errorMessage
                    )) {
                    return true;
                }
            }

            lease = null;

            if (string.IsNullOrWhiteSpace(errorMessage)) {
                errorMessage = "No DHCP server on the local segment could issue a lease.";
            }

            return false;
        }

        private static List<(NetworkNodeState Node, PortBindingState Binding, DhcpServerProgramInstance Server)> FindDhcpServersOnSegment(
            ComputerWorldState computerWorld,
            NetworkSegmentState segment
        ) {
            List<(NetworkNodeState Node, PortBindingState Binding, DhcpServerProgramInstance Server)> candidates = new();

            for (int i = 0; i < computerWorld.NetworkNodes.Count; i++) {
                NetworkNodeState node = computerWorld.NetworkNodes[i];
                if (node == null || !node.Online) {
                    continue;
                }

                NetworkInterfaceState serverInterface = node.GetInterfaceBySegment(segment.Id);
                if (serverInterface == null || !serverInterface.IsUp) {
                    continue;
                }

                ComputerDeviceState device = node.GetComputerDeviceOrThrow();

                for (int j = 0; j < node.PortBindings.Count; j++) {
                    PortBindingState binding = node.PortBindings[j];
                    if (binding == null || !binding.Listening) {
                        continue;
                    }

                    if (binding.Protocol != PacketProtocol.Udp || binding.Port != 67) {
                        continue;
                    }

                    if (!device.TryGetRunningProgramByProcessId(binding.ProcessId, out ProgramInstance instance)) {
                        continue;
                    }

                    if (instance is not DhcpServerProgramInstance server) {
                        continue;
                    }

                    candidates.Add((node, binding, server));
                }
            }

            return candidates;
        }
    }
}
