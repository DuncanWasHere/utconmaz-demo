using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class PingResult {
        private PingResult(bool success, string status, string message, IReadOnlyList<string> hops) {
            Success = success;
            Status = status ?? string.Empty;
            Message = message ?? string.Empty;
            Hops = hops ?? Array.Empty<string>();
        }

        /// <summary>
        ///     Whether the ping succeeded.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        ///     Machine-readable ping result status.
        /// </summary>
        public string Status { get; }

        /// <summary>
        ///     Human-readable ping output.
        /// </summary>
        public string Message { get; }

        /// <summary>
        ///     Nodes traversed while reaching the destination.
        /// </summary>
        public IReadOnlyList<string> Hops { get; }

        public static PingResult Ok(string message, IReadOnlyList<string> hops) {
            return new PingResult(true, "ok", message, hops);
        }

        public static PingResult Error(string status, string message, IReadOnlyList<string> hops) {
            if (string.IsNullOrWhiteSpace(status)) {
                throw new ArgumentException("Ping error status cannot be null or empty.", nameof(status));
            }

            return new PingResult(false, status, message, hops);
        }
    }
}