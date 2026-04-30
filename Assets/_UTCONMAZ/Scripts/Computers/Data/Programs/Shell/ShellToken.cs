namespace Utconmaz.Computers {
    public enum ShellTokenKind {
        Word,
        Semicolon,
        AndIf,
        OrIf,
        Pipe,
        RedirectIn,
        RedirectOut,
        RedirectAppend,
        NewLine,
        EndOfFile
    }

    public readonly struct ShellToken {
        public ShellToken(ShellTokenKind kind, string text) {
            Kind = kind;
            Text = text ?? string.Empty;
        }

        public ShellTokenKind Kind { get; }
        public string Text { get; }
    }
}