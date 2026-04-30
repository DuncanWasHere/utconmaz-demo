namespace Utconmaz.Computers {
    public interface INetworkServiceHandler {
        string ServiceType { get; }
        ProgramResponse Handle(IServiceExecutionContext context);
    }
}