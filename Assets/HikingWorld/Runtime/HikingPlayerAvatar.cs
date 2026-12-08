using UnityEngine;

namespace HikingWorld
{
    public sealed class HikingPlayerAvatar : MonoBehaviour
    {
        public MountainPlayer player;
        public HikingCharacter character;
        Animator animator;
        Vector3 previous;
        void Start()
        {
            character.Load();
            character.FirstPersonHead();
            animator = character.GetComponent<Animator>();
            if(animator!=null && animator.isHuman && character.GetComponent<HikingEquipmentHands>()==null)
            {
                var hands=character.gameObject.AddComponent<HikingEquipmentHands>();
                hands.player=player; hands.animator=animator;
            }
            previous = player.Position;
        }
        void LateUpdate()
        {
            if (player == null || player.ActiveCamera == null)
                return;
            var eye = player.ActiveCamera.transform;
            var feet = player.desktopRig.activeSelf
                           ? player.desktopRig.transform.position
                           : new Vector3(eye.position.x, player.xrRig.transform.position.y, eye.position.z);
            var forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            character.transform.SetPositionAndRotation(feet - forward * .10f,
                                                       Quaternion.Euler(0, eye.eulerAngles.y, 0));
            float speed = Time.deltaTime > 0 ? Vector3.Distance(player.Position, previous) / Time.deltaTime : 0;
            previous = player.Position;
            if (animator != null && Time.deltaTime > 0)
            {
                animator.SetFloat("Vert", Mathf.Clamp01(speed / 3.7f), .15f, Time.deltaTime);
                animator.SetFloat("State", speed > 4.5f ? 1 : 0);
            }
        }
    }
}
