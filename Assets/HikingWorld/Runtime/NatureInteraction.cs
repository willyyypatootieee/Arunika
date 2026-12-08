using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingAction))]
    public sealed class NatureInteraction : MonoBehaviour
    {
        public enum Activity
        {
            Drink,
            Rest,
            Tree,
            CaveCheckpoint
        }
        public Activity activity;
        [TextArea]
        public string message;
        HikingAction action;
        public bool Visited { get; private set; }
        void Awake()
        {
            action = GetComponent<HikingAction>();
        }
        void OnEnable()
        {
            if (action == null)
                action = GetComponent<HikingAction>();
            action.onUse.AddListener(Use);
        }
        void OnDisable()
        {
            if (action != null)
                action.onUse.RemoveListener(Use);
        }
        void Use()
        {
            Visited = true;
            if (activity == Activity.Rest)
                FindAnyObjectByType<HikingVitals>()?.Recover();
            if (activity == Activity.Drink)
                FindAnyObjectByType<HikingVitals>()?.Drink();
            HikingDiscovery.Notify(message);
            if (activity == Activity.Drink)
                HikingDiscovery.Notify("Water break · refreshed at the lake. " + message);
        }
    }
}
