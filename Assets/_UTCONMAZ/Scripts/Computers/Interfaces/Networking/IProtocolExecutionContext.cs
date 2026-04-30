using System.Collections.Generic;

namespace Utconmaz.Computers {
    public interface IProtocolExecutionContext {
        NetworkNodeState TargetNode { get; }
        ProgramRequest Request { get; }
        IReadOnlyList<string> Hops { get; }
    }
}
