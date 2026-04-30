using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public static class ShellParser {
        public static ShellNode Parse(IReadOnlyList<ShellToken> tokens) {
            var parser = new Parser(tokens);
            var node = parser.ParseSequence();

            if (parser.Current.Kind != ShellTokenKind.EndOfFile) {
                throw new InvalidOperationException("Unexpected token '" + parser.Current.Text + "'.");
            }

            return node;
        }

        private sealed class Parser {
            private readonly IReadOnlyList<ShellToken> tokens;
            private int index;

            public Parser(IReadOnlyList<ShellToken> tokens) {
                this.tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
            }

            public ShellToken Current => index < tokens.Count
                ? tokens[index]
                : new ShellToken(ShellTokenKind.EndOfFile, string.Empty);

            public ShellNode ParseSequence() {
                SkipSeparators();
                var node = ParseConditional();

                while (Current.Kind == ShellTokenKind.Semicolon || Current.Kind == ShellTokenKind.NewLine) {
                    index++;
                    SkipSeparators();

                    if (Current.Kind == ShellTokenKind.EndOfFile) {
                        break;
                    }

                    var right = ParseConditional();
                    node = new ShellSequenceNode(node, right);
                }

                return node;
            }

            private ShellNode ParseConditional() {
                var node = ParsePipeline();

                while (Current.Kind == ShellTokenKind.AndIf || Current.Kind == ShellTokenKind.OrIf) {
                    var op = Current.Kind;
                    index++;
                    SkipSeparators();

                    var right = ParsePipeline();

                    if (op == ShellTokenKind.AndIf) {
                        node = new ShellAndNode(node, right);
                    } else {
                        node = new ShellOrNode(node, right);
                    }
                }

                return node;
            }

            private ShellNode ParsePipeline() {
                List<ShellCommandNode> commands = new();
                commands.Add(ParseCommand());

                while (Current.Kind == ShellTokenKind.Pipe) {
                    index++;
                    SkipSeparators();
                    commands.Add(ParseCommand());
                }

                if (commands.Count == 1) {
                    return commands[0];
                }

                return new ShellPipelineNode(commands);
            }

            private ShellCommandNode ParseCommand() {
                return ParseSimpleCommand();
            }

            private ShellCommandNode ParseSimpleCommand() {
                List<string> words = new();

                while (Current.Kind == ShellTokenKind.Word) {
                    words.Add(Current.Text);
                    index++;
                }

                if (words.Count == 0) {
                    throw new InvalidOperationException("Expected command.");
                }

                return new ShellCommandNode(words);
            }

            private void SkipSeparators() {
                while (Current.Kind == ShellTokenKind.NewLine) {
                    index++;
                }
            }
        }
    }
}