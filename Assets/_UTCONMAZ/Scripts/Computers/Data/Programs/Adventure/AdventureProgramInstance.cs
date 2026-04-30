using System;

namespace Utconmaz.Computers {
    public sealed class AdventureProgramInstance : ProgramInstance {
        public AdventureProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new AdventureCommandLineAdapter();
        }

        private sealed class AdventureCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "adventure";
            public string HelpText => "adventure [path-to-dat]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (instance is not AdventureProgramInstance adventure) {
                    throw new InvalidOperationException(
                        "Adventure command adapter requires an AdventureProgramInstance.");
                }

                string dataPath;
                if (context.Arguments.Length > 0) {
                    dataPath = context.Shell.ResolvePath(context.Arguments[0]);
                } else {
                    dataPath = "/games/77-03-31_adventure.dat";
                }

                var asset = LoadDataFile(context.Shell, dataPath);
                var runtime = AdventureDatParser.Parse(asset.textContent ?? string.Empty);

                var program = new AdventureTerminalProgram(
                    runtime,
                    context.Shell.EffectiveUserName
                );

                return ShellCommandResult.Ok(program);
            }

            private static TextFile LoadDataFile(ShellSession shell, string path) {
                var device = shell.LocalDeviceState.StorageDevices[0];
                if (device == null) {
                    throw new InvalidOperationException("Adventure requires a primary storage device.");
                }

                var entry = device.GetFile(path);
                if (entry == null) {
                    throw new InvalidOperationException("adventure: data file not found: " + path);
                }

                if (entry.File is not TextFile asset) {
                    throw new InvalidOperationException("adventure: file is not an AdventureDataAsset: " + path);
                }

                return asset;
            }
        }
    }
}