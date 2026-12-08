using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace HikingWorld
{
    /// <summary>
    /// The independent landing and character-customization scene. The landing page presents the game;
    /// customization is a separate optional page, and only the saved appearance reaches a new hike.
    /// </summary>
    public sealed partial class ArunikaMainMenu : MonoBehaviour
    {
        const int CategoryCount = 3;
        const int VisibleChoices = 3;

        public HikingCharacter preview;
        public Camera previewCamera;
        public Camera menuCamera;
        public GameObject xrRig;
        public GameObject simulator;
        public bool previewXR;

        public Canvas MenuCanvas { get; private set; }
        public bool Loading { get; private set; }
        public static MountainPlayer.TestingMode? RequestedMode;

        RectTransform safe;
        RectTransform sheet;
        GameObject landingPage;
        GameObject customizationPage;
        GameObject settingsPage;
        GameObject loadingPage;
        GameObject activePage;
        Text outfitLabel;
        Text hairLabel;
        Text faceLabel;
        Text heightLabel;
        Text customizationHint;
        Text loadingStatus;
        Text loadingTip;
        Image loadingFill;
        Font font;
        RenderTexture portrait;
        Camera eye;
        bool xr;
        bool buildingThumbnails;
        Vector3 previewHome;
        float slide;
        float targetYaw;
        MountainPlayer.TestingMode requestedMode = MountainPlayer.TestingMode.Automatic;
        const string TestingModePreference="Arunika.StartupTestingMode";
        bool choosingStartupMode;

        readonly Image[,] thumbnailFrames = new Image[CategoryCount, VisibleChoices];
        readonly RawImage[,] thumbnailImages = new RawImage[CategoryCount, VisibleChoices];
        readonly RenderTexture[,] thumbnailTextures = new RenderTexture[CategoryCount, VisibleChoices];
        readonly GameObject[,] thumbnailActors = new GameObject[CategoryCount, VisibleChoices];
        readonly Camera[,] thumbnailCameras = new Camera[CategoryCount, VisibleChoices];

        static readonly Color Ink = new Color(.018f, .031f, .031f, .985f);
        static readonly Color Panel = new Color(.035f, .055f, .058f, .98f);
        static readonly Color Moss = new Color(.92f, .70f, .32f);
        static readonly Color Gold = new Color(.82f, .69f, .39f);
        static readonly Color Paper = new Color(.94f, .92f, .84f);
        static readonly Color Quiet = new Color(.10f, .18f, .15f);

        IEnumerator Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            preview.Load();
            previewHome = preview.transform.position;
            targetYaw = preview.transform.eulerAngles.y;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Panel;
            // Unity 6 no longer guarantees that the legacy built-in font is included in every player.
            // Ship an actual project font for this standalone menu, with the legacy font only as an editor fallback.
            font = PixelFantasySkin.Font;
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("Arunika.XrDevelopment.OverrideEnabled", false))
                previewXR = UnityEditor.SessionState.GetInt("Arunika.XrDevelopment.Mode", 0) ==
                            (int)MountainPlayer.TestingMode.XRSimulator;
#endif
            xr = previewXR || UnityEngine.XR.XRSettings.isDeviceActive;

            if (xrRig != null)
                xrRig.SetActive(xr);
            if (simulator != null)
                simulator.SetActive(previewXR);
            eye = xr && xrRig != null ? xrRig.GetComponentInChildren<Camera>() : menuCamera;
            menuCamera.gameObject.SetActive(!xr);
            EnsureEventSystem();
            BuildCanvas();
            // Present a frame before allocating customization actors or render textures.
            yield return null;
            BuildPages();
            foreach(var button in MenuCanvas.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(()=>lastMenuClickFrame=Time.frameCount);
            choosingStartupMode=!PlayerPrefs.HasKey(TestingModePreference);
            if(!choosingStartupMode)
            {
                int saved=PlayerPrefs.GetInt(TestingModePreference);
                if(System.Enum.IsDefined(typeof(MountainPlayer.TestingMode),saved))
                    SetRequestedMode((MountainPlayer.TestingMode)saved);
                else choosingStartupMode=true;
            }
            ShowPage(choosingStartupMode?settingsPage:landingPage);
#if UNITY_ANDROID && !UNITY_EDITOR
            // APK variants must not inherit simulator/desktop testing preferences.
#if ARUNIKA_ANDROID_XR
            SetRequestedMode(MountainPlayer.TestingMode.RealXR);
#else
            SetRequestedMode(MountainPlayer.TestingMode.AndroidPreview);
#endif
            choosingStartupMode=false;
            ShowPage(landingPage);
#endif
            Fit();
            if (xr)
            {
                gameObject.AddComponent<ArunikaMenuEnvironment>().Build(eye);
                StartCoroutine(PlaceTrackedMenu());
            }
#if !UNITY_EDITOR
            if (!xr)
            {
                // The screen menu remains usable while the runtime is being probed.
                yield return ArunikaXRStartup.Initialize();
                yield return null;
                yield return null;
                if (ArunikaXRStartup.Ready && UnityEngine.XR.XRSettings.isDeviceActive && xrRig != null)
                {
                    xrRig.SetActive(true);
                    eye = xrRig.GetComponentInChildren<Camera>(true);
                    if (eye != null)
                    {
                        xr = true;
                        menuCamera.gameObject.SetActive(false);
                        MenuCanvas.worldCamera = eye;
                        MenuCanvas.renderMode = RenderMode.WorldSpace;
                        var scaler = MenuCanvas.GetComponent<CanvasScaler>();
                        if (scaler != null) scaler.enabled = false;
                        var raycaster = MenuCanvas.GetComponent<GraphicRaycaster>();
                        if (raycaster != null) raycaster.enabled = false;
                        MenuCanvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
                        MenuCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1120, 780);
                        var events = EventSystem.current;
                        if (events != null && events.GetComponent<XRUIInputModule>() == null)
                        {
                            foreach (var module in events.GetComponents<BaseInputModule>()) module.enabled = false;
                            events.gameObject.AddComponent<XRUIInputModule>();
                        }
                        gameObject.AddComponent<ArunikaMenuEnvironment>().Build(eye);
                        StartCoroutine(PlaceTrackedMenu());
                    }
                }
            }
#endif
        }

        IEnumerator PlaceTrackedMenu()
        {
            // Wait for the simulator/runtime to deliver its initial tracked head pose.
            yield return null;
            yield return null;
            var forward = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            MenuCanvas.transform.SetPositionAndRotation(eye.transform.position + forward * 2.4f - Vector3.up * .08f,
                Quaternion.LookRotation(forward, Vector3.up));
            MenuCanvas.transform.localScale = Vector3.one * .0017f;
        }

        void EnsureEventSystem()
        {
            var events = EventSystem.current!=null ? EventSystem.current.gameObject : new GameObject("Menu EventSystem", typeof(EventSystem));
            foreach(var existing in events.GetComponents<BaseInputModule>()) existing.enabled=false;
            if (xr)
            {
                var module = events.GetComponent<XRUIInputModule>();
                if(module==null) module=events.AddComponent<XRUIInputModule>();
                module.enabled=true;
                module.enableMouseInput = true;
                module.enableTouchInput = true;
                module.enableBuiltinActionsAsFallback=true;
            }
            else
            {
                var module=events.GetComponent<InputSystemUIInputModule>();
                if(module==null) module=events.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
                module.enabled=true;
            }
        }

        void BuildCanvas()
        {
            var canvasObject = new GameObject("Arunika standalone menu", typeof(RectTransform), typeof(Canvas));
            // Keep the runtime canvas inside this scene object. This also prevents an old menu canvas
            // from surviving into a fast Enter-Play-Mode session when domain/scene reload is disabled.
            canvasObject.transform.SetParent(transform, false);
            MenuCanvas = canvasObject.GetComponent<Canvas>();
            MenuCanvas.sortingOrder = 90;
            MenuCanvas.worldCamera = eye;
            if (xr)
            {
                MenuCanvas.renderMode = RenderMode.WorldSpace;
                canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
                canvasObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1120, 780);
                canvasObject.transform.localScale = Vector3.one * .002f;
                canvasObject.transform.SetPositionAndRotation(eye.transform.TransformPoint(new Vector3(0, -.05f, 1.85f)),
                                                              eye.transform.rotation);
            }
            else
            {
                MenuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObject.AddComponent<GraphicRaycaster>();
                var scaler = canvasObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 800);
                scaler.matchWidthOrHeight = Screen.width < Screen.height ? 0 : 1;
            }

            safe = Rect("Safe area", canvasObject.transform, Vector2.zero, new Vector2(1280, 800));
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            var backdrop = Rect("Night backdrop", safe, Vector2.zero, Vector2.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            var backdropImage = Image(backdrop, Ink);
            backdropImage.raycastTarget = false;
            backdrop.gameObject.SetActive(!xr);
            sheet = Rect("Pixel Fantasy window", safe, Vector2.zero, new Vector2(960, 640));
            var sheetImage = Image(sheet, Color.white);
            PixelFantasySkin.Panel(sheetImage, true);
            sheetImage.raycastTarget = false;
        }

        void BuildPages()
        {
            landingPage = Page("Landing page");
            customizationPage = Page("Customization page");
            settingsPage = Page("Settings page");
            loadingPage = Page("Loading page");
            BuildLanding();
            BuildCustomization();
            BuildSettings();
            BuildLoading();
            RedesignExpeditionBook();
        }

        GameObject Page(string name)
        {
            var page = Rect(name, sheet, Vector2.zero, new Vector2(960, 640)).gameObject;
            return page;
        }

        void BuildLanding()
        {
            var contentPanel = Rect("Expedition briefing", landingPage.transform, new Vector2(190, 0), new Vector2(470, 510));
            var contentPanelImage = Image(contentPanel, Color.white);
            PixelFantasySkin.Panel(contentPanelImage);
            contentPanelImage.raycastTarget = false;
            var ribbon = Rect("Route ribbon", landingPage.transform, new Vector2(190, 222), new Vector2(310, 31));
            var ribbonImage = Image(ribbon, Color.white);
            ribbonImage.sprite = null;
            ribbonImage.color = Moss;
            ribbonImage.type = UnityEngine.UI.Image.Type.Sliced;
            ribbonImage.raycastTarget = false;
            var ribbonText = Label("EKSPEDISI 01", ribbon, Vector2.zero, new Vector2(250, 24), 12);
            ribbonText.color = Paper;
            var artFrame = Rect("Route illustration frame", landingPage.transform, new Vector2(-280, 0), new Vector2(360, 530));
            var artFrameImage = Image(artFrame, Color.white);
            PixelFantasySkin.Portrait(artFrameImage);
            artFrameImage.raycastTarget = false;
            var art = Rect("Mountain silhouette", artFrame, Vector2.zero, new Vector2(320, 470));
            AddArtwork(art);
            var divider = Rect("Landing divider", landingPage.transform, new Vector2(-75, 0), new Vector2(8, 424));
            var dividerImage = Image(divider, Color.white);
            dividerImage.sprite = null;
            dividerImage.color = new Color(.55f,.56f,.47f,.3f);
            dividerImage.type = UnityEngine.UI.Image.Type.Sliced;
            dividerImage.raycastTarget = false;
            Label("GUNUNG ARUNIKA", landingPage.transform, new Vector2(190, 170), new Vector2(390, 26), 16,
                  TextAnchor.MiddleLeft).color = new Color(.22f, .16f, .11f);
            var title = Label("ARUNIKA\nMENJELANG FAJAR", landingPage.transform, new Vector2(190, 80), new Vector2(390, 128), 36,
                              TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            Label("BASECAMP  →  PUNCAK", landingPage.transform, new Vector2(190, -4), new Vector2(390, 26), 16,
                  TextAnchor.MiddleLeft).color = new Color(.22f, .16f, .11f);
            Label("Siapkan perlengkapan, ikuti penanda jalur,\ndan capai puncak saat fajar.",
                  landingPage.transform, new Vector2(190, -52), new Vector2(390, 48), 16, TextAnchor.MiddleLeft);

            Button("Mulai pendakian", landingPage.transform, new Vector2(190, -126), new Vector2(390, 52),
                   "MULAI PENDAKIAN", Moss, () => ShowPage(customizationPage));
            Label("Atur pendaki sebelum berangkat.", landingPage.transform,
                  new Vector2(190, -168), new Vector2(390, 22), 13, TextAnchor.MiddleLeft).color = new Color(.30f, .22f, .15f);
            Button("Buka pengaturan awal", landingPage.transform, new Vector2(90, -214), new Vector2(188, 40),
                   "PENGATURAN", Quiet, () => ShowPage(settingsPage));
            Button("Keluar permainan", landingPage.transform, new Vector2(290, -214), new Vector2(188, 40), "KELUAR", Quiet,
                   Quit);
            Label(xr ? "Arahkan kontroler • Tekan trigger untuk memilih" : "WASD bergerak  •  E ambil  •  I ransel  •  L senter", landingPage.transform,
                  new Vector2(190, -270), new Vector2(390, 22), 11, TextAnchor.MiddleLeft).color =
                new Color(.30f, .22f, .15f);
            Label("MALAM DI BASECAMP", landingPage.transform, new Vector2(-280, -193), new Vector2(275, 26), 14).color = Paper;
            Label("23.00 WIB\nHutan • danau • puncak", landingPage.transform, new Vector2(-280, -239), new Vector2(275, 46), 13).color = Paper;
        }

        void BuildCustomization()
        {
            var editorPanel = Rect("Editor panel", customizationPage.transform, new Vector2(0, 0), new Vector2(960, 610));
            var editorPanelImage = Image(editorPanel, Color.white);
            PixelFantasySkin.Panel(editorPanelImage, true);
            editorPanelImage.raycastTarget = false;
            editorPanelImage.enabled = false;
            Label("PENDAKI", customizationPage.transform, new Vector2(-245, 255), new Vector2(340, 42), 30,
                   TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            customizationHint = Label("Pilih tampilan dan tinggi pendaki.", customizationPage.transform,
                                      new Vector2(-245, 217), new Vector2(340, 28), 13, TextAnchor.MiddleLeft);
            customizationHint.color = new Color(.30f, .22f, .15f);

            // UI portraits do not need XR stereo or a multisampled render target.
            // A single-sample target avoids unresolved/unsupported mobile MSAA textures.
            portrait = new RenderTexture(576, 768, 24) { antiAliasing=1, filterMode=FilterMode.Bilinear };
            portrait.Create();
            previewCamera.targetTexture = portrait;
            previewCamera.stereoTargetEye = StereoTargetEyeMask.None;
            previewCamera.allowMSAA = false;
            previewCamera.gameObject.SetActive(true);
            previewCamera.enabled = true;
            var portraitFrame = Rect("Character portrait", customizationPage.transform, new Vector2(-245, -5),
                                     new Vector2(330, 390));
            var portraitBorder = portraitFrame.gameObject.AddComponent<Image>();
            PixelFantasySkin.Portrait(portraitBorder);
            portraitBorder.sprite = null;
            portraitBorder.color = new Color(.10f,.15f,.14f);
            var portraitInset = Rect("Character portrait image", portraitFrame, Vector2.zero, new Vector2(290, 370));
            var portraitImage = portraitInset.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            portraitImage.color = Color.white;
            portraitImage.texture = portrait;
            portraitFrame.gameObject.AddComponent<CharacterPreviewDrag>().menu = this;
            Label("SERET UNTUK MEMUTAR", customizationPage.transform, new Vector2(-245, -220), new Vector2(330, 24), 11)
                .color = Gold;

            Label("01 / PERSIAPAN", customizationPage.transform, new Vector2(230,255),new Vector2(350,30),13);
            BuildChoiceRow("PAKAIAN", 145, 0, out outfitLabel);
            BuildChoiceRow("RAMBUT", 55, 1, out hairLabel);
            BuildChoiceRow("EKSPRESI", -35, 2, out faceLabel);
            heightLabel = Label("TINGGI · 170 CM", customizationPage.transform, new Vector2(230, -115), new Vector2(350, 22), 14,
                                TextAnchor.MiddleLeft);
            heightLabel.color = Gold;
            var heightSlider = Rect("Tinggi pendaki", customizationPage.transform, new Vector2(230, -152), new Vector2(350, 28));
            var heightTrack = Image(heightSlider, Color.white);
            PixelFantasySkin.Inset(heightTrack);
            var fill = Rect("Isi", heightSlider, Vector2.zero, new Vector2(0, 18));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(1, 1);
            fill.pivot = new Vector2(0, .5f);
            // Stretch only over the progress fraction. Retaining the original
            // 400px sizeDelta added a second track width at 100 percent.
            fill.offsetMin=Vector2.zero;
            fill.offsetMax=Vector2.zero;
            var fillImage = Image(fill, Color.white);
            PixelFantasySkin.Progress(fillImage, true);
            var handle = Rect("Pegangan", heightSlider, Vector2.zero, new Vector2(20, 30));
            var handleImage = Image(handle, Color.white);
            handleImage.sprite = PixelFantasySkin.Sprite("grabber");
            handleImage.type = UnityEngine.UI.Image.Type.Sliced;
            var slider = heightSlider.gameObject.AddComponent<Slider>();
            slider.minValue = 150;
            slider.maxValue = 190;
            slider.wholeNumbers = true;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.value = preview.heightCentimeters;
            slider.onValueChanged.AddListener(value =>
            {
                preview.heightCentimeters = value;
                preview.Apply();
                RefreshCustomization();
            });
            Button("Putar pendaki", customizationPage.transform, new Vector2(230, -210), new Vector2(350, 40),
                   "PUTAR", Quiet, () => targetYaw += 45);
            Button("Kembali ke beranda", customizationPage.transform, new Vector2(-245, -272), new Vector2(330, 44),
                   "KEMBALI", Quiet, () => ShowPage(landingPage));
            Button("Mulai dari kustomisasi", customizationPage.transform, new Vector2(230, -272), new Vector2(350, 44),
                   "BERANGKAT", Moss, StartHike);
            RefreshCustomization();
        }

        void BuildChoiceRow(string title, float y, int category, out Text heading)
        {
            heading = Label(title, customizationPage.transform, new Vector2(230, y + 29), new Vector2(350, 22), 13,
                            TextAnchor.MiddleLeft);
            heading.color = Gold;
            Button(title + " previous", customizationPage.transform,new Vector2(76,y-7),new Vector2(42,42),"‹",Quiet,()=>Select(category,-1));
            Button(title + " next", customizationPage.transform,new Vector2(384,y-7),new Vector2(42,42),"›",Quiet,()=>Select(category,1));
            for (int option = 0; option < VisibleChoices; option++)
            {
                int selectedOption = option;
                var card = Rect(title + " pilihan " + (option + 1), customizationPage.transform,
                                 new Vector2(142 + option * 88, y-7), new Vector2(78, 42));
                var frame = Image(card, Color.white);
                PixelFantasySkin.Slot(frame);
                thumbnailFrames[category, option] = frame;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.onClick.AddListener(() => SelectAbsolute(category, selectedOption));
                var imageRect = Rect("Pratinjau", card, new Vector2(0, 8), new Vector2(90, 52));
                imageRect.gameObject.SetActive(false);
                var image = imageRect.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = thumbnailTextures[category, option];
                thumbnailImages[category, option] = image;
                var tag = Label((option + 1).ToString("00"), card, Vector2.zero, new Vector2(70, 28), 15);
                tag.color = Paper;
            }
        }

        void BuildSettings()
        {
            var settingsSurface = Rect("Settings surface", settingsPage.transform, Vector2.zero, new Vector2(620, 560));
            var settingsSurfaceImage = Image(settingsSurface, Color.white);
            PixelFantasySkin.Panel(settingsSurfaceImage, true);
            Label("PENGATURAN AWAL", settingsPage.transform, new Vector2(0, 255), new Vector2(700, 42), 34).fontStyle =
                FontStyle.Bold;
            Label("Pilih perangkat untuk memulai.", settingsPage.transform, new Vector2(0, 207), new Vector2(620, 30), 17);
            Button("Mode otomatis", settingsPage.transform, new Vector2(0, 130), new Vector2(480, 46), "OTOMATIS · DETEKSI HEADSET",
                   Quiet, () => SetRequestedMode(MountainPlayer.TestingMode.Automatic));
            Button("Mode desktop", settingsPage.transform, new Vector2(0, 74), new Vector2(480, 46), "DESKTOP · PC / KEYBOARD & MOUSE",
                   Quiet, () => SetRequestedMode(MountainPlayer.TestingMode.Desktop));
            Button("Mode Android preview", settingsPage.transform, new Vector2(0, 18), new Vector2(480, 46), "ANDROID · PRATINJAU KONTROL SENTUH",
                   Quiet, () => SetRequestedMode(MountainPlayer.TestingMode.AndroidPreview));
            Button("Mode XR simulator", settingsPage.transform, new Vector2(0, -38), new Vector2(480, 46), "SIMULATOR XR · TANPA HEADSET",
                   Quiet, () => SetRequestedMode(MountainPlayer.TestingMode.XRSimulator));
            Button("Mode OpenXR", settingsPage.transform, new Vector2(0, -94), new Vector2(480, 46), "OPENXR NYATA · HEADSET SUDAH AKTIF",
                   Quiet, () => SetRequestedMode(MountainPlayer.TestingMode.RealXR));
            Button("Kembali dari pengaturan", settingsPage.transform, new Vector2(0, -193), new Vector2(480, 48), "KEMBALI KE BERANDA",
                    Moss, () => { if(choosingStartupMode) SetRequestedMode(MountainPlayer.TestingMode.Automatic); ShowPage(landingPage); });
        }

        void BuildLoading()
        {
            var card = Rect("Loading card", loadingPage.transform, Vector2.zero, new Vector2(650, 400));
            var cardImage = Image(card, Color.white);
            PixelFantasySkin.Panel(cardImage, true);
            cardImage.raycastTarget = false;
            var art = Rect("Loading mountain artwork", loadingPage.transform, new Vector2(-315, 0), new Vector2(260, 350));
            AddArtwork(art);
            Label("GUNUNG ARUNIKA", loadingPage.transform, new Vector2(88, 124), new Vector2(400, 30), 16,
                  TextAnchor.MiddleLeft).color = Gold;
            var title = Label("MEMUAT\nPENDAKIAN", loadingPage.transform, new Vector2(88, 57), new Vector2(400, 90),
                               38, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            loadingStatus = Label("Menyiapkan Basecamp", loadingPage.transform, new Vector2(88, -28), new Vector2(400, 26), 16,
                                  TextAnchor.MiddleLeft);
            loadingTip=Label("RANSEL\nBuka tas, pilih barang, lalu seret untuk menatanya.",loadingPage.transform,
                new Vector2(88,-166),new Vector2(390,64),14,TextAnchor.UpperLeft);
            var track = Rect("Loading track", loadingPage.transform, new Vector2(88, -66), new Vector2(400, 16));
            var trackImage = Image(track, Color.white);
            PixelFantasySkin.Progress(trackImage, false);
            trackImage.color = new Color(.14f,.22f,.19f,.2f);
            var fill = Rect("Loading fill", track, Vector2.zero, new Vector2(400, 16));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0, 1);
            fill.pivot = new Vector2(0, .5f);
            loadingFill = Image(fill, Color.white);
            PixelFantasySkin.Progress(loadingFill, true);
            loadingFill.color = Moss;
            Label("Tarik napas. Perjalanan dimulai sebentar lagi.", loadingPage.transform, new Vector2(88, -105),
                  new Vector2(400, 24), 13, TextAnchor.MiddleLeft).color = new Color(.30f, .22f, .15f);
            Label("BASECAMP", loadingPage.transform, new Vector2(-315, -145), new Vector2(230, 26), 13).color = Gold;
        }

        void AddSurveyArtwork(RectTransform rect)
        {
            var atlas=HikingWorldMapAtlas.Load();
            if(atlas==null || atlas.image==null) { AddArtwork(rect); return; }
            var image=rect.gameObject.AddComponent<RawImage>();
            image.texture=atlas.image; image.raycastTarget=false;
            image.uvRect=new Rect(.24f,0,.52f,1);
            image.color=new Color(.85f,.93f,.85f);
        }
        void BuildThumbnails()
        {
            for (int category = 0; category < CategoryCount; category++)
            {
                for (int option = 0; option < VisibleChoices; option++)
                    CreateThumbnail(category, option);
            }
        }

        void CreateThumbnail(int category, int option)
        {
            if (option >= ChoiceCount(category))
                return;

            var actor = Instantiate(preview.gameObject,
                                    preview.transform.position + Vector3.right * (800 + category * 30 + option * 4),
                                    preview.transform.rotation);
            actor.name = "Character thumbnail " + category + " / " + option;
            SetLayerRecursively(actor, 31);
            var appearance = actor.GetComponent<HikingCharacter>();
            appearance.loadPlayerProfile = false;
            appearance.outfit = category == 0 ? option : preview.outfit;
            appearance.hairstyle = category == 1 ? option : preview.hairstyle;
            appearance.face = category == 2 ? option : preview.face;
            appearance.Apply();
            var animator = actor.GetComponent<Animator>();
            if (animator != null)
                animator.enabled = false;

            var texture = new RenderTexture(160, 112, 16);
            var cameraObject = new GameObject("Character thumbnail camera " + category + " / " + option);
            var camera = cameraObject.AddComponent<Camera>();
            camera.CopyFrom(previewCamera);
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.cullingMask = 1 << 31;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Panel;
            camera.targetTexture = texture;
            Vector3 offset = previewCamera.transform.position - preview.transform.position;
            camera.transform.SetPositionAndRotation(actor.transform.position + offset, previewCamera.transform.rotation);
            camera.Render();
            camera.enabled = false;
            thumbnailActors[category, option] = actor;
            thumbnailCameras[category, option] = camera;
            thumbnailTextures[category, option] = texture;
            if (thumbnailImages[category, option] != null)
                thumbnailImages[category, option].texture = texture;
        }

        void SetRequestedMode(MountainPlayer.TestingMode mode)
        {
            requestedMode = mode;
            PlayerPrefs.SetInt(TestingModePreference,(int)mode);
            PlayerPrefs.Save();
            foreach (var button in settingsPage.GetComponentsInChildren<Button>())
                button.image.color = Color.white;
            foreach (var button in settingsPage.GetComponentsInChildren<Button>())
            {
                if (button.GetComponentInChildren<Text>().text.StartsWith(mode == MountainPlayer.TestingMode.Automatic ? "OTOMATIS"
                                                                    : mode == MountainPlayer.TestingMode.Desktop ? "DESKTOP"
                                                                     : mode == MountainPlayer.TestingMode.XRSimulator ? "SIMULATOR"
                                                                     : mode == MountainPlayer.TestingMode.AndroidPreview ? "ANDROID"
                                                                                                                  : "OPENXR"))
                    button.image.color = new Color(1f, .91f, .68f);
            }
            if(choosingStartupMode)
            {
                choosingStartupMode=false;
                ShowPage(landingPage);
            }
        }

        int ChoiceCount(int category)
        {
            return category == 0 ? preview.outfits.Length : category == 1 ? preview.hairstyles.Length : preview.faces.Length;
        }

        public void RotatePreview(float degrees)
        {
            if (!Loading)
                targetYaw += degrees;
        }

        public void Select(int category, int direction)
        {
            if (Loading || ChoiceCount(category) == 0)
                return;
            int current = category == 0 ? preview.outfit : category == 1 ? preview.hairstyle : preview.face;
            int next = (current + direction % ChoiceCount(category) + ChoiceCount(category)) % ChoiceCount(category);
            SelectAbsolute(category, next);
        }

        void SelectAbsolute(int category, int option)
        {
            if (Loading || option < 0 || option >= ChoiceCount(category))
                return;
            int previous = category == 0 ? preview.outfit : category == 1 ? preview.hairstyle : preview.face;
            if (category == 0) preview.outfit = option;
            else if (category == 1) preview.hairstyle = option;
            else preview.face = option;
            preview.Apply();
            slide = previous == option ? 0 : option > previous ? .18f : -.18f;
            RefreshCustomization();
        }

        void RefreshCustomization()
        {
            if (outfitLabel == null)
                return;
            outfitLabel.text = "PAKAIAN";
            hairLabel.text = "RAMBUT";
            faceLabel.text = "EKSPRESI";
            heightLabel.text = "TINGGI / " + Mathf.RoundToInt(preview.heightCentimeters) + " CM";
            int[] selected = { preview.outfit, preview.hairstyle, preview.face };
            for (int category = 0; category < CategoryCount; category++)
            {
                for (int option = 0; option < VisibleChoices; option++)
                {
                    var frame = thumbnailFrames[category, option];
                    if (frame == null)
                        continue;
                    bool available = option < ChoiceCount(category);
                    frame.gameObject.SetActive(available);
                    frame.sprite = null;
                    frame.color = selected[category] == option ? new Color(.13f,.23f,.21f) : new Color(.13f,.23f,.21f,.12f);
                    frame.GetComponentInChildren<Text>().color = selected[category] == option ? new Color(.97f,.91f,.77f) : new Color(.19f,.23f,.20f);
                }
            }
        }

        public void StartHike()
        {
            if (!Loading)
                StartCoroutine(LoadHike());
        }

        IEnumerator LoadHike()
        {
            Loading = true;
            preview.Save();
            RequestedMode = requestedMode==MountainPlayer.TestingMode.Automatic ?
                (previewXR ? MountainPlayer.TestingMode.XRSimulator : xr ? MountainPlayer.TestingMode.RealXR : requestedMode) : requestedMode;
            ShowPage(loadingPage);
            loadingStatus.text = "Menyiapkan Basecamp";
            loadingFill.rectTransform.anchorMax = new Vector2(0, 1);
            // Present the animated loading leaf before expensive scene deserialization.
            yield return new WaitForSecondsRealtime(.6f);
            var load = SceneManager.LoadSceneAsync("PGNew", LoadSceneMode.Single);
            if(load==null) { Loading=false; loadingStatus.text="Jalur tidak tersedia"; yield break; }
            load.allowSceneActivation=false;
            float displayed=0;
            while (load.progress<.9f || displayed<.999f)
            {
                float progress = Mathf.Clamp01(load.progress / .9f);
                displayed=Mathf.MoveTowards(displayed,progress,Time.unscaledDeltaTime*.75f);
                loadingFill.rectTransform.anchorMax = new Vector2(displayed, 1);
                loadingStatus.text = "Membuka jalur pendakian · " + Mathf.RoundToInt(displayed * 100) + "%";
                loadingTip.text=displayed<.4f ? "RANSEL\nSeret isi tas untuk menata. Pilih RAPIKAN bila ruang terasa sempit." :
                    displayed<.8f ? "PETA MEDAN\nGulungan dan buku memakai survei dunia yang sama. Cari jalan, danau, dan bangunan." :
                    "CAHAYA PERTAMA\nSiapkan senter atau lentera sebelum meninggalkan basecamp.";
                yield return null;
            }
            loadingStatus.text="Jalur siap · selamat mendaki";
            yield return new WaitForSecondsRealtime(.2f);
            load.allowSceneActivation=true;
        }

        void ShowPage(GameObject page)
        {
            if (activePage != page && menuPageTurn != null) menuPageTurn.Turn();
            activePage = page;
            RefreshPageVisibility();
            // The live portrait previews every choice; duplicate thumbnail actors are unnecessary.
        }

        IEnumerator BuildThumbnailsIncrementally()
        {
            buildingThumbnails = true;
            for (int category = 0; category < CategoryCount; category++)
                for (int option = 0; option < VisibleChoices; option++)
                {
                    if (thumbnailActors[category, option] == null)
                        CreateThumbnail(category, option);
                    yield return null;
                }
            buildingThumbnails = false;
        }

        void RefreshPageVisibility()
        {
            if (landingPage == null || customizationPage == null || settingsPage == null || loadingPage == null)
                return;
            landingPage.SetActive(activePage == landingPage);
            customizationPage.SetActive(activePage == customizationPage);
            settingsPage.SetActive(activePage == settingsPage);
            loadingPage.SetActive(activePage == loadingPage);
            // The offscreen character camera otherwise renders continuously even
            // on the landing/settings/loading pages where its texture is hidden.
            if (previewCamera != null) previewCamera.enabled = activePage == customizationPage;
        }

        void Update()
        {
            if(!xr && MenuCanvas!=null && MenuCanvas.gameObject.activeInHierarchy)
            {
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                var module=EventSystem.current!=null?EventSystem.current.GetComponent<InputSystemUIInputModule>():null;
                if(module!=null && module.actionsAsset!=null && !module.actionsAsset.enabled) module.actionsAsset.Enable();
            }
            if (sheet == null)
                return;
            RefreshPageVisibility();
            Fit();
            slide = Mathf.Lerp(slide, 0, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
            preview.transform.position = previewHome + previewCamera.transform.right * slide;
            preview.transform.rotation = Quaternion.Slerp(preview.transform.rotation, Quaternion.Euler(0, targetYaw, 0),
                                                           1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
        }

        GameObject desktopPressed;
        int lastMenuClickFrame=-1;
        bool desktopWasHeld;
        GameObject desktopPressedPage;
        void LateUpdate()
        {
            if(xr || MenuCanvas==null || EventSystem.current==null || UnityEngine.InputSystem.Mouse.current==null) return;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            var mouse=UnityEngine.InputSystem.Mouse.current;
            bool held=mouse.leftButton.isPressed;
            bool down=held && !desktopWasHeld, up=!held && desktopWasHeld;
            desktopWasHeld=held;
            if(!down && !up) return;
            var data=new PointerEventData(EventSystem.current) { position=mouse.position.ReadValue(),button=PointerEventData.InputButton.Left };
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);
            var target=hits.Count>0?ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject):null;
            if(down) { desktopPressed=target; desktopPressedPage=activePage; }
            if(up)
            {
                // Normal UI dispatch runs in Update. Recover only if it did not
                // handle this pointer at all; never double-dispatch a working module.
                if(target!=null && target==desktopPressed && activePage==desktopPressedPage && lastMenuClickFrame!=Time.frameCount)
                {
                    var button=target.GetComponent<Button>();
                    if(button!=null && button.IsInteractable()) ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);
                }
                desktopPressed=null;
            }
        }

        void Fit()
        {
            bool portrait = !xr && Screen.width < Screen.height;
            FitMenuBook(portrait);
            if (!xr)
            {
                safe.anchorMin = Screen.safeArea.min / new Vector2(Screen.width, Screen.height);
                safe.anchorMax = Screen.safeArea.max / new Vector2(Screen.width, Screen.height);
            }
            sheet.localScale = Vector3.one * Mathf.Min(Screen.width < Screen.height ? 2 : 1,
                (safe.rect.width - 24) / sheet.sizeDelta.x, (safe.rect.height - 24) / 640);
        }

        static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Image Image(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static void AddArtwork(RectTransform rect)
        {
            var artwork = rect.gameObject.AddComponent<ExpeditionArtwork>();
            artwork.raycastTarget = false;
        }

        Text Label(string value, Transform parent, Vector2 position, Vector2 size, int fontSize,
                   TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Rect(value, parent, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            PixelFantasySkin.Text(text, fontSize);
            text.color = new Color(.22f, .16f, .11f);
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        Text Button(string name, Transform parent, Vector2 position, Vector2 size, string caption, Color color,
                    UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(name, parent, position, size);
            var image = Image(rect, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            PixelFantasySkin.Button(button, image, color == Moss);
            button.onClick.AddListener(() =>
            {
                if (!Loading)
                    action();
            });
            var label = Label(caption, rect, Vector2.zero, size - new Vector2(18, 4), 17);
            label.color = new Color(.22f, .16f, .11f);
            return label;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            if (previewCamera != null)
                previewCamera.targetTexture = null;
            if (portrait != null)
            {
                portrait.Release();
                Destroy(portrait);
            }
            for (int category = 0; category < CategoryCount; category++)
            {
                for (int option = 0; option < VisibleChoices; option++)
                {
                    if (thumbnailActors[category, option] != null)
                        Destroy(thumbnailActors[category, option]);
                    if (thumbnailCameras[category, option] != null)
                        Destroy(thumbnailCameras[category, option].gameObject);
                    if (thumbnailTextures[category, option] != null)
                    {
                        thumbnailTextures[category, option].Release();
                        Destroy(thumbnailTextures[category, option]);
                    }
                }
            }
            if (MenuCanvas != null)
                Destroy(MenuCanvas.gameObject);
        }
    }
}
