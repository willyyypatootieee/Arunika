using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>Live landmark map printed onto the imported skinned parchment, not a pause menu.</summary>
    public sealed class HikingPhysicalScroll : MonoBehaviour
    {
        HikingAnimatedEquipment equipment;
        MountainPlayer player;
        HikingBookPageSurface surface;
        GameObject stage;
        Camera cameraMap;
        RenderTexture texture;
        Material material;
        HikingRouteMap map;
        Text detail;
        Text[] landmarkLabels;
        float nextRefresh;
        bool reading, pointerHeld;
        Vector2 lastUV, startUV;
        float pinchDistance;
        public float ZoomLevel => map!=null?map.ZoomLevel:1;
        public void Zoom(float factor) { if(map!=null) { map.Zoom(factor); nextRefresh=0; } }
        CursorLockMode previousLock;
        bool previousVisible;
        public bool Ready => surface != null && equipment.IsOpen;

        void Start()
        {
            equipment = GetComponent<HikingAnimatedEquipment>();
            player = FindAnyObjectByType<MountainPlayer>();
            if (player == null) return;
            SkinnedMeshRenderer paper = null;
            foreach (var renderer in equipment.model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (renderer.name == "Scroll_Paper") { paper = renderer; break; }
            if (paper == null) return;
            texture = new RenderTexture(Application.isMobilePlatform ? 2048 : 3072, Application.isMobilePlatform ? 2048 : 3072, 24)
            { name = "Live parchment map", antiAliasing = 4, filterMode = FilterMode.Trilinear, anisoLevel = 8, useMipMap = true, autoGenerateMips = true };
            texture.Create();
            material = new Material(Shader.Find("Arunika/PhysicalScroll"));
            var slots = paper.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = material;
            paper.sharedMaterials = slots;
            surface = paper.gameObject.AddComponent<HikingBookPageSurface>();
            surface.Initialize(paper, texture);
            paper.updateWhenOffscreen = true;
            stage = new GameObject("Scroll map print stage");
            stage.transform.position = new Vector3(14000, 14000, 14000);
            var canvas = new GameObject("Parchment ink", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(stage.transform, false);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1000,1000);
            var background = Box("Parchment", canvas.transform, Vector2.zero, new Vector2(1000,1000));
            background.gameObject.AddComponent<Image>().color = new Color(.91f,.82f,.63f);
            Label(canvas.transform, "PETA PENDAKIAN", new Vector2(0,422), new Vector2(900,70), 54);
            Label(canvas.transform, "U  ·  UTARA", new Vector2(0,350), new Vector2(850,40), 23);
            var area = Box("Landmark map",canvas.transform,new Vector2(0,-5),new Vector2(900,690));
            area.gameObject.AddComponent<RectMask2D>();
            map = Box("Real coordinates",area,Vector2.zero,new Vector2(880,670)).gameObject.AddComponent<HikingRouteMap>();
            map.player = player;
            landmarkLabels = new Text[player.landmarks.Length];
            for (int i = 0; i < landmarkLabels.Length; i++)
                if (player.landmarks[i] != null)
                {
                    landmarkLabels[i] = Label(map.transform,player.landmarks[i].name,Vector2.zero,new Vector2(230,42),30);
                    landmarkLabels[i].color = Color.white;
                    var outline=landmarkLabels[i].gameObject.AddComponent<Outline>();
                    outline.effectColor=new Color(.06f,.10f,.07f,.95f); outline.effectDistance=new Vector2(1.2f,-1.2f);
                    landmarkLabels[i].alignment = TextAnchor.MiddleLeft;
                }
            detail = Label(canvas.transform,"Pilih lokasi · tarik untuk geser",new Vector2(0,-390),new Vector2(900,65),34);
            Label(canvas.transform,"− ZOOM     POSISI SAYA     ZOOM +",new Vector2(0,-454),new Vector2(900,48),32);
            cameraMap = new GameObject("Parchment camera",typeof(Camera)).GetComponent<Camera>();
            cameraMap.transform.SetParent(stage.transform,false);
            cameraMap.transform.localPosition = new Vector3(0,0,-50);
            cameraMap.orthographic = true; cameraMap.orthographicSize = 500;
            cameraMap.nearClipPlane = .1f; cameraMap.farClipPlane = 100;
            cameraMap.cullingMask = 1 << 30; cameraMap.clearFlags = CameraClearFlags.SolidColor;
            cameraMap.backgroundColor = new Color(.91f,.82f,.63f);
            cameraMap.targetTexture = texture; cameraMap.enabled = false;
            canvas.worldCamera = cameraMap;
            foreach (var t in stage.GetComponentsInChildren<Transform>()) t.gameObject.layer = 30;
        }
        static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        static Text Label(Transform parent,string value,Vector2 position,Vector2 size,int fontSize)
        {
            var text = Box(value,parent,position,size).gameObject.AddComponent<Text>();
            text.font = PixelFantasySkin.Font; text.text = value;
            text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter;
            text.font.material.mainTexture.filterMode = FilterMode.Bilinear;
            text.color = new Color(.15f,.22f,.16f); text.raycastTarget = false; return text;
        }
        void LateUpdate()
        {
            if (surface == null || player == null) return;
            bool active = equipment.IsOpen && equipment.IsEquipped;
            if (active != reading)
            {
                reading = active;
                if (reading && !player.XRActive)
                {
                    previousLock = Cursor.lockState; previousVisible = Cursor.visible;
                    Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                }
                else if (!player.XRActive) RestoreCursor();
            }
            if (!active) return;
            if (!player.XRActive) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            // Animation changes the parchment only during opening/closing.
            if (Time.unscaledTime >= nextGeometryRefresh)
            {
                surface.RefreshGeometry();
                nextGeometryRefresh = Time.unscaledTime + .1f;
            }
            if (Keyboard.current != null)
            {
                if(Keyboard.current.rKey.wasPressedThisFrame) map.Recenter();
                if(Keyboard.current.equalsKey.wasPressedThisFrame || Keyboard.current.numpadPlusKey.wasPressedThisFrame) Zoom(1.4f);
                if(Keyboard.current.minusKey.wasPressedThisFrame || Keyboard.current.numpadMinusKey.wasPressedThisFrame) Zoom(1/1.4f);
            }
            var mouse = Mouse.current;
            var touch = Touchscreen.current;
            if(touch!=null)
            {
                int count=0; Vector2 a=default,b=default;
                foreach(var finger in touch.touches) if(finger.press.isPressed) { if(count==0) a=finger.position.ReadValue(); if(count==1) b=finger.position.ReadValue(); count++; }
                if(count>=2)
                {
                    float distance=Vector2.Distance(a,b);
                    if(pinchDistance>1) Zoom(distance/pinchDistance);
                    pinchDistance=distance; pointerHeld=false;
                }
                else pinchDistance=0;
            }
            bool touching = touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame);
            Vector2 screen = touching ? touch.primaryTouch.position.ReadValue() : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool down = touching ? touch.primaryTouch.press.wasPressedThisFrame : mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool up = touching ? touch.primaryTouch.press.wasReleasedThisFrame : mouse != null && mouse.leftButton.wasReleasedThisFrame;
            if (!player.XRActive && pinchDistance==0 && surface.Raycast(player.ActiveCamera.ScreenPointToRay(screen),3,out var uv,out _))
            {
                uv = Vector2.one - uv;
                if (up && pointerHeld && uv.y < .09f)
                {
                    if (uv.x < .32f) map.Zoom(1/1.4f);
                    else if (uv.x > .68f) map.Zoom(1.4f);
                    else map.Recenter();
                    pointerHeld = false;
                }
                if (down) { pointerHeld = true; startUV = lastUV = uv; }
                if (pointerHeld && startUV.y>.12f) { map.PanBy((uv-lastUV)*1000); lastUV = uv; nextRefresh=0; }
                if (up && pointerHeld && Vector2.Distance(startUV,uv)<.025f)
                {
                    int index = map.SelectAtLocal((uv-new Vector2(.5f,.5f))*1000 + new Vector2(0,5));
                    if (index >= 0) detail.text = player.landmarks[index].name + " · " + Mathf.RoundToInt(Vector3.Distance(player.Position,player.landmarks[index].position)) + " m";
                }
            }
            // Scroll while reading even when the cursor is beside the narrow parchment.
            if(!player.XRActive && mouse!=null && !touching && mouse.scroll.ReadValue().y!=0)
                Zoom(Mathf.Pow(1.15f,mouse.scroll.ReadValue().y/120));
            if (up) pointerHeld = false;
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + (pointerHeld ? .05f : .25f);
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < landmarkLabels.Length; i++)
                    if (landmarkLabels[i] != null && map.TryGetMarker(i,out var marker))
                    {
                        landmarkLabels[i].rectTransform.anchoredPosition = marker + new Vector2(106,8);
                        // Keep dense basecamp markers readable; full name is shown after selection.
                        bool visible = i == map.selectedLandmark;
                        if (!visible && i % 5 == 0)
                        {
                            visible = true;
                            for (int j = 0; j < i; j += 5)
                                if (map.TryGetMarker(j,out var other) && Vector2.Distance(marker,other)<110) { visible = false; break; }
                        }
                        landmarkLabels[i].gameObject.SetActive(visible && map.rectTransform.rect.Contains(marker));
                    }
                cameraMap.Render();
            }
        }
        float nextGeometryRefresh;
        void RestoreCursor() { Cursor.lockState = previousLock; Cursor.visible = previousVisible; pointerHeld = false; }
        void OnDisable() { if (reading) RestoreCursor(); reading = false; }
        void OnDestroy()
        {
            if (stage != null) Destroy(stage);
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (material != null) Destroy(material);
        }
    }
}
