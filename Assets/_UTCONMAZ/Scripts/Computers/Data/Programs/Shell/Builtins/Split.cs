using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class SplitBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "split";
        public string HelpText => "split [FILE] [PREFIX]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length > 2) {
                return Programtilities.UsageError(Name, "split [FILE] [PREFIX]");
            }

            string inputText;
            var prefix = "x";

            if (context.Arguments.Length == 0) {
                inputText = stdinText ?? string.Empty;
            } else {
                if (context.Arguments[0] == "-") {
                    inputText = stdinText ?? string.Empty;
                } else {
                    try {
                        inputText = Programtilities.ReadAllText(context.Shell, context.Arguments[0]);
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }

                if (context.Arguments.Length == 2) {
                    prefix = context.Arguments[1];
                }
            }

            var lines = inputText.Replace("\r\n", "\n").Split('\n');
            var chunkSize = 100;

            var createdFiles = new List<string>();

            for (var chunkIndex = 0; chunkIndex * chunkSize < lines.Length; chunkIndex++) {
                var start = chunkIndex * chunkSize;
                var length = Math.Min(chunkSize, lines.Length - start);
                var chunkLines = new string[length];
                Array.Copy(lines, start, chunkLines, 0, length);

                var suffix = BuildSuffix(chunkIndex);
                var fileName = prefix + suffix;
                var chunkText = string.Join("\n", chunkLines);

                var writeResult = Programtilities.WriteTextFile(
                    context.Shell,
                    fileName,
                    chunkText,
                    true
                );

                if (!writeResult.Success) {
                    return writeResult;
                }

                createdFiles.Add(fileName);
            }

            return ShellCommandResult.Ok(string.Join("\n", createdFiles));
        }

        private static string BuildSuffix(int index) {
            var first = (char)('a' + index / 26 % 26);
            var second = (char)('a' + index % 26);
            return new string(new[] { first, second });
        }
    }
}