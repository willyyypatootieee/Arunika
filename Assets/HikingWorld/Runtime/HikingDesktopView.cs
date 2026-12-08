using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    // Only changes the rendered desktop/mobile view. The locomotion/aim rig and
    // XR camera are never reparented or spring-filtered.
    [DefaultExecutionOrder(200)]
    public sealed class HikingDesktopView : MonoBehaviour
    {
        MountainPlayer player;
        Camera follow;
        HikingPlayerAvatar avatar;
        Renderer[] body;
        UnityEngine.Rendering.ShadowCastingMode[] modes;
        public bool ThirdPerson { get; private set; }
        public void Toggle() { if(player!=null && !player.XRActive) ThirdPerson=!ThirdPerson; }
        void Start()
        {
            player=GetComponent<MountainPlayer>();
            var go=new GameObject("Desktop third-person camera"); go.transform.SetParent(transform,false);
            follow=go.AddComponent<Camera>(); follow.CopyFrom(player.desktopCamera); follow.enabled=false;
            avatar=FindAnyObjectByType<HikingPlayerAvatar>();
            if(avatar!=null)
            {
                body=avatar.character.GetComponentsInChildren<Renderer>(true);
                modes=new UnityEngine.Rendering.ShadowCastingMode[body.Length];
                for(int i=0;i<body.Length;i++) modes[i]=body[i].shadowCastingMode;
            }
        }
        void LateUpdate()
        {
            if(player==null || follow==null) return;
            var keyboard=Keyboard.current;
            if(!player.XRActive && HikingBindings.Down(12) && !GetComponent<HikingInput>().blockGameplay) Toggle();
            var menu=GetComponent<HikingSettingsHUD>();
            bool reading=player.InventoryOpen || player.ReadingScroll || (menu!=null && menu.ScreenName!="Trail");
            bool visible=ThirdPerson && !player.XRActive && !reading;
            follow.enabled=visible;
            if(!player.XRActive) player.desktopCamera.enabled=!visible;
            if(body!=null) for(int i=0;i<body.Length;i++) if(body[i]!=null)
                body[i].shadowCastingMode=visible?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            if(!visible) return;
            var eye=player.desktopCamera.transform;
            Vector3 pivot=eye.position-Vector3.up*.25f;
            Vector3 offset=eye.rotation*new Vector3(.45f,.25f,-2.6f);
            float distance=offset.magnitude;
            if(Physics.SphereCast(pivot,.18f,offset/distance,out var hit,distance,~0,QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(player.transform) && (avatar==null || !hit.transform.IsChildOf(avatar.character.transform)))
                distance=Mathf.Max(.3f,hit.distance-.08f);
            follow.transform.SetPositionAndRotation(pivot+offset.normalized*distance,eye.rotation);
        }
        void OnDestroy() { if(follow!=null) Destroy(follow.gameObject); }
    }
}
