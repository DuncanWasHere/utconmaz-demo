using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public class UIToolkitInputScaler : MonoBehaviour {
        public RenderTexture targetTexture;

        private UIDocument document;

        private void OnEnable() {
            document = GetComponent<UIDocument>();

            document.panelSettings.SetScreenToPanelSpaceFunction(ScreenToPanel);
        }

        private Vector2 ScreenToPanel(Vector2 screenPosition) {
            var scaleX = targetTexture.width / (float)Screen.width;
            var scaleY = targetTexture.height / (float)Screen.height;

            return new Vector2(
                screenPosition.x * scaleX,
                screenPosition.y * scaleY
            );
        }
    }
}