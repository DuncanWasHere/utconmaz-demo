using System;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class CliSoundPlayerProgramInstance : ProgramInstance {
        public CliSoundPlayerProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SoundPlayerCommandLineAdapter();
        }

        private sealed class SoundPlayerCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "play";
            public string HelpText => "play <file.snd>";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                if (instance is not CliSoundPlayerProgramInstance soundPlayer) {
                    throw new InvalidOperationException(
                        "Sound player command adapter requires a CliSoundPlayerProgramInstance."
                    );
                }

                if (context.Arguments.Length == 0) {
                    return ShellCommandResult.Error("play: missing sound file operand");
                }

                if (!soundPlayer.RuntimeContext.HasHostComputer) {
                    return ShellCommandResult.Error("play: no host computer is available on this runtime context");
                }

                string path = context.Shell.ResolvePath(context.Arguments[0]);
                StorageDeviceState device = context.ComputerDevice.GetPrimaryStorageDeviceOrThrow();
                FileEntryState fileEntry = device.GetFile(path);

                if (fileEntry == null) {
                    return ShellCommandResult.Error("play: no such file: " + path);
                }

                if (!fileEntry.CanRead(
                        context.Shell.SecurityContext.EffectiveUser?.Id,
                        context.Shell.SecurityContext.IsRoot || context.Shell.SecurityContext.Elevated,
                        context.Shell.SecurityContext.IsInGroup
                    )) {
                    return ShellCommandResult.Error("play: permission denied: " + path);
                }

                if (fileEntry.File is not SoundFile soundFile) {
                    return ShellCommandResult.Error("play: unsupported file type: " + fileEntry.GetFileName());
                }

                if (soundFile.clip == null) {
                    return ShellCommandResult.Error(
                        "play: sound file has no AudioClip assigned: " + fileEntry.GetFileName()
                    );
                }

                return ShellCommandResult.Ok(
                    new SoundPlayerTerminalProgram(
                        soundPlayer.RuntimeContext,
                        soundFile.clip,
                        fileEntry.GetFileName()
                    )
                );
            }
        }

        private sealed class SoundPlayerTerminalProgram : ITerminalProgram, IStoppableTerminalProgram {
            private readonly ProgramRuntimeContext runtimeContext;
            private readonly AudioClip clip;
            private readonly string fileName;
            private readonly string ownerId;

            private AudioSource runtimeAudioSource;
            private bool started;
            private bool stopped;

            public SoundPlayerTerminalProgram(
                ProgramRuntimeContext runtimeContext,
                AudioClip clip,
                string fileName
            ) {
                this.runtimeContext = runtimeContext ?? throw new ArgumentNullException(nameof(runtimeContext));
                this.clip = clip ?? throw new ArgumentNullException(nameof(clip));
                this.fileName = fileName ?? string.Empty;

                string runtimeOwnerId = runtimeContext.HasSourceProcessId
                    ? "process:" + runtimeContext.SourceProcessId
                    : "runtime";

                ownerId = runtimeOwnerId + ":sound-player";
            }

            public void Start() {
                runtimeContext.HostComputer.StopRuntimeAudio(ownerId);
                runtimeAudioSource = runtimeContext.HostComputer.PlayRuntimeAudio(clip, ownerId, false, 1f, 1f);

                started = true;
                stopped = false;
            }

            public void Stop() {
                runtimeContext.HostComputer.StopRuntimeAudio(ownerId);
                runtimeAudioSource = null;
                stopped = true;
            }

            public void Update(float deltaTime) { }

            public bool IsFinished {
                get {
                    if (!started || stopped) {
                        return true;
                    }

                    if (runtimeAudioSource == null) {
                        return true;
                    }

                    if (runtimeAudioSource.loop) {
                        return false;
                    }

                    if (runtimeAudioSource.isPlaying) {
                        return false;
                    }

                    return true;
                }
            }

            public string GetFrame() {
                float currentTime = 0f;

                if (runtimeAudioSource != null && runtimeAudioSource.clip == clip) {
                    currentTime = Mathf.Clamp(runtimeAudioSource.time, 0f, clip.length);
                } else if (IsFinished) {
                    currentTime = clip.length;
                }

                float duration = Mathf.Max(clip.length, 0.001f);
                float progress = Mathf.Clamp01(currentTime / duration);

                const int barWidth = 28;
                int filled = Mathf.Clamp(Mathf.RoundToInt(progress * barWidth), 0, barWidth);

                StringBuilder builder = new StringBuilder();

                builder.Append("PLAYING: ");
                builder.Append(fileName);
                builder.AppendLine();

                builder.Append('[');
                for (int i = 0; i < barWidth; i++) {
                    builder.Append(i < filled ? '=' : ' ');
                }

                builder.Append(']');
                builder.Append(' ');
                builder.Append(FormatTime(currentTime));
                builder.Append(" / ");
                builder.Append(FormatTime(duration));
                builder.AppendLine();

                builder.Append("Ctrl+C to stop");

                return builder.ToString();
            }

            private static string FormatTime(float seconds) {
                int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
                int minutes = totalSeconds / 60;
                int remainingSeconds = totalSeconds % 60;
                return minutes.ToString("00") + ":" + remainingSeconds.ToString("00");
            }
        }
    }
}
