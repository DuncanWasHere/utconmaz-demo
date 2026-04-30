using UnityEngine;

namespace Utconmaz.Characters {
    public class PatrolPoint : MonoBehaviour {
        [Tooltip("How long actors wait at this patrol point.")] [SerializeField]
        private float waitTime;

        [Tooltip("If enabled, actors face this point's forward direction while waiting here.")] [SerializeField]
        private bool faceHeading;

        public float WaitTime => Mathf.Max(0f, waitTime);
        public bool FaceHeading => faceHeading;
    }
}
