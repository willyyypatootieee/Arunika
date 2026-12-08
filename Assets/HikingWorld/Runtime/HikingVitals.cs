using UnityEngine;

namespace HikingWorld
{
    /// <summary>Shared exertion; walking always remains available. No camera shake in XR.</summary>
    [RequireComponent(typeof(MountainPlayer), typeof(HikingInput))]
    public sealed class HikingVitals : MonoBehaviour
    {
        public float Stamina { get; private set; } = 1;
        public float Breath { get; private set; }
        public bool Exhausted { get; private set; }
        public bool CanSprint => !Exhausted && Stamina > .02f;
        MountainPlayer player;
        HikingInput input;
        Vector3 previousPosition;
        void Start()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
            previousPosition = player.Position;
        }
        void Update()
        {
            Vector3 delta = player.Position - previousPosition;
            previousPosition = player.Position;
            if (Time.deltaTime <= 0 || input.blockGameplay)
                return;
            bool moving = Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude > .0001f && delta.sqrMagnitude < 25;
            bool exerting = moving && input.Sprint && CanSprint && !player.Fly;
            Stamina = Mathf.Clamp01(Stamina + (exerting ? -.055f : moving ? .025f : .085f) * Time.deltaTime);
            if (Stamina <= .02f)
                Exhausted = true;
            if (Stamina >= .3f)
                Exhausted = false;
            Breath = Mathf.MoveTowards(Breath, exerting ? 1 : 1 - Stamina, Time.deltaTime * .3f);
        }
        public void Recover()
        {
            Stamina = 1;
            Breath = 0;
            Exhausted = false;
        }
        public void Drink()
        {
            Stamina = Mathf.Min(1, Stamina + .3f);
        }
    }
}
