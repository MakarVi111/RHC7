using UnityEngine;

namespace RHC7
{
    /// <summary>Soft mechanical tick, synced to the wall clock and positioned in the room.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ClockTickSound : MonoBehaviour
    {
        public float volume = 0.55f;

        private AudioSource _source;
        private AudioClip _tick;
        private int _lastSecond = -1;

        private void Start()
        {
            _source = GetComponent<AudioSource>();
            _tick = BuildTick();
            _source.clip = _tick;
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0.9f;
            _source.dopplerLevel = 0f;
            _source.rolloffMode = AudioRolloffMode.Logarithmic;
            _source.minDistance = 1.2f;
            _source.maxDistance = 16f;
            _source.volume = volume;
            _lastSecond = System.DateTime.Now.Second;
        }

        private void Update()
        {
            if (_source == null || _tick == null) return;
            int second = System.DateTime.Now.Second;
            if (second == _lastSecond) return;
            _lastSecond = second;
            _source.pitch = (second % 2 == 0) ? 1f : 0.94f;
            _source.PlayOneShot(_tick, (second % 2 == 0) ? 0.62f : 0.52f);
        }

        private static AudioClip BuildTick()
        {
            const int rate = 44100;
            int samples = Mathf.RoundToInt(rate * 0.045f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-t * 120f);
                float click = Mathf.Sin(2f * Mathf.PI * 2100f * t) * 0.55f
                    + Mathf.Sin(2f * Mathf.PI * 1350f * t) * 0.25f;
                float body = Mathf.Sin(2f * Mathf.PI * 170f * t) * Mathf.Exp(-t * 55f) * 0.22f;
                data[i] = (click * env + body) * 0.28f;
            }
            var clip = AudioClip.Create("RHC7_ClockTick", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
