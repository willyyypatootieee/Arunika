using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingAction))]
    public sealed class ExpeditionTask : MonoBehaviour
    {
        public enum Kind
        {
            Litter,
            Wildlife,
            Bridge,
            Cave,
            Rest,
            Dawn
        }
        public Kind kind;
        public HikingExpedition expedition;
        public bool Completed { get; private set; }
        HikingAction action;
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
        public void Use()
        {
            if (expedition == null || Time.timeScale <= 0)
                return;
            bool rest = kind == Kind.Rest || kind == Kind.Dawn;
            if (Completed && !rest)
            {
                HikingDiscovery.Notify("Already recorded in your field notes.");
                return;
            }
            switch (kind)
            {
            case Kind.Litter:
                expedition.CollectLitter(this);
                break;
            case Kind.Wildlife:
                expedition.ObserveAnimal(this);
                break;
            case Kind.Bridge:
                expedition.SurveyBridge(this);
                break;
            case Kind.Cave:
                expedition.VisitCave();
                break;
            case Kind.Rest:
                expedition.RestUntil(4.75f);
                break;
            case Kind.Dawn:
                expedition.RestUntil(5.75f);
                break;
            }
            Completed = true;
            if (kind == Kind.Litter)
                gameObject.SetActive(false);
        }
    }
}
