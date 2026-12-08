using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HikingWorld.Editor
{
    public static class ExtraLakePass
    {
        const string Folder = "Assets/HikingWorld";
        [MenuItem("Tools/Arunika/Art/Dress exploration lake banks")]
        public static void Dress()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required");
            var root = GameObject.Find("Exploration lakes").transform;
            var stone = UnityEngine.Object.FindObjectsByType<Transform>()
                            .First(t => t.name == "Water-worn bank stone")
                            .gameObject;
            foreach (Transform lake in root)
            {
                if (lake.Find("Irregular shore stones") != null)
                    continue;
                var group = new GameObject("Irregular shore stones").transform;
                group.SetParent(lake, false);
                for (int i = 0; i < 46; i++)
                {
                    float a = i * Mathf.PI * 2 / 46, r = 1.06f + .09f * Mathf.Sin(i * 2.7f);
                    Vector3 p = lake.position + new Vector3(Mathf.Cos(a) * 18 * r, 0, Mathf.Sin(a) * 23 * r);
                    if (!Ground(p, out var hit))
                        continue;
                    var go = UnityEngine.Object.Instantiate(stone, group);
                    go.name = "Mossy shoreline stone";
                    go.transform.position = hit.point - Vector3.up * .12f;
                    go.transform.Rotate(Vector3.up, i * 73, Space.World);
                    go.transform.localScale *= .8f + .6f * Mathf.Abs(Mathf.Sin(i * 3.3f));
                }
                foreach (var f in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
                {
                    var mesh = f.sharedMesh;
                    var vertices = mesh.vertices;
                    var colors = mesh.colors;
                    bool changed = false;
                    if (colors.Length != vertices.Length)
                        continue;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Vector3 p = f.transform.TransformPoint(vertices[i]);
                        float r = Radius(p, lake.position);
                        if (r < .88f || r > 1.35f)
                            continue;
                        float blend = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.95f, 1.35f, r))) * .78f;
                        colors[i] = Color.Lerp(colors[i], new Color(.28f, .31f, .18f), blend);
                        changed = true;
                    }
                    if (changed)
                    {
                        mesh.colors = colors;
                        EditorUtility.SetDirty(mesh);
                    }
                }
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        [MenuItem("Tools/Arunika/Testing/Capture extra lakes")]
        public static void Capture()
        {
            var cameraObject = new GameObject("Temporary lake review", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 60;
            camera.farClipPlane = 1800;
            foreach (Transform lake in GameObject.Find("Exploration lakes").transform)
            {
                camera.transform.position = lake.position + new Vector3(32, 26, -35);
                camera.transform.LookAt(lake.position);
                var texture = new RenderTexture(1280, 720, 24);
                var previous = RenderTexture.active;
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes("Assets/Screenshots/Arunika/" + lake.name + ".png", image.EncodeToPNG());
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
                texture.Release();
                UnityEngine.Object.DestroyImmediate(texture);
            }
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
        [MenuItem("Tools/Arunika/Art/Add two exploration lakes")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required");
            if (File.Exists(Folder + "/Reports/ExtraLakes.txt"))
                throw new InvalidOperationException("Exploration lakes already authored");
            var player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var trail = new List<Vector3>();
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var v = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 6)
                    trail.Add(f.transform.TransformPoint((v[i] + v[i + 5]) * .5f));
            }
            var sites = new List<Vector3>();
            foreach (string label in new[] { "Hidden Clearing", "Forest Shelter" })
            {
                Vector3 landmark = player.landmarks.First(t => t.name == label).position, best = Vector3.zero;
                float score = float.PositiveInfinity;
                for (int angle = 0; angle < 360; angle += 15)
                {
                    Vector3 p = landmark + new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 43, 0,
                                                       Mathf.Sin(angle * Mathf.Deg2Rad) * 43);
                    if (trail.Any(t => Vector2.Distance(new Vector2(t.x, t.z), new Vector2(p.x, p.z)) < 31))
                        continue;
                    if (player.landmarks.Any(
                            t => Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(p.x, p.z)) < 29))
                        continue;
                    if (!Ground(p, out var hit))
                        continue;
                    float min = hit.point.y, max = min;
                    bool valid = true;
                    for (int a = 0; a < 360; a += 45)
                    {
                        var q =
                            p + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 24, 0, Mathf.Sin(a * Mathf.Deg2Rad) * 24);
                        if (!Ground(q, out var h))
                        {
                            valid = false;
                            break;
                        }
                        min = Mathf.Min(min, h.point.y);
                        max = Mathf.Max(max, h.point.y);
                    }
                    if (valid && max - min < score)
                    {
                        score = max - min;
                        best = new Vector3(p.x, min - .3f, p.z);
                    }
                }
                if (float.IsPositiveInfinity(score))
                    throw new InvalidOperationException("No clear lake site beside " + label);
                sites.Add(best);
            }
            var root = (GameObject.Find("Exploration lakes") ?? new GameObject("Exploration lakes")).transform;
            root.SetParent(GameObject.Find("WORLD/Water").transform);
            var notes = new List<string>();
            for (int i = 0; i < sites.Count; i++)
                CreateLake(i == 0 ? "Telaga Rimba" : "Telaga Pakis", sites[i], root, player, notes);
            foreach (var item in UnityEngine.Object.FindObjectsByType<HikingInteractable>())
                if (item.description == "Backpack" && item.GetComponent<HikingBackpack>() == null)
                    Undo.AddComponent<HikingBackpack>(item.gameObject);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllLines(Folder + "/Reports/ExtraLakes.txt", notes);
            Debug.Log(string.Join("\n", notes));
        }

        static bool Ground(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 1200, p.z), Vector3.down,
                                                                             out hit, 1600, 1 << 8,
                                                                             QueryTriggerInteraction.Ignore);
        static float Radius(Vector3 p,
                            Vector3 center) => new Vector2((p.x - center.x) / 18, (p.z - center.z) / 23).magnitude;
        internal static void CreateLake(string name, Vector3 center, Transform root, MountainPlayer player,
                                        List<string> notes)
        {
            var pending = root.Find(name);
            if (pending != null)
                center = pending.position;
            foreach (var f in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                var vertices = mesh.vertices;
                bool changed = false;
                for (int j = 0; j < vertices.Length; j++)
                {
                    var p = f.transform.TransformPoint(vertices[j]);
                    float radius = Radius(p, center);
                    if (radius > 1.35f || pending != null)
                        continue;
                    float bed = center.y - Mathf.Lerp(2.1f, .25f, Mathf.Clamp01(radius));
                    p.y = Mathf.Lerp(bed, p.y, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.88f, 1.35f, radius)));
                    vertices[j] = f.transform.InverseTransformPoint(p);
                    changed = true;
                }
                if (!changed)
                    continue;
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var collider = f.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            int removed = 0;
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches.Length == 0)
                    continue;
                int before = region.batches[0].matrices.Length;
                foreach (var batch in region.batches)
                    batch.matrices = batch.matrices.Where(m => Radius(m.GetColumn(3), center) > 1.4f).ToArray();
                removed += before - region.batches[0].matrices.Length;
                EditorUtility.SetDirty(region);
            }
            foreach (var collider in GameObject.Find("WORLD/Vegetation").GetComponentsInChildren<Collider>())
                if (Radius(collider.transform.position, center) < 1.4f)
                    collider.enabled = false;
            var water =
                pending != null ? pending.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            water.transform.SetParent(root);
            water.transform.position = center;
            var verts = new List<Vector3> { Vector3.zero };
            var triangles = new List<int>();
            const int count = 64;
            for (int j = 0; j < count; j++)
            {
                float a = j * Mathf.PI * 2 / count, r = 1 + .035f * Mathf.Sin(a * 5) + .025f * Mathf.Cos(a * 3);
                verts.Add(new Vector3(Mathf.Cos(a) * 18 * r, 0, Mathf.Sin(a) * 23 * r));
                triangles.Add(0);
                triangles.Add((j + 1) % count + 1);
                triangles.Add(j + 1);
            }
            var waterMesh = new Mesh { name = name + " water" };
            waterMesh.SetVertices(verts);
            waterMesh.SetTriangles(triangles, 0);
            waterMesh.RecalculateNormals();
            waterMesh.RecalculateBounds();
            AssetDatabase.CreateAsset(waterMesh, Folder + "/Generated/" + name + ".asset");
            water.GetComponent<MeshFilter>().sharedMesh = waterMesh;
            var renderer = water.GetComponent<MeshRenderer>();
            renderer.sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine lake deep.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Physics.SyncTransforms();
            var source = GameObject.Find("WORLD/Water").GetComponentsInChildren<NatureInteraction>().FirstOrDefault();
            if (source == null)
                source = UnityEngine.Object.FindObjectsByType<NatureInteraction>().First(
                    n => n.activity == NatureInteraction.Activity.Drink);
            var access = center + Vector3.right * 23;
            Ground(access, out var ground);
            access = ground.point;
            var marker = UnityEngine.Object.Instantiate(source.gameObject, access + Vector3.up * .15f,
                                                        Quaternion.identity, water.transform);
            marker.name = name + " · water access";
            marker.GetComponent<NatureInteraction>().message = name + " · a quiet forest lake off the main trail.";
            var arrival = new GameObject(name).transform;
            arrival.SetParent(GameObject.Find("GAMEPLAY").transform);
            arrival.position = access + Vector3.up * .3f;
            player.landmarks = player.landmarks.Concat(new[] { arrival }).ToArray();
            EditorUtility.SetDirty(player);
            notes.Add(name + " center=" + center + " size=36 x 46 m; cleared vegetation=" + removed +
                      "; arrival=" + arrival.position);
        }
    }
}
