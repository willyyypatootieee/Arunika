using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace HikingWorld
{
    /// <summary>Shared title, pause, journal and settings flow for desktop, touch and tracked pointers.</summary>
    [RequireComponent(typeof(HikingSettings), typeof(HikingClock))]
    public sealed partial class HikingSettingsHUD : MonoBehaviour
    {
        public Font interfaceFont;
        public bool showStartMenu = true;
        public bool HasStarted { get; private set; }
        public string ScreenName { get; private set; } = "Trail";
        MountainPlayer player;
        HikingSettings settings;
        HikingClock clock;
        HikingInput input;
        Canvas canvas;
        RectTransform safe;
        GameObject hud, menu, titlePage, settingsPage, controlsPage, journalPage, objectivesPage;
        HikingExpedition expedition;
        HikingVitals vitals;
        Text objectiveLabel, objectivesText, breathLabel, notice;
        RectTransform staminaFill;
        Text title, subtitle, beginLabel, clockLabel, regionLabel, elevationLabel, prompt, qualityLabel, status;
        Font font;
        readonly System.Collections.Generic.Dictionary<string, Slider> sliders =
            new System.Collections.Generic.Dictionary<string, Slider>();
        readonly System.Collections.Generic.Dictionary<string, Text> sliderCaptions =
            new System.Collections.Generic.Dictionary<string, Text>();
        float nextRefresh, previousTimeScale;
        bool paused;
        bool initialized;
        HikingPhysicalBook physicalBook;
        bool applyingPhysicalPage;
        LocomotionProvider[] locomotion;
        bool[] locomotionEnabled;
        static readonly Color Ink = new Color(.035f, .06f, .055f, .97f);
        static readonly Color Paper = new Color(.94f, .92f, .84f);
        static readonly Color Sage = new Color(.28f, .39f, .32f);

        void Start()
        {
            player = GetComponent<MountainPlayer>();
            settings = GetComponent<HikingSettings>();
            clock = GetComponent<HikingClock>();
            input = GetComponent<HikingInput>();
            expedition = GetComponent<HikingExpedition>();
            vitals = GetComponent<HikingVitals>();
            font = interfaceFont != null ? interfaceFont : PixelFantasySkin.Font;
            locomotion = player.xrRig.GetComponentsInChildren<LocomotionProvider>(true);
            locomotionEnabled = new bool[locomotion.Length];
            if (EventSystem.current == null)
            {
                var events =
                    new GameObject("Expedition EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            var root = new GameObject("Arunika interface", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            // Keep partially constructed pages invisible if initialization fails.
            root.SetActive(false);
            canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 80;
            canvas.worldCamera = player.ActiveCamera;
            canvas.renderMode = player.desktopRig.activeSelf ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            if (player.desktopRig.activeSelf)
            {
                root.AddComponent<GraphicRaycaster>();
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = Screen.width < Screen.height ? new Vector2(600, 1066) : new Vector2(1280, 800);
                scaler.matchWidthOrHeight = Screen.width < Screen.height ? 0 : 1;
            }
            else
            {
                root.AddComponent<TrackedDeviceGraphicRaycaster>();
                root.GetComponent<RectTransform>().sizeDelta = new Vector2(1050, 800);
                root.transform.localScale = Vector3.one * .002f;
            }
            safe = Rect("Safe area", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud = Rect("Trail HUD", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var info = Rect("Location", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(142, -50),
                            new Vector2(250, 62));
            var infoBackground = Background(info, Color.white);
            PixelFantasySkin.Panel(infoBackground);
            infoBackground.raycastTarget = false;
            regionLabel = TextAt(info, "Region", "BASECAMP", 16, new Vector2(0, 12), new Vector2(224, 24));
            elevationLabel = TextAt(info, "Altitude", "", 11, new Vector2(0, -13), new Vector2(224, 18));
            var clockPlate = Rect("Clock plate", hud.transform, new Vector2(1, 1), new Vector2(1, 1),
                                  new Vector2(-94, -31), new Vector2(164, 30));
            var clockBackground = Background(clockPlate, Color.white);
            PixelFantasySkin.Panel(clockBackground);
            clockBackground.raycastTarget = false;
            clockLabel = TextAt(clockPlate, "Clock", "23:00 WIB", 15, Vector2.zero, new Vector2(150, 26));
            Button("Settings toggle", hud.transform, new Vector2(1, 1), new Vector2(-65, -70), new Vector2(104, 34),
                   "MENU", OpenPause);
            Button("Journal toggle", hud.transform, new Vector2(1, 1), new Vector2(-177, -70), new Vector2(104, 34),
                   "CATATAN", OpenJournal);
            var promptPlate = Rect("Interaction plate", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                                   new Vector2(0, 120), new Vector2(500, 38));
            var promptBackground = Background(promptPlate, Color.white);
            PixelFantasySkin.Panel(promptBackground);
            promptBackground.raycastTarget = false;
            prompt = TextAt(promptPlate, "Interaction", "", 14, Vector2.zero, new Vector2(474, 34));
            prompt.alignment = TextAnchor.MiddleCenter;
            objectiveLabel = TextAt(hud.transform, "Current objective", "", 13, new Vector2(135, -98),
                                    new Vector2(310, 32), new Vector2(0, 1));
            notice = TextAt(hud.transform, "Trail notice", "", 13, new Vector2(0, 84), new Vector2(600, 32),
                            new Vector2(.5f, 0));
            notice.alignment = TextAnchor.MiddleCenter;
            breathLabel = TextAt(hud.transform, "Breathing", "", 11, new Vector2(116, 54), new Vector2(160, 20),
                                 new Vector2(0, 0));
            var stamina = Rect("Stamina track", hud.transform, Vector2.zero, Vector2.zero, new Vector2(116, 38),
                               new Vector2(160, 3));
            var staminaTrack = Background(stamina, Color.white);
            PixelFantasySkin.Progress(staminaTrack, false);
            staminaTrack.raycastTarget = false;
            staminaFill = Rect("Stamina", stamina, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var staminaImage = Background(staminaFill, Color.white);
            PixelFantasySkin.Progress(staminaImage, true);
            staminaImage.raycastTarget = false;
            var dot =
                Rect("Reticle", hud.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(3, 3));
            Background(dot, Paper).raycastTarget = false;

            menu = Rect("Expedition menu", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            Background(menu.GetComponent<RectTransform>(), new Color(.06f, .04f, .02f, .62f));
            var sheet = Rect("Menu sheet", menu.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero,
                             new Vector2(600, 680));
            var sheetBackground = Background(sheet, Color.white);
            PixelFantasySkin.Panel(sheetBackground, true);
            var rule =
                Rect("Accent", sheet, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), new Vector2(0, 4));
            var ruleImage = Background(rule, Color.white);
            ruleImage.sprite = PixelFantasySkin.Sprite("ribbon");
            ruleImage.type = Image.Type.Sliced;
            titlePage = Rect("Title page", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            TextAt(titlePage.transform, "Eyebrow", "JAVA  /  A SUNRISE EXPEDITION", 13, new Vector2(0, 260),
                   new Vector2(488, 24));
            title =
                TextAt(titlePage.transform, "Title", "GUNUNG\nARUNIKA", 54, new Vector2(0, 162), new Vector2(488, 150));
            subtitle =
                TextAt(titlePage.transform, "Description",
                       "A trail through forest, water and open sky.\nBegin at Basecamp. Find your way to the summit.",
                       18, new Vector2(0, 46), new Vector2(488, 65));
            beginLabel = Button("Begin expedition", titlePage.transform, Vector2.one * .5f, new Vector2(0, -45),
                                new Vector2(488, 54), "BEGIN HIKE", Begin);
            Button("Open graphics", titlePage.transform, Vector2.one * .5f, new Vector2(0, -111), new Vector2(488, 50),
                   "SETTINGS", OpenSettings);
            Button("Open controls", titlePage.transform, Vector2.one * .5f, new Vector2(-126, -173),
                   new Vector2(236, 50), "CONTROLS", OpenControls);
            Button("Open objectives", titlePage.transform, Vector2.one * .5f, new Vector2(-126, -235),
                   new Vector2(236, 50), "TRAIL TASKS", OpenObjectives);
            Button("Open field guide", titlePage.transform, Vector2.one * .5f, new Vector2(126, -235),
                   new Vector2(236, 50), "DESTINATIONS", OpenJournal);
            Button("Return title", titlePage.transform, Vector2.one * .5f, new Vector2(-126, -290),
                   new Vector2(236, 48), "TITLE SCREEN", ReturnToTitle);
            Button("Quit expedition", titlePage.transform, Vector2.one * .5f, new Vector2(126, -290),
                   new Vector2(236, 48), "QUIT", Quit);
            TextAt(titlePage.transform, "Device", "", 12, new Vector2(0, -321), new Vector2(488, 22)).text =
                settings.DeviceLabel + "  /  " +
                (input.TouchControls            ? "Touch controls"
                 : player.desktopRig.activeSelf ? "WASD · Mouse · Esc menu"
                                                : "Tracked-pointer menus");
            BuildIdentity(sheet);
            BuildHotbar();

            settingsPage =
                Rect("Settings page", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            TextAt(settingsPage.transform, "Heading", "SETTINGS", 28, new Vector2(0, 270), new Vector2(488, 45));
            qualityLabel = Button("Graphics preset", settingsPage.transform, Vector2.one * .5f, new Vector2(0, 194),
                                  new Vector2(488, 50), "Graphics",
                                  () =>
                                  {
                                      settings.CycleQuality();
                                      Refresh();
                                  });
            Slider(settingsPage.transform, "Resolution", 113, .6f, 1.2f, settings.resolutionScale,
                   v =>
                   {
                       settings.resolutionScale = v;
                       settings.Apply();
                   });
            Slider(settingsPage.transform, "Forest range", 29, .5f, 1.25f, settings.vegetationRange,
                   v =>
                   {
                       settings.vegetationRange = v;
                       settings.Apply();
                   });
            Slider(settingsPage.transform, "Sound", -55, 0, 1, settings.volume,
                   v =>
                   {
                       settings.volume = v;
                       settings.Apply();
                   });
            Text shadows = null, adaptive = null;
            shadows = Button("Shadow switch", settingsPage.transform, Vector2.one * .5f, new Vector2(-126, -138),
                             new Vector2(236, 48), settings.shadows ? "SHADOWS  ON" : "SHADOWS  OFF",
                             () =>
                             {
                                 settings.shadows = !settings.shadows;
                                 settings.Apply();
                                 shadows.text = settings.shadows ? "SHADOWS  ON" : "SHADOWS  OFF";
                             });
            adaptive = Button("Adaptive switch", settingsPage.transform, Vector2.one * .5f, new Vector2(126, -138),
                              new Vector2(236, 48), settings.adaptiveQuality ? "ADAPTIVE  ON" : "ADAPTIVE  OFF",
                              () =>
                              {
                                  settings.adaptiveQuality = !settings.adaptiveQuality;
                                  settings.Apply();
                                  adaptive.text = settings.adaptiveQuality ? "ADAPTIVE  ON" : "ADAPTIVE  OFF";
                              });
            status =
                TextAt(settingsPage.transform, "Budget status", "", 14, new Vector2(0, -212), new Vector2(488, 64));
            Button("Save and close", settingsPage.transform, Vector2.one * .5f, new Vector2(0, -286),
                   new Vector2(488, 48), "SAVE & BACK",
                   () =>
                   {
                       settings.Save();
                        OpenPause();
                    });

            controlsPage = Rect("Controls page", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            TextAt(controlsPage.transform, "Heading", "KONTROL", 28, new Vector2(0, 270), new Vector2(520, 44));
            var controlsCard = Rect("Control cards", controlsPage.transform, Vector2.one * .5f, Vector2.one * .5f,
                                    new Vector2(0, 15), new Vector2(500, 420));
            var controlsCardImage = Background(controlsCard, Color.white);
            PixelFantasySkin.Inset(controlsCardImage);
            var controlsText = TextAt(controlsCard, "Control list",
                                      "DESKTOP\nWASD  Bergerak\nMouse  Lihat\nShift  Lari\nSpace  Lompat\nE  Ambil / jatuhkan\nI  Ransel\n1–9  Hotbar\nL  Senter\nEsc  Menu\n\nVR / OPENXR\nGrip  Ambil / lepas\nTrigger  Gunakan\nRay  Pilih UI\nStick  Bergerak\nTeleport  Pindah",
                                      16, new Vector2(0, 0), new Vector2(440, 360));
            controlsText.alignment = TextAnchor.UpperLeft;
            Button("Controls back", controlsPage.transform, Vector2.one * .5f, new Vector2(0, -284), new Vector2(488, 48),
                   "KEMBALI", OpenPause);

            journalPage = Rect("Journal page", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            BuildJournal();
            objectivesPage =
                Rect("Objectives page", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            TextAt(objectivesPage.transform, "Heading", "SUNRISE TO SUMMIT", 28, new Vector2(0, 282),
                   new Vector2(500, 44));
            objectivesText =
                TextAt(objectivesPage.transform, "Trail tasks", "", 17, new Vector2(0, 10), new Vector2(500, 475));
            objectivesText.alignment = TextAnchor.UpperLeft;
            Button("Objectives back", objectivesPage.transform, Vector2.one * .5f, new Vector2(0, -284),
                   new Vector2(500, 48), "BACK", OpenPause);
            if (canvas.renderMode == RenderMode.WorldSpace)
            {
                foreach (var text in menu.GetComponentsInChildren<Text>(true))
                    text.fontSize = Mathf.Max(20, text.fontSize);
                subtitle.fontSize = 20;
            }
            BuildBookDesign();
            Slider(settingsPage.transform, "Sensitivity", -212, .25f, 3, settings.sensitivity,
                value => { settings.sensitivity = value; });
            status.gameObject.SetActive(false);
            Button("FPS limit", settingsPage.transform, Vector2.one * .5f, new Vector2(-126, -260), new Vector2(236, 36), "BATAS FPS",
                () => { settings.fpsLimit = settings.fpsLimit >= 120 ? 30 : settings.fpsLimit == 30 ? 60 : settings.fpsLimit == 60 ? 90 : 120; settings.Apply(); status.gameObject.SetActive(true); status.text = settings.fpsLimit + " FPS"; });
            Button("Reset preferences", settingsPage.transform, Vector2.one * .5f, new Vector2(126, -260), new Vector2(236, 36), "RESET", () => { settings.ResetPreferences(); Refresh(); });
            settingsPage.transform.Find("Save and close").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -310);
            LayoutSettingsSpread();
            BuildControlSpread();
            BuildAdventureHUD();
            foreach (var equipment in FindObjectsByType<HikingAnimatedEquipment>(FindObjectsInactive.Include))
                if (equipment.kind == HikingAnimatedEquipment.EquipmentKind.MenuBook)
                {
                    var candidate = gameObject.AddComponent<HikingPhysicalBook>();
                    if (candidate.Initialize(equipment, player, menuSheet))
                    {
                        physicalBook = candidate;
                        if (player.XRActive)
                        {
                            var pocket = new GameObject("VR trouser pocket journal").AddComponent<HikingXRPocketBook>();
                            pocket.transform.SetParent(player.transform, false);
                            pocket.Initialize(player, this, equipment);
                        }
                        menu.GetComponent<Image>().enabled = false;
                    }
                    else Destroy(candidate);
                    break;
                }
            initialized = true;
            root.SetActive(true);
            HasStarted = !showStartMenu;
            if (showStartMenu)
                OpenPause();
            else
                Close();
            Refresh();
        }
        public void Begin()
        {
            HasStarted = true;
            Close();
        }
        public void ReturnToTitle()
        {
            if (physicalBook != null && !confirmedAdventureAction)
            {
                ConfirmAdventureAction("Kembali ke menu utama?", () => { confirmedAdventureAction = true; ReturnToTitle(); });
                return;
            }
            settings.Save();
            RestorePause();
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("ArunikaMainMenu");
        }
        public void Toggle()
        {
            if (ScreenName == "Settings")
            {
                if (HasStarted)
                    Close();
                else
                    OpenPause();
            }
            else
                OpenSettings();
        }
        public void OpenSettings()
        {
            Show("Settings");
        }
        public void OpenControls()
        {
            Show("Controls");
        }
        public void OpenJournal()
        {
            Show("Journal");
        }
        public void OpenObjectives()
        {
            Show("Objectives");
        }
        public void OpenPause()
        {
            Show(HasStarted ? "Pause" : "Title");
        }
        void Show(string page)
        {
            if (physicalBook != null && page != "Dialogue" && !applyingPhysicalPage)
            {
                if (ScreenName == page && physicalBook.Ready) return;
                physicalBook.onSpreadChanged=ApplyPhysicalSpread;
                physicalBook.Show(() =>
                {
                    applyingPhysicalPage = true;
                    Show(page);
                    applyingPhysicalPage = false;
                },PhysicalSpreadFor(page));
                return;
            }
            // The imported physical leaf already performs the transition. A
            // second opaque UI leaf contaminates both captured page prints.
            if (ScreenName != page && bookPageTurn != null && physicalBook == null) bookPageTurn.Turn();
            if (cachedBackpack != null && cachedBackpack.IsOpen) cachedBackpack.Close();
            if (player.TravelMenu)
                player.ToggleTravel();
            if (!paused)
            {
                previousTimeScale = Time.timeScale;
                // Reading owns input, not the world's simulation clock.
                paused = true;
                for (int i = 0; i < locomotion.Length; i++)
                {
                    locomotionEnabled[i] = locomotion[i].enabled;
                    locomotion[i].enabled = false;
                }
            }
            ScreenName = page;
            settings.SetOpen(true);
            menu.SetActive(page != "Dialogue");
            hud.SetActive(false);
            titlePage.SetActive(page == "Title" || page == "Pause");
            settingsPage.SetActive(page == "Settings");
            controlsPage.SetActive(page == "Controls");
            journalPage.SetActive(page == "Journal");
            objectivesPage.SetActive(page == "Objectives");
            if(equipmentGuidePage!=null) equipmentGuidePage.SetActive(page=="EquipmentGuide");
            title.text = HasStarted ? "TRAIL\nJOURNAL" : "GUNUNG\nARUNIKA";
            subtitle.text = HasStarted ? clock.Display + " · Day " + clock.Day + "\n" +
                                             (expedition != null ? expedition.Objective : "Continue your hike.")
                                       : "23:00 WIB · Prepare at Basecamp.\nHike overnight. Sunrise, then the summit.";
            beginLabel.text = HasStarted ? "RESUME HIKE" : "BEGIN HIKE";
            Refresh();
            FitSheet();
            // XR menus stay where opened rather than following every head movement.
            if (canvas.renderMode == RenderMode.WorldSpace)
                PlaceXR();
        }
        void Close()
        {
            if (physicalBook != null && !applyingPhysicalPage && physicalBook.Hide(() =>
                {
                    applyingPhysicalPage = true; Close(); applyingPhysicalPage = false;
                })) return;
            RestorePause();
            ScreenName = "Trail";
            // Do not wait for equipment Update: another page may open in this same frame.
            foreach (var equipment in FindObjectsByType<HikingAnimatedEquipment>(FindObjectsInactive.Include))
                if (equipment.IsOpen && (equipment.kind == HikingAnimatedEquipment.EquipmentKind.MenuBook ||
                    equipment.kind == HikingAnimatedEquipment.EquipmentKind.ScrollMap)) equipment.SetOpen(false);
            settings.SetOpen(false);
            menu.SetActive(false);
            hud.SetActive(true);
        }
        void RestorePause()
        {
            if (!paused)
                return;
            Time.timeScale = previousTimeScale;
            paused = false;
            for (int i = 0; i < locomotion.Length; i++)
                if (locomotion[i] != null)
                    locomotion[i].enabled = locomotionEnabled[i];
        }
        void Update()
        {
            if (canvas == null || !initialized)
                return;
            UpdateDialogue();
            UpdateBindings();
            AdventureShortcuts();
            FitSheet();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (ScreenName == "Dialogue")
                    Close();
                else if (ScreenName == "Settings" || ScreenName == "Controls" || ScreenName == "Journal" || ScreenName == "Objectives")
                    OpenPause();
                else if (ScreenName == "Trail")
                    OpenPause();
                else if (HasStarted)
                    Close();
            }
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
                Toggle();
            if (player.TravelMenu)
            {
                player.ToggleTravel();
                if (ScreenName == "Journal")
                {
                    if (HasStarted)
                        Close();
                    else
                        OpenPause();
                }
                else
                    OpenJournal();
            }
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + .25f;
            Refresh();
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                safe.anchorMin = Screen.safeArea.min / new Vector2(Screen.width, Screen.height);
                safe.anchorMax = Screen.safeArea.max / new Vector2(Screen.width, Screen.height);
            }
        }
        void Refresh()
        {
            if (clockLabel == null)
                return;
            RefreshFieldBook();
            RefreshAdventureHUD();
            clockLabel.text = clock.Display;
            if (expedition != null)
            {
                objectiveLabel.text = expedition.Objective;
                if (ScreenName != "Trail") objectivesText.text = expedition.Journal;
            }
            notice.text = HikingDiscovery.LastMessage;
            if (vitals != null)
            {
                staminaFill.anchorMax = new Vector2(vitals.Stamina, 1);
                breathLabel.text = vitals.Exhausted       ? "CATCH YOUR BREATH"
                                   : vitals.Breath > .55f ? "HEAVY BREATHING"
                                                          : "STAMINA";
            }
            regionLabel.text = player.environment != null ? player.environment.CurrentRegion : "Mountain trail";
            elevationLabel.text = $"{player.Position.y + 1150:0} m ASL   /   {HikingDiscovery.Discoveries} discoveries";
            prompt.text = input.TouchControls ? player.InteractionText.Replace("E ", "USE · ") : player.InteractionText;
            hud.SetActive(ScreenName == "Trail" && player.showHUD);
            qualityLabel.text = "GRAPHICS   /   " + settings.QualityLabel.ToUpperInvariant() + "   ›";
            SyncSlider("Resolution", settings.resolutionScale);
            SyncSlider("Forest range", settings.vegetationRange);
            SyncSlider("Sound", settings.volume);
            SyncSlider("Sensitivity", settings.sensitivity);
            if (status.gameObject.activeSelf) status.text =
                $"{settings.DeviceLabel} · {settings.FrameTarget:0} FPS budget\nAdaptive scale {settings.AdaptiveScale:0%} · F4 measured timing";
        }
        void PlaceXR()
        {
            var eye = player.ActiveCamera.transform;
            bool trail = ScreenName == "Trail";
            canvas.transform.localScale = Vector3.one * (trail ? .00105f : .002f);
            canvas.transform.SetPositionAndRotation(eye.TransformPoint(new Vector3(0, -.03f, trail ? .85f : 1.65f)),
                                                    eye.rotation);
        }
        void SyncSlider(string name, float value)
        {
            if (sliders.TryGetValue(name, out var slider))
            {
                slider.SetValueWithoutNotify(value);
                sliderCaptions[name].text = name + "   " + value.ToString("0%");
            }
        }
        void LateUpdate()
        {
            if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && ScreenName == "Trail")
                PlaceXR();
        }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
        static Image Background(RectTransform r, Color color)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }
        Text Label(Transform parent, string value, int size)
        {
            var r = Rect("Label", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var text = r.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            PixelFantasySkin.Text(text, size);
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }
        Text TextAt(Transform parent, string name, string value, int size, Vector2 position, Vector2 dimensions,
                    Vector2? anchor = null)
        {
            var a = anchor ?? Vector2.one * .5f;
            return Label(Rect(name, parent, a, a, position, dimensions), value, size);
        }
        Text Button(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string text,
                    UnityEngine.Events.UnityAction action)
        {
            var r = Rect(name, parent, anchor, anchor, position, size);
            var image = Background(r, Color.white);
            var button = r.gameObject.AddComponent<Button>();
            PixelFantasySkin.Button(button, image, name == "Begin expedition");
            button.interactable = action != null;
            if (action != null)
                button.onClick.AddListener(action);
            var label = Label(r, text, 16);
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }
        void Slider(Transform parent, string name, float y, float min, float max, float initial,
                    UnityEngine.Events.UnityAction<float> action)
        {
            var caption = TextAt(parent, name + " caption", "", 16, new Vector2(0, y + 27), new Vector2(488, 24));
            caption.text = name + "   " + initial.ToString("0%");
            var r =
                Rect(name, parent, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, y - 8), new Vector2(488, 40));
            var background = Background(r, Color.white);
            PixelFantasySkin.Inset(background);
            var track = Rect("Track", r, new Vector2(0, .44f), new Vector2(1, .56f), Vector2.zero, new Vector2(-20, 0));
            var trackImage = Background(track, Color.white);
            PixelFantasySkin.Slider(trackImage);
            var area = Rect("Handle area", r, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24, 0));
            var handle = Rect("Handle", area, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(24, 0));
            var image = Background(handle, Color.white);
            image.sprite = PixelFantasySkin.Sprite("grabber");
            image.type = Image.Type.Sliced;
            var slider = r.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = image;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(initial);
            sliders[name] = slider;
            sliderCaptions[name] = caption;
            slider.onValueChanged.AddListener(v =>
                                              {
                                                  action(v);
                                                  caption.text = name + "   " + v.ToString("0%");
                                              });
        }
        void OnDisable()
        {
            RestorePause();
            if (settings != null && settings.IsOpen)
                settings.SetOpen(false);
            if (canvas != null)
                canvas.gameObject.SetActive(false);
        }
        void OnDestroy()
        {
            DestroyDialogue();
            if (canvas != null)
                Destroy(canvas.gameObject);
        }
    }
}
