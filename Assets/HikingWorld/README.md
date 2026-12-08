# Gunung Arunika — PGNew hiking development scene

An original fictional mountain, using Indonesian forest-to-savanna elevation progression as a reference. The original `Pengunungan_Forest_VR` lake and cascade assets are reused in `Assets/Scenes/PGNew.unity`.

## Controls

- **WASD / mouse**: desktop walking and looking.
- **Shift**: brisk walking; **Space**: jump; **Ctrl / C**: crouch (standing checks overhead clearance).
- **E**: mengambil/menaruh perlengkapan, memeriksa temuan, memakai ransel pertama kali, atau mengelus hewan terdekat; **klik kiri** mengaktifkan peralatan yang sedang dipegang.
- **I**: membuka/menutup inventaris ransel setelah ransel dipakai. Tombol ini sengaja dipisahkan dari **E**, jadi tidak bentrok dengan mengambil barang.
- **Inventaris cepat**: setiap perlengkapan yang diambil memakai slot hotbar **1–9** berdasarkan urutan pengambilan. Pilih slot dengan angka **1–9** atau klik ikon; objek scene aslinya masuk ke tangan. Tekan **E** untuk menjatuhkan objek fisik itu dan mengosongkan slotnya.
- **Ransel sebagai overflow**: sebelum ransel dipakai, pemain hanya dapat membawa sembilan item hotbar. Setelah memakai ransel, item ke-10 dan seterusnya dialihkan otomatis ke 12 slot ransel. Ambil kembali item ransel untuk mengembalikannya ke hotbar kosong atau meletakkannya di dunia bila hotbar penuh.
- **Senter**: ambil dari meja Basecamp dengan **E** atau XR grab. Senter memakai sebuah slot hotbar seperti perlengkapan lain. **L** menyalakan/mematikan sorot; pilih slot lalu **E** untuk menjatuhkan Senter ke dunia. Tidak ada lagi aksi “masukkan ke kit” atau objek Senter tersembunyi yang tidak dapat dijatuhkan.
- **F1**: development HUD.
- **F2 / JOURNAL**: scrollable field guide and landmark travel, including Gua Embun and Telaga Arunika.
- **F3**: explicit debug flight; Space/Ctrl ascend/descend. Collision is disabled only during flight.
- **F4 / DEBUG button**: toggle the diagnostics panel (FPS, frame-time p95, movement/grounding, position, interaction target, equipment, XR status and recent actions). Esc releases the desktop cursor for clicking. Touch uses the same button; XR has a tracked-ray world-space panel.
- **F5 / SETTINGS button**: graphics preset, resolution, forest range, shadows, adaptive resolution and audio volume. Save & Return persists preferences. The clock starts at **23:00 WIB**, advancing 12 trail minutes per real minute.
- **F6**: cycle Editor Fast / VR Low / VR Medium / VR High.
- **Controls**: buka **MENU → CONTROLS** untuk daftar kontrol Desktop dan OpenXR/VR yang selalu dapat dilihat di dalam permainan.
- **Escape / MENU**: pause/resume; Settings and Journal return to the gameplay pause page. The pause page freezes gameplay and locomotion, while tracked headset movement remains active. **TITLE SCREEN** unloads gameplay and returns to standalone customization.
- **Menu utama & karakter**: layar pertama adalah beranda **Gunung Arunika**, bukan pemilih karakter. Dari **SESUAIKAN PENDAKI**, pilih pakaian, rambut, atau ekspresi yang benar-benar tersedia; jumlah pilihan dibaca langsung dari mesh karakter sehingga bertambah otomatis saat varian baru diimpor. Seret potret untuk memutar pendaki. **MULAI PENDAKIAN** membuka layar progres Basecamp sebelum memuat `PGNew`. Penampilan tersimpan di `Arunika.Character.*` PlayerPrefs.
- **NPC dialogue**: **E / Use / XR select** opens a gold-edged parchment conversation with the NPC's live portrait, name and Indonesian typewriter text. Choose a route question or advice, then a farewell. Clicking while text is appearing reveals it first. Escape closes the conversation. Gameplay pauses while talking; desktop/touch use screen-space controls and XR uses a fixed world-space panel.
- **E on a heavy trail boulder**: hold/release; **R / F**: push/pull along the view direction. These objects remain grounded and collision-constrained.
- **Mobile**: left movement pad, right-side look drag, Jump, Crouch/Stand, Use/Drop, Activate, Push/Pull and Journal buttons. Controls use the Input System UI module and a safe-area Canvas; no keyboard is required. `HikingInput.previewTouchControls` enables the touch layout for Editor review.
- **XR**: right primary (A) jumps, right secondary (B) toggles assisted crouch; physical crouching also changes capsule height. Hold the left stick click for brisk movement. Grip/select a heavy boulder and move the controller to push or pull. Locomotion uses the XRI body transformer; existing stick movement and teleport remain available.
- **Ransel**: E/use atau aktivasi XR pertama kali memakainya di belakang bahu pemain, bukan di depan kamera. Tekan **I**, tombol **RANSEL**, atau aktivasi XR untuk membuka inventaris tetap **4 × 3 / 12 slot**. Dekatkan perlengkapan lepas hingga 2,5 m, pilih **SIMPAN BARANG TERDEKAT**, lalu pilih slot untuk mengambil kembali objek scene yang sama—tanpa duplikasi item. Desktop/touch menggunakan canvas layar, XR menggunakan canvas world-space dengan tracked ray. **LEPAS RANSEL** mengembalikannya ke dunia.

