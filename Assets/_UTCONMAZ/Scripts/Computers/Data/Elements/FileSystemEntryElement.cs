using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class FileSystemEntryElement : VisualElement {
        private readonly VisualElement iconElement;
        private readonly Label nameLabel;
        private readonly Label typeLabel;
        private readonly Label sizeLabel;

        private string entryKind = "generic";
        private string viewMode = "icons";
        private bool selected;
        private bool cut;
        private bool renaming;

        [UxmlAttribute]
        public string EntryKind {
            get => entryKind;
            set {
                if (!string.IsNullOrWhiteSpace(entryKind)) {
                    RemoveFromClassList("kind-" + entryKind);
                }

                entryKind = string.IsNullOrWhiteSpace(value)
                    ? "generic"
                    : value.Trim().ToLowerInvariant();

                AddToClassList("kind-" + entryKind);
            }
        }

        [UxmlAttribute]
        public string ViewMode {
            get => viewMode;
            set {
                if (!string.IsNullOrWhiteSpace(viewMode)) {
                    RemoveFromClassList("view-" + viewMode);
                }

                viewMode = string.IsNullOrWhiteSpace(value)
                    ? "icons"
                    : value.Trim().ToLowerInvariant();

                AddToClassList("view-" + viewMode);
            }
        }

        [UxmlAttribute]
        public bool Selected {
            get => selected;
            set {
                selected = value;
                EnableInClassList("is-selected", selected);
            }
        }

        [UxmlAttribute]
        public bool Cut {
            get => cut;
            set {
                cut = value;
                EnableInClassList("is-cut", cut);
            }
        }

        [UxmlAttribute]
        public bool Renaming {
            get => renaming;
            set {
                renaming = value;
                EnableInClassList("is-renaming", renaming);
            }
        }

        public VisualElement IconElement => iconElement;
        public Label NameLabel => nameLabel;
        public Label TypeLabel => typeLabel;
        public Label SizeLabel => sizeLabel;

        public FileSystemEntryElement() {
            AddToClassList("file-system-entry");

            iconElement = new VisualElement();
            iconElement.AddToClassList("file-system-entry__icon");

            nameLabel = new Label();
            nameLabel.AddToClassList("file-system-entry__name");

            typeLabel = new Label();
            typeLabel.AddToClassList("file-system-entry__type");

            sizeLabel = new Label();
            sizeLabel.AddToClassList("file-system-entry__size");

            Add(iconElement);
            Add(nameLabel);
            Add(typeLabel);
            Add(sizeLabel);

            focusable = true;
            tabIndex = 0;

            EntryKind = "generic";
            ViewMode = "icons";
            Selected = false;
            Cut = false;
            Renaming = false;
        }
    }
}
