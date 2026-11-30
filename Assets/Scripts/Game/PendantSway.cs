using UnityEngine;
using UnityEngine.Rendering;

namespace RHC7
{
    /// <summary>Very slow, tiny sway for the pendant lamps; keeps the room alive without crawling shadows.</summary>
    public class PendantSway : MonoBehaviour
    {
        public float amplitude = 0.45f;
        public float speed = 0.11f;

        [Tooltip("Keep the sway, but stop thin lamp parts from casting moving shadows over the room.")]
        public bool disableChildShadows = true;

        private Quaternion _baseRotation;
        private float _seed;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            _seed = Random.value * 63f;

            if (disableChildShadows)
            {
                foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void Update()
        {
            float t = Time.time * speed;
            float x = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * amplitude;
            float z = (Mathf.PerlinNoise(_seed + 19.7f, t * 0.83f) - 0.5f) * 2f * amplitude;
            transform.localRotation = _baseRotation * Quaternion.Euler(x, 0f, z);
        }
    }
}
