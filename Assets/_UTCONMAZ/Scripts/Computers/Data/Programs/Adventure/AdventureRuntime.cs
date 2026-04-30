using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public sealed class AdventureRuntime {
        public readonly Dictionary<int, string> InventoryTexts = new();
        public readonly Dictionary<int, string> LongTexts = new();
        public readonly Dictionary<int, AdventureObjectState> Objects = new();
        public readonly Dictionary<int, string> ObjectTexts = new();
        public readonly Dictionary<int, string> ObjectTextsAlt = new();
        public readonly Dictionary<int, string> RandomTexts = new();
        public readonly Dictionary<int, string> ShortTexts = new();
        public readonly Dictionary<int, List<AdventureTravelOption>> TravelTable = new();
        public readonly Dictionary<string, AdventureVocabularyEntry> Vocabulary = new(StringComparer.OrdinalIgnoreCase);

        public int CurrentLocation { get; private set; }
        public int PreviousLocation { get; private set; }
        public bool LampOn { get; private set; }
        public bool GameOver { get; private set; }

        public void InitializeState() {
            CurrentLocation = 1;
            PreviousLocation = 1;
            LampOn = false;
            GameOver = false;

            EnsureObject(1, 1);
            EnsureObject(2, 1);
            EnsureObject(3, 8);
            EnsureObject(5, 3);
            EnsureObject(7, 13);
            EnsureObject(10, 18);
            EnsureObject(11, 19);
            EnsureObject(19, 3);
            EnsureObject(20, 3);
            EnsureObject(21, 0);
        }

        public AdventureTurnResult Execute(string input) {
            if (GameOver) {
                return new AdventureTurnResult {
                    Text = "The game is over. Type QUIT to leave.",
                    ShouldQuit = false
                };
            }

            var normalized = NormalizeInput(input);

            if (string.IsNullOrWhiteSpace(normalized)) {
                return new AdventureTurnResult {
                    Text = DescribeCurrentLocation(false),
                    ShouldQuit = false
                };
            }

            if (Matches(normalized, "QUIT", "Q", "EXIT")) {
                GameOver = true;
                return new AdventureTurnResult {
                    Text = "You have ended the game.",
                    ShouldQuit = true
                };
            }

            if (Matches(normalized, "LOOK", "L")) {
                return new AdventureTurnResult {
                    Text = DescribeCurrentLocation(false),
                    ShouldQuit = false
                };
            }

            if (Matches(normalized, "INVENTORY", "INV", "I")) {
                return new AdventureTurnResult {
                    Text = DescribeInventory(),
                    ShouldQuit = false
                };
            }

            if (Matches(normalized, "ON", "LIGHT", "LAMP ON")) {
                LampOn = true;
                return new AdventureTurnResult {
                    Text = GetRandomText(39, "Your lamp is now on."),
                    ShouldQuit = false
                };
            }

            if (Matches(normalized, "OFF", "LAMP OFF")) {
                LampOn = false;
                return new AdventureTurnResult {
                    Text = GetRandomText(40, "Your lamp is now off."),
                    ShouldQuit = false
                };
            }

            if (TryParseTake(normalized, out var takeObjectId)) {
                return TakeObject(takeObjectId);
            }

            if (TryParseDrop(normalized, out var dropObjectId)) {
                return DropObject(dropObjectId);
            }

            if (TryMove(normalized, out var travelResult)) {
                return travelResult;
            }

            return new AdventureTurnResult {
                Text = GetRandomText(60, "I don't understand that."),
                ShouldQuit = false
            };
        }

        private AdventureTurnResult TakeObject(int objectId) {
            var state = EnsureObject(objectId, 0);

            if (state.Location != CurrentLocation) {
                return new AdventureTurnResult {
                    Text = "I see no " + GetObjectName(objectId).ToLowerInvariant() + " here.",
                    ShouldQuit = false
                };
            }

            state.Location = -1;
            return new AdventureTurnResult {
                Text = GetRandomText(54, "Taken."),
                ShouldQuit = false
            };
        }

        private AdventureTurnResult DropObject(int objectId) {
            var state = EnsureObject(objectId, 0);

            if (state.Location != -1) {
                return new AdventureTurnResult {
                    Text = "You are not carrying it.",
                    ShouldQuit = false
                };
            }

            state.Location = CurrentLocation;
            return new AdventureTurnResult {
                Text = "Dropped.",
                ShouldQuit = false
            };
        }

        private bool TryMove(string normalized, out AdventureTurnResult result) {
            result = null;

            var verbId = ResolveVerb(normalized);
            if (verbId == 0) {
                return false;
            }

            if (!TravelTable.TryGetValue(CurrentLocation, out var options)) {
                result = new AdventureTurnResult {
                    Text = GetRandomText(12, "You can't go that way."),
                    ShouldQuit = false
                };
                return true;
            }

            for (var i = 0; i < options.Count; i++) {
                var option = options[i];
                if (option.Verb != 1 && option.Verb != verbId) {
                    continue;
                }

                var destination = ResolveDestination(option.Destination);
                if (destination <= 0) {
                    continue;
                }

                PreviousLocation = CurrentLocation;
                CurrentLocation = destination;

                result = new AdventureTurnResult {
                    Text = DescribeCurrentLocation(true),
                    ShouldQuit = false
                };
                return true;
            }

            result = new AdventureTurnResult {
                Text = GetRandomText(12, "You can't go that way."),
                ShouldQuit = false
            };
            return true;
        }

        private int ResolveDestination(int destination) {
            if (destination < 300) {
                return destination;
            }

            switch (destination) {
                case 301:
                    return 5;
                case 302:
                    return 6;
                case 303:
                    return 23;
                case 304:
                    return 9;
                case 305:
                    return 15;
                case 306:
                    return 14;
                case 307:
                    return 27;
                case 308:
                    return 28;
                case 309:
                    return 29;
                case 310:
                    return 30;
                case 311:
                    GameOver = true;
                    return CurrentLocation;
                case 312:
                    return CurrentLocation;
                case 313:
                    return 8;
                case 314:
                    return 65;
                default:
                    return CurrentLocation;
            }
        }

        public string DescribeCurrentLocation(bool useShort) {
            var description = string.Empty;

            if (useShort && ShortTexts.TryGetValue(CurrentLocation, out var shortText) &&
                !string.IsNullOrWhiteSpace(shortText)) {
                description = shortText;
            } else if (LongTexts.TryGetValue(CurrentLocation, out var longText) &&
                       !string.IsNullOrWhiteSpace(longText)) {
                description = longText;
            } else {
                description = "You are somewhere in the cave.";
            }

            var objectsHere = new List<string>();

            foreach (var pair in Objects) {
                if (pair.Value.Location != CurrentLocation) {
                    continue;
                }

                var objectText = GetObjectDescription(pair.Key);
                if (!string.IsNullOrWhiteSpace(objectText)) {
                    objectsHere.Add(objectText);
                }
            }

            if (objectsHere.Count == 0) {
                return description;
            }

            return description + "\n\n" + string.Join("\n", objectsHere);
        }

        private string DescribeInventory() {
            var inventory = new List<string>();

            foreach (var pair in Objects) {
                if (pair.Value.Location != -1) {
                    continue;
                }

                var item = GetInventoryDescription(pair.Key);
                if (string.IsNullOrWhiteSpace(item)) {
                    item = GetObjectName(pair.Key);
                }

                inventory.Add(item);
            }

            if (inventory.Count == 0) {
                return "You are empty-handed.";
            }

            return string.Join("\n", inventory);
        }

        private string GetObjectDescription(int objectId) {
            if (ObjectTextsAlt.TryGetValue(objectId, out var alt) && !string.IsNullOrWhiteSpace(alt)) {
                return alt;
            }

            if (ObjectTexts.TryGetValue(objectId, out var normal) && !string.IsNullOrWhiteSpace(normal)) {
                return normal;
            }

            return string.Empty;
        }

        private string GetInventoryDescription(int objectId) {
            if (InventoryTexts.TryGetValue(objectId, out var inventory) && !string.IsNullOrWhiteSpace(inventory)) {
                return inventory;
            }

            return GetObjectDescription(objectId);
        }

        private string GetObjectName(int objectId) {
            foreach (var pair in Vocabulary) {
                if (pair.Value.Category == 1 && pair.Value.Id == objectId) {
                    return pair.Key;
                }
            }

            return "OBJECT";
        }

        private int ResolveVerb(string normalized) {
            var first = GetFirstWord(normalized);

            if (Vocabulary.TryGetValue(first, out var entry) && entry.Category == 0) {
                return entry.Id;
            }

            switch (first) {
                case "N":
                case "NORTH":
                    return 45;
                case "S":
                case "SOUTH":
                    return 46;
                case "E":
                case "EAST":
                    return 43;
                case "W":
                case "WEST":
                    return 44;
                case "U":
                case "UP":
                    return 29;
                case "D":
                case "DOWN":
                    return 30;
                case "IN":
                case "ENTER":
                    return 19;
                case "OUT":
                    return 11;
                default:
                    return 0;
            }
        }

        private bool TryParseTake(string normalized, out int objectId) {
            objectId = 0;

            if (!normalized.StartsWith("TAKE ", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("GET ", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("CARRY ", StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            var noun = normalized.Substring(normalized.IndexOf(' ') + 1).Trim();
            objectId = ResolveObject(noun);
            return objectId != 0;
        }

        private bool TryParseDrop(string normalized, out int objectId) {
            objectId = 0;

            if (!normalized.StartsWith("DROP ", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("LEAVE ", StringComparison.OrdinalIgnoreCase) &&
                !normalized.StartsWith("DISCARD ", StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            var noun = normalized.Substring(normalized.IndexOf(' ') + 1).Trim();
            objectId = ResolveObject(noun);
            return objectId != 0;
        }

        private int ResolveObject(string word) {
            var first = GetFirstWord(word);

            if (Vocabulary.TryGetValue(first, out var entry) && entry.Category == 1) {
                return entry.Id;
            }

            return 0;
        }

        private AdventureObjectState EnsureObject(int objectId, int defaultLocation) {
            if (!Objects.TryGetValue(objectId, out var state)) {
                state = new AdventureObjectState {
                    Id = objectId,
                    Location = defaultLocation
                };
                Objects[objectId] = state;
            }

            return state;
        }

        private static bool Matches(string value, params string[] options) {
            for (var i = 0; i < options.Length; i++) {
                if (string.Equals(value, options[i], StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeInput(string input) {
            return (input ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string GetFirstWord(string text) {
            var normalized = NormalizeInput(text);
            var space = normalized.IndexOf(' ');
            return space >= 0 ? normalized.Substring(0, space) : normalized;
        }

        private string GetRandomText(int id, string fallback) {
            if (RandomTexts.TryGetValue(id, out var text) && !string.IsNullOrWhiteSpace(text)) {
                return text;
            }

            return fallback;
        }
    }

    public sealed class AdventureTravelOption {
        public int Destination;
        public int Verb;
    }

    public sealed class AdventureVocabularyEntry {
        public int Category;
        public int Id;
    }

    public sealed class AdventureObjectState {
        public int Id;
        public int Location;
    }

    public sealed class AdventureTurnResult {
        public bool ShouldQuit;
        public string Text;
    }
}