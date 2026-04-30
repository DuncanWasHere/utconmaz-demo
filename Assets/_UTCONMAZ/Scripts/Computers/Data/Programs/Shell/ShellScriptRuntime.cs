using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public static class ShellScriptRuntime {
        public static string ExtractBody(string scriptText) {
            var text = (scriptText ?? string.Empty).Replace("\r\n", "\n");

            if (!text.StartsWith("#!")) {
                return text;
            }

            var firstNewline = text.IndexOf('\n');
            if (firstNewline < 0) {
                return string.Empty;
            }

            var headerLine = text.Substring(0, firstNewline).Trim();

            if (!headerLine.StartsWith("#!snail", StringComparison.OrdinalIgnoreCase) &&
                !headerLine.StartsWith("#!snl", StringComparison.OrdinalIgnoreCase)) {
                throw new InvalidOperationException("Unsupported script header '" + headerLine + "'.");
            }

            return text.Substring(firstNewline + 1);
        }

        public static Dictionary<string, string> BuildArgumentVariables(string[] args) {
            var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var values = args ?? Array.Empty<string>();
            variables["#"] = values.Length.ToString();

            for (var i = 0; i < values.Length; i++) {
                variables[(i + 1).ToString()] = values[i] ?? string.Empty;
            }

            return variables;
        }
    }
}