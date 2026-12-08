using UnityEngine;

namespace HikingWorld
{
    public sealed class EnvironmentZone : MonoBehaviour
    {
        public string regionName;
        [Min(1)]
        public float radius = 80;
        [Range(0, 1)]
        public float wind = .3f;
        public AudioClip ambience;
        [Range(0, 1)]
        public float volume = .25f;
        public float Weight(Vector3 point) => Mathf.SmoothStep(0, 1,
                                                               1 - Vector3.Distance(point, transform.position) /
                                                                       radius);
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.4f, .8f, 1, .25f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
