using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HikingWorld.Editor
{
    public static class ArunikaMediumFinish
    {
        const string Root = "Assets/HikingWorld";
        [MenuItem("Tools/Arunika/9 Finish medium geometry")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("Open PGNew in Edit Mode.");
            // Ensure horizon triangles face up, regardless of perimeter traversal direction.
            foreach (var f in GameObject.Find("WORLD/DistantWorld").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    if (Vector3.Cross(v[indices[i + 1]] - v[indices[i]], v[indices[i + 2]] - v[indices[i]]).y < 0)
                    {
                        int temp = indices[i + 1];
                        indices[i + 1] = indices[i + 2];
                        indices[i + 2] = temp;
                    }
                mesh.triangles = indices;
                mesh.RecalculateNormals();
                EditorUtility.SetDirty(mesh);
            }
            var boundaries = GameObject.Find("WORLD/Playable Boundaries") ?? new GameObject("Playable Boundaries");
            boundaries.transform.SetParent(GameObject.Find("WORLD").transform, false);
            foreach (var c in GameObject.Find("WORLD/DistantWorld").GetComponentsInChildren<Collider>())
                c.transform.SetParent(boundaries.transform, true);
            var cave = GameObject.Find("Gua Embun · rock shelter");
            var filter = cave.GetComponent<MeshFilter>();
            var old = filter.sharedMesh;
            // Separate inner and outer surfaces: shared opposite-facing vertices cancel normals.
            var source = old.vertices;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            if (source.Length == 17 * 13)
            {
                for (int s = 0; s < 16; s++)
                    for (int a = 0; a < 12; a++)
                    {
                        int k = s * 13 + a;
                        foreach (bool inner in new[] { false, true })
                        {
                            var points = new[] { source[k], source[k + 1], source[k + 14], source[k + 13] };
                            if (!inner)
                                for (int j = 0; j < 4; j++)
                                    points[j] +=
                                        new Vector3(points[j].x + 310, Mathf.Max(0, points[j].y - source[0].y), 0)
                                            .normalized *
                                        .65f;
                            int start = vertices.Count;
                            vertices.AddRange(points);
                            triangles.AddRange(
                                inner ? new[] { start, start + 2, start + 1, start, start + 3, start + 2 }
                                      : new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                        }
                    }
                old.Clear();
                old.SetVertices(vertices);
                old.SetTriangles(triangles, 0);
                old.RecalculateNormals();
                old.RecalculateBounds();
                EditorUtility.SetDirty(old);
                cave.GetComponent<MeshCollider>().sharedMesh = null;
                cave.GetComponent<MeshCollider>().sharedMesh = old;
            }
            var floor = GameObject.Find("Cave walking floor");
            floor.layer = 8;
            var material = cave.GetComponent<Renderer>().sharedMaterial;
            if (GameObject.Find("Cave exterior outcrops") == null)
            {
                var root = new GameObject("Cave exterior outcrops");
                root.transform.SetParent(cave.transform, true);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/InnerverseInteractive/Ultimate Nature – " +
                    "Starter/Environment/Rocks/Forest/Prefabs/UNS_Standard_Rock_01.prefab");
                for (int i = 0; i < 14; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    go.transform.SetParent(root.transform, false);
                    var renderers = go.GetComponentsInChildren<Renderer>();
                    var b = renderers[0].bounds;
                    foreach (var r in renderers)
                        b.Encapsulate(r.bounds);
                    go.transform.localScale *= 4.5f / Mathf.Max(.01f, b.size.y);
                    b = renderers[0].bounds;
                    foreach (var r in renderers)
                    {
                        b.Encapsulate(r.bounds);
                        r.sharedMaterials = r.sharedMaterials
                                                .Select(
                                                    _ => material)
                                                .ToArray();
                    }
                    var p = floor.transform.position + new Vector3(i % 2 == 0 ? -5.7f : 5.7f, -.5f, (i / 2 - 3) * 3.4f);
                    go.transform.position += p - new Vector3(b.center.x, b.min.y, b.center.z);
                    foreach (var c in go.GetComponentsInChildren<Collider>())
                        c.enabled = false;
                }
            }
            // Combine the many small, static timber decks by 64m sector and material.
            var supports = GameObject.Find("Trail timber supports");
            foreach (var group in supports.GetComponentsInChildren<MeshFilter>()
                         .Where(f => f.name == "Elevated trail timber deck")
                         .GroupBy(f => (Mathf.FloorToInt(f.transform.position.x / 64),
                                        Mathf.FloorToInt(f.transform.position.z / 64),
                                        f.GetComponent<MeshRenderer>().sharedMaterial))
                         .ToArray())
            {
                var mesh = new Mesh { name = "Timber sector " + group.Key.Item1 + " " + group.Key.Item2,
                                      indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(group
                                       .Select(f => new CombineInstance { mesh = f.sharedMesh,
                                                                          transform = f.transform.localToWorldMatrix })
                                       .ToArray());
                string path = AssetDatabase.GenerateUniqueAssetPath(Root + "/Generated/" + mesh.name + ".asset");
                AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject(mesh.name);
                go.transform.SetParent(supports.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = group.Key.Item3;
                foreach (var f in group)
                    UnityEngine.Object.DestroyImmediate(f.gameObject);
            }
            var player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            // Culling population must also remove collision left behind by discarded trees.
            int removed = 0;
            foreach (var sector in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
                foreach (var collider in sector.GetComponents<CapsuleCollider>())
                {
                    Vector3 p = sector.transform.TransformPoint(collider.center);
                    bool present =
                        sector.batches[0].matrices.Any(m =>
                                                       {
                                                           Vector3 q = m.GetColumn(3);
                                                           return new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < 1;
                                                       });
                    if (!present)
                    {
                        UnityEngine.Object.DestroyImmediate(collider);
                        removed++;
                    }
                }
            // Make the cave available from the existing XR travel board too.
            var board = GameObject.Find("Development travel board");
            if (board != null && board.transform.Find("Travel Gua Embun") == null)
            {
                var template = board.GetComponentsInChildren<UnityEngine.UI.Button>().Last();
                var button = UnityEngine.Object.Instantiate(template, board.transform);
                button.name = "Travel Gua Embun";
                button.GetComponent<RectTransform>().anchoredPosition =
                    template.GetComponent<RectTransform>().anchoredPosition + Vector2.down * 40;
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(
                    button.onClick, player.Travel, Array.FindIndex(player.landmarks, t => t.name == "Gua Embun"));
                button.GetComponentInChildren<UnityEngine.UI.Text>().text = "Gua Embun";
            }
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("Medium geometry finished: upward horizon, separate cave normals, exterior outcrops, " +
                      "sector-combined timber and XR cave destination. Removed orphan tree colliders: " + removed);
        }
    }
}
