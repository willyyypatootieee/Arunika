using UnityEngine;

namespace HikingWorld
{
    public static class HikingStance
    {
        static readonly Collider[] overlaps = new Collider[32];
        public static bool HasHeadroom(CharacterController controller, float height)
        {
            float radius = controller.radius * .94f;
            Vector3 center = controller.transform.TransformPoint(controller.center);
            Vector3 foot = center - Vector3.up * (controller.height * .5f);
            int count = Physics.OverlapCapsuleNonAlloc(foot + Vector3.up * (controller.height - radius),
                                                       foot + Vector3.up * (height - radius), radius, overlaps, ~0,
                                                       QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != controller && !overlaps[i].transform.IsChildOf(controller.transform))
                    return false;
            return count < overlaps.Length;
        }
    }
}