The `MountainPlayer` component on `DEBUG` selects Automatic, Desktop, XR Simulator or Real XR before Play Mode. Automatic chooses desktop when no HMD is detected. The scene contains the project's existing XRI Starter Assets rig and installed XR Device Simulator prefab. Real XR depends on a working OpenXR runtime; ALVR connects through that runtime rather than a game-specific integration.

### Linux / OpenXR development quick start

1. Start the headset, controllers and your OpenXR runtime (typically ALVR/SteamVR on Linux) **before** entering Play Mode.
2. In Unity use **Tools → Arunika → XR Development → Print Standalone OpenXR preflight**. It reports the configured loader, required packages and open-scene XR wiring to the Console.
3. Choose a **session-only** testing mode from the same menu. This does not save or modify `PGNew.unity`: use **Automatic** for normal HMD detection, **XR Simulator** for editor input testing, and **Real OpenXR** when a runtime is already active.
4. Enter Play Mode, then open the cross-platform **DEBUG / F4** panel. In XR it is a tracked-ray world-space panel; on desktop it is screen-space. It displays HMD/controller state, active loader, latest/average/p95 frame time, CPU/GPU timing when available, frame-budget compliance, allocation, quality profile and vegetation draw counts.
5. If the panel reports `HMD False`, stop Play Mode, verify the runtime sees the headset, then start Play Mode again. The scene intentionally chooses desktop/XR only during startup and does not hot-swap rigs during a hike.

Select a mode using **Tools → Arunika → Testing**, then press Play. The Basecamp world-space travel board is usable with XRI UI rays. The installed simulator prefab supplies its own input bindings and help UI.

## World structure

- `WORLD/Terrain`: individually culled faceted mesh chunks with mesh collision (the source was mesh terrain, not Unity Terrain).
- `WORLD/Water`: preserved four lakes and connected cascade chain, plus Telaga Rimba and Telaga Pakis under `Exploration lakes` (36 × 46 m each).
- `WORLD/Trails`: 25 purpose-authored route sections, forest loops, eastern bypass, western escape, high grassland ridges and a dead-end sunrise viewpoint.
- `WORLD/Vegetation`: spatial sectors using instanced vendor meshes, three distance bands and simple trunk collision.
- `WORLD/Alpine Visual Revision`: dense grass cells and optional Pos3 rock scramble. The latest relief, textured trees, continuous ground shading and diagnostics revision is documented in `Reports/AlpineRevisionNotes.md`.
- `WORLD/DistantWorld`: continuous low-detail terrain skirt around the medium map. `WORLD/Playable Boundaries` holds the outer collision walls.
- `GAMEPLAY`: 23 named landmarks and travel arrivals, including Gua Embun and both new forest lakes.
- `INTERACTABLES`: camp props, trail markers and equipment.
- `WILDLIFE`: Animals_FREE chickens and deer, with distance-sleeping behaviour, pet/trust overlays and nearby following after three pets.
- `AUDIO`: overlapping, smoothly crossfaded environment regions.
- `LIGHTING`, `XR`, `DEBUG`, `OPTIMIZATION`: scene infrastructure.

## Asset and code ownership

Generated assets and derived materials live under `Assets/HikingWorld`. Vendor files and the source scene are retained. `HikingWorldBuilder` is an editor-only one-shot authoring tool, not runtime terrain generation. Its build command refuses an existing WORLD hierarchy to prevent accidental rebuilds.

## Runtime systems and code map

This section describes the live systems, their responsibilities, and the scripts to change when extending the game. Runtime UI is built in code so it can choose a screen-space Canvas on desktop/touch and a tracked-ray, world-space Canvas in XR without maintaining separate prefabs.

### Main menu, character setup, and loading

