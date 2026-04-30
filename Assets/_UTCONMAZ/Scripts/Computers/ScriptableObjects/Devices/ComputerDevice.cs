using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Utconmaz.Computers {
    [CreateAssetMenu(fileName = "ComputerDevice", menuName = "UTCONMAZ/Computers/ComputerDevice")]
    public class ComputerDevice : ScriptableObject {
        [Header("Identity")]
        [Tooltip("Optional local hostname or label for this device. Leave empty if this machine should only be known by ID or IP.")]
        public string hostName;

        [Tooltip("Optional DNS hostnames explicitly published for this device in the global DNS provider.")]
        public List<string> dnsHostNames = new();

        [Tooltip("Whether this device forwards packets like a router when attached to a network.")]
        public bool forwardingEnabled;

        [Header("Startup")]
        [Tooltip("Whether this device's network node should be online when the simulator initializes.")]
        public bool onlineByDefault = true;

        [Tooltip("Programs started automatically while this device is online on a network.")]
        public List<StartupProgramDefinition> startupPrograms = new();

        [Header("Addressing Hints")]
        [Tooltip("Whether this device should be placed on a public-facing address segment when possible.")]
        public bool prefersPublicAddress;

        [Tooltip("Whether this device should be treated as a gateway or NAT edge candidate.")]
        public bool gatewayCandidate;

        [Header("Storage")]
        [Tooltip("Storage media mounted on this device at runtime instance generation time.")]
        public List<StorageDevice> storageMedia = new();

        [Header("Connections")]
        [Tooltip("Devices directly connected to this device in the authored topology.")]
        public List<ComputerDeviceConnection> connections = new();

        [Header("SSH")]
        [Tooltip("Generated SSH trust relationships to install onto this device during runtime instance generation.")]
        public List<AuthorizedSshUser> authorizedSshUsers = new();

        [Header("Transfer Simulation")]
        [Tooltip("Default downstream capacity for interfaces created on this device in bits per second.")]
        public int downstreamRate = 100_000_000;

        [Tooltip("Default upstream capacity for interfaces created on this device in bits per second.")]
        public int upstreamRate = 100_000_000;

        [Tooltip("Additional one-way latency added by interfaces created on this device in milliseconds.")]
        public float interfaceLatency;

        [Tooltip("Optional bottleneck for packets forwarded through this device in bits per second. Zero means no additional node bottleneck.")]
        public int transitRate;

        [Tooltip("Additional latency added when this device forwards traffic in milliseconds.")]
        public float transitLatency;

        [Header("Seed")]
        [Tooltip("Stable GUID-derived seed captured in the asset for deterministic generation.")]
        [SerializeField]
        private string generationSeed;

        public string GenerationSeed => generationSeed;

        private void OnValidate() {
            for (var i = 0; i < dnsHostNames.Count; i++) {
                var host = dnsHostNames[i];
                if (string.IsNullOrWhiteSpace(host)) {
                    continue;
                }

                dnsHostNames[i] = ComputerName.NormalizeHost(host);
            }

            if (startupPrograms == null) {
                startupPrograms = new List<StartupProgramDefinition>();
            }

            for (var i = 0; i < startupPrograms.Count; i++) {
                var startupProgram = startupPrograms[i];
                if (startupProgram == null) {
                    continue;
                }

                startupProgram.OnValidate();
            }

            if (authorizedSshUsers == null) {
                authorizedSshUsers = new List<AuthorizedSshUser>();
            }

            for (var i = 0; i < authorizedSshUsers.Count; i++) {
                var authorizedUser = authorizedSshUsers[i];
                if (authorizedUser == null) {
                    continue;
                }

                authorizedUser.OnValidate();
            }

            if (downstreamRate <= 0) {
                downstreamRate = 100_000_000;
            }

            if (upstreamRate <= 0) {
                upstreamRate = 100_000_000;
            }

            if (interfaceLatency < 0f) {
                interfaceLatency = 0f;
            }

            if (transitRate < 0) {
                transitRate = 0;
            }

            if (transitLatency < 0f) {
                transitLatency = 0f;
            }

#if UNITY_EDITOR
            var assetPath = AssetDatabase.GetAssetPath(this);
            if (!string.IsNullOrWhiteSpace(assetPath)) {
                var guid = AssetDatabase.AssetPathToGUID(assetPath);
                if (!string.IsNullOrWhiteSpace(guid)) {
                    generationSeed = guid;
                }
            }
#endif
        }

#if UNITY_EDITOR
        public bool NormalizeConnections() {
            var changed = false;

            if (connections == null) {
                connections = new List<ComputerDeviceConnection>();
                return true;
            }

            HashSet<ComputerDevice> seenDevices = new();

            for (var i = connections.Count - 1; i >= 0; i--) {
                var connection = connections[i];

                if (connection == null || connection.device == null) {
                    connections.RemoveAt(i);
                    changed = true;
                    continue;
                }

                if (connection.device == this) {
                    connections.RemoveAt(i);
                    changed = true;
                    continue;
                }

                if (!seenDevices.Add(connection.device)) {
                    connections.RemoveAt(i);
                    changed = true;
                }
            }

            return changed;
        }

        public bool ApplyConnectionSync() {
            var changed = NormalizeConnections();

            var allDevices = LoadAllComputerDevices();
            var desiredNeighbors = CollectDesiredNeighbors();

            for (var deviceIndex = 0; deviceIndex < allDevices.Count; deviceIndex++) {
                var other = allDevices[deviceIndex];
                if (other == null || other == this) {
                    continue;
                }

                var shouldBeLinked = desiredNeighbors.Contains(other);
                var otherChanged = false;

                if (shouldBeLinked) {
                    otherChanged |= EnsureSingleReverseLink(other);
                } else {
                    otherChanged |= RemoveReverseLinks(other);
                }

                otherChanged |= other.NormalizeConnections();

                if (otherChanged) {
                    EditorUtility.SetDirty(other);
                }
            }

            if (changed) {
                EditorUtility.SetDirty(this);
            }

            AssetDatabase.SaveAssets();
            return changed;
        }

        private HashSet<ComputerDevice> CollectDesiredNeighbors() {
            HashSet<ComputerDevice> neighbors = new();

            for (var i = 0; i < connections.Count; i++) {
                var connection = connections[i];
                if (connection == null || connection.device == null || connection.device == this) {
                    continue;
                }

                neighbors.Add(connection.device);
            }

            return neighbors;
        }

        private bool EnsureSingleReverseLink(ComputerDevice other) {
            var changed = false;
            var sourceConnection = FindConnectionTo(other);
            if (sourceConnection == null) {
                throw new InvalidOperationException(
                    "Expected a connection from '" + name + "' to '" + other.name + "' while syncing reverse links."
                );
            }

            var firstReverseIndex = -1;

            for (var i = other.connections.Count - 1; i >= 0; i--) {
                var reverse = other.connections[i];
                if (reverse == null || reverse.device == null) {
                    other.connections.RemoveAt(i);
                    changed = true;
                    continue;
                }

                if (reverse.device != this) {
                    continue;
                }

                if (firstReverseIndex == -1) {
                    firstReverseIndex = i;
                    continue;
                }

                other.connections.RemoveAt(i);
                changed = true;
            }

            if (firstReverseIndex == -1) {
                other.connections.Add(new ComputerDeviceConnection {
                    device = this,
                    pointToPoint = sourceConnection.pointToPoint,
                    segmentLabel = sourceConnection.segmentLabel
                });
                return true;
            }

            var keptReverse = other.connections[firstReverseIndex];

            if (keptReverse.pointToPoint != sourceConnection.pointToPoint) {
                keptReverse.pointToPoint = sourceConnection.pointToPoint;
                changed = true;
            }

            if (!string.Equals(keptReverse.segmentLabel, sourceConnection.segmentLabel, StringComparison.Ordinal)) {
                keptReverse.segmentLabel = sourceConnection.segmentLabel;
                changed = true;
            }

            return changed;
        }

        private bool RemoveReverseLinks(ComputerDevice other) {
            var changed = false;

            for (var i = other.connections.Count - 1; i >= 0; i--) {
                var reverse = other.connections[i];
                if (reverse == null) {
                    other.connections.RemoveAt(i);
                    changed = true;
                    continue;
                }

                if (reverse.device != this) {
                    continue;
                }

                other.connections.RemoveAt(i);
                changed = true;
            }

            return changed;
        }

        private ComputerDeviceConnection FindConnectionTo(ComputerDevice other) {
            for (var i = 0; i < connections.Count; i++) {
                var connection = connections[i];
                if (connection == null || connection.device == null) {
                    continue;
                }

                if (connection.device == other) {
                    return connection;
                }
            }

            return null;
        }

        private static List<ComputerDevice> LoadAllComputerDevices() {
            var guids = AssetDatabase.FindAssets("t:ComputerDevice");
            var devices = new List<ComputerDevice>(guids.Length);

            for (var i = 0; i < guids.Length; i++) {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrWhiteSpace(path)) {
                    continue;
                }

                var device = AssetDatabase.LoadAssetAtPath<ComputerDevice>(path);
                if (device != null) {
                    devices.Add(device);
                }
            }

            return devices;
        }
#endif
    }

    [Obsolete("Use ComputerDevice instead. This type remains only as a compatibility wrapper while the project is migrated.")]
    [CreateAssetMenu(fileName = "NetworkDevice", menuName = "UTCONMAZ/Deprecated/NetworkDevice")]
    public sealed class NetworkDevice : ComputerDevice { }

    [Serializable]
    public sealed class StartupProgramDefinition {
        [Tooltip("Program ID started automatically while the device is online on a network.")]
        public string programId;

        [Tooltip("Arguments passed to the startup program command adapter in launch order.")]
        public List<string> arguments = new();

        public StartupProgramDefinition() { }

        public StartupProgramDefinition(string programId) {
            this.programId = programId;
        }

        public StartupProgramDefinition(string programId, IEnumerable<string> arguments) {
            this.programId = programId;

            if (arguments == null) {
                this.arguments = new List<string>();
                return;
            }

            this.arguments = new List<string>(arguments);
        }

        public StartupProgramDefinition Clone() {
            return new StartupProgramDefinition(programId, arguments);
        }

        public void OnValidate() {
            if (programId == null) {
                programId = string.Empty;
            }

            if (arguments == null) {
                arguments = new List<string>();
                return;
            }

            for (var i = 0; i < arguments.Count; i++) {
                if (arguments[i] == null) {
                    arguments[i] = string.Empty;
                }
            }
        }
    }

    [Serializable]
    public sealed class ComputerDeviceConnection {
        [Tooltip("Device directly connected to the owning device.")]
        public ComputerDevice device;

        [Tooltip("Whether this connection should be treated as point-to-point instead of part of a shared local segment.")]
        public bool pointToPoint;

        [Tooltip("Optional label used when generating the runtime segment.")]
        public string segmentLabel;
    }

    [Serializable]
    public sealed class AuthorizedSshUser {
        [Tooltip("Account name on this server whose authorized_keys file will receive the trusted public key.")]
        public string localUserName;

        [Tooltip("User asset whose generated SSH public key will be trusted.")]
        public UserAccount trustedUser;

        [Tooltip("Whether this trust entry should be skipped if the trusted user has no generated SSH keypair.")]
        public bool optional = true;

        public void OnValidate() {
            if (localUserName == null) {
                localUserName = string.Empty;
            }
        }
    }
}
