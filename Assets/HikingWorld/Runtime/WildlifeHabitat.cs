using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Proximity-enabled authored wildlife keeps distant animators, colliders and Update loops asleep.</summary>
    public sealed class WildlifeHabitat : MonoBehaviour
    {
        public MountainPlayer player;
        public GameObject[] residents;
        [Min(20)]
        public float activationDistance = 105;
        float nextCheck;
        readonly HashSet<GameObject> awakeResidents = new HashSet<GameObject>();
        void Start()
        {
            Evaluate();
        }
        void Update()
        {
            if (player == null || Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + 1.2f;
            Evaluate();
        }
        void Evaluate()
        {
            if (residents == null || player == null)
                return;
            foreach (var animal in residents)
            {
                if (animal == null)
                    continue;
                float range = activationDistance + (awakeResidents.Contains(animal) ? 20 : 0);
                bool active = (animal.transform.position - player.Position).sqrMagnitude < range * range;
                if (animal.activeSelf != active)
                    animal.SetActive(active);
                if (active)
                    awakeResidents.Add(animal);
                else
                    awakeResidents.Remove(animal);
            }
        }
        void OnDisable()
        {
            if (residents == null)
                return;
            foreach (var animal in residents)
                if (animal != null)
                    animal.SetActive(true);
            awakeResidents.Clear();
        }
    }
}
