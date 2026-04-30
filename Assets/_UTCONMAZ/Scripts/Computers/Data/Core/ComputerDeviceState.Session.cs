using System;

namespace Utconmaz.Computers {
    public sealed partial class ComputerDeviceState {
        [NonSerialized] private SessionState activeSession;

        public bool HasActiveSession => activeSession != null && activeSession.Active;

        public SessionState ActiveSession => activeSession;

        public void SetActiveSession(SessionState session) {
            activeSession = session ?? throw new ArgumentNullException(nameof(session));
        }

        public SessionState GetActiveSession() {
            return activeSession;
        }

        public void ClearActiveSession() {
            activeSession = null;
        }
    }
}
