using System.Text;

namespace Utconmaz.Computers {
    public sealed class WcBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "wc";
        public string HelpText => "wc [-l] [-w] [-c] [FILE ...]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            bool countLines = false;
            bool countWords = false;
            bool countBytes = false;
            int argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length && context.Arguments[argumentIndex].StartsWith("-")) {
                string option = context.Arguments[argumentIndex];

                if (option == "--") {
                    argumentIndex++;
                    break;
                }

                for (int i = 1; i < option.Length; i++) {
                    char flag = option[i];

                    switch (flag) {
                        case 'l':
                            countLines = true;
                            break;
                        case 'w':
                            countWords = true;
                            break;
                        case 'c':
                            countBytes = true;
                            break;
                        default:
                            return Programtilities.Error(Name, "invalid option -- '" + flag + "'");
                    }
                }

                argumentIndex++;
            }

            if (!countLines && !countWords && !countBytes) {
                countLines = true;
                countWords = true;
                countBytes = true;
            }

            StringBuilder builder = new StringBuilder();

            if (argumentIndex >= context.Arguments.Length) {
                AppendCounts(builder, stdinText ?? string.Empty, string.Empty, false, countLines, countWords, countBytes);
                return ShellCommandResult.Ok(builder.ToString());
            }

            StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();

            for (int i = argumentIndex; i < context.Arguments.Length; i++) {
                string originalPath = context.Arguments[i];
                string path = context.Shell.ResolvePath(originalPath);
                FileEntryState file = device.GetFile(path);

                if (file == null) {
                    return Programtilities.Error(Name, path + ": No such file or directory");
                }

                if (!file.CanRead(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return Programtilities.Error(Name, path + ": Permission denied");
                }

                if (file.File is not TextFile textFile) {
                    return Programtilities.Error(Name, path + ": unsupported file type");
                }

                if (builder.Length > 0) {
                    builder.Append('\n');
                }

                AppendCounts(
                    builder,
                    textFile.textContent ?? string.Empty,
                    file.GetFileName(),
                    true,
                    countLines,
                    countWords,
                    countBytes
                );
            }

            return ShellCommandResult.Ok(builder.ToString());
        }

        private static void AppendCounts(
            StringBuilder builder,
            string text,
            string label,
            bool includeLabel,
            bool countLines,
            bool countWords,
            bool countBytes
        ) {
            int lineCount = CountLines(text);
            int wordCount = CountWords(text);
            int byteCount = Encoding.UTF8.GetByteCount(text ?? string.Empty);

            bool firstField = true;

            if (countLines) {
                builder.Append(Programtilities.PadLeft(lineCount.ToString(), 8));
                firstField = false;
            }

            if (countWords) {
                if (!firstField) {
                    builder.Append(' ');
                }

                builder.Append(Programtilities.PadLeft(wordCount.ToString(), 8));
                firstField = false;
            }

            if (countBytes) {
                if (!firstField) {
                    builder.Append(' ');
                }

                builder.Append(Programtilities.PadLeft(byteCount.ToString(), 8));
            }

            if (includeLabel) {
                builder.Append(' ');
                builder.Append(label);
            }
        }

        private static int CountLines(string text) {
            if (string.IsNullOrEmpty(text)) {
                return 0;
            }

            int lines = 0;

            for (int i = 0; i < text.Length; i++) {
                if (text[i] == '\n') {
                    lines++;
                }
            }

            if (text.Length > 0 && text[text.Length - 1] != '\n') {
                lines++;
            }

            return lines;
        }

        private static int CountWords(string text) {
            int words = 0;
            bool inWord = false;

            for (int i = 0; i < text.Length; i++) {
                if (char.IsWhiteSpace(text[i])) {
                    inWord = false;
                    continue;
                }

                if (inWord) {
                    continue;
                }

                inWord = true;
                words++;
            }

            return words;
        }
    }
}
