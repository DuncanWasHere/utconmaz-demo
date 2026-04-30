using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public sealed class PingProgramInstance : ProgramInstance {
        private PingClient pingClient;

        public PingProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public PingClient PingClient {
            get {
                if (pingClient == null) {
                    throw new InvalidOperationException("Ping has not been started.");
                }

                return pingClient;
            }
        }

        public override void Start() {
            if (pingClient != null) {
                return;
            }

            pingClient = new PingClient(RuntimeContext);
        }

        public override void Stop() {
            pingClient = null;
        }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new PingCommandLineAdapter();
        }

        private sealed class PingCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "ping";
            public string HelpText => "ping <host|ip>";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not PingProgramInstance ping) {
                    throw new InvalidOperationException("Ping command adapter requires a PingProgramInstance.");
                }

                if (context.Arguments.Length == 0) {
                    return ShellCommandResult.Error("ping requires a host or IP");
                }

                ping.Start();

                string target = context.Arguments[0];
                return ShellCommandResult.Ok(new PingTerminalProgram(ping.PingClient, target));
            }
        }

        private sealed class PingTerminalProgram : ITerminalProgram {
            private readonly float intervalSeconds = 1f;
            private readonly PingClient pingClient;
            private readonly List<string> successfulRoutes = new();
            private readonly string target;

            private readonly StringBuilder transcript = new();
            private string displayTarget;
            private bool resolveAttempted;
            private IpAddress resolvedIp;
            private int sequence;
            private bool started;
            private bool targetResolved;

            private float timer;

            public PingTerminalProgram(PingClient pingClient, string target) {
                this.pingClient = pingClient ?? throw new ArgumentNullException(nameof(pingClient));
                this.target = target ?? throw new ArgumentNullException(nameof(target));
            }

            public bool IsFinished => false;

            public void Start() {
                if (started) {
                    return;
                }

                started = true;
                timer = 0f;
                sequence = 0;

                ResolveTarget();

                if (!targetResolved) {
                    return;
                }

                transcript.Append("PING ");
                transcript.Append(displayTarget);
                transcript.AppendLine();
                PerformPing();
            }

            public void Update(float deltaTime) {
                if (!targetResolved) {
                    return;
                }

                timer += deltaTime;
                if (timer < intervalSeconds) {
                    return;
                }

                timer = 0f;
                PerformPing();
            }

            public string GetFrame() {
                return transcript.ToString().TrimEnd();
            }

            private void ResolveTarget() {
                if (resolveAttempted) {
                    return;
                }

                resolveAttempted = true;

                if (IpAddress.TryParse(target, out IpAddress ipAddress)) {
                    resolvedIp = ipAddress;
                    displayTarget = ipAddress.ToString();
                    targetResolved = true;
                    return;
                }

                PingResult firstResult = pingClient.PingHost(target);
                if (!firstResult.Success) {
                    transcript.Append(firstResult.Message);
                    targetResolved = false;
                    return;
                }

                if (!TryExtractResolvedIp(firstResult.Message, out resolvedIp)) {
                    transcript.Append(firstResult.Message);
                    targetResolved = false;
                    return;
                }

                displayTarget = target + " (" + resolvedIp + ")";
                targetResolved = true;
            }

            private void PerformPing() {
                PingResult result = pingClient.PingIp(resolvedIp);

                if (transcript.Length > 0) {
                    transcript.AppendLine();
                }

                if (result.Success) {
                    transcript.Append("icmp_seq=");
                    transcript.Append(sequence);
                    transcript.Append(" reply from ");
                    transcript.Append(resolvedIp);

                    if (!string.IsNullOrWhiteSpace(result.Message)) {
                        transcript.Append(" ");
                        transcript.Append(result.Message);
                    }

                    if (result.Hops.Count > 0) {
                        transcript.Append(" route=");
                        AppendRoute(transcript, result.Hops);

                        string routeText = BuildRouteString(result.Hops);
                        if (successfulRoutes.Count == 0 || !string.Equals(successfulRoutes[successfulRoutes.Count - 1],
                                routeText, StringComparison.Ordinal)) {
                            successfulRoutes.Add(routeText);
                        }
                    }
                } else {
                    transcript.Append("icmp_seq=");
                    transcript.Append(sequence);
                    transcript.Append(" error: ");
                    transcript.Append(result.Message);

                    if (result.Hops.Count > 0) {
                        transcript.Append(" route=");
                        AppendRoute(transcript, result.Hops);
                    }
                }

                sequence++;
            }

            private static void AppendRoute(StringBuilder builder, IReadOnlyList<string> hops) {
                for (int i = 0; i < hops.Count; i++) {
                    if (i > 0) {
                        builder.Append("->");
                    }

                    builder.Append(hops[i]);
                }
            }

            private static string BuildRouteString(IReadOnlyList<string> hops) {
                StringBuilder builder = new StringBuilder();

                for (int i = 0; i < hops.Count; i++) {
                    if (i > 0) {
                        builder.Append("->");
                    }

                    builder.Append(hops[i]);
                }

                return builder.ToString();
            }

            private static bool TryExtractResolvedIp(string message, out IpAddress ipAddress) {
                ipAddress = default;

                if (string.IsNullOrWhiteSpace(message)) {
                    return false;
                }

                int openParenIndex = message.IndexOf('(');
                int closeParenIndex = message.IndexOf(')', openParenIndex + 1);

                if (openParenIndex >= 0 && closeParenIndex > openParenIndex) {
                    string candidate = message.Substring(openParenIndex + 1, closeParenIndex - openParenIndex - 1).Trim();
                    if (IpAddress.TryParse(candidate, out ipAddress)) {
                        return true;
                    }
                }

                string[] parts = message.Split(new[] { ' ', '\t', '\r', '\n', ',', ':', ';' },
                    StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++) {
                    if (IpAddress.TryParse(parts[i], out ipAddress)) {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
