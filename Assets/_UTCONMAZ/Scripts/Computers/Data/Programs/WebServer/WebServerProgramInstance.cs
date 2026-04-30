using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class WebServerProgramInstance : ProgramInstance {
        private const int DefaultPort = 80;
        private const string DefaultDocRoot = "/www";

        public WebServerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public int Port { get; private set; } = DefaultPort;
        public string DocRoot { get; private set; } = DefaultDocRoot;
        public string DeviceId { get; private set; } = string.Empty;
        public bool Started { get; private set; }

        public override void Start() {
            if (Started) {
                return;
            }

            if (string.IsNullOrWhiteSpace(DeviceId)) {
                StorageDeviceState storageDevice = RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                DeviceId = storageDevice.Id;
            }

            DocRoot = NormalizeDocRoot(DocRoot);
            Started = true;
        }

        public override void Stop() {
            Started = false;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new HttpdCommandLineAdapter();
        }

        public override IEnumerable<PortBindingState> CreatePortBindings() {
            if (!Started) {
                yield break;
            }

            yield return new PortBindingState(
                PacketProtocol.Tcp,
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
                return ProgramResponse.Error("httpd_stopped", "HTTP server is not running.", new List<string>());
            }

            if (packet.Protocol != PacketProtocol.Tcp) {
                return ProgramResponse.Error("bad_protocol", "HTTP server only accepts TCP packets.", new List<string>());
            }

            if (!string.Equals(packet.RequestType, "GET", StringComparison.OrdinalIgnoreCase)) {
                return ProgramResponse.Error("bad_method", "HTTP server only supports GET.", new List<string>());
            }

            StorageDeviceState storageDevice = ResolveStorageDevice();
            string requestPath = NormalizeRequestPath(packet.Payload);
            string localPath = ResolveLocalPath(requestPath);

            FileEntryState fileEntry = storageDevice.GetFile(localPath);
            if (fileEntry == null || fileEntry.File == null) {
                return ProgramResponse.Error("not_found", "HTTP resource '" + requestPath + "' was not found.", new List<string>());
            }

            string contentType = StorageDeviceState.DetectContentType(fileEntry);
            string title = ComputerPath.GetFileName(fileEntry.Name);
            string textBody = string.Empty;
            int byteCount = fileEntry.File.size;

            if (fileEntry.File is TextFile textFile) {
                textBody = textFile.textContent ?? string.Empty;
                if (byteCount <= 0) {
                    byteCount = System.Text.Encoding.UTF8.GetByteCount(textBody);
                }

                if (string.Equals(contentType, "text/html", StringComparison.OrdinalIgnoreCase)) {
                    title = ExtractHtmlTitle(textBody, title);
                }
            }

            NetworkNodeState node = RuntimeContext.SourceComputerDevice.GetNetworkNodeOrThrow();
            WebResourceResponse response = new WebResourceResponse(
                requestPath,
                string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
                node.Id,
                storageDevice.Id,
                localPath,
                title,
                textBody,
                Math.Max(0, byteCount)
            );

            return ProgramResponse.Ok(response.Serialize(), new List<string>());
        }

        public bool TryIssueLease(
            NetworkNodeState clientNode,
            NetworkInterfaceState clientInterface,
            bool prefersPublicAddress,
            out DhcpLeaseState lease,
            out string errorMessage
        ) {
            lease = null;
            errorMessage = "HTTP server cannot issue DHCP leases.";
            return false;
        }

        private void Configure(int port, string docRoot, string deviceId) {
            if (port <= 0 || port > 65535) {
                throw new ArgumentOutOfRangeException(nameof(port), "HTTP server port must be between 1 and 65535.");
            }

            if (string.IsNullOrWhiteSpace(docRoot)) {
                throw new ArgumentException("HTTP server doc root cannot be null or empty.", nameof(docRoot));
            }

            Port = port;
            DocRoot = NormalizeDocRoot(docRoot);
            DeviceId = string.IsNullOrWhiteSpace(deviceId) ? string.Empty : deviceId.Trim();
        }

        private StorageDeviceState ResolveStorageDevice() {
            ComputerDeviceState localDeviceState = RuntimeContext.SourceComputerDevice;

            if (!string.IsNullOrWhiteSpace(DeviceId)) {
                for (int i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                    StorageDeviceState candidate = localDeviceState.StorageDevices[i];
                    if (candidate != null &&
                        string.Equals(candidate.Id, DeviceId, StringComparison.OrdinalIgnoreCase)) {
                        return candidate;
                    }
                }
            }

            return localDeviceState.GetPrimaryStorageDeviceOrThrow();
        }

        private string ResolveLocalPath(string requestPath) {
            string normalizedRequestPath = requestPath;
            if (normalizedRequestPath == "/") {
                normalizedRequestPath = "/index.html";
            }

            string relativePath = normalizedRequestPath.TrimStart('/');
            if (string.IsNullOrWhiteSpace(relativePath)) {
                relativePath = "index.html";
            }

            return ComputerPath.Combine(DocRoot, relativePath);
        }

        private static string NormalizeDocRoot(string path) {
            return ComputerPath.Normalize(string.IsNullOrWhiteSpace(path) ? DefaultDocRoot : path);
        }

        private static string NormalizeRequestPath(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return "/";
            }

            string normalized = path.Trim();

            int queryIndex = normalized.IndexOf('?');
            if (queryIndex >= 0) {
                normalized = normalized.Substring(0, queryIndex);
            }

            if (!normalized.StartsWith("/")) {
                normalized = "/" + normalized;
            }

            return ComputerPath.Normalize(normalized);
        }

        private static string ExtractHtmlTitle(string html, string fallback) {
            if (string.IsNullOrWhiteSpace(html)) {
                return fallback ?? string.Empty;
            }

            int titleStart = html.IndexOf("<title>", StringComparison.OrdinalIgnoreCase);
            int titleEnd = html.IndexOf("</title>", StringComparison.OrdinalIgnoreCase);

            if (titleStart < 0 || titleEnd <= titleStart) {
                return fallback ?? string.Empty;
            }

            titleStart += "<title>".Length;
            string title = html.Substring(titleStart, titleEnd - titleStart).Trim();
            return string.IsNullOrWhiteSpace(title) ? (fallback ?? string.Empty) : title;
        }

        private sealed class HttpdCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "httpd";
            public string HelpText => "httpd [docRoot] [port] [deviceId]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not WebServerProgramInstance httpd) {
                    throw new InvalidOperationException(
                        "HTTP server command adapter requires a WebServerProgramInstance."
                    );
                }

                string configuredDocRoot = DefaultDocRoot;
                int configuredPort = DefaultPort;
                string configuredDeviceId = string.Empty;

                if (context.Arguments.Length > 0) {
                    configuredDocRoot = context.Arguments[0];
                }

                if (context.Arguments.Length > 1) {
                    if (!int.TryParse(context.Arguments[1], out configuredPort)) {
                        return ShellCommandResult.Error("httpd: invalid port '" + context.Arguments[1] + "'");
                    }
                }

                if (context.Arguments.Length > 2) {
                    configuredDeviceId = context.Arguments[2];
                }

                if (context.Arguments.Length > 3) {
                    return ShellCommandResult.Error("httpd: usage: httpd [docRoot] [port] [deviceId]");
                }

                httpd.Configure(configuredPort, configuredDocRoot, configuredDeviceId);
                httpd.Start();

                return ShellCommandResult.Ok(
                    "httpd listening on tcp/" +
                    httpd.Port +
                    " device=" +
                    (string.IsNullOrWhiteSpace(httpd.DeviceId) ? "(auto)" : httpd.DeviceId) +
                    " docRoot=" +
                    httpd.DocRoot
                );
            }
        }
    }
}
