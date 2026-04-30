using System;

namespace Utconmaz.Computers {
    public readonly struct WebBrowserAddress {
        public WebBrowserAddress(string hostName, int port, string path, bool secure) {
            if (string.IsNullOrWhiteSpace(hostName)) {
                throw new ArgumentException("Browser host name cannot be null or empty.", nameof(hostName));
            }

            if (port < 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "Browser port must be between 0 and 65535.");
            }

            HostName = ComputerName.NormalizeHost(hostName);
            Port = port;
            Path = NormalizePath(path);
            Secure = secure;
        }

        /// <summary>
        ///     Target host name or IPv4 literal in the simulated network.
        /// </summary>
        public string HostName { get; }

        /// <summary>
        ///     Target web service port.
        /// </summary>
        public int Port { get; }

        /// <summary>
        ///     Requested path on the remote host.
        /// </summary>
        public string Path { get; }

        /// <summary>
        ///     Whether the browser considers this a secure address.
        /// </summary>
        public bool Secure { get; }

        public static WebBrowserAddress Parse(string text) {
            if (string.IsNullOrWhiteSpace(text)) {
                throw new ArgumentException("Browser address text cannot be null or empty.", nameof(text));
            }

            var working = text.Trim();
            var secure = false;

            if (working.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) {
                secure = true;
                working = working.Substring("https://".Length);
            } else if (working.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) {
                working = working.Substring("http://".Length);
            }

            if (working.Length == 0) {
                throw new InvalidOperationException("Browser address did not contain a host name.");
            }

            string hostAndPort;
            string path;

            var slashIndex = working.IndexOf('/');
            if (slashIndex >= 0) {
                hostAndPort = working.Substring(0, slashIndex);
                path = working.Substring(slashIndex);
            } else {
                hostAndPort = working;
                path = "/";
            }

            if (string.IsNullOrWhiteSpace(hostAndPort)) {
                throw new InvalidOperationException("Browser address did not contain a host name.");
            }

            var hostName = hostAndPort;
            var port = secure ? 443 : 80;

            var colonIndex = hostAndPort.LastIndexOf(':');
            if (colonIndex > 0 && colonIndex < hostAndPort.Length - 1) {
                var portText = hostAndPort.Substring(colonIndex + 1);
                if (!int.TryParse(portText, out port)) {
                    throw new InvalidOperationException("Browser address contained an invalid port: " + portText);
                }

                hostName = hostAndPort.Substring(0, colonIndex);
            }

            return new WebBrowserAddress(hostName, port, path, secure);
        }

        public override string ToString() {
            var scheme = Secure ? "https" : "http";
            var defaultPort = (!Secure && Port == 80) || (Secure && Port == 443);

            if (defaultPort) {
                return scheme + "://" + HostName + Path;
            }

            return scheme + "://" + HostName + ":" + Port + Path;
        }

        private static string NormalizePath(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return "/";
            }

            var normalized = path.Trim().Replace('\\', '/');
            if (!normalized.StartsWith("/")) {
                normalized = "/" + normalized;
            }

            while (normalized.Contains("//")) {
                normalized = normalized.Replace("//", "/");
            }

            return normalized;
        }
    }
}