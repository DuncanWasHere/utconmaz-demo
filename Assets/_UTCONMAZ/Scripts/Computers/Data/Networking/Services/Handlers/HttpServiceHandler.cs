using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class HttpServiceHandler : INetworkServiceHandler {
        public string ServiceType => "http";

        public ProgramResponse Handle(IServiceExecutionContext context) {
            return WebServiceHandler.HandleRequest(context);
        }
    }

    internal static class WebServiceHandler {
        public static ProgramResponse HandleRequest(IServiceExecutionContext context) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            string storageDeviceId = string.Empty;
            context.Binding.TryGetSetting("deviceId", out storageDeviceId);

            if (!context.Binding.TryGetSetting("docRoot", out string docRoot)) {
                return ProgramResponse.Error(
                    "misconfigured",
                    "Web service missing 'docRoot' setting.",
                    new List<string>()
                );
            }

            StorageDeviceState storageDevice = ResolveStorageDevice(context, storageDeviceId);
            if (storageDevice == null) {
                return ProgramResponse.Error(
                    "misconfigured",
                    "Web service could not resolve its storage device.",
                    new List<string>()
                );
            }

            string requestPath = NormalizeRequestPath(context.Request.Payload);
            string fullPath = ResolveResourcePath(docRoot, requestPath);

            FileEntryState file = storageDevice.GetFile(fullPath);
            if (file == null) {
                return ProgramResponse.Error(
                    "not_found",
                    "Web resource not found: " + fullPath,
                    new List<string>()
                );
            }

            string contentType = ResolveContentType(file);
            string title = ResolveTitle(file, fullPath);
            string textBody = ResolveTextBody(file);
            int byteCount = ResolveByteCount(file, textBody);

            WebResourceResponse response = new WebResourceResponse(
                requestPath,
                contentType,
                context.TargetNode.Id,
                storageDevice.Id,
                fullPath,
                title,
                textBody,
                byteCount
            );

            return ProgramResponse.Ok(response.Serialize(), new List<string>());
        }

        private static StorageDeviceState ResolveStorageDevice(IServiceExecutionContext context, string storageDeviceId) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (!string.IsNullOrWhiteSpace(storageDeviceId)) {
                return context.ResolveStorageDevice(storageDeviceId);
            }

            ComputerDeviceState localDeviceState = ResolveLocalDeviceState(context);
            if (localDeviceState.StorageDevices.Count == 0) {
                return null;
            }

            return localDeviceState.GetPrimaryStorageDeviceOrThrow();
        }

        private static ComputerDeviceState ResolveLocalDeviceState(IServiceExecutionContext context) {
            if (context == null) {
                throw new ArgumentNullException(nameof(context));
            }

            if (context.TargetNode == null) {
                throw new InvalidOperationException("HTTP service execution context is missing the target node.");
            }

            return context.TargetNode.GetComputerDeviceOrThrow();
        }

        private static string NormalizeRequestPath(string payload) {
            string requestPath = string.IsNullOrWhiteSpace(payload) ? "/" : payload.Trim();

            if (!requestPath.StartsWith("/")) {
                requestPath = "/" + requestPath;
            }

            while (requestPath.Contains("//")) {
                requestPath = requestPath.Replace("//", "/");
            }

            return requestPath;
        }

        private static string ResolveResourcePath(string docRoot, string requestPath) {
            if (requestPath == "/") {
                return ComputerPath.Combine(docRoot, "index.html");
            }

            string relativePath = requestPath.TrimStart('/');

            if (!relativePath.Contains(".") && !relativePath.EndsWith("/")) {
                relativePath += "/index.html";
            }

            return ComputerPath.Combine(docRoot, relativePath);
        }

        private static string ResolveContentType(FileEntryState file) {
            if (file == null || file.File == null) {
                return "binary";
            }

            if (file.File is WebDocumentFile) {
                return "html";
            }

            if (file.File is TextFile) {
                return "text";
            }

            if (file.File is ImageFile) {
                return "image";
            }

            if (file.File is ExecutableFile) {
                return "executable";
            }

            return "binary";
        }

        private static string ResolveTitle(FileEntryState file, string fullPath) {
            if (file != null &&
                file.File is WebDocumentFile webDocumentFile &&
                !string.IsNullOrWhiteSpace(webDocumentFile.pageTitle)) {
                return webDocumentFile.pageTitle;
            }

            return ComputerPath.GetFileName(fullPath);
        }

        private static string ResolveTextBody(FileEntryState file) {
            if (file != null && file.File is TextFile textFile) {
                return textFile.textContent ?? string.Empty;
            }

            return string.Empty;
        }

        private static int ResolveByteCount(FileEntryState file, string textBody) {
            if (file != null && file.File != null && file.File.size > 0) {
                return file.File.size;
            }

            if (!string.IsNullOrEmpty(textBody)) {
                return Encoding.UTF8.GetByteCount(textBody);
            }

            return 0;
        }
    }
}
