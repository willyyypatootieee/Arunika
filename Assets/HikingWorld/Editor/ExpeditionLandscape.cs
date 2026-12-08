using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        static readonly Vector3 LakeCenter = new Vector3(288.6f, 181.3f, 575.9f);
        static readonly Vector3 LakeAcross = new Vector3(-.717f, 0, .697f);
        static readonly Vector3 LakeAlong = new Vector3(.697f, 0, .717f);
        static float LakeRadius(Vector3 p)
        {
            var d = p - LakeCenter;
            float x = Vector3.Dot(d, LakeAcross) / 20.8f, z = Vector3.Dot(d, LakeAlong) / 62;
            float angle = Mathf.Atan2(z, x);
            return new Vector2(x, z).magnitude /
                   (1 + .065f * Mathf.Sin(angle * 3 + .4f) + .035f * Mathf.Cos(angle * 5));
        }
        [MenuItem("Tools/Arunika/Art/26 Expedition lake forest and wayfinding")]
        public static void ExpeditionLandscape()
        {
            Initialize();
            IndexRoutes();
            if (root.Find("Expedition landscape complete") != null)
                throw new InvalidOperationException("Expedition landscape already applied.");
            var group = Group("Expedition landscape complete", root);
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            var heights = new Dictionary<Vector2, float>();
            var neighbors = new Dictionary<Vector2, HashSet<Vector2>>();
            foreach (var f in filters)
            {
                var v = f.sharedMesh.vertices;
                var tri = f.sharedMesh.triangles;
                foreach (var p in v)
                {
                    var k = new Vector2(p.x, p.z);
                    heights[k] = p.y;
                    if (!neighbors.ContainsKey(k))
                        neighbors[k] = new HashSet<Vector2>();
                }
                for (int i = 0; i < tri.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                    {
                        var a = v[tri[i + j]];
                        var b = v[tri[i + (j + 1) % 3]];
                        neighbors[new Vector2(a.x, a.z)].Add(new Vector2(b.x, b.z));
                        neighbors[new Vector2(b.x, b.z)].Add(new Vector2(a.x, a.z));
                    }
            }
            var original = new Dictionary<Vector2, float>(heights);
            var shoreBounds = LakeFilters().Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            var masks = new Dictionary<Vector2, float>();
            foreach (var pair in heights)
            {
                var p = new Vector3(pair.Key.x, pair.Value, pair.Key.y);
                float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3, 13, RouteDistance(p)));
                if (Mathf.Abs(p.x) > 620 || p.z < -230 || p.z > 1380 ||
                    player.landmarks.Any(t => (new Vector2(t.position.x, t.position.z) - pair.Key).sqrMagnitude < 400))
                    mask = 0;
                // Keep actual lake beds and the embedded cave intact; relax the surrounding plateau shoulders.
                if (shoreBounds.Any(
                        b => new Vector2((p.x - b.center.x) / b.extents.x, (p.z - b.center.z) / b.extents.z).magnitude <
                             1.08f) ||
                    Vector2.Distance(pair.Key, new Vector2(-306, -86)) < 38)
                    mask = 0;
                masks[pair.Key] = mask;
            }
            for (int pass = 0; pass < 14; pass++)
            {
                var next = new Dictionary<Vector2, float>(heights);
                foreach (var pair in heights)
                    if (masks[pair.Key] > 0 && neighbors[pair.Key].Count > 0)
                        next[pair.Key] =
                            Mathf.Lerp(pair.Value, neighbors[pair.Key].Average(k => heights[k]), .7f * masks[pair.Key]);
                heights = next;
            }
            int changed = 0;
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    p.y = heights[new Vector2(v[i].x, v[i].z)];
                    float r = LakeRadius(p);
                    if (r < 1.8f)
                    {
                        float bed =
                            LakeCenter.y - 5.2f + 5.7f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1.03f, r));
                        float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.03f, 1.8f, r));
                        // Pin approach trails outside the water. Interior trail faces are replaced by the bridge.
                        if (r > 1.05f)
                            weight *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.8f, 8, RouteDistance(p)));
                        p.y = Mathf.Lerp(p.y, bed, weight);
                    }
                    if (Mathf.Abs(p.y - f.transform.TransformPoint(v[i]).y) > .01f)
                        changed++;
                    v[i] = f.transform.InverseTransformPoint(p);
                }
                mesh.vertices = v;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var c = f.GetComponent<MeshCollider>();
                c.sharedMesh = null;
                c.sharedMesh = mesh;
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            var water = Group("Telaga Arunika", GameObject.Find("WORLD/Water").transform).gameObject;
            var lakeMesh = new Mesh { name = "Telaga Arunika inset water" };
            var vertices = new List<Vector3> { LakeCenter };
            var colors = new List<Color> { Color.white };
            var triangles = new List<int>();
            const int sides = 128;
            for (int ring = 1; ring <= 8; ring++)
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, r = ring / 8f;
                    float shape = 1 + .065f * Mathf.Sin(a * 3 + .4f) + .035f * Mathf.Cos(a * 5);
                    vertices.Add(LakeCenter +
                                 (LakeAcross * (Mathf.Cos(a) * 20.8f) + LakeAlong * (Mathf.Sin(a) * 62)) * shape * r);
                    colors.Add(new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1, r))));
                    int current = 1 + (ring - 1) * sides + i, next = 1 + (ring - 1) * sides + (i + 1) % sides;
                    if (ring == 1)
                        triangles.AddRange(new[] { 0, next, current });
                    else
                    {
                        int previous = current - sides, pnext = next - sides;
                        triangles.AddRange(new[] { previous, pnext, next, previous, next, current });
                    }
                }
            lakeMesh.SetVertices(vertices);
            lakeMesh.SetColors(colors);
            lakeMesh.SetTriangles(triangles, 0);
            lakeMesh.normals = Enumerable.Repeat(Vector3.up, vertices.Count).ToArray();
            lakeMesh.RecalculateBounds();
            AssetDatabase.CreateAsset(lakeMesh, Folder + "/Generated/Telaga Arunika.asset");
            water.AddComponent<MeshFilter>().sharedMesh = lakeMesh;
            water.AddComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon clear lake.mat");
            // Remove only submerged route triangles, retaining the existing collision-equipped crossing above.
            int submerged = 0;
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                var tri = mesh.triangles;
                var kept = new List<int>();
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var p = f.transform.TransformPoint((v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3);
                    if (LakeRadius(p) < .98f)
                    {
                        submerged++;
                        continue;
                    }
                    kept.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
                }
                if (kept.Count == tri.Length)
                    continue;
                var copy = Object.Instantiate(mesh);
                copy.name = mesh.name + " lake crossing";
                copy.triangles = kept.ToArray();
                copy.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    copy, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/" + copy.name + ".asset"));
                f.sharedMesh = copy;
                var c = f.GetComponent<MeshCollider>();
                if (c != null)
                    c.sharedMesh = copy;
            }
            // The former stream ribbon stood above the valley. Fit it to a cut channel in the actual terrain.
            var stream = GameObject.Find("WORLD/Water")
                             .GetComponentsInChildren<MeshFilter>()
                             .First(f => f.name.Contains("descending mountain stream"));
            var sm = stream.sharedMesh;
            var sv = sm.vertices;
            for (int i = 0; i < sv.Length; i++)
            {
                var p = stream.transform.TransformPoint(sv[i]);
                p.y = Ground(p).y + .055f;
                foreach (var b in shoreBounds)
                    if (new Vector2((p.x - b.center.x) / b.extents.x, (p.z - b.center.z) / b.extents.z).magnitude <
                        1.02f)
                        p.y = Mathf.Min(p.y, b.center.y - .06f);
                sv[i] = stream.transform.InverseTransformPoint(p);
            }
            sm.vertices = sv;
            sm.RecalculateNormals();
            sm.RecalculateBounds();
            EditorUtility.SetDirty(sm);
            var oldBanks = root.Find("Water complete");
            if (oldBanks != null)
                oldBanks.gameObject.SetActive(false);
            int giants = 0, cleared = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                var source = region.batches.FirstOrDefault(b => b.level == 0);
                if (source == null)
                    continue;
                var matrices = new List<Matrix4x4>();
                foreach (var m in source.matrices)
                {
                    Vector3 p = m.GetColumn(3);
                    if (LakeRadius(p) < 1.1f)
                    {
                        cleared++;
                        continue;
                    }
                    p.y = Ground(p).y - .035f;
                    var scale = m.lossyScale;
                    if (!region.groundCover && RouteDistance(p) > 6 && Rand(0, 1) < .115f)
                    {
                        scale *= Rand(1.35f, 1.85f);
                        giants++;
                    }
                    matrices.Add(Matrix4x4.TRS(p, m.rotation, scale));
                }
                foreach (var batch in region.batches)
                    batch.matrices = matrices.ToArray();
                if (matrices.Count > 0)
                {
                    var b = new Bounds(matrices[0].GetColumn(3), Vector3.zero);
                    foreach (var m in matrices)
                    {
                        Vector3 p = m.GetColumn(3);
                        var extent = Vector3.Scale(source.mesh.bounds.extents, m.lossyScale);
                        float width = Mathf.Max(extent.x, extent.z);
                        b.Encapsulate(p + new Vector3(width, extent.y * 2, width));
                        b.Encapsulate(p - new Vector3(width, 1, width));
                    }
                    region.worldBounds = b;
                }
                if (region.groundCover)
                    region.drawDistance = Mathf.Min(region.drawDistance, 50);
                EditorUtility.SetDirty(region);
                foreach (var collider in region.GetComponents<CapsuleCollider>())
                {
                    var p = region.transform.TransformPoint(collider.center);
                    if (LakeRadius(p) < 1.1f)
                        collider.enabled = false;
                    else
                    {
                        p.y = Ground(p).y + collider.height * .5f;
                        collider.center = region.transform.InverseTransformPoint(p);
                    }
                }
            }
            var destination = Group("Telaga Arunika", player.landmarks[0].parent);
            destination.position = player.landmarks.First(t => t.name == "Canopy Bridge").position;
            player.landmarks = player.landmarks.Concat(new[] { destination }).ToArray();
            var hud = player.GetComponent<HikingSettingsHUD>();
            hud.interfaceFont =
                AssetDatabase.LoadAssetAtPath<Font>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular.ttf");
            hud.showStartMenu = true;
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            for (int i = 0; i < 22; i++)
            {
                float a = Rand(0, Mathf.PI * 2);
                var p = LakeCenter + (LakeAcross * Mathf.Cos(a) * 22.5f + LakeAlong * Mathf.Sin(a) * 67);
                if (RouteDistance(p) < 4)
                    continue;
                p = Ground(p);
                Stone("Lakeshore basalt", p - Vector3.up * .35f,
                      new Vector3(Rand(1.2f, 3), Rand(.8f, 1.7f), Rand(1.4f, 3)), group, rock);
            }
            AddExpeditionWildlife(group);
            Signpost("GUA EMBUN  →\nHidden Clearing spur", new Vector3(-284, 0, -132), group);
            Signpost("GUA EMBUN\nRock passage · crouch ahead", new Vector3(-315, 0, -109), group);
            Signpost("TELAGA ARUNIKA\nJembatan Kanopi · lake crossing", new Vector3(307, 0, 558), group);
            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(hud);
            report.Add(
                $"Expedition lake ~42 x 124m at {LakeCenter}; {changed} terrain vertices relaxed/sculpted; {submerged} submerged route triangles replaced by crossing; {cleared} lakeside vegetation removed; {giants} larger mature trees.");
            Save("Expedition landscape");
        }
        static void Signpost(string text, Vector3 p, Transform parent)
        {
            p = Ground(p);
            var timber = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon bridge cedar.mat");
            Box("Trail sign post", p + Vector3.up * .9f, new Vector3(.12f, 1.8f, .12f), timber, parent);
            var board = Box("Trail wayfinding", p + Vector3.up * 1.6f, new Vector3(2.4f, .65f, .09f), timber, parent);
            var label = Group(text.Split('\n')[0], board.transform);
            label.localPosition = new Vector3(0, 0, -.56f);
            label.localScale = new Vector3(1 / 2.4f, 1 / .65f, 1 / .09f);
            var mesh = label.gameObject.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 48;
            mesh.characterSize = .035f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(.96f, .92f, .76f);
            label.localRotation = Quaternion.Euler(0, 180, 0);
        }
        static void AddExpeditionWildlife(Transform parent)
        {
            var templates = Object.FindObjectsByType<WildlifeAgent>()
                                .Where(a => a.GetComponent<AnimalCompanion>() != null)
                                .ToArray();
            int count = 0;
            foreach (string place in new[] { "Basecamp", "Hidden Clearing", "Gua Embun", "East Camp", "Canopy Bridge",
                                             "Forest Shelter", "Pos1", "Pos2", "Pos3", "Grassland" })
            {
                var marker = player.landmarks.First(t => t.name == place);
                var group = Group(place + " expedition habitat", parent);
                var residents = new List<GameObject>();
                for (int i = 0; i < 6; i++)
                    for (int attempt = 0; attempt < 55; attempt++)
                    {
                        float a = Rand(0, Mathf.PI * 2), radius = Rand(9, 35);
                        var p = Ground(marker.position + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
                        if (LakeRadius(p) < 1.22f || RouteDistance(p) < 3 ||
                            !Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 4, 1 << 8) ||
                            hit.normal.y < .94f)
                            continue;
                        if (Physics.CheckSphere(p + Vector3.up * .7f, .7f, ~(1 << 8), QueryTriggerInteraction.Ignore))
                            continue;
                        if (LakeFilters().Any(f =>
                                              {
                                                  var b = f.GetComponent<Renderer>().bounds;
                                                  return b.Contains(new Vector3(p.x, b.center.y, p.z));
                                              }))
                            continue;
                        var template = templates[count % templates.Length];
                        var animal = Object.Instantiate(template.gameObject, group);
                        animal.name = "Wildlife " + place + " " + i;
                        animal.transform.position = p + Vector3.up * template.groundOffset;
                        var agent = animal.GetComponent<WildlifeAgent>();
                        agent.player = player;
                        agent.wanderRadius = 5;
                        residents.Add(animal);
                        count++;
                        break;
                    }
                var habitat = group.gameObject.AddComponent<WildlifeHabitat>();
                habitat.player = player;
                habitat.residents = residents.ToArray();
                habitat.activationDistance = 80;
            }
            report.Add($"Added {count} animated companion animals in 10 proximity-controlled habitats.");
        }
    }
}