- `Runtime/ArunikaMainMenu.cs` owns the standalone `ArunikaMainMenu` scene. Halaman pertama adalah beranda permainan berbahasa Indonesia; kustomisasi, pengaturan awal, dan layar pemuatan dipisahkan menjadi halaman terpisah. Ia merender thumbnail asli untuk setiap outfit/rambut/ekspresi yang tersedia memakai kamera klon terisolasi, menyimpan pilihan dengan `HikingCharacter.Save()`, lalu menampilkan progres saat `PGNew` dimuat secara asinkron.
- `Runtime/HikingCharacter.cs` activates the selected skinned meshes and persists the three selected indices in `PlayerPrefs` under `Arunika.Character.*`.
- `HikingCharacter.heightCentimeters` is authoring/runtime profile data with an explicit **150–190 cm** clamp and 170 cm reference. The main-menu slider persists it as `Arunika.Character.HeightCm`; the avatar reads the same profile when `PGNew` starts.
- `Runtime/CharacterPreviewDrag.cs` handles pointer dragging on the large preview portrait.
- `Runtime/HikingPlayerAvatar.cs` loads that saved appearance into the world avatar, positions it from the active rig, and hides head/hair rendering in first-person using shadow-only renderers. This prevents the player face/body from appearing in the first-person camera.

### Pause, settings, HUD, and journal

- `Runtime/HikingSettingsHUD.cs` owns the always-available trail HUD and the paused menu pages: pause/title, settings, controls, journal, objectives, and NPC dialogue. `Show()` pauses simulation and disables locomotion; `Close()` restores their previous states. The screen stays readable as screen-space UI on desktop and is placed in front of the user as a tracked-ray Canvas in XR.
- `Runtime/HikingFieldBookUI.cs` is the partial companion that builds the journal tabs and nine-slot icon hotbar. It deliberately reads live `HikingHotbar`/`HikingBackpack` state rather than keeping a parallel inventory.
- `Runtime/HikingSettings.cs` persists quality, audio, range, shadow and adaptive-resolution preferences by device class. `Runtime/HikingDebugHUD.cs` is the separate F4 diagnostics panel and reports frame time, device state and active XR loader.

### Interaction, equipment, and inventory

- `Runtime/MountainPlayer.cs` performs the desktop reticle raycast. **E** uses an action, mengambil item, atau memakai ransel; **I** adalah satu-satunya tombol desktop untuk membuka/menutup inventaris ransel. `ReleaseHeldForInventory` is the explicit hand-off boundary that lets `HikingBackpack.Store` store an item currently held on desktop without duplicating it. The same script maintains the desktop held-item pose; `HikingInteractable` registers the equivalent XRI grab/activation events.
- `Runtime/HikingInteractable.cs` is the common component for physical equipment. It owns on/off state and optional `Light`, sends equipment progress to `HikingExpedition`, and routes backpack activation to `HikingBackpack`. A lantern uses `HikingDynamicLight` for a subtle live flicker; both lantern and Senter use actual Unity lights, not an emissive-only fake.
- `Runtime/HikingHotbar.cs` owns nine references to real `HikingInteractable` scene objects. It never creates an item: collect hides the original, selection equips the original, and `ReleaseForDrop` restores it to the world. `ToggleSenterLight` is the one Senter action invoked by **L**.
- `Runtime/HikingBackpack.cs` makes the physical pack wearable and stores overflow references only after it is worn. Its fixed 4×3 visual inventory holds 12 slots. Retrieval returns an item to a free hotbar slot first, then safely drops it in the world only when all nine hotbar slots are full. Worn packs are positioned behind the player’s shoulder/head direction for desktop and XR, so they do not block first-person view.
- `Runtime/HikingWorldPrompt.cs` creates non-clickable item labels that face the active camera. The same labels are spatial in desktop and VR, showing what the object is and the appropriate E/grab action.
- `Runtime/PixelFantasySkin.cs` is the visual adapter for the imported **Pixel UI Fantasy Free** kit. Runtime-safe copies of its parchment frames, button states, slots, progress art and pixel font live in `Resources/PixelFantasy`, so runtime UGUI does not depend on `UnityEditor` APIs.

### UI ownership and interaction boundaries

The runtime UI is deliberately split by responsibility instead of making one controller own every decision:

- `ArunikaMainMenu` owns only the pre-game flow (**main menu → character editor → loading → PGNew**) and profile authoring.
- `HikingCharacter` owns the selected visual variants and the height profile; it does not know about menu widgets.
- `HikingHotbar` owns the 1–9 quick-slot references and the focused Senter command; it does not create, clone or permanently hide a physical item.
- `HikingBackpack` owns overflow-object references. `MountainPlayer.StowHeldForInventory` is the explicit desktop hand-off it calls before storage, preventing duplicates and hidden coupling to the player’s private held state.
- `HikingSettingsHUD` owns in-game pause/settings/controls pages, while `HikingFieldBookUI` owns the live, nine-slot Pixel UI Fantasy hotbar presentation.

### Pixel UI Fantasy Free integration

The imported `Assets/PixelUIFantasyFree` package is now used by every generated runtime UGUI surface: main menu, character editor, loading screen, HUD, hotbar, ransel, pause, settings and controls. `PixelFantasySkin` applies its 9-sliced parchment panels, button state sprites, framed slots, progress art and pixel font consistently while retaining the project’s screen-space Canvas and OpenXR `TrackedDeviceGraphicRaycaster` path. This keeps visual styling separate from inventory/player ownership and does not change interaction input routes.

