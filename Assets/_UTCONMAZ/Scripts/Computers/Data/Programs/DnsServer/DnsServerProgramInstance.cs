using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class DnsServerProgramInstance : ProgramInstance {
        private const int DefaultPort = 53;

        public DnsServerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public int Port { get; private set; } = DefaultPort;
        public bool Started { get; private set; }

        public override void Start() {
            if (Started) {
                return;
            }

            Started = true;
        }

        public override void Stop() {
            Started = false;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new DnsdCommandLineAdapter();
        }

        public override IEnumerable<PortBindingState> CreatePortBindings() {
            if (!Started) {
                yield break;
            }

            yield return new PortBindingState(
                PacketProtocol.Udp,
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

            if (!Started) {
                return ProgramResponse.Error("dnsd_stopped", "DNS server is not running.", new List<string>());
            }

            if (packet.Protocol != PacketProtocol.Udp) {
                return ProgramResponse.Error("bad_protocol", "DNS server only accepts UDP packets.", new List<string>());
            }

            string hostName = packet.Payload ?? string.Empty;
            if (string.IsNullOrWhiteSpace(hostName)) {
                return ProgramResponse.Error("bad_request", "DNS query host name cannot be blank.", new List<string>());
            }

            if (!RuntimeContext.ComputerWorld.TryResolveHost(hostName, out IpAddress resolvedIp)) {
                return ProgramResponse.Error("dns_not_found", "Could not resolve host '" + hostName + "'.", new List<string>());
            }

            return ProgramResponse.Ok(resolvedIp.ToString(), new List<string>());
        }

        private void Configure(int port) {
            if (port <= 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "DNS server port must be between 1 and 65535.");
            }

            Port = port;
        }

        private sealed class DnsdCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "dnsd";
            public string HelpText => "dnsd [port]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not DnsServerProgramInstance dnsd) {
                    throw new InvalidOperationException(
                        "DNS server command adapter requires a DnsServerProgramInstance.");
                }

                int configuredPort = DefaultPort;

                if (context.Arguments.Length > 0) {
                    if (!int.TryParse(context.Arguments[0], out configuredPort)) {
                        return ShellCommandResult.Error("dnsd: invalid port '" + context.Arguments[0] + "'");
                    }
                }

                if (context.Arguments.Length > 1) {
                    return ShellCommandResult.Error("dnsd: usage: dnsd [port]");
                }

                dnsd.Configure(configuredPort);
                dnsd.Start();

                return ShellCommandResult.Ok("dnsd listening on udp/" + dnsd.Port);
            }
        }
    }
}
