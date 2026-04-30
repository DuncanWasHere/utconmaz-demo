using System;

namespace Settings {
    [Serializable]
    public class GameSettingsData {
        public int masterVolume = 100;
        public int musicVolume = 100;
        public int sfxVolume = 100;
        public string displayMode = "FULLSCREEN";
        public float affineStrength;
    }
}