### NPCs, animals, and exploration

- `Runtime/HikingNPC.cs` exposes Indonesian greeting, advice and route text. `Runtime/HikingDialogueUI.cs` (the other `HikingSettingsHUD` partial) builds the portrait dialogue card, pauses play during conversation and restores the prior pause state on close.
- `Runtime/AnimalCompanion.cs` and `Runtime/WildlifeAgent.cs` implement local habitat activation, pet/trust feedback and following after repeated interactions. Animal interaction enters through the shared `HikingAction.Use()` path, so keyboard E and XR select use the same gameplay outcome.
- `Runtime/HikingExpedition.cs`, `Runtime/ExpeditionTask.cs`, `Runtime/HikingVitals.cs`, `Runtime/HikingClock.cs`, `Runtime/CaveExpedition.cs`, and `Runtime/HikingDiscovery.cs` own objective progress, side tasks, stamina, time, cave order and notices respectively.

### Why OpenXR/XRI rather than Meta-only XR

The project uses Unity **OpenXR** and **XR Interaction Toolkit (XRI)** as its primary VR interaction layer. OpenXR provides one standard application API for multiple PC runtimes and headset families; XRI supplies the shared grab, activate, locomotion, UI-ray and simulator building blocks. This means the same interaction code works for desktop simulation, Linux OpenXR runtimes such as ALVR/SteamVR, and supported standalone targets without making the gameplay depend on a Meta-only SDK.

`com.unity.xr.meta-openxr` is still installed for Meta Quest/OpenXR feature support, but it is an OpenXR feature provider rather than the game’s only interaction path. Physical headset testing remains necessary: an Editor simulation or a successful compile does not prove controller tracking, runtime selection or device performance.

### XR startup policy

Standalone no longer initializes an OpenXR loader automatically on every desktop Play session (`m_InitManagerOnStart: 0`). This avoids the Linux `DllNotFoundException: UnityOpenXR` when no headset runtime is running. Desktop remains the default. For real VR, start the headset/OpenXR runtime first and select **OpenXR Nyata** from the main-menu settings; this project’s XR rig and XRI interaction layer then provide controllers, tracked rays, grab, activation, and world-space UI.

### Scene audit

`Reports/SceneAudit.md` records which scenes are included in the build and which legacy/example scenes remain on disk. It is an audit only: no scene files were deleted.

The initial backup of Assets, Packages and ProjectSettings is outside the project at `/home/willy/UnityBackups/PGNew-before-hiking-20260929-002113.tar.gz`.

The pre-medium revision backup is `/home/willy/UnityBackups/PGNew-before-medium-20260929.tar.gz`. The playable terrain now measures **1,280 × 1,664 m**, with the original main progression and lake basin retained. The scenery skirt extends beyond that footprint.

`ArunikaMediumPass` is a one-shot migration. `ArunikaMediumFinish` repairs the horizon/cave normals, combines timber decks into spatial sectors and removes orphan tree colliders. Do not rerun the initial builder or terrain refinement on the finished scene.

### Exploration and quality

- Gua Embun: winding two-ended cavern, amber markers, a crouch passage, narrow traverse with a small hop and recovery ramps, and three ordered expedition checkpoints.
- Trail stamps at Pos1, Pos2, Pos3, Grassland and Summit; lake observation board and optional balance stones.
- Compass, journal, bottle, backpack, lantern and flashlight use the shared equipment activation method.
- `HikingAction.Use()` is shared by desktop E and XR select. `AnimalCompanion` and `HikingDiscovery` subscribe to it. The desktop field journal and XR world-space overlay show feedback.
- Default profile is VR Low. Vegetation is concentrated around routes and the lake; trees use cheaper vendor meshes, shorter ranges and no shadow casting. Quality profiles scale distant density; near-camera density is preserved.

`EnvironmentZone` owns authored regional settings; `EnvironmentManager` blends them. `MountainPlayer` bridges input, rigs and debug travel. `HikingInteractable.Activate()` is shared by desktop and XRI activation. `RegionalVegetation` owns spatial instancing data. `WildlifeAgent` owns lightweight animal state. `MountainQuality` selects derived pipeline assets without overwriting the project's original pipeline.

`HikingInput` collects keyboard, touch and XR button commands; `HikingTouchHUD` builds the touch control Canvas; `XRHikingTraversal` owns vertical XR motion and stance. `HikingPushable` owns grounded push/pull mechanics. `CaveExpedition` owns ordered cave progress. Input UI queues commands and does not move gameplay objects directly.

`ForestArtPass` and `MountainTraversalPass` are guarded one-shot migrations. Do not rerun them on their completed revisions. The pre-traversal backup is `/home/willy/UnityBackups/PGNew-before-traversal-20260930.tar.gz`.

The five ambience loops are deterministic **synthetic placeholder audio**, generated for this scene. Replace them with licensed field recordings for final production sound. Forest/bird, stream, waterfall, basecamp and wind zones are wired to real AudioSources.

