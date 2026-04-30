namespace Utconmaz.Computers {
    public interface INetworkProtocolHandler {
        PacketProtocol Protocol { get; }

        ProgramResponse Handle(IProtocolExecutionContext context);
    }
}
