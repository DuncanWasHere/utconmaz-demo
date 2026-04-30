using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [UxmlElement]
    public partial class FileSystemSurfaceElement : VisualElement {
        private readonly VisualElement selectionBoxElement;

        private string viewMode = "icons";
        private float zoom = 1f;
        private bool selecting;

        [UxmlAttribute]
        public string ViewMode {
            get => viewMode;
            set {
                RemoveFromClassList("view-" + viewMode);
                viewMode = string.IsNullOrWhiteSpace(value) ? "icons" : value.Trim().ToLowerInvariant();
                AddToClassList("view-" + viewMode);
            }
        }

        [UxmlAttribute]
        public float Zoom {
            get => zoom;
            set {
                zoom = Mathf.Clamp(value, 0.5f, 2f);
            }
        }
        
        [UxmlAttribute]
        public bool Selecting {
            get => selecting;
            set {
                selecting = value;
                selectionBoxElement.style.display = selecting ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public VisualElement SelectionBoxElement => selectionBoxElement;

        public FileSystemSurfaceElement() {
            AddToClassList("file-system-surface");

            selectionBoxElement = new VisualElement();
            selectionBoxElement.AddToClassList("file-system-surface__selection-box");
            selectionBoxElement.style.display = DisplayStyle.None;

            Add(selectionBoxElement);

            focusable = true;
            tabIndex = 0;

            ViewMode = "icons";
            Zoom = 1f;
            Selecting = false;
        }
    }
}
