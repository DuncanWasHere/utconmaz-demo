using System;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class SshRequest {
        public SshRequest(
            string userName,
            string passwordToken,
            string commandLine,
            string publicKeyText,
            string privateKeyFingerprint
        ) {
            UserName = userName ?? string.Empty;
            PasswordToken = passwordToken ?? string.Empty;
            CommandLine = commandLine ?? string.Empty;
            PublicKeyText = publicKeyText ?? string.Empty;
            PrivateKeyFingerprint = privateKeyFingerprint ?? string.Empty;
        }

        public string UserName { get; }
        public string PasswordToken { get; }
        public string CommandLine { get; }
        public string PublicKeyText { get; }
        public string PrivateKeyFingerprint { get; }

        public bool HasPublicKey => !string.IsNullOrWhiteSpace(PublicKeyText);
        public bool HasPassword => !string.IsNullOrWhiteSpace(PasswordToken);

        public string Serialize() {
            var builder = new StringBuilder();
            builder.Append("user=").Append(UserName).Append('\n');
            builder.Append("password=").Append(PasswordToken).Append('\n');
            builder.Append("command=").Append(CommandLine).Append('\n');
            builder.Append("publicKey=").Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(PublicKeyText)))
                .Append('\n');
            builder.Append("fingerprint=").Append(PrivateKeyFingerprint);
            return builder.ToString();
        }

        public static SshRequest Deserialize(string payload) {
            if (payload == null) {
                throw new ArgumentNullException(nameof(payload));
            }

            var userName = string.Empty;
            var passwordToken = string.Empty;
            var commandLine = string.Empty;
            var publicKeyText = string.Empty;
            var privateKeyFingerprint = string.Empty;

            var lines = payload.Replace("\r\n", "\n").Split('\n');
            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i];
                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0) {
                    continue;
                }

                var key = line.Substring(0, separatorIndex).Trim();
                var value = line.Substring(separatorIndex + 1);

                switch (key) {
                    case "user":
                        userName = value;
                        break;
                    case "password":
                        passwordToken = value;
                        break;
                    case "command":
                        commandLine = value;
                        break;
                    case "publicKey":
                        if (!string.IsNullOrWhiteSpace(value)) {
                            publicKeyText = Encoding.UTF8.GetString(Convert.FromBase64String(value));
                        }

                        break;
                    case "fingerprint":
                        privateKeyFingerprint = value;
                        break;
                }
            }

            return new SshRequest(userName, passwordToken, commandLine, publicKeyText, privateKeyFingerprint);
        }
    }
}