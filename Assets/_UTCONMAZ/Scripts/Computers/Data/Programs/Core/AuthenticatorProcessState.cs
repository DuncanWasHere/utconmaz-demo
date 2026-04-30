using System;
using UnityEngine;

namespace Utconmaz.Computers {
    [Serializable]
    public sealed class AuthenticatorProcessState {
        [SerializeField] private int pid;
        [SerializeField] private string targetNodeId;
        [SerializeField] private SessionOrigin origin;
        [SerializeField] private string enteredUserName;
        [SerializeField] private string enteredPasswordToken;
        [SerializeField] private bool passwordAccepted;
        [SerializeField] private bool grantSession;
        [SerializeField] private string grantedUserName;
        [SerializeField] private bool completed;
        [SerializeField] private string failureReason;

        public AuthenticatorProcessState(int pid, string targetNodeId, SessionOrigin origin) {
            if (pid <= 0) {
                throw new ArgumentOutOfRangeException(nameof(pid), "Authenticator PID must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(targetNodeId)) {
                throw new ArgumentException("Target node ID cannot be null or empty.", nameof(targetNodeId));
            }

            this.pid = pid;
            this.targetNodeId = targetNodeId;
            this.origin = origin;
            enteredUserName = string.Empty;
            enteredPasswordToken = string.Empty;
            grantedUserName = string.Empty;
            failureReason = string.Empty;
        }

        public int Pid => pid;
        public string TargetNodeId => targetNodeId;
        public SessionOrigin Origin => origin;
        public string EnteredUserName => enteredUserName;
        public string EnteredPasswordToken => enteredPasswordToken;
        public bool PasswordAccepted => passwordAccepted;
        public bool GrantSession => grantSession;
        public string GrantedUserName => grantedUserName;
        public bool Completed => completed;
        public string FailureReason => failureReason;

        public void SubmitCredentials(string userName, string passwordToken) {
            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            enteredUserName = UserAccountState.NormalizePrincipal(userName);
            enteredPasswordToken = passwordToken ?? string.Empty;
            passwordAccepted = false;
            grantSession = false;
            grantedUserName = string.Empty;
            failureReason = string.Empty;
        }

        public void Evaluate(ComputerDeviceState localDeviceState, NetworkNodeState node) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState),
                    "Authenticator target computer device cannot be null.");
            }

            if (node == null) {
                throw new ArgumentNullException(nameof(node), "Authenticator target node cannot be null.");
            }

            if (!string.Equals(node.Id, targetNodeId, StringComparison.Ordinal)) {
                throw new InvalidOperationException(
                    "Authenticator process was asked to evaluate against node '" + node.Id +
                    "', but it targets '" + targetNodeId + "'."
                );
            }

            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            try {
                var account =
                    localDeviceState.Security.VerifyCredentials(enteredUserName, enteredPasswordToken, origin);
                passwordAccepted = true;
                grantedUserName = account.UserName;
                grantSession = true;
            } catch (Exception exception) {
                passwordAccepted = false;
                grantSession = false;
                grantedUserName = string.Empty;
                failureReason = exception.Message;
            }
        }

        public SessionState FinalizeAuthentication(ComputerDeviceState localDeviceState) {
            if (localDeviceState == null) {
                throw new ArgumentNullException(nameof(localDeviceState),
                    "Authenticator target computer device cannot be null.");
            }

            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            completed = true;

            if (!grantSession || string.IsNullOrWhiteSpace(grantedUserName)) {
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(failureReason) ? "Authentication was rejected." : failureReason
                );
            }

            return localDeviceState.Security.CreateSessionForUserName(grantedUserName, origin, pid);
        }

        public void ForceGrantSession(string grantedUserName) {
            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            this.grantedUserName = UserAccountState.NormalizePrincipal(grantedUserName);
            passwordAccepted = true;
            grantSession = true;
            failureReason = string.Empty;
        }

        public void PatchPasswordAccepted(bool accepted) {
            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            passwordAccepted = accepted;
            if (!accepted && grantSession) {
                grantSession = false;
            }
        }

        public void PatchGrantSession(bool granted) {
            if (completed) {
                throw new InvalidOperationException("Authenticator process has already completed.");
            }

            grantSession = granted;
        }
    }
}