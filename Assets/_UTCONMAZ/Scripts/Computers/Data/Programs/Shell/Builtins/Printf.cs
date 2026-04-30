using System.Text;

namespace Utconmaz.Computers {
    public sealed class PrintfBuiltin : IShellBuiltin {
        public string Name => "printf";
        public string HelpText => "printf FORMAT [ARG]...";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            if (context.Arguments.Length == 0) {
                return Programtilities.UsageError(Name, "printf FORMAT [ARG]...");
            }

            var format = context.Arguments[0];
            var argumentIndex = 1;
            var builder = new StringBuilder();

            for (var i = 0; i < format.Length; i++) {
                var c = format[i];

                if (c == '\\' && i + 1 < format.Length) {
                    i++;

                    switch (format[i]) {
                        case 'n':
                            builder.Append('\n');
                            break;
                        case 't':
                            builder.Append('\t');
                            break;
                        case '\\':
                            builder.Append('\\');
                            break;
                        default:
                            builder.Append(format[i]);
                            break;
                    }

                    continue;
                }

                if (c == '%' && i + 1 < format.Length) {
                    i++;
                    var specifier = format[i];

                    switch (specifier) {
                        case 's':
                            builder.Append(argumentIndex < context.Arguments.Length
                                ? context.Arguments[argumentIndex++]
                                : string.Empty);
                            break;
                        case 'd':
                            builder.Append(argumentIndex < context.Arguments.Length
                                ? context.Arguments[argumentIndex++]
                                : "0");
                            break;
                        case '%':
                            builder.Append('%');
                            break;
                        default:
                            builder.Append('%').Append(specifier);
                            break;
                    }

                    continue;
                }

                builder.Append(c);
            }

            return ShellCommandResult.Ok(builder.ToString());
        }
    }
}