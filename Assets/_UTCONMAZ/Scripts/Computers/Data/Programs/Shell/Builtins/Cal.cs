using System;
using System.Text;
using Utconmaz.Core;

namespace Utconmaz.Computers {
    public sealed class CalBuiltin : IShellBuiltin {
        public string Name => "cal";
        public string HelpText => "cal [[month] year]";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            var month = GameTime.gameDateTime.Month;
            var year = GameTime.gameDateTime.Year;

            if (context.Arguments.Length == 1) {
                if (!int.TryParse(context.Arguments[0], out year)) {
                    return Programtilities.Error(Name, "invalid year");
                }

                month = 0;
            } else if (context.Arguments.Length == 2) {
                if (!int.TryParse(context.Arguments[0], out month)) {
                    return Programtilities.Error(Name, "invalid month");
                }

                if (!int.TryParse(context.Arguments[1], out year)) {
                    return Programtilities.Error(Name, "invalid year");
                }
            } else if (context.Arguments.Length > 2) {
                return Programtilities.UsageError(Name, "cal [[month] year]");
            }

            if (year < 1 || year > 9999) {
                return Programtilities.Error(Name, "year must be between 1 and 9999");
            }

            if (month == 0) {
                return ShellCommandResult.Ok(BuildYearCalendar(year));
            }

            if (month < 1 || month > 12) {
                return Programtilities.Error(Name, "month must be between 1 and 12");
            }

            return ShellCommandResult.Ok(BuildMonthCalendar(month, year));
        }

        private static string BuildYearCalendar(int year) {
            var builder = new StringBuilder();

            for (var month = 1; month <= 12; month++) {
                if (month > 1) {
                    builder.Append('\n');
                    builder.Append('\n');
                }

                builder.Append(BuildMonthCalendar(month, year));
            }

            return builder.ToString();
        }

        private static string BuildMonthCalendar(int month, int year) {
            var firstDay = new DateTime(year, month, 1);
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var startDay = (int)firstDay.DayOfWeek;

            var builder = new StringBuilder();
            var title = firstDay.ToString("MMMM yyyy");

            builder.AppendLine(Center(title, 20));
            builder.AppendLine("Su Mo Tu We Th Fr Sa");

            var column = 0;

            for (var i = 0; i < startDay; i++) {
                builder.Append("   ");
                column++;
            }

            for (var day = 1; day <= daysInMonth; day++) {
                builder.Append(day.ToString().PadLeft(2));

                if (column == 6 || day == daysInMonth) {
                    if (day != daysInMonth) {
                        builder.AppendLine();
                    }
                } else {
                    builder.Append(' ');
                }

                column++;

                if (column > 6) {
                    column = 0;
                }
            }

            return builder.ToString();
        }

        private static string Center(string value, int width) {
            if (string.IsNullOrEmpty(value) || value.Length >= width) {
                return value;
            }

            var leftPadding = (width - value.Length) / 2;
            return new string(' ', leftPadding) + value;
        }
    }
}
