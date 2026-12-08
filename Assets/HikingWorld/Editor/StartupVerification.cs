using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HikingWorld.Editor
{
    [InitializeOnLoad]
    public static class StartupVerification
    {
        static double deadline;
        static int adventureStage;
        static int readinessRetries;
        static HikingAnimatedEquipment testTorch, testBook, testScroll;
        static HikingBackpack testBackpack;
        static int interactionFailures;
        static bool landingCaptured;
        static bool packCaptured;
        static int landingStage;
        [MenuItem("Tools/Arunika/Repair/Verify full loading transition")]
        public static void FullLoading()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("Arunika.Repair.FullLoading",true);
            Run();
        }
        [MenuItem("Tools/Arunika/Repair/Verify adventure UI")]
        public static void Adventure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetString("Arunika.Repair.PreviousPlayScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool("Arunika.Repair.Adventure", true);
            SessionState.SetBool("Arunika.Repair.PreviousOverride", SessionState.GetBool("Arunika.XrDevelopment.OverrideEnabled", false));
            SessionState.SetInt("Arunika.Repair.PreviousMode", SessionState.GetInt("Arunika.XrDevelopment.Mode", 0));
            SessionState.SetBool("Arunika.XrDevelopment.OverrideEnabled", true);
            SessionState.SetInt("Arunika.XrDevelopment.Mode", (int)MountainPlayer.TestingMode.Desktop);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/PGNew.unity");
            EditorApplication.isPlaying = true;
        }
        [MenuItem("Tools/Arunika/Repair/Verify Android touch UI")]
        public static void TouchAdventure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Adventure();
            SessionState.SetInt("Arunika.XrDevelopment.Mode", (int)MountainPlayer.TestingMode.AndroidPreview);
            SessionState.SetBool("Arunika.Repair.TouchAudit", true);
        }
        static StartupVerification()
        {
            EditorApplication.playModeStateChanged += State;
        }
        [MenuItem("Tools/Arunika/Repair/Verify landing menu in Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetString("Arunika.Repair.PreviousPlayScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool("Arunika.Repair.Verify", true);
            landingCaptured = false;
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/ArunikaMainMenu.unity");
            EditorApplication.isPlaying = true;
        }
        static void State(PlayModeStateChange state)
        {
            if (SessionState.GetBool("Arunika.Repair.Adventure", false))
            {
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    adventureStage = 0;
                    packCaptured = false;
                    interactionFailures = 0;
                    deadline = EditorApplication.timeSinceStartup + 60;
                    EditorApplication.update += CheckAdventure;
                }
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("Arunika.Repair.PreviousPlayScene", ""));
                    SessionState.SetBool("Arunika.Repair.Adventure", false);
                    SessionState.SetBool("Arunika.XrDevelopment.OverrideEnabled", SessionState.GetBool("Arunika.Repair.PreviousOverride", false));
                    SessionState.SetInt("Arunika.XrDevelopment.Mode", SessionState.GetInt("Arunika.Repair.PreviousMode", 0));
                    EditorApplication.update -= CheckAdventure;
                }
            }
            if (!SessionState.GetBool("Arunika.Repair.Verify", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 30;
                landingCaptured = false;
                landingStage = 0;
                EditorApplication.update += Check;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                    SessionState.GetString("Arunika.Repair.PreviousPlayScene", ""));
                SessionState.SetBool("Arunika.Repair.Verify", false);
                EditorApplication.update -= Check;
            }
        }
        static void CheckAdventure()
        {
            var ui = Object.FindAnyObjectByType<HikingSettingsHUD>();
            if (ui == null || !ui.didStart)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Debug.LogError("ADVENTURE UI FAIL: initialization timeout.");
                    EditorApplication.update -= CheckAdventure;
                    EditorApplication.isPlaying = false;
                }
                return;
            }
            if (adventureStage > 0 && EditorApplication.timeSinceStartup < deadline) return;
            if((adventureStage==8 || adventureStage==9) && testBackpack!=null && testBackpack.IsTransitioning && readinessRetries++<80)
            { deadline=EditorApplication.timeSinceStartup+.25; return; }
            bool needsBook=adventureStage==3 || adventureStage==4 || adventureStage==5 || adventureStage==10 || adventureStage==11 ||
                (adventureStage>=14 && adventureStage<=25 && adventureStage%2==0) || adventureStage==25;
            var waitingBook=ui.GetComponent<HikingPhysicalBook>();
            if(needsBook && waitingBook!=null && !waitingBook.Ready && readinessRetries++<60)
            { deadline=EditorApplication.timeSinceStartup+.25; return; }
            if(adventureStage==13 && testScroll!=null && testScroll.GetComponent<HikingPhysicalScroll>() is HikingPhysicalScroll waitingScroll && !waitingScroll.Ready && readinessRetries++<60)
            { deadline=EditorApplication.timeSinceStartup+.25; return; }
            if (adventureStage == 0)
            {
                ui.Begin();
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 1)
            {
                System.IO.Directory.CreateDirectory("Logs/Screenshots");
                ScreenCapture.CaptureScreenshot("Logs/Screenshots/adventure-hud.png");
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 2)
            {
                ui.OpenPause();
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 3)
            {
                ScreenCapture.CaptureScreenshot("Logs/Screenshots/adventure-book.png");
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 4)
            {
                ui.OpenJournal();
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 5)
            {
                ScreenCapture.CaptureScreenshot("Logs/Screenshots/adventure-map.png");
                HikingRouteMap map = null;
                foreach (var candidate in Object.FindObjectsByType<HikingRouteMap>(FindObjectsInactive.Include))
                    if (candidate.gameObject.activeInHierarchy && candidate.raycastTarget)
                    { map = candidate; break; }
                bool pass = ui.ScreenName == "Journal" && map != null && map.gameObject.activeInHierarchy;
                if (map != null) { map.Zoom(1.3f); map.Recenter(); }
                if (pass) Debug.Log("ADVENTURE UI PASS: journal visibility and interactive map component; captures saved.");
                else Debug.LogError("ADVENTURE UI FAIL: journal visibility or interactive map component.");
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 6)
            {
                ui.Begin();
                foreach (var equipment in Object.FindObjectsByType<HikingAnimatedEquipment>(FindObjectsSortMode.None))
                {
                    if (equipment.kind == HikingAnimatedEquipment.EquipmentKind.Torch) testTorch = equipment;
                    if (equipment.kind == HikingAnimatedEquipment.EquipmentKind.MenuBook) testBook = equipment;
                    if (equipment.kind == HikingAnimatedEquipment.EquipmentKind.ScrollMap) testScroll = equipment;
                }
                testBackpack = Object.FindAnyObjectByType<HikingBackpack>();
                var view=ui.GetComponent<HikingDesktopView>();
                Expect(view!=null,"desktop supports FPP and TPP camera controller");
                if(view!=null) { view.Toggle(); Expect(view.ThirdPerson,"third-person mode can be selected"); view.Toggle(); Expect(!view.ThirdPerson,"first-person mode can be restored"); }
                Expect(testTorch != null && testBook != null && testScroll != null && testBackpack != null, "all four equipment types installed");
                var shoulder=new GameObject("Test arm solver");
                var elbow=new GameObject("Test elbow"); elbow.transform.SetParent(shoulder.transform,false); elbow.transform.localPosition=Vector3.right*.3f;
                var wrist=new GameObject("Test wrist"); wrist.transform.SetParent(elbow.transform,false); wrist.transform.localPosition=Vector3.right*.25f;
                Vector3 reach=shoulder.transform.position+new Vector3(.35f,-.2f,.1f);
                HikingEquipmentHands.Solve(new[]{shoulder.transform,elbow.transform,wrist.transform},reach,Quaternion.identity);
                Expect(Vector3.Distance(wrist.transform.position,reach)<.002f,"two bone arm solver reaches tracked target");
                Object.Destroy(shoulder);
                if (testTorch != null)
                {
                    testTorch.Use();
                    Expect(testTorch.IsLit, "torch ignites");
                    testTorch.Use();
                    Expect(!testTorch.IsLit, "torch extinguishes");
                    Expect(testTorch.ambientClips != null && testTorch.ambientClips.Length > 0, "torch imported animation assigned");
                }
                if (testBackpack != null)
                {
                    testBackpack.Wear();
                    var animation = testBackpack.GetComponent<HikingAnimatedEquipment>();
                    Expect(testBackpack.IsWorn && animation != null && !animation.IsOpen, "backpack worn with closed lid");
                }
                deadline = EditorApplication.timeSinceStartup + 1;
            }
            else if (adventureStage == 7)
            {
                if (testBackpack != null)
                {
                    testBackpack.ToggleInventory();
                    var animation = testBackpack.GetComponent<HikingAnimatedEquipment>();
                    Expect(testBackpack.IsOpen && animation != null && animation.IsOpen, "inventory and lid open together");
                    for (int press = 0; press < 8; press++) testBackpack.ToggleInventory();
                    Expect(testBackpack.IsOpen && testBackpack.IsTransitioning, "rapid inventory toggles preserve opening transition");
                    ScreenCapture.CaptureScreenshot("Logs/Screenshots/adventure-backpack.png");
                }
                deadline = EditorApplication.timeSinceStartup + 1;
            }
            else if (adventureStage == 8)
            {
                if (!packCaptured)
                {
                    packCaptured=true;
                    if(testTorch!=null) testBackpack.StoreFromHotbar(testTorch.GetComponent<HikingInteractable>());
                    foreach(var item in Object.FindObjectsByType<HikingInteractable>(FindObjectsSortMode.None))
                        if(item.description=="Lake pebble")
                        {
                            Expect(testBackpack.StoreFromHotbar(item),"existing lake pebble can be collected into physical pack");
                            break;
                        }
                    deadline=EditorApplication.timeSinceStartup+1;
                    return;
                }
                if (testBackpack != null)
                {
                    var player = Object.FindAnyObjectByType<MountainPlayer>();
                    Expect(Vector3.Dot(testBackpack.transform.position - player.ActiveCamera.transform.position,
                        Vector3.ProjectOnPlane(player.ActiveCamera.transform.forward, Vector3.up).normalized) > .2f, "inventory brings backpack in front");
                    if (testTorch != null)
                    {
                        var original=testTorch.GetComponent<HikingInteractable>();
                        Expect(testBackpack.Count>0,"physical pack stores original equipment");
                        Expect(testBackpack.StoredItem(0)==original && !original.gameObject.activeSelf,"physical pack retains original identity");
                        Expect(testBackpack.GetComponent<HikingPackInterior>()!=null,"pack uses spatial interior instead of overlay inventory");
                        var interior=testBackpack.GetComponent<HikingPackInterior>();
                        Expect(interior.TrySelect(0),"physical pack selects original item for direct actions");
                        Vector3 gripPoint=interior.WorldPositionAt(0);
                        Expect(interior.TryDirectGrip(gripPoint),"direct hand grip picks nearby packed original");
                        Expect(interior.MoveDirectGrip(gripPoint),"direct hand grip preserves initial arrangement");
                        interior.EndDirectGrip();
                        Expect(!interior.TryDirectGrip(gripPoint+Vector3.up*5),"direct hand grip rejects distant objects");
                        int beforeTransfer=testBackpack.Count;
                        Expect(!testBackpack.RetrieveToHand(0,null) && testBackpack.Count==beforeTransfer,"failed XR hand transfer preserves pack ownership");
                        Expect(!HikingPackingLayout.Fits(new Vector2(float.NaN,0),0,new Vector2[0]),"packing rejects invalid coordinates");
                        Expect(!interior.TryMove(0,new Vector2(.4f,0)),"packing rejects outside compartment");
                        Expect(interior.TryMove(0,new Vector2(-.16f,-.09f)),"packing accepts valid movement");
                        var key=HikingPackingLayout.Key(original);
                        var parent=original.transform.parent;
                        int sibling=original.transform.GetSiblingIndex();
                        original.transform.SetParent(testBackpack.transform,true);
                        Expect(HikingPackingLayout.Key(original)==key,"packing identity survives equipment reparenting");
                        original.transform.SetParent(parent,true); original.transform.SetSiblingIndex(sibling);
                        bool had=PlayerPrefs.HasKey(key+".x");
                        float oldX=PlayerPrefs.GetFloat(key+".x"),oldY=PlayerPrefs.GetFloat(key+".y"),oldAngle=PlayerPrefs.GetFloat(key+".angle");
                        HikingPackingLayout.Save(original,new Vector2(-.16f,-.09f),45);
                        Expect(HikingPackingLayout.Load(original,out var restored,out var angle) && restored==new Vector2(-.16f,-.09f) && angle==45,"packing arrangement round trips by original identity");
                        if(had) HikingPackingLayout.Save(original,new Vector2(oldX,oldY),oldAngle);
                        else { PlayerPrefs.DeleteKey(key+".x"); PlayerPrefs.DeleteKey(key+".y"); PlayerPrefs.DeleteKey(key+".angle"); }
                        Expect(!HikingPackingLayout.Fits(Vector2.zero,0,new[]{new Vector2(-.18f,0),new Vector2(.03f,0)}),"packing rejects overlapping neighbour");
                        Expect(HikingPackingLayout.Fits(new Vector2(-.18f,.1f),0,new[]{new Vector2(-.18f,0),new Vector2(.03f,0)}),"packing accepts separated neighbour");
                        interior.ActivateAction(3);
                        Expect(interior.PositionAt(0)==new Vector2(-.18f,-.105f),"printed tidy action restores arrangement");
                    }
                    CaptureCamera(player.ActiveCamera,"Logs/Screenshots/physical-pack-interior.png");
                    if(testBackpack.Count>1)
                    {
                        var original=testBackpack.StoredItem(1);
                        var handObject=new GameObject("Verification XR hand");
                        handObject.SetActive(false);
                        var trigger=handObject.AddComponent<SphereCollider>(); trigger.isTrigger=true; trigger.radius=.08f;
                        var rigid=handObject.AddComponent<Rigidbody>(); rigid.isKinematic=true; rigid.useGravity=false;
                        var hand=handObject.AddComponent<VerificationPackHand>();
                        hand.interactionManager=Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
                        handObject.transform.position=testBackpack.transform.position+Vector3.up*.3f;
                        handObject.SetActive(true);
                        bool transferred=testBackpack.RetrieveToHand(1,hand);
                        Expect(transferred && original.gameObject.activeSelf && testBackpack.Count==1,"XR extraction transfers original from pack to interactor");
                        var grab=original.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
                        if(transferred)
                        {
                            Expect(grab.isSelected,"XR extracted original is selected, not duplicated");
                            Expect(!testBackpack.StoreFromHotbar(original),"pack cannot hide an item still selected by XR hand");
                            Expect(!testBackpack.RetrieveToHand(0,hand),"occupied XR hand cannot steal another packed item");
                            hand.interactionManager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand,
                                (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
                            Expect(testBackpack.StoreFromHotbar(original),"released XR original can return to pack");
                        }
                        Object.Destroy(handObject);
                    }
                    testBackpack.Close();
                    Expect(!testBackpack.IsOpen, "inventory closes");
                    for (int press = 0; press < 8; press++) testBackpack.ToggleInventory();
                    Expect(!testBackpack.IsOpen && testBackpack.IsTransitioning, "rapid inventory toggles preserve shoulder return");
                }
                deadline = EditorApplication.timeSinceStartup + 1;
            }
            else if (adventureStage == 9)
            {
                if (testBackpack != null)
                {
                    var player = Object.FindAnyObjectByType<MountainPlayer>();
                    Expect(Vector3.Dot(testBackpack.transform.position - player.ActiveCamera.transform.position,
                        player.ActiveCamera.transform.forward) < 0, "closing inventory slings backpack behind player");
                    testBackpack.Remove();
                    Expect(!testBackpack.IsWorn, "backpack removed");
                }
                if (testBook != null)
                {
                    Expect(testBook.openClip != null, "book imported animation assigned");
                    testBook.Use();
                    Expect(testBook.IsOpen, "book starts physical opening");
                }
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 10)
            {
                Expect(ui.ScreenName == "Pause" && Time.timeScale > 0, "physical book opens without freezing world time");
                var worldText=ui.GetComponent<HikingWorldTextDepth>();
                Expect(worldText!=null && worldText.CorrectedCount>0,"world labels use depth-tested text materials");
                var physical = ui.GetComponent<HikingPhysicalBook>();
                Expect(physical.TryGetSupportPose(false,out var gripLeft,out _) && physical.TryGetSupportPose(true,out var gripRight,out _) && Vector3.Distance(gripLeft,gripRight)>.05f,"book exposes separate physical hand support points");
                // Settings is printed at local canvas (235,-58), atlas y is bottom-up.
                if (physical != null && physical.TryGetPrintedRay(new Vector2((235f+480)/960,(-58f+340)/680), out var ray))
                {
                    physical.ProcessPointer(ray, true, false);
                    physical.ProcessPointer(ray, false, true);
                    Expect(!physical.Ready, "UV ray click starts physical settings turn");
                }
                else Expect(false, "printed settings ray available");
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 11)
            {
                Expect(ui.ScreenName == "Settings", "physical settings turn completes");
                ui.Begin();
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else if (adventureStage == 12)
            {
                Expect(ui.ScreenName == "Trail" && Time.timeScale > 0, "physical close restores gameplay time");
                Expect(testBook == null || !testBook.IsOpen, "book closes after resume");
                if (testScroll != null)
                {
                    ui.GetComponent<MountainPlayer>().EquipFromHotbar(testScroll.GetComponent<HikingInteractable>());
                    testScroll.SetEquipped(true); testScroll.SetOpen(true);
                }
                deadline = EditorApplication.timeSinceStartup + 3;
            }
            else if (adventureStage == 13)
            {
                Expect(testScroll != null && testScroll.GetComponent<HikingPhysicalScroll>() != null && testScroll.GetComponent<HikingPhysicalScroll>().Ready,
                    "scroll map prints onto imported parchment");
                Expect(ui.ScreenName == "Trail" && Time.timeScale > 0,"scroll reading does not open Esc or pause menu");
                if(testScroll!=null)
                {
                    var scroll=testScroll.GetComponent<HikingPhysicalScroll>();
                    float before=scroll.ZoomLevel; scroll.Zoom(1.4f);
                    Expect(scroll.ZoomLevel>before,"physical scroll zoom increases map scale");
                    scroll.Zoom(1/1.4f);
                    Expect(Mathf.Abs(scroll.ZoomLevel-before)<.01f,"physical scroll zoom restores map scale");
                }
                var atlas=HikingWorldMapAtlas.Load();
                Expect(atlas != null && atlas.image != null && atlas.image.width == 4096 && atlas.maximum.x > atlas.minimum.x,
                    "shared world map atlas has 4K imagery and surveyed coordinate bounds");
                ScreenCapture.CaptureScreenshot("Logs/Screenshots/physical-scroll-map.png");
                if(testScroll!=null) testScroll.SetOpen(false);
                ui.OpenPause();
                deadline=EditorApplication.timeSinceStartup+2;
            }
            else if(adventureStage>=14 && adventureStage<=24)
            {
                var physical=ui.GetComponent<HikingPhysicalBook>();
                int index=(adventureStage-14)/2;
                if(adventureStage%2==0)
                {
                    Expect(physical.Ready && physical.CurrentSpread==index,"logical book spread "+index+" is ready (actual="+physical.CurrentSpread+", state="+physical.State+")");
                    string[] pages={"Pause","Journal","Objectives","EquipmentGuide","Controls","Settings"};
                    Expect(ui.ScreenName==pages[index],"logical book spread routes to "+pages[index]);
                    bool overlayVisible=false;
                    foreach(var overlay in ui.GetComponentsInChildren<ArunikaPageTurn>(true))
                        if(overlay.gameObject.activeInHierarchy && overlay.Turning) overlayVisible=true;
                    Expect(!overlayVisible,"physical print has no second UI leaf animation "+index);
                    CaptureCamera(ui.GetComponent<MountainPlayer>().ActiveCamera,"Logs/Screenshots/book-spread-"+index+".png");
                    if(index<5)
                    {
                        physical.TurnPage(1);
                        Expect(physical.HasSeparateTurningPrints,"turn keeps separate outgoing and reverse prints "+index);
                        foreach(float fraction in new[]{.25f,.5f,.75f})
                        {
                            Expect(physical.PreviewTurnPose(fraction),"deterministic turn pose "+index+" at "+fraction);
                            CaptureCamera(ui.GetComponent<MountainPlayer>().ActiveCamera,"Logs/Screenshots/book-exact-"+index+"-"+Mathf.RoundToInt(fraction*100)+".png");
                        }
                        physical.PreviewTurnPose(0);
                    }
                }
                else
                {
                    Expect(physical.HasSeparateTurningPrints || physical.Ready,"turn print buffers remain valid through animation");
                    CaptureCamera(ui.GetComponent<MountainPlayer>().ActiveCamera,"Logs/Screenshots/book-turn-"+index+".png");
                }
                deadline=EditorApplication.timeSinceStartup+(adventureStage%2==0?.3:1.7);
            }
            else if(adventureStage==25)
            {
                var physical=ui.GetComponent<HikingPhysicalBook>();
                Expect(physical.Ready && physical.CurrentSpread==5 && ui.ScreenName=="Settings","sixth logical spread routes to settings");
                CaptureCamera(ui.GetComponent<MountainPlayer>().ActiveCamera,"Logs/Screenshots/book-spread-5.png");
                physical.TurnPage(0);
                Expect(physical.Ready && physical.CurrentSpread==5,"zero page direction does not start a turn");
                physical.TurnPage(-1);
                deadline=EditorApplication.timeSinceStartup+.12;
            }
            else if(adventureStage==26 || adventureStage==28)
            {
                var physical=ui.GetComponent<HikingPhysicalBook>();
                if(adventureStage==26)
                {
                    Expect(!physical.Ready && physical.CurrentSpread==4,"reverse page turn starts");
                    physical.TurnPage(-1);
                }
                deadline=EditorApplication.timeSinceStartup+(adventureStage==26?.08:2);
            }
            else if(adventureStage==27)
            {
                deadline=EditorApplication.timeSinceStartup+.08;
            }
            else if(adventureStage==29)
            {
                var physical=ui.GetComponent<HikingPhysicalBook>();
                Expect(physical.Ready && physical.CurrentSpread==3,"second direct page request during animation is queued and completed");
                Debug.Log("BOOK TURN CPU observation: last preparation ms="+physical.LastPrintPreparationMilliseconds.ToString("F2")+"; last render ms="+physical.LastPrintRenderMilliseconds.ToString("F2")+"; Editor only, GPU not measured");
                ui.Begin();
                deadline=EditorApplication.timeSinceStartup+2;
            }
            else if(adventureStage>=30 && adventureStage<=32)
            {
                var clock=Object.FindAnyObjectByType<HikingClock>();
                if(clock!=null)
                {
                    float[] hours={23,5.5f,12};
                    clock.AdvanceToHour(hours[adventureStage-30]);
                    CaptureCamera(ui.GetComponent<MountainPlayer>().ActiveCamera,"Logs/Screenshots/atmosphere-"+adventureStage+".png");
                }
                deadline=EditorApplication.timeSinceStartup+.3;
            }
            else if(adventureStage==33)
            {
                var seen=new System.Collections.Generic.HashSet<string>();
                int duplicateTrees=0,totalTrees=0;
                foreach(var region in Object.FindObjectsByType<RegionalVegetation>(FindObjectsSortMode.None))
                {
                    if(region.groundCover || region.batches==null || region.batches.Length==0 || region.batches[0].matrices==null) continue;
                    foreach(var matrix in region.batches[0].matrices)
                    {
                        totalTrees++;
                        // Full matrix, not position alone: distinct overlapping
                        // authored plants are not automatically duplicates.
                        string key=region.batches[0].mesh.GetEntityId()+":"+matrix.ToString("F4");
                        if(!seen.Add(key)) duplicateTrees++;
                    }
                }
                Debug.Log("VEGETATION DUPLICATE AUDIT: tree entries="+totalTrees+"; exact repeated mesh/matrix="+duplicateTrees+"; native renderers and terrain instances not covered");
                int portableCount=0,invalidGrabs=0;
                foreach(var item in Object.FindObjectsByType<HikingInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {
                    portableCount++;
                    var grab=item.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
                    bool valid=grab!=null && item.GetComponent<Rigidbody>()!=null && grab.colliders.Count>0;
                    if (valid && item.gameObject.activeInHierarchy)
                    {
                        bool owned=false;
                        foreach (var collider in grab.colliders)
                            if (collider!=null && !collider.isTrigger && collider.attachedRigidbody==item.GetComponent<Rigidbody>()) owned=true;
                        valid=owned;
                    }
                    if (grab != null)
                        foreach (var collider in grab.colliders)
                            if (collider != null && collider.attachedRigidbody != item.GetComponent<Rigidbody>())
                                Debug.LogWarning("XR GRAB OWNERSHIP: " + item.name + "; collider=" + collider.name + "; body=" + (collider.attachedRigidbody != null ? collider.attachedRigidbody.name : "none") + "; active=" + item.gameObject.activeInHierarchy);
                    if(!valid) { invalidGrabs++; Debug.LogError("XR GRAB AUDIT missing grab/body/collider: "+item.name); }
                }
                Expect(portableCount>0 && invalidGrabs==0,"all "+portableCount+" portable HikingInteractable items have XR grab/body/collider");
                if (SessionState.GetBool("Arunika.Repair.TouchAudit", false))
                {
                    var touch = Object.FindAnyObjectByType<HikingTouchHUD>();
                    var events = UnityEngine.EventSystems.EventSystem.current;
                    var module = events != null ? events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() : null;
                    Expect(touch != null && touch.enabled, "Android preview touch HUD enabled");
                    Expect(module != null && module.isActiveAndEnabled && module.point != null && module.leftClick != null,
                        "touch EventSystem has active pointer and press actions");
                    Expect(module != null && module.pointerBehavior == UnityEngine.InputSystem.UI.UIPointerBehavior.AllPointersAsIs,
                        "touch UI preserves independent multitouch pointers");
                    SessionState.SetBool("Arunika.Repair.TouchAudit", false);
                }
                var qualityOwner = Object.FindAnyObjectByType<MountainPlayer>();
                if (qualityOwner != null)
                {
                    var detection = qualityOwner.GetComponent<HikingXRGrabDetection>();
                    detection?.Configure();
                    int casters=0;
                    bool tolerant=true;
                    foreach (var nearFar in qualityOwner.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true))
                    {
                        var caster=nearFar.farInteractionCaster as UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.CurveInteractionCaster;
                        if (caster==null) caster=nearFar.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.CurveInteractionCaster>();
                        if (caster==null) continue;
                        casters++;
                        tolerant &= caster.hitDetectionType!=UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.CurveInteractionCaster.HitDetectionType.Raycast;
                    }
                    Expect(detection!=null,"VR grab detection configurator installed");
                    if (casters>0) Expect(tolerant,"initialized VR near-far casters have nonzero targeting tolerance");
                    else Debug.Log("VR DETECTION NOTE: inactive XR rig has no initialized curve casters; tolerance behavior not validated in Android preview.");
                }
                var quality = qualityOwner != null ? qualityOwner.GetComponent<MountainQuality>() : null;
                if (quality != null)
                {
                    quality.Configure(.65f, false);
                    var pipeline = QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
                    Expect(pipeline != null && Mathf.Abs(pipeline.renderScale-.65f)<.01f,"adaptive render scale can reach 65 percent");
                    qualityOwner.GetComponent<HikingSettings>()?.Apply();
                }
                if (interactionFailures == 0) Debug.Log("ADVENTURE INTERACTIONS PASS: equipment, six logical spreads and menu state transitions.");
                else Debug.LogError("ADVENTURE INTERACTIONS FAIL: " + interactionFailures + " checks failed.");
                deadline = EditorApplication.timeSinceStartup + 1;
            }
            else
            {
                if (testScroll != null) testScroll.SetOpen(false);
                EditorApplication.update -= CheckAdventure;
                EditorApplication.isPlaying = false;
            }
            adventureStage++;
            readinessRetries=0;
        }
        static void Expect(bool condition, string label)
        {
            if (condition) Debug.Log("ADVENTURE CHECK PASS: " + label);
            else { interactionFailures++; Debug.LogError("ADVENTURE CHECK FAIL: " + label); }
        }
        static void CaptureCamera(Camera camera,string path)
        {
            var previous=camera.targetTexture; var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1920,1080,24);
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
                System.IO.File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally { camera.targetTexture=previous; RenderTexture.active=active; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(image); }
        }
        static void Check()
        {
            if (landingCaptured)
            {
                if (EditorApplication.timeSinceStartup < deadline && !(landingStage==3 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="PGNew" && Object.FindAnyObjectByType<MountainPlayer>()!=null)) return;
                var activeMenu = Object.FindAnyObjectByType<ArunikaMainMenu>();
                if (landingStage == 0 && activeMenu != null)
                {
                    foreach (var button in activeMenu.MenuCanvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                        if (button.name == "Mulai pendakian") { button.onClick.Invoke(); break; }
                    landingStage = 1;
                    deadline = EditorApplication.timeSinceStartup + 2;
                    return;
                }
                if (landingStage == 1)
                {
                    System.IO.Directory.CreateDirectory("Logs/Screenshots");
                    ScreenCapture.CaptureScreenshot("Logs/Screenshots/customization-book.png");
                    if (activeMenu != null && activeMenu.previewCamera.targetTexture != null)
                    {
                        var rt = activeMenu.previewCamera.targetTexture;
                        var previous = RenderTexture.active;
                        RenderTexture.active = rt;
                        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        image.Apply();
                        System.IO.File.WriteAllBytes("Logs/Screenshots/character-portrait.png", image.EncodeToPNG());
                        Object.DestroyImmediate(image);
                        RenderTexture.active = previous;
                        Debug.Log("ARUNIKA PORTRAIT CAPTURE: " + rt.width + "x" + rt.height + "; created=" + rt.IsCreated() + "; cameraEnabled=" + activeMenu.previewCamera.enabled);
                    }
                    landingStage = 2;
                    deadline = EditorApplication.timeSinceStartup + 2;
                    return;
                }
                if(landingStage==2 && SessionState.GetBool("Arunika.Repair.FullLoading",false) && activeMenu!=null)
                {
                    activeMenu.StartHike(); landingStage=3;
                    deadline=EditorApplication.timeSinceStartup+180;
                    return;
                }
                if(landingStage==3)
                {
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="PGNew" && Object.FindAnyObjectByType<MountainPlayer>()!=null)
                    {
                        Debug.Log("FULL LOADING PASS: main menu async transition reached PGNew with player.");
                        SessionState.SetBool("Arunika.Repair.FullLoading",false);
                    }
                    else { Debug.LogError("FULL LOADING FAIL: transition timed out."); SessionState.SetBool("Arunika.Repair.FullLoading",false); }
                }
                EditorApplication.update -= Check;
                EditorApplication.isPlaying = false;
                return;
            }
            var menu = Object.FindAnyObjectByType<ArunikaMainMenu>();
            bool visible = menu != null && menu.MenuCanvas != null &&
                menu.MenuCanvas.GetComponentsInChildren<UnityEngine.UI.Button>().Length >= 3;
            if (!visible && EditorApplication.timeSinceStartup < deadline) return;
            if (visible)
            {
                if (menu.GetComponentInChildren<ArunikaPageTurn>(true) is ArunikaPageTurn leaf && leaf.Turning) return;
                System.IO.Directory.CreateDirectory("Logs/Screenshots");
                ScreenCapture.CaptureScreenshot("Logs/Screenshots/main-menu-book.png");
                landingCaptured = true;
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            Debug.Log(visible ? "ARUNIKA VERIFY PASS: standalone landing canvas and interactive buttons exist."
                : "ARUNIKA VERIFY FAIL: landing menu not constructed within 30 seconds.");
            if (!visible)
            {
                EditorApplication.update -= Check;
                EditorApplication.isPlaying = false;
            }
        }
    }
}
