using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class ComputerWorldBootstrap : MonoBehaviour {
        [Tooltip("Computer world asset used to generate the runtime network.")]
        [SerializeField]
        private ComputerWorld world;

        [Tooltip("When enabled, clears any existing runtime singleton before initializing a new one.")]
        [SerializeField]
        private bool resetExistingWorld;

        private void Awake() {
            if (world == null) {
                Debug.LogError("ComputerWorldBootstrap: Missing ComputerWorld asset.", this);
                throw new InvalidOperationException(
                    "ComputerWorldBootstrap cannot initialize without a ComputerWorld asset."
                );
            }

            if (resetExistingWorld && ComputerWorldState.IsInitialized) {
                ComputerWorldState.Reset();
            }

            ComputerWorldState computerWorld = ComputerWorldState.Initialize(world);

            Debug.Log(
                "ComputerWorldBootstrap: Initialized computer world singleton with " +
                computerWorld.NetworkNodes.Count +
                " nodes, " +
                computerWorld.NetworkSegments.Count +
                " segments, and " +
                computerWorld.ComputerDevices.Count +
                " devices.",
                this
            );
        }
    }
}
