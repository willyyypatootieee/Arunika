using UnityEngine;

namespace HikingWorld
{
    /// <summary>Analytic critically damped pose response; never used on tracked hands.</summary>
    public sealed class HikingHeldMotion
    {
        Vector3 position, velocity, angularVelocity;
        Quaternion rotation;
        bool initialized;
        readonly RaycastHit[] hits = new RaycastHit[16];

        public static void Spring(ref Vector3 value, ref Vector3 speed, Vector3 target, float frequency, float dt)
        {
            float omega = Mathf.Max(.01f, frequency);
            Vector3 error = value - target;
            Vector3 impulse = speed + omega * error;
            float decay = Mathf.Exp(-omega * Mathf.Max(0, dt));
            value = target + (error + impulse * dt) * decay;
            speed = (speed - omega * impulse * dt) * decay;
        }

        public void Reset(Vector3 p, Quaternion q)
        {
            position = p; rotation = q; velocity = angularVelocity = Vector3.zero; initialized = true;
        }

        public void Evaluate(Vector3 target, Quaternion orientation, float dt, bool precise, out Vector3 p, out Quaternion q)
        {
            if (!initialized || Vector3.Distance(position, target) > 1.5f) Reset(target, orientation);
            dt = Mathf.Clamp(dt, 0, .1f);
            Spring(ref position, ref velocity, target, precise ? 38 : 22, dt);
            Quaternion error = rotation * Quaternion.Inverse(orientation);
            if (error.w < 0) error = new Quaternion(-error.x, -error.y, -error.z, -error.w);
            error.ToAngleAxis(out float angle, out var axis);
            Vector3 radians = angle < .001f || axis.sqrMagnitude < .001f ? Vector3.zero : axis.normalized * (angle * Mathf.Deg2Rad);
            Spring(ref radians, ref angularVelocity, Vector3.zero, precise ? 40 : 25, dt);
            rotation = radians.sqrMagnitude < 1e-10f ? orientation : Quaternion.AngleAxis(radians.magnitude * Mathf.Rad2Deg, radians.normalized) * orientation;
            p = position; q = rotation;
        }

        public Vector3 AvoidObstacles(Transform eye, Vector3 target, Transform player, Transform equipment, float radius)
        {
            Vector3 delta = target - eye.position;
            float distance = delta.magnitude;
            if (distance < .001f) return target;
            int count = Physics.SphereCastNonAlloc(eye.position, radius, delta / distance, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float allowed = distance;
            for (int i = 0; i < count; i++)
            {
                var t = hits[i].transform;
                if (t.IsChildOf(player) || (equipment != null && t.IsChildOf(equipment))) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(.16f, hits[i].distance - .035f));
            }
            return eye.position + delta.normalized * allowed;
        }
    }
}
