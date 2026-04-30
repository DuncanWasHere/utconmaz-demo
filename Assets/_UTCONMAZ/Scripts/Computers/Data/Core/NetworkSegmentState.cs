using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class NetworkSegmentState {
        [SerializeField] private string id = ComputerId.NewId("segment");
        [SerializeField] private string name;
        [SerializeField] private List<string> attachedInterfaceIds = new();

        [Header("Transfer Simulation")]
        [Tooltip(
            "Optional shared capacity cap for this segment in bits per second. Zero means uncapped by the segment itself.")]
        [SerializeField]
        private int sharedRate;

        [Tooltip("One-way latency introduced by this segment in milliseconds.")] [SerializeField]
        private float latency;

        public NetworkSegmentState(string name)
            : this(ComputerId.NewId("segment"), name) { }

        public NetworkSegmentState(string id, string name) {
            if (string.IsNullOrWhiteSpace(id)) {
                throw new ArgumentException("Segment ID cannot be null or empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("Segment name cannot be null or empty.", nameof(name));
            }

            this.id = id;
            this.name = name;
        }

        public string Id => id;
        public string Name => name;
        public IReadOnlyList<string> AttachedInterfaceIds => attachedInterfaceIds;

        /// <summary>
        ///     Shared segment capacity in bits per second. Zero means no explicit cap.
        /// </summary>
        public int SharedRate => sharedRate;

        /// <summary>
        ///     One-way latency in milliseconds added by the segment.
        /// </summary>
        public float Latency => latency;

        public void AttachInterface(string interfaceId) {
            if (string.IsNullOrWhiteSpace(interfaceId)) {
                throw new ArgumentException("Interface ID cannot be null or empty.", nameof(interfaceId));
            }

            if (attachedInterfaceIds.Contains(interfaceId)) {
                throw new InvalidOperationException("Interface already attached to segment: " + interfaceId);
            }

            attachedInterfaceIds.Add(interfaceId);
        }

        public void SetTransferProfile(int sharedRate, float latency) {
            if (sharedRate < 0) {
                throw new ArgumentOutOfRangeException(nameof(sharedRate), "Shared rate cannot be negative.");
            }

            if (latency < 0f) {
                throw new ArgumentOutOfRangeException(nameof(latency), "Latency cannot be negative.");
            }

            this.sharedRate = sharedRate;
            this.latency = latency;
        }
    }
}