using UnityEngine;

namespace RHC7
{
    /// <summary>Very subtle warm-lamp flicker; keeps the room from looking frozen.</summary>
    [RequireComponent(typeof(Light))]
    public class AmbientLightFlicker : MonoBehaviour
    {
        public float amount = 0.055f;
        public float speed = 1.7f;

        private Light _light;
        private float _baseIntensity;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _seed = Random.value * 97f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed);
            _light.intensity = _baseIntensity * (1f + (n - 0.5f) * 2f * amount);
        }
    }
}
