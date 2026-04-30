using UnityEngine;

namespace Utconmaz.Animation {
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public sealed class AnimationEventReceiver : MonoBehaviour {
        private AudioSource audioSource;

        private void Awake() {
            audioSource = GetComponent<AudioSource>();
        }

        public void Hit() {
            SendMessageUpwards("OnAnimationHit", SendMessageOptions.DontRequireReceiver);
        }

        public void Signal(string signalName) {
            SendMessageUpwards("OnAnimationSignal", signalName, SendMessageOptions.DontRequireReceiver);
        }

        public void PlaySound(Object soundObject) {
            AudioClip audioClip = soundObject as AudioClip;

            if (audioClip == null) {
                Debug.LogError(
                    $"AnimationEventReceiver on '{name}' received PlaySound without an AudioClip object reference.",
                    this);
                return;
            }

            audioSource.PlayOneShot(audioClip);
        }

        public void PlayAnimationSound(Object soundObject) {
            PlaySound(soundObject);
        }
    }
}
