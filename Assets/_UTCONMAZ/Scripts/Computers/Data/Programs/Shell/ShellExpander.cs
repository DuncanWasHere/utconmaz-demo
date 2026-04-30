using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Utconmaz.Computers {
    public static class ShellExpander {
        public static string ExpandWord(
            ShellSession session,
            IReadOnlyDictionary<string, string> scopedVariables,
            string rawWord
        ) {
            var builder = new StringBuilder();
            var text = rawWord ?? string.Empty;
            var index = 0;

            while (index < text.Length) {
                var c = text[index];

                if (c == '\'') {
                    var end = text.IndexOf('\'', index + 1);
                    builder.Append(text, index + 1, end - index - 1);
                    index = end + 1;
                    continue;
                }

                if (c == '"') {
                    var end = FindClosingDoubleQuote(text, index + 1);
                    builder.Append(ExpandDoubleQuoted(session, scopedVariables,
                        text.Substring(index + 1, end - index - 1)));
                    index = end + 1;
                    continue;
                }

                if (c == '\\') {
                    builder.Append(text[index + 1]);
                    index += 2;
                    continue;
                }

                if (c == '$') {
                    builder.Append(ExpandDollar(session, scopedVariables, text, ref index));
                    continue;
                }

                builder.Append(c);
                index++;
            }

            return builder.ToString();
        }

        private static string ExpandDoubleQuoted(
            ShellSession session,
            IReadOnlyDictionary<string, string> scopedVariables,
            string text
        ) {
            var builder = new StringBuilder();
            var index = 0;

            while (index < text.Length) {
                var c = text[index];

                if (c == '\\') {
                    builder.Append(text[index + 1]);
                    index += 2;
                    continue;
                }

                if (c == '$') {
                    builder.Append(ExpandDollar(session, scopedVariables, text, ref index));
                    continue;
                }

                builder.Append(c);
                index++;
            }

            return builder.ToString();
        }

        private static int FindClosingDoubleQuote(string text, int start) {
            for (var i = start; i < text.Length; i++) {
                if (text[i] == '"') {
                    return i;
                }
            }

            return -1;
        }

        private static string ExpandDollar(
            ShellSession session,
            IReadOnlyDictionary<string, string> scoped,
            string text,
            ref int index
        ) {
            if (index + 2 < text.Length && text[index + 1] == '(' && text[index + 2] == '(') {
                return ExpandArithmetic(session, scoped, text, ref index);
            }

            if (index + 1 < text.Length && text[index + 1] == '(') {
                return ExpandCommand(session, scoped, text, ref index);
            }

            if (index + 1 < text.Length && text[index + 1] == '?') {
                index += 2;
                return session.LastExitCode.ToString();
            }

            var start = index + 1;
            var i = start;

            while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_')) {
                i++;
            }

            var name = text.Substring(start, i - start);
            index = i;

            if (scoped != null && scoped.TryGetValue(name, out var v)) {
                return v;
            }

            if (session.TryGetVariable(name, out var value)) {
                return value;
            }

            return string.Empty;
        }

        private static string ExpandArithmetic(
            ShellSession session,
            IReadOnlyDictionary<string, string> scoped,
            string text,
            ref int index
        ) {
            var start = index + 3;
            var end = text.IndexOf("))", start, StringComparison.Ordinal);

            var expr = text.Substring(start, end - start);
            index = end + 2;

            var result = ArithmeticEvaluator.Evaluate(session, scoped, expr);
            return result.ToString(CultureInfo.InvariantCulture);
        }

        private static string ExpandCommand(
            ShellSession session,
            IReadOnlyDictionary<string, string> scoped,
            string text,
            ref int index
        ) {
            var start = index + 2;
            var end = text.IndexOf(')', start);

            var inner = text.Substring(start, end - start);
            index = end + 1;

            var result = session.Execute(inner);
            return result.Output;
        }

        private sealed class ArithmeticEvaluator {
            private readonly IReadOnlyDictionary<string, string> scoped;
            private readonly ShellSession session;
            private readonly string text;
            private int index;

            private ArithmeticEvaluator(
                ShellSession session,
                IReadOnlyDictionary<string, string> scoped,
                string text
            ) {
                this.session = session;
                this.scoped = scoped;
                this.text = text;
            }

            public static double Evaluate(
                ShellSession session,
                IReadOnlyDictionary<string, string> scoped,
                string expr
            ) {
                return new ArithmeticEvaluator(session, scoped, expr).ParseExpression();
            }

            private double ParseExpression() {
                var v = ParseTerm();

                while (true) {
                    Skip();

                    if (Match('+')) {
                        v += ParseTerm();
                    } else if (Match('-')) {
                        v -= ParseTerm();
                    } else {
                        break;
                    }
                }

                return v;
            }

            private double ParseTerm() {
                var v = ParseFactor();

                while (true) {
                    Skip();

                    if (Match('*')) {
                        v *= ParseFactor();
                    } else if (Match('/')) {
                        v /= ParseFactor();
                    } else {
                        break;
                    }
                }

                return v;
            }

            private double ParseFactor() {
                Skip();

                if (Match('(')) {
                    var v = ParseExpression();
                    Match(')');
                    return v;
                }

                if (char.IsLetter(Peek())) {
                    var name = ParseIdentifier();

                    if (scoped != null && scoped.TryGetValue(name, out var s)) {
                        return double.Parse(s);
                    }

                    if (session.TryGetVariable(name, out var val)) {
                        return double.Parse(val);
                    }

                    return 0;
                }

                return ParseNumber();
            }

            private string ParseIdentifier() {
                var start = index;

                while (index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] == '_')) {
                    index++;
                }

                return text.Substring(start, index - start);
            }

            private double ParseNumber() {
                var start = index;

                while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.')) {
                    index++;
                }

                return double.Parse(text.Substring(start, index - start), CultureInfo.InvariantCulture);
            }

            private void Skip() {
                while (index < text.Length && char.IsWhiteSpace(text[index])) {
                    index++;
                }
            }

            private bool Match(char c) {
                if (Peek() == c) {
                    index++;
                    return true;
                }

                return false;
            }

            private char Peek() {
                return index < text.Length ? text[index] : '\0';
            }
        }
    }
}