using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed partial class ComputerDeviceState {
        [NonSerialized] private readonly List<ProgramRuntimeRecord> runningPrograms = new();
        [SerializeField] private List<StartupProgramDefinition> startupPrograms = new();

        private sealed class ProgramRuntimeRecord {
            public readonly List<PortBindingState> boundPorts = new();
            public string programId;
            public ProgramInstance instance;
        }

        public bool HasStartupProgram(string programId) {
            return TryGetStartupProgram(programId, out _);
        }

        public bool TryGetStartupProgram(string programId, out StartupProgramDefinition startupProgram) {
            startupProgram = null;

            if (string.IsNullOrWhiteSpace(programId)) {
                return false;
            }

            for (int i = 0; i < startupPrograms.Count; i++) {
                StartupProgramDefinition candidate = startupPrograms[i];
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.programId)) {
                    continue;
                }

                if (!string.Equals(candidate.programId, programId, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                startupProgram = candidate;
                return true;
            }

            return false;
        }

        public void AddStartupProgram(StartupProgramDefinition startupProgram) {
            if (startupProgram == null) {
                throw new ArgumentNullException(nameof(startupProgram), "Cannot add a null startup program.");
            }

            if (string.IsNullOrWhiteSpace(startupProgram.programId)) {
                throw new ArgumentException(
                    "Startup program ID cannot be null or empty.",
                    nameof(startupProgram)
                );
            }

            if (HasStartupProgram(startupProgram.programId)) {
                throw new InvalidOperationException(
                    "Computer device state '" +
                    id +
                    "' already contains startup program '" +
                    startupProgram.programId +
                    "'."
                );
            }

            startupPrograms.Add(startupProgram);
        }

        public void StartStartupPrograms(Computer hostComputer = null) {
            NetworkNodeState node = GetNetworkNodeOrThrow();

            if (!node.Online) {
                return;
            }

            for (int i = 0; i < startupPrograms.Count; i++) {
                StartupProgramDefinition startupProgram = startupPrograms[i];
                if (startupProgram == null || string.IsNullOrWhiteSpace(startupProgram.programId)) {
                    continue;
                }

                if (IsProgramRunning(startupProgram.programId)) {
                    continue;
                }

                Debug.Log(
                    "ComputerDeviceState: Starting startup program '" +
                    startupProgram.programId +
                    "' on node '" +
                    DescribeNode() +
                    "'."
                );

                StartProgram(
                    startupProgram.programId,
                    CreateRootSecurityContext(),
                    hostComputer,
                    startupArguments: startupProgram.arguments
                );
            }
        }

        public bool TryLaunchExecutable(
            FileEntryState executable,
            SecurityContext securityContext,
            Computer hostComputer,
            out ProgramInstance instance
        ) {
            instance = null;

            if (executable == null) {
                Debug.LogError("ComputerDeviceState: Cannot launch a null executable entry.");
                return false;
            }

            if (securityContext == null) {
                throw new ArgumentNullException(nameof(securityContext), "Security context cannot be null.");
            }

            if (executable.File is not ExecutableFile executableFile) {
                Debug.LogError("ComputerDeviceState: File '" + executable.Name + "' is not an ExecutableFile.");
                return false;
            }

            string programId = executableFile.name;

            instance = StartProgram(
                programId,
                securityContext,
                hostComputer,
                executable.GetFileName(),
                executable.Name,
                "/bin/" + executable.GetFileName(),
                false
            );

            return instance != null;
        }

        public bool TryLaunchExecutable(
            FileEntryState executable,
            Computer hostComputer,
            out ProgramInstance instance
        ) {
            if (ActiveSession == null || !ActiveSession.Active) {
                throw new InvalidOperationException(
                    "Computer device state '" + id + "' cannot launch an executable without an active session."
                );
            }

            SecurityContext securityContext = ActiveSession.CreateSecurityContext();
            return TryLaunchExecutable(executable, securityContext, hostComputer, out instance);
        }

        public bool TryOpenFile(
            DesktopMenuController desktop,
            FileEntryState file,
            out ProgramInstance instance,
            out string statusMessage
        ) {
            if (desktop == null) {
                throw new ArgumentNullException(nameof(desktop));
            }

            instance = null;

            if (file == null || file.File == null) {
                statusMessage = "Invalid file.";
                return false;
            }

            StorageDeviceState storageDevice = GetPrimaryStorageDeviceOrThrow();

            if (file.File is ShortcutFile shortcutFile) {
                if (string.IsNullOrWhiteSpace(shortcutFile.executablePath)) {
                    statusMessage = "Shortcut target is missing.";
                    return false;
                }

                FileEntryState targetExecutable = storageDevice.GetFile(ComputerPath.Normalize(shortcutFile.executablePath));

                if (targetExecutable == null || targetExecutable.File is not ExecutableFile targetExecutableFile) {
                    statusMessage = "Missing shortcut target '" + shortcutFile.executablePath + "'.";
                    return false;
                }

                return TryOpenExecutable(
                    desktop,
                    targetExecutable,
                    targetExecutableFile,
                    out instance,
                    out statusMessage
                );
            }

            if (file.File is ExecutableFile fileAsExecutable) {
                return TryOpenExecutable(desktop, file, fileAsExecutable, out instance, out statusMessage);
            }

            UserAccountState userAccount = ActiveSession != null && ActiveSession.Active ? ActiveSession.User : null;

            string contentType = StorageDeviceState.DetectContentType(file);
            string handlerExecutableName = storageDevice.ResolveHandlerExecutableName(userAccount, contentType);

            if (string.IsNullOrWhiteSpace(handlerExecutableName)) {
                statusMessage = "No handler for " + file.GetFileName();
                return false;
            }

            DirectoryEntryState binDirectory = storageDevice.GetDirectory("/bin");
            if (binDirectory == null) {
                statusMessage = "Missing /bin.";
                return false;
            }

            FileEntryState handlerExecutable = binDirectory.GetFile(handlerExecutableName);
            if (handlerExecutable == null || handlerExecutable.File is not ExecutableFile handlerExecutableFile) {
                statusMessage = "Missing handler '" + handlerExecutableName + "'.";
                return false;
            }

            if (!TryOpenExecutable(desktop, handlerExecutable, handlerExecutableFile, out instance, out statusMessage)) {
                return false;
            }

            string targetPath = storageDevice.FindAbsolutePathForFile(file);
            if (string.IsNullOrWhiteSpace(targetPath)) {
                statusMessage = "Opened handler but could not resolve target path.";
                return false;
            }

            if (!TryAssignInitialPath(instance, targetPath)) {
                statusMessage = "Launched " + handlerExecutableName + " but it does not accept file paths yet.";
                return false;
            }

            statusMessage = "Opened " + file.GetFileName();
            return true;
        }

        public bool TryOpenFile(
            DesktopMenuController desktop,
            FileEntryState file,
            out string statusMessage
        ) {
            return TryOpenFile(desktop, file, out _, out statusMessage);
        }

        public void StopProgram(ProgramInstance instance) {
            if (instance == null) {
                return;
            }

            for (int i = runningPrograms.Count - 1; i >= 0; i--) {
                ProgramRuntimeRecord record = runningPrograms[i];
                if (!ReferenceEquals(record.instance, instance)) {
                    continue;
                }

                StopProgramRecord(record);
                runningPrograms.RemoveAt(i);
                break;
            }

            processTable.PruneExitedProcesses();
        }

        public void StopAllPrograms() {
            for (int i = runningPrograms.Count - 1; i >= 0; i--) {
                StopProgramRecord(runningPrograms[i]);
            }

            runningPrograms.Clear();
            processTable.PruneExitedProcesses();
        }

        public bool IsProgramRunning(string programId) {
            if (string.IsNullOrWhiteSpace(programId)) {
                return false;
            }

            for (int i = 0; i < runningPrograms.Count; i++) {
                if (string.Equals(runningPrograms[i].programId, programId, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        public bool TryGetRunningProgramByProcessId(int processId, out ProgramInstance instance) {
            instance = null;

            if (processId <= 0) {
                return false;
            }

            for (int i = 0; i < runningPrograms.Count; i++) {
                ProgramInstance candidate = runningPrograms[i].instance;
                if (candidate == null) {
                    continue;
                }

                if (candidate.Process.Pid != processId) {
                    continue;
                }

                instance = candidate;
                return true;
            }

            return false;
        }

        public bool TryResolvePortBinding(
            int port,
            PacketProtocol protocol,
            out PortBindingState binding,
            out ProgramInstance instance
        ) {
            binding = null;
            instance = null;

            for (int i = 0; i < runningPrograms.Count; i++) {
                ProgramRuntimeRecord record = runningPrograms[i];
                if (record == null || record.instance == null) {
                    continue;
                }

                for (int j = 0; j < record.boundPorts.Count; j++) {
                    PortBindingState candidate = record.boundPorts[j];
                    if (candidate == null) {
                        continue;
                    }

                    if (!candidate.Listening) {
                        continue;
                    }

                    if (candidate.Port != port || candidate.Protocol != protocol) {
                        continue;
                    }

                    binding = candidate;
                    instance = record.instance;
                    return true;
                }
            }

            return false;
        }

        public ProgramResponse DispatchLocalPacket(Packet packet) {
            if (packet == null) {
                throw new ArgumentNullException(nameof(packet), "Cannot dispatch a null packet.");
            }

            if (!TryResolvePortBinding(packet.DestinationPort, packet.Protocol, out PortBindingState binding,
                    out ProgramInstance instance)) {
                return ProgramResponse.Error("port_closed", "No listening process on destination port.", new List<string>());
            }

            if (binding.LoopbackOnly && packet.SourceIp != packet.DestinationIp && !packet.SourceIp.IsLoopback) {
                return ProgramResponse.Error(
                    "loopback_only",
                    "Destination port only accepts loopback traffic.",
                    new List<string>()
                );
            }

            ProgramResponse response = instance.HandleNetworkPacket(packet);
            if (response == null) {
                return ProgramResponse.Error(
                    "null_response",
                    "Process '" + instance.InstalledProgram.ProgramId + "' returned a null network response.",
                    new List<string>()
                );
            }

            return response;
        }

        public SecurityContext CreateRootSecurityContext() {
            if (!security.TryGetAccount("root", out UserAccountState rootAccount)) {
                throw new InvalidOperationException(
                    "Computer device '" + id + "' could not resolve a root account for startup program context."
                );
            }

            return new SecurityContext(
                rootAccount,
                rootAccount.Groups,
                SessionOrigin.Local,
                true,
                SecurityCapability.BypassReadPermissions |
                SecurityCapability.BypassWritePermissions |
                SecurityCapability.BypassExecutePermissions |
                SecurityCapability.BypassDeletePermissions |
                SecurityCapability.BypassEncryption |
                SecurityCapability.ElevatePrivileges
            );
        }

        private bool TryOpenExecutable(
            DesktopMenuController desktop,
            FileEntryState executable,
            ExecutableFile executableFile,
            out ProgramInstance instance,
            out string statusMessage
        ) {
            if (desktop == null) {
                throw new ArgumentNullException(nameof(desktop));
            }

            if (executable == null) {
                throw new ArgumentNullException(nameof(executable));
            }

            if (executableFile == null) {
                throw new ArgumentNullException(nameof(executableFile));
            }

            if (executableFile.ShouldLaunchInTerminal()) {
                return desktop.TryLaunchCommandLineExecutable(executable, out instance, out statusMessage);
            }

            return desktop.TryLaunchExecutableFromDesktop(executable, out instance, out statusMessage);
        }

        private static bool TryAssignInitialPath(ProgramInstance instance, string path) {
            if (instance == null || string.IsNullOrWhiteSpace(path)) {
                return false;
            }

            Type instanceType = instance.GetType();

            PropertyInfo property = instanceType.GetProperty(
                "InitialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (property != null && property.PropertyType == typeof(string)) {
                MethodInfo setMethod = property.GetSetMethod(true);
                if (setMethod != null) {
                    setMethod.Invoke(instance, new object[] { path });
                    return true;
                }
            }

            FieldInfo field = instanceType.GetField(
                "initialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (field != null && field.FieldType == typeof(string)) {
                field.SetValue(instance, path);
                return true;
            }

            MethodInfo explicitSetter = instanceType.GetMethod(
                "SetInitialPath",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(string) },
                null
            );

            if (explicitSetter != null) {
                explicitSetter.Invoke(instance, new object[] { path });
                return true;
            }

            return false;
        }

        private ProgramInstance StartProgram(
            string programId,
            SecurityContext securityContext,
            Computer hostComputer,
            string processNameOverride = "",
            string displayNameOverride = "",
            string installPathOverride = "",
            bool isSystemProgram = true,
            IReadOnlyList<string> startupArguments = null
        ) {
            if (string.IsNullOrWhiteSpace(programId)) {
                Debug.LogError(
                    "ComputerDeviceState: Cannot start a program with a blank program ID on node '" +
                    DescribeNode() +
                    "'."
                );
                return null;
            }

            if (securityContext == null) {
                throw new ArgumentNullException(nameof(securityContext), "Security context cannot be null.");
            }

            IProgram program = ProgramRegistry.Resolve(programId);
            if (program == null) {
                Debug.LogError(
                    "ComputerDeviceState: Program '" +
                    programId +
                    "' is not registered on node '" +
                    DescribeNode() +
                    "'. Startup apps on device: " +
                    DescribeStartupPrograms() +
                    ". Registered programs: " +
                    DescribeRegisteredPrograms()
                );
                return null;
            }

            string processName = string.IsNullOrWhiteSpace(processNameOverride)
                ? programId
                : processNameOverride;

            string displayName = string.IsNullOrWhiteSpace(displayNameOverride)
                ? program.DisplayName
                : displayNameOverride;

            string installPath = string.IsNullOrWhiteSpace(installPathOverride)
                ? "/system/" + programId
                : installPathOverride;

            ProcessState process = processTable.SpawnProcess(
                processName,
                programId,
                securityContext
            );

            InstalledProgramState installed = new InstalledProgramState(
                programId,
                displayName,
                installPath,
                isSystemProgram
            );

            string sourceSessionId = ActiveSession != null ? ActiveSession.SessionId : string.Empty;

            ProgramRuntimeContext runtimeContext = new ProgramRuntimeContext(
                GetComputerWorldOrThrow(),
                this,
                securityContext,
                hostComputer,
                process.Pid,
                sourceSessionId
            );

            ProgramInstance instance;
            try {
                instance = program.CreateInstance(runtimeContext, installed);
            } catch (Exception exception) {
                Debug.LogError(
                    "ComputerDeviceState: Program '" +
                    programId +
                    "' failed to create an instance on node '" +
                    DescribeNode() +
                    "'. " +
                    exception
                );
                process.Exit();
                processTable.PruneExitedProcesses();
                return null;
            }

            if (instance == null) {
                Debug.LogError(
                    "ComputerDeviceState: Program '" +
                    programId +
                    "' returned a null instance on node '" +
                    DescribeNode() +
                    "'."
                );
                process.Exit();
                processTable.PruneExitedProcesses();
                return null;
            }

            ProgramRuntimeRecord record = new ProgramRuntimeRecord {
                programId = programId,
                instance = instance
            };

            try {
                instance.Start();
                ApplyStartupArguments(instance, securityContext, hostComputer, startupArguments);
                BindProgramPorts(instance, record.boundPorts);
            } catch (Exception exception) {
                Debug.LogError(
                    "ComputerDeviceState: Program '" +
                    programId +
                    "' failed while starting on node '" +
                    DescribeNode() +
                    "'. " +
                    exception
                );

                UnbindProgramPorts(record.boundPorts);
                instance.Stop();
                process.Exit();
                processTable.PruneExitedProcesses();
                return null;
            }

            runningPrograms.Add(record);

            Debug.Log(
                "ComputerDeviceState: Started program '" +
                programId +
                "' on node '" +
                DescribeNode() +
                "'."
            );

            return instance;
        }

        private void ApplyStartupArguments(
            ProgramInstance instance,
            SecurityContext securityContext,
            Computer hostComputer,
            IReadOnlyList<string> startupArguments
        ) {
            if (instance == null) {
                throw new ArgumentNullException(nameof(instance));
            }

            if (startupArguments == null || startupArguments.Count == 0) {
                return;
            }

            ICommandLineAdapter commandAdapter = instance.CreateCommandLineAdapter();
            if (commandAdapter == null) {
                Debug.LogWarning(
                    "ComputerDeviceState: Startup arguments were provided for program '" +
                    instance.InstalledProgram.ProgramId +
                    "' on node '" +
                    DescribeNode() +
                    "', but the program has no command adapter."
                );
                return;
            }

            string[] arguments = new string[startupArguments.Count];
            for (int i = 0; i < startupArguments.Count; i++) {
                arguments[i] = startupArguments[i] ?? string.Empty;
            }

            ShellSession shell = new ShellSession(
                GetComputerWorldOrThrow(),
                this,
                securityContext,
                hostComputer
            );

            string rawInput = BuildStartupRawInput(commandAdapter.CommandName, arguments);
            ShellExecutionContext shellContext = new ShellExecutionContext(shell, rawInput, arguments);
            ShellCommandResult result = commandAdapter.Execute(shellContext, instance);

            if (result == null) {
                throw new InvalidOperationException(
                    "Startup command adapter for program '" +
                    instance.InstalledProgram.ProgramId +
                    "' returned a null result."
                );
            }

            if (!result.Success) {
                throw new InvalidOperationException(
                    "Startup configuration failed for program '" +
                    instance.InstalledProgram.ProgramId +
                    "' on node '" +
                    DescribeNode() +
                    "'. " +
                    result.Output
                );
            }

            if (!string.IsNullOrWhiteSpace(result.Output)) {
                Debug.Log(
                    "ComputerDeviceState: Startup configuration output for program '" +
                    instance.InstalledProgram.ProgramId +
                    "' on node '" +
                    DescribeNode() +
                    "': " +
                    result.Output
                );
            }
        }

        private static string BuildStartupRawInput(string commandName, IReadOnlyList<string> arguments) {
            StringBuilder builder = new StringBuilder();
            builder.Append(commandName ?? string.Empty);

            if (arguments == null) {
                return builder.ToString();
            }

            for (int i = 0; i < arguments.Count; i++) {
                builder.Append(' ');

                string value = arguments[i] ?? string.Empty;
                bool needsQuotes = value.IndexOf(' ') >= 0;

                if (needsQuotes) {
                    builder.Append('"');
                }

                builder.Append(value);

                if (needsQuotes) {
                    builder.Append('"');
                }
            }

            return builder.ToString();
        }

        private void StopProgramRecord(ProgramRuntimeRecord record) {
            UnbindProgramPorts(record.boundPorts);
            record.instance.Stop();
            record.instance.Process.Exit();
        }

        private void BindProgramPorts(
            ProgramInstance instance,
            List<PortBindingState> boundPorts
        ) {
            NetworkNodeState node = GetNetworkNodeOrThrow();
            IEnumerable<PortBindingState> portBindings = instance.CreatePortBindings();
            if (portBindings == null) {
                return;
            }

            foreach (PortBindingState binding in portBindings) {
                if (binding == null) {
                    continue;
                }

                node.AddPortBinding(binding);
                boundPorts.Add(binding);

                Debug.Log(
                    "ComputerDeviceState: Bound process '" +
                    binding.ProcessExecutableName +
                    "' (" +
                    binding.ProcessId +
                    ") on " +
                    binding.Port +
                    "/" +
                    binding.Protocol +
                    " for node '" +
                    DescribeNode() +
                    "'."
                );
            }
        }

        private void UnbindProgramPorts(List<PortBindingState> boundPorts) {
            if (!TryGetNetworkNode(out NetworkNodeState node)) {
                boundPorts.Clear();
                return;
            }

            for (int i = boundPorts.Count - 1; i >= 0; i--) {
                PortBindingState binding = boundPorts[i];
                node.RemovePortBinding(binding);
            }

            boundPorts.Clear();
        }

        private string DescribeStartupPrograms() {
            if (startupPrograms == null || startupPrograms.Count == 0) {
                return "(none)";
            }

            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < startupPrograms.Count; i++) {
                StartupProgramDefinition startupProgram = startupPrograms[i];
                if (i > 0) {
                    builder.Append(", ");
                }

                if (startupProgram == null || string.IsNullOrWhiteSpace(startupProgram.programId)) {
                    builder.Append("(blank)");
                    continue;
                }

                builder.Append(startupProgram.programId);
            }

            return builder.ToString();
        }

        private static string DescribeRegisteredPrograms() {
            IReadOnlyDictionary<string, IProgram> programs = ProgramRegistry.Programs;
            if (programs == null || programs.Count == 0) {
                return "(none)";
            }

            StringBuilder builder = new StringBuilder();
            bool first = true;

            foreach (KeyValuePair<string, IProgram> pair in programs) {
                if (!first) {
                    builder.Append(", ");
                }

                builder.Append(pair.Key);
                first = false;
            }

            return builder.ToString();
        }

        private string DescribeNode() {
            if (networkNode == null) {
                return "(offline)";
            }

            if (!string.IsNullOrWhiteSpace(networkNode.HostName)) {
                return networkNode.HostName;
            }

            return networkNode.Id;
        }
    }
}
