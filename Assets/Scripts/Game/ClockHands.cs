using UnityEngine;
using UnityEngine.Rendering;

namespace RHC7
{
    /// <summary>Moves the workshop clock hands with real local time.</summary>
    public class ClockHands : MonoBehaviour
    {
        public Transform hourHand;
        public Transform minuteHand;
        public Transform secondHand;

        [Tooltip("Moving hands cast ticking shadows on the clock face; keep the motion, drop those shadows.")]
        public bool disableHandShadows = true;

        private void Awake()
        {
            if (!disableHandShadows) return;
            DisableShadows(hourHand);
            DisableShadows(minuteHand);
            DisableShadows(secondHand);
        }

        private static void DisableShadows(Transform hand)
        {
            if (hand == null) return;
            foreach (var renderer in hand.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Update()
        {
            System.DateTime now = System.DateTime.Now;
            float hour = now.Hour % 12 + now.Minute / 60f;
            float minute = now.Minute + now.Second / 60f;
            float second = now.Second;

            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, hour * 30f);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, minute * 6f);
            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, second * 6f);
        }
    }
}
