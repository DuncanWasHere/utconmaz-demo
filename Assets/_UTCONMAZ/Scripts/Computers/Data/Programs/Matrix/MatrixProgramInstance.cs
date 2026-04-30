using System;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Utconmaz.Computers {
    public sealed class MatrixProgramInstance : ProgramInstance {
        public MatrixProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new MatrixCommandLineAdapter();
        }

        private sealed class MatrixCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "matrix";
            public string HelpText => "matrix [-w columns] [-h rows] [-s speed]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                var width = 64;
                var height = 20;
                var speed = 0.045f;

                for (var i = 0; i < context.Arguments.Length; i++) {
                    var arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "matrix [-w columns] [-h rows] [-s speed]\n" +
                            "  -w  Column count.\n" +
                            "  -h  Row count.\n" +
                            "  -s  Seconds per frame."
                        );
                    }

                    if (string.Equals(arg, "-w", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("matrix: missing value for -w");
                        }

                        if (!int.TryParse(context.Arguments[++i], out width)) {
                            return ShellCommandResult.Error("matrix: invalid width");
                        }

                        if (width < 8) {
                            return ShellCommandResult.Error("matrix: width must be at least 8");
                        }

                        continue;
                    }

                    if (string.Equals(arg, "-h", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("matrix: missing value for -h");
                        }

                        if (!int.TryParse(context.Arguments[++i], out height)) {
                            return ShellCommandResult.Error("matrix: invalid height");
                        }

                        if (height < 4) {
                            return ShellCommandResult.Error("matrix: height must be at least 4");
                        }

                        continue;
                    }

                    if (string.Equals(arg, "-s", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("matrix: missing value for -s");
                        }

                        if (!float.TryParse(context.Arguments[++i], out speed)) {
                            return ShellCommandResult.Error("matrix: invalid speed");
                        }

                        if (speed <= 0f) {
                            return ShellCommandResult.Error("matrix: speed must be greater than zero");
                        }

                        continue;
                    }

                    return ShellCommandResult.Error("matrix: invalid option '" + arg + "'");
                }

                return ShellCommandResult.Ok(new MatrixTerminalProgram(width, height, speed));
            }
        }

        private sealed class MatrixTerminalProgram : ITerminalProgram, IInteractiveTerminalProgram,
            IRichTextTerminalProgram {
            private static readonly char[] CharacterPool = (
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ" +
                "abcdefghijklmnopqrstuvwxyz" +
                "@#$%^&*+-=_<>[]{}()/\\|;:,.?"
            ).ToCharArray();

            private readonly char[,] cells;
            private readonly int height;

            private readonly int[] streamHeads;
            private readonly int[] streamLengths;
            private readonly int[] streamSpeeds;
            private readonly int[] streamTimers;

            private readonly int width;
            private bool allBrightCharacters;
            private bool asynchronousScroll;
            private string brightColor = "#aaffaa";

            private string dimColor = "#00aa00";
            private float frameDuration;

            private float frameTimer;

            private bool randomBrightCharacters;

            public MatrixTerminalProgram(int width, int height, float frameDuration) {
                this.width = width;
                this.height = height;
                this.frameDuration = frameDuration;

                streamHeads = new int[width];
                streamLengths = new int[width];
                streamSpeeds = new int[width];
                streamTimers = new int[width];
                cells = new char[height, width];

                InitializeStreams();
                ClearCells();
            }

            public void OnKeyDown(KeyCode keyCode, bool ctrl, bool shift, bool alt) {
                if (ctrl || alt) {
                    return;
                }

                if (keyCode == KeyCode.Q) {
                    IsFinished = true;
                    return;
                }

                if (keyCode == KeyCode.A && !shift) {
                    asynchronousScroll = !asynchronousScroll;
                    return;
                }

                if (keyCode == KeyCode.B) {
                    if (shift) {
                        allBrightCharacters = true;
                        randomBrightCharacters = false;
                    } else {
                        randomBrightCharacters = !randomBrightCharacters;
                        allBrightCharacters = false;
                    }

                    return;
                }

                if (keyCode == KeyCode.N && !shift) {
                    randomBrightCharacters = false;
                    allBrightCharacters = false;
                    return;
                }

                if (shift) {
                    switch (keyCode) {
                        case KeyCode.Alpha1:
                        case KeyCode.Exclaim:
                            SetColors("#aa0000", "#ff5555");
                            return;
                        case KeyCode.Alpha2:
                        case KeyCode.At:
                            SetColors("#00aa00", "#aaffaa");
                            return;
                        case KeyCode.Alpha3:
                        case KeyCode.Hash:
                            SetColors("#aaaa00", "#ffff55");
                            return;
                        case KeyCode.Alpha4:
                        case KeyCode.Dollar:
                            SetColors("#0044aa", "#66aaff");
                            return;
                        case KeyCode.Alpha5:
                        case KeyCode.Percent:
                            SetColors("#aa00aa", "#ff66ff");
                            return;
                        case KeyCode.Alpha6:
                        case KeyCode.Caret:
                            SetColors("#00aaaa", "#66ffff");
                            return;
                        case KeyCode.Alpha7:
                        case KeyCode.Ampersand:
                            SetColors("#aaaaaa", "#ffffff");
                            return;
                        case KeyCode.Alpha0:
                        case KeyCode.RightParen:
                            SetColors("#111111", "#666666");
                            return;
                    }
                }

                if (keyCode >= KeyCode.Alpha0 && keyCode <= KeyCode.Alpha9) {
                    var value = keyCode - KeyCode.Alpha0;
                    frameDuration = Mathf.Lerp(0.005f, 0.12f, value / 9f);
                }
            }

            public string GetRichTextFrame() {
                var builder = new StringBuilder();

                for (var y = 0; y < height; y++) {
                    for (var x = 0; x < width; x++) {
                        var c = cells[y, x];

                        if (c == ' ') {
                            builder.Append(' ');
                            continue;
                        }

                        var isHead = y == streamHeads[x];
                        var isBright = isHead;

                        if (allBrightCharacters) {
                            isBright = true;
                        } else if (randomBrightCharacters && Random.value < 0.08f) {
                            isBright = true;
                        }

                        var color = isBright ? brightColor : dimColor;

                        builder.Append("<color=");
                        builder.Append(color);
                        builder.Append(">");
                        builder.Append(c);
                        builder.Append("</color>");
                    }

                    builder.Append('\n');
                }

                builder.Append("<color=#888888>");
                builder.Append(
                    "a async | b random bright | B all bright | n normal | 0-9 speed | !@#$%^&) colors | q quit");
                builder.Append("</color>");

                return builder.ToString();
            }

            public bool IsFinished { get; private set; }

            public void Start() {
                frameTimer = 0f;
            }

            public void Update(float deltaTime) {
                frameTimer += deltaTime;

                if (frameTimer < frameDuration) {
                    return;
                }

                frameTimer = 0f;
                AdvanceFrame();
            }

            public string GetFrame() {
                var builder = new StringBuilder(height * (width + 1));

                for (var y = 0; y < height; y++) {
                    for (var x = 0; x < width; x++) {
                        var c = cells[y, x];
                        builder.Append(c == '\0' ? ' ' : c);
                    }

                    if (y < height - 1) {
                        builder.Append('\n');
                    }
                }

                return builder.ToString();
            }

            private void SetColors(string dim, string bright) {
                dimColor = dim;
                brightColor = bright;
            }

            private void InitializeStreams() {
                for (var x = 0; x < width; x++) {
                    streamHeads[x] = Random.Range(-height, 0);
                    streamLengths[x] = Random.Range(4, Mathf.Max(5, height / 2));
                    streamSpeeds[x] = Random.Range(1, 4);
                    streamTimers[x] = 0;
                }
            }

            private void ClearCells() {
                for (var y = 0; y < height; y++) {
                    for (var x = 0; x < width; x++) {
                        cells[y, x] = ' ';
                    }
                }
            }

            private void AdvanceFrame() {
                FadeCells();

                for (var x = 0; x < width; x++) {
                    if (asynchronousScroll) {
                        streamTimers[x]++;

                        if (streamTimers[x] < streamSpeeds[x]) {
                            continue;
                        }

                        streamTimers[x] = 0;
                    }

                    streamHeads[x]++;

                    if (streamHeads[x] - streamLengths[x] > height) {
                        streamHeads[x] = Random.Range(-height, 0);
                        streamLengths[x] = Random.Range(4, Mathf.Max(5, height / 2));
                        streamSpeeds[x] = Random.Range(1, 4);
                    }

                    for (var trail = 0; trail < streamLengths[x]; trail++) {
                        var y = streamHeads[x] - trail;

                        if (y < 0 || y >= height) {
                            continue;
                        }

                        cells[y, x] = GetRandomCharacter();
                    }
                }

                AddNoise();
            }

            private void FadeCells() {
                for (var y = 0; y < height; y++) {
                    for (var x = 0; x < width; x++) {
                        if (cells[y, x] == ' ') {
                            continue;
                        }

                        if (Random.value < 0.14f) {
                            cells[y, x] = ' ';
                            continue;
                        }

                        if (Random.value < 0.18f) {
                            cells[y, x] = GetRandomCharacter();
                        }
                    }
                }
            }

            private void AddNoise() {
                var noiseCount = Mathf.Max(1, width / 12);

                for (var i = 0; i < noiseCount; i++) {
                    var x = Random.Range(0, width);
                    var y = Random.Range(0, height);

                    if (Random.value < 0.5f) {
                        cells[y, x] = GetRandomCharacter();
                    }
                }
            }

            private static char GetRandomCharacter() {
                var index = Random.Range(0, CharacterPool.Length);
                return CharacterPool[index];
            }
        }
    }
}