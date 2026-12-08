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
        [MenuItem("Tools/Arunika/Art/25 Open needle canopy")]
        public static void OpenNeedleCanopy()
        {
            Initialize();
            string path = Folder + "/Generated/NoonPineNeedles.png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .35f;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured needles.mat");
            leaves.SetColor("_BaseColor", Color.white);
            leaves.SetFloat("_Cutoff", .35f);
            leaves.SetFloat("_AlphaToMask", 1);
            EditorUtility.SetDirty(leaves);
            var bark = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured bark.mat");
            var meshes = new Mesh[2];
            var materials = new Material[2];
            for (int i = 0; i < 2; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Trees/Fir/Prefabs/UNS_Spruce_0" +
                                                                       (i + 1) + ".prefab");
                // BakeTree updates the existing generated assets in place.
                BakeTree(i, prefab.GetComponentInChildren<LODGroup>().GetLODs(), new[] { leaves, bark }, out meshes[i],
                         out materials[i]);
            }
            int count = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.groundCover)
                {
                    region.drawDistance = Mathf.Min(region.drawDistance, 65);
                    EditorUtility.SetDirty(region);
                    continue;
                }
                int index = region.batches[0].mesh.name.Contains("2_") ? 1 : 0;
                foreach (var batch in region.batches.Where(b => b.level == 2))
                {
                    batch.mesh = meshes[index];
                    batch.materials = new[] { materials[index] };
                }
                region.lodDistances = new Vector2(14, 48);
                EditorUtility.SetDirty(region);
                count++;
            }
            report.Add(
                $"Updated {count} tree cells: open secondary twigs and fine separated needles, muted lighting, alpha-to-coverage; regenerated matching far impostors.");
            Save("Open needle canopy");
        }
        [MenuItem("Tools/Arunika/Testing/Inspect tree canopy")]
        public static void InspectCanopy()
        {
            Initialize();
            var lines = new List<string>();
            foreach (var id in new[] { "01", "02" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Trees/Fir/Prefabs/UNS_Spruce_" + id +
                                                                       ".prefab");
                var lods = prefab.GetComponentInChildren<LODGroup>().GetLODs();
                for (int l = 0; l < lods.Length; l++)
                {
                    var r = lods[l].renderers[0];
                    var m = r.GetComponent<MeshFilter>().sharedMesh;
                    lines.Add(
                        $"{id} LOD {l}: {m.name}, vertices={m.vertexCount}, bounds={m.bounds}, mats={string.Join(",", r.sharedMaterials.Select(x=>x.name))}");
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        var indices = m.GetTriangles(s).Distinct().ToArray();
                        var uv = m.uv;
                        lines.Add(
                            $"submesh {s}: triangles={m.GetTriangles(s).Length/3}, uv={indices.Min(i=>uv[i].x):F2},{indices.Min(i=>uv[i].y):F2} to {indices.Max(i=>uv[i].x):F2},{indices.Max(i=>uv[i].y):F2}");
                    }
                }
            }
            File.WriteAllLines(Folder + "/Reports/TreeCanopy.txt", lines);
        }
    }
}
