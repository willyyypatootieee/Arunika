# Medium revision — 2026-09-29

## Saved content

- PGNew playable terrain: 1,280 × 1,664 metres (2.13 km²), down from 2,304 × 2,304 metres (5.31 km²).
- 194 outer terrain chunks removed; 130 retained. Main routes, camps, lakes and summit retained.
- 13,616 vegetation instances retained in 1,323 groups, concentrated near routes/lake. High-detail source meshes replaced with cheaper LOD meshes; shortened ranges, distant density scaling, no vegetation shadows.
- 11,257 far-route trunk colliders removed during trimming, plus colliders belonging to culled outer sectors and orphaned trees.
- Timber trail decks combined into 64-m spatial sectors to reduce submissions.
- Gua Embun walk-through rock shelter, two switchable lamps, journal discovery, desktop/XR travel destination.
- Five trail stamps, lake observation discovery, seven optional balance stones, compass and journal equipment.
- Ten animals support shared desktop/XR petting, trust overlays and nearby following after three pets.
- Desktop field-journal HUD and XR status overlay; reduced mist/cloud particle counts.
- Corrected horizon triangle winding and cave opposing-face normals. Boundaries separated from distant scenery.

## Checks

- Scene validation: zero errors; one active audio listener.
- 25-route geometry audit: no sampled obstructions, maximum longitudinal grade approximately 31°, zero shared terrain vertex mismatches, zero teleport-mask mismatches, all instancing materials supported.
- Desktop input injection: W movement, F3 flight on/off, and E ray petting all passed.
- Desktop and XR Simulator runtime reports check 21 arrivals, equipment, quality switching, animal trust and ambience. Latest reports also cover discovery actions and lamp toggles.
- Viewpoint captures reviewed at Basecamp, lake, cave and overview. This is a development-quality world; steep basin cliffs and repetitive terrain cuts still merit an artistic pass.

## Performance evidence

REST rendering snapshots before/after the medium pass:

| Counter | Before | After (desktop Basecamp) |
| --- | ---: | ---: |
| Triangles | 21,546,621 | 1,109,743 |
| Draw calls | 1,479 | 624 |

These are Editor snapshots, not controlled platform benchmarks. Camera state and editor views can affect counters. Do not use the REST FPS value (~1,000); it conflicts with actual runtime delta times.

The dedicated runtime probe observed Editor focus throttling (~1-second frames). The desktop sample had median 11.64 ms but p95 996.93 ms, and only 135/193 frames within 16.67 ms. The simulator focused-probe attempt was also unfocused and throttled. Consequently **consistent 60 FPS is not verified**. The simulator traversal smoke test recorded median 11.2 ms and p95 20.6 ms, which also does not establish a consistent 60 FPS budget.

Remaining verification: focused standalone-player profiling, continuous route/junction traversal, actual XR controller selection/teleport input, and physical-headset/Android/Web builds. Synthetic ambience loops remain placeholders.

Backups: `/home/willy/UnityBackups/PGNew-before-medium-20260929.tar.gz` and the original full-project backup listed in README.
