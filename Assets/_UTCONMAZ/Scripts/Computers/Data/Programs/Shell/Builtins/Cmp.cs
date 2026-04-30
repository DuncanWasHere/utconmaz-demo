using System;

namespace Utconmaz.Computers {
    public sealed class CmpBuiltin : IShellBuiltin, IStandardInputShellBuiltin {
        public string Name => "cmp";
        public string HelpText => "cmp FILE1 FILE2";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            return Execute(context, string.Empty);
        }

        public ShellCommandResult Execute(ShellExecutionContext context, string stdinText) {
            if (context.Arguments.Length != 2) {
                return Programtilities.UsageError(Name, "cmp FILE1 FILE2");
            }

            string leftText;
            string rightText;

            try {
                leftText = context.Arguments[0] == "-"
                    ? stdinText ?? string.Empty
                    : Programtilities.ReadAllText(context.Shell, context.Arguments[0]);

                rightText = context.Arguments[1] == "-"
                    ? stdinText ?? string.Empty
                    : Programtilities.ReadAllText(context.Shell, context.Arguments[1]);
            } catch (Exception exception) {
                return Programtilities.Error(Name, exception.Message);
            }

            var maxLength = Math.Max(leftText.Length, rightText.Length);
            var line = 1;
            var column = 1;

            for (var i = 0; i < maxLength; i++) {
                var left = i < leftText.Length ? leftText[i] : '\0';
                var right = i < rightText.Length ? rightText[i] : '\0';

                if (left != right) {
                    return ShellCommandResult.Error(
                        context.Arguments[0] + " " + context.Arguments[1] + " differ: char " + (i + 1) + ", line " +
                        line
                    );
                }

                if (left == '\n') {
                    line++;
                    column = 1;
                } else {
                    column++;
                }
            }

            return ShellCommandResult.Ok();
        }
    }
}