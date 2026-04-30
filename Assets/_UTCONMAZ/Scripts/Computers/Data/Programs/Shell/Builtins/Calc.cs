using System;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class CalcBuiltin : IShellBuiltin {
        public string Name => "calc";
        public string HelpText => "calc EXPRESSION";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "calc EXPRESSION");
            }

            var expression = string.Join(" ", context.Arguments);

            try {
                var value = Evaluate(expression);
                return ShellCommandResult.Ok(FormatResult(value));
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message);
            }
        }

        private static string FormatResult(double value) {
            if (double.IsNaN(value) || double.IsInfinity(value)) {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            var rounded = Math.Round(value);
            if (Math.Abs(value - rounded) < 0.0000000001d) {
                return rounded.ToString(CultureInfo.InvariantCulture);
            }

            return value.ToString("0.###############", CultureInfo.InvariantCulture);
        }

        private static double Evaluate(string expression) {
            var parser = new Parser(expression);
            var value = parser.ParseExpression();
            parser.ExpectEnd();
            return value;
        }

        private sealed class Parser {
            private readonly string text;
            private int index;

            public Parser(string text) {
                this.text = text ?? string.Empty;
                index = 0;
            }

            public double ParseExpression() {
                var value = ParseTerm();

                while (true) {
                    SkipWhitespace();

                    if (Match('+')) {
                        value += ParseTerm();
                        continue;
                    }

                    if (Match('-')) {
                        value -= ParseTerm();
                        continue;
                    }

                    return value;
                }
            }

            public void ExpectEnd() {
                SkipWhitespace();

                if (index != text.Length) {
                    throw new InvalidOperationException("unexpected token '" + text[index] + "'");
                }
            }

            private double ParseTerm() {
                var value = ParsePower();

                while (true) {
                    SkipWhitespace();

                    if (Match('*')) {
                        value *= ParsePower();
                        continue;
                    }

                    if (Match('/')) {
                        var divisor = ParsePower();
                        if (Math.Abs(divisor) < 0.0000000001d) {
                            throw new InvalidOperationException("division by zero");
                        }

                        value /= divisor;
                        continue;
                    }

                    if (Match('%')) {
                        var divisor = ParsePower();
                        if (Math.Abs(divisor) < 0.0000000001d) {
                            throw new InvalidOperationException("modulo by zero");
                        }

                        value %= divisor;
                        continue;
                    }

                    return value;
                }
            }

            private double ParsePower() {
                var left = ParseUnary();

                SkipWhitespace();
                if (Match('^')) {
                    var right = ParsePower();
                    return Math.Pow(left, right);
                }

                return left;
            }

            private double ParseUnary() {
                SkipWhitespace();

                if (Match('+')) {
                    return ParseUnary();
                }

                if (Match('-')) {
                    return -ParseUnary();
                }

                return ParsePrimary();
            }

            private double ParsePrimary() {
                SkipWhitespace();

                if (Match('(')) {
                    var value = ParseExpression();
                    SkipWhitespace();

                    if (!Match(')')) {
                        throw new InvalidOperationException("missing closing ')'");
                    }

                    return value;
                }

                return ParseNumber();
            }

            private double ParseNumber() {
                SkipWhitespace();

                var start = index;
                var foundDigit = false;
                var foundDot = false;

                while (index < text.Length) {
                    var c = text[index];

                    if (char.IsDigit(c)) {
                        foundDigit = true;
                        index++;
                        continue;
                    }

                    if (c == '.') {
                        if (foundDot) {
                            break;
                        }

                        foundDot = true;
                        index++;
                        continue;
                    }

                    break;
                }

                if (!foundDigit) {
                    if (index >= text.Length) {
                        throw new InvalidOperationException("unexpected end of expression");
                    }

                    throw new InvalidOperationException("expected number at '" + text[index] + "'");
                }

                var token = text.Substring(start, index - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) {
                    throw new InvalidOperationException("invalid number '" + token + "'");
                }

                return value;
            }

            private void SkipWhitespace() {
                while (index < text.Length && char.IsWhiteSpace(text[index])) {
                    index++;
                }
            }

            private bool Match(char c) {
                if (index < text.Length && text[index] == c) {
                    index++;
                    return true;
                }

                return false;
            }
        }
    }
}