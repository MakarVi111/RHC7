using UnityEngine;

namespace RHC7
{
    /// <summary>Moves the workshop clock hands with real local time.</summary>
    public class ClockHands : MonoBehaviour
    {
        public Transform hourHand;
        public Transform minuteHand;
        public Transform secondHand;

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
