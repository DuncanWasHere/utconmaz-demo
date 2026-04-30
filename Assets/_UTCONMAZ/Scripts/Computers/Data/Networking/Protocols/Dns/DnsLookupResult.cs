using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class DnsLookupResult {
        private DnsLookupResult(
            bool success,
            string queriedHostName,
            IpAddress ipAddress,
            string status,
            string message,
            IReadOnlyList<string> hops
        ) {
            Success = success;
            QueriedHostName = queriedHostName ?? string.Empty;
            IpAddress = ipAddress;
            Status = status ?? string.Empty;
            Message = message ?? string.Empty;
            Hops = hops ?? Array.Empty<string>();
        }

        /// <summary>
        ///     Whether the DNS lookup succeeded.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        ///     Host name that was queried.
        /// </summary>
        public string QueriedHostName { get; }

        /// <summary>
        ///     Resolved IP address, when successful.
        /// </summary>
        public IpAddress IpAddress { get; }

        /// <summary>
        ///     Machine-readable lookup status.
        /// </summary>
        public string Status { get; }

        /// <summary>
        ///     Human-readable lookup result text.
        /// </summary>
        public string Message { get; }

        /// <summary>
        ///     Nodes traversed while querying the DNS service.
        /// </summary>
        public IReadOnlyList<string> Hops { get; }

        public static DnsLookupResult Ok(string queriedHostName, IpAddress ipAddress, IReadOnlyList<string> hops) {
            return new DnsLookupResult(true, queriedHostName, ipAddress, "ok", string.Empty, hops);
        }

        public static DnsLookupResult Error(string status, string message, IReadOnlyList<string> hops) {
            if (string.IsNullOrWhiteSpace(status)) {
                throw new ArgumentException("DNS error status cannot be null or empty.", nameof(status));
            }

            return new DnsLookupResult(false, string.Empty, default, status, message, hops);
        }
    }
}