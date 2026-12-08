# Mountain traversal and density revision — 2026-09-30

Scene: `Assets/Scenes/PGNew.unity`.
Backup: `/home/willy/UnityBackups/PGNew-before-traversal-20260930.tar.gz`.

## Authored changes

- Added 5,068 near-route trees and 15,200 understory instances to the preceding forest revision (51,479 trees and 76,100 grass/shrub instances in total). Existing distance/frustum culling and three LOD bands remain active.
- Added 52 rock outcrops near six mountain viewpoints and extra water-worn bank stones around all four existing lakes.
- Added a moving, two-scale cloud sky, atmospheric distance fog, brighter canopy materials, and a minimum skylight contribution for vegetation drawn without light probes.
- Replaced periodic water-normal waves with noise-derived ripples.
- Moved 13 obstructing art props away from authored paths. Latest geometry audit: no sampled route obstructions, no duplicate-vertex seam mismatches, no teleport mask mismatches, no unsupported instancing materials.
- Excavated the cave approach, removed overlapping old shelter dressing, added a low crouch passage, narrow traverse hop, recovery ramps, visible amber guides, and ordered checkpoint progression. Joined the cave's inner and outer shells at both portals.
- Five grounded, collision-constrained push/pull boulders at Basecamp, Pos1, Lake, Hidden Clearing and Forest Shelter.

## Runtime changes

- Shared input commands support desktop keyboard/mouse, mobile touch UI and XR primary/secondary buttons.
- Desktop jump has input buffering and short ledge grace; crouch adjusts camera/capsule with an overhead clearance check.
- XR jump uses the XRI body transformer. Physical and assisted crouch adjust the capsule; the assisted offset is applied to the camera-floor parent rather than overriding the tracked camera pose.
- Touch safe-area Canvas includes movement pad, look drag, Jump, Crouch, Use, Activate, Push, Pull, Brisk and Journal. HUD shows stance and cave progress.
- Push/pull ownership is exclusive between desktop and XR select. Controller movement and keyboard/touch commands drive the same rigidbody logic.

## Verification

`Traversal-Desktop-Debug.txt`: 16 passing checks, including a 0.81 m jump apex, blocked standing under a low ceiling, 0.71 m push displacement, reverse pull, keyboard-free movement, real backpack storage/retrieval, and cave checkpoint completion.

`Traversal-XR-Simulator.txt`: 11 passing checks, including a 0.66 m shared-command jump, assisted crouch/standing capsule restoration, brisk locomotion, backpack storage/retrieval and one active listener. These calls test shared commands, not physical controller bindings or XR ray interaction.

`TraversalWiring.txt`: scene components wired, five pushables, three cave checkpoints; vegetation/water/sky shaders supported with zero compiler errors.

`TouchUI.txt`: seven passing checks using EventSystem raycasts/pointer events, including a 0.79 m touch-button jump, crouch, ten controls, journal opening and inventory close/control restoration. This verifies UI dispatch in the Editor, not a physical phone build.

## Additional completion pass

- Added Telaga Rimba and Telaga Pakis with excavated terrain basins, water access interactions and journal destinations. Six lakes and 23 destinations now exist. Locations are recorded in `ExtraLakes.txt`; the vegetation totals above precede clearing the new basins.
- Added a six-slot backpack that stores/retrieves actual scene equipment and rejects nested backpacks and selected equipment. Screen-space UI serves desktop/touch; world-space UI includes the XRI tracked graphic raycaster.
- Added XR brisk input (left stick click, editable 1.65× multiplier), removed deprecated gravity setter calls when a GravityProvider exists, and verified XR assisted stance restoration.
- Additional backup: `/home/willy/UnityBackups/PGNew-before-extra-lakes-20260930.tar.gz`.
- Dressed the two new shores with 92 stones, added darker bank vertex colors, and introduced height-based canopy shading and per-tree tint variation. Review captures: `Assets/Screenshots/Arunika/Telaga Rimba.png` and `Telaga Pakis.png`.
- Latest `Runtime-Desktop-Debug.txt` completed with zero failed checks, including all 23 arrivals, animal pet/trust/follow, equipment activation, quality cycling and audible ambience. Editor sample: median 11.5 ms, p95 21.3 ms over 2,654 samples; this does not establish sustained 60 FPS or target-device performance.
- Final main-route geometry audit still reports zero sampled obstructions, zero duplicate-vertex mismatches and zero teleport-mask mismatches. Three authored shaders are supported with zero reported compiler errors; the final Console error query returned zero.
- Final scene state: PGNew saved, `isDirty=false`, Edit Mode, Desktop Debug selected, touch preview off. Continuous cave traversal, physical XR ray/select/button bindings and device builds remain unverified. Cave and shoreline visuals still have visible procedural regularity.

`Geometry.txt`: sampled main-route checks passed. These samples do not establish continuous full-route or full-cave walkability.

Physical headset/controller input, Android player execution, browser builds, and sustained target-device frame budgets require device-level validation. Higher density is authored, not evidence of meeting 60 FPS. Drinking/resting/tree inspection currently provides interaction feedback; there is no survival/hydration simulation.
