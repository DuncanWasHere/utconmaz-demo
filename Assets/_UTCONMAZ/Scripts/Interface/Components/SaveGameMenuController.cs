using PixelCrushers;
using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Core;

namespace Utconmaz.Interface {
    public sealed class SaveGameMenuController : MonoBehaviour {
        [SerializeField] [Min(1)] private int maxSlots = 20;
        [SerializeField] private bool repopulateOnEnable = true;
        private Button backButton;

        private UIDocument document;
        private Button saveSelectedButton;
        private bool selectedHasSave;

        private int selectedSlot = -1;
        private Button selectedSlotButton;
        private VisualElement slotList;

        private void OnEnable() {
            document = GetComponent<UIDocument>();

            if (document == null) {
                Debug.LogWarning("SaveGameMenuController requires a UIDocument.");
                return;
            }

            var root = document.rootVisualElement;

            if (root == null) {
                Debug.LogWarning("Save game menu root visual element is not available.");
                return;
            }

            slotList = root.Q<VisualElement>("slotList");
            saveSelectedButton = root.Q<Button>("saveSelectedButton");
            backButton = root.Q<Button>("backButton");

            if (saveSelectedButton != null) {
                saveSelectedButton.clicked += SaveSelectedSlot;
                saveSelectedButton.text = "SAVE";
            }

            if (backButton != null) {
                // backButton.clicked += Back;
            }

            if (repopulateOnEnable) {
                Populate();
            }
        }

        private void OnDisable() {
            if (saveSelectedButton != null) {
                saveSelectedButton.clicked -= SaveSelectedSlot;
            }

            if (backButton != null) {
                // backButton.clicked -= Back;
            }

            document = null;
            slotList = null;
            saveSelectedButton = null;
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

            SetSaveButtonEnabled(false);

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
            SetSaveButtonEnabled(selectedSlot >= 0);
        }

        public void SaveSelectedSlot() {
            if (selectedSlot < 0) {
                return;
            }

            SaveSystem.SaveToSlot(selectedSlot);
            ContinueGameTracker.SetLastSlot(selectedSlot);

            Populate();
            HighlightSlotAfterRefresh(selectedSlot);
        }

        private void HighlightSlotAfterRefresh(int slot) {
            if (slotList == null) {
                return;
            }

            if (slot < 0 || slot >= slotList.childCount) {
                return;
            }

            var button = slotList.ElementAt(slot) as Button;

            if (button == null) {
                return;
            }

            selectedSlot = slot;
            selectedHasSave = SaveSystem.HasSavedGameInSlot(slot);
            selectedSlotButton = button;

            selectedSlotButton.AddToClassList("slot-button-selected");
            SetSaveButtonEnabled(true);
        }

        private void SetSaveButtonEnabled(bool enabled) {
            if (saveSelectedButton == null) {
                return;
            }

            saveSelectedButton.SetEnabled(enabled);
        }

        private void ClearContent() {
            if (slotList == null) {
                return;
            }

            slotList.Clear();
        }
    }
}