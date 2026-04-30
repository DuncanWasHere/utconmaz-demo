using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class DnsServiceHandler : INetworkServiceHandler {
        public string ServiceType => "dns";

        public ProgramResponse Handle(IServiceExecutionContext context) {
            var host = (context.Request.Payload ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(host)) {
                return ProgramResponse.Error("bad_request", "DNS request payload was empty.", new List<string>());
            }

            if (!context.ComputerWorld.TryResolveHost(host, out var ipAddress)) {
                return ProgramResponse.Error("not_found", "Host not found: " + host, new List<string>());
            }

            return ProgramResponse.Ok(ipAddress.ToString(), new List<string>());
        }
    }
}