using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class BookGeometryInspection
    {
        [MenuItem("Tools/Arunika/Repair/Inspect book animation geometry")]
        public static void Inspect()
        {
            const string path = "Assets/FBX/book.glb";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new System.InvalidOperationException("Missing " + path);
            var instance = Object.Instantiate(source);
            instance.hideFlags = HideFlags.HideAndDontSave;
            var baked = new Mesh();
            var texture = new RenderTexture(32, 32, 0);
            var report = new StringBuilder();
            int pickingChecks = 0;
            try
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
                var renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var clip in clips) report.AppendLine("CLIP " + clip.name + " " + clip.length);
                var primary = clips.First(c => c.name == "Object_0");
                var secondary = clips.Where(c => c != primary).ToArray();
                for (int sample = 0; sample <= 36; sample++)
                {
                    float time = primary.length * sample / 36;
                    primary.SampleAnimation(instance, time);
                    foreach (var clip in secondary) clip.SampleAnimation(instance, Mathf.Min(time, clip.length));
                    report.AppendLine("TIME " + time.ToString("F3"));
                    foreach (var renderer in renderers)
                    {
                        if (renderer.sharedMesh.vertexCount > 8) continue;
                        renderer.BakeMesh(baked);
                        var vertices = baked.vertices;
                        var uv = baked.uv;
                        var surface = renderer.GetComponent<HikingBookPageSurface>();
                        if (surface == null)
                        {
                            surface = renderer.gameObject.AddComponent<HikingBookPageSurface>();
                            surface.Initialize(renderer, texture);
                        }
                        else surface.RefreshGeometry();
                        var indices = baked.triangles;
                        int a = indices[0], b = indices[1], c = indices[2];
                        var center = renderer.transform.TransformPoint((vertices[a] + vertices[b] + vertices[c]) / 3);
                        var normal = Vector3.Cross(renderer.transform.TransformPoint(vertices[b]) - renderer.transform.TransformPoint(vertices[a]),
                            renderer.transform.TransformPoint(vertices[c]) - renderer.transform.TransformPoint(vertices[a])).normalized;
                        var expectedUV = (uv[a] + uv[b] + uv[c]) / 3;
                        if (!surface.Raycast(new Ray(center + normal, -normal), 2, out var actualUV, out var distance) ||
                            Vector2.Distance(expectedUV, actualUV) > .001f || Mathf.Abs(distance - 1) > .001f)
                            throw new System.InvalidOperationException("Paper UV picking mismatch: " + renderer.name + " at " + time);
                        pickingChecks++;
                        report.Append(renderer.name + " ");
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            var p = instance.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertices[i]));
                            report.Append(p.ToString("F4") + "uv" + uv[i].ToString("F3") + " ");
                        }
                        report.AppendLine();
                    }
                }
                System.IO.Directory.CreateDirectory("Logs");
                System.IO.File.WriteAllText("Logs/book-animation-geometry.txt", report.ToString());
                Debug.Log("BOOK GEOMETRY inspection saved: Logs/book-animation-geometry.txt; UV picking PASS " + pickingChecks + " samples.");
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(instance);
            }
        }
    }
}
