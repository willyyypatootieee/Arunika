# Pengunungan — natural environment scene contract

Scene: `Assets/Scenes/Pengunungan_Forest_VR.unity`

## Scope and composition

Expanded mountain range with hiking trails, based on the supplied Unity mountain screenshots. The authored grid is 1,860 × 1,650 m: three times the preceding width and length, or nine times its area. The irregular footprint's measured bounds are approximately 2,026 × 1,799 m. The northern summit is a broad usable plateau at 209 m. The original 85 m summit remains a lower lookout. New eastern/western valleys, rear buttresses, outer ranges and forested foothills fill the views from high ground. Terrain uses approximately 3 m sampling in the central hiking area and 10 m in the outer landscape.

- **Future basecamp clearing:** front-left, centered at `(-53, 10, -100)`. The broad clearing blends into enclosing foothills. Its inner 52 × 32 m area is nearly level and clear of trees and rocks. No camp objects are placed.
- **Summit plateau:** centered at `(-18, 85, 65)`, with an inner 14 × 10 m standing area and irregular grassy/rocky shoulders. Only part of the summit is flattened.
- **Lakeside camp plateau:** centered at `(192, 18, -86)`, with a clear inner 64 × 40 m footprint, broad shoulders and a trail connection to the lower basin and eastern circuit.
- **High summit camp plateau:** centered at `(0, 209, 170)`, with a clear inner 54 × 34 m footprint. Broad graded slopes connect it to the mountain and northern descent. Both new plateaus are empty spaces for later camp/home placement.
- **Hiking network:** ten curved dirt routes: original summit ascent, western ridge loop, upper lake spur, middle lake spur, lower basin trail, high-mountain traverse, lakeside camp approach, eastern foothill circuit, western valley expedition and northern saddle descent. The outer circuits reconnect to the central network. Terrain heights blend at junctions. Main trail width is approximately 3.2 m; branches approximately 2.7 m.
- **Stone steps:** steeper sections have short weathered stone stair flights interspersed with dirt landings. Visual risers are approximately 0.16 m or less. Continuous non-convex walking MeshColliders underlie the treads to avoid capsule snagging on individual risers; the treads themselves are decorative geometry.
- **Upper cirque lake:** approximately 30 × 24 m, at elevation 56 m.
- **Middle hanging lake:** approximately 34 × 22 m, at elevation 33 m.
- **Eastern glacial basin:** approximately 70 × 88 m, at elevation 7 m, forming a water boundary on one side of the lower landscape.
- **Highland tarn:** approximately 46 × 34 m, at elevation 96 m. Feeds the lower lakes through three additional cascades.
- A continuous descending stream connects four lakes through eight waterfall drops and rocky channels. Lake outlines have irregular shores and narrow shallow-water margins. Animated ripples, specular highlights, descending whitewater shading and eight soft spray emitters provide movement.
- Installed nature assets are exclusively InnerverseInteractive. Detailed central spruce woodland is supplemented by outer-valley trees sharing a vendor low-detail mesh. Current saved counts are recorded in `Validation.txt`. Outcrops use a neutral weathered-stone material to remove bright green surface patches; rocks are embedded into supporting slopes and omitted from the steepest faces. Stumps accompany forest windfall sites. Six trail-side deadfalls have static collision and narrow the route edges while preserving a clear centerline; they are already-fallen obstacles, not dynamically falling trees.
- Foliage uses local material copies with GPU wind deformation. Vendor textures and colours are retained. Tree LODs remain active; no per-tree update scripts are added. Terrain, trail, water and shader assets are authored locally.

## Required scene objects

- **Mountain Natural Environment** — static authored environment owner.
  - **01 · Connected mountain terrain** — rendered terrain and outer rock escarpment, each with matching non-convex static MeshCollider.
  - **02 · Connected lakes and cascades** — four lake meshes, stream and decorative whitewater; no water gameplay components.
  - **03 · Innerverse spruce woodland** — vendor prefab instances with LOD overrides and simple trunk collision.
  - **04 · Innerverse natural rock and vegetation** — shoreline stones, channel rocks, outcrops and undergrowth; rock collision, decorative plants.
  - **05 · Branching hiking trails and stone steps** — ten walking surface meshes with static collision and decorative stair-flight meshes.
  - **06 · Fallen timber and trail challenges** — collidable Innerverse logs and stumps.
  - **07 · Wind and waterfall spray** — directional WindZone and eight particle systems. The foliage shader independently supplies coherent directional gusts; WindZone edits do not control its parameters.
  - **08 · Outer valley woodland** — shared Innerverse LOD mesh instances, wind materials, distance culling and trunk colliders near outer trails. Shared geometry avoids duplicating the mesh into large combined forest assets.
- **Directional Light** — environment lighting.
- **Overview Camera · editor preview only** — disabled presentation camera for off-screen captures.

There are no XR rigs, characters, interaction managers, teleport areas, spawn markers, invisible gameplay boundary walls, bridges, signs, text, UI, buildings, tents or vehicles in this scene.

## Bootstrap and Inspector wiring

No runtime bootstrap or procedural generation is required. Meshes, material references, vendor prefab instances and collision are saved in the scene. LODGroups retain explicit references to their renderers. There is no active gameplay camera. Future game systems can be composed separately when requested.

Wind strength is authored through `_Amplitude` and `_BendHeight` on the generated `* wind.mat` materials. Custom vegetation rendering is instanced and excluded from static batching to preserve local bending coordinates. Water animation uses `_FlowSpeed`. Spray is configured directly on ParticleSystems. Both custom shaders include stereo instancing support. Water is opaque stylized surface rendering, not a fluid simulation. No wind or water audio was added.

## Validation

Run **Tools → Mountain Forest VR → Validate Scene**. Report: `Assets/MountainForestVR/Validation.txt`.

Validation covers missing scripts/materials, unexpected gameplay components, terrain and walking-surface support, capsule clearance on all ten routes, sampled terrain slope, stream centerline intersections and flatness of all four standing/camp areas. See `Validation.txt` for the latest measured results. The earlier 15.88-second Play Mode observation applied to the preceding, smaller scene.

Latest saved expansion: zero validation errors, unsupported route samples, blocked sampled capsules, stream intersections, missing scripts or invalid materials. Maximum sampled route terrain slope: 37.12°. Both new camp inner footprints have 0.000 m sampled height variation. Saved vegetation includes 6,089 central spruce trees, 24,000 outer spruce trees and 6,926 undergrowth clumps, plus 1,132 rocks and 74 fallen logs.

These are editor geometry checks, not a headset locomotion or device-performance test. Steep cliffs remain intentional outside the trails. The scene contains no runtime gameplay rig. The much denser vegetation requires target-device profiling before judging VR frame rate.

## Authoring ownership and dependencies

`Editor/MountainForestSceneBuilder.cs` is the sole editor authoring utility. Build refuses an already-built environment; **Rebuild Authored Environment** explicitly replaces its generated roots and updates persistent mesh assets in place. Manual edits inside generated roots would be replaced by rebuilding. Vendor assets are referenced without changing their original materials or prefab files. Generated geometry/materials are stored in `Generated/` and `Materials/`.

The builder uses named roots only for editor rebuild/validation; the saved environment has no runtime name lookups. Old preview images and unused generated assets from earlier iterations are not part of this scene's composition.

## Current previews

- Final expanded-layout screenshot review is pending: the editor restart reset UnitySkills to Auto mode, which blocks loading the saved mountain scene through `scene_load` until the user enables Bypass or allowlists that operation.
- Earlier expanded-range, branching-trail, basecamp and deadfall images are historical previews of the smaller layout.
