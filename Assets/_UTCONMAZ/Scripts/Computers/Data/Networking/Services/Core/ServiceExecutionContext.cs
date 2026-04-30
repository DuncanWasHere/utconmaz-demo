using System;

namespace Utconmaz.Computers {
    public sealed class ServiceExecutionContext : IServiceExecutionContext {
        public ServiceExecutionContext(
            ComputerWorldState computerWorld,
            NetworkNodeState sourceNode,
            NetworkNodeState targetNode,
            ServiceBindingState binding,
            ProgramRequest request
        ) {
            ComputerWorld = computerWorld ?? throw new ArgumentNullException(nameof(computerWorld));
            SourceNode = sourceNode ?? throw new ArgumentNullException(nameof(sourceNode));
            TargetNode = targetNode ?? throw new ArgumentNullException(nameof(targetNode));
            Binding = binding ?? throw new ArgumentNullException(nameof(binding));
            Request = request ?? throw new ArgumentNullException(nameof(request));
        }

        public ComputerWorldState ComputerWorld { get; }
        public NetworkNodeState SourceNode { get; }
        public NetworkNodeState TargetNode { get; }
        public ServiceBindingState Binding { get; }
        public ProgramRequest Request { get; }

        public StorageDeviceState ResolveStorageDevice(string deviceId) {
            if (string.IsNullOrWhiteSpace(deviceId)) {
                return null;
            }

            ComputerDeviceState targetComputerDevice = ResolveTargetComputerDevice();

            for (int i = 0; i < targetComputerDevice.StorageDevices.Count; i++) {
                StorageDeviceState storageDevice = targetComputerDevice.StorageDevices[i];
                if (storageDevice == null) {
                    continue;
                }

                if (string.Equals(storageDevice.Id, deviceId, StringComparison.OrdinalIgnoreCase)) {
                    return storageDevice;
                }
            }

            return null;
        }

        public FileEntryState ResolveFile(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return null;
            }

            ComputerDeviceState targetComputerDevice = ResolveTargetComputerDevice();

            for (int i = 0; i < targetComputerDevice.StorageDevices.Count; i++) {
                StorageDeviceState storageDevice = targetComputerDevice.StorageDevices[i];
                if (storageDevice == null) {
                    continue;
                }

                FileEntryState file = storageDevice.GetFile(path);
                if (file != null) {
                    return file;
                }
            }

            return null;
        }

        public DirectoryEntryState ResolveDirectory(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return null;
            }

            ComputerDeviceState targetComputerDevice = ResolveTargetComputerDevice();

            for (int i = 0; i < targetComputerDevice.StorageDevices.Count; i++) {
                StorageDeviceState storageDevice = targetComputerDevice.StorageDevices[i];
                if (storageDevice == null) {
                    continue;
                }

                DirectoryEntryState directory = storageDevice.GetDirectory(path);
                if (directory != null) {
                    return directory;
                }
            }

            return null;
        }

        private ComputerDeviceState ResolveTargetComputerDevice() {
            return TargetNode.GetComputerDeviceOrThrow();
        }
    }
}
