using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class CutBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "cut";
        public string HelpText => "cut (-b LIST | -c LIST | -f LIST) [-d DELIM] [-s] [FILE]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            var byteMode = false;
            var charMode = false;
            var fieldMode = false;
            var suppressLinesWithoutDelimiter = false;
            var delimiter = "\t";
            string listSpec = null;
            var argumentIndex = 0;

            while (argumentIndex < context.Arguments.Length) {
                var argument = context.Arguments[argumentIndex];

                if (argument == "--") {
                    argumentIndex++;
                    break;
                }

                if (!argument.StartsWith("-") || argument == "-") {
                    break;
                }

                if (argument == "-b" || argument == "-c" || argument == "-f" || argument == "-d") {
                    if (argumentIndex + 1 >= context.Arguments.Length) {
                        return Programtilities.Error(Name, "option requires an argument -- '" + argument + "'");
                    }

                    var optionValue = context.Arguments[++argumentIndex];

                    switch (argument) {
                        case "-b":
                            byteMode = true;
                            listSpec = optionValue;
                            break;
                        case "-c":
                            charMode = true;
                            listSpec = optionValue;
                            break;
                        case "-f":
                            fieldMode = true;
                            listSpec = optionValue;
                            break;
                        case "-d":
                            delimiter = optionValue;
                            break;
                    }

                    argumentIndex++;
                    continue;
                }

                if (argument == "-s") {
                    suppressLinesWithoutDelimiter = true;
                    argumentIndex++;
                    continue;
                }

                return Programtilities.Error(Name, "invalid option -- '" + argument + "'");
            }

            var selectedModes = (byteMode ? 1 : 0) + (charMode ? 1 : 0) + (fieldMode ? 1 : 0);
            if (selectedModes != 1 || string.IsNullOrWhiteSpace(listSpec)) {
                return Programtilities.UsageError(Name,
                    "cut (-b LIST | -c LIST | -f LIST) [-d DELIM] [-s] [FILE]...");
            }

            List<Range> ranges;
            try {
                ranges = ParseRanges(listSpec);
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message);
            }

            var sourceTexts = new List<string>();

            if (argumentIndex >= context.Arguments.Length) {
                sourceTexts.Add(stdinText ?? string.Empty);
            } else {
                for (var i = argumentIndex; i < context.Arguments.Length; i++) {
                    var fileArgument = context.Arguments[i];

                    if (fileArgument == "-") {
                        sourceTexts.Add(stdinText ?? string.Empty);
                        continue;
                    }

                    try {
                        sourceTexts.Add(Programtilities.ReadAllText(context.Shell, fileArgument));
                    } catch (Exception exception) {
                        return Programtilities.Error(Name, exception.Message);
                    }
                }
            }

            var output = new StringBuilder();

            for (var sourceIndex = 0; sourceIndex < sourceTexts.Count; sourceIndex++) {
                var lines = (sourceTexts[sourceIndex] ?? string.Empty).Replace("\r\n", "\n").Split('\n');

                for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++) {
                    var line = lines[lineIndex];
                    var resultLine = fieldMode
                        ? CutFields(line, ranges, delimiter, suppressLinesWithoutDelimiter)
                        : CutCharacters(line, ranges);

                    if (resultLine == null) {
                        continue;
                    }

                    if (output.Length > 0) {
                        output.Append('\n');
                    }

                    output.Append(resultLine);
                }
            }

            return ShellCommandResult.Ok(output.ToString());
        }

        private static string CutCharacters(string line, List<Range> ranges) {
            if (string.IsNullOrEmpty(line)) {
                return string.Empty;
            }

            var builder = new StringBuilder();

            for (var i = 0; i < line.Length; i++) {
                var oneBasedIndex = i + 1;
                if (IsSelected(oneBasedIndex, ranges)) {
                    builder.Append(line[i]);
                }
            }

            return builder.ToString();
        }

        private static string CutFields(string line, List<Range> ranges, string delimiter,
            bool suppressLinesWithoutDelimiter) {
            if (delimiter == null) {
                delimiter = "\t";
            }

            if (delimiter.Length == 0) {
                delimiter = "\t";
            }

            if (!line.Contains(delimiter, StringComparison.Ordinal)) {
                return suppressLinesWithoutDelimiter ? null : line;
            }

            var fields = line.Split(new[] { delimiter }, StringSplitOptions.None);
            var selected = new List<string>();

            for (var i = 0; i < fields.Length; i++) {
                var oneBasedIndex = i + 1;
                if (IsSelected(oneBasedIndex, ranges)) {
                    selected.Add(fields[i]);
                }
            }

            return string.Join(delimiter, selected);
        }

        private static bool IsSelected(int oneBasedIndex, List<Range> ranges) {
            for (var i = 0; i < ranges.Count; i++) {
                if (ranges[i].Contains(oneBasedIndex)) {
                    return true;
                }
            }

            return false;
        }

        private static List<Range> ParseRanges(string listSpec) {
            var ranges = new List<Range>();
            var parts = listSpec.Split(',');

            for (var i = 0; i < parts.Length; i++) {
                var part = parts[i].Trim();
                if (part.Length == 0) {
                    throw new InvalidOperationException("invalid byte/character/field list");
                }

                var dashIndex = part.IndexOf('-');
                if (dashIndex < 0) {
                    if (!int.TryParse(part, out var singleValue) || singleValue <= 0) {
                        throw new InvalidOperationException("invalid byte/character/field list");
                    }

                    ranges.Add(new Range(singleValue, singleValue));
                    continue;
                }

                var left = part.Substring(0, dashIndex).Trim();
                var right = part.Substring(dashIndex + 1).Trim();

                var start = 1;
                var end = int.MaxValue;

                if (left.Length > 0) {
                    if (!int.TryParse(left, out start) || start <= 0) {
                        throw new InvalidOperationException("invalid byte/character/field list");
                    }
                }

                if (right.Length > 0) {
                    if (!int.TryParse(right, out end) || end <= 0) {
                        throw new InvalidOperationException("invalid byte/character/field list");
                    }
                }

                if (end < start) {
                    throw new InvalidOperationException("invalid byte/character/field list");
                }

                ranges.Add(new Range(start, end));
            }

            return ranges;
        }

        private readonly struct Range {
            public Range(int start, int end) {
                Start = start;
                End = end;
            }

            public int Start { get; }
            public int End { get; }

            public bool Contains(int value) {
                return value >= Start && value <= End;
            }
        }
    }
}