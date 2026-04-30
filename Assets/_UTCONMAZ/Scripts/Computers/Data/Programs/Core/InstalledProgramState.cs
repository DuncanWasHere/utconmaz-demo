using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class InstalledProgramState {
        [SerializeField] private string id = ComputerId.NewId("app");
        [SerializeField] private string programId;
        [SerializeField] private string displayName;
        [SerializeField] private string executablePath;
        [SerializeField] private bool coreProgram;

        public InstalledProgramState(
            string programId,
            string displayName,
            string executablePath,
            bool coreProgram
        ) {
            if (string.IsNullOrWhiteSpace(programId)) {
                throw new ArgumentException("Program ID cannot be null or empty.", nameof(programId));
            }

            if (string.IsNullOrWhiteSpace(displayName)) {
                throw new ArgumentException("Program display name cannot be null or empty.", nameof(displayName));
            }

            if (string.IsNullOrWhiteSpace(executablePath)) {
                throw new ArgumentException("Executable path cannot be null or empty.", nameof(executablePath));
            }

            this.programId = programId;
            this.displayName = displayName;
            this.executablePath = ComputerPath.Normalize(executablePath);
            this.coreProgram = coreProgram;
        }

        public InstalledProgramState(string programId)
            : this(programId, programId, "/bin/" + programId, false) { }

        public string Id => id;
        public string ProgramId => programId;
        public string DisplayName => displayName;
        public string ExecutablePath => executablePath;
        public bool CoreProgram => coreProgram;

        public bool MatchesExecutable(string path) {
            if (string.IsNullOrWhiteSpace(path)) {
                throw new ArgumentException("Executable path cannot be null or empty.", nameof(path));
            }

            return string.Equals(executablePath, ComputerPath.Normalize(path), StringComparison.OrdinalIgnoreCase);
        }
    }
}