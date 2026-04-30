using System;
using System.Collections.Generic;
using System.Text;

namespace Utconmaz.Computers {
    public static class ShellTokenizer {
        public static List<ShellToken> Tokenize(string input) {
            List<ShellToken> tokens = new();
            var text = input ?? string.Empty;
            var index = 0;

            while (index < text.Length) {
                var c = text[index];

                if (c == '\r') {
                    index++;
                    continue;
                }

                if (c == '\n') {
                    tokens.Add(new ShellToken(ShellTokenKind.NewLine, "\n"));
                    index++;
                    continue;
                }

                if (char.IsWhiteSpace(c)) {
                    index++;
                    continue;
                }

                if (c == ';') {
                    tokens.Add(new ShellToken(ShellTokenKind.Semicolon, ";"));
                    index++;
                    continue;
                }

                if (c == '|') {
                    if (index + 1 < text.Length && text[index + 1] == '|') {
                        tokens.Add(new ShellToken(ShellTokenKind.OrIf, "||"));
                        index += 2;
                    } else {
                        tokens.Add(new ShellToken(ShellTokenKind.Pipe, "|"));
                        index++;
                    }

                    continue;
                }

                if (c == '&') {
                    if (index + 1 < text.Length && text[index + 1] == '&') {
                        tokens.Add(new ShellToken(ShellTokenKind.AndIf, "&&"));
                        index += 2;
                        continue;
                    }

                    throw new InvalidOperationException("Unsupported operator '&'.");
                }

                tokens.Add(new ShellToken(ShellTokenKind.Word, ReadWord(text, ref index)));
            }

            tokens.Add(new ShellToken(ShellTokenKind.EndOfFile, string.Empty));
            return tokens;
        }

        private static string ReadWord(string text, ref int index) {
            var builder = new StringBuilder();
            var inSingleQuotes = false;
            var inDoubleQuotes = false;

            while (index < text.Length) {
                var c = text[index];

                if (!inSingleQuotes && !inDoubleQuotes) {
                    if (c == '\r' || c == '\n' || c == ';') {
                        break;
                    }

                    if (char.IsWhiteSpace(c)) {
                        break;
                    }

                    if (c == '|' || c == '&') {
                        if (c == '|' && index + 1 < text.Length && text[index + 1] == '|') {
                            break;
                        }

                        if (c == '&' && index + 1 < text.Length && text[index + 1] == '&') {
                            break;
                        }

                        if (c == '|') {
                            break;
                        }
                    }
                }

                if (!inSingleQuotes && c == '"') {
                    inDoubleQuotes = !inDoubleQuotes;
                    builder.Append(c);
                    index++;
                    continue;
                }

                if (!inDoubleQuotes && c == '\'') {
                    inSingleQuotes = !inSingleQuotes;
                    builder.Append(c);
                    index++;
                    continue;
                }

                if (c == '\\') {
                    if (index + 1 >= text.Length) {
                        builder.Append(c);
                        index++;
                        continue;
                    }

                    builder.Append(c);
                    builder.Append(text[index + 1]);
                    index += 2;
                    continue;
                }

                if (!inSingleQuotes && c == '$' && index + 1 < text.Length && text[index + 1] == '(') {
                    if (index + 2 < text.Length && text[index + 2] == '(') {
                        AppendArithmeticExpansion(text, ref index, builder);
                    } else {
                        AppendCommandSubstitution(text, ref index, builder);
                    }

                    continue;
                }

                builder.Append(c);
                index++;
            }

            if (inSingleQuotes) {
                throw new InvalidOperationException("Missing closing single quote.");
            }

            if (inDoubleQuotes) {
                throw new InvalidOperationException("Missing closing double quote.");
            }

            return builder.ToString();
        }

        private static void AppendCommandSubstitution(string text, ref int index, StringBuilder builder) {
            var start = index;
            index += 2;

            var depth = 1;
            var inSingleQuotes = false;
            var inDoubleQuotes = false;

            while (index < text.Length) {
                var c = text[index];

                if (!inDoubleQuotes && c == '\'') {
                    inSingleQuotes = !inSingleQuotes;
                    index++;
                    continue;
                }

                if (!inSingleQuotes && c == '"') {
                    inDoubleQuotes = !inDoubleQuotes;
                    index++;
                    continue;
                }

                if (c == '\\') {
                    index += Math.Min(2, text.Length - index);
                    continue;
                }

                if (!inSingleQuotes && !inDoubleQuotes) {
                    if (c == '$' && index + 1 < text.Length && text[index + 1] == '(') {
                        if (index + 2 < text.Length && text[index + 2] == '(') {
                            index += 3;
                            var arithmeticDepth = 1;

                            while (index < text.Length) {
                                if (index + 1 < text.Length && text[index] == '(' && text[index + 1] == '(') {
                                    arithmeticDepth++;
                                    index += 2;
                                    continue;
                                }

                                if (index + 1 < text.Length && text[index] == ')' && text[index + 1] == ')') {
                                    arithmeticDepth--;
                                    index += 2;

                                    if (arithmeticDepth == 0) {
                                        break;
                                    }

                                    continue;
                                }

                                if (text[index] == '\\') {
                                    index += Math.Min(2, text.Length - index);
                                    continue;
                                }

                                index++;
                            }

                            continue;
                        }

                        depth++;
                        index += 2;
                        continue;
                    }

                    if (c == ')') {
                        depth--;
                        index++;

                        if (depth == 0) {
                            builder.Append(text, start, index - start);
                            return;
                        }

                        continue;
                    }
                }

                index++;
            }

            throw new InvalidOperationException("Missing closing ')' in command substitution.");
        }

        private static void AppendArithmeticExpansion(string text, ref int index, StringBuilder builder) {
            var start = index;
            index += 3;

            var depth = 1;
            var inSingleQuotes = false;
            var inDoubleQuotes = false;

            while (index < text.Length) {
                var c = text[index];

                if (!inDoubleQuotes && c == '\'') {
                    inSingleQuotes = !inSingleQuotes;
                    index++;
                    continue;
                }

                if (!inSingleQuotes && c == '"') {
                    inDoubleQuotes = !inDoubleQuotes;
                    index++;
                    continue;
                }

                if (c == '\\') {
                    index += Math.Min(2, text.Length - index);
                    continue;
                }

                if (!inSingleQuotes && !inDoubleQuotes) {
                    if (index + 1 < text.Length && text[index] == '(' && text[index + 1] == '(') {
                        depth++;
                        index += 2;
                        continue;
                    }

                    if (index + 1 < text.Length && text[index] == ')' && text[index + 1] == ')') {
                        depth--;
                        index += 2;

                        if (depth == 0) {
                            builder.Append(text, start, index - start);
                            return;
                        }

                        continue;
                    }
                }

                index++;
            }

            throw new InvalidOperationException("Missing closing '))' in arithmetic expansion.");
        }
    }
}