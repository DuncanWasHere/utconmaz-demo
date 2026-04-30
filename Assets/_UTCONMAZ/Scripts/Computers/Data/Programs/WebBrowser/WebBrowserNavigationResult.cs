using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class WebBrowserNavigationResult {
        private WebBrowserNavigationResult(
            bool success,
            string status,
            string message,
            WebBrowserDocument document,
            IReadOnlyList<string> hops
        ) {
            Success = success;
            Status = status ?? string.Empty;
            Message = message ?? string.Empty;
            Document = document;
            Hops = hops ?? Array.Empty<string>();
        }

        /// <summary>
        ///     Whether the navigation completed successfully.
        /// </summary>
        public bool Success { get; }

        /// <summary>
        ///     Machine-readable browser result status.
        /// </summary>
        public string Status { get; }

        /// <summary>
        ///     Human-readable browser result message.
        /// </summary>
        public string Message { get; }

        /// <summary>
        ///     Loaded document, if navigation succeeded.
        /// </summary>
        public WebBrowserDocument Document { get; }

        /// <summary>
        ///     Nodes traversed while reaching the destination.
        /// </summary>
        public IReadOnlyList<string> Hops { get; }

        public static WebBrowserNavigationResult Ok(WebBrowserDocument document, IReadOnlyList<string> hops) {
            if (document == null) {
                throw new ArgumentNullException(nameof(document), "Browser document cannot be null.");
            }

            return new WebBrowserNavigationResult(true, "ok", string.Empty, document, hops);
        }

        public static WebBrowserNavigationResult Error(string status, string message, IReadOnlyList<string> hops) {
            if (string.IsNullOrWhiteSpace(status)) {
                throw new ArgumentException("Browser error status cannot be null or empty.", nameof(status));
            }

            return new WebBrowserNavigationResult(false, status, message, null, hops);
        }
    }
}