## Verification records

### Interactive selection and parchment dialogue — October 4 follow-up

- Added bidirectional appearance selectors, eased preview translation/rotation and pointer drag rotation. Updated mobile landscape customization check passes **16/16**, including previous selection, animated settling and synthetic touchscreen selection.
- Replaced overhead NPC speech with `HikingDialogueUI`, a shared HUD page inspired by the supplied portrait/parchment/response reference. Existing Indonesian NPC lines remain the greeting/advice source; the route response is currently shared guidance. Dialogue is text-only.
- Portraits use an isolated animated clone with scripts/collision disabled and a small render texture. Conversation close releases the clone/camera, and HUD destruction releases the texture.
- `Reports/DialogueDesktop.txt`: **9/9** including response raycast, branching and pause restoration. `Reports/DialogueXR.txt`: **8/8** simulated checks including viewport fit. Physical tracked-ray validation remains pending. Captures: `Assets/Screenshots/NPCDialogueDesktop.png`, `NPCDialogueXR.png`, and refreshed `CharacterMenuMobile.png`.

### Characters, collision and standalone menu — October 4

- `Assets/Scenes/ArunikaMainMenu.unity` is first in build order, followed by PGNew. Its animated portrait, customization buttons and independent loading flow support screen-space desktop/touch and world-space simulated XR UI.
- Added mesh collision to **76/76** Untitled.glb scene meshes. `ForestCollision` spatially indexes **84,136** tree instances across existing vegetation regions and pools nearby trunk capsules. A runtime check verified actual CharacterController blocking by a trunk.
- Player uses `Prefabs/ArunikaHiker.prefab`, sharing a valid humanoid skeleton across skinned customization parts. Stage 49 reduces the player body to **92%**, with a **1.65 m** desktop/touch collision capsule, **1.52 m** eye height and **0.25 m** radius. XR retains tracked head height. Looking vertically no longer lifts/sinks the avatar feet.
- Added **12** walking NPCs at camps, posts and Summit, with Indonesian dialogue through the shared interaction action. Horse, kitty and chicken samples moved **2.61 / 4.04 / 2.17 m** respectively with active walking animation. Dialogue is text, not recorded speech.
- Rebuilt the Senter derived mesh to **34 cm**, lamp end along local +Z; repaired beam, collider and table support. The hotbar now uses six outlined square icon slots with active equipment/brightness highlighting.
- Character world probe: **9/9**; authoring audit: **5/5**; standalone desktop customization: **10/10**; standalone XR preview: **6/6**. Standalone mobile landscape: **13/13** at **1280×720**, including a synthetic Input System touchscreen press/release routed through the actual UI module and a ≥44 px customization button height.
- Main-menu → PGNew → main-menu round trip: **4/4**, checking appearance transfer, fresh gameplay, expedition unloading and pause reset. Gameplay UI/equipment reports are `Reports/LivingRuntime*.txt`; these exercise shared commands and pointer handlers. XR checks do not establish physical ray/grab operation.
- After the icon-slot/player-size follow-up, desktop and touch gameplay checks pass **36/36** each. Shared traversal passes **16/16**, including a **0.79 m** shared and keyboard-driven jump. Keyboard injection is isolated from hardware device re-enable state; earlier runs intermittently failed that check, so physical keyboard playthrough remains valuable.
- XR hotbar is raised into the forward viewport. The trail HUD is placed at 0.85 m with proportional scaling, reducing occlusion by table props; pause menus retain their enlarged 1.65 m placement. The latest XR gameplay probe passes **25/25**, including the hotbar viewport-boundary assertion. Simulator controller/help overlays remain visible in review captures.
- Post-character Editor timing at 1280×720, VRLow, adaptive 0.90: **787 frames, 19.09 ms average, 23.99 ms p95**, 177 vegetation draws; only **28/787** frames met 16.67 ms. Focus was recorded for only 259 frames, so this is limited Editor evidence, not a player/device benchmark or sustained 60 FPS result.
- Screenshots: `Assets/Screenshots/CharacterMenu*.png`, `CharacterWorld.png` and `LivingExpedition/*Icon hotbar.png`. Mobile layout was visually reviewed in landscape; physical Android and Quest 2 validation remains pending.
- Cleanup removed **six unreferenced generated materials** (11,214 bytes); no empty asset folders were found. All scenes and vendor assets were retained. Rollback: `/home/willy/UnityBackups/unused-arunika-materials-20261004.tar.gz`; scene/assets backup: `/home/willy/UnityBackups/PGNew-before-characters-collision-20261004.tar.gz` and `PGNew-live-before-characters-20261004.unity`.
- Linux Editor still logs `DllNotFoundException: UnityOpenXR`; physical OpenXR/ALVR, tracked Senter grabbing/orientation, Android/Quest builds and sustained device 60/90 FPS are unverified. Existing cave entrance/shoreline art and continuous-route verification remain follow-up work.

