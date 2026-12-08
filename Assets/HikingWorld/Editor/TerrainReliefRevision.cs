using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        const string ReliefMarker = "Terrain relief revision 31";
        static float Ease(float a, float b, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, value));
        static Color ReliefColor(Vector3 p)
        {
            float broad = Mathf.PerlinNoise(p.x * .012f + 91, p.z * .012f + 36);
            float patches = Mathf.PerlinNoise(p.x * .045f + 11, p.z * .045f + 57);
            var forest = Color.Lerp(new Color(.19f, .255f, .105f), new Color(.32f, .36f, .17f), broad);
            var meadow = Color.Lerp(new Color(.32f, .32f, .14f), new Color(.46f, .405f, .225f), patches);
            return Color.Lerp(forest, meadow, Ease(240, 430, p.y));
        }
        sealed class ReliefLake
        {
            public Bounds bounds;
            public bool arunika;
            public Vector3 Point(float angle, float radius)
            {
                if (arunika)
                    return LakeCenter +
                           (LakeAcross * (Mathf.Cos(angle) * 20.8f) + LakeAlong * (Mathf.Sin(angle) * 62)) * radius;
                return bounds.center +
                       new Vector3(Mathf.Cos(angle) * bounds.extents.x, 0, Mathf.Sin(angle) * bounds.extents.z) *
                           radius;
            }
            public Vector2 Polar(Vector3 p)
            {
                Vector3 d = p - (arunika ? LakeCenter : bounds.center);
                float x = arunika ? Vector3.Dot(d, LakeAcross) / 20.8f : d.x / bounds.extents.x;
                float z = arunika ? Vector3.Dot(d, LakeAlong) / 62 : d.z / bounds.extents.z;
                return new Vector2(Mathf.Atan2(z, x), new Vector2(x, z).magnitude);
            }
        }
        static Dictionary<Vector2, float> reliefOriginal;
        [MenuItem("Tools/Arunika/Art/34 Use terrain shoreline surface")]
        public static void TerrainShoreSurface()
        {
            Initialize();
            int count = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.name.EndsWith("sediment contour"))
                {
                    r.enabled = false;
                    count++;
                }
            report.Add(
                $"Disabled {count} obsolete sediment overlay renderers; revised collidable terrain supplies shoreline surface.");
            Save("Terrain shoreline 34");
            CaptureRelief("After");
        }
        [MenuItem("Tools/Arunika/Art/33 Ground shoreline details")]
        public static void FinishRelief()
        {
            Initialize();
            IndexRoutes();
            var parent = root.Find(ReliefMarker);
            if (parent == null || parent.Find("Shore details grounded") != null)
                throw new InvalidOperationException("Requires terrain relief, once only.");
            var group = Group("Shore details grounded", parent);
            var material = terrain[0].GetComponent<Renderer>().sharedMaterial;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>().Where(f =>
                                                                                   f.name.EndsWith("sediment contour")))
            {
                var mesh = Object.Instantiate(f.sharedMesh);
                var v = mesh.vertices;
                var colors = new Color[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    p = Ground(p) + Vector3.up * .025f;
                    v[i] = f.transform.InverseTransformPoint(p);
                    colors[i] = Color.Lerp(ReliefColor(p), new Color(.27f, .255f, .19f), .4f);
                }
                mesh.vertices = v;
                mesh.colors = colors;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/Relief " + f.name + ".asset"));
                f.sharedMesh = mesh;
                f.GetComponent<Renderer>().sharedMaterial = material;
            }
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            int rocks = 0;
            foreach (var f in LakeFilters())
            {
                var lake =
                    new ReliefLake { bounds = f.GetComponent<Renderer>().bounds, arunika = f.name == "Telaga Arunika" };
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * Mathf.PI * 2 / 24 + Rand(-.08f, .08f);
                    var p = lake.Point(angle, Rand(1.13f, 1.38f));
                    p = Ground(p);
                    if (RouteDistance(p) < 3.5f || p.y < lake.bounds.center.y - .1f)
                        continue;
                    Stone("Shore basalt cluster", p - Vector3.up * .2f,
                          new Vector3(Rand(1, 2.6f), Rand(.35f, .85f), Rand(.8f, 2)), group, rock);
                    rocks++;
                }
            }
            int reseated = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                // Exact triangle surface rather than bilinear approximation on steep gullies.
                var source = region.batches[0].matrices;
                var ys = new float[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    Vector3 p = source[i].GetColumn(3);
                    ys[i] = Ground(p).y - .035f;
                }
                foreach (var batch in region.batches)
                {
                    if (batch.matrices.Length != ys.Length)
                        continue;
                    var m = batch.matrices.ToArray();
                    for (int i = 0; i < m.Length; i++)
                    {
                        Vector3 p = m[i].GetColumn(3);
                        p.y = ys[i];
                        m[i].SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                        reseated++;
                    }
                    batch.matrices = m;
                }
                EditorUtility.SetDirty(region);
            }
            report.Add(
                $"Grounded sediment overlays to revised collision; {rocks} reused shoreline basalt clusters; {reseated} vegetation LOD entries seated to exact triangle surface.");
            Save("Terrain finish 33");
            CaptureRelief("After");
        }
        [MenuItem("Tools/Arunika/Art/32 Refine lake shoulders and foothills")]
        public static void RefineRelief()
        {
            Initialize();
            IndexRoutes();
            var group = root.Find(ReliefMarker);
            if (group == null || group.Find("Shoulders refined") != null)
                throw new InvalidOperationException("Requires stage 31, once only.");
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            reliefOriginal = new Dictionary<Vector2, float>();
            foreach (var f in filters)
                foreach (var v in f.sharedMesh.vertices)
                {
                    var p = f.transform.TransformPoint(v);
                    reliefOriginal[new Vector2(p.x, p.z)] = p.y;
                }
            var lakes = LakeFilters()
                            .Where(f => !f.name.StartsWith("Telaga"))
                            .Select(f => new ReliefLake { bounds = f.GetComponent<Renderer>().bounds })
                            .ToArray();
            var next = new Dictionary<Vector2, float>(reliefOriginal);
            int changed = 0;
            foreach (var pair in reliefOriginal)
            {
                var p = new Vector3(pair.Key.x, pair.Value, pair.Key.y);
                foreach (var lake in lakes)
                {
                    var polar = lake.Polar(p);
                    float r = polar.y;
                    if (r < 1.04f || r > 3.1f)
                        continue;
                    // Keep the waterline closed while removing the wide, raised doughnut rim.
                    float far = OriginalHeight(lake.Point(polar.x, 3.1f));
                    float t = Ease(1.06f, 3.1f, r);
                    float target = Mathf.Lerp(lake.bounds.center.y + .18f, far, t);
                    float weight =
                        Ease(1.04f, 1.3f, r) * (1 - Ease(2.6f, 3.1f, r)) * Ease(1.2f, 5.5f, RouteDistance(p));
                    foreach (var marker in player.landmarks)
                        weight *=
                            Ease(3, 9, Vector2.Distance(pair.Key, new Vector2(marker.position.x, marker.position.z)));
                    p.y = Mathf.Lerp(p.y, target, weight);
                }
                next[pair.Key] = p.y;
                if (Mathf.Abs(p.y - pair.Value) > .02f)
                    changed++;
            }
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                var colors = mesh.colors;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    p.y = next[new Vector2(p.x, p.z)];
                    v[i] = f.transform.InverseTransformPoint(p);
                    colors[i] = ReliefColor(p);
                    foreach (var lake in lakes)
                    {
                        float r = lake.Polar(p).y;
                        if (r < 1.25f)
                            colors[i] = Color.Lerp(colors[i], new Color(.27f, .255f, .19f), 1 - Ease(1.02f, 1.25f, r));
                    }
                }
                mesh.vertices = v;
                mesh.colors = colors;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                f.GetComponent<MeshCollider>().sharedMesh = null;
                f.GetComponent<MeshCollider>().sharedMesh = mesh;
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null)
                    continue;
                foreach (var batch in region.batches)
                {
                    var matrices = batch.matrices.ToArray();
                    for (int i = 0; i < matrices.Length; i++)
                    {
                        Vector3 p = matrices[i].GetColumn(3);
                        if (!lakes.Any(l => l.Polar(p).y < 3.2f))
                            continue;
                        p.y = Ground(p).y - .035f;
                        matrices[i].SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                    }
                    batch.matrices = matrices;
                }
                // Trunk colliders share the region transform; reseat their local centres, too.
                foreach (var c in region.GetComponents<CapsuleCollider>())
                {
                    var p = c.transform.TransformPoint(c.center);
                    p.y = Ground(p).y + c.height * .5f;
                    c.center = c.transform.InverseTransformPoint(p);
                }
                EditorUtility.SetDirty(region);
            }
            // Loosen the artificial rectangular horizon transition by smoothing its boundary heights along the perimeter.
            reliefOriginal = next;
            foreach (var f in group.GetComponentsInChildren<MeshFilter>().Where(
                         f => f.name.StartsWith("Continuous foothills")))
            {
                int start = int.Parse(f.name.Substring("Continuous foothills ".Length));
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                Vector3 Boundary(int index)
                {
                    index = (index % 1472 + 1472) % 1472;
                    if (index < 320)
                        return new Vector3(-640 + index * 4, 0, -256);
                    index -= 320;
                    if (index < 416)
                        return new Vector3(640, 0, -256 + index * 4);
                    index -= 416;
                    if (index < 320)
                        return new Vector3(640 - index * 4, 0, 1408);
                    index -= 320;
                    return new Vector3(-640, 0, 1408 - index * 4);
                }
                for (int i = 0; i < v.Length; i++)
                {
                    int ring = i % 29, index = start + i / 29;
                    float distance = ring * ring * 2.6f;
                    float boundary = 0;
                    int samples = 0;
                    int radius = Mathf.RoundToInt(Mathf.Lerp(0, 35, Ease(0, 250, distance)));
                    for (int k = -radius; k <= radius; k++)
                    {
                        boundary += OriginalHeight(Boundary(index + k));
                        samples++;
                    }
                    boundary /= samples;
                    var p = v[i];
                    float far = 45 + Mathf.PerlinNoise(p.x * .0018f + 23, p.z * .0018f + 48) * 280 +
                                Mathf.PerlinNoise(p.x * .004f + 65, p.z * .004f + 9) * 65;
                    p.y = Mathf.Lerp(boundary, far, Ease(0, 700, distance));
                    v[i] = p;
                }
                mesh.vertices = v;
                mesh.colors = v.Select(ReliefColor).ToArray();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            WeldNormals(
                group.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("Continuous foothills")));
            // Reseat small loose shoreline rocks, sign assemblies and interaction markers while keeping route decks fixed.
            foreach (var t in GameObject.Find("INTERACTABLES").GetComponentsInChildren<Transform>())
            {
                if (t.GetComponent<NatureInteraction>() == null)
                    continue;
                var p = t.position;
                if (lakes.Any(l => l.Polar(p).y > 1.08f && l.Polar(p).y < 3.1f))
                    t.position = Ground(p) + Vector3.up * .18f;
            }
            Group("Shoulders refined", group);
            report.Add(
                $"Refined {changed} basin shoulder grid points and smoothed horizon boundary derivatives; preserved waterline and walking routes.");
            Save("Terrain shoulders 32");
            CaptureRelief("After");
        }
        [MenuItem("Tools/Arunika/Testing/Inspect terrain relief")]
        public static void InspectRelief()
        {
            Initialize();
            var lines = new List<string>();
            foreach (var f in LakeFilters())
                lines.Add("LAKE " + f.name + " " + f.GetComponent<Renderer>().bounds);
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
                if (Vector3.Distance(r.bounds.center, new Vector3(106, 96, 112)) < 60 && r.bounds.size.x > 12 &&
                    !r.transform.IsChildOf(GameObject.Find("WORLD/Terrain").transform))
                    lines.Add("RENDER " + r.name + " " + r.bounds + " parent=" + r.transform.parent.name);
            foreach (var c in Object.FindObjectsByType<Collider>())
                if (Vector3.Distance(c.bounds.center, new Vector3(106, 96, 112)) < 65 &&
                    !c.transform.IsChildOf(GameObject.Find("WORLD/Terrain").transform) &&
                    !c.transform.IsChildOf(GameObject.Find("WORLD/Trails").transform))
                    lines.Add("COLLIDER " + c.name + " " + c.GetType().Name + " " + c.bounds);
            File.WriteAllLines(Folder + "/Reports/TerrainReliefInspection.txt", lines);
        }
        static float OriginalHeight(Vector3 p)
        {
            // The playable mesh has a 4 m shared grid. Bilinear sampling avoids per-instance physics queries.
            float x = Mathf.Clamp(p.x, -640, 639.99f), z = Mathf.Clamp(p.z, -256, 1407.99f);
            float x0 = Mathf.Floor(x / 4) * 4, z0 = Mathf.Floor(z / 4) * 4;
            float Read(float xx, float zz) =>
                reliefOriginal.TryGetValue(new Vector2(xx, zz), out var y) ? y : Ground(new Vector3(xx, 0, zz)).y;
            return Mathf.Lerp(Mathf.Lerp(Read(x0, z0), Read(x0 + 4, z0), (x - x0) / 4),
                              Mathf.Lerp(Read(x0, z0 + 4), Read(x0 + 4, z0 + 4), (x - x0) / 4), (z - z0) / 4);
        }
        [MenuItem("Tools/Arunika/Testing/Capture terrain before")]
        public static void ReliefBefore()
        {
            Initialize();
            CaptureRelief("Before");
        }
        [MenuItem("Tools/Arunika/Testing/Capture terrain after")]
        public static void ReliefAfter()
        {
            Initialize();
            CaptureRelief("After");
        }
        static void CaptureRelief(string phase)
        {
            string dir = "Assets/Screenshots/TerrainRelief/" + phase;
            Directory.CreateDirectory(dir);
            var go = new GameObject("Temporary terrain comparison", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = 65;
            camera.farClipPlane = 5000;
            var positions = new[] { new Vector3(700, 950, -950), new Vector3(146, 111, 125), new Vector3(356, 226, 622),
                                    new Vector3(-100, 277, 626), new Vector3(175, 546, 1250) };
            var targets = new[] { new Vector3(0, 220, 600), new Vector3(106, 96, 112), LakeCenter,
                                  new Vector3(-200, 245, 760), new Vector3(0, 180, 200) };
            var names = new[] { "Overview", "Tarn", "Telaga Arunika", "Pos3 slopes", "Summit outlook" };
            try
            {
                for (int i = 0; i < names.Length; i++)
                {
                    camera.transform.position = positions[i];
                    camera.transform.LookAt(targets[i]);
                    var rt = new RenderTexture(1280, 800, 24);
                    var previous = RenderTexture.active;
                    camera.targetTexture = rt;
                    try
                    {
                        camera.Render();
                        RenderTexture.active = rt;
                        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                        image.Apply();
                        File.WriteAllBytes(dir + "/" + names[i] + ".png", image.EncodeToPNG());
                        Object.DestroyImmediate(image);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        Object.DestroyImmediate(rt);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
        [MenuItem("Tools/Arunika/Art/31 Sculpt terrain basins and drainage")]
        public static void SculptRelief()
        {
            Initialize();
            IndexRoutes();
            if (root.Find(ReliefMarker) != null)
                throw new InvalidOperationException("Terrain relief already authored.");
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            reliefOriginal = new Dictionary<Vector2, float>();
            foreach (var f in filters)
                foreach (var v in f.sharedMesh.vertices)
                {
                    var p = f.transform.TransformPoint(v);
                    reliefOriginal[new Vector2(p.x, p.z)] = p.y;
                }
            var lakes = LakeFilters()
                            .Select(f => new ReliefLake { bounds = f.GetComponent<Renderer>().bounds,
                                                          arunika = f.name == "Telaga Arunika" })
                            .ToArray();
            var group = Group(ReliefMarker, root);
            // Pin authored structures. Trees and loose scenic stones are reseated after sculpting.
            var protectedCells = new Dictionary<Vector2Int, List<Bounds>>();
            foreach (var c in Object.FindObjectsByType<Collider>())
            {
                if (c.isTrigger || c.transform.IsChildOf(GameObject.Find("WORLD/Terrain").transform) ||
                    c.transform.IsChildOf(GameObject.Find("WORLD/Trails").transform) ||
                    c.GetComponent<RegionalVegetation>() != null || c is TerrainCollider || c.bounds.size.y > 800)
                    continue;
                var b = c.bounds;
                b.Expand(5);
                if (b.size.x > 100 || b.size.z > 100)
                    continue;
                for (int x = Mathf.FloorToInt(b.min.x / 16); x <= Mathf.FloorToInt(b.max.x / 16); x++)
                    for (int z = Mathf.FloorToInt(b.min.z / 16); z <= Mathf.FloorToInt(b.max.z / 16); z++)
                    {
                        var k = new Vector2Int(x, z);
                        if (!protectedCells.TryGetValue(k, out var list))
                            protectedCells[k] = list = new List<Bounds>();
                        list.Add(b);
                    }
            }
            var revised = new Dictionary<Vector2, float>();
            int moved = 0;
            float maxDelta = 0;
            foreach (var pair in reliefOriginal)
            {
                var p = new Vector3(pair.Key.x, pair.Value, pair.Key.y);
                float route = RouteDistance(p), mask = Ease(3.2f, 19, route);
                float edge = Mathf.Min(640 - Mathf.Abs(p.x), Mathf.Min(p.z + 256, 1408 - p.z));
                mask *= Ease(0, 24, edge);
                foreach (var t in player.landmarks)
                {
                    float radius = t.name == "Basecamp"      ? 27
                                   : t.name == "Summit"      ? 18
                                   : t.name.Contains("Camp") ? 14
                                                             : 7;
                    mask *=
                        Ease(radius, radius + 15, Vector2.Distance(pair.Key, new Vector2(t.position.x, t.position.z)));
                }
                if (protectedCells.TryGetValue(Cell(p), out var pins))
                    foreach (var b in pins)
                        if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z)
                        {
                            mask = 0;
                            break;
                        }
                if (Vector2.Distance(pair.Key, new Vector2(-306, -86)) < 40)
                    mask = 0;
                float target = p.y;
                // Nonperiodic drainage channels run down the flanks; broad ridges remain between them.
                float mountain = Ease(100, 260, p.y) * (1 - Ease(1250, 1408, p.z));
                float warp = (Mathf.PerlinNoise(p.x * .003f + 19, p.z * .003f + 73) - .5f) * 95;
                float gullies = 0;
                foreach (float offset in new[] { -450f, -265f, -70f, 145f, 360f })
                {
                    float channel = offset + .18f * (p.z - 650) + warp;
                    float d = (p.x - channel) / 23;
                    gullies = Mathf.Max(gullies, Mathf.Exp(-d * d));
                }
                float outcrop = (Mathf.PerlinNoise(p.x * .018f + 71, p.z * .010f + 28) - .48f) * 16;
                target += mountain * (outcrop - gullies * 24);
                foreach (var lake in lakes)
                {
                    var polar = lake.Polar(p);
                    float r = polar.y;
                    if (r < .99f)
                    {
                        target = p.y;
                        mask = 0;
                        break;
                    }
                    if (r > 3.5f)
                        continue;
                    // Narrow irregular shoreline, then a continuous shoulder to the actual surrounding hillside.
                    float far = OriginalHeight(lake.Point(polar.x, 3.5f));
                    float shore = lake.bounds.center.y + .65f + .3f * Mathf.Sin(polar.x * 3 + .8f);
                    float t = Ease(1.02f, 3.5f, r);
                    float hillside = Mathf.Lerp(shore, far, t);
                    hillside += Mathf.Sin(Mathf.Clamp01((r - 1) / 2.5f) * Mathf.PI) *
                                (Mathf.PerlinNoise(p.x * .045f + 8, p.z * .045f + 18) - .5f) * 5;
                    float influence = Ease(.99f, 1.2f, r) * (1 - Ease(2.9f, 3.5f, r));
                    target = Mathf.Lerp(target, hillside, influence);
                }
                float y = Mathf.Lerp(p.y, target, mask);
                revised[pair.Key] = y;
                if (Mathf.Abs(y - p.y) > .05f)
                    moved++;
                maxDelta = Mathf.Max(maxDelta, Mathf.Abs(y - p.y));
            }
            foreach (var f in filters)
            {
                var mesh = Object.Instantiate(f.sharedMesh);
                mesh.name = "Relief " + f.sharedMesh.name;
                var v = mesh.vertices;
                var colors = new Color[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    p.y = revised[new Vector2(p.x, p.z)];
                    v[i] = f.transform.InverseTransformPoint(p);
                    colors[i] = ReliefColor(p);
                    foreach (var lake in lakes)
                    {
                        float r = lake.Polar(p).y;
                        if (r < 1.65f)
                            colors[i] = Color.Lerp(colors[i], new Color(.31f, .28f, .19f), 1 - Ease(1.03f, 1.65f, r));
                    }
                }
                mesh.vertices = v;
                mesh.colors = colors;
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/" + mesh.name + ".asset"));
                f.sharedMesh = mesh;
                f.GetComponent<MeshCollider>().sharedMesh = mesh;
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            // Bilinear lookup of the revised ground; update every LOD consistently and retain per-instance scale.
            reliefOriginal = revised;
            int seated = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                foreach (var batch in region.batches)
                {
                    var matrices = batch.matrices.ToArray();
                    for (int i = 0; i < matrices.Length; i++)
                    {
                        Vector3 p = matrices[i].GetColumn(3);
                        if (Mathf.Abs(p.x) > 639 || p.z < -255 || p.z > 1407)
                            continue;
                        p.y = OriginalHeight(p) - .035f;
                        matrices[i].SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                        seated++;
                    }
                    batch.matrices = matrices;
                }
                region.worldBounds.Expand(Vector3.up * (maxDelta * 2 + 4));
                EditorUtility.SetDirty(region);
            }
            BuildReliefHorizon(group, filters[0].GetComponent<Renderer>().sharedMaterial);
            report.Add(
                $"Terrain relief: {moved} unique grid positions sculpted; maximum height change {maxDelta:F2} m. {seated} vegetation LOD entries reseated. Terrain meshes cloned; route centers, structures, lake interiors, cave and camps pinned.");
            Save("Terrain relief 31");
            CaptureRelief("After");
        }
        static void BuildReliefHorizon(Transform parent, Material material)
        {
            var old = GameObject.Find("WORLD/DistantWorld");
            foreach (var r in old.GetComponentsInChildren<MeshRenderer>())
                r.enabled = false;
            var perimeter = new List<Vector3>();
            for (int i = 0; i < 320; i++)
                perimeter.Add(new Vector3(-640 + i * 4, 0, -256));
            for (int i = 0; i < 416; i++)
                perimeter.Add(new Vector3(640, 0, -256 + i * 4));
            for (int i = 0; i < 320; i++)
                perimeter.Add(new Vector3(640 - i * 4, 0, 1408));
            for (int i = 0; i < 416; i++)
                perimeter.Add(new Vector3(-640, 0, 1408 - i * 4));
            var horizon = new List<MeshFilter>();
            const int rings = 28;
            for (int start = 0; start < perimeter.Count; start += 64)
            {
                int count = Mathf.Min(64, perimeter.Count - start);
                var v = new List<Vector3>();
                var colors = new List<Color>();
                var tri = new List<int>();
                for (int j = 0; j <= count; j++)
                    for (int ring = 0; ring <= rings; ring++)
                    {
                        var p = perimeter[(start + j) % perimeter.Count];
                        float y = OriginalHeight(p);
                        var outward = new Vector3(p.x, 0, p.z - 576).normalized;
                        float distance = ring * ring * 2.6f;
                        p += outward * distance;
                        float nearSlope = (y - OriginalHeight(p - outward * (distance + 16))) / 16;
                        float far = 45 + Mathf.PerlinNoise(p.x * .0018f + 23, p.z * .0018f + 48) * 280 +
                                    Mathf.PerlinNoise(p.x * .004f + 65, p.z * .004f + 9) * 65;
                        p.y =
                            Mathf.Lerp(y + Mathf.Clamp(nearSlope, -.65f, .65f) * distance, far, Ease(0, 460, distance));
                        v.Add(p);
                        colors.Add(ReliefColor(p));
                        if (j < count && ring < rings)
                        {
                            int k = j * (rings + 1) + ring;
                            tri.AddRange(new[] { k, k + rings + 2, k + 1, k, k + rings + 1, k + rings + 2 });
                        }
                    }
                var mesh = new Mesh { name = "Continuous foothills " + start };
                mesh.SetVertices(v);
                mesh.SetColors(colors);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + mesh.name + ".asset");
                var go = Group(mesh.name, parent).gameObject;
                var f = go.AddComponent<MeshFilter>();
                f.sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                horizon.Add(f);
            }
            WeldNormals(horizon);
            report.Add("Replaced four-band horizon rendering with 28-ring slope-matched foothills; retained existing " +
                       "boundary colliders and original horizon objects.");
        }
    }
}
