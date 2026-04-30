using System;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class SnailProgramInstance : ProgramInstance, IDesktopWindowBindable {
        private ShellSession shellSession;
        private SnailWindowController windowController;

        public SnailProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public ShellSession ShellSession {
            get {
                if (shellSession == null) {
                    throw new InvalidOperationException("Snail shell session has not been started.");
                }

                return shellSession;
            }
        }

        public bool HasWindowController => windowController != null;
        
        public SnailWindowController WindowController {
            get {
                if (windowController == null) {
                    throw new InvalidOperationException("Snail shell window controller has not been initialized.");
                }

                return windowController;
            }
        }

        public void BindDesktopWindow(VisualElement root) {
            if (root == null) {
                throw new ArgumentNullException(nameof(root));
            }

            if (windowController == null) {
                windowController = new SnailWindowController();
            }

            windowController.Initialize(root, this);
        }

        public ShellCommandResult ExecuteCommandInWindow(string commandLine) {
            if (windowController == null) {
                return ShellCommandResult.Error("snail: shell window is not initialized");
            }

            return windowController.ExecuteCommand(commandLine);
        }

        public override void Start() {
            if (shellSession != null) {
                return;
            }

            shellSession = new ShellSession(
                RuntimeContext.ComputerWorld,
                RuntimeContext.SourceComputerDevice,
                RuntimeContext.SecurityContext,
                RuntimeContext.HostComputer
            );
        }

        public override void Stop() {
            shellSession = null;
            windowController = null;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SnailCommandLineAdapter();
        }

        private sealed class SnailCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "snail";
            public string HelpText => "snail [command]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not SnailProgramInstance snail) {
                    throw new InvalidOperationException("Snail command adapter requires a SnailProgramInstance.");
                }

                snail.Start();

                if (context.Arguments.Length == 0) {
                    return ShellCommandResult.Ok(snail.ShellSession.GetPrompt());
                }

                string commandLine = string.Join(" ", context.Arguments);
                return snail.ShellSession.Execute(commandLine);
            }
        }
    }
}
