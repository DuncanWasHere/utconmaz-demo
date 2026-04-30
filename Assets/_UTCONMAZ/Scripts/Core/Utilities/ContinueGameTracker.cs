using PixelCrushers;
using UnityEngine;

namespace Utconmaz.Core {
    public static class ContinueGameTracker {
        private const string LastSlotKey = "LastSaveSlot";

        public static void SetLastSlot(int slot) {
            PlayerPrefs.SetInt(LastSlotKey, slot);
            PlayerPrefs.Save();
        }

        public static bool TryGetLastSlot(out int slot) {
            if (!PlayerPrefs.HasKey(LastSlotKey)) {
                slot = -1;
                return false;
            }

            slot = PlayerPrefs.GetInt(LastSlotKey, -1);

            if (slot < 0) {
                return false;
            }

            if (!SaveSystem.HasSavedGameInSlot(slot)) {
                slot = -1;
                return false;
            }

            return true;
        }
    }
}