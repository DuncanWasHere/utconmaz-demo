using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class CowsayProgramInstance : ProgramInstance {
        public CowsayProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new CowsayCommandLineAdapter();
        }

        private static string RenderCow(string message, string eyes, string tongue, int maxWidth) {
            var wrappedLines = WrapMessage(message, maxWidth);
            var bubbleWidth = 0;

            for (var i = 0; i < wrappedLines.Length; i++) {
                if (wrappedLines[i].Length > bubbleWidth) {
                    bubbleWidth = wrappedLines[i].Length;
                }
            }

            var builder = new StringBuilder();

            builder.Append(' ');
            builder.Append(' ');
            builder.Append('_', bubbleWidth + 2);
            builder.AppendLine();

            if (wrappedLines.Length == 1) {
                builder.Append("< ");
                builder.Append(wrappedLines[0].PadRight(bubbleWidth));
                builder.AppendLine(" >");
            } else {
                for (var i = 0; i < wrappedLines.Length; i++) {
                    char left;
                    char right;

                    if (i == 0) {
                        left = '/';
                        right = '\\';
                    } else if (i == wrappedLines.Length - 1) {
                        left = '\\';
                        right = '/';
                    } else {
                        left = '|';
                        right = '|';
                    }

                    builder.Append(left);
                    builder.Append(' ');
                    builder.Append(wrappedLines[i].PadRight(bubbleWidth));
                    builder.Append(' ');
                    builder.Append(right);
                    builder.AppendLine();
                }
            }

            builder.Append(' ');
            builder.Append(' ');
            builder.Append('-', bubbleWidth + 2);
            builder.AppendLine();
            builder.Append("        \\   ^__^").AppendLine();
            builder.Append("         \\  (").Append(NormalizeFacePart(eyes, "oo", 2)).Append(")\\_______").AppendLine();
            builder.Append("            (__)\\       )\\/\\").AppendLine();
            builder.Append("             ")
                .Append(NormalizeFacePart(tongue, "  ", 2))
                .Append(" ||----w |")
                .AppendLine();
            builder.Append("                ||     ||");

            return builder.ToString();
        }

        private static string[] WrapMessage(string message, int maxWidth) {
            var normalized = string.IsNullOrWhiteSpace(message) ? "Moo." : message.Trim();
            var width = Math.Max(8, maxWidth);

            var lines = new List<string>();
            var rawLines = normalized.Replace("\r\n", "\n").Split('\n');

            for (var i = 0; i < rawLines.Length; i++) {
                var rawLine = rawLines[i];

                if (rawLine.Length == 0) {
                    lines.Add(string.Empty);
                    continue;
                }

                var words = rawLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var current = new StringBuilder();

                for (var j = 0; j < words.Length; j++) {
                    var word = words[j];

                    if (current.Length == 0) {
                        if (word.Length <= width) {
                            current.Append(word);
                            continue;
                        }

                        var offset = 0;
                        while (offset < word.Length) {
                            var take = Math.Min(width, word.Length - offset);
                            lines.Add(word.Substring(offset, take));
                            offset += take;
                        }

                        continue;
                    }

                    if (current.Length + 1 + word.Length <= width) {
                        current.Append(' ');
                        current.Append(word);
                        continue;
                    }

                    lines.Add(current.ToString());
                    current.Clear();

                    if (word.Length <= width) {
                        current.Append(word);
                        continue;
                    }

                    var splitOffset = 0;
                    while (splitOffset < word.Length) {
                        var take = Math.Min(width, word.Length - splitOffset);
                        var chunk = word.Substring(splitOffset, take);
                        splitOffset += take;

                        if (splitOffset < word.Length) {
                            lines.Add(chunk);
                        } else {
                            current.Append(chunk);
                        }
                    }
                }

                if (current.Length > 0) {
                    lines.Add(current.ToString());
                }
            }

            if (lines.Count == 0) {
                lines.Add("Moo.");
            }

            return lines.ToArray();
        }

        private static string NormalizeFacePart(string value, string fallback, int width) {
            var text = string.IsNullOrEmpty(value) ? fallback : value;

            if (text.Length == width) {
                return text;
            }

            if (text.Length > width) {
                return text.Substring(0, width);
            }

            return text.PadRight(width);
        }

        private sealed class CowsayCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "cowsay";
            public string HelpText => "cowsay [-e eyes] [-T tongue] [-W width] [message ...]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not CowsayProgramInstance) {
                    throw new InvalidOperationException("Cowsay command adapter requires a CowsayProgramInstance.");
                }

                var eyes = "oo";
                var tongue = "  ";
                var width = 40;
                var messageParts = new List<string>();

                for (var i = 0; i < context.Arguments.Length; i++) {
                    var arg = context.Arguments[i];

                    if (string.Equals(arg, "-e", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("cowsay: missing value for -e");
                        }

                        eyes = context.Arguments[++i];
                        continue;
                    }

                    if (string.Equals(arg, "-T", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("cowsay: missing value for -T");
                        }

                        tongue = context.Arguments[++i];
                        continue;
                    }

                    if (string.Equals(arg, "-W", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("cowsay: missing value for -W");
                        }

                        if (!int.TryParse(context.Arguments[++i], out width)) {
                            return ShellCommandResult.Error("cowsay: invalid width");
                        }

                        width = Math.Max(8, width);
                        continue;
                    }

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "cowsay [-e eyes] [-T tongue] [-W width] [message ...]\n" +
                            "  -e  Set cow eye characters.\n" +
                            "  -T  Set cow tongue characters.\n" +
                            "  -W  Set message wrap width."
                        );
                    }

                    messageParts.Add(arg);
                }

                var message = messageParts.Count == 0
                    ? "Moo."
                    : string.Join(" ", messageParts);

                return ShellCommandResult.Ok(RenderCow(message, eyes, tongue, width));
            }
        }
    }
}