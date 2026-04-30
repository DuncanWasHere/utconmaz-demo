using System.Text;

namespace Utconmaz.Computers {
    public sealed class DfBuiltin : IShellBuiltin {
        public string Name => "df";
        public string HelpText => "df";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 0) {
                return Programtilities.Error(Name, "extra operand '" + context.Arguments[0] + "'");
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
            DirectoryEntryState root = device.GetDirectory("/");
            long usedBytes = Programtilities.EstimateDirectorySize(root);

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Filesystem  Used");
            builder.Append(device.Label).Append("  ").Append(Programtilities.FormatBytes(usedBytes));

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}
