using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    public class MenuSounds : MonoBehaviour {
        public AudioSource source;

        public AudioClip hover;
        public AudioClip click;

        private void OnEnable() {
            var root = GetComponent<UIDocument>().rootVisualElement;

            foreach (var button in root.Query<Button>().ToList()) {
                button.RegisterCallback<MouseEnterEvent>(_ => Play(hover));
                button.clicked += () => Play(click);
            }
        }

        private void Play(AudioClip clip) {
            source.PlayOneShot(clip);
        }
    }
}