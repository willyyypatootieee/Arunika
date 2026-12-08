using UnityEngine;

namespace HikingWorld
{
    public sealed class WildlifeAgent : MonoBehaviour
    {
        public MountainPlayer player;
        [Min(2)]
        public float wanderRadius = 18;
        public float groundOffset;
        public LayerMask groundMask = 1 << 8;
        public Animator animator;
        [Header("Movement")]
        [Min(.1f)]
        public float walkSpeed = .8f;
        [Min(10)]
        public float turnSpeed = 100;
        Vector3 home, target;
        float nextDecision, nextVisibilityCheck, calmUntil, currentSpeed;
        bool friendly, following, sleeping;
        float lastSimulationTime, nextSimulationTime;
        static readonly int VerticalId = Animator.StringToHash("Vert");
        static readonly int StateId = Animator.StringToHash("State");
        public string State { get; private set; } = "Idle";

        public void Befriend(bool follow)
        {
            friendly = true;
            following = follow;
            calmUntil = Time.time + 3;
            target = transform.position;
            State = "Friendly";
        }
        void Start()
        {
            home = transform.position;
            target = home;
            nextDecision = Time.time + Random.Range(.2f, 1.5f);
            nextVisibilityCheck = Time.time + Random.Range(0, 1f);
            lastSimulationTime = Time.time;
            if (animator != null)
                animator.applyRootMotion = false;
        }
        void Update()
        {
            if (player == null || Time.timeScale <= 0)
                return;
            // Sleeping animals only reconsider distance once a second. Staggered
            // checks avoid all habitats waking on the same frame.
            if (sleeping && Time.time < nextVisibilityCheck) return;
            if (Time.time < nextSimulationTime) return;
            Vector3 toPlayer = player.Position - transform.position;
            toPlayer.y = 0;
            float distanceSquared = toPlayer.sqrMagnitude;
            if (Time.time >= nextVisibilityCheck)
            {
                nextVisibilityCheck = Time.time + 1;
                sleeping = distanceSquared > 22500;
                if (animator != null)
                    animator.enabled = !sleeping;
            }
            if (sleeping)
            {
                State = "Sleeping";
                lastSimulationTime = Time.time;
                return;
            }
            // Keep nearby interaction and followers at full rate. Distant
            // wanderers use bounded 10Hz steps including ground/obstacle checks.
            float dt = Mathf.Min(Time.time-lastSimulationTime, .12f);
            lastSimulationTime = Time.time;
            nextSimulationTime = Time.time + (!following && distanceSquared > 900 ? .1f : 0);
            float distance = Mathf.Sqrt(distanceSquared);
            if (following && distance > 4 && distance < 40 && Time.time > calmUntil)
            {
                target = player.Position;
                State = "Following";
            }
            else if (distance < 3.5f || Time.time < calmUntil)
            {
                target = transform.position;
                State = friendly ? "Friendly" : "Curious";
            }
            else if (Time.time >= nextDecision)
            {
                nextDecision = Time.time + Random.Range(4, 8);
                if (Random.value < .15f)
                {
                    target = transform.position;
                    State = "Grazing";
                    nextDecision = Time.time + Random.Range(1, 2);
                }
                else
                {
                    Vector2 offset =
                        Random.insideUnitCircle.normalized * Random.Range(wanderRadius * .4f, wanderRadius);
                    target = home + new Vector3(offset.x, 0, offset.y);
                    State = "Wandering";
                }
            }
            Vector3 heading = target - transform.position;
            heading.y = 0;
            float desired = heading.sqrMagnitude > .5f ? (following ? walkSpeed * 1.5f : walkSpeed) : 0;
            currentSpeed = Mathf.MoveTowards(currentSpeed, desired, dt * 1.8f);
            if (heading.sqrMagnitude > .02f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading),
                                                              turnSpeed * dt);
            bool moved = false;
            if (currentSpeed > .02f)
            {
                Vector3 step = transform.position + transform.forward * (currentSpeed * dt);
                bool blocked = Physics.SphereCast(transform.position + Vector3.up * .9f, .16f, transform.forward, out _,
                                                  .5f, 1 << 8, QueryTriggerInteraction.Ignore);
                if (!blocked &&
                    Physics.Raycast(step + Vector3.up * 2, Vector3.down, out var hit, 4, groundMask,
                                    QueryTriggerInteraction.Ignore) &&
                    hit.normal.y > .82f && Mathf.Abs(hit.point.y + groundOffset - transform.position.y) < .65f)
                {
                    step.y = hit.point.y + groundOffset;
                    transform.position = step;
                    moved = true;
                }
                else
                {
                    target = transform.position;
                    nextDecision = Time.time + Random.Range(1, 3);
                    currentSpeed = 0;
                }
            }
            if (animator != null)
            {
                animator.SetFloat(VerticalId, moved ? Mathf.Clamp01(currentSpeed / walkSpeed) : 0, .2f, dt);
                animator.SetFloat(StateId, 0, .2f, dt);
            }
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, wanderRadius);
        }
    }
}
