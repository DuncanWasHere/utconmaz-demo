using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class FortuneProgramInstance : ProgramInstance {
        private static readonly string[] Fortunes = {
            "Connection refused by destiny.",
            "The relay flickers because it remembers.",
            "Never trust a node that answers too quickly.",
            "Root knows. Root never explains.",
            "All directories become dust.",
            "The packet you dropped will haunt another subnet.",
            "Bad sectors make honest prophets.",
            "There is no safe mode for regret.",
            "Every shell is a confession booth.",
            "Somebody is already logged in under your name.",
            "When the monitor hums, listen carefully.",
            "The shortest path is usually trapped.",
            "Authentication failed successfully.",
            "If the node is quiet, it is listening.",
            "The dead process table is never empty.",
            "A clean boot proves nothing.",
            "Your route is valid. Your destination is not.",
            "The mesh provides. The mesh takes back.",
            "Even null pointers point somewhere eventually.",
            "Old modems dream in carrier tone."
        };

        public FortuneProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new FortuneCommandLineAdapter();
        }

        private sealed class FortuneCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "fortune";
            public string HelpText => "fortune";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context.Arguments.Length > 0) {
                    return ShellCommandResult.Error("fortune: unexpected operand");
                }

                var index = Random.Range(0, Fortunes.Length);
                return ShellCommandResult.Ok(Fortunes[index]);
            }
        }
    }
}