### Living expedition revision — October 3

- Imported `Assets/FBX/Senter.glb` as a 34 cm equipment-table pickup. `HikingHotbar` owns the actual scene object, supports equip/pack, on/off and placement, and connects activation to the preparation objective. Its 32 m spotlight casts no shadows.
- Authored 66 mixed-species camp/lake animals plus 12 horses. The current audit counts 60 deer, 40 chickens, 12 dogs, 12 kitties and 12 horses with animation controllers; no tiger/penguin placements. New groups retain pet/trust/follow and journal interactions, with 85 m habitat activation.
- Varied 32,645 spruce transforms, including 2,806 larger mature trees, and added 699 instanced broadleaf trees with three LODs. Moon intensity increased from .16 to .28 with brighter cool ambient light and a broader moon halo.
- Added Telaga Damar and Telaga Senja (36 × 46 m each), connected shore paths and Gua Damar, a 12 m deep rock grotto. Gua Embun received continuous hillside cover; both caves retain walkable approaches. Added 372 shoreline rocks. Stage 40 reseated vegetation after terrain/cover changes.
- Main menu now has expedition artwork and responsive columns. Journal has Places, Field Notes and Wildlife tabs, destination previews, selected-row/tab highlighting and a destination scrollbar. Long notes scroll. VR uses a larger single-column world-space menu with at least 20 px menu typography; it remains fixed where opened. Camp signs have corrected front/rear lettering.
- `Reports/LivingAudit.txt`: all 18 checks pass, including 48 Gua Embun and 15 Gua Damar supported centerline samples, crouch clearance at the intentional lintel, table support and instancing materials. Sampling does not establish continuous cave traversal.
- Desktop/touch probes use UI raycasts and pointer handlers; the XR probe calls pointer handlers directly and verifies the world-space raycaster configuration. Shared equipment commands are exercised directly. These are Editor simulations, not physical touch, XR controller-ray or headset validation. See `Reports/LivingRuntime*.txt` for current pass counts.
- Touch preview passes 28/28 checks; the enlarged XR menu passes 19/19 simulated checks, including scrolling. Thin XR pointer renderers avoid the initial oversized-beam transition seen in review captures. OpenXR startup still logs `DllNotFoundException: UnityOpenXR` in this Linux Editor.
- Captures: `Assets/Screenshots/LivingExpedition/`. Rollback: `/home/willy/UnityBackups/PGNew-before-living-expedition-20261003.tar.gz`. Stages 39–46 are authoring migrations, not startup code; do not rerun completed stages blindly.
- PC/Android/Quest 2 builds, physical input testing, settings persistence across relaunch, full continuous hiking traversal and sustained 60/90 FPS remain unverified.

### Dense trail revision — October 3

- Start time corrected to **23:00 WIB (11 PM)**, for the overnight preparation/hike before the following sunrise. Title copy, clock default, scene value and sunrise regression now use 23:00.
- Stages 35–36 restore 437,958 duplicated upper-terrain vertices from the gentler pre-gully meshes, add **32,645 trees** and **22,289 understory bushes**, and introduce **12 fallen-log obstacles** (six jump, six crouch) across the lower forest routes. New vegetation uses 48 m spatial cells, instancing and three LOD levels; understory draw range is 48 m before quality scaling.
- Jump trunks have a 0.50 m collision height. Crouch trunks have 1.28 m clearance underneath. Physical collision and the existing shared traversal input handle the obstacles. Nearby approach hints describe crouch/jump and the option to go around.
- October 3 runtime verification: **12/12 actual log crossings passed** using the desktop CharacterController and shared jump/crouch commands (`Reports/FallenTreeRuntime.txt`). The **21/21 sunrise regression** passed with the corrected 23:00 night start (`Reports/SunriseRuntime.txt`). Physical XR traversal remains unverified.
- Final route sampling identifies exactly the 12 intentional fallen trunks and no other sampled obstructions. Duplicate terrain seam and teleport-mask mismatches remain zero. The vegetation audit has zero invalid batches or unsupported materials; two of 19,310 sampled roots differ by >1.2 m from the topmost physics surface (maximum 2.01 m), so prop-overlap/root placement is not fully clean.
- October 3 12:28 night/Basecamp Editor sample: 872 focused frames at 1189×740, **17.22 ms average, 18.96 ms p95**, VRLow, adaptive 1.00, 152 vegetation draws. Only 188/872 frames met 16.67 ms. This is not a sustained 60 FPS or Quest 2 result; settings/resolution differ from the October 2 sample.
- Cave exterior has a collidable hillside cover with vegetation and buried rock framing. Pale trail strips now use textured brown ground shading. The cave entrance and trail-edge silhouettes still need art refinement; captures are in `Assets/Screenshots/DenseTrails/`.
- Rollback before these changes: `/home/willy/UnityBackups/PGNew-before-dense-trails-20261003.tar.gz`. Additional density has not been validated on Quest 2 hardware.

