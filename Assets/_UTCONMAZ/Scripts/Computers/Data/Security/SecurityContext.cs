using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    [Flags]
    public enum SecurityCapability {
        None = 0,
        BypassReadPermissions = 1 << 0,
        BypassWritePermissions = 1 << 1,
        BypassExecutePermissions = 1 << 2,
        BypassDeletePermissions = 1 << 3,
        BypassEncryption = 1 << 4,
        ImpersonateUser = 1 << 5,
        ElevatePrivileges = 1 << 6
    }

    public enum SessionOrigin {
        Local,
        Remote
    }

    public sealed class SecurityContext {
        private readonly HashSet<string> groups = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> unlockedKeyIds = new(StringComparer.OrdinalIgnoreCase);

        public SecurityContext(
            UserAccountState authenticatedUser,
            IEnumerable<string> groups,
            SessionOrigin origin,
            bool elevated,
            SecurityCapability capabilities
        ) {
            if (authenticatedUser == null) {
                throw new ArgumentNullException(nameof(authenticatedUser), "Authenticated user cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(authenticatedUser.UserName)) {
                throw new ArgumentException("Authenticated user username cannot be null or empty.",
                    nameof(authenticatedUser));
            }

            AuthenticatedUser = authenticatedUser;
            EffectiveUser = authenticatedUser;
            Origin = origin;
            Elevated = elevated;
            Capabilities = capabilities;

            if (groups != null) {
                foreach (var group in groups) {
                    if (string.IsNullOrWhiteSpace(group)) {
                        continue;
                    }

                    this.groups.Add(UserAccountState.NormalizePrincipal(group));
                }
            }
        }

        public UserAccountState AuthenticatedUser { get; }
        public UserAccountState EffectiveUser { get; private set; }
        public string AuthenticatedUserName => AuthenticatedUser != null ? AuthenticatedUser.UserName : string.Empty;
        public string EffectiveUserName => EffectiveUser != null ? EffectiveUser.UserName : string.Empty;
        public SessionOrigin Origin { get; }
        public bool Elevated { get; private set; }
        public SecurityCapability Capabilities { get; private set; }
        public IReadOnlyCollection<string> Groups => groups;
        public IReadOnlyCollection<string> UnlockedKeyIds => unlockedKeyIds;

        public bool IsRemote => Origin == SessionOrigin.Remote;
        public bool IsSpoofed => !ReferenceEquals(AuthenticatedUser, EffectiveUser);
        public bool IsRoot => EffectiveUser != null && EffectiveUser.IsRoot;

        public bool CanSudo => IsRoot || IsInGroup(UserAccountState.SudoersGroupName) ||
                               HasCapability(SecurityCapability.ElevatePrivileges);

        public void AddCapability(SecurityCapability capability) {
            Capabilities |= capability;
        }

        public void SetElevated(bool elevated) {
            Elevated = elevated;
        }

        public void SetEffectiveUser(UserAccountState user) {
            if (user == null) {
                throw new ArgumentNullException(nameof(user), "Effective user cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(user.UserName)) {
                throw new ArgumentException("Effective user username cannot be null or empty.", nameof(user));
            }

            if (!HasCapability(SecurityCapability.ImpersonateUser)) {
                throw new InvalidOperationException(
                    "Security context cannot impersonate another user without the ImpersonateUser capability."
                );
            }

            EffectiveUser = user;
        }

        public void UnlockKey(string keyId) {
            if (string.IsNullOrWhiteSpace(keyId)) {
                throw new ArgumentException("Key ID cannot be null or empty.", nameof(keyId));
            }

            unlockedKeyIds.Add(keyId.Trim());
        }

        public bool HasUnlockedKey(string keyId) {
            if (string.IsNullOrWhiteSpace(keyId)) {
                return false;
            }

            return unlockedKeyIds.Contains(keyId.Trim());
        }

        public bool HasCapability(SecurityCapability capability) {
            return (Capabilities & capability) == capability;
        }

        public bool IsInGroup(string group) {
            if (string.IsNullOrWhiteSpace(group)) {
                return false;
            }

            return groups.Contains(UserAccountState.NormalizePrincipal(group));
        }
    }
}
