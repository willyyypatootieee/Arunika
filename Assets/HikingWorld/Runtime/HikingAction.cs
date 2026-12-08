using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HikingWorld
{
    /// <summary>One action entry point for a desktop use ray and XR select/activate events.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class HikingAction : MonoBehaviour
    {
        public string title = "Explore", hint = "Inspect";
        public UnityEvent onUse = new UnityEvent();
        public float cooldown = .75f;
        public string Feedback { get; private set; }
        float nextUse;
        XRSimpleInteractable interactable;
        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
        }
        void OnEnable()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(Select);
        }
        void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(Select);
        }
        void Select(SelectEnterEventArgs args)
        {
            Use();
        }
        public void Use()
        {
            if (Time.timeScale <= 0 || Time.unscaledTime < nextUse)
                return;
            nextUse = Time.unscaledTime + cooldown;
            Feedback = hint;
            onUse.Invoke();
            HikingDebugHUD.Record(title + " · " + hint);
        }
    }
}
