using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class WebBrowserDocument {
        public WebBrowserDocument(
            WebBrowserAddress address,
            IpAddress resolvedIp,
            string title,
            string contentType,
            string body,
            string sourceNodeId,
            string sourceDeviceId,
            string sourceFilePath,
            File file,
            int byteCount,
            float transferDurationSeconds,
            int estimatedBitsPerSecond
        ) {
            Address = address;
            ResolvedIp = resolvedIp;
            Title = title ?? string.Empty;
            ContentType = contentType ?? string.Empty;
            Body = body ?? string.Empty;
            SourceNodeId = sourceNodeId ?? string.Empty;
            SourceDeviceId = sourceDeviceId ?? string.Empty;
            SourceFilePath = sourceFilePath ?? string.Empty;
            File = file;
            ByteCount = Math.Max(0, byteCount);
            TransferDurationSeconds = Mathf.Max(0f, transferDurationSeconds);
            EstimatedBitsPerSecond = Math.Max(0, estimatedBitsPerSecond);
        }

        public WebBrowserAddress Address { get; }
        public IpAddress ResolvedIp { get; }
        public string Title { get; }
        public string ContentType { get; }
        public string Body { get; }
        public string SourceNodeId { get; }
        public string SourceDeviceId { get; }
        public string SourceFilePath { get; }
        public File File { get; }
        public int ByteCount { get; }
        public float TransferDurationSeconds { get; }
        public int EstimatedBitsPerSecond { get; }

        public WebDocumentFile WebDocumentFile => File as WebDocumentFile;
        public TextFile TextFile => File as TextFile;
        public ImageFile ImageFile => File as ImageFile;

        public string PageId => WebDocumentFile != null ? WebDocumentFile.name : string.Empty;
        public VisualTreeAsset DocumentAsset => WebDocumentFile != null ? WebDocumentFile.documentAsset : null;

        public bool IsHtmlDocument => WebDocumentFile != null && DocumentAsset != null;

        public bool IsPlainText =>
            TextFile != null || string.Equals(ContentType, "text", StringComparison.OrdinalIgnoreCase);

        public bool IsImage =>
            ImageFile != null || string.Equals(ContentType, "image", StringComparison.OrdinalIgnoreCase);

        public bool IsDownloadableFile => !IsHtmlDocument && !IsPlainText && !IsImage && File != null;
    }
}