using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class SpooferDaemon {
        private readonly Dictionary<int, SpooferAttachment> attachments = new();

        public SpooferAttachment AttachToAuthenticator(AuthenticatorProcessState authenticator) {
            if (authenticator == null) {
                throw new ArgumentNullException(nameof(authenticator),
                    "Cannot attach to a null authenticator process.");
            }

            if (attachments.TryGetValue(authenticator.Pid, out var existing)) {
                return existing;
            }

            var attachment = new SpooferAttachment(authenticator);
            attachments.Add(authenticator.Pid, attachment);
            return attachment;
        }

        public sealed class SpooferAttachment {
            private const int PasswordAcceptedOffset = 0x40;
            private const int GrantSessionOffset = 0x41;
            private const int GrantedUserSlotOffset = 0x50;
            private readonly AuthenticatorProcessState authenticator;

            public SpooferAttachment(AuthenticatorProcessState authenticator) {
                this.authenticator = authenticator ?? throw new ArgumentNullException(nameof(authenticator));
            }

            public int ProcessId => authenticator.Pid;

            public string CreateHexDump() {
                var buffer = new byte[128];

                buffer[PasswordAcceptedOffset] = authenticator.PasswordAccepted ? (byte)0x01 : (byte)0x00;
                buffer[GrantSessionOffset] = authenticator.GrantSession ? (byte)0x01 : (byte)0x00;
                buffer[GrantedUserSlotOffset] = EncodeGrantedUserSlot(authenticator.GrantedUserName);

                return FormatHexDump(buffer);
            }

            public void PatchByte(int offset, byte value) {
                switch (offset) {
                    case PasswordAcceptedOffset:
                        authenticator.PatchPasswordAccepted(value != 0);
                        return;

                    case GrantSessionOffset:
                        authenticator.PatchGrantSession(value != 0);
                        return;

                    case GrantedUserSlotOffset:
                        authenticator.ForceGrantSession(DecodeGrantedUserSlot(value));
                        return;

                    default:
                        throw new InvalidOperationException(
                            "Spoofer attachment does not recognize patch offset 0x" + offset.ToString("X2") + "."
                        );
                }
            }

            private static byte EncodeGrantedUserSlot(string userName) {
                var normalized = UserAccountState.NormalizePrincipal(userName);

                return normalized switch {
                    "root" => 0x01,
                    "supervisor" => 0x02,
                    "alice" => 0x03,
                    "eve" => 0x04,
                    _ => 0x00
                };
            }

            private static string DecodeGrantedUserSlot(byte value) {
                return value switch {
                    0x01 => "root",
                    0x02 => "supervisor",
                    0x03 => "alice",
                    0x04 => "eve",
                    _ => "root"
                };
            }

            private static string FormatHexDump(byte[] bytes) {
                var builder = new StringBuilder();

                for (var i = 0; i < bytes.Length; i += 16) {
                    builder.Append(i.ToString("X4"));
                    builder.Append(": ");

                    for (var j = 0; j < 16; j++) {
                        var index = i + j;
                        if (index >= bytes.Length) {
                            builder.Append("   ");
                            continue;
                        }

                        builder.Append(bytes[index].ToString("X2"));
                        builder.Append(' ');
                    }

                    builder.Append('\n');
                }

                return builder.ToString().TrimEnd();
            }
        }
    }
}