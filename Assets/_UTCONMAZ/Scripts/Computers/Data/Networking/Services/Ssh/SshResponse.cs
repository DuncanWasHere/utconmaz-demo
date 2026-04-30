using System;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class SshResponse {
        public SshResponse(bool success, int exitCode, string output, string prompt) {
            Success = success;
            ExitCode = exitCode;
            Output = output ?? string.Empty;
            Prompt = prompt ?? string.Empty;
        }

        public bool Success { get; }
        public int ExitCode { get; }
        public string Output { get; }
        public string Prompt { get; }

        public string Serialize() {
            var builder = new StringBuilder();
            builder.Append("success=").Append(Success ? "1" : "0").Append('\n');
            builder.Append("exitCode=").Append(ExitCode).Append('\n');
            builder.Append("prompt=").Append(Prompt).Append('\n');
            builder.Append('\n');
            builder.Append(Output);
            return builder.ToString();
        }

        public static SshResponse Deserialize(string payload) {
            if (payload == null) {
                throw new ArgumentNullException(nameof(payload));
            }

            var normalized = payload.Replace("\r\n", "\n");
            var sections = normalized.Split(new[] { "\n\n" }, 2, StringSplitOptions.None);
            var headerBlock = sections.Length > 0 ? sections[0] : string.Empty;
            var output = sections.Length > 1 ? sections[1] : string.Empty;

            var success = false;
            var exitCode = 1;
            var prompt = string.Empty;

            var lines = headerBlock.Split('\n');
            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i];
                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0) {
                    continue;
                }

                var key = line.Substring(0, separatorIndex).Trim();
                var value = line.Substring(separatorIndex + 1);

                switch (key) {
                    case "success":
                        success = string.Equals(value, "1", StringComparison.Ordinal);
                        break;
                    case "exitCode":
                        int.TryParse(value, out exitCode);
                        break;
                    case "prompt":
                        prompt = value;
                        break;
                }
            }

            return new SshResponse(success, exitCode, output, prompt);
        }
    }
}