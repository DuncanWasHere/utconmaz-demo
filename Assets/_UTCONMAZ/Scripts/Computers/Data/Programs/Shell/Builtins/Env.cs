using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class EnvBuiltin : IShellBuiltin {
        public string Name => "env";
        public string HelpText => "env";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            var environment = context.Shell.GetEnvironmentSnapshot();
            var names = new List<string>(environment.Keys);
            names.Sort(StringComparer.OrdinalIgnoreCase);

            var lines = new List<string>();
            for (var i = 0; i < names.Count; i++) {
                var variableName = names[i];
                lines.Add(variableName + "=" + (environment[variableName] ?? string.Empty));
            }

            return ShellCommandResult.Ok(string.Join("\n", lines));
        }
    }
}