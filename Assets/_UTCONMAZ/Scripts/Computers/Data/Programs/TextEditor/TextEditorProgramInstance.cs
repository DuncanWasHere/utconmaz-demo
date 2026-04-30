using System;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class TextEditorProgramInstance : ProgramInstance, IDesktopWindowBindable {
        private string initialPath = string.Empty;

        public TextEditorProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public string InitialPath => initialPath ?? string.Empty;

        public void BindDesktopWindow(VisualElement root) {
            var controller = new TextEditorWindowController();
            controller.Initialize(root, this);
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new TextEditorCommandLineAdapter();
        }

        private sealed class TextEditorCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "textedit";
            public string HelpText => "textedit [path]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not TextEditorProgramInstance editor) {
                    throw new InvalidOperationException(
                        "Text editor command adapter requires a TextEditorProgramInstance.");
                }

                if (context.Arguments.Length > 0) {
                    editor.initialPath = ResolvePath(context.Shell, context.Arguments[0]);
                } else {
                    editor.initialPath = string.Empty;
                }

                return ShellCommandResult.Ok("Opened text editor.");
            }

            private static string ResolvePath(ShellSession shell, string path) {
                if (string.IsNullOrWhiteSpace(path)) {
                    return shell.CurrentDirectory;
                }

                if (path.StartsWith("/")) {
                    return ComputerPath.Normalize(path);
                }

                return ComputerPath.Normalize(ComputerPath.Combine(shell.CurrentDirectory, path));
            }
        }
    }
}