namespace Utconmaz.Computers {
    public interface IServiceExecutionContext {
        ComputerWorldState ComputerWorld { get; }
        NetworkNodeState SourceNode { get; }
        NetworkNodeState TargetNode { get; }
        ServiceBindingState Binding { get; }
        ProgramRequest Request { get; }
        StorageDeviceState ResolveStorageDevice(string deviceId);
        FileEntryState ResolveFile(string path);
        DirectoryEntryState ResolveDirectory(string path);
    }
}