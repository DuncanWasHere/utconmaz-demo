using PixelCrushers;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public sealed class LoadGameMenuController : MonoBehaviour {
        [SerializeField] [Min(1)] private int maxSlots = 20;
        [SerializeField] private bool repopulateOnEnable = true;
        private Button backButton;

        private UIDocument document;
        private Button loadSelectedButton;
        private bool selectedHasSave;

        private int selectedSlot = -1;
        private Button selectedSlotButton;
        private VisualElement slotList;

        private void OnEnable() {
            document = GetComponent<UIDocument>();

            if (document == null) {
                Debug.LogWarning("LoadGameMenuController requires a UIDocument.");
                return;
            }

            var root = document.rootVisualElement;

            if (root == null) {
                Debug.LogWarning("Load game menu root visual element is not available.");
                return;
            }

            slotList = root.Q<VisualElement>("slotList");
            loadSelectedButton = root.Q<Button>("loadSelectedButton");
            backButton = root.Q<Button>("backButton");

            if (loadSelectedButton != null) {
                loadSelectedButton.clicked += LoadSelectedSlot;
            }

            // if (backButton != null) {
            //     backButton.clicked += Back;
            // }

            if (repopulateOnEnable) {
                Populate();
            }
        }

        private void OnDisable() {
            if (loadSelectedButton != null) {
                loadSelectedButton.clicked -= LoadSelectedSlot;
            }

            // if (backButton != null) {
            //     backButton.clicked -= Back;
            // }

            document = null;
            slotList = null;
            loadSelectedButton = null;
            backButton = null;
            selectedSlotButton = null;
            selectedSlot = -1;
            selectedHasSave = false;
        }

        public void Populate() {
            if (slotList == null) {
                return;
            }

            ClearContent();

            selectedSlot = -1;
            selectedHasSave = false;
            selectedSlotButton = null;

            SetLoadButtonEnabled(false);

            for (var slot = 0; slot < maxSlots; slot++) {
                var hasSave = SaveSystem.HasSavedGameInSlot(slot);

                var button = new Button();
                button.AddToClassList("slot-button");

                if (!hasSave) {
                    button.AddToClassList("slot-button-empty");
                }

                var capturedSlot = slot;
                var capturedHasSave = hasSave;

                if (hasSave) {
                    var data = SaveSystem.storer.RetrieveSavedGameData(slot);
                    var scene = string.IsNullOrEmpty(data.sceneName) ? "Unknown" : data.sceneName;
                    button.text = "Slot " + (slot + 1) + " -- " + scene;
                } else {
                    button.text = "Slot " + (slot + 1) + " -- Empty";
                }

                button.clicked += () => SelectButton(button, capturedSlot, capturedHasSave);

                slotList.Add(button);
            }
        }

        public void SelectButton(Button button, int slot, bool hasSave) {
            if (selectedSlotButton != null) {
                selectedSlotButton.RemoveFromClassList("slot-button-selected");
            }

            selectedSlotButton = button;
            selectedSlot = slot;
            selectedHasSave = hasSave;

            selectedSlotButton.AddToClassList("slot-button-selected");
            SetLoadButtonEnabled(selectedHasSave);
        }

        public void LoadSelectedSlot() {
            if (!selectedHasSave || selectedSlot < 0) {
                return;
            }

            SaveSystem.LoadFromSlot(selectedSlot);
        }

        private void SetLoadButtonEnabled(bool enabled) {
            if (loadSelectedButton == null) {
                return;
            }

            loadSelectedButton.SetEnabled(enabled);
        }

        private void ClearContent() {
            if (slotList == null) {
                return;
            }

            slotList.Clear();
        }
    }
}