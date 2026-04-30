using UnityEngine;

namespace Utconmaz.Core {
    public sealed class GameController : MonoBehaviour {
        private void Awake() {
            GameConfig.Initialize();
            GameTime.Initialize();
            ImpactSurfaceManager.Initialize();
        }

        private void FixedUpdate() {
            GameTime.Tick();
        }

        public static void QuitGame() {
            Application.Quit();
        }
    }
}
