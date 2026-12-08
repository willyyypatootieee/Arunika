using UnityEngine;

namespace HikingWorld
{
    /// <summary>Uses the imported model's own clips; all motion runs on unscaled time so menus can pause.</summary>
    public sealed class HikingAnimatedEquipment : MonoBehaviour
    {
        public enum EquipmentKind { ScrollMap, Torch, Backpack, MenuBook }
        public EquipmentKind kind;
        public GameObject model;
        public AnimationClip openClip, closeClip;
        public AnimationClip[] ambientClips;
        public AnimationClip[] poseClips;
        [Range(0, 1)] public float closedPose;
        [Range(0, 1)] public float openPose = 1;
        public float transitionSeconds = .65f;
        public bool IsOpen { get; private set; }
        public bool IsLit { get; private set; }
        public bool IsEquipped { get; private set; }
        HikingInteractable item;
        HikingSettingsHUD menu;
        Renderer[] fire;
        float pose, nextFlame;
        bool moving;

        void Awake()
        {
            item = GetComponent<HikingInteractable>();
            menu = FindAnyObjectByType<HikingSettingsHUD>();
            if (model == null) model = gameObject;
            // Imported autoplay would fight the explicit equipment poses.
            foreach (var animation in model.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            var flames = new System.Collections.Generic.List<Renderer>();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                if (renderer.name.StartsWith("Flame") || renderer.name.StartsWith("Spark") || renderer.name == "Coals")
                    flames.Add(renderer);
            fire = flames.ToArray();
            SetLit(false);
            Sample(openClip, closedPose);
            SamplePose(closedPose);
            if (kind == EquipmentKind.ScrollMap && GetComponent<HikingPhysicalScroll>() == null)
                gameObject.AddComponent<HikingPhysicalScroll>();
        }

        public bool Use()
        {
            if (menu == null) menu = FindAnyObjectByType<HikingSettingsHUD>();
            switch (kind)
            {
                case EquipmentKind.Torch: SetLit(!IsLit); return true;
                case EquipmentKind.ScrollMap:
                    SetOpen(!IsOpen);
                    return true;
                case EquipmentKind.MenuBook:
                    SetOpen(!IsOpen);
                    if (IsOpen) menu?.OpenPause();
                    else menu?.Begin();
                    return true;
                default: return false;
            }
        }

        public void SetOpen(bool value) { IsOpen = value; moving = true; }
        public void SetEquipped(bool value)
        {
            IsEquipped = value;
            // Wearing a pack is not opening its inventory. The lid follows Open/Close.
            if (kind == EquipmentKind.Backpack || !value) SetOpen(false);
        }
        public void SetLit(bool value)
        {
            IsLit = kind == EquipmentKind.Torch && value;
            if (kind != EquipmentKind.Torch) return;
            item?.SetLight(IsLit);
            if (fire != null) foreach (var renderer in fire) renderer.enabled = IsLit;
        }
        public void OpenSettings() { SetOpen(true); menu?.OpenSettings(); }
        public void Resume() { SetOpen(false); menu?.Begin(); }
        public void ReturnToMainMenu() { menu?.ReturnToTitle(); }
        public void ExitGame() { Application.Quit(); }

        void Update()
        {
            if (kind == EquipmentKind.MenuBook && menu != null &&
                menu.ScreenName == "Trail" && IsOpen) SetOpen(false);
            if (moving)
            {
                pose = Mathf.MoveTowards(pose, IsOpen ? 1 : 0, Time.unscaledDeltaTime / Mathf.Max(.05f, transitionSeconds));
                if (!IsOpen && closeClip != null) Sample(closeClip, 1 - pose);
                else
                {
                    float normalized = Mathf.Lerp(closedPose, openPose, pose);
                    Sample(openClip, normalized);
                    SamplePose(normalized);
                }
                moving = pose != (IsOpen ? 1 : 0);
            }
            if (IsLit && ambientClips != null && Time.unscaledTime >= nextFlame)
            {
                nextFlame = Time.unscaledTime + 1f / 24;
                foreach (var clip in ambientClips)
                    if (clip != null && clip.length > 0) clip.SampleAnimation(model, Time.unscaledTime % clip.length);
            }
        }
        void Sample(AnimationClip clip, float normalized)
        {
            if (clip != null) clip.SampleAnimation(model, Mathf.Clamp01(normalized) * clip.length);
        }
        void SamplePose(float normalized)
        {
            if (poseClips != null)
                foreach (var clip in poseClips) Sample(clip, normalized);
        }
        void OnDisable() { if (kind == EquipmentKind.Torch) SetLit(false); }
    }
}
