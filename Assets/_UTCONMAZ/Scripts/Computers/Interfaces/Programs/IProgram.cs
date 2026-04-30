namespace Utconmaz.Computers {
    public interface IProgram {
        string ProgramId { get; }
        string DisplayName { get; }

        ProgramInstance CreateInstance(ProgramRuntimeContext context, InstalledProgramState installed);
    }
}
