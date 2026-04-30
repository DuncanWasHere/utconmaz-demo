using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class SecurityState {
        [SerializeField] private List<UserAccountState> accounts = new();
        [SerializeField] private SessionTableState sessions = new();

        public IReadOnlyList<UserAccountState> Accounts => accounts;
        public SessionTableState Sessions => sessions;

        public void AddAccount(UserAccountState account) {
            if (account == null) {
                throw new ArgumentNullException(nameof(account), "Cannot add a null account.");
            }

            if (string.IsNullOrWhiteSpace(account.Id)) {
                throw new InvalidOperationException("Cannot add an account state with a null or empty account ID.");
            }

            if (string.IsNullOrWhiteSpace(account.UserName)) {
                throw new InvalidOperationException("Cannot add an account state with a null or empty user name.");
            }

            if (TryGetAccountById(account.Id, out _)) {
                throw new InvalidOperationException("An account with ID '" + account.Id +
                                                    "' already exists on this device.");
            }

            if (TryGetAccount(account.UserName, out _)) {
                throw new InvalidOperationException("An account named '" + account.UserName +
                                                    "' already exists on this device.");
            }

            accounts.Add(account);
        }

        public UserAccountState EnsureBuiltInRootAccount(string computerDeviceId, string passwordToken = "") {
            if (string.IsNullOrWhiteSpace(computerDeviceId)) {
                throw new ArgumentException("Computer device ID cannot be null or empty.", nameof(computerDeviceId));
            }

            if (TryGetAccount("root", out var existingRoot)) {
                return existingRoot;
            }

            var rootAccount = UserAccountState.CreateBuiltInRootAccount(computerDeviceId, passwordToken);
            AddAccount(rootAccount);
            return rootAccount;
        }

        public bool TryGetAccount(string userName, out UserAccountState account) {
            if (string.IsNullOrWhiteSpace(userName)) {
                account = null;
                return false;
            }

            var normalized = UserAccountState.NormalizePrincipal(userName);

            for (var i = 0; i < accounts.Count; i++) {
                if (string.Equals(accounts[i].UserName, normalized, StringComparison.Ordinal)) {
                    account = accounts[i];
                    return true;
                }
            }

            account = null;
            return false;
        }

        public bool TryGetAccountById(string accountId, out UserAccountState account) {
            if (string.IsNullOrWhiteSpace(accountId)) {
                account = null;
                return false;
            }

            var normalized = accountId.Trim();

            for (var i = 0; i < accounts.Count; i++) {
                if (string.Equals(accounts[i].Id, normalized, StringComparison.Ordinal)) {
                    account = accounts[i];
                    return true;
                }
            }

            account = null;
            return false;
        }

        public UserAccountState VerifyCredentials(
            string userName,
            string passwordToken,
            SessionOrigin origin
        ) {
            if (!TryGetAccount(userName, out var account)) {
                throw new InvalidOperationException("Authentication failed. Unknown user '" + userName + "'.");
            }

            if (account.Disabled) {
                throw new InvalidOperationException("Authentication failed. Account '" + account.UserName +
                                                    "' is disabled.");
            }

            if (!account.AllowInteractiveLogin) {
                throw new InvalidOperationException("Authentication failed. Account '" + account.UserName +
                                                    "' cannot be used for interactive login.");
            }

            if (origin == SessionOrigin.Remote && !account.RemoteLoginAllowed) {
                throw new InvalidOperationException(
                    "Authentication failed. Account '" + account.UserName + "' is not allowed to log in remotely."
                );
            }

            if (!account.VerifyPasswordToken(passwordToken)) {
                throw new InvalidOperationException("Authentication failed. Invalid password token for '" +
                                                    account.UserName + "'.");
            }

            return account;
        }

        public SessionState CreateSessionForAccount(
            UserAccountState account,
            SessionOrigin origin,
            int createdByProcessId
        ) {
            if (account == null) {
                throw new ArgumentNullException(nameof(account), "Cannot create a session for a null account.");
            }

            var elevated = account.IsRoot;

            return sessions.CreateSession(
                account,
                account.Groups,
                origin,
                elevated,
                createdByProcessId
            );
        }

        public SessionState CreateSessionForUserName(
            string userName,
            SessionOrigin origin,
            int createdByProcessId
        ) {
            if (!TryGetAccount(userName, out var account)) {
                throw new InvalidOperationException("Cannot create session. Unknown user '" + userName + "'.");
            }

            if (account.Disabled) {
                throw new InvalidOperationException("Cannot create session. Account '" + account.UserName +
                                                    "' is disabled.");
            }

            return CreateSessionForAccount(account, origin, createdByProcessId);
        }

        public SecurityContext Authenticate(
            string sourceNodeId,
            string userName,
            string passwordToken,
            SessionOrigin origin
        ) {
            var account = VerifyCredentials(userName, passwordToken, origin);

            var capabilities = SecurityCapability.None;
            if (account.Administrator) {
                capabilities |= SecurityCapability.ElevatePrivileges;
            }

            return new SecurityContext(
                account,
                account.Groups,
                origin,
                account.IsRoot,
                capabilities
            );
        }
    }
}
