using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class ProcessState {
        [SerializeField] private int pid;
        [SerializeField] private int parentPid;
        [SerializeField] private string executableName;
        [SerializeField] private string commandLine;
        [SerializeField] private UserAccountState ownerUser;
        [SerializeField] private UserAccountState effectiveUser;
        [SerializeField] private List<string> groups = new();
        [SerializeField] private SessionOrigin origin;
        [SerializeField] private bool elevated;
        [SerializeField] private bool running = true;
        [SerializeField] private bool sleeping;
        [SerializeField] private double wakeTime;
        [SerializeField] private bool hasSuspendedScript;
        [SerializeField] private string suspendedScriptBody = string.Empty;
        [SerializeField] private int suspendedScriptLineIndex;
        [SerializeField] private string suspendedScriptRawInput = string.Empty;
        [SerializeField] private List<string> suspendedVariableKeys = new();
        [SerializeField] private List<string> suspendedVariableValues = new();

        public ProcessState(
            int pid,
            int parentPid,
            string executableName,
            string commandLine,
            SecurityContext securityContext
        ) {
            if (pid <= 0) {
                throw new ArgumentOutOfRangeException(nameof(pid), "Process ID must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(executableName)) {
                throw new ArgumentException("Executable name cannot be null or empty.", nameof(executableName));
            }

            if (securityContext == null) {
                throw new ArgumentNullException(nameof(securityContext), "Security context cannot be null.");
            }

            if (securityContext.AuthenticatedUser == null) {
                throw new InvalidOperationException("Process cannot be created without an authenticated user.");
            }

            if (securityContext.EffectiveUser == null) {
                throw new InvalidOperationException("Process cannot be created without an effective user.");
            }

            this.pid = pid;
            this.parentPid = parentPid;
            this.executableName = executableName;
            this.commandLine = commandLine ?? string.Empty;
            ownerUser = securityContext.AuthenticatedUser;
            effectiveUser = securityContext.EffectiveUser;
            origin = securityContext.Origin;
            elevated = securityContext.Elevated;

            foreach (var group in securityContext.Groups) {
                groups.Add(group);
            }
        }

        public int Pid => pid;
        public int ParentPid => parentPid;
        public string ExecutableName => executableName;
        public string CommandLine => commandLine;
        public UserAccountState OwnerUser => ownerUser;
        public UserAccountState EffectiveUser => effectiveUser;
        public string OwnerUserId => ownerUser != null ? ownerUser.Id : string.Empty;
        public string EffectiveUserId => effectiveUser != null ? effectiveUser.Id : string.Empty;
        public string OwnerUserName => ownerUser != null ? ownerUser.UserName : string.Empty;
        public string EffectiveUserName => effectiveUser != null ? effectiveUser.UserName : string.Empty;
        public IReadOnlyList<string> Groups => groups;
        public SessionOrigin Origin => origin;
        public bool Elevated => elevated;
        public bool Running => running;
        public bool Sleeping => sleeping;
        public double WakeTime => wakeTime;
        public bool Blocked => running && sleeping;
        public bool HasSuspendedScript => hasSuspendedScript;

        public void Exit() {
            running = false;
            sleeping = false;
            wakeTime = 0d;
            ClearSuspendedScript();
        }

        public void SleepUntil(double targetTime) {
            if (!running) {
                throw new InvalidOperationException("Cannot put a non-running process to sleep.");
            }

            sleeping = true;
            wakeTime = targetTime;
        }

        public void SleepFor(double durationSeconds, double currentTime) {
            if (durationSeconds < 0d) {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Sleep duration cannot be negative.");
            }

            SleepUntil(currentTime + durationSeconds);
        }

        public void Wake() {
            sleeping = false;
            wakeTime = 0d;
        }

        public bool TryWake(double currentTime) {
            if (!running || !sleeping) {
                return false;
            }

            if (currentTime < wakeTime) {
                return false;
            }

            Wake();
            return true;
        }

        public void SuspendScript(
            string scriptBody,
            int nextLineIndex,
            string rawInput,
            IReadOnlyDictionary<string, string> scopedVariables
        ) {
            hasSuspendedScript = true;
            suspendedScriptBody = scriptBody ?? string.Empty;
            suspendedScriptLineIndex = Math.Max(0, nextLineIndex);
            suspendedScriptRawInput = rawInput ?? string.Empty;
            suspendedVariableKeys.Clear();
            suspendedVariableValues.Clear();

            if (scopedVariables == null) {
                return;
            }

            foreach (var pair in scopedVariables) {
                suspendedVariableKeys.Add(pair.Key ?? string.Empty);
                suspendedVariableValues.Add(pair.Value ?? string.Empty);
            }
        }

        public bool TryGetSuspendedScript(
            out string scriptBody,
            out int nextLineIndex,
            out string rawInput,
            out Dictionary<string, string> scopedVariables
        ) {
            scriptBody = string.Empty;
            nextLineIndex = 0;
            rawInput = string.Empty;
            scopedVariables = null;

            if (!hasSuspendedScript) {
                return false;
            }

            scriptBody = suspendedScriptBody ?? string.Empty;
            nextLineIndex = suspendedScriptLineIndex;
            rawInput = suspendedScriptRawInput ?? string.Empty;
            scopedVariables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var count = Math.Min(suspendedVariableKeys.Count, suspendedVariableValues.Count);
            for (var i = 0; i < count; i++) {
                scopedVariables[suspendedVariableKeys[i]] = suspendedVariableValues[i];
            }

            return true;
        }

        public void ClearSuspendedScript() {
            hasSuspendedScript = false;
            suspendedScriptBody = string.Empty;
            suspendedScriptLineIndex = 0;
            suspendedScriptRawInput = string.Empty;
            suspendedVariableKeys.Clear();
            suspendedVariableValues.Clear();
        }

        public SecurityContext CreateSecurityContext(string sourceNodeId) {
            var capabilities = SecurityCapability.None;

            if (elevated) {
                capabilities |= SecurityCapability.ElevatePrivileges;
            }

            var context = new SecurityContext(
                ownerUser,
                groups,
                origin,
                elevated,
                capabilities
            );

            if (effectiveUser != null &&
                ownerUser != null &&
                !string.Equals(effectiveUser.Id, ownerUser.Id, StringComparison.Ordinal)) {
                context.AddCapability(SecurityCapability.ImpersonateUser);
                context.SetEffectiveUser(effectiveUser);
            }

            return context;
        }
    }
}
