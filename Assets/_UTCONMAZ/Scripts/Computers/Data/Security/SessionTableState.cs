using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class SessionTableState {
        [SerializeField] private List<SessionState> sessions = new();

        public IReadOnlyList<SessionState> Sessions => sessions;

        public SessionState CreateSession(
            UserAccountState user,
            IEnumerable<string> groups,
            SessionOrigin origin,
            bool elevated,
            int createdByProcessId
        ) {
            if (user == null) {
                throw new ArgumentNullException(nameof(user), "Cannot create a session for a null user.");
            }

            var sessionId = ComputerId.NewId("session");
            var session = new SessionState(
                sessionId,
                user,
                groups,
                origin,
                elevated,
                createdByProcessId
            );

            sessions.Add(session);
            return session;
        }

        public SessionState GetSession(string sessionId) {
            if (string.IsNullOrWhiteSpace(sessionId)) {
                return null;
            }

            for (var i = 0; i < sessions.Count; i++) {
                if (string.Equals(sessions[i].SessionId, sessionId, StringComparison.Ordinal)) {
                    return sessions[i];
                }
            }

            return null;
        }

        public bool CloseSession(string sessionId) {
            var session = GetSession(sessionId);
            if (session == null) {
                return false;
            }

            session.Close();
            return true;
        }

        public void PruneClosedSessions() {
            for (var i = sessions.Count - 1; i >= 0; i--) {
                if (!sessions[i].Active) {
                    sessions.RemoveAt(i);
                }
            }
        }
    }
}
