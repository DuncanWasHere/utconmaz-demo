using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class IdBuiltin : IShellBuiltin {
        public string Name => "id";
        public string HelpText => "id";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            var userName = context.Shell.EffectiveUserName;
            var groups = new List<string>();

            foreach (var group in context.Shell.SecurityContext.Groups) {
                groups.Add(group);
            }

            groups.Sort(StringComparer.Ordinal);
            var groupList = string.Join(",", groups);

            return ShellCommandResult.Ok(
                "uid=" + userName +
                " euid=" + context.Shell.EffectiveUserName +
                " groups=" + groupList
            );
        }
    }
}