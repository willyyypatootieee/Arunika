using UnityEngine;

namespace HikingWorld
{
    public sealed class TrailObstacle : MonoBehaviour
    {
        public bool crouch;
        public Vector3 approach, exit;
        public BoxCollider obstacle;
        public string route;
        MountainPlayer player;
        float nextCheck;
        bool announced;
        void Start()
        {
            player = FindAnyObjectByType<MountainPlayer>();
        }
        void Update()
        {
            if (player == null || Time.time < nextCheck)
                return;
            nextCheck = Time.time + .5f;
            float distance = Vector3.Distance(player.Position, obstacle.bounds.center);
            if (distance < 7 && !announced)
            {
                announced = true;
                HikingDiscovery.Notify(crouch ? "Fallen trunk · crouch under, or take the clear side."
                                              : "Fallen trunk · jump over, or take the clear side.");
            }
            if (distance > 15)
                announced = false;
        }
    }
}
