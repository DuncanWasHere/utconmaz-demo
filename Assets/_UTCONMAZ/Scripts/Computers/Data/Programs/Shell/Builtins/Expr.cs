using System;
using System.Globalization;

namespace Utconmaz.Computers {
    public sealed class ExprBuiltin : IShellBuiltin {
        public string Name => "expr";
        public string HelpText => "expr EXPRESSION";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "expr EXPRESSION");
            }

            if (context.Arguments.Length == 1) {
                return ShellCommandResult.Ok(context.Arguments[0]);
            }

            if (context.Arguments.Length != 3) {
                return Programtilities.Error(Name, "unsupported expression");
            }

            var left = context.Arguments[0];
            var op = context.Arguments[1];
            var right = context.Arguments[2];

            if (double.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out var leftNumber) &&
                double.TryParse(right, NumberStyles.Float, CultureInfo.InvariantCulture, out var rightNumber)) {
                return op switch {
                    "+" => ShellCommandResult.Ok((leftNumber + rightNumber).ToString(CultureInfo.InvariantCulture)),
                    "-" => ShellCommandResult.Ok((leftNumber - rightNumber).ToString(CultureInfo.InvariantCulture)),
                    "*" => ShellCommandResult.Ok((leftNumber * rightNumber).ToString(CultureInfo.InvariantCulture)),
                    "/" => rightNumber == 0d
                        ? Programtilities.Error(Name, "division by zero")
                        : ShellCommandResult.Ok((leftNumber / rightNumber).ToString(CultureInfo.InvariantCulture)),
                    "%" => rightNumber == 0d
                        ? Programtilities.Error(Name, "division by zero")
                        : ShellCommandResult.Ok((leftNumber % rightNumber).ToString(CultureInfo.InvariantCulture)),
                    "=" => ShellCommandResult.Ok(string.Equals(left, right, StringComparison.Ordinal) ? "1" : "0"),
                    "!=" => ShellCommandResult.Ok(!string.Equals(left, right, StringComparison.Ordinal) ? "1" : "0"),
                    ">" => ShellCommandResult.Ok(leftNumber > rightNumber ? "1" : "0"),
                    "<" => ShellCommandResult.Ok(leftNumber < rightNumber ? "1" : "0"),
                    ">=" => ShellCommandResult.Ok(leftNumber >= rightNumber ? "1" : "0"),
                    "<=" => ShellCommandResult.Ok(leftNumber <= rightNumber ? "1" : "0"),
                    _ => Programtilities.Error(Name, "unsupported operator '" + op + "'")
                };
            }

            return op switch {
                "=" => ShellCommandResult.Ok(string.Equals(left, right, StringComparison.Ordinal) ? "1" : "0"),
                "!=" => ShellCommandResult.Ok(!string.Equals(left, right, StringComparison.Ordinal) ? "1" : "0"),
                _ => Programtilities.Error(Name, "unsupported operator '" + op + "'")
            };
        }
    }
}