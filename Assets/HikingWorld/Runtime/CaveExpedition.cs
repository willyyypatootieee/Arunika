using UnityEngine;

namespace HikingWorld
{
    /// <summary>Ordered cave challenge shared by desktop and XR marker interactions.</summary>
    public sealed class CaveExpedition : MonoBehaviour
    {
        public static int Stage { get; private set; }
        public static bool Completed => Stage == 3;
        [Range(0, 2)]
        public int checkpoint;
        HikingAction action;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetProgress()
        {
            Stage = 0;
        }
        void Awake()
        {
            action = GetComponent<HikingAction>();
        }
        void OnEnable()
        {
            if (action == null)
                action = GetComponent<HikingAction>();
            if (action != null)
                action.onUse.AddListener(Visit);
        }
        void OnDisable()
        {
            if (action != null)
                action.onUse.RemoveListener(Visit);
        }
        void Visit()
        {
            if (Completed)
            {
                HikingDiscovery.Notify("Gua Embun expedition completed · all three markers recorded.");
                return;
            }
            if (checkpoint != Stage)
            {
                HikingDiscovery.Notify("Find the previous amber marker first · expedition " + Stage + " / 3");
                return;
            }
            Stage++;
            HikingDiscovery.Notify(Stage == 3
                                       ? "Gua Embun completed · you crossed the narrow ledge and found the exit token."
                                       : "Gua Embun · marker " + Stage + " / 3 recorded. Follow the amber lamps.");
        }
    }
}
