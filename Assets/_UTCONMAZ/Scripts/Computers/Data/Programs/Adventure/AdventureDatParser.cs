using System;
using System.Collections.Generic;
using System.Globalization;

namespace Utconmaz.Computers {
    public static class AdventureDatParser {
        public static AdventureRuntime Parse(string source) {
            if (string.IsNullOrWhiteSpace(source)) {
                throw new InvalidOperationException("Adventure DAT source is empty.");
            }

            var runtime = new AdventureRuntime();
            var lines = source.Replace("\r\n", "\n").Split('\n');

            var section = -1;
            var lineIndex = 0;

            while (lineIndex < lines.Length) {
                var raw = lines[lineIndex];
                var line = raw.TrimEnd();

                if (string.IsNullOrWhiteSpace(line)) {
                    lineIndex++;
                    continue;
                }

                if (!TryParseLeadingInteger(line, out var code, out var remainder)) {
                    lineIndex++;
                    continue;
                }

                if (code == -1) {
                    section = -1;
                    lineIndex++;
                    continue;
                }

                if (section == -1) {
                    section = code;
                    lineIndex++;
                    continue;
                }

                switch (section) {
                    case 1:
                    case 2:
                    case 5:
                    case 6:
                        ParseTextSection(runtime, section, code, remainder);
                        break;

                    case 3:
                        ParseTravelSection(runtime, code, remainder);
                        break;

                    case 4:
                        ParseVocabularySection(runtime, code, remainder);
                        break;
                }

                lineIndex++;
            }

            runtime.InitializeState();
            return runtime;
        }

        private static void ParseTextSection(AdventureRuntime runtime, int section, int id, string remainder) {
            var text = DecodeFortranText(remainder);

            switch (section) {
                case 1:
                    runtime.LongTexts[id] = AppendText(runtime.LongTexts, id, text);
                    break;
                case 2:
                    runtime.ShortTexts[id] = AppendText(runtime.ShortTexts, id, text);
                    break;
                case 5:
                    if (id >= 200) {
                        var objectId = id - 200;
                        runtime.InventoryTexts[objectId] = AppendText(runtime.InventoryTexts, objectId, text);
                    } else if (id >= 100) {
                        var objectId = id - 100;
                        runtime.ObjectTextsAlt[objectId] = AppendText(runtime.ObjectTextsAlt, objectId, text);
                    } else {
                        runtime.ObjectTexts[id] = AppendText(runtime.ObjectTexts, id, text);
                    }

                    break;
                case 6:
                    runtime.RandomTexts[id] = AppendText(runtime.RandomTexts, id, text);
                    break;
            }
        }

        private static void ParseTravelSection(AdventureRuntime runtime, int locationId, string remainder) {
            var values = ParseIntegerList(remainder);
            if (values.Count == 0) {
                return;
            }

            if (!runtime.TravelTable.TryGetValue(locationId, out var options)) {
                options = new List<AdventureTravelOption>();
                runtime.TravelTable[locationId] = options;
            }

            var destination = values[0];

            for (var i = 1; i < values.Count; i++) {
                var verb = values[i];
                if (verb == 0) {
                    continue;
                }

                options.Add(new AdventureTravelOption {
                    Verb = verb,
                    Destination = destination
                });
            }
        }

        private static void ParseVocabularySection(AdventureRuntime runtime, int code, string remainder) {
            var word = DecodeFortranWord(remainder);
            if (string.IsNullOrWhiteSpace(word)) {
                return;
            }

            var category = code / 1000;
            var id = code % 1000;

            runtime.Vocabulary[word] = new AdventureVocabularyEntry {
                Category = category,
                Id = id
            };
        }

        private static string AppendText(Dictionary<int, string> dictionary, int id, string value) {
            if (dictionary.TryGetValue(id, out var existing)) {
                if (string.IsNullOrWhiteSpace(existing)) {
                    return value;
                }

                return existing + "\n" + value;
            }

            return value;
        }

        private static List<int> ParseIntegerList(string remainder) {
            var values = new List<int>();
            var tokens = remainder.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);

            for (var i = 0; i < tokens.Length; i++) {
                if (int.TryParse(tokens[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) {
                    values.Add(value);
                }
            }

            return values;
        }

        private static bool TryParseLeadingInteger(string line, out int value, out string remainder) {
            value = 0;
            remainder = string.Empty;

            var i = 0;
            while (i < line.Length && char.IsWhiteSpace(line[i])) {
                i++;
            }

            var start = i;

            if (i < line.Length && (line[i] == '-' || line[i] == '+')) {
                i++;
            }

            while (i < line.Length && char.IsDigit(line[i])) {
                i++;
            }

            if (i == start || (i == start + 1 && (line[start] == '-' || line[start] == '+'))) {
                return false;
            }

            if (!int.TryParse(line.Substring(start, i - start), NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out value)) {
                return false;
            }

            remainder = i < line.Length ? line.Substring(i).TrimStart() : string.Empty;
            return true;
        }

        private static string DecodeFortranText(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return string.Empty;
            }

            var chunks = new List<string>();
            var index = 0;

            while (index < value.Length) {
                while (index < value.Length && char.IsWhiteSpace(value[index])) {
                    index++;
                }

                if (index >= value.Length) {
                    break;
                }

                var end = Math.Min(index + 5, value.Length);
                var chunk = value.Substring(index, end - index);
                chunks.Add(chunk);
                index = end;
            }

            return string.Join(string.Empty, chunks).TrimEnd();
        }

        private static string DecodeFortranWord(string value) {
            return DecodeFortranText(value).Trim().ToUpperInvariant();
        }
    }
}