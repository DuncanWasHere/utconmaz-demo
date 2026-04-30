using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class ProgramResponse {
        private ProgramResponse(bool success, string status, string payload, List<string> hops) {
            Success = success;
            Status = status ?? string.Empty;
            Payload = payload ?? string.Empty;
            this.Hops = hops ?? throw new ArgumentNullException(nameof(hops), "Hop list cannot be null.");
        }

        /// <summary>
        ///     Whether the request completed successfully.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        ///     Machine-readable result status.
        /// </summary>
        public string Status { get; }

        /// <summary>
        ///     Program payload returned by the service.
        /// </summary>
        public string Payload { get; }

        /// <summary>
        ///     Nodes traversed while routing the request.
        /// </summary>
        public IReadOnlyList<string> Hops { get; }

        public static ProgramResponse Ok(string payload, List<string> hops) {
            return new ProgramResponse(true, "ok", payload, hops ?? new List<string>());
        }

        public static ProgramResponse Error(string status, string payload, List<string> hops) {
            if (string.IsNullOrWhiteSpace(status)) {
                throw new ArgumentException("Error status cannot be null or empty.", nameof(status));
            }

            return new ProgramResponse(false, status, payload, hops ?? new List<string>());
        }
    }
}