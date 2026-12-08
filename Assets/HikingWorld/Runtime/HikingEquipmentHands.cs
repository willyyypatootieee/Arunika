using UnityEngine;
using UnityEngine.XR;

namespace HikingWorld
{
    /// <summary>Humanoid arm reach after animation. XR targets are unfiltered controller poses.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class HikingEquipmentHands : MonoBehaviour
    {
        public MountainPlayer player;
        public Animator animator;
        public Vector3 fingerCurlAxis=Vector3.forward;
        readonly Transform[] left=new Transform[3],right=new Transform[3];
        bool ready;
        HikingPhysicalBook book;
        readonly Transform[,] fingers=new Transform[2,15];
        readonly Quaternion[,] relaxed=new Quaternion[2,15];
        static readonly HumanBodyBones[] FingerBones={
            HumanBodyBones.LeftThumbProximal,HumanBodyBones.LeftThumbIntermediate,HumanBodyBones.LeftThumbDistal,
            HumanBodyBones.LeftIndexProximal,HumanBodyBones.LeftIndexIntermediate,HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal,HumanBodyBones.LeftMiddleIntermediate,HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal,HumanBodyBones.LeftRingIntermediate,HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal,HumanBodyBones.LeftLittleIntermediate,HumanBodyBones.LeftLittleDistal,
            HumanBodyBones.RightThumbProximal,HumanBodyBones.RightThumbIntermediate,HumanBodyBones.RightThumbDistal,
            HumanBodyBones.RightIndexProximal,HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal,HumanBodyBones.RightRingIntermediate,HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal,HumanBodyBones.RightLittleIntermediate,HumanBodyBones.RightLittleDistal };
        void Start()
        {
            if(animator==null || !animator.isHuman) return;
            left[0]=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            left[1]=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            left[2]=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            right[0]=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            right[1]=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            right[2]=animator.GetBoneTransform(HumanBodyBones.RightHand);
            ready=left[0]!=null && left[1]!=null && left[2]!=null && right[0]!=null && right[1]!=null && right[2]!=null;
            for(int side=0;side<2;side++) for(int i=0;i<15;i++)
            {
                var bone=animator.GetBoneTransform(FingerBones[side*15+i]); fingers[side,i]=bone;
                if(bone!=null) relaxed[side,i]=bone.localRotation;
            }
        }
        void LateUpdate()
        {
            if(!ready || player==null || player.ActiveCamera==null) return;
            if(!player.XRActive)
            {
                if(book==null) book=player.GetComponent<HikingPhysicalBook>();
                if(book!=null && book.TryGetSupportPose(false,out var leftPosition,out var leftRotation)) Solve(left,leftPosition,leftRotation);
                if(book!=null && book.TryGetSupportPose(true,out var rightPosition,out var rightRotation)) Solve(right,rightPosition,rightRotation);
                return;
            }
            var origin=player.ActiveCamera.transform.parent; if(origin==null) return;
            ReachTracked(left,XRNode.LeftHand,origin);
            ReachTracked(right,XRNode.RightHand,origin);
            Curl(0,XRNode.LeftHand); Curl(1,XRNode.RightHand);
        }
        void Curl(int side,XRNode node)
        {
            var device=InputDevices.GetDeviceAtXRNode(node);
            if(!device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) || !tracked) return;
            device.TryGetFeatureValue(CommonUsages.grip,out float grip);
            device.TryGetFeatureValue(CommonUsages.trigger,out float trigger);
            for(int i=0;i<15;i++)
            {
                if(fingers[side,i]==null) continue;
                float amount=i>=3 && i<6?trigger:grip;
                float angle=i<3?22: i%3==0?55:70;
                fingers[side,i].localRotation=relaxed[side,i]*Quaternion.AngleAxis((side==0?1:-1)*angle*amount,fingerCurlAxis);
            }
        }
        static void ReachTracked(Transform[] arm,XRNode node,Transform origin)
        {
            var device=InputDevices.GetDeviceAtXRNode(node);
            if(!device.isValid || !device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) || !tracked ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition,out var position) || !device.TryGetFeatureValue(CommonUsages.deviceRotation,out var rotation)) return;
            Solve(arm,origin.TransformPoint(position),origin.rotation*rotation);
        }
        public static void Solve(Transform[] arm,Vector3 target,Quaternion rotation)
        {
            Vector3 shoulder=arm[0].position,elbow=arm[1].position,wrist=arm[2].position;
            float upper=Vector3.Distance(shoulder,elbow),lower=Vector3.Distance(elbow,wrist);
            Vector3 direction=target-shoulder; float distance=direction.magnitude;
            if(distance<.0001f || upper<.0001f || lower<.0001f) return;
            direction/=distance;
            distance=Mathf.Clamp(distance,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
            Vector3 bend=Vector3.ProjectOnPlane(elbow-shoulder,direction).normalized;
            if(bend.sqrMagnitude<.1f) bend=Vector3.ProjectOnPlane(Vector3.down,direction).normalized;
            float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
            Vector3 desiredElbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            arm[0].rotation=Quaternion.FromToRotation(elbow-shoulder,desiredElbow-shoulder)*arm[0].rotation;
            arm[1].rotation=Quaternion.FromToRotation(arm[2].position-arm[1].position,target-arm[1].position)*arm[1].rotation;
            arm[2].rotation=rotation;
        }
    }
}
