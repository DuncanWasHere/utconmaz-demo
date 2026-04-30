using UnityEngine;

namespace Utconmaz.Core {
    public class Bootstrapper : MonoBehaviour {
        [RuntimeInitializeOnLoadMethod]
        private static void InitBeforeSceneLoad() {
            if (GameObject.FindWithTag("GameController") == null) {
                var gameRootPrefab = Resources.Load<GameObject>("GameController");
                if (gameRootPrefab != null) {
                    DontDestroyOnLoad(Instantiate(gameRootPrefab));
                }
            }
        }
    }
}
