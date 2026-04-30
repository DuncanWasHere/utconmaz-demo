using System;

namespace Utconmaz.Computers {
    public sealed class ProgramRequest {
        public ProgramRequest(
            ProgramRuntimeContext runtimeContext,
            IpAddress destinationIp,
            int destinationPort,
            PacketProtocol protocol,
            string serviceType,
            string requestType,
            string payload = ""
        ) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext), "Program runtime context cannot be null.");
            }

            if (destinationPort < 0 || destinationPort > 65535) {
                throw new ArgumentOutOfRangeException(nameof(destinationPort),
                    "Destination port must be between 0 and 65535.");
            }

            RuntimeContext = runtimeContext;
            SourceProcessId = runtimeContext.SourceProcessId;
            SourceSessionId = runtimeContext.SourceSessionId;
            SourceUserName = runtimeContext.SourceUserName;
            DestinationIp = destinationIp;
            DestinationPort = destinationPort;
            Protocol = protocol;
            ServiceType = serviceType ?? string.Empty;
            RequestType = requestType ?? string.Empty;
            Payload = payload ?? string.Empty;
        }

        public ProgramRequest(
            ProgramRuntimeContext runtimeContext,
            IpAddress destinationIp,
            PacketProtocol protocol,
            string requestType,
            string payload = ""
        ) {
            if (runtimeContext == null) {
                throw new ArgumentNullException(nameof(runtimeContext), "Program runtime context cannot be null.");
            }

            RuntimeContext = runtimeContext;
            SourceProcessId = runtimeContext.SourceProcessId;
            SourceSessionId = runtimeContext.SourceSessionId;
            SourceUserName = runtimeContext.SourceUserName;
            DestinationIp = destinationIp;
            DestinationPort = -1;
            Protocol = protocol;
            ServiceType = string.Empty;
            RequestType = requestType ?? string.Empty;
            Payload = payload ?? string.Empty;
        }

        public ProgramRuntimeContext RuntimeContext { get; }
        public string SourceNodeId { get; }
        public int SourceProcessId { get; }
        public string SourceSessionId { get; }
        public string SourceUserName { get; }
        public IpAddress DestinationIp { get; }
        public int DestinationPort { get; }
        public bool HasDestinationPort => DestinationPort >= 0;
        public bool HasSourceProcess => SourceProcessId > 0;
        public bool HasSourceSession => !string.IsNullOrWhiteSpace(SourceSessionId);
        public bool HasSourceUser => !string.IsNullOrWhiteSpace(SourceUserName);
        public PacketProtocol Protocol { get; }
        public string ServiceType { get; }
        public string RequestType { get; }
        public string Payload { get; }
    }
}
