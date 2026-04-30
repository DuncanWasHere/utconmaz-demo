using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public sealed class MenuGlitchHover : MonoBehaviour {
        private readonly char[] glitchChars = {
            '#', '%', '$', '@', '&', '*', '!', '?', '/', '\\', '<', '>', '|', '='
        };

        private void OnEnable() {
            var root = GetComponent<UIDocument>().rootVisualElement;

            foreach (var button in root.Query<Button>().ToList()) {
                var originalText = button.text;

                button.RegisterCallback<MouseEnterEvent>(_ => { StartCoroutine(GlitchRoutine(button, originalText)); });

                button.RegisterCallback<MouseLeaveEvent>(_ => {
                    StopAllCoroutines();
                    button.text = originalText;
                    button.style.translate = new Translate(0, 0, 0);
                });
            }
        }

        private IEnumerator GlitchRoutine(Button button, string original) {
            while (true) {
                var x = Random.Range(-2f, 2f);
                var y = Random.Range(-1f, 1f);

                button.style.translate = new Translate(x, y, 0);

                if (Random.value < 0.35f) {
                    var chars = original.ToCharArray();
                    var changes = Random.Range(1, 3);

                    for (var i = 0; i < changes; i++) {
                        var index = Random.Range(0, chars.Length);
                        chars[index] = glitchChars[Random.Range(0, glitchChars.Length)];
                    }

                    button.text = new string(chars);
                } else {
                    button.text = original;
                }

                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.08f));
            }
        }
    }
}