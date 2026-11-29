using UnityEngine;

namespace RHC7
{
    /// <summary>Very slow, tiny sway for the pendant lamps; moves shadows and makes the room feel alive.</summary>
    public class PendantSway : MonoBehaviour
    {
        public float amplitude = 0.45f;
        public float speed = 0.11f;

        private Quaternion _baseRotation;
        private float _seed;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            _seed = Random.value * 63f;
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
