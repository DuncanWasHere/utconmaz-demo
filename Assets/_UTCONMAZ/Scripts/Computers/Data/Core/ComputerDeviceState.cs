using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed partial class ComputerDeviceState {
        [SerializeField] private string id;
        [SerializeField] private ComputerDevice sourceDevice;
        [SerializeField] private string hostName;
        [SerializeField] private bool forwardingEnabled;
        [SerializeField] private bool poweredOn;
        [SerializeField] private List<StorageDeviceState> storageDevices = new();
        [SerializeField] private SecurityState security = new();
        [SerializeField] private ProcessTableState processTable = new();
        [SerializeField] private bool hardwareDestroyed;
        
        [NonSerialized] private NetworkNodeState networkNode;
        [NonSerialized] private ComputerWorldState computerWorld;
        [NonSerialized] private Action<bool> powerStateChanged;

        public ComputerDeviceState(
            string id,
            ComputerDevice sourceDevice,
            string hostName,
            bool poweredOn,
            bool forwardingEnabled
        ) {
            if (string.IsNullOrWhiteSpace(id)) {
                throw new ArgumentException("Computer device state ID cannot be null or empty.", nameof(id));
            }

            this.id = id;
            this.sourceDevice = sourceDevice;
            this.hostName = string.IsNullOrWhiteSpace(hostName)
                ? string.Empty
                : ComputerName.NormalizeHost(hostName);
            this.poweredOn = poweredOn;
            this.forwardingEnabled = forwardingEnabled;
        }

        public string Id => id;
        public ComputerDevice SourceDevice => sourceDevice;
        public string HostName => hostName;
        public bool ForwardingEnabled => forwardingEnabled;
        public bool PoweredOn => poweredOn;
        public bool HardwareDestroyed => hardwareDestroyed;
        public IReadOnlyList<StorageDeviceState> StorageDevices => storageDevices;
        public IReadOnlyList<StartupProgramDefinition> StartupPrograms => startupPrograms;
        public SecurityState Security => security;
        public ProcessTableState ProcessTable => processTable;

        public bool HasComputerWorld => computerWorld != null;
        public ComputerWorldState ComputerWorld => computerWorld;

        public bool HasNetworkNode => networkNode != null;
        public NetworkNodeState NetworkNode => networkNode;

        public event Action<bool> PowerStateChanged {
            add => powerStateChanged += value;
            remove => powerStateChanged -= value;
        }

        public void BindComputerWorld(ComputerWorldState world) {
            if (world == null) {
                throw new ArgumentNullException(nameof(world), "Cannot bind a null computer world.");
            }

            if (computerWorld != null && !ReferenceEquals(computerWorld, world)) {
                throw new InvalidOperationException(
                    "Computer device state '" + id + "' is already bound to a different computer world."
                );
            }

            computerWorld = world;
        }

        public ComputerWorldState GetComputerWorldOrThrow() {
            if (computerWorld != null) {
                return computerWorld;
            }

            throw new InvalidOperationException(
                "Computer device state '" + id + "' is not currently bound to a computer world."
            );
        }

        public void BindNetworkNode(NetworkNodeState node) {
            if (node == null) {
                throw new ArgumentNullException(nameof(node), "Cannot bind a null network node.");
            }

            if (networkNode != null && !ReferenceEquals(networkNode, node)) {
                throw new InvalidOperationException(
                    "Computer device state '" + id + "' is already bound to network node '" + networkNode.Id + "'."
                );
            }

            networkNode = node;

            if (!ReferenceEquals(node.ComputerDevice, this)) {
                node.BindComputerDevice(this);
            }
        }

        public void UnbindNetworkNode(NetworkNodeState node = null) {
            if (networkNode == null) {
                return;
            }

            if (node != null && !ReferenceEquals(networkNode, node)) {
                return;
            }

            NetworkNodeState boundNode = networkNode;
            networkNode = null;

            if (ReferenceEquals(boundNode.ComputerDevice, this)) {
                boundNode.UnbindComputerDevice(this);
            }
        }

        public bool TryGetNetworkNode(out NetworkNodeState node) {
            node = networkNode;
            return node != null;
        }

        public NetworkNodeState GetNetworkNodeOrThrow() {
            if (networkNode != null) {
                return networkNode;
            }

            throw new InvalidOperationException(
                "Computer device state '" + id + "' is not currently bound to a network node."
            );
        }

        public void SetHostName(string value) {
            hostName = string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : ComputerName.NormalizeHost(value);

            if (networkNode != null) {
                networkNode.SetHostName(hostName);
            }

            if (computerWorld != null) {
                computerWorld.RebuildDnsRecords();
            }
        }

        public void SetForwardingEnabled(bool value) {
            forwardingEnabled = value;

            if (networkNode != null) {
                networkNode.SetForwardingEnabled(value);
            }
        }

        public void SetPoweredOn(bool value) {
            if (value && hardwareDestroyed) {
                return;
            }

            if (poweredOn == value) {
                return;
            }

            poweredOn = value;

            if (networkNode != null) {
                networkNode.SetOnline(value);
            }

            if (poweredOn) {
                StartStartupPrograms();
            } else {
                StopAllPrograms();
            }

            if (computerWorld != null) {
                computerWorld.RebuildDnsRecords();
            }

            powerStateChanged?.Invoke(poweredOn);
        }

        public void PowerOn() {
            SetPoweredOn(true);
        }

        public void PowerOff() {
            SetPoweredOn(false);
        }

        public bool HasStorageDevice(string storageDeviceId) {
            return TryGetStorageDevice(storageDeviceId, out _);
        }

        public bool TryGetStorageDevice(string storageDeviceId, out StorageDeviceState storageDevice) {
            storageDevice = null;

            if (string.IsNullOrWhiteSpace(storageDeviceId)) {
                return false;
            }

            for (int i = 0; i < storageDevices.Count; i++) {
                StorageDeviceState candidate = storageDevices[i];
                if (candidate == null) {
                    continue;
                }

                if (!string.Equals(candidate.Id, storageDeviceId, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                storageDevice = candidate;
                return true;
            }

            return false;
        }

        public StorageDeviceState GetStorageDeviceOrThrow(string storageDeviceId) {
            if (TryGetStorageDevice(storageDeviceId, out StorageDeviceState storageDevice)) {
                return storageDevice;
            }

            throw new InvalidOperationException(
                "Computer device state '" + id + "' does not contain storage device '" + storageDeviceId + "'."
            );
        }

        public StorageDeviceState GetPrimaryStorageDeviceOrThrow() {
            if (storageDevices.Count == 0 || storageDevices[0] == null) {
                throw new InvalidOperationException(
                    "Computer device state '" + id + "' does not have a primary storage device."
                );
            }

            return storageDevices[0];
        }

        public void AddStorageDevice(StorageDeviceState storageDevice) {
            if (storageDevice == null) {
                throw new ArgumentNullException(nameof(storageDevice), "Cannot add a null storage device.");
            }

            if (HasStorageDevice(storageDevice.Id)) {
                throw new InvalidOperationException(
                    "Computer device state '" + id + "' already contains storage device '" + storageDevice.Id + "'."
                );
            }

            storageDevices.Add(storageDevice);
        }

        public bool AcquireDhcpConfiguration() {
            if (!HasNetworkNode) {
                return false;
            }

            if (!HasComputerWorld) {
                return false;
            }

            if (!PoweredOn) {
                return false;
            }

            bool anyLeaseApplied = false;
            NetworkNodeState node = GetNetworkNodeOrThrow();
            DhcpClient dhcpClient = new DhcpClient(this);

            for (int i = 0; i < node.Interfaces.Count; i++) {
                NetworkInterfaceState networkInterface = node.Interfaces[i];
                if (networkInterface == null) {
                    continue;
                }

                if (!networkInterface.DhcpEnabled || !networkInterface.IsUp) {
                    continue;
                }

                if (networkInterface.IpAddress.IsLoopback) {
                    continue;
                }

                if (string.Equals(networkInterface.SegmentId, "loopback", StringComparison.Ordinal)) {
                    continue;
                }

                if (dhcpClient.TryAcquireLease(networkInterface, out DhcpLeaseState lease, out string errorMessage)) {
                    node.ApplyDhcpLease(networkInterface, lease);
                    anyLeaseApplied = true;
                    continue;
                }

                Debug.LogWarning(
                    "ComputerDeviceState: DHCP acquisition failed for interface '" +
                    networkInterface.Name +
                    "' on device '" +
                    id +
                    "'. " +
                    errorMessage
                );
            }

            if (anyLeaseApplied && computerWorld != null) {
                computerWorld.RebuildDnsRecords();
            }

            return anyLeaseApplied;
        }

        public void InitializePowerState() {
            if (networkNode != null) {
                networkNode.SetOnline(poweredOn);
            }

            if (!poweredOn) {
                return;
            }

            StartStartupPrograms();

            if (computerWorld != null) {
                computerWorld.RebuildDnsRecords();
            }
        }

        public void DestroyHardware() {
            if (hardwareDestroyed) {
                return;
            }

            hardwareDestroyed = true;
            SetPoweredOn(false);

            if (networkNode != null) {
                networkNode.SetOnline(false);
            }

            if (computerWorld != null) {
                computerWorld.RebuildDnsRecords();
            }
        }
    }
}
