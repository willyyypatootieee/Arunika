using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>One shared journal canvas rendered onto the imported, morph-animated paper.</summary>
    public sealed class HikingPhysicalBook : MonoBehaviour
    {
        public enum BookState { Unequipped, Equipping, Closed, Opening, Open, TurningPageForward, TurningPageBackward, Closing, Unequipping }
        public BookState State { get; private set; }
        public bool Ready => State == BookState.Open;
        public bool TryGetSupportPose(bool right,out Vector3 position,out Quaternion rotation)
        {
            position=default; rotation=Quaternion.identity;
            if(model==null || !model.activeSelf || !Ready) return false;
            foreach(var surface in surfaces)
            {
                bool onRight=model.transform.InverseTransformPoint(surface.GetComponent<Renderer>().bounds.center).x>0;
                if(onRight!=right || !surface.TryGetWorldPoint(new Vector2(.8f,.08f),out position)) continue;
                position+=player.ActiveCamera.transform.forward*.10f-player.ActiveCamera.transform.up*.045f;
                rotation=model.transform.rotation*Quaternion.Euler(0,right?90:-90,90);
                return true;
            }
            return false;
        }
        public bool TryGetPrintedRay(Vector2 spreadUV, out Ray ray)
        {
            ray = default;
            if (!Ready) return false;
            bool found = false; float closest = float.MaxValue;
            foreach (var surface in surfaces)
            {
                bool right = model.transform.InverseTransformPoint(surface.GetComponent<Renderer>().bounds.center).x > 0;
                if (right != (spreadUV.x >= .5f)) continue;
                Vector2 uv = new Vector2(right ? (spreadUV.x - .5f) * 2 : 1 - spreadUV.x * 2, spreadUV.y);
                if (!surface.TryGetWorldPoint(uv, out var point)) continue;
                Vector3 eye = player.ActiveCamera.transform.position;
                float distance = (point-eye).sqrMagnitude;
                if (distance < closest) { closest = distance; ray = new Ray(eye, (point - eye).normalized); found = true; }
            }
            return found;
        }
        HikingAnimatedEquipment source;
        MountainPlayer player;
        GameObject model, stage;
        Transform originalParent;
        RectTransform sheet;
        Canvas pageCanvas;
        Camera renderCamera;
        RenderTexture texture;
        RenderTexture outgoingPrint,incomingPrint;
        bool[] originSides, destinationSides;
        public double LastPrintPreparationMilliseconds { get; private set; }
        public double LastPrintRenderMilliseconds { get; private set; }
        void AllocateTurningPrints()
        {
            if(outgoingPrint!=null) return;
            outgoingPrint=new RenderTexture(1536,1088,0) { name="Outgoing paper print",filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true };
            incomingPrint=new RenderTexture(1536,1088,0) { name="Incoming paper reverse",filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true };
            outgoingPrint.Create(); incomingPrint.Create();
        }
        bool separatePrints;
        public bool HasSeparateTurningPrints => separatePrints;
        void PrepareTurningPrints(int origin,int destination)
        {
            if(onSpreadChanged==null || !pageCanvas.gameObject.activeSelf) return;
            double started=Time.realtimeSinceStartupAsDouble;
            AllocateTurningPrints();
            // The live print was already rendered while idle or after the last
            // pointer edit. Do not force a third full canvas rebuild per turn.
            Graphics.Blit(texture,outgoingPrint);
            try
            {
                onSpreadChanged(destination);
                // Resolve layout after activating the destination, before the
                // camera snapshots it. The snapshot and pose share one turn ID.
                LayoutRebuilder.ForceRebuildLayoutImmediate(sheet);
                Render(); Graphics.Blit(texture,incomingPrint);
            }
            finally { onSpreadChanged(origin); }
            // Capture side ownership at the endpoints, never from the moving
            // sheet centre (which crosses the spine halfway through a turn).
            SamplePrintPose(Poses[origin]);
            for(int i=0;i<surfaces.Count;i++) originSides[i]=SurfaceOnRight(surfaces[i]);
            SamplePrintPose(Poses[destination]);
            for(int i=0;i<surfaces.Count;i++) destinationSides[i]=SurfaceOnRight(surfaces[i]);
            SamplePrintPose(sampleTime);
            for(int i=0;i<surfaces.Count;i++)
            {
                var surface=surfaces[i];
                bool moving=originSides[i]!=destinationSides[i];
                bool incoming=!moving && originSides[i]==(Poses[destination]>Poses[origin]);
                surface.SetPrintSides(originSides[i],destinationSides[i]);
                surface.SetPrints(incoming?incomingPrint:outgoingPrint,incomingPrint,moving);
            }
            separatePrints=true;
            LastPrintPreparationMilliseconds=(Time.realtimeSinceStartupAsDouble-started)*1000;
        }
        bool SurfaceOnRight(HikingBookPageSurface surface) =>
            // Renderer.bounds can lag a manually sampled skinned pose until
            // culling. Bake the endpoint geometry, not last frame's bounds.
            model.transform.InverseTransformPoint(surface.SampleWorldCenter()).x>0;
        void SamplePrintPose(float time)
        {
            source.openClip.SampleAnimation(model,time);
            if(source.poseClips!=null) foreach(var clip in source.poseClips) if(clip!=null) clip.SampleAnimation(model,time);
        }
        void RestoreLivePrint()
        {
            foreach(var surface in surfaces)
            {
                bool right=SurfaceOnRight(surface);
                surface.SetPrintSides(right,right);
                surface.SetPrints(texture,texture,false);
            }
            separatePrints=false;
        }
        GraphicRaycaster raycaster;
        readonly List<RaycastResult> results = new List<RaycastResult>();
        readonly List<HikingBookPageSurface> surfaces = new List<HikingBookPageSurface>();
        readonly List<Material> materials = new List<Material>();
        SkinnedMeshRenderer[] papers;
        PointerEventData pointer;
        GameObject pressed, hovered, dragged;
        Vector2 lastPoint, pressPoint;
        float progress, sampleTime = 4.9f, fromTime, toTime, nextRender;
        System.Action pending;
        System.Action closeWhenReady;
        bool requested, dragging;
        int oldMask;
        float lastSample = -1;
        public int CurrentSpread => spread;
        public const int SpreadCount=6;
        int queuedTurn;
        bool pageDownHeld, pageUpHeld;
        float turnDuration=.48f;
        bool IsTurning => State==BookState.TurningPageForward || State==BookState.TurningPageBackward;
#if UNITY_EDITOR
        // Deterministic capture hook: samples the real turn's pose and materials,
        // without waiting for Editor scheduling or advancing the gameplay state.
        public bool PreviewTurnPose(float fraction)
        {
            if(!IsTurning || cornerDragging) return false;
            float time=Mathf.Lerp(fromTime,toTime,Mathf.SmoothStep(0,1,Mathf.Clamp01(fraction)));
            SamplePrintPose(time);
            foreach(var surface in surfaces) surface.RefreshGeometry();
            return true;
        }
#endif
        public System.Action<int> onSpreadChanged;
        public void TurnPage(int direction)
        {
            if(direction==0) return;
            direction=direction>0?1:-1;
            if (!Ready)
            {
                if(IsTurning && !cornerDragging && closeWhenReady==null) queuedTurn=direction;
                return;
            }
            int next = Mathf.Clamp(spread + direction, 0, Poses.Length - 1);
            if (next == spread) return;
            PrepareTurningPrints(spread,next);
            fromTime = Poses[spread]; toTime = Poses[next]; spread = next;
            State = direction > 0 ? BookState.TurningPageForward : BookState.TurningPageBackward;
            turnDuration=.48f; progress = 0; ClearPointer();
        }
        // The imported model has four usable leaf poses. Reuse the final two in reverse
        // for six logical spreads; do not invent unsupported animation keyframes.
        static readonly float[] Poses = { 4.9f, 7.4f, 11.3f, 17.541f, 11.3f, 7.4f };
        int spread;
        [Header("Physical reading pose (metres / degrees)")]
        float desktopDistanceScale = 1;
        public Vector3 readingOffset = new Vector3(.005f, .015f, .49f);
        public Vector3 readingAngles = new Vector3(-72, -5, -3);
        public float physicalScale = .165f;
        readonly HikingHeldMotion heldMotion = new HikingHeldMotion();
        Vector3 xrStoredPosition;
        Quaternion xrStoredRotation;
        bool xrPoseAvailable;
        HikingXRPocketBook pocketBook;
        float inspectScale = 1;
        Vector2 touchPosition;
        float pinchDistance;
        bool cornerDragging, cornerReturning;
        bool swipeStartedOnPaper;
        int cornerOrigin, cornerDestination;
        Vector2 cornerStart;
        float cornerAmount;
        Quaternion snapshotRotation;
        Vector3 snapshotPosition;
        bool snapshotPose;
        Mesh correctedCover;

        public bool Initialize(HikingAnimatedEquipment equipment, MountainPlayer owner, RectTransform content)
        {
            if (equipment == null || equipment.model == null || equipment.openClip == null || Shader.Find("Arunika/PhysicalPaper") == null) return false;
            source = equipment; player = owner; sheet = content; originalParent = sheet.parent;
            gameObject.AddComponent<HikingBookPerformanceProbe>();
            if(GetComponent<HikingWorldTextDepth>()==null) gameObject.AddComponent<HikingWorldTextDepth>();
            model = Instantiate(source.model);
            model.name = "Held physical Arunika journal";
            // Correct only the leather print, not the animated spine or readable paper UVs.
            foreach (var cover in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (cover.name != "CubeShape") continue;
                correctedCover = Instantiate(cover.sharedMesh);
                var uv = correctedCover.uv;
                for (int i = 0; i < uv.Length; i++) uv[i] = Vector2.one - uv[i];
                correctedCover.uv = uv; cover.sharedMesh = correctedCover;
            }
            foreach (var a in model.GetComponentsInChildren<Animation>(true)) a.enabled = false;
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            model.SetActive(false);
            stage = new GameObject("Journal render stage");
            stage.transform.position = new Vector3(12000, 12000, 12000);
            pageCanvas = new GameObject("Printed journal canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            pageCanvas.transform.SetParent(stage.transform, false);
            pageCanvas.renderMode = RenderMode.WorldSpace;
            pageCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(960, 680);
            sheet.SetParent(pageCanvas.transform, false);
            sheet.anchorMin = sheet.anchorMax = Vector2.one * .5f;
            sheet.anchoredPosition = Vector2.zero;
            sheet.localScale = Vector3.one;
            sheet.sizeDelta = new Vector2(960, 680);
            sheet.GetComponent<Image>().enabled = false;
            var artwork = sheet.Find("Leather binding and parchment");
            if (artwork != null) artwork.gameObject.SetActive(false);
            var leaf = sheet.Find("Animated turning leaf");
            if (leaf != null) leaf.gameObject.SetActive(false);
            foreach(var overlay in sheet.GetComponentsInChildren<ArunikaPageTurn>(true))
                overlay.gameObject.SetActive(false);
            renderCamera = new GameObject("Journal texture camera", typeof(Camera)).GetComponent<Camera>();
            renderCamera.transform.SetParent(stage.transform, false);
            renderCamera.transform.localPosition = new Vector3(0, 0, -100);
            renderCamera.orthographic = true; renderCamera.orthographicSize = 340;
            renderCamera.nearClipPlane = .1f; renderCamera.farClipPlane = 200;
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = new Color(.94f, .86f, .69f);
            renderCamera.cullingMask = 1 << 30; renderCamera.enabled = false;
            texture = new RenderTexture(Application.isMobilePlatform ? 2048 : 3072, Application.isMobilePlatform ? 1450 : 2176, 24)
            { antiAliasing = 4, filterMode = FilterMode.Trilinear, anisoLevel = 8, useMipMap = true, autoGenerateMips = true };
            texture.name = "Printed Arunika spread"; texture.Create();
            renderCamera.targetTexture = texture; pageCanvas.worldCamera = renderCamera;
            raycaster = pageCanvas.GetComponent<GraphicRaycaster>();
            // The normal input module must not click the offscreen canvas at screen coordinates.
            // Physical UV picking invokes this raycaster explicitly.
            raycaster.enabled = false;
            oldMask = owner.ActiveCamera.cullingMask;
            owner.ActiveCamera.cullingMask &= ~(1 << 30);
            foreach (var t in stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
            papers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var paper in papers)
            {
                if (paper.sharedMesh.vertexCount > 8) continue;
                var mat = new Material(Shader.Find("Arunika/PhysicalPaper"));
                materials.Add(mat); paper.sharedMaterial = mat;
                mat.SetTexture("_BaseMap", texture);
                var surface = paper.gameObject.AddComponent<HikingBookPageSurface>();
                surface.Initialize(paper, texture); surfaces.Add(surface);
                paper.updateWhenOffscreen = true;
            }
            originSides=new bool[surfaces.Count]; destinationSides=new bool[surfaces.Count];
            AllocateTurningPrints();
            pageCanvas.gameObject.SetActive(false);
            return surfaces.Count > 0;
        }

        public bool Show(System.Action apply, int targetSpread=-1)
        {
            if (!requested)
            {
                requested = true; pending = apply; apply(); pending = null;
                if(!player.XRActive) player.EmptyHands();
                foreach(var other in FindObjectsByType<HikingAnimatedEquipment>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(other.kind==HikingAnimatedEquipment.EquipmentKind.ScrollMap && other.IsEquipped && !player.XRActive)
                    { other.SetEquipped(false); other.gameObject.SetActive(false); }
                source.model.SetActive(false); model.SetActive(true); pageCanvas.gameObject.SetActive(true);
                State = BookState.Equipping; progress = 0; sampleTime = 0; spread = Mathf.Clamp(targetSpread,0,Poses.Length-1);
                lastSample = -1;
                var view = player.ActiveCamera.transform;
                heldMotion.Reset(view.TransformPoint(new Vector3(.18f, -.65f, .35f)), view.rotation * Quaternion.Euler(-32, -18, -20));
                xrStoredPosition = view.TransformPoint(readingOffset);
                xrStoredRotation = view.rotation * Quaternion.Euler(readingAngles);
                xrPoseAvailable = true;
                Render(); return true;
            }
            if (!Ready) return false;
            // Spread routing is authoritative. Keeping the same callback as a
            // pending action used to apply the page twice at completion.
            pending = onSpreadChanged==null ? apply : null;
            int next = targetSpread<0 ? (spread + 1) % Poses.Length : Mathf.Clamp(targetSpread,0,Poses.Length-1);
            PrepareTurningPrints(spread,next);
            // Reuse the first physical leaf in reverse when the last leaf has been reached.
            fromTime = Poses[spread]; toTime = Poses[next]; spread = next;
            State = toTime > fromTime ? BookState.TurningPageForward : BookState.TurningPageBackward;
            turnDuration=.48f; progress = 0; ClearPointer(); return true;
        }

        public bool Hide(System.Action finished)
        {
            queuedTurn=0;
            if (!requested) return false;
            if (!Ready) { closeWhenReady = finished; return true; }
            requested = false; pending = finished;
            fromTime = sampleTime; toTime = 0; progress = 0;
            State = BookState.Closing; ClearPointer(); return true;
        }

        void LateUpdate()
        {
            if (model == null || State == BookState.Unequipped) return;
            float dt = Time.unscaledDeltaTime;
            if (State != BookState.Open && !cornerDragging)
            {
                bool turning=State==BookState.TurningPageForward || State==BookState.TurningPageBackward;
                progress = Mathf.Clamp01(progress + dt / (State == BookState.Equipping || State == BookState.Unequipping ? .45f : turning ? turnDuration : .8f));
                if (State == BookState.Opening || State == BookState.Closing || State == BookState.TurningPageForward || State == BookState.TurningPageBackward)
                    sampleTime = Mathf.Lerp(fromTime, toTime, Mathf.SmoothStep(0, 1, progress));
                if (progress >= 1) CompleteTransition();
            }
            if (State == BookState.Unequipped) return;
            var eye = player.ActiveCamera.transform;
            float carry = State == BookState.Equipping ? progress : State == BookState.Unequipping ? 1 - progress : 1;
            Vector3 offset = Vector3.Lerp(new Vector3(.18f, -.65f, .35f), readingOffset, Mathf.SmoothStep(0, 1, carry));
            float breathing = Mathf.Sin(Time.unscaledTime * 1.3f) * (pressed != null || hovered != null ? .00035f : .0012f);
            offset.y += breathing;
            Quaternion targetRotation = eye.rotation * Quaternion.Slerp(Quaternion.Euler(-32, -18, -20), Quaternion.Euler(readingAngles), carry);
            Vector3 targetPosition = eye.TransformPoint(offset);
            if (player.XRActive)
            {
                if (pocketBook == null) pocketBook = player.GetComponentInChildren<HikingXRPocketBook>();
                // Left hand holds; right hand points. Tracking is never spring filtered.
                var hand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
                var origin = eye.parent;
                if (origin != null && hand.isValid && hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool leftTracked) && leftTracked && hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out var handPosition) &&
                    hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out var handRotation))
                {
                    targetPosition = origin.TransformPoint(handPosition + handRotation * new Vector3(.04f, .06f, .10f));
                    targetRotation = origin.rotation * handRotation * Quaternion.Euler(-75, 0, 0);
                    var support=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
                    if(support.isValid && support.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool rightTracked) && rightTracked &&
                        support.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton,out bool gripping) && gripping &&
                        support.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out var supportPosition))
                    {
                        Vector3 baseline=origin.TransformPoint(supportPosition)-targetPosition;
                        if(baseline.magnitude>.12f && baseline.magnitude<.48f)
                        {
                            Vector3 up=Vector3.ProjectOnPlane(targetRotation*Vector3.up,baseline).normalized;
                            if(up.sqrMagnitude>.5f) targetRotation=Quaternion.LookRotation(Vector3.Cross(baseline.normalized,up),up);
                        }
                    }
                    xrStoredPosition = targetPosition; xrStoredRotation = targetRotation;
                }
                else if (xrPoseAvailable) { targetPosition = xrStoredPosition; targetRotation = xrStoredRotation; }
                if (pocketBook != null && pocketBook.HoldingHand != null)
                {
                    var held = pocketBook.HoldingHand;
                    targetPosition = held.TransformPoint(new Vector3(0, .04f, .10f));
                    targetRotation = held.rotation * Quaternion.Euler(-75, 0, 0);
                }
                model.transform.SetPositionAndRotation(targetPosition, targetRotation);
            }
            else
            {
                desktopDistanceScale = 1;
                heldMotion.Evaluate(targetPosition, targetRotation, dt, pressed != null || hovered != null, out var position, out var rotation);
                model.transform.SetPositionAndRotation(position, rotation);
            }
            if (cornerDragging && snapshotPose && !player.XRActive)
                model.transform.SetPositionAndRotation(snapshotPosition, snapshotRotation);
            float aspect = player.ActiveCamera.aspect;
            model.transform.localScale = Vector3.one * physicalScale * (player.XRActive ? 1 : Mathf.Min(1, aspect / 1.2f) * desktopDistanceScale) * inspectScale;
            bool geometryChanged = !Mathf.Approximately(lastSample, sampleTime);
            if (geometryChanged)
            {
                lastSample = sampleTime;
                source.openClip.SampleAnimation(model, sampleTime);
                if (source.poseClips != null) foreach (var clip in source.poseClips) if (clip != null) clip.SampleAnimation(model, sampleTime);
                foreach (var paper in papers)
                {
                    if (paper.sharedMesh.vertexCount > 8) continue;
                    var center = model.transform.InverseTransformPoint(paper.bounds.center);
                    if(!separatePrints) paper.GetComponent<HikingBookPageSurface>()?.SetPrintSides(center.x>0,center.x>0);
                }
                foreach (var surface in surfaces) surface.RefreshGeometry();
            }
            if (Ready && closeWhenReady != null)
            {
                var close = closeWhenReady; closeWhenReady = null; Hide(close);
            }
            if ((Ready || cornerDragging) && !player.XRActive) ReadPointer();
            if (Keyboard.current != null)
            {
                bool down=Keyboard.current.pageDownKey.isPressed, up=Keyboard.current.pageUpKey.isPressed;
                if(Ready || IsTurning)
                {
                    if(down && !pageDownHeld) TurnPage(1);
                    else if(up && !pageUpHeld) TurnPage(-1);
                    else if(Ready && Keyboard.current.tabKey.wasPressedThisFrame) player.GetComponent<HikingSettingsHUD>()?.Begin();
                }
                pageDownHeld=down; pageUpHeld=up;
            }
            if ((Ready || cornerDragging) && player.XRActive) ReadTrackedPointer();
            if (Ready && Time.unscaledTime >= nextRender) Render();
            if(Ready && queuedTurn!=0) { int direction=queuedTurn; queuedTurn=0; TurnPage(direction); }
        }

        void CompleteTransition()
        {
            progress = 0;
            switch (State)
            {
                case BookState.Equipping: State = BookState.Closed; goto case BookState.Closed;
                case BookState.Closed: State = BookState.Opening; fromTime = 0; toTime = Poses[spread]; break;
                case BookState.Opening: State = BookState.Open; break;
                case BookState.TurningPageForward:
                case BookState.TurningPageBackward:
                    bool reuseIncoming=separatePrints && !cornerReturning && pending==null;
                    if (cornerReturning) { spread = cornerOrigin; cornerReturning = false; }
                    State = BookState.Open;
                    var action = pending; pending = null; action?.Invoke(); onSpreadChanged?.Invoke(spread);
                    if(reuseIncoming)
                    {
                        Graphics.Blit(incomingPrint,texture);
                        // Refresh dynamic labels next frame, not a quarter second
                        // later; the prepared print remains valid this frame.
                        nextRender=0;
                    }
                    else Render();
                    RestoreLivePrint(); break;
                case BookState.Closing: State = BookState.Unequipping; break;
                case BookState.Unequipping:
                    State = BookState.Unequipped; model.SetActive(false); pageCanvas.gameObject.SetActive(false);
                    source.model.SetActive(true); var finish = pending; pending = null; finish?.Invoke(); break;
            }
        }

        void Render()
        {
            if (!pageCanvas.gameObject.activeSelf) return;
            double started=Time.realtimeSinceStartupAsDouble;
            nextRender = Time.unscaledTime + (pressed != null || dragged != null ? 1f / 30 : .25f);
            Canvas.ForceUpdateCanvases(); renderCamera.Render();
            LastPrintRenderMilliseconds=(Time.realtimeSinceStartupAsDouble-started)*1000;
        }

        void ReadPointer()
        {
            var mouse = Mouse.current; var touch = Touchscreen.current;
            bool touching = touch != null && touch.primaryTouch.press.isPressed;
            bool touchReleased = touch != null && touch.primaryTouch.press.wasReleasedThisFrame;
            Vector2 screen = touching || touchReleased ? touch.primaryTouch.position.ReadValue() : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool down = touching ? touch.primaryTouch.press.wasPressedThisFrame : mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool up = (touch != null && touch.primaryTouch.press.wasReleasedThisFrame) || (mouse != null && mouse.leftButton.wasReleasedThisFrame);
            if (touch != null)
            {
                int count = 0; Vector2 a = default, b = default;
                foreach (var finger in touch.touches)
                    if (finger.press.isPressed) { if (count == 0) a = finger.position.ReadValue(); else if (count == 1) b = finger.position.ReadValue(); count++; }
                if (count > 1)
                {
                    float distance = Vector2.Distance(a, b);
                    if (pinchDistance > 0) inspectScale = Mathf.Clamp(inspectScale * distance / pinchDistance, .85f, 1.3f);
                    pinchDistance = distance; ClearPointer(); return;
                }
                if (pinchDistance > 0) { pinchDistance = 0; ClearPointer(); return; }
            }
            if (down)
            {
                touchPosition = screen;
                swipeStartedOnPaper=false;
                var ray=player.ActiveCamera.ScreenPointToRay(screen);
                foreach(var surface in surfaces) if(surface.Raycast(ray,3,out _,out _)) { swipeStartedOnPaper=true; break; }
            }
            if (!touching && !touchReleased && pinchDistance == 0)
                inspectScale = 1 + (inspectScale - 1) * Mathf.Exp(-Time.unscaledDeltaTime * 3);
            if (up && swipeStartedOnPaper && !cornerDragging && Vector2.Distance(touchPosition, screen) > Screen.width * .15f && dragged == null && pressed==null)
            {
                swipeStartedOnPaper=false; TurnPage(screen.x < touchPosition.x ? 1 : -1); ClearPointer(); return;
            }
            ProcessPointer(player.ActiveCamera.ScreenPointToRay(screen), down, up, mouse != null ? mouse.scroll.ReadValue().y / 120 : 0);
        }

        bool xrPressed;
        void ReadTrackedPointer()
        {
            var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            if (!device.isValid || !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracked) || !tracked || !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out var position) ||
                !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out var rotation)) { xrPressed=false; ClearPointer(); return; }
            device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool pressedNow);
            var tracking = player.ActiveCamera.transform.parent;
            if (tracking == null) return;
            ProcessPointer(new Ray(tracking.TransformPoint(position), tracking.TransformDirection(rotation * Vector3.forward)),
                pressedNow && !xrPressed, !pressedNow && xrPressed);
            if (pressedNow && !xrPressed && device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                device.SendHapticImpulse(0, .12f, .025f);
            xrPressed = pressedNow;
        }

        /// <summary>Shared ray entry point for tracked controllers as well as desktop/touch.</summary>
        public void ProcessPointer(Ray ray, bool down, bool up, float scroll = 0)
        {
            if (cornerDragging)
            {
                var plane = new Plane(-player.ActiveCamera.transform.forward, model.transform.position);
                if (plane.Raycast(ray, out float d))
                {
                    Vector3 local = model.transform.InverseTransformPoint(ray.GetPoint(d));
                    float sign = cornerDestination > cornerOrigin ? -1 : 1;
                    cornerAmount = Mathf.Clamp01((local.x - cornerStart.x) * sign / 3.4f);
                    sampleTime = Mathf.Lerp(Poses[cornerOrigin], Poses[cornerDestination], cornerAmount);
                }
                if (up)
                {
                    cornerDragging = false; cornerReturning = cornerAmount < .45f;
                    fromTime = sampleTime; toTime = Poses[cornerReturning ? cornerOrigin : cornerDestination];
                    // Finish only the remaining arc, rather than restarting a
                    // full-duration turn after the user's drag has nearly ended.
                    turnDuration=Mathf.Max(.08f,.48f*(cornerReturning?cornerAmount:1-cornerAmount));
                    spread = cornerDestination; progress = 0;
                }
                return;
            }
            if (!Ready || EventSystem.current == null) return;
            if (pointer == null) pointer = new PointerEventData(EventSystem.current);
            float distance = 5; Vector2 hitUV = default; HikingBookPageSurface hit = null;
            foreach (var surface in surfaces)
                if (surface.Raycast(ray, distance, out var uv, out var d)) { distance = d; hitUV = uv; hit = surface; }
            if (hit != null && Physics.Raycast(ray, out var obstruction, distance, ~0, QueryTriggerInteraction.Ignore) &&
                !obstruction.transform.IsChildOf(player.transform)) hit = null;
            GameObject target = null;
            if (hit != null)
            {
                bool right = model.transform.InverseTransformPoint(hit.GetComponent<Renderer>().bounds.center).x > 0;
                // Only actual outer paper corners initiate a sheet gesture; map drags remain map drags.
                if (down && hitUV.x > .86f && (hitUV.y < .12f || hitUV.y > .88f))
                {
                    int destination = Mathf.Clamp(spread + (right ? 1 : -1), 0, Poses.Length - 1);
                    if (destination != spread)
                    {
                        cornerOrigin = spread; cornerDestination = destination; cornerAmount = 0;
                        PrepareTurningPrints(spread,destination);
                        Vector3 local = model.transform.InverseTransformPoint(ray.GetPoint(distance));
                        cornerStart = new Vector2(local.x, local.z);
                        cornerDragging = true;
                        snapshotPosition = model.transform.position; snapshotRotation = model.transform.rotation; snapshotPose = true;
                        State = right ? BookState.TurningPageForward : BookState.TurningPageBackward;
                        ClearPointer(); return;
                    }
                }
                Vector2 point = new Vector2((right ? .5f + hitUV.x * .5f : (1 - hitUV.x) * .5f) * texture.width, hitUV.y * texture.height);
                pointer.delta = point - lastPoint; pointer.position = point; lastPoint = point;
                pointer.pointerCurrentRaycast = default;
                results.Clear(); raycaster.Raycast(pointer, results);
                if (results.Count > 0) { target = results[0].gameObject; pointer.pointerCurrentRaycast = results[0]; }
            }
            if (target != hovered)
            {
                if (hovered != null) ExecuteEvents.ExecuteHierarchy(hovered, pointer, ExecuteEvents.pointerExitHandler);
                hovered = target;
                if (hovered != null) ExecuteEvents.ExecuteHierarchy(hovered, pointer, ExecuteEvents.pointerEnterHandler);
            }
            if (down && target != null)
            {
                nextRender = 0;
                pressPoint = pointer.position; pointer.pressPosition = pressPoint;
                pointer.pointerPressRaycast = results[0];
                pressed = ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerDownHandler);
                if (pressed == null) pressed = ExecuteEvents.GetEventHandler<IPointerClickHandler>(target);
                dragged = ExecuteEvents.GetEventHandler<IDragHandler>(target);
                pointer.pointerPress = pressed; pointer.pointerDrag = dragged;
                if (dragged != null) ExecuteEvents.Execute(dragged, pointer, ExecuteEvents.initializePotentialDrag);
            }
            if (dragged != null && (pointer.position - pressPoint).sqrMagnitude > 64)
            {
                if (!dragging) { dragging = true; pointer.dragging = true; ExecuteEvents.Execute(dragged, pointer, ExecuteEvents.beginDragHandler); }
                ExecuteEvents.Execute(dragged, pointer, ExecuteEvents.dragHandler);
            }
            if (scroll != 0)
            {
                if (target != null && ExecuteEvents.GetEventHandler<IScrollHandler>(target) != null)
                { pointer.scrollDelta = new Vector2(0, scroll); ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.scrollHandler); }
                else if (hit != null) TurnPage(scroll < 0 ? 1 : -1);
            }
            if (up)
            {
                nextRender = 0;
                if (pressed != null) ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
                if (!dragging && pressed != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) == pressed)
                    ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerClickHandler);
                ClearPointer();
            }
        }
        void ClearPointer()
        {
            if (pointer != null && dragged != null && dragging) ExecuteEvents.Execute(dragged, pointer, ExecuteEvents.endDragHandler);
            pressed = dragged = null; dragging = false;
            if (pointer != null) { pointer.dragging = false; pointer.pointerPress = pointer.pointerDrag = null; }
        }
        void OnDestroy()
        {
            if (player != null && player.ActiveCamera != null) player.ActiveCamera.cullingMask = oldMask;
            if (sheet != null && originalParent != null) sheet.SetParent(originalParent, false);
            if (source != null && source.model != null) source.model.SetActive(true);
            if (model != null) Destroy(model); if (stage != null) Destroy(stage);
            if (texture != null) { texture.Release(); Destroy(texture); }
            if(outgoingPrint!=null) { outgoingPrint.Release(); Destroy(outgoingPrint); }
            if(incomingPrint!=null) { incomingPrint.Release(); Destroy(incomingPrint); }
            foreach (var material in materials) Destroy(material);
            if (correctedCover != null) Destroy(correctedCover);
        }
    }
}
