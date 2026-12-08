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
        [MenuItem("Tools/Arunika/Testing/Inspect lake elevations")]
        public static void InspectLakeElevations()
        {
            Initialize();
            var lines = new List<string>();
            foreach (var f in LakeFilters())
            {
                var b = f.GetComponent<Renderer>().bounds;
                lines.Add(f.name + " " + b);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    lines.Add(string.Join("; ", new[] { .5f, .75f, .9f, 1f, 1.2f, 1.5f }.Select(
                                                    r =>
                                                    {
                                                        var p =
                                                            b.center + new Vector3(Mathf.Cos(a) * b.extents.x * r, 0,
                                                                                   Mathf.Sin(a) * b.extents.z * r);
                                                        return $"{r:F2}:{Ground(p).y:F2}";
                                                    })));
                }
            }
            File.WriteAllLines(Folder + "/Reports/LakeElevations.txt", lines);
        }
        static MeshFilter[] LakeFilters() =>
            GameObject.Find("WORLD/Water")
                .GetComponentsInChildren<MeshFilter>()
                .Where(f => !f.name.Contains("stream") && f.GetComponent<MeshRenderer>() != null &&
                            f.GetComponent<MeshRenderer>().sharedMaterial != null &&
                            f.GetComponent<MeshRenderer>().sharedMaterial.shader.name == "Arunika/Alpine Water")
                .ToArray();

        [MenuItem("Tools/Arunika/Art/24 Recess lakes into real basins")]
        public static void RecessBasins()
        {
            Initialize();
            IndexRoutes();
            if (root.Find("Recessed basins complete") != null)
                throw new InvalidOperationException("Basin repair already applied.");
            var lakes = LakeFilters().Where(f => !f.name.StartsWith("Telaga")).ToArray();
            var bounds = lakes.Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            int changed = 0;
            // Recess a smaller water surface inside the existing plateau, with a real collidable bank.
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                for (int j = 0; j < v.Length; j++)
                {
                    var p = f.transform.TransformPoint(v[j]);
                    foreach (var b in bounds)
                    {
                        float r =
                            new Vector2((p.x - b.center.x) / b.extents.x, (p.z - b.center.z) / b.extents.z).magnitude;
                        if (r >= 1.12f || RouteDistance(p) < 2.5f)
                            continue;
                        float waterY = b.center.y - 1.1f;
                        float bed = waterY - 2.4f + 2.8f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .82f, r));
                        float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.84f, 1.12f, r));
                        p.y = Mathf.Lerp(p.y, bed, weight);
                        changed++;
                    }
                    v[j] = f.transform.InverseTransformPoint(p);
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
            for (int k = 0; k < lakes.Length; k++)
            {
                var f = lakes[k];
                var b = bounds[k];
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                for (int j = 0; j < v.Length; j++)
                {
                    var p = f.transform.TransformPoint(v[j]);
                    p.x = b.center.x + (p.x - b.center.x) * .76f;
                    p.z = b.center.z + (p.z - b.center.z) * .76f;
                    p.y = b.center.y - 1.1f;
                    v[j] = f.transform.InverseTransformPoint(p);
                }
                mesh.vertices = v;
                mesh.normals = Enumerable.Repeat(Vector3.up, v.Length).ToArray();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            // Remove only the prior generated visual skirts: terrain now supplies the shore and collision.
            var rims = root.Find("Natural lake rims");
            if (rims != null)
                rims.gameObject.SetActive(false);
            var stream = GameObject.Find("WORLD/Water")
                             .GetComponentsInChildren<MeshFilter>()
                             .First(f => f.name.Contains("descending mountain stream"));
            var sm = stream.sharedMesh;
            var sv = sm.vertices;
            for (int j = 0; j < sv.Length; j++)
            {
                var p = stream.transform.TransformPoint(sv[j]);
                foreach (var b in bounds)
                {
                    float r = new Vector2((p.x - b.center.x) / b.extents.x, (p.z - b.center.z) / b.extents.z).magnitude;
                    if (r < .85f)
                        p.y = Mathf.Min(p.y, b.center.y - 1.18f);
                }
                sv[j] = stream.transform.InverseTransformPoint(p);
            }
            sm.vertices = sv;
            sm.RecalculateNormals();
            sm.RecalculateBounds();
            EditorUtility.SetDirty(sm);
            // Duplicated stream triangles need welded normals to avoid alternating bright rectangles.
            var sums = new Dictionary<Vector3, Vector3>();
            var normals = sm.normals;
            for (int j = 0; j < sv.Length; j++)
            {
                sums.TryGetValue(sv[j], out var n);
                sums[sv[j]] = n + normals[j];
            }
            sm.normals = sv.Select(p => sums[p].normalized).ToArray();
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                foreach (var batch in region.batches)
                {
                    for (int j = 0; j < batch.matrices.Length; j++)
                    {
                        var m = batch.matrices[j];
                        Vector3 p = m.GetColumn(3);
                        if (!bounds.Any(b => Mathf.Abs(p.x - b.center.x) < b.extents.x * 1.2f &&
                                             Mathf.Abs(p.z - b.center.z) < b.extents.z * 1.2f))
                            continue;
                        p.y = Ground(p).y - .035f;
                        m.SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                        batch.matrices[j] = m;
                    }
                }
                EditorUtility.SetDirty(region);
            }
            Group("Recessed basins complete", root);
            report.Add(
                $"Recessed four source lakes, changed {changed} terrain vertices; real shoreline collision, smaller inset water surfaces, submerged overlapping stream panels and welded stream normals.");
            Save("Recessed basins");
        }
    }
}
