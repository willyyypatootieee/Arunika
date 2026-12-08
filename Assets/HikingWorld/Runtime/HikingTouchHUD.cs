using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingInput))]
    public sealed class HikingTouchHUD : MonoBehaviour
    {
        HikingInput input;
        MountainPlayer player;
        GameObject root, controls;
        RectTransform safe;
        Font font;
        Rect lastSafe;
        Text stance;
        Button backpackButton;
        Text backpackLabel;
        HikingBackpack backpack;
        float nextBackpackSearch;
        void Start()
        {
            input = GetComponent<HikingInput>();
            player = GetComponent<MountainPlayer>();
            if (!input.TouchControls || !player.desktopRig.activeSelf)
            {
                enabled = false;
                return;
            }
            if (EventSystem.current == null)
            {
                var events = new GameObject("Touch EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform);
            }
            // Scene-authored XR/legacy modules can survive into desktop gameplay.
            // Always bind touchscreen actions, even when an EventSystem already exists.
            var eventSystem = EventSystem.current;
            if (eventSystem == null) eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem != null)
            {
                foreach (var existingModule in eventSystem.GetComponents<BaseInputModule>())
                    if (!(existingModule is InputSystemUIInputModule)) existingModule.enabled = false;
                var module = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
                module.pointerBehavior = UIPointerBehavior.AllPointersAsIs;
                module.enabled = true;
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("Trail touch HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            safe = Rect("Safe area", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controls =
                Rect("Gameplay controls", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var look = Control("Drag to look", controls.transform, new Vector2(.38f, .24f), new Vector2(1, 1),
                               Vector2.zero, Vector2.zero, HikingTouchControl.Command.Look, new Color(0, 0, 0, 0));
            var stick =
                Control("MOVE", controls.transform, Vector2.zero, Vector2.zero, new Vector2(108, 112),
                        new Vector2(152, 152), HikingTouchControl.Command.Move, new Color(.04f, .10f, .08f, .55f));
            var thumb = Rect("Thumb", stick.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero,
                             new Vector2(48, 48));
            thumb.gameObject.AddComponent<Image>().color = new Color(.8f, .75f, .5f, .8f);
            thumb.GetComponent<Image>().raycastTarget = false;
            stick.thumb = thumb;
            Button("JUMP", new Vector2(-60, 80), HikingTouchControl.Command.Jump);
            stance = Button("CROUCH", new Vector2(-166, 80), HikingTouchControl.Command.Crouch);
            Button("USE / DROP", new Vector2(-60, 154), HikingTouchControl.Command.Use);
            Button("ACTIVATE", new Vector2(-166, 154), HikingTouchControl.Command.Activate);
            Button("PUSH", new Vector2(-60, 228), HikingTouchControl.Command.Push);
            Button("PULL", new Vector2(-166, 228), HikingTouchControl.Command.Pull);
            var sprint =
                Control("BRISK", controls.transform, Vector2.zero, Vector2.zero, new Vector2(110, 224),
                        new Vector2(120, 54), HikingTouchControl.Command.Sprint, new Color(.04f, .10f, .08f, .7f));
            Label(sprint.transform, "BRISK");
            var view=Rect("Switch perspective",controls.transform,new Vector2(1,1),new Vector2(1,1),new Vector2(-62,-54),new Vector2(104,48));
            view.gameObject.AddComponent<Image>().color=new Color(.04f,.10f,.08f,.8f);
            view.gameObject.AddComponent<Button>().onClick.AddListener(()=>player.GetComponent<HikingDesktopView>()?.Toggle());
            Label(view,"FPP / TPP");
            // Outside Gameplay controls: the close action must remain available
            // when inspecting the bag disables movement/look controls.
            var pack=Rect("Backpack touch toggle",safe,new Vector2(1,1),new Vector2(1,1),new Vector2(-190,-54),new Vector2(128,52));
            pack.gameObject.AddComponent<Image>().color=new Color(.04f,.10f,.08f,.9f);
            backpackButton=pack.gameObject.AddComponent<Button>();
            backpackButton.onClick.AddListener(()=> { if(backpack!=null) backpack.ToggleInventory(); });
            backpackLabel=Label(pack,"RANSEL");
            AddIcon(pack,7,backpackLabel);
            // The shared expedition HUD owns menu/journal buttons, avoiding overlapping touch targets.
        }
        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position,
                                  Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.anchoredPosition = position;
            r.sizeDelta = size;
            return r;
        }
        HikingTouchControl Control(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position,
                                   Vector2 size, HikingTouchControl.Command command, Color color)
        {
            var rect = Rect(name, parent, min, max, position, size);
            rect.gameObject.AddComponent<Image>().color = color;
            var control = rect.gameObject.AddComponent<HikingTouchControl>();
            control.command = (HikingTouchControl.Command)PlayerPrefs.GetInt("Arunika.Touch."+name,(int)command);
            control.input = input;
            control.player = player;
            return control;
        }
        Text Label(Transform parent, string value)
        {
            var rect = Rect("Label", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 15;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.color = new Color(.94f, .92f, .82f);
            text.raycastTarget = false;
            return text;
        }
        Text Button(string value, Vector2 p, HikingTouchControl.Command command)
        {
            var label=Label(Control(value, controls.transform, new Vector2(1, 0), new Vector2(1, 0), p,
                                 new Vector2(98, 62), command, new Color(.04f, .10f, .08f, .8f))
                              .transform,
                          value);
            AddIcon(label.transform.parent, command==HikingTouchControl.Command.Activate?0:
                command==HikingTouchControl.Command.Use?3:
                command==HikingTouchControl.Command.Jump?8:
                command==HikingTouchControl.Command.Crouch?9:
                command==HikingTouchControl.Command.Push?10:11,label);
            return label;
        }
        void AddIcon(Transform parent,int kind,Text label)
        {
            var rect=Rect("Action icon",parent,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-18),new Vector2(24,24));
            var icon=rect.gameObject.AddComponent<EquipmentIcon>();
            icon.kind=kind; icon.color=new Color(.94f,.84f,.59f); icon.raycastTarget=false;
            label.rectTransform.anchorMin=Vector2.zero;
            label.rectTransform.anchorMax=new Vector2(1,.40f);
            label.fontSize=11;
        }
        void Update()
        {
            if (root == null)
                return;
            if (Screen.safeArea != lastSafe)
            {
                lastSafe = Screen.safeArea;
                safe.anchorMin = lastSafe.min / new Vector2(Screen.width, Screen.height);
                safe.anchorMax = lastSafe.max / new Vector2(Screen.width, Screen.height);
            }
            controls.SetActive(!player.TravelMenu && !player.InventoryOpen && !input.blockGameplay);
            if(Time.unscaledTime>=nextBackpackSearch)
            {
                nextBackpackSearch=Time.unscaledTime+1;
                if(backpack==null) backpack=FindAnyObjectByType<HikingBackpack>();
            }
            var menu=player.GetComponent<HikingSettingsHUD>();
            backpackButton.gameObject.SetActive(backpack!=null && backpack.IsWorn &&
                (backpack.IsOpen || (!player.TravelMenu && (menu==null || menu.ScreenName=="Trail"))));
            backpackButton.interactable=backpack!=null && !backpack.IsTransitioning;
            backpackLabel.text=backpack!=null && backpack.IsOpen?"TUTUP RANSEL":"RANSEL";
            stance.text = player.IsCrouched ? "STAND" : "CROUCH";
        }
        void OnDestroy()
        {
            if (root != null)
                Destroy(root);
        }
    }
}
