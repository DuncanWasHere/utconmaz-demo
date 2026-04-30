using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class IcmpProtocolHandler : INetworkProtocolHandler {
        public PacketProtocol Protocol => PacketProtocol.Icmp;

        public ProgramResponse Handle(IProtocolExecutionContext context) {
            switch (context.Request.RequestType) {
                case "echo":
                case "echo_request":
                    return HandleEchoRequest(context);

                default:
                    return ProgramResponse.Error(
                        "icmp_request_unsupported",
                        "Unsupported ICMP request type '" + context.Request.RequestType + "'.",
                        new List<string>()
                    );
            }
        }

        private static ProgramResponse HandleEchoRequest(IProtocolExecutionContext context) {
            var reply =
                "Reply from " +
                context.TargetNode.HostName +
                " (" +
                context.Request.DestinationIp +
                ")";

            return ProgramResponse.Ok(reply, new List<string>());
        }
    }
}
