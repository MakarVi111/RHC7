using UnityEngine;

namespace RHC7
{
    /// <summary>Quiet procedural room tone: old wiring hum, soft air and building mass.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientRoomTone : MonoBehaviour
    {
        public float volume = 0.55f;

        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = BuildClip();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = volume;
            _source.Play();
        }

        private static AudioClip BuildClip()
        {
            const int rate = 44100;
            const int seconds = 12;
            int length = rate * seconds;
            int fade = rate / 2;
            float[] data = new float[length];
            float low = 0f;
            float low2 = 0f;
            float brown = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float white = Random.value * 2f - 1f;

                low += (white - low) * 0.0028f;
                low2 += (low - low2) * 0.055f;
                brown = brown * 0.9994f + white * 0.0006f;

                float lfo = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.071f * t + 1.3f);
                float hum = Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.007f
                    + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.0035f;

                data[i] = (low2 * 0.24f + brown * 0.95f + hum) * lfo;
            }

            // Crossfade the tail into the head so the loop has no seam.
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] = Mathf.Lerp(data[i], data[length - fade + i], k);
            }

            float peak = 0.0001f;
            for (int i = 0; i < length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float scale = 0.085f / peak;
            for (int i = 0; i < length; i++) data[i] *= scale;

            var clip = AudioClip.Create("RHC7_RoomTone", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
