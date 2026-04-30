using System;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class TailBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "tail";
        public string HelpText => "tail [-n NUM] [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var lineCount = 10;
            var argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                var argument = context.Arguments[argumentIndex];

                if (argument == "--") {
                    argumentIndex++;
                    break;
                }

                if (argument == "-n") {
                    if (argumentIndex + 1 >= context.Arguments.Length) {
                        return Programtilities.Error(Name, "option requires an argument -- 'n'");
                    }

                    if (!int.TryParse(context.Arguments[argumentIndex + 1], out lineCount)) {
                        return Programtilities.Error(Name,
                            "invalid number of lines: '" + context.Arguments[argumentIndex + 1] + "'");
                    }

                    if (lineCount < 0) {
                        return Programtilities.Error(Name,
                            "invalid number of lines: '" + context.Arguments[argumentIndex + 1] + "'");
                    }

                    argumentIndex += 2;
                    continue;
                }

                if (argument.StartsWith("-", StringComparison.Ordinal) && argument != "-") {
                    return Programtilities.Error(Name, "invalid option -- '" + argument + "'");
                }

                break;
            }

            if (argumentIndex >= context.Arguments.Length) {
                return ShellCommandResult.Ok(
                    Programtilities.ReadTextSliceFromString(stdinText ?? string.Empty, lineCount, false));
            }

            var builder = new StringBuilder();
            var multipleFiles = context.Arguments.Length - argumentIndex > 1;

            for (var i = argumentIndex; i < context.Arguments.Length; i++) {
                var fileArgument = context.Arguments[i];
                string output;

                if (fileArgument == "-") {
                    output = Programtilities.ReadTextSliceFromString(stdinText ?? string.Empty, lineCount, false);
                } else {
                    try {
                        output = Programtilities.ReadTextSlice(context, fileArgument, lineCount, false);
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }

                if (builder.Length > 0) {
                    builder.Append('\n');
                }

                if (multipleFiles) {
                    builder.Append("==> ").Append(fileArgument).Append(" <==").Append('\n');
                }

                builder.Append(output);
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}