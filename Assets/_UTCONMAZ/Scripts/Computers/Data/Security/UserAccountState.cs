using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class UserAccountState {
        public const string SudoersGroupName = "sudoers";

        [SerializeField] private string id;
        [SerializeField] private UserAccount account;
        [SerializeField] private string userName;
        [SerializeField] private string passwordToken;
        [SerializeField] private bool isRoot;
        [SerializeField] private bool disabled;
        [SerializeField] private bool allowInteractiveLogin = true;
        [SerializeField] private bool remoteLoginAllowed = true;
        [SerializeField] private List<string> groups = new();

        public UserAccountState(
            string computerDeviceId,
            UserAccount account,
            bool disabled,
            bool administrator,
            bool remoteLoginAllowed,
            IEnumerable<string> groups
        ) {
            if (string.IsNullOrWhiteSpace(computerDeviceId)) {
                throw new ArgumentException("Computer device ID cannot be null or empty.", nameof(computerDeviceId));
            }

            if (account == null) {
                throw new ArgumentNullException(nameof(account), "User account cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(account.username)) {
                throw new ArgumentException("User account username cannot be null or empty.", nameof(account));
            }

            id = BuildAccountId(computerDeviceId, account.username);
            this.account = account;
            userName = NormalizePrincipal(account.username);
            passwordToken = account.password ?? string.Empty;
            isRoot = account.root;
            this.disabled = disabled;
            allowInteractiveLogin = account.allowInteractiveLogin;
            this.remoteLoginAllowed = remoteLoginAllowed;

            AddGroups(account.groups);

            if (groups != null) {
                AddGroups(groups);
            }

            if (administrator || isRoot) {
                AddGroup(SudoersGroupName);
            }
        }

        public UserAccountState(
            string accountId,
            string userName,
            string passwordToken,
            bool isRoot,
            bool disabled,
            bool allowInteractiveLogin,
            bool remoteLoginAllowed,
            IEnumerable<string> groups
        ) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                throw new ArgumentException("Account ID cannot be null or empty.", nameof(accountId));
            }

            if (string.IsNullOrWhiteSpace(userName)) {
                throw new ArgumentException("User name cannot be null or empty.", nameof(userName));
            }

            id = accountId.Trim();
            this.userName = NormalizePrincipal(userName);
            this.passwordToken = passwordToken ?? string.Empty;
            this.isRoot = isRoot;
            this.disabled = disabled;
            this.allowInteractiveLogin = allowInteractiveLogin;
            this.remoteLoginAllowed = remoteLoginAllowed;

            AddGroups(groups);

            if (isRoot) {
                AddGroup(SudoersGroupName);
                AddGroup("root");
            }
        }

        public string Id => id ?? string.Empty;
        public UserAccount Account => account;
        public string UserName => userName ?? string.Empty;
        public string PasswordToken => passwordToken ?? string.Empty;
        public bool Disabled => disabled;
        public bool Administrator => IsRoot || IsMemberOf(SudoersGroupName);
        public bool AllowInteractiveLogin => allowInteractiveLogin;
        public bool RemoteLoginAllowed => remoteLoginAllowed;
        public IReadOnlyList<string> Groups => groups;
        public bool IsRoot => isRoot;

        public string username => UserName;
        public string password => PasswordToken;
        public bool root => IsRoot;
        public bool allowInteractiveLoginValue => AllowInteractiveLogin;
        public bool allowRemoteLogin => RemoteLoginAllowed;

        public static UserAccountState CreateBuiltInRootAccount(string computerDeviceId, string passwordToken = "") {
            return new UserAccountState(
                BuildAccountId(computerDeviceId, "root"),
                "root",
                passwordToken,
                true,
                false,
                false,
                true,
                new[] { SudoersGroupName, "root" }
            );
        }

        public static string BuildAccountId(string computerDeviceId, string userName) {
            if (string.IsNullOrWhiteSpace(computerDeviceId)) {
                throw new ArgumentException("Computer device ID cannot be null or empty.", nameof(computerDeviceId));
            }

            if (string.IsNullOrWhiteSpace(userName)) {
                throw new ArgumentException("User name cannot be null or empty.", nameof(userName));
            }

            return "account:" + computerDeviceId.Trim() + ":" + NormalizePrincipal(userName);
        }

        public bool VerifyPasswordToken(string passwordToken) {
            return string.Equals(PasswordToken, passwordToken ?? string.Empty, StringComparison.Ordinal);
        }

        public bool IsMemberOf(string group) {
            if (string.IsNullOrWhiteSpace(group)) {
                return false;
            }

            var normalized = NormalizePrincipal(group);

            for (var i = 0; i < groups.Count; i++) {
                if (string.Equals(groups[i], normalized, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        public static string NormalizePrincipal(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return string.Empty;
            }

            return value.Trim().ToLowerInvariant();
        }

        public UserAccount CreateRuntimeUserAsset() {
            if (account != null) {
                return account;
            }

            var runtimeUser = ScriptableObject.CreateInstance<UserAccount>();
            runtimeUser.name = UserName;
            runtimeUser.username = UserName;
            runtimeUser.password = PasswordToken;
            runtimeUser.root = IsRoot;
            runtimeUser.allowInteractiveLogin = AllowInteractiveLogin;
            runtimeUser.allowRemoteLogin = RemoteLoginAllowed;
            runtimeUser.hideFlags = HideFlags.HideAndDontSave;

            for (var i = 0; i < groups.Count; i++) {
                runtimeUser.groups.Add(groups[i]);
            }

            account = runtimeUser;
            return account;
        }

        private void AddGroups(IEnumerable<string> sourceGroups) {
            if (sourceGroups == null) {
                return;
            }

            foreach (var group in sourceGroups) {
                AddGroup(group);
            }
        }

        private void AddGroup(string group) {
            if (string.IsNullOrWhiteSpace(group)) {
                return;
            }

            var normalized = NormalizePrincipal(group);
            if (!groups.Contains(normalized, StringComparer.Ordinal)) {
                groups.Add(normalized);
            }
        }
    }

    internal static class PrincipalListExtensions {
        public static bool Contains(this List<string> principals, string value, StringComparer comparer) {
            for (var i = 0; i < principals.Count; i++) {
                if (comparer.Equals(principals[i], value)) {
                    return true;
                }
            }

            return false;
        }
    }
}