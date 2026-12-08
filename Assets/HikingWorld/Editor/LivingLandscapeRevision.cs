using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Art/44 Textured cave rock and seated grotto floor")]
        public static void TexturedCaves()
        {
            Initialize();
            var group = root.Find("Living landscape 40");
            if (group.Find("Textured cave finish 44") != null)
                throw new InvalidOperationException("Stage 44 already authored");
            var mat = Object.Instantiate(terrain[0].GetComponent<Renderer>().sharedMaterial);
            mat.name = "Living textured basalt";
            mat.SetColor("_BaseColor", new Color(.72f, .73f, .68f));
            var rock = mat.GetTexture("_RockMap");
            if (rock != null)
                mat.SetTexture("_GrassMap", rock);
            AssetDatabase.CreateAsset(mat, Folder + "/Materials/Living textured basalt.mat");
            foreach (var f in group.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.name.StartsWith("Gua Damar"))
                    continue;
                var mesh = f.sharedMesh;
                mesh.colors = Enumerable.Repeat(new Color(.40f, .43f, .37f), mesh.vertexCount).ToArray();
                f.GetComponent<Renderer>().sharedMaterial = mat;
                EditorUtility.SetDirty(mesh);
            }
            var shell = GameObject.Find("Gua Damar rock grotto");
            var vertices = shell.GetComponent<MeshFilter>().sharedMesh.vertices;
            var center = (vertices[0] + vertices[16]) * .5f;
            foreach (var collider in terrain)
            {
                var f = collider.GetComponent<MeshFilter>();
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                bool changed = false;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    float x = Mathf.Abs(p.x - center.x), z = p.z - center.z;
                    if (x > 6 || z < -6 || z > 15)
                        continue;
                    float blend = (1 - Ease(3.8f, 6, x)) * Ease(-6, -1, z) * (1 - Ease(12, 15, z));
                    p.y = Mathf.Lerp(p.y, center.y - .08f, blend);
                    v[i] = f.transform.InverseTransformPoint(p);
                    changed = true;
                }
                if (!changed)
                    continue;
                mesh.vertices = v;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            // Broaden the rock lip and seat it into a wooded shoulder rather than an exposed tube.
            Stone("Grotto embedded crown left", center + new Vector3(-2.7f, 4.3f, 1.2f), new Vector3(5.7f, 2.8f, 5),
                  group, mat);
            Stone("Grotto embedded crown right", center + new Vector3(2.8f, 4.6f, 2.4f), new Vector3(5.8f, 3.1f, 7),
                  group, mat);
            Group("Textured cave finish 44", group);
            report.Add("Gua Damar rock uses world-space stone detail; terrain lowered beneath the walkable floor to " +
                       "prevent grass protrusion.");
            Save("Textured cave finish 44");
        }
        [MenuItem("Tools/Arunika/Art/43 Clear cave doorway and XR collider ownership")]
        public static void FinishCaveOwnership()
        {
            Initialize();
            var grotto = GameObject.Find("Gua Damar rock grotto");
            foreach (var area in grotto.GetComponentsInChildren<
                         UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>())
            {
                area.colliders.Clear();
                area.colliders.Add(area.GetComponent<Collider>());
                EditorUtility.SetDirty(area);
            }
            foreach (var c in Object.FindObjectsByType<Collider>())
            {
                if (c.name != "Gua Embun")
                    continue;
                report.Add("Entrance collider " + c.GetType().Name + " bounds=" + c.bounds +
                           " parent=" + c.transform.parent?.name);
                if (c is BoxCollider && c.bounds.Contains(new Vector3(-310, 24.5f, -105)))
                {
                    c.transform.position += Vector3.right * 4.6f;
                    report.Add("Moved doorway sign to right-hand approach.");
                }
            }
            Save("Cave ownership 43");
        }
        [MenuItem("Tools/Arunika/Art/42 Finish grotto surfaces and table signage")]
        public static void FinishLivingSurfaces()
        {
            Initialize();
            var group = root.Find("Living landscape 40");
            if (group.Find("Surface finish 42") != null)
                throw new InvalidOperationException("Finish already applied");
            var grotto = GameObject.Find("Gua Damar rock grotto");
            var mesh = grotto.GetComponent<MeshFilter>().sharedMesh;
            var source = mesh.vertices;
            var v = new List<Vector3>(source);
            var tri = new List<int>();
            const int rings = 13, sides = 17, shellCount = rings * sides;
            // Distinct inner/outer vertices and a 45cm shell avoid opposing normals and coincident faces.
            for (int z = 0; z < rings; z++)
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI / (sides - 1);
                    v.Add(source[z * sides + i] + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .45f);
                }
            int outerStart = source.Length;
            for (int z = 0; z < rings - 1; z++)
                for (int i = 0; i < sides - 1; i++)
                {
                    int k = z * sides + i, o = outerStart + k;
                    tri.AddRange(new[] { k, k + sides, k + 1, k + 1, k + sides, k + sides + 1 });
                    tri.AddRange(new[] { o, o + 1, o + sides, o + 1, o + sides + 1, o + sides });
                }
            for (int i = 0; i < sides - 1; i++)
            {
                tri.AddRange(new[] { i, outerStart + i, outerStart + i + 1, i, outerStart + i + 1, i + 1 });
                tri.AddRange(new[] { shellCount, (rings - 1) * sides + i + 1, (rings - 1) * sides + i });
            }
            mesh.SetVertices(v);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            grotto.GetComponent<MeshCollider>().sharedMesh = null;
            grotto.GetComponent<MeshCollider>().sharedMesh = mesh;
            var label = root.Find(LivingRoot).Find("Senter table instructions");
            label.rotation = Quaternion.identity;
            label.position = new Vector3(-43.65f, 11.13f, -96.46f);
            label.GetComponent<TextMesh>().characterSize = .009f;
            // The old discovery marker stood in the entrance centreline; place it beside the approach.
            foreach (var c in Object.FindObjectsByType<Collider>())
                if (c.name == "Gua Embun" && c.GetComponent<HikingAction>() != null)
                    c.transform.position += Vector3.right * 4.6f;
            Group("Surface finish 42", group);
            report.Add(
                "Grotto inner and outer shells separated by 45cm; readable table label; moved Gua Embun discovery " +
                "sign off entrance centreline.");
            Save("Living surface finish 42");
        }
        [MenuItem("Tools/Arunika/Art/40 Lake clearings and grotto")]
        public static void LivingLandscape()
        {
            Initialize();
            IndexRoutes();
            if (root.Find("Living landscape 40") != null)
                throw new InvalidOperationException("Stage 40 already authored.");
            var group = Group("Living landscape 40", root);
            var waters = LakeFilters().Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            var locations = new List<Vector3>();
            foreach (string place in new[] { "Pos1", "Dry Camp" })
            {
                var landmark = player.landmarks.First(l => l.name == place);
                float bestScore = float.PositiveInfinity;
                Vector3 best = default;
                for (int angle = 0; angle < 360; angle += 10)
                    for (int radius = 45; radius <= 85; radius += 20)
                    {
                        float a = angle * Mathf.Deg2Rad;
                        Vector3 p =
                            Ground(landmark.position + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
                        if (RouteDistance(p) < 35 || waters.Any(b => Vector3.Distance(b.ClosestPoint(p), p) < 40))
                            continue;
                        if (player.landmarks.Any(t => Vector2.Distance(new Vector2(p.x, p.z),
                                                                       new Vector2(t.position.x, t.position.z)) < 34))
                            continue;
                        float min = p.y, max = p.y;
                        for (int j = 0; j < 12; j++)
                        {
                            float aa = j * Mathf.PI / 6;
                            float y = Ground(p + new Vector3(Mathf.Cos(aa) * 26, 0, Mathf.Sin(aa) * 31)).y;
                            min = Mathf.Min(min, y);
                            max = Mathf.Max(max, y);
                        }
                        if (max - min >= bestScore)
                            continue;
                        bestScore = max - min;
                        best = new Vector3(p.x, min - .25f, p.z);
                    }
                if (float.IsInfinity(bestScore))
                    throw new InvalidOperationException("No safe lake site near " + place);
                locations.Add(best);
                report.Add(place + " new lake terrain height spread " + bestScore.ToString("F2"));
            }
            var waterRoot = Group("Living forest lakes", GameObject.Find("WORLD/Water").transform);
            for (int i = 0; i < locations.Count; i++)
            {
                string name = i == 0 ? "Telaga Damar" : "Telaga Senja";
                ExtraLakePass.CreateLake(name, locations[i], waterRoot, player, report);
                Physics.SyncTransforms();
                var destination = player.landmarks.Last();
                var near = player.landmarks.First(l => l.name == (i == 0 ? "Pos1" : "Dry Camp"));
                BuildLivingSpur(name + " shore trail", near.position, destination.position, group);
            }
            SoftenExistingCave(group);
            AddGrotto(group, player.landmarks.First(l => l.name == "Telaga Damar").position);
            DressLivingShorelines(group);
            ReseatLivingVegetation();
            Save("Lake clearings and grotto 40");
        }
        static void BuildLivingSpur(string name, Vector3 from, Vector3 to, Transform parent)
        {
            var v = new List<Vector3>();
            var tri = new List<int>();
            var colors = new List<Color>();
            Vector3 forward = Vector3.ProjectOnPlane(to - from, Vector3.up).normalized,
                    side = Vector3.Cross(Vector3.up, forward);
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 1.4f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                var p = Vector3.Lerp(from, to, t) + side * Mathf.Sin(t * Mathf.PI * 2) * Mathf.Sin(t * Mathf.PI) * 3;
                for (int s = -1; s <= 1; s += 2)
                {
                    var q = Ground(p + side * s * (.7f + .12f * Mathf.Sin(i * 1.7f))) + Vector3.up * .03f;
                    v.Add(q);
                    colors.Add(new Color(.35f, .29f, .17f));
                }
                if (i < steps)
                {
                    int k = i * 2;
                    tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            }
            var go =
                LivingMesh(name, v, tri, colors, terrain[0].GetComponent<Renderer>().sharedMaterial, parent, false);
            // Clear the narrow new walking corridor in every LOD, preserving adjacent forest.
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                var source = region.batches[0].matrices;
                float clearance = region.groundCover ? 1.3f : 3.8f;
                var kept =
                    source
                        .Where(m =>
                               {
                                   Vector3 p = m.GetColumn(3);
                                   for (int i = 0; i < v.Count; i += 2)
                                       if (Vector2.Distance(new Vector2(p.x, p.z),
                                                            new Vector2((v[i].x + v[i + 1].x) * .5f,
                                                                        (v[i].z + v[i + 1].z) * .5f)) < clearance)
                                           return false;
                                   return true;
                               })
                        .ToArray();
                if (kept.Length == source.Length)
                    continue;
                foreach (var b in region.batches)
                    b.matrices = kept;
                EditorUtility.SetDirty(region);
                foreach (var c in region.GetComponents<CapsuleCollider>())
                {
                    var p = c.transform.TransformPoint(c.center);
                    if (v.Any(q => new Vector2(p.x - q.x, p.z - q.z).magnitude < clearance))
                        c.enabled = false;
                }
            }
            report.Add(name + " connected, " + Vector3.Distance(from, to).ToString("F1") + "m ground-following spur.");
        }
        static GameObject LivingMesh(string name, List<Vector3> vertices, List<int> triangles, List<Color> colors,
                                     Material material, Transform parent, bool collision)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            if (colors != null)
                mesh.SetColors(colors);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + name + ".asset");
            var go = Group(name, parent).gameObject;
            go.layer = 8;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collision)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                Teleportable(go);
            }
            return go;
        }
        static void SoftenExistingCave(Transform parent)
        {
            var old = root.Find(DenseRoot);
            foreach (var f in old.GetComponentsInChildren<MeshFilter>())
                if (f.name == "Gua Embun hillside overburden" || f.name.StartsWith("Cave sloped apron"))
                    f.gameObject.SetActive(false);
            foreach (var r in old.GetComponentsInChildren<Renderer>())
                if (r.name == "Buried portal flank" || r.name == "Portal crown")
                    r.gameObject.SetActive(false);
            // A single continuous mound replaces the three disconnected, visibly angular roof/apron pieces.
            const int nx = 69, nz = 73;
            var v = new List<Vector3>();
            var colors = new List<Color>();
            var tri = new List<int>();
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    float xx = -378 + x * 2, zz = -153 + z * 2;
                    var p = Ground(new Vector3(xx, 0, zz));
                    float t = Mathf.Clamp01((zz + 105) / 48);
                    float center = -310 + Mathf.Sin(t * Mathf.PI * 2) * 6;
                    float dx = Mathf.Abs(xx - center);
                    float end = Mathf.Max(-105 - zz, zz + 57, 0);
                    float across = 1 - Ease(8, 66, dx), along = 1 - Ease(0, 46, end);
                    float roof =
                        35.6f + Mathf.Sin(t * Mathf.PI) * 1.4f + (Mathf.PerlinNoise(xx * .12f, zz * .10f) - .5f) * .75f;
                    float blend = across * along;
                    // Both entrances remain open; the cavity starts exactly at the arch mouth.
                    if (end > 0)
                        blend *= Ease(3.8f, 10, Mathf.Abs(xx + 310));
                    p.y = Mathf.Lerp(p.y, Mathf.Max(p.y, roof), blend) + .015f;
                    v.Add(p);
                    colors.Add(ReliefColor(p));
                    if (z < nz - 1 && x < nx - 1)
                    {
                        float midX = xx + 1, midZ = zz + 1;
                        if ((midZ < -105 || midZ > -57) && Mathf.Abs(midX + 310) < 4)
                            continue;
                        int k = z * nx + x;
                        tri.AddRange(new[] { k, k + nx, k + 1, k + 1, k + nx, k + nx + 1 });
                    }
                }
            LivingMesh("Gua Embun continuous forest mound", v, tri, colors,
                       terrain[0].GetComponent<Renderer>().sharedMaterial, parent, true);
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            foreach (float z in new[] { -105f, -57f })
            {
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 7; i++)
                    {
                        var p = new Vector3(-310 + s * (4.9f + i * 2.8f), 0, z + Rand(-1.5f, 2));
                        Physics.SyncTransforms();
                        if (Physics.Raycast(p + Vector3.up * 90, Vector3.down, out var hit, 120, 1 << 8))
                            p = hit.point;
                        Stone("Cave embedded basalt", p - Vector3.up * .9f,
                              new Vector3(Rand(2.5f, 4.5f), Rand(2.1f, 3.5f), Rand(2.5f, 4)), parent, rock);
                    }
                Stone("Cave weathered arch cap", new Vector3(-310, 31.1f, z + (z < -100 ? 1 : -1)),
                      new Vector3(8.6f, 3.4f, 4.3f), parent, rock);
            }
            report.Add(
                "Gua Embun: one continuous 136 x 144m terrain-fitted forest mound; open approach corridors and " +
                "embedded arch rock.");
        }
        static void AddGrotto(Transform parent, Vector3 near)
        {
            var center = Ground(near + new Vector3(20, 0, 7));
            float floor = center.y;
            var v = new List<Vector3>();
            var tri = new List<int>();
            const int rings = 13, sides = 17;
            for (int z = 0; z < rings; z++)
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI / (sides - 1), taper = 1 - .35f * z / (rings - 1f);
                    v.Add(center +
                          new Vector3(Mathf.Cos(a) * 4 * taper, Mathf.Sin(a) * (4.8f + .25f * Mathf.Sin(z * 1.8f)), z));
                    if (z < rings - 1 && i < sides - 1)
                    {
                        int k = z * sides + i;
                        tri.AddRange(new[] { k, k + 1, k + sides, k + 1, k + sides + 1, k + sides, k, k + sides, k + 1,
                                             k + 1, k + sides, k + sides + 1 });
                    }
                }
            // A naturally closed rear wall; entrance stays 8m wide with 4.8m overhead clearance.
            int back = v.Count;
            v.Add(center + new Vector3(0, 0, 12));
            for (int i = 0; i < sides - 1; i++)
                tri.AddRange(new[] { back, (rings - 1) * sides + i + 1, (rings - 1) * sides + i });
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            var shell = LivingMesh("Gua Damar rock grotto", v, tri, null, rock, parent, true);
            var floorV = new List<Vector3>();
            var floorT = new List<int>();
            for (int z = -6; z <= 12; z++)
                for (int x = 0; x < 2; x++)
                {
                    Vector3 p = center + new Vector3(x == 0 ? -3.5f : 3.5f, 0, z);
                    p.y = Mathf.Lerp(Ground(p).y, floor, Ease(-6, 0, z)) + .025f;
                    floorV.Add(p);
                    if (z < 12)
                    {
                        int k = (z + 6) * 2;
                        floorT.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                    }
                }
            LivingMesh("Gua Damar walkable apron", floorV, floorT, null, rock, shell.transform, true);
            // Rock clusters conceal shell edges without covering the entrance.
            for (int i = 0; i < 16; i++)
            {
                float z = i / 2 * 1.65f, x = (i % 2 == 0 ? -1 : 1) * Rand(4.1f, 5.2f);
                Stone("Grotto weathered flank", center + new Vector3(x, Rand(.4f, 1.1f), z),
                      new Vector3(Rand(3, 4.5f), Rand(4, 6), Rand(3, 4)), parent, rock);
            }
            Stone("Grotto roof outcrop", center + new Vector3(0, 4.2f, 7), new Vector3(9, 3, 12), parent, rock);
            var note = Box("Gua Damar field note", center + new Vector3(1.8f, .65f, 5), new Vector3(.5f, .14f, .36f),
                           rock, shell.transform);
            var task = note.AddComponent<ExpeditionTask>();
            task.kind = ExpeditionTask.Kind.Cave;
            task.expedition = player.GetComponent<HikingExpedition>();
            note.GetComponent<HikingAction>().title = "Gua Damar field note";
            var arrival = Group("Gua Damar", GameObject.Find("GAMEPLAY").transform);
            arrival.position = Ground(center - Vector3.forward * 5) + Vector3.up * .15f;
            player.landmarks = player.landmarks.Concat(new[] { arrival }).ToArray();
            EditorUtility.SetDirty(player);
            BuildLivingSpur("Gua Damar approach", near, arrival.position, parent);
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                var kept =
                    region.batches[0]
                        .matrices
                        .Where(m =>
                               {
                                   Vector3 p = m.GetColumn(3);
                                   return Mathf.Abs(p.x - center.x) > 9 || p.z < center.z - 6 || p.z > center.z + 16;
                               })
                        .ToArray();
                foreach (var b in region.batches)
                    b.matrices = kept;
                EditorUtility.SetDirty(region);
            }
            report.Add("Added Gua Damar, 12m deep rock grotto at " + center +
                       ", with ground approach, collider, teleport surface and field note.");
        }
        static void DressLivingShorelines(Transform parent)
        {
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            int count = 0;
            foreach (var f in LakeFilters())
            {
                var lake =
                    new ReliefLake { bounds = f.GetComponent<Renderer>().bounds, arunika = f.name == "Telaga Arunika" };
                for (int i = 0; i < 70; i++)
                {
                    float angle = Rand(0, Mathf.PI * 2);
                    if (Mathf.Sin(angle * 3 + .7f) < -.45f)
                        continue;
                    var p = Ground(lake.Point(angle, Rand(1.02f, 1.24f)));
                    if (RouteDistance(p) < 3 || p.y < lake.bounds.center.y - .3f)
                        continue;
                    Stone("Shoreline weathered scatter", p - Vector3.up * .2f,
                          new Vector3(Rand(.5f, 2.3f), Rand(.3f, 1.1f), Rand(.5f, 1.7f)), parent, rock);
                    count++;
                }
            }
            report.Add("Clustered shoreline rocks " + count + ", with gaps for water access.");
        }
        static void ReseatLivingVegetation()
        {
            Physics.SyncTransforms();
            int count = 0;
            var surfaces =
                terrain.Concat(root.Find("Living landscape 40").GetComponentsInChildren<MeshCollider>()).ToArray();
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                var matrices = region.batches[0].matrices.ToArray();
                for (int i = 0; i < matrices.Length; i++)
                {
                    Vector3 p = matrices[i].GetColumn(3);
                    var ray = new Ray(new Vector3(p.x, 1200, p.z), Vector3.down);
                    float y = float.NegativeInfinity;
                    foreach (var c in surfaces)
                        if (c.enabled && c.gameObject.activeInHierarchy && c.bounds.min.x <= p.x &&
                            c.bounds.max.x >= p.x && c.bounds.min.z <= p.z && c.bounds.max.z >= p.z &&
                            c.Raycast(ray, out var hit, 1600))
                            y = Mathf.Max(y, hit.point.y);
                    if (float.IsNegativeInfinity(y))
                        continue;
                    p.y = y - .04f;
                    matrices[i].SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                    count++;
                }
                foreach (var b in region.batches)
                    b.matrices = matrices;
                if (matrices.Length > 0)
                {
                    var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.one);
                    foreach (var m in matrices)
                        bounds.Encapsulate((Vector3)m.GetColumn(3));
                    bounds.Expand(new Vector3(35, 100, 35));
                    region.worldBounds = bounds;
                }
                EditorUtility.SetDirty(region);
            }
            report.Add("Reseated " + count + " vegetation roots to changed terrain and cave cover.");
        }
    }
}
