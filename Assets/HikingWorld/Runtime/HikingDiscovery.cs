using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingAction))]
    public sealed class HikingDiscovery : MonoBehaviour
    {
        public string message = "Viewpoint discovered";
        public Light lightToToggle;
        public bool Discovered { get; private set; }
        public static string LastMessage { get; private set; } = "Welcome to Arunika · follow the ochre trail markers";
        public static int Discoveries { get; private set; }
        public static void Notify(string message)
        {
            LastMessage = message;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            Discoveries = 0;
            LastMessage = "Welcome to Arunika · follow the ochre trail markers";
        }
        void OnEnable()
        {
            GetComponent<HikingAction>().onUse.AddListener(Use);
        }
        void OnDisable()
        {
            GetComponent<HikingAction>().onUse.RemoveListener(Use);
        }
        public void Use()
        {
            if (!Discovered)
            {
                Discovered = true;
                Discoveries++;
            }
            LastMessage = message;
            if (lightToToggle != null)
                lightToToggle.enabled = !lightToToggle.enabled;
        }
    }
}
