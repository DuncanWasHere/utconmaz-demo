using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class ProtocolExecutionContext : IProtocolExecutionContext {
        public ProtocolExecutionContext(
            ComputerWorldState computerWorld,
            NetworkNodeState sourceNode,
            NetworkNodeState targetNode,
            ProgramRequest request,
            IReadOnlyList<string> hops
        ) {
            ComputerWorld = computerWorld ??
                            throw new ArgumentNullException(nameof(computerWorld), "Network state cannot be null.");
            this.SourceNode = sourceNode ??
                              throw new ArgumentNullException(nameof(sourceNode), "Source node cannot be null.");
            this.TargetNode = targetNode ??
                              throw new ArgumentNullException(nameof(targetNode), "Target node cannot be null.");
            this.Request = request ??
                           throw new ArgumentNullException(nameof(request), "Program request cannot be null.");
            this.Hops = hops ?? throw new ArgumentNullException(nameof(hops), "Hop list cannot be null.");
        }

        public ComputerWorldState ComputerWorld { get; }

        public NetworkNodeState SourceNode { get; }

        public NetworkNodeState TargetNode { get; }

        public ProgramRequest Request { get; }

        public IReadOnlyList<string> Hops { get; }
    }
}