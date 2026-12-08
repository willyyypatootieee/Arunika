using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    /// <summary>Guarded art migration; each stage has its own completion marker.</summary>
    public static partial class NoonMountainRevision
    {
        const string Folder = "Assets/HikingWorld";
        const string Nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
        static MountainPlayer player;
        static Transform root;
        static readonly List<string> report = new List<string>();
        static MeshCollider[] terrain;
        static System.Random random;
        static float Rand(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        static Vector3 Ground(Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, 1200, p.z), Vector3.down);
            foreach (var c in terrain)
                if (c.bounds.min.x <= p.x && c.bounds.max.x >= p.x && c.bounds.min.z <= p.z && c.bounds.max.z >= p.z &&
                    c.Raycast(ray, out var hit, 1600))
                    return hit.point;
            return p;
        }
        static void Initialize()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required.");
            player = Object.FindAnyObjectByType<MountainPlayer>();
            root = (GameObject.Find("Noon Mountain Revision") ?? new GameObject("Noon Mountain Revision")).transform;
            root.SetParent(GameObject.Find("WORLD").transform, false);
            terrain = GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshCollider>();
            random = new System.Random(13102026);
            report.Clear();
        }
        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        static Material Material(string name, string shader, Color color)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shader);
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
        static void Save(string stage)
        {
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Directory.CreateDirectory(Folder + "/Reports");
            File.AppendAllLines(Folder + "/Reports/NoonRevision.txt",
                                new[] { DateTime.Now.ToString("s") + " · " + stage }.Concat(report));
            Debug.Log(string.Join("\n", report));
        }
        [MenuItem("Tools/Arunika/Art/18 Noon atmosphere and settings")]
        public static void Atmosphere()
        {
            Initialize();
            var sun = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
            sun.transform.rotation = Quaternion.Euler(75, 285, 0);
            sun.intensity = 1.45f;
            sun.color = new Color(1, .965f, .9f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .72f;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .3f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.44f, .58f, .7f);
            RenderSettings.ambientEquatorColor = new Color(.38f, .43f, .34f);
            RenderSettings.ambientGroundColor = new Color(.20f, .24f, .16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00048f;
            RenderSettings.fogColor = new Color(.65f, .76f, .8f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon tropical sky.mat");
            if (sky == null)
            {
                sky = new Material(Shader.Find("Arunika/Mountain Cloud Sky"));
                AssetDatabase.CreateAsset(sky, Folder + "/Materials/Noon tropical sky.mat");
            }
            sky.SetColor("_SkyTop", new Color(.17f, .43f, .68f));
            sky.SetColor("_SkyHorizon", new Color(.70f, .82f, .87f));
            sky.SetColor("_CloudColor", new Color(.98f, .98f, .96f));
            RenderSettings.skybox = sky;
            EditorUtility.SetDirty(sky);
            var clock = player.GetComponent<HikingClock>() ?? player.gameObject.AddComponent<HikingClock>();
            clock.startHour = 13;
            clock.advanceTime = false;
            clock.sun = sun;
            if (player.GetComponent<HikingSettings>() == null)
                player.gameObject.AddComponent<HikingSettings>();
            if (player.GetComponent<HikingSettingsHUD>() == null)
                player.gameObject.AddComponent<HikingSettingsHUD>();
            foreach (var pipeline in player.GetComponent<MountainQuality>().pipelines)
            {
                pipeline.msaaSampleCount = 4;
                pipeline.supportsCameraOpaqueTexture = false;
                EditorUtility.SetDirty(pipeline);
            }
            report.Add(
                "13:00 WIB: high tropical sun, cool skylight, short shadows, blue humid-distance haze; persistent " +
                "settings and clock HUD wired.");
            Save("Atmosphere");
        }
        [MenuItem("Tools/Arunika/Art/19 Natural foliage and tree impostors")]
        public static void Foliage()
        {
            Initialize();
            if (root.Find("Foliage complete") != null)
                throw new InvalidOperationException("Foliage stage already applied.");
            string texturePath = Folder + "/Generated/NoonPineNeedles.png";
            AssetDatabase.ImportAsset(texturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .3f;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured needles.mat");
            leaves.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            leaves.SetColor("_BaseColor", new Color(.9f, .98f, .87f));
            leaves.SetFloat("_Cutoff", .28f);
            leaves.SetFloat("_Amplitude", .025f);
            EditorUtility.SetDirty(leaves);
            var bark = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured bark.mat");
            var prototypes = new[] { "01", "02" }
                                 .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(
                                             Nature + "Trees/Fir/Prefabs/UNS_Spruce_" + id + ".prefab"))
                                 .ToArray();
            var lods = prototypes.Select(p => p.GetComponentInChildren<LODGroup>().GetLODs()).ToArray();
            var billboards = new Mesh[2];
            var billboardMaterials = new Material[2];
            for (int i = 0; i < 2; i++)
                BakeTree(i, lods[i], new[] { leaves, bark }, out billboards[i], out billboardMaterials[i]);
            int trees = 0, cells = 0, redundantGrass = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.groundCover)
                {
                    // Continuous meadow already covers the old scattered grass cells.
                    if (region.name.StartsWith("Grass sector"))
                    {
                        region.gameObject.SetActive(false);
                        redundantGrass++;
                    }
                    else if (region.name.StartsWith("Continuous meadow"))
                    {
                        region.drawDistance = 90;
                        region.lodDistances = new Vector2(12, 32);
                    }
                    EditorUtility.SetDirty(region);
                    continue;
                }
                int index =
                    region.batches[0].mesh.name.Contains("2_") || region.batches[0].mesh.name.Contains("02") ? 1 : 0;
                var source = region.batches.First(b => b.level == 0);
                var matrices = source.matrices;
                region.batches =
                    new[] { new RegionalVegetation.DrawBatch {
                               level = 0,
                               mesh = ((MeshRenderer)lods[index][1].renderers[0]).GetComponent<MeshFilter>().sharedMesh,
                               materials = new[] { leaves, bark }, matrices = matrices
                           },
                            new RegionalVegetation.DrawBatch {
                                level = 1,
                                mesh =
                                    ((MeshRenderer)lods[index][3].renderers[0]).GetComponent<MeshFilter>().sharedMesh,
                                materials = new[] { leaves, bark }, matrices = matrices
                            },
                            new RegionalVegetation.DrawBatch { level = 2, mesh = billboards[index],
                                                               materials = new[] { billboardMaterials[index] },
                                                               matrices = matrices } };
                region.drawDistance = 650;
                region.lodDistances = new Vector2(18, 62);
                trees += matrices.Length;
                cells++;
                EditorUtility.SetDirty(region);
            }
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine meadow blades.mat");
            grass.SetColor("_BaseColor", new Color(.39f, .47f, .22f));
            grass.SetFloat("_Amplitude", .018f);
            EditorUtility.SetDirty(grass);
            Group("Foliage complete", root);
            report.Add(
                $"{trees} trees / {cells} cells: fine-needle atlas, 3D near/mid LOD, 4-triangle baked distant impostors. Disabled {redundantGrass} overlapping legacy grass cells.");
            Save("Foliage");
        }
        static void BakeTree(int index, LOD[] lods, Material[] materials, out Mesh mesh, out Material material)
        {
            string name = "Noon tree " + index;
            var source = ((MeshRenderer)lods[1].renderers[0]).GetComponent<MeshFilter>().sharedMesh;
            var bounds = source.bounds;
            float width = Mathf.Max(bounds.size.x, bounds.size.z) * 1.08f, height = bounds.size.y * 1.04f;
            var go = new GameObject("Temporary foliage bake", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = 30;
            go.transform.position = new Vector3(10000, 0, 10000);
            go.GetComponent<MeshFilter>().sharedMesh = source;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            var cameraGo = new GameObject("Temporary atlas camera", typeof(Camera));
            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = height * .5f;
            camera.aspect = width / height;
            camera.cullingMask = 1 << 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 100;
            camera.transform.position = go.transform.position + bounds.center + Vector3.back * 30;
            camera.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(Mathf.RoundToInt(512 * width / height), 512, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            camera.targetTexture = rt;
            var previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = rt;
                var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Folder + "/Generated/" + name + ".png", texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(cameraGo);
                Object.DestroyImmediate(go);
            }
            string path = Folder + "/Generated/" + name + ".png";
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .25f;
            importer.SaveAndReimport();
            material = Material(name, "Arunika/Vegetation", Color.white);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetFloat("_Cutoff", .25f);
            material.SetFloat("_BakedLighting", 1);
            material.SetFloat("_Amplitude", 0);
            material.SetFloat("_AlphaToMask", 1);
            EditorUtility.SetDirty(material);
            mesh = new Mesh { name = name + " crossed impostor" };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                var right = side == 0 ? Vector3.right : Vector3.forward;
                int start = vertices.Count;
                vertices.Add(bounds.center - right * width * .5f - Vector3.up * height * .5f);
                vertices.Add(bounds.center - right * width * .5f + Vector3.up * height * .5f);
                vertices.Add(bounds.center + right * width * .5f + Vector3.up * height * .5f);
                vertices.Add(bounds.center + right * width * .5f - Vector3.up * height * .5f);
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string meshPath = Folder + "/Generated/" + name + " impostor.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, meshPath);
        }
    }
}
