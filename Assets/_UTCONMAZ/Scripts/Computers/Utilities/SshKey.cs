using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class SshKey {
        private const string KeyType = "ssh-ed25519";

        public static void EnsureUserSshDirectory(StorageDeviceState device, UserAccountState user) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "SSH key setup requires a storage device.");
            }

            if (user == null) {
                throw new ArgumentNullException(nameof(user), "SSH key setup requires a user.");
            }

            if (string.IsNullOrWhiteSpace(user.Id)) {
                throw new InvalidOperationException("SSH key setup requires a user with a valid account ID.");
            }

            if (string.IsNullOrWhiteSpace(user.UserName)) {
                throw new InvalidOperationException("SSH key setup requires a user with a valid user name.");
            }

            var homePath = "/home/" + user.UserName;
            var sshPath = homePath + "/.ssh";

            if (device.GetDirectory(homePath) == null) {
                var homeDirectory = device.CreateDirectory("/home", user.UserName, user.Id);
                if (homeDirectory == null) {
                    throw new InvalidOperationException("Failed to create user home directory '" + homePath + "'.");
                }
            }

            if (device.GetDirectory(sshPath) == null) {
                var sshDirectory = device.CreateDirectory(
                    homePath,
                    ".ssh",
                    user.Id,
                    StorageEntryPermissions.FromOctalString("700")
                );

                if (sshDirectory == null) {
                    throw new InvalidOperationException("Failed to create SSH directory '" + sshPath + "'.");
                }
            }
        }

        public static void EnsureDefaultKeyPair(StorageDeviceState device, UserAccountState user) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "SSH key generation requires a storage device.");
            }

            if (user == null) {
                throw new ArgumentNullException(nameof(user), "SSH key generation requires a user.");
            }

            EnsureUserSshDirectory(device, user);

            var sshPath = "/home/" + user.UserName + "/.ssh";
            var privateKeyPath = sshPath + "/id_ed25519";
            var publicKeyPath = sshPath + "/id_ed25519.pub";
            var authorizedKeysPath = sshPath + "/authorized_keys";

            var existingPrivateKey = device.GetFile(privateKeyPath);
            var existingPublicKey = device.GetFile(publicKeyPath);

            if (existingPrivateKey != null && existingPublicKey != null) {
                EnsureAuthorizedKeyContainsPublicKey(device, user, authorizedKeysPath, ReadText(existingPublicKey));
                return;
            }

            var keyPair = GenerateKeyPair(user);

            if (existingPrivateKey == null) {
                CreateTextFile(
                    device,
                    sshPath,
                    "id_ed25519",
                    keyPair.PrivateKeyText,
                    user.Id,
                    StorageEntryPermissions.FromOctalString("600")
                );
            }

            if (existingPublicKey == null) {
                CreateTextFile(
                    device,
                    sshPath,
                    "id_ed25519.pub",
                    keyPair.PublicKeyText,
                    user.Id,
                    StorageEntryPermissions.FromOctalString("644")
                );
            }

            EnsureAuthorizedKeyContainsPublicKey(device, user, authorizedKeysPath, keyPair.PublicKeyText);
        }

        public static bool TryAuthorizeTrustedUser(StorageDeviceState device, UserAccountState localUser,
            UserAccount trustedUser) {
            if (device == null) {
                throw new ArgumentNullException(nameof(device), "SSH trust install requires a storage device.");
            }

            if (localUser == null) {
                throw new ArgumentNullException(nameof(localUser), "SSH trust install requires a local user.");
            }

            if (trustedUser == null) {
                throw new ArgumentNullException(nameof(trustedUser), "SSH trust install requires a trusted user.");
            }

            if (!TryReadDefaultPublicKey(device, trustedUser, out var publicKeyText)) {
                return false;
            }

            EnsureUserSshDirectory(device, localUser);
            EnsureAuthorizedKeyContainsPublicKey(
                device,
                localUser,
                "/home/" + localUser.UserName + "/.ssh/authorized_keys",
                publicKeyText
            );

            return true;
        }

        public static bool TryFindDefaultPrivateKey(StorageDeviceState device, UserAccountState user,
            out FileEntryState file) {
            file = null;

            if (device == null || user == null) {
                return false;
            }

            file = device.GetFile("/home/" + user.UserName + "/.ssh/id_ed25519");
            return file != null;
        }

        public static bool TryFindAuthorizedKeys(StorageDeviceState device, UserAccountState user,
            out FileEntryState file) {
            file = null;

            if (device == null || user == null) {
                return false;
            }

            file = device.GetFile("/home/" + user.UserName + "/.ssh/authorized_keys");
            return file != null;
        }

        public static bool TryReadPrivateKey(FileEntryState file, out ParsedPrivateKey key) {
            key = default;

            if (file == null || file.File is not TextFile textFile) {
                return false;
            }

            var text = textFile.textContent ?? string.Empty;
            var type = ReadField(text, "type");
            var publicKey = ReadField(text, "public");
            var privateKey = ReadField(text, "private");
            var comment = ReadField(text, "comment");
            var fingerprint = ReadField(text, "fingerprint");

            if (string.IsNullOrWhiteSpace(type) ||
                string.IsNullOrWhiteSpace(publicKey) ||
                string.IsNullOrWhiteSpace(privateKey)) {
                return false;
            }

            key = new ParsedPrivateKey(type, publicKey, privateKey, comment, fingerprint);
            return true;
        }

        public static bool PublicKeyExistsInAuthorizedKeys(string authorizedKeysText, string publicKeyText) {
            var normalizedAuthorizedKeys = NormalizeLineEndings(authorizedKeysText);
            var normalizedPublicKey = NormalizeLineEndings(publicKeyText).Trim();

            if (string.IsNullOrWhiteSpace(normalizedPublicKey)) {
                return false;
            }

            var lines = normalizedAuthorizedKeys.Split('\n');
            for (var i = 0; i < lines.Length; i++) {
                if (string.Equals(lines[i].Trim(), normalizedPublicKey, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        public static string GetPublicKeyLineFromPrivateKey(ParsedPrivateKey privateKey) {
            return privateKey.Type + " " + privateKey.PublicKey + " " + privateKey.Comment;
        }

        private static bool TryReadDefaultPublicKey(StorageDeviceState device, UserAccount user,
            out string publicKeyText) {
            publicKeyText = string.Empty;

            if (device == null || user == null || string.IsNullOrWhiteSpace(user.username)) {
                return false;
            }

            var publicKeyFile = device.GetFile("/home/" + user.username + "/.ssh/id_ed25519.pub");
            if (publicKeyFile == null || publicKeyFile.File is not TextFile textFile) {
                return false;
            }

            publicKeyText = (textFile.textContent ?? string.Empty).Trim();
            return !string.IsNullOrWhiteSpace(publicKeyText);
        }

        private static GeneratedSshKeyPair GenerateKeyPair(UserAccountState user) {
            var comment = user.Account != null && !string.IsNullOrWhiteSpace(user.Account.sshKeyComment)
                ? user.Account.sshKeyComment.Trim()
                : user.UserName + "@generated";

            var privateBytes = new byte[32];
            using (var randomNumberGenerator = RandomNumberGenerator.Create()) {
                randomNumberGenerator.GetBytes(privateBytes);
            }

            var publicBytes = ComputeSha256(privateBytes);

            var privateBlob = Convert.ToBase64String(privateBytes);
            var publicBlob = Convert.ToBase64String(publicBytes);
            var fingerprint = BuildFingerprint(publicBytes);
            var publicKeyLine = KeyType + " " + publicBlob + " " + comment;

            var privateKeyText = new StringBuilder();
            privateKeyText.Append("type=").Append(KeyType).Append('\n');
            privateKeyText.Append("comment=").Append(comment).Append('\n');
            privateKeyText.Append("public=").Append(publicBlob).Append('\n');
            privateKeyText.Append("private=").Append(privateBlob).Append('\n');
            privateKeyText.Append("fingerprint=").Append(fingerprint);

            return new GeneratedSshKeyPair(privateKeyText.ToString(), publicKeyLine);
        }

        private static void EnsureAuthorizedKeyContainsPublicKey(
            StorageDeviceState device,
            UserAccountState user,
            string authorizedKeysPath,
            string publicKeyText
        ) {
            var authorizedKeysFile = device.GetFile(authorizedKeysPath);
            if (authorizedKeysFile == null) {
                CreateTextFile(
                    device,
                    "/home/" + user.UserName + "/.ssh",
                    "authorized_keys",
                    publicKeyText.Trim(),
                    user.Id,
                    StorageEntryPermissions.FromOctalString("600")
                );
                return;
            }

            if (authorizedKeysFile.File is not TextFile textFile) {
                throw new InvalidOperationException("'" + authorizedKeysPath + "' exists but is not a text file.");
            }

            var existingText = textFile.textContent ?? string.Empty;
            if (PublicKeyExistsInAuthorizedKeys(existingText, publicKeyText)) {
                return;
            }

            textFile.textContent = string.IsNullOrWhiteSpace(existingText)
                ? publicKeyText.Trim()
                : NormalizeLineEndings(existingText).TrimEnd() + "\n" + publicKeyText.Trim();

            textFile.size = Encoding.UTF8.GetByteCount(textFile.textContent);
        }

        private static FileEntryState CreateTextFile(
            StorageDeviceState device,
            string directoryPath,
            string fileName,
            string text,
            string ownerAccountId,
            StorageEntryPermissions permissions
        ) {
            var textFile = ScriptableObject.CreateInstance<TextFile>();
            textFile.name = fileName;
            textFile.textContent = text ?? string.Empty;
            textFile.size = Encoding.UTF8.GetByteCount(textFile.textContent);
            textFile.hideFlags = HideFlags.HideAndDontSave;

            var created = device.CreateFile(directoryPath, textFile, fileName, ownerAccountId, permissions);
            if (created == null) {
                throw new InvalidOperationException("Failed to create file '" +
                                                    ComputerPath.Combine(directoryPath, fileName) + "'.");
            }

            return created;
        }

        private static string ReadText(FileEntryState file) {
            if (file == null || file.File is not TextFile textFile) {
                return string.Empty;
            }

            return textFile.textContent ?? string.Empty;
        }

        private static string ReadField(string text, string key) {
            var normalized = NormalizeLineEndings(text);
            var lines = normalized.Split('\n');

            for (var i = 0; i < lines.Length; i++) {
                var line = lines[i];
                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0) {
                    continue;
                }

                var fieldKey = line.Substring(0, separatorIndex).Trim();
                if (!string.Equals(fieldKey, key, StringComparison.Ordinal)) {
                    continue;
                }

                return line.Substring(separatorIndex + 1);
            }

            return string.Empty;
        }

        private static string NormalizeLineEndings(string text) {
            return (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        }

        private static string BuildFingerprint(byte[] publicBytes) {
            var hash = ComputeSha256(publicBytes);
            return "SHA256:" + Convert.ToBase64String(hash);
        }

        private static byte[] ComputeSha256(byte[] data) {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            using (var sha256 = SHA256.Create()) {
                return sha256.ComputeHash(data);
            }
        }

        public readonly struct ParsedPrivateKey {
            public ParsedPrivateKey(string type, string publicKey, string privateKey, string comment,
                string fingerprint) {
                Type = type ?? string.Empty;
                PublicKey = publicKey ?? string.Empty;
                PrivateKey = privateKey ?? string.Empty;
                Comment = comment ?? string.Empty;
                Fingerprint = fingerprint ?? string.Empty;
            }

            public string Type { get; }
            public string PublicKey { get; }
            public string PrivateKey { get; }
            public string Comment { get; }
            public string Fingerprint { get; }
        }

        private readonly struct GeneratedSshKeyPair {
            public GeneratedSshKeyPair(string privateKeyText, string publicKeyText) {
                PrivateKeyText = privateKeyText ?? string.Empty;
                PublicKeyText = publicKeyText ?? string.Empty;
            }

            public string PrivateKeyText { get; }
            public string PublicKeyText { get; }
        }
    }
}
