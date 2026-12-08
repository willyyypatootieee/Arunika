using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class HeldMotionVerification
    {
        [MenuItem("Tools/Arunika/Repair/Verify held motion springs")]
        public static void Verify()
        {
            Vector3 reference = default;
            foreach (int rate in new[] { 30, 60, 90, 120 })
            {
                Vector3 value = Vector3.zero, velocity = Vector3.zero;
                for (int frame = 0; frame < rate; frame++) HikingHeldMotion.Spring(ref value, ref velocity, Vector3.one, 22, 1f / rate);
                if (Vector3.Distance(value, Vector3.one) > .0001f || velocity.magnitude > .0001f)
                    throw new System.InvalidOperationException("Spring failed to settle at " + rate);
                if (rate == 30) reference = value;
                else if (Vector3.Distance(value, reference) > .00001f)
                    throw new System.InvalidOperationException("Frame-rate dependent spring at " + rate);
            }
            var motion = new HikingHeldMotion();
            motion.Reset(Vector3.zero, Quaternion.Euler(0, 179, 0));
            Quaternion target = Quaternion.Euler(0, -179, 0);
            for (int i = 0; i < 120; i++) motion.Evaluate(Vector3.one, target, 1f/120, false, out _, out _);
            motion.Evaluate(Vector3.one, target, 1f/120, false, out var p, out var q);
            if (Vector3.Distance(p, Vector3.one) > .001f || Quaternion.Angle(q, target) > .01f)
                throw new System.InvalidOperationException("Quaternion wrap or position settling failed.");
            Debug.Log("HELD MOTION PASS: 30/60/90/120 Hz analytic settling and quaternion 179/-179 wrap.");
        }
    }
}
