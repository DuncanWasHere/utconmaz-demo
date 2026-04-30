using System;
using System.Text;

namespace Utconmaz.Computers {
    public static class ComputerRuntimeIds {
        public static string NodeId(ComputerDevice device) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "Cannot create a node ID from a null device.");
            }

            return NodeIdFromName(device.name);
        }

        public static string NodeIdFromName(string sourceName) {
            if (string.IsNullOrWhiteSpace(sourceName)) {
                throw new ArgumentException("Source name cannot be null or empty.", nameof(sourceName));
            }

            return "node_" + Sanitize(sourceName);
        }

        public static string NodeIdFromProvidedOrGenerated(string providedId, string sourceName) {
            if (!string.IsNullOrWhiteSpace(providedId)) {
                return "node_" + Sanitize(providedId);
            }

            if (!string.IsNullOrWhiteSpace(sourceName)) {
                return "node_" + Sanitize(sourceName);
            }

            return "node_" + Guid.NewGuid().ToString("N");
        }

        public static string SegmentId(ComputerDevice a, ComputerDevice b, bool pointToPoint, string label) {
            if (pointToPoint) {
                if (a == null) {
                    throw new ArgumentNullException(nameof(a),
                        "Cannot create a point-to-point segment ID with a null endpoint.");
                }

                if (b == null) {
                    throw new ArgumentNullException(nameof(b),
                        "Cannot create a point-to-point segment ID with a null endpoint.");
                }

                var left = Sanitize(a.name);
                var right = Sanitize(b.name);

                if (string.CompareOrdinal(left, right) > 0) {
                    var temp = left;
                    left = right;
                    right = temp;
                }

                var suffix = string.IsNullOrWhiteSpace(label) ? string.Empty : "_" + Sanitize(label);
                return "seg_ptp_" + left + "_" + right + suffix;
            }

            if (string.IsNullOrWhiteSpace(label)) {
                throw new ArgumentException("Non point-to-point segment IDs require an authored segment label.",
                    nameof(label));
            }

            return "seg_lan_" + Sanitize(label);
        }

        public static string InterfaceId(ComputerDevice owner, string interfaceName) {
            if (owner == null) {
                throw new ArgumentNullException(nameof(owner),
                    "Cannot create an interface ID with a null owner device.");
            }

            if (string.IsNullOrWhiteSpace(interfaceName)) {
                throw new ArgumentException("Interface name cannot be null or empty.", nameof(interfaceName));
            }

            return InterfaceIdFromNodeId(NodeId(owner), interfaceName);
        }

        public static string InterfaceIdFromNodeId(string nodeId, string interfaceName) {
            if (string.IsNullOrWhiteSpace(nodeId)) {
                throw new ArgumentException("Node ID cannot be null or empty.", nameof(nodeId));
            }

            if (string.IsNullOrWhiteSpace(interfaceName)) {
                throw new ArgumentException("Interface name cannot be null or empty.", nameof(interfaceName));
            }

            return "iface_" + Sanitize(nodeId) + "_" + Sanitize(interfaceName);
        }

        public static string Sanitize(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                throw new ArgumentException("Value cannot be null or empty.", nameof(value));
            }

            var builder = new StringBuilder(value.Length);
            var previousWasUnderscore = false;

            for (var i = 0; i < value.Length; i++) {
                var character = value[i];

                if (char.IsLetterOrDigit(character)) {
                    builder.Append(char.ToLowerInvariant(character));
                    previousWasUnderscore = false;
                    continue;
                }

                if (!previousWasUnderscore) {
                    builder.Append('_');
                    previousWasUnderscore = true;
                }
            }

            var sanitized = builder.ToString().Trim('_');
            if (string.IsNullOrEmpty(sanitized)) {
                throw new ArgumentException("Value does not contain any valid identifier characters.", nameof(value));
            }

            return sanitized;
        }
    }
}