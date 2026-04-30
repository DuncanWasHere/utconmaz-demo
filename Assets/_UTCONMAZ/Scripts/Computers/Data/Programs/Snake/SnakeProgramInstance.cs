using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Utconmaz.Computers {
    public sealed class SnakeProgramInstance : ProgramInstance {
        public SnakeProgramInstance(
            ProgramRuntimeContext context,
            InstalledProgramState installed,
            ProcessState process
        ) : base(context, installed, process) { }

        public override ICommandLineAdapter CreateCommandLineAdapter() {
            return new SnakeCommandLineAdapter();
        }

        private sealed class SnakeCommandLineAdapter : ICommandLineAdapter {
            public string CommandName => "snake";
            public string HelpText => "snake [-w columns] [-h rows] [-s seconds]";

            public ShellCommandResult Execute(ShellExecutionContext context, ProgramInstance instance) {
                var width = 24;
                var height = 14;
                var stepDuration = 0.14f;

                for (var i = 0; i < context.Arguments.Length; i++) {
                    var arg = context.Arguments[i];

                    if (string.Equals(arg, "--help", StringComparison.Ordinal)) {
                        return ShellCommandResult.Ok(
                            "snake [-w columns] [-h rows] [-s seconds]\n" +
                            "  -w  Board width.\n" +
                            "  -h  Board height.\n" +
                            "  -s  Seconds per movement step.\n" +
                            "Use arrow keys or WASD. Press R to restart after game over."
                        );
                    }

                    if (string.Equals(arg, "-w", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("snake: missing value for -w");
                        }

                        if (!int.TryParse(context.Arguments[++i], out width)) {
                            return ShellCommandResult.Error("snake: invalid width");
                        }

                        if (width < 8) {
                            return ShellCommandResult.Error("snake: width must be at least 8");
                        }

                        continue;
                    }

                    if (string.Equals(arg, "-h", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("snake: missing value for -h");
                        }

                        if (!int.TryParse(context.Arguments[++i], out height)) {
                            return ShellCommandResult.Error("snake: invalid height");
                        }

                        if (height < 6) {
                            return ShellCommandResult.Error("snake: height must be at least 6");
                        }

                        continue;
                    }

                    if (string.Equals(arg, "-s", StringComparison.Ordinal)) {
                        if (i + 1 >= context.Arguments.Length) {
                            return ShellCommandResult.Error("snake: missing value for -s");
                        }

                        if (!float.TryParse(context.Arguments[++i], out stepDuration)) {
                            return ShellCommandResult.Error("snake: invalid step duration");
                        }

                        if (stepDuration <= 0f) {
                            return ShellCommandResult.Error("snake: step duration must be greater than zero");
                        }

                        continue;
                    }

                    return ShellCommandResult.Error("snake: invalid option '" + arg + "'");
                }

                return ShellCommandResult.Ok(new SnakeTerminalProgram(width, height, stepDuration));
            }
        }

        private sealed class SnakeTerminalProgram : ITerminalProgram, IInteractiveTerminalProgram,
            IRichTextTerminalProgram {
            private const string BorderColor = "#c0c0c0";
            private const string SnakeHeadColor = "#66ff66";
            private const string SnakeBodyColor = "#00cc44";
            private const string FoodColor = "#ff5555";
            private const string HeaderColor = "#c0c0c0";
            private const string StatusColor = "#888888";
            private readonly int boardHeight;

            private readonly int boardWidth;

            private readonly List<Int2> snake = new();
            private readonly float stepDuration;

            private Direction direction;
            private Int2 food;
            private bool gameOver;
            private bool hasFood;
            private bool hasWon;
            private Direction nextDirection;
            private int score;
            private float timer;

            public SnakeTerminalProgram(int boardWidth, int boardHeight, float stepDuration) {
                this.boardWidth = boardWidth;
                this.boardHeight = boardHeight;
                this.stepDuration = stepDuration;
            }

            public void OnKeyDown(KeyCode keyCode, bool ctrl, bool shift, bool alt) {
                if (ctrl || alt) {
                    return;
                }

                if (gameOver) {
                    if (keyCode == KeyCode.R) {
                        ResetGame();
                    }

                    return;
                }

                if (keyCode == KeyCode.UpArrow || keyCode == KeyCode.W) {
                    QueueDirection(Direction.Up);
                    return;
                }

                if (keyCode == KeyCode.DownArrow || keyCode == KeyCode.S) {
                    QueueDirection(Direction.Down);
                    return;
                }

                if (keyCode == KeyCode.LeftArrow || keyCode == KeyCode.A) {
                    QueueDirection(Direction.Left);
                    return;
                }

                if (keyCode == KeyCode.RightArrow || keyCode == KeyCode.D) {
                    QueueDirection(Direction.Right);
                }
            }

            public string GetRichTextFrame() {
                var builder = new StringBuilder();

                builder.Append("<color=");
                builder.Append(HeaderColor);
                builder.Append(">SNAKE    SCORE: ");
                builder.Append(score);
                builder.AppendLine("</color>");

                builder.Append("<color=");
                builder.Append(StatusColor);
                builder.Append(">");

                if (gameOver) {
                    if (hasWon) {
                        builder.Append("YOU WIN - Press R to restart. Ctrl+C to quit.");
                    } else {
                        builder.Append("GAME OVER - Press R to restart. Ctrl+C to quit.");
                    }
                } else {
                    builder.Append("Arrow keys / WASD to move. Ctrl+C to quit.");
                }

                builder.AppendLine("</color>");

                builder.Append("<color=");
                builder.Append(BorderColor);
                builder.Append(">+");
                builder.Append('-', boardWidth);
                builder.AppendLine("+</color>");

                for (var y = 0; y < boardHeight; y++) {
                    builder.Append("<color=");
                    builder.Append(BorderColor);
                    builder.Append(">|</color>");

                    for (var x = 0; x < boardWidth; x++) {
                        AppendCell(builder, x, y);
                    }

                    builder.Append("<color=");
                    builder.Append(BorderColor);
                    builder.AppendLine(">|</color>");
                }

                builder.Append("<color=");
                builder.Append(BorderColor);
                builder.Append(">+");
                builder.Append('-', boardWidth);
                builder.Append("+</color>");

                return builder.ToString();
            }

            public bool IsFinished => false;

            public void Start() {
                ResetGame();
            }

            public void Update(float deltaTime) {
                if (gameOver) {
                    return;
                }

                timer += deltaTime;

                if (timer < stepDuration) {
                    return;
                }

                timer = 0f;
                direction = nextDirection;
                StepSnake();
            }

            public string GetFrame() {
                var builder = new StringBuilder();

                builder.Append("SNAKE");
                builder.Append("    SCORE: ");
                builder.Append(score);
                builder.AppendLine();

                if (gameOver) {
                    if (hasWon) {
                        builder.AppendLine("YOU WIN - Press R to restart. Ctrl+C to quit.");
                    } else {
                        builder.AppendLine("GAME OVER - Press R to restart. Ctrl+C to quit.");
                    }
                } else {
                    builder.AppendLine("Arrow keys / WASD to move. Ctrl+C to quit.");
                }

                builder.Append('+');
                builder.Append('-', boardWidth);
                builder.AppendLine("+");

                for (var y = 0; y < boardHeight; y++) {
                    builder.Append('|');

                    for (var x = 0; x < boardWidth; x++) {
                        builder.Append(GetCellCharacter(x, y));
                    }

                    builder.AppendLine("|");
                }

                builder.Append('+');
                builder.Append('-', boardWidth);
                builder.Append('+');

                return builder.ToString();
            }

            private void ResetGame() {
                snake.Clear();

                var centerX = boardWidth / 2;
                var centerY = boardHeight / 2;

                snake.Add(new Int2(centerX, centerY));
                snake.Add(new Int2(centerX - 1, centerY));
                snake.Add(new Int2(centerX - 2, centerY));

                direction = Direction.Right;
                nextDirection = Direction.Right;
                score = 0;
                timer = 0f;
                gameOver = false;
                hasWon = false;
                hasFood = false;

                SpawnFood();
            }

            private void QueueDirection(Direction requestedDirection) {
                if (IsOpposite(direction, requestedDirection) || IsOpposite(nextDirection, requestedDirection)) {
                    return;
                }

                nextDirection = requestedDirection;
            }

            private void StepSnake() {
                var head = snake[0];
                var nextHead = direction switch {
                    Direction.Up => new Int2(head.x, head.y - 1),
                    Direction.Down => new Int2(head.x, head.y + 1),
                    Direction.Left => new Int2(head.x - 1, head.y),
                    _ => new Int2(head.x + 1, head.y)
                };

                if (nextHead.x < 0 || nextHead.x >= boardWidth || nextHead.y < 0 || nextHead.y >= boardHeight) {
                    gameOver = true;
                    hasWon = false;
                    return;
                }

                var grows = hasFood && nextHead.x == food.x && nextHead.y == food.y;
                var collisionLength = grows ? snake.Count : snake.Count - 1;

                for (var i = 0; i < collisionLength; i++) {
                    if (snake[i].x == nextHead.x && snake[i].y == nextHead.y) {
                        gameOver = true;
                        hasWon = false;
                        return;
                    }
                }

                snake.Insert(0, nextHead);

                if (grows) {
                    score++;
                    hasFood = false;

                    if (snake.Count >= boardWidth * boardHeight) {
                        gameOver = true;
                        hasWon = true;
                        return;
                    }

                    SpawnFood();
                } else {
                    snake.RemoveAt(snake.Count - 1);
                }
            }

            private void SpawnFood() {
                var openCells = new List<Int2>();

                for (var y = 0; y < boardHeight; y++) {
                    for (var x = 0; x < boardWidth; x++) {
                        var occupied = false;

                        for (var i = 0; i < snake.Count; i++) {
                            if (snake[i].x == x && snake[i].y == y) {
                                occupied = true;
                                break;
                            }
                        }

                        if (!occupied) {
                            openCells.Add(new Int2(x, y));
                        }
                    }
                }

                if (openCells.Count == 0) {
                    hasFood = false;
                    gameOver = true;
                    hasWon = true;
                    return;
                }

                var index = Random.Range(0, openCells.Count);
                food = openCells[index];
                hasFood = true;
            }

            private char GetCellCharacter(int x, int y) {
                if (hasFood && food.x == x && food.y == y) {
                    return '@';
                }

                for (var i = 0; i < snake.Count; i++) {
                    if (snake[i].x != x || snake[i].y != y) {
                        continue;
                    }

                    if (i == 0) {
                        return 'O';
                    }

                    return 'o';
                }

                return ' ';
            }

            private void AppendCell(StringBuilder builder, int x, int y) {
                if (hasFood && food.x == x && food.y == y) {
                    builder.Append("<color=");
                    builder.Append(FoodColor);
                    builder.Append(">@</color>");
                    return;
                }

                for (var i = 0; i < snake.Count; i++) {
                    if (snake[i].x != x || snake[i].y != y) {
                        continue;
                    }

                    if (i == 0) {
                        builder.Append("<color=");
                        builder.Append(SnakeHeadColor);
                        builder.Append(">O</color>");
                    } else {
                        builder.Append("<color=");
                        builder.Append(SnakeBodyColor);
                        builder.Append(">o</color>");
                    }

                    return;
                }

                builder.Append(' ');
            }

            private static bool IsOpposite(Direction a, Direction b) {
                return (a == Direction.Up && b == Direction.Down) ||
                       (a == Direction.Down && b == Direction.Up) ||
                       (a == Direction.Left && b == Direction.Right) ||
                       (a == Direction.Right && b == Direction.Left);
            }

            private enum Direction {
                Up,
                Down,
                Left,
                Right
            }

            private readonly struct Int2 {
                public readonly int x;
                public readonly int y;

                public Int2(int x, int y) {
                    this.x = x;
                    this.y = y;
                }
            }
        }
    }
}