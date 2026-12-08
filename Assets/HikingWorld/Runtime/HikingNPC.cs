using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingAction), typeof(WildlifeAgent))]
    public sealed class HikingNPC : MonoBehaviour
    {
        public string displayName;
        [TextArea(2, 5)]
        public string[] dialogue;
        public TextMesh speech;
        public string LastLine { get; private set; }
        public int Conversations { get; private set; }
        WildlifeAgent walker;
        HikingAction action;
        void Awake()
        {
            walker = GetComponent<WildlifeAgent>();
            action = GetComponent<HikingAction>();
        }
        void OnEnable()
        {
            if (action == null)
                action = GetComponent<HikingAction>();
            action.onUse.AddListener(Talk);
        }
        void OnDisable()
        {
            if (action != null)
                action.onUse.RemoveListener(Talk);
        }
        public void Talk()
        {
            if (Time.timeScale <= 0 || dialogue == null || dialogue.Length == 0)
                return;
            LastLine = dialogue[Conversations++ % dialogue.Length];
            walker.Befriend(false);
            if (speech != null)
                speech.gameObject.SetActive(false);
            if (walker.player != null)
                walker.player.GetComponent<HikingSettingsHUD>().OpenDialogue(this);
        }
        public string Reply(int choice)
        {
            LastLine = choice == 0 ? "Ikuti penunjuk jalur menuju pos berikutnya. Kita akan bertemu lagi di atas. " +
                                         "Jangan terburu-buru, ya."
                       : dialogue.Length > 1 ? dialogue[1]
                                             : "Siapkan air, senter, dan pakaian hangat. Beristirahatlah kalau lelah.";
            return LastLine;
        }
    }
}
