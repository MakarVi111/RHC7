using System.Collections;
using UnityEngine;

namespace RHC7
{
    /// <summary>Refreshes one room-wide reflection probe occasionally instead of every frame.</summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public class ReflectionProbeUpdater : MonoBehaviour
    {
        public float initialDelay = 1.5f;
        public float interval = 9f;

        private ReflectionProbe _probe;

        private IEnumerator Start()
        {
            _probe = GetComponent<ReflectionProbe>();
            yield return new WaitForSeconds(initialDelay);
            while (true)
            {
                if (_probe != null && _probe.enabled)
                {
                    _probe.RenderProbe();
                }
                yield return new WaitForSeconds(interval);
            }
        }
    }
}
