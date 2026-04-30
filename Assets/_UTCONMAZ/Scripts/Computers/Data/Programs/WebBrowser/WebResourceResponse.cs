using System;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class WebResourceResponse {
        public WebResourceResponse(
            string path,
            string contentType,
            string sourceNodeId,
            string sourceDeviceId,
            string sourceFilePath,
            string title = "",
            string textBody = "",
            int byteCount = 0
        ) {
            if (string.IsNullOrWhiteSpace(path)) {
                throw new ArgumentException("Web resource path cannot be null or empty.", nameof(path));
            }

            if (byteCount < 0) {
                throw new ArgumentOutOfRangeException(nameof(byteCount), "Web resource byte count cannot be negative.");
            }

            Path = path;
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "program/octet-stream" : contentType;
            SourceNodeId = sourceNodeId ?? string.Empty;
            SourceDeviceId = sourceDeviceId ?? string.Empty;
            SourceFilePath = sourceFilePath ?? string.Empty;
            Title = title ?? string.Empty;
            TextBody = textBody ?? string.Empty;
            ByteCount = byteCount;
        }

        public string Path { get; }
        public string ContentType { get; }
        public string SourceNodeId { get; }
        public string SourceDeviceId { get; }
        public string SourceFilePath { get; }
        public string Title { get; }
        public string TextBody { get; }
        public int ByteCount { get; }

        public string Serialize() {
            return
                "path=" + Path + "\n" +
                "contentType=" + ContentType + "\n" +
                "sourceNode=" + SourceNodeId + "\n" +
                "sourceDevice=" + SourceDeviceId + "\n" +
                "sourcePath=" + SourceFilePath + "\n" +
                "title=" + Title + "\n" +
                "byteCount=" + ByteCount.ToString(CultureInfo.InvariantCulture) + "\n" +
                "\n" +
                TextBody;
        }

        public static WebResourceResponse Deserialize(string payload) {
            if (payload == null) {
                throw new ArgumentNullException(nameof(payload));
            }

            var normalized = payload.Replace("\r\n", "\n");
            var sections = normalized.Split(new[] { "\n\n" }, 2, StringSplitOptions.None);
            var headerBlock = sections.Length > 0 ? sections[0] : string.Empty;
            var body = sections.Length > 1 ? sections[1] : string.Empty;

            var path = string.Empty;
            var contentType = "program/octet-stream";
            var sourceNode = string.Empty;
            var sourceDevice = string.Empty;
            var sourcePath = string.Empty;
            var title = string.Empty;
            var byteCount = 0;

            var lines = headerBlock.Split('\n');
            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i];
                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0) {
                    continue;
                }

                var key = line.Substring(0, separatorIndex).Trim();
                var value = line.Substring(separatorIndex + 1);

                switch (key) {
                    case "path":
                        path = value;
                        break;
                    case "contentType":
                        contentType = value;
                        break;
                    case "sourceNode":
                        sourceNode = value;
                        break;
                    case "sourceDevice":
                        sourceDevice = value;
                        break;
                    case "sourcePath":
                        sourcePath = value;
                        break;
                    case "title":
                        title = value;
                        break;
                    case "byteCount":
                        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out byteCount);
                        break;
                }
            }

            if (string.IsNullOrWhiteSpace(path)) {
                throw new InvalidOperationException("Web resource payload was missing a path header.");
            }

            return new WebResourceResponse(path, contentType, sourceNode, sourceDevice, sourcePath, title, body,
                byteCount);
        }
    }
}