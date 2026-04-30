using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/User Account")]
    public sealed class UserAccount : ScriptableObject {
        [Tooltip("Username shown on the login screen for this account.")]
        public string username;

        [Tooltip("Password required to sign into this account. Leave empty for an unlocked profile.")]
        public string password;

        [Tooltip("Optional portrait shown for this account.")]
        public Texture2D icon;

        [Tooltip("Whether this account can be selected on login screens.")]
        public bool allowInteractiveLogin = true;

        [Tooltip("Whether this account is allowed to log in remotely over the network.")]
        public bool allowRemoteLogin = true;

        [Tooltip("Whether this account should be treated as the root account.")]
        public bool root;

        [Tooltip("Groups this account belongs to. Add sudoers to allow privilege escalation through sudo.")]
        public List<string> groups = new();

        [Tooltip("Whether this account should receive a default SSH keypair during world generation.")]
        public bool generateSshKeyPairByDefault;

        [Tooltip("Comment stored on generated SSH public keys.")]
        public string sshKeyComment = string.Empty;

        private void OnValidate() {
            if (string.IsNullOrWhiteSpace(username)) {
                username = name;
            }
        }
    }
}