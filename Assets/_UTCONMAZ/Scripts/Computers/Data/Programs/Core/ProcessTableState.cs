using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class ProcessTableState {
        [SerializeField] private int nextPid = 100;
        [SerializeField] private List<ProcessState> processes = new();

        public IReadOnlyList<ProcessState> Processes => processes;

        public ProcessState SpawnProcess(
            string executableName,
            string commandLine,
            SecurityContext securityContext,
            int parentPid = 0
        ) {
            if (securityContext == null) {
                throw new ArgumentNullException(nameof(securityContext), "Security context cannot be null.");
            }

            var process = new ProcessState(
                nextPid++,
                parentPid,
                executableName,
                commandLine,
                securityContext
            );

            processes.Add(process);
            return process;
        }

        public ProcessState GetProcess(int pid) {
            for (var i = 0; i < processes.Count; i++) {
                if (processes[i].Pid == pid) {
                    return processes[i];
                }
            }

            return null;
        }

        public bool ExitProcess(int pid) {
            var process = GetProcess(pid);
            if (process == null) {
                return false;
            }

            process.Exit();
            return true;
        }

        public bool SleepProcessUntil(int pid, double targetTime) {
            var process = GetProcess(pid);
            if (process == null) {
                return false;
            }

            process.SleepUntil(targetTime);
            return true;
        }

        public bool SleepProcessFor(int pid, double durationSeconds, double currentTime) {
            var process = GetProcess(pid);
            if (process == null) {
                return false;
            }

            process.SleepFor(durationSeconds, currentTime);
            return true;
        }

        public int WakeReadyProcesses(double currentTime) {
            var wokeCount = 0;

            for (var i = 0; i < processes.Count; i++) {
                if (processes[i].TryWake(currentTime)) {
                    wokeCount++;
                }
            }

            return wokeCount;
        }

        public void PruneExitedProcesses() {
            for (var i = processes.Count - 1; i >= 0; i--) {
                if (!processes[i].Running) {
                    processes.RemoveAt(i);
                }
            }
        }
    }
}