### Terrain relief revision — October 2

- Saved actual terrain changes in PGNew using guarded stages 31–33 in `Editor/TerrainReliefRevision.cs`: 76,351 unique grid positions sculpted (maximum 33.04 m height change), drainage gullies on mountain flanks, revised lake shoulders and altitude-dependent earth/meadow vertex colors.
- Replaced the visible four-band scenery skirt with 28-ring continuous foothills; original scenery meshes remain in the scene with their renderers disabled. Playable terrain meshes are cloned assets. The 1,280 × 1,664 m playable footprint remains.
- Vegetation was reseated to the exact terrain triangles. Latest sampled-root audit: **17,058 samples, zero >1.2 m from the surface, maximum 0.06 m**; zero invalid batches. Ground and vegetation shaders report supported with zero errors.
- Route audit after sculpting: all 25 routes have zero sampled obstructions and zero grades over 45°; duplicate terrain height mismatches and teleport-mask mismatches are zero. These are sampled geometry checks, not a continuous traversal test.
- Same-camera comparisons: `Assets/Screenshots/TerrainRelief/Before/` and `After/` contain Overview, Tarn, Telaga Arunika, Pos3 slopes and Summit outlook. The distant landscape silhouette is substantially changed; Tarn still has a visibly artificial raised rim and plain boardwalk strips. Those captures should not be treated as final terrain art approval.
- Backup: `/home/willy/UnityBackups/PGNew-before-terrain-relief-20261002.tar.gz`. No new device-performance claim is made for this terrain revision.

### Sunrise expedition revision

- Start at **23:00 WIB on day 1** for preparation. Activate a water bottle and switch on a portable torch/lantern. Visit **Sunrise Spur on day 2**, face east between **05:45–06:30**, and watch for ten seconds; then reach **Summit**.
- Eight camp rest signs advance to the next **04:45**. The Sunrise Spur waiting sign advances to **05:45**. Menus freeze simulation time. Rest restores stamina; sprinting drains it, walking/resting recovers it, and water gives a recovery boost. Exhaustion limits sprinting while walking remains available.
- **Trail Tasks** in the title/pause menu records the main objective plus: pack out five discarded bottles (Basecamp, Pos1, Lakeside Camp, East Camp, Forest Shelter), record three different animals, inspect both Telaga Arunika bridge ends, and record the Gua Embun shelter note. Progress is session-local.
- Eight extra grabbable torches and eight warm fixed camp lanterns reuse existing equipment. Fixed lamps update at 2 Hz, activate only at night within 32 m, and cast no shadows. Lower quality profiles allow two additional lights per object; higher profiles allow four.
- Night sky now has an analytic moon disc, surface variation, halo, stars, cool clouds, and a warm eastern sunrise. One directional light alternates between sun and moon; fog and ambient colors follow time. Ground/trail/foliage shaders now accept local lights; water and distant tree impostors darken at night.
- New code: `HikingExpedition`, `ExpeditionTask`, `HikingVitals`, `TrailNightLight`; guarded authoring menu **30 Sunrise expedition and night camps**. Rollback: `/home/willy/UnityBackups/PGNew-before-sunrise-20261002.tar.gz`.
- Quest 2 hardware timing and tracked-pointer interaction still require device validation. These lighting limits are implementation budgets, not proof of 90 FPS.
- `Reports/SunriseRuntime.txt`: **21/21 checks passed** on October 2 at 20:09, covering the preparation/rest/dawn/summit sequence, all four side-task types, nearby night-light activation, and all five supported shaders without shader errors. The probe invokes shared interactions directly and uses landmark travel; it does not establish a continuous walk-through or real controller usability.
- After the HUD follow-up, title/pause/settings regression passed **12/12** at 20:13. An isolated shared traversal rerun passed **16/16**, including a 0.79 m desktop jump apex and keyboard Space. This supersedes the stalled earlier jump run, but does not verify headset jumping. Captures: `Assets/Screenshots/SunriseTitle.png`, `SunriseTasks.png`, `MoonlitCamp.png`, and `ArunikaMoon.png`.
- Isolated night/Basecamp Editor sample at **20:15:12**: 872 focused frames, **17.23 ms average (~58 FPS), 18.27 ms p95**, 601×707 Game view, Intel Iris Xe, VRLow, adaptive 0.90, 43 vegetation draws. Only 123/872 frames met 16.67 ms. This is a single small-resolution Editor sample, not a sustained 60 FPS or Quest 2/90 FPS result.

### Earlier October 2 expedition revision

