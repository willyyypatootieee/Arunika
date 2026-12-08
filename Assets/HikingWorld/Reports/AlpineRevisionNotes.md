# Alpine vegetation, relief and diagnostics — 2026-09-30

Scene: `Assets/Scenes/PGNew.unity`.
Backup: `/home/willy/UnityBackups/PGNew-before-alpine-cover-20260930.tar.gz`.

## Authoring

- Replaced 51,301 regional solid-canopy trees with two existing vendor spruce silhouettes, alpha-clipped needle textures, palette-mapped bark, three mesh LODs and MSAA alpha-to-coverage. Original vendor assets are retained.
- Added 346,251 grass tufts in 2,019 spatial cells. Ground coverage uses a jittered distribution, slope alignment and short-range rendering; the ground shader supplies continuous detail beyond the mesh range. Lake surfaces, walking corridors and camp clearings remain excluded.
- Added an independently editable `Alpine Ground` shader and generated repeatable grass/stone detail textures. Terrain normals are averaged at coincident vertices across chunks.
- Sculpted the upper mountain surroundings with up to 54.7 m of extra local relief. Existing trail centerlines, landmark clearings, lake basins, cave and nearby collider footprints are protected.
- Narrowed 25 trail ribbons with irregular widths and added 11 collidable footholds for an optional scramble beside Pos3.
- Reduced Edit-mode distance haze for clearer ridgeline review.

## Debug HUD

`HikingDebugHUD.cs` is a separate optional presentation component on the player. Press **F4** or use the **DEBUG / F4** button. On desktop, Esc releases the cursor for UI clicks. A screen-space Canvas serves desktop/touch; a world-space Canvas with XRI tracked raycasting serves XR.

- Rolling measured FPS, mean milliseconds and 95th-percentile frame time (up to 240 samples).
- Active input mode, quality profile, grounded/crouched/airborne/walking state and measured horizontal speed.
- World position, altitude, current region and cave checkpoint progress.
- Held equipment, push/pull ownership, current interaction prompt and XR device status.
- Five-entry recent action log: movement state, jump/use input, successful actions, grabs/releases, equipment activation, backpack storage/retrieval and quick travel.
- Text refresh is throttled; sampling continues while the panel is hidden. These numbers describe the running player/Editor, not a guaranteed device frame budget.

## Verification

The first applied pass reported zero invalid instancing batches, zero shader compiler errors, and no sampled vegetation roots farther than 1.2 m from the ground (17,101 samples; maximum 0.25 m). All 25 sampled main-route centerlines were unobstructed and terrain duplicate vertices matched.

The subsequent surface finish and runtime checks are recorded in `AlpineRevision.txt`, `AlpineAudit.txt`, `Geometry.txt`, `DebugHUDVerification.txt` and the traversal reports. Review images are under `Assets/Screenshots/Arunika/`.

Desktop runtime regression completed with **16 PASS**, including jump, crouch/headroom, push/pull, keyboard-free movement, backpack storage/retrieval and cave checkpoint callbacks. The initial diagnostics check completed with **4 PASS** for component presence, live frame samples, movement data and UGUI toggling. The first Editor timing capture included multi-second stalls and is not a performance pass; FPS now displays one decimal place so sub-1 FPS is not rounded to a misleading zero.

A later focused sample measured **17.5 FPS / 57.3 ms mean / 60.5 ms p95** before reducing tree range to 420 m (quality-scaled) and LOD thresholds to 16/50 m. This explicitly does **not** meet the 60 FPS goal. A second movement run was contaminated by held physical movement input; the probe now isolates the physical keyboard except for its explicit keyboard-input assertion. Final regression results are in the current traversal report.

Physical phone/headset operation and sustained target-device performance still require device builds. The optional rock scramble has authored collision; full continuous traversal is not established by the sampled route audit.
