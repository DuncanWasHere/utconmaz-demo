using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class ShellSession {
        private readonly ComputerWorldState computerWorld;
        private readonly ComputerDeviceState localDeviceState;
        private readonly Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IShellBuiltin> builtins = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> commandHash = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> exportedVariables = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> history = new();
        private readonly Dictionary<string, string> shellVariables = new(StringComparer.OrdinalIgnoreCase);

        public ShellSession(
            ComputerWorldState computerWorld,
            ComputerDeviceState localDeviceState,
            SecurityContext securityContext,
            Computer hostComputer = null
        ) {
            this.computerWorld = computerWorld ?? throw new ArgumentNullException(nameof(computerWorld));
            this.localDeviceState = localDeviceState ?? throw new ArgumentNullException(nameof(localDeviceState));
            SecurityContext = securityContext ?? throw new ArgumentNullException(nameof(securityContext));

            if (securityContext.AuthenticatedUser == null) {
                throw new InvalidOperationException("Shell session requires an authenticated user.");
            }

            HostComputer = hostComputer;

            CurrentDirectory = GetHomeDirectoryPath();
            PreviousDirectory = CurrentDirectory;

            shellVariables["PWD"] = CurrentDirectory;
            shellVariables["OLDPWD"] = PreviousDirectory;
            shellVariables["HOME"] = GetHomeDirectoryPath();
            shellVariables["USER"] = EffectiveUserName;

            ShellBuiltins.RegisterDefaults(this);
        }

        public ComputerWorldState ComputerWorld => computerWorld;
        public ComputerDeviceState LocalDeviceState => localDeviceState;

        public NetworkNodeState LocalNetworkNode {
            get {
                return localDeviceState.GetNetworkNodeOrThrow();
            }
        }

        public SecurityState Security => localDeviceState.Security;
        public SecurityContext SecurityContext { get; private set; }
        public ProcessState CurrentProcess { get; private set; }

        public bool HasCurrentProcess => CurrentProcess != null;
        public string CurrentDirectory { get; private set; }
        public string PreviousDirectory { get; private set; }
        public int LastExitCode { get; private set; }

        public string EffectiveUserName => SecurityContext.EffectiveUserName;
        public string AuthenticatedUserName => SecurityContext.AuthenticatedUserName;
        public UserAccountState AuthenticatedUser => SecurityContext.AuthenticatedUser;
        public IReadOnlyList<string> History => history;
        public Computer HostComputer { get; }
        public bool HasHostComputer => HostComputer != null;
        public string HomeDirectoryPath => GetHomeDirectoryPath();

        public void RegisterBuiltin(IShellBuiltin builtin) {
            if (builtin == null) {
                throw new ArgumentNullException(nameof(builtin));
            }

            builtins[builtin.Name] = builtin;
        }

        public IEnumerable<IShellBuiltin> GetBuiltins() {
            return builtins.Values;
        }

        public bool TryGetBuiltin(string name, out IShellBuiltin builtin) {
            return builtins.TryGetValue(name, out builtin);
        }

        public void ReplaceSecurityContext(SecurityContext context) {
            SecurityContext = context ?? throw new ArgumentNullException(nameof(context));

            string homeDirectory = GetHomeDirectoryPath();

            shellVariables["USER"] = EffectiveUserName;
            shellVariables["HOME"] = homeDirectory;

            if (string.IsNullOrWhiteSpace(CurrentDirectory) ||
                CurrentDirectory == "/" ||
                CurrentDirectory.StartsWith("/home/", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(CurrentDirectory, "/root", StringComparison.OrdinalIgnoreCase)) {
                PreviousDirectory = CurrentDirectory;
                CurrentDirectory = homeDirectory;
                shellVariables["PWD"] = CurrentDirectory;
                shellVariables["OLDPWD"] = PreviousDirectory;
            }
        }

        public string GetPrompt() {
            string host = GetPromptHostName();
            string user = SecurityContext.EffectiveUserName;
            return user + "@" + host + ":" + GetDisplayPath(CurrentDirectory) + "@";
        }

        public string ResolvePath(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                return CurrentDirectory;
            }

            string trimmedPath = path.Trim();

            if (trimmedPath == "~") {
                return ComputerPath.Normalize(GetHomeDirectoryPath());
            }

            if (trimmedPath.StartsWith("~/", StringComparison.Ordinal)) {
                return ComputerPath.Normalize(ComputerPath.Combine(GetHomeDirectoryPath(), trimmedPath.Substring(2)));
            }

            if (trimmedPath.StartsWith("/")) {
                return ComputerPath.Normalize(trimmedPath);
            }

            return ComputerPath.Normalize(ComputerPath.Combine(CurrentDirectory, trimmedPath));
        }

        public string GetDisplayPath(string path) {
            string normalizedPath = ComputerPath.Normalize(string.IsNullOrWhiteSpace(path) ? "/" : path);
            string homeDirectory = GetHomeDirectoryPath();

            if (string.Equals(normalizedPath, homeDirectory, StringComparison.OrdinalIgnoreCase)) {
                return "~";
            }

            string homePrefix = homeDirectory + "/";
            if (normalizedPath.StartsWith(homePrefix, StringComparison.OrdinalIgnoreCase)) {
                return "~/" + normalizedPath.Substring(homePrefix.Length);
            }

            return normalizedPath;
        }

        public ShellCommandResult Execute(string input) {
            return ExecuteWithSecurityContext(SecurityContext, input);
        }

        public ShellCommandResult ExecuteWithSecurityContext(SecurityContext executionContext, string input) {
            if (executionContext == null) {
                throw new ArgumentNullException(nameof(executionContext));
            }

            string trimmed = (input ?? string.Empty).Trim();
            history.Add(trimmed);

            if (string.IsNullOrWhiteSpace(trimmed)) {
                LastExitCode = 0;
                return ShellCommandResult.Ok();
            }

            SecurityContext previousSecurityContext = SecurityContext;
            SecurityContext = executionContext;

            try {
                string expanded = ExpandAliases(trimmed);
                List<ShellToken> tokens = ShellTokenizer.Tokenize(expanded);
                ShellNode root = ShellParser.Parse(tokens);
                ShellCommandResult result = ShellExecutor.Execute(this, executionContext, root, expanded);
                LastExitCode = result.ExitCode;
                return result;
            } catch (Exception exception) {
                LastExitCode = 1;
                return ShellCommandResult.Error(exception.Message);
            } finally {
                SecurityContext = previousSecurityContext;
            }
        }

        public void ResumeSleepingProcesses() {
            double currentTime = Time.unscaledTimeAsDouble;
            localDeviceState.ProcessTable.WakeReadyProcesses(currentTime);

            IReadOnlyList<ProcessState> processes = localDeviceState.ProcessTable.Processes;
            for (int i = 0; i < processes.Count; i++) {
                ProcessState process = processes[i];

                if (process == null || !process.Running || process.Sleeping || !process.HasSuspendedScript) {
                    continue;
                }

                SecurityContext processContext = process.CreateSecurityContext(GetSourceNodeId());
                ProcessState previousProcess = CurrentProcess;
                SecurityContext previousSecurityContext = SecurityContext;
                CurrentProcess = process;
                SecurityContext = processContext;

                try {
                    ShellCommandResult result = ShellExecutor.ResumeScript(this, processContext, process);

                    if (!string.IsNullOrWhiteSpace(result.Output)) {
                        Debug.Log("Shell resumed process " + process.Pid + " output:\n" + result.Output);
                    }

                    if (!process.Sleeping) {
                        localDeviceState.ProcessTable.ExitProcess(process.Pid);
                    }
                } catch (Exception exception) {
                    Debug.LogError("Failed to resume sleeping process " + process.Pid + ". " + exception);
                    localDeviceState.ProcessTable.ExitProcess(process.Pid);
                } finally {
                    SecurityContext = previousSecurityContext;
                    CurrentProcess = previousProcess;
                }
            }

            localDeviceState.ProcessTable.PruneExitedProcesses();
        }

        public void SetVariable(string name, string value) {
            string normalized = NormalizeVariableName(name);
            shellVariables[normalized] = value ?? string.Empty;
        }

        public void ExportVariable(string name) {
            string normalized = NormalizeVariableName(name);
            exportedVariables.Add(normalized);
        }

        public bool IsVariableExported(string name) {
            return exportedVariables.Contains(NormalizeVariableName(name));
        }

        public bool TryGetVariable(string name, out string value) {
            string normalized = NormalizeVariableName(name);

            switch (normalized) {
                case "?":
                    value = LastExitCode.ToString();
                    return true;
                case "PWD":
                    value = CurrentDirectory;
                    return true;
                case "OLDPWD":
                    value = PreviousDirectory;
                    return true;
                case "USER":
                    value = EffectiveUserName;
                    return true;
                case "HOME":
                    value = GetHomeDirectoryPath();
                    return true;
            }

            return shellVariables.TryGetValue(normalized, out value);
        }

        public IReadOnlyDictionary<string, string> GetVariablesSnapshot() {
            Dictionary<string, string> copy = new Dictionary<string, string>(shellVariables, StringComparer.OrdinalIgnoreCase);
            copy["PWD"] = CurrentDirectory;
            copy["OLDPWD"] = PreviousDirectory;
            copy["USER"] = EffectiveUserName;
            copy["HOME"] = GetHomeDirectoryPath();
            copy["?"] = LastExitCode.ToString();
            return copy;
        }

        public IReadOnlyDictionary<string, string> GetEnvironmentSnapshot() {
            Dictionary<string, string> environment = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (string exportedName in exportedVariables) {
                if (TryGetVariable(exportedName, out string value)) {
                    environment[exportedName] = value ?? string.Empty;
                }
            }

            environment["PWD"] = CurrentDirectory;
            environment["OLDPWD"] = PreviousDirectory;
            environment["USER"] = EffectiveUserName;
            environment["HOME"] = GetHomeDirectoryPath();

            return environment;
        }

        public void SetAlias(string name, string value) {
            string normalized = NormalizeAliasName(name);
            aliases[normalized] = value ?? string.Empty;
        }

        public bool RemoveAlias(string name) {
            string normalized = NormalizeAliasName(name);
            return aliases.Remove(normalized);
        }

        public void ClearAliases() {
            aliases.Clear();
        }

        public bool TryGetAlias(string name, out string value) {
            string normalized = NormalizeAliasName(name);
            return aliases.TryGetValue(normalized, out value);
        }

        public IReadOnlyDictionary<string, string> GetAliasesSnapshot() {
            return new Dictionary<string, string>(aliases, StringComparer.OrdinalIgnoreCase);
        }

        public void RememberCommandHash(string commandName, string resolvedPath) {
            if (string.IsNullOrWhiteSpace(commandName) || string.IsNullOrWhiteSpace(resolvedPath)) {
                return;
            }

            commandHash[commandName.Trim()] = resolvedPath.Trim();
        }

        public bool TryGetCommandHash(string commandName, out string resolvedPath) {
            if (string.IsNullOrWhiteSpace(commandName)) {
                resolvedPath = string.Empty;
                return false;
            }

            return commandHash.TryGetValue(commandName.Trim(), out resolvedPath);
        }

        public IReadOnlyDictionary<string, string> GetCommandHashSnapshot() {
            return new Dictionary<string, string>(commandHash, StringComparer.OrdinalIgnoreCase);
        }

        public void ClearCommandHash() {
            commandHash.Clear();
        }

        public FileEntryState FindExecutable(string name) {
            StorageDeviceState device = localDeviceState.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState bin = device.GetDirectory("/bin");
            if (bin == null) {
                return null;
            }

            return bin.GetFile(name);
        }

        public string ResolveCommandPath(string commandName) {
            if (string.IsNullOrWhiteSpace(commandName)) {
                return string.Empty;
            }

            if (builtins.ContainsKey(commandName)) {
                return "builtin:" + commandName;
            }

            FileEntryState executable = FindExecutable(commandName);
            if (executable != null) {
                return "/bin/" + executable.GetFileName();
            }

            string scriptPath = ResolveScriptPath(commandName);
            if (!string.IsNullOrWhiteSpace(scriptPath)) {
                return scriptPath;
            }

            return string.Empty;
        }

        public ShellCommandResult ExecuteExpandedCommand(
            SecurityContext executionContext,
            string rawInput,
            string commandName,
            string[] args,
            string stdinText = ""
        ) {
            ShellExecutionContext context = new ShellExecutionContext(this, rawInput, args);

            if (builtins.TryGetValue(commandName, out IShellBuiltin builtin)) {
                ProcessState builtinProcess = localDeviceState.ProcessTable.SpawnProcess(commandName, rawInput, executionContext);
                ProcessState previousProcess = CurrentProcess;
                SecurityContext previousSecurityContext = SecurityContext;
                CurrentProcess = builtinProcess;
                SecurityContext = executionContext;

                try {
                    ShellCommandResult result;

                    if (builtin is IStandardInputShellBuiltin stdinBuiltin) {
                        result = stdinBuiltin.Execute(context, stdinText ?? string.Empty);
                    } else {
                        result = builtin.Execute(context);
                    }

                    if (!builtinProcess.Sleeping) {
                        localDeviceState.ProcessTable.ExitProcess(builtinProcess.Pid);
                        localDeviceState.ProcessTable.PruneExitedProcesses();
                    }

                    return result;
                } finally {
                    SecurityContext = previousSecurityContext;
                    CurrentProcess = previousProcess;
                }
            }

            FileEntryState executable = FindExecutable(commandName);
            if (executable != null) {
                RememberCommandHash(commandName, "/bin/" + executable.GetFileName());

                if (!executable.CanExecute(
                        executionContext.EffectiveUser?.Id,
                        executionContext.IsRoot || executionContext.Elevated,
                        executionContext.IsInGroup
                    )) {
                    return ShellCommandResult.Error("Permission denied: " + commandName);
                }

                if (executable.File is TextFile textFile) {
                    ProcessState scriptProcess = localDeviceState.ProcessTable.SpawnProcess(commandName, rawInput, executionContext);
                    ProcessState previousProcess = CurrentProcess;
                    SecurityContext previousSecurityContext = SecurityContext;
                    CurrentProcess = scriptProcess;
                    SecurityContext = executionContext;

                    try {
                        string scriptText = textFile.textContent ?? string.Empty;
                        string body = ShellScriptRuntime.ExtractBody(scriptText);
                        Dictionary<string, string> scriptVariables = ShellScriptRuntime.BuildArgumentVariables(args);

                        ShellCommandResult result = ShellExecutor.ExecuteScript(this, executionContext, body, scriptVariables);

                        if (!scriptProcess.Sleeping) {
                            localDeviceState.ProcessTable.ExitProcess(scriptProcess.Pid);
                            localDeviceState.ProcessTable.PruneExitedProcesses();
                        }

                        return result;
                    } catch (Exception exception) {
                        localDeviceState.ProcessTable.ExitProcess(scriptProcess.Pid);
                        localDeviceState.ProcessTable.PruneExitedProcesses();
                        return ShellCommandResult.Error("script: " + exception.Message);
                    } finally {
                        SecurityContext = previousSecurityContext;
                        CurrentProcess = previousProcess;
                    }
                }

                if (executable.File is not ExecutableFile executableFile) {
                    return ShellCommandResult.Error("Invalid executable format: " + commandName);
                }

                if (!localDeviceState.TryLaunchExecutable(
                        executable,
                        executionContext,
                        HostComputer,
                        out ProgramInstance instance
                    )) {
                    string programId = executableFile.name;
                    return ShellCommandResult.Error("Program failed to start: " + programId);
                }

                ICommandLineAdapter cli = instance.CreateCommandLineAdapter();
                if (cli == null) {
                    return ShellCommandResult.Ok(executable.GetFileName() + " started");
                }

                if (cli is IStandardInputCommandLineAdapter stdinCli) {
                    return stdinCli.Execute(context, instance, stdinText ?? string.Empty);
                }

                return cli.Execute(context, instance);
            }

            if (TryRunScriptFile(executionContext, commandName, args, out ShellCommandResult scriptResult)) {
                return scriptResult;
            }

            return ShellCommandResult.Error("Command not found: " + commandName, 127);
        }

        public void ChangeDirectory(string path) {
            PreviousDirectory = CurrentDirectory;
            CurrentDirectory = ComputerPath.Normalize(path);
            shellVariables["PWD"] = CurrentDirectory;
            shellVariables["OLDPWD"] = PreviousDirectory;
        }

        private bool TryRunScriptFile(
            SecurityContext executionContext,
            string commandName,
            string[] args,
            out ShellCommandResult result
        ) {
            string scriptPath = ResolveScriptPath(commandName);
            if (string.IsNullOrWhiteSpace(scriptPath)) {
                result = null;
                return false;
            }

            RememberCommandHash(commandName, scriptPath);

            StorageDeviceState device = localDeviceState.GetPrimaryStorageDeviceOrThrow();
            FileEntryState fileEntry = device.GetFile(scriptPath);
            if (fileEntry == null) {
                result = null;
                return false;
            }

            if (!fileEntry.CanExecute(
                    executionContext.EffectiveUser?.Id,
                    executionContext.IsRoot || executionContext.Elevated,
                    executionContext.IsInGroup
                )) {
                result = ShellCommandResult.Error("Permission denied: " + commandName);
                return true;
            }

            if (fileEntry.File is not TextFile textFile) {
                result = null;
                return false;
            }

            ProcessState scriptProcess = localDeviceState.ProcessTable.SpawnProcess(commandName, scriptPath, executionContext);
            ProcessState previousProcess = CurrentProcess;
            SecurityContext previousSecurityContext = SecurityContext;
            CurrentProcess = scriptProcess;
            SecurityContext = executionContext;

            try {
                string scriptText = textFile.textContent ?? string.Empty;
                string body = ShellScriptRuntime.ExtractBody(scriptText);
                Dictionary<string, string> scriptVariables = ShellScriptRuntime.BuildArgumentVariables(args);

                result = ShellExecutor.ExecuteScript(this, executionContext, body, scriptVariables);

                if (!scriptProcess.Sleeping) {
                    localDeviceState.ProcessTable.ExitProcess(scriptProcess.Pid);
                    localDeviceState.ProcessTable.PruneExitedProcesses();
                }

                return true;
            } catch (Exception exception) {
                localDeviceState.ProcessTable.ExitProcess(scriptProcess.Pid);
                localDeviceState.ProcessTable.PruneExitedProcesses();
                result = ShellCommandResult.Error("script: " + exception.Message);
                return true;
            } finally {
                SecurityContext = previousSecurityContext;
                CurrentProcess = previousProcess;
            }
        }

        private string ResolveScriptPath(string commandName) {
            if (string.IsNullOrWhiteSpace(commandName)) {
                return string.Empty;
            }

            StorageDeviceState device = localDeviceState.GetPrimaryStorageDeviceOrThrow();

            if (commandName.StartsWith("/")) {
                string absolute = ComputerPath.Normalize(commandName);
                if (device.GetFile(absolute) != null) {
                    return absolute;
                }

                return string.Empty;
            }

            string currentPath = ResolvePath(commandName);
            if (device.GetFile(currentPath) != null) {
                return currentPath;
            }

            string withSnl = currentPath + ".snl";
            if (device.GetFile(withSnl) != null) {
                return withSnl;
            }

            string binPath = "/bin/" + commandName;
            if (device.GetFile(binPath) != null) {
                return binPath;
            }

            string binSnlPath = "/bin/" + commandName + ".snl";
            if (device.GetFile(binSnlPath) != null) {
                return binSnlPath;
            }

            return string.Empty;
        }

        private string ExpandAliases(string input) {
            string expanded = input ?? string.Empty;

            for (int i = 0; i < 8; i++) {
                if (!TryExpandAliasOnce(expanded, out string nextExpanded)) {
                    return expanded;
                }

                expanded = nextExpanded;
            }

            return expanded;
        }

        private bool TryExpandAliasOnce(string input, out string expanded) {
            expanded = input ?? string.Empty;

            if (string.IsNullOrWhiteSpace(expanded)) {
                return false;
            }

            int index = 0;
            while (index < expanded.Length && char.IsWhiteSpace(expanded[index])) {
                index++;
            }

            if (index >= expanded.Length) {
                return false;
            }

            if (expanded[index] == '\'' || expanded[index] == '"') {
                return false;
            }

            int start = index;
            while (index < expanded.Length && !char.IsWhiteSpace(expanded[index])) {
                index++;
            }

            string firstWord = expanded.Substring(start, index - start);
            if (!TryGetAlias(firstWord, out string aliasValue) || string.IsNullOrWhiteSpace(aliasValue)) {
                return false;
            }

            string prefix = expanded.Substring(0, start);
            string suffix = expanded.Substring(index).TrimStart();

            expanded = string.IsNullOrWhiteSpace(suffix)
                ? prefix + aliasValue
                : prefix + aliasValue + " " + suffix;

            return true;
        }

        private string GetHomeDirectoryPath() {
            return StorageDeviceState.GetUserHomePath(SecurityContext.EffectiveUser);
        }

        private string GetPromptHostName() {
            if (localDeviceState.TryGetNetworkNode(out NetworkNodeState node)) {
                if (!string.IsNullOrWhiteSpace(node.HostName)) {
                    return node.HostName;
                }

                return node.Id;
            }

            if (!string.IsNullOrWhiteSpace(localDeviceState.HostName)) {
                return localDeviceState.HostName;
            }

            return localDeviceState.Id;
        }

        private string GetSourceNodeId() {
            return localDeviceState.TryGetNetworkNode(out NetworkNodeState node) ? node.Id : string.Empty;
        }

        private static string NormalizeVariableName(string name) {
            if (string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("Shell variable name cannot be blank.", nameof(name));
            }

            return name.Trim();
        }

        private static string NormalizeAliasName(string name) {
            if (string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("Alias name cannot be blank.", nameof(name));
            }

            return name.Trim();
        }
    }
}