- Added **Telaga Arunika**, approximately 42 × 124 m, beneath the 46.2 m Canopy Bridge near East Camp. Use Journal → Telaga Arunika to visit.
- Increased 5,698 off-trail mature trees to 1.35–1.85 times their previous scale; retained GPU instancing and three LOD levels. Reduced ground-cover range to 50 m before quality scaling.
- Added 58 animated animals across ten proximity-controlled habitats, bringing the authored total to **116**. Existing deer/chicken assets and companion interactions are reused.
- Relaxed terrain relief, cut a grounded stream channel, inset the four older lakes into closed collidable banks, and replaced earth fins across the lakes with timber boardwalks. These are still stylized mesh basins; their plateau-like outer landforms and boardwalk presentation need further art refinement.
- Gua Embun entrance: approximately **(-310, 24, -105)**, near Hidden Clearing. Added signs and field-guide directions; Journal → Gua Embun provides direct access.
- Rebuilt the primary HUD/menu with Inter typography, a title screen, paused settings/journal flow, quieter location/time display and device-aware Canvas layout. XR menus use tracked pointers and stay fixed where opened; headset tracking continues while simulation/locomotion pause.
- Settings use separate PC/Mobile/VR preference keys (volume shared). F5 opens Settings; Save & Back persists changes.
- PC/mobile budget 60 FPS. XR adaptation uses reported headset refresh, falling back to a 90 FPS budget. This configures a target, not measured performance.
- `ExpeditionRuntime.txt`: **12/12** menu/settings checks passed. `ExpeditionCrossing.txt`: **185/185** grounded samples at roughly 25 cm spacing, zero blocked samples. Latest geometry audit: zero sampled route obstructions, terrain seam mismatches or teleport-mask mismatches. Custom shaders: supported, zero compile errors.
- Current Editor performance is unreliable: the isolated October 2 11:46 sample recorded 1001.64 ms average despite reporting focus. Sustained 60 FPS on PC/mobile/VR and 90 FPS VR remain **unverified**. Hardware builds and continuous traversal tests are still required.
- Latest traversal rerun passed 14/16 checks; shared-jump and keyboard-jump checks failed during the stalled Editor session (zero sampled jump apex). Crouch/headroom, push/pull, keyboard-free touch movement, inventory and cave checkpoint checks passed. Jump needs a stable-frame rerun; the earlier 16/16 result does not supersede this failure.
- Rollback: `/home/willy/UnityBackups/PGNew-before-lake-menu-20261002.tar.gz`. Stages 26–29 are guarded one-shot migrations; do not rerun completed stages.
- Review images: `Assets/Screenshots/ExpeditionTitle.png`, `ExpeditionSettings.png`, and `Assets/Screenshots/Noon/Telaga Arunika.png`.

### Earlier noon revision evidence

The noon revision adds a 46.2 m canopy bridge, 32 animals in eight distance-activated habitats, a clock and settings HUD, and four recessed lake surfaces. See `Reports/NoonRevision.txt` and `Reports/NoonRuntime.txt`.

The October 2 canopy correction replaces the dense fern-like branch atlas with separated secondary twigs/needles, enables alpha-to-coverage, softens directional foliage lighting, and rebakes both distant impostors. `RegionalVegetation` now selects tree LOD per instance instead of per whole cell. Close-up and landscape captures are under `Assets/Screenshots/Noon/`. The vendor spruce geometry is still card-based; this is not a photoreal tree replacement.

Current verification: eight noon runtime checks, four debug-HUD checks and all sixteen desktop/shared traversal checks pass. The latest terrain audit reports zero sampled route obstructions, duplicate seam mismatches or teleport-mask mismatches; bridge audit has six grounded deck samples and zero blocked center samples. October 2 Editor timing initially exhibited roughly one-second frame intervals even with the focus flag true. After those stalls cleared, a sample averaged 16.84 ms with 22.97 ms p95, but overlapped the traversal probe and had inconsistent focus. Consult the latest `FrameBudget-Desktop-Debug.txt` for the subsequent isolated sample. PC player, Android device and physical XR measurements remain required; sustained 60 FPS is not established.

See `Reports/Before.txt`, `Reports/Build.txt`, `Reports/Validation.txt`, and `Reports/Geometry.txt`. Runtime smoke tests write a separate report per testing mode. Review captures are in `Assets/Screenshots/Arunika/`.

The geometry audit samples longitudinal route grades, capsule obstructions, duplicate terrain edge vertices, instancing materials and teleport masks. The runtime smoke test checks all 21 travel destinations, settling under gravity, a single active listener, shared equipment/discovery activation, animal trust, audio playback and quality cycling. These checks do not replace a continuous full-route playthrough, controller-input testing or a physical-headset performance measurement.

**Tools → Arunika → Testing → Measure frame budget** runs an 18-second Game-view sample (3-second warmup) and attempts to focus the Game view. Reports use runtime Update delta times and record application focus. This session experienced unfocused Editor throttling, so these captures do not establish consistent 60 FPS. REST profiler FPS is unreliable in this Editor session; use the frame-budget reports rather than its approximately 1,000 FPS value. The 60 FPS / 16.67 ms target must be measured separately in PC, Android/Web and headset builds. See `Reports/MediumRevisionNotes.md` for measured results and remaining checks.
