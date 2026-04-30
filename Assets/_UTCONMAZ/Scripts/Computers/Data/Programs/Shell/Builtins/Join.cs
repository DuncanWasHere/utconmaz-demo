using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class JoinBuiltin : IShellBuiltin {
        public string Name => "join";
        public string HelpText => "join FILE1 FILE2";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "join FILE1 FILE2");
            }

            string leftText;
            string rightText;

            try {
                leftText = Programtilities.ReadAllText(context.Shell, context.Arguments[0]);
                rightText = Programtilities.ReadAllText(context.Shell, context.Arguments[1]);
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message);
            }

            var leftLines = leftText.Replace("\r\n", "\n").Split('\n');
            var rightLines = rightText.Replace("\r\n", "\n").Split('\n');

            var rightLookup = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);

            for (var i = 0; i < rightLines.Length; i++) {
                var parts = SplitFields(rightLines[i]);
                if (parts.Length == 0) {
                    continue;
                }

                if (!rightLookup.TryGetValue(parts[0], out var bucket)) {
                    bucket = new List<string[]>();
                    rightLookup.Add(parts[0], bucket);
                }

                bucket.Add(parts);
            }

            var output = new List<string>();

            for (var i = 0; i < leftLines.Length; i++) {
                var leftParts = SplitFields(leftLines[i]);
                if (leftParts.Length == 0) {
                    continue;
                }

                if (!rightLookup.TryGetValue(leftParts[0], out var matches)) {
                    continue;
                }

                for (var matchIndex = 0; matchIndex < matches.Count; matchIndex++) {
                    var rightParts = matches[matchIndex];
                    var fields = new List<string> { leftParts[0] };

                    for (var leftFieldIndex = 1; leftFieldIndex < leftParts.Length; leftFieldIndex++) {
                        fields.Add(leftParts[leftFieldIndex]);
                    }

                    for (var rightFieldIndex = 1; rightFieldIndex < rightParts.Length; rightFieldIndex++) {
                        fields.Add(rightParts[rightFieldIndex]);
                    }

                    output.Add(string.Join(" ", fields));
                }
            }

            return ShellCommandResult.Ok(string.Join("\n", output));
        }

        private static string[] SplitFields(string line) {
            return (line ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}