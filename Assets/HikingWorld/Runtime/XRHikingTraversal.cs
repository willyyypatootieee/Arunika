using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace HikingWorld
{
    /// <summary>Vertical motion goes through XRI's collision-constrained body transformer.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class XRHikingTraversal : MonoBehaviour
    {
        public MountainPlayer player;
        public XROrigin origin;
        public XRBodyTransformer transformer;
        public CharacterController controller;
        public ContinuousMoveProvider moveProvider;
        public GravityProvider gravityProvider;
        [Min(1)]
        public float sprintMultiplier = 1.65f;
        HikingInput input;
        HikingVitals vitals;
        Transform offset;
        float vertical, crouchOffset, standingOffset, baseSpeed, lastGrounded = -10, bufferedJump = -10;
        bool configured, previousGravity, previousMoveGravity;
        readonly XROriginMovement motion = new XROriginMovement();
        public bool Crouched { get; private set; }
        public void ResetMotion()
        {
            vertical = 0;
            lastGrounded = bufferedJump = -10;
        }
        void Start()
        {
            input = GetComponent<HikingInput>();
            vitals = GetComponent<HikingVitals>();
        }
        void Configure()
        {
            offset = origin.CameraFloorOffsetObject.transform;
            standingOffset = offset.localPosition.y;
            if (moveProvider != null)
            {
                baseSpeed = moveProvider.moveSpeed;
#pragma warning disable CS0618
                if (gravityProvider == null)
                {
                    previousMoveGravity = moveProvider.useGravity;
                    moveProvider.useGravity = false;
                }
#pragma warning restore CS0618
            }
            if (gravityProvider != null)
            {
                previousGravity = gravityProvider.enabled;
                gravityProvider.enabled = false;
            }
            configured = true;
        }
        void Update()
        {
            if (input == null || origin == null || !origin.gameObject.activeInHierarchy || controller == null ||
                transformer == null)
                return;
            if (!configured)
                Configure();
            if (input.blockGameplay || Time.deltaTime <= 0)
                return;
            Vector3 head = origin.Origin.transform.InverseTransformPoint(origin.Camera.transform.position);
            // Physical crouching remains tracked. Button crouch lowers the floor-offset object, not the tracked camera.
            bool crouch = input.Crouch || (crouchOffset > .01f && !HikingStance.HasHeadroom(controller, 1.8f));
            crouchOffset = Mathf.MoveTowards(crouchOffset, crouch ? .65f : 0, 2 * Time.deltaTime);
            var p = offset.localPosition;
            p.y = standingOffset - crouchOffset;
            offset.localPosition = p;
            head = origin.Origin.transform.InverseTransformPoint(origin.Camera.transform.position);
            Crouched = crouch || head.y < 1.25f;
            controller.height = Mathf.Clamp(head.y + .12f, .65f, 2.4f);
            controller.center = new Vector3(head.x, controller.height * .5f, head.z);
            if (moveProvider != null)
                moveProvider.moveSpeed =
                    Crouched
                        ? 1
                        : baseSpeed * (input.Sprint && (vitals == null || vitals.CanSprint) ? sprintMultiplier : 1);
            if (controller.isGrounded)
            {
                lastGrounded = Time.time;
                if (vertical < 0)
                    vertical = -2;
            }
            if (input.Jump)
                bufferedJump = Time.time;
            if (!Crouched && Time.time - bufferedJump < .15f && Time.time - lastGrounded < .12f)
            {
                vertical = 4.4f;
                bufferedJump = lastGrounded = -10;
            }
            if ((controller.collisionFlags & CollisionFlags.Above) != 0 && vertical > 0)
                vertical = 0;
            vertical = Mathf.Max(-25, vertical - 14 * Time.deltaTime);
            motion.motion = Vector3.up * (vertical * Time.deltaTime);
            transformer.QueueTransformation(motion, 50);
        }
        void OnDisable()
        {
            if (!configured)
                return;
            if (offset != null)
            {
                var p = offset.localPosition;
                p.y = standingOffset;
                offset.localPosition = p;
            }
            if (moveProvider != null)
            {
                moveProvider.moveSpeed = baseSpeed;
#pragma warning disable CS0618
                if (gravityProvider == null)
                    moveProvider.useGravity = previousMoveGravity;
#pragma warning restore CS0618
            }
            if (gravityProvider != null)
                gravityProvider.enabled = previousGravity;
            configured = false;
            ResetMotion();
        }
    }
}
