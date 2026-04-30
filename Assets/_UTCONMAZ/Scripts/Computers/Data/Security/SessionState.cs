using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class SessionState {
        [SerializeField] private string sessionId;
        [SerializeField] private UserAccountState user;
        [SerializeField] private List<string> groups = new();
        [SerializeField] private SessionOrigin origin;
        [SerializeField] private bool elevated;
        [SerializeField] private int createdByProcessId;
        [SerializeField] private bool active = true;

        public SessionState(
            string sessionId,
            UserAccountState user,
            IEnumerable<string> groups,
            SessionOrigin origin,
            bool elevated,
            int createdByProcessId
        ) {
            if (string.IsNullOrWhiteSpace(sessionId)) {
                throw new ArgumentException("Session ID cannot be null or empty.", nameof(sessionId));
            }

            if (user == null) {
                throw new ArgumentNullException(nameof(user), "Session user cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(user.UserName)) {
                throw new ArgumentException("Session user username cannot be null or empty.", nameof(user));
            }

            this.sessionId = sessionId;
            this.user = user;
            this.origin = origin;
            this.elevated = elevated;
            this.createdByProcessId = createdByProcessId;

            if (groups != null) {
                foreach (var group in groups) {
                    if (string.IsNullOrWhiteSpace(group)) {
                        continue;
                    }

                    this.groups.Add(UserAccountState.NormalizePrincipal(group));
                }
            }
        }

        public string SessionId => sessionId;
        public UserAccountState User => user;
        public string UserName => user != null ? user.UserName : string.Empty;
        public IReadOnlyList<string> Groups => groups;
        public SessionOrigin Origin => origin;
        public bool Elevated => elevated;
        public int CreatedByProcessId => createdByProcessId;
        public bool Active => active;

        public void Close() {
            active = false;
        }

        public SecurityContext CreateSecurityContext() {
            var capabilities = SecurityCapability.None;

            if (elevated || IsInGroup(UserAccountState.SudoersGroupName)) {
                capabilities |= SecurityCapability.ElevatePrivileges;
            }

            return new SecurityContext(
                user,
                groups,
                origin,
                elevated,
                capabilities
            );
        }

        private bool IsInGroup(string group) {
            if (string.IsNullOrWhiteSpace(group)) {
                return false;
            }

            var normalized = UserAccountState.NormalizePrincipal(group);

            for (var i = 0; i < groups.Count; i++) {
                if (string.Equals(groups[i], normalized, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }
    }
}