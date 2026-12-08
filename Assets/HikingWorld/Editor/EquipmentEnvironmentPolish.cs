using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static class EquipmentEnvironmentPolish
    {
        const string Folder = "Assets/HikingWorld/EquipmentPolish";
        static Material Material(string name, Color color, float metallic = 0, float emission = 0)
        {
            string path = Folder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,path); }
            mat.SetColor("_BaseColor",color); mat.SetFloat("_Metallic",metallic); mat.SetFloat("_Smoothness",.24f);
            if (emission > 0) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",color*emission); }
            EditorUtility.SetDirty(mat); return mat;
        }
        [MenuItem("Tools/Arunika/Repair/Polish equipment and ground pebbles")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/PGNew.unity");
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/Scenes/PGNew.unity",OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Save pending PGNew edits before applying polish.");
            SceneManager.SetActiveScene(scene);
            try
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
                var amber = Material("Flame amber",new Color(1,.26f,.025f),0,1.2f);
                var gold = Material("Flame gold",new Color(1,.61f,.12f),0,1.6f);
                var core = Material("Flame ivory",new Color(1,.88f,.51f),0,1.8f);
                var coal = Material("Glowing coals",new Color(.34f,.065f,.016f),0,.8f);
                var iron = Material("Blackened iron",new Color(.085f,.073f,.062f),.65f);
                var wood = Material("Torch dark wood",new Color(.19f,.085f,.032f));
                var wrap = Material("Torch linen",new Color(.39f,.25f,.12f));
                var items = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HikingInteractable>(true)).ToArray();
                foreach (var item in items)
                {
                    var equipment = item.GetComponent<HikingAnimatedEquipment>();
                    if (equipment != null && equipment.kind == HikingAnimatedEquipment.EquipmentKind.Torch)
                    {
                        foreach (var renderer in equipment.model.GetComponentsInChildren<Renderer>(true))
                        {
                            string name = renderer.name;
                            renderer.sharedMaterial = name == "Flame_Core" ? core : name == "Flame_Mid" || name.StartsWith("Spark") ? gold :
                                name.StartsWith("Flame") ? amber : name == "Coals" ? coal : name == "Handle" ? wood : name.StartsWith("Wrap") ? wrap : iron;
                        }
                        if (item.lamp != null) { item.lamp.color = new Color(1,.57f,.23f); item.lamp.intensity = 2.4f; item.lamp.range = 8; }
                    }
                    if (item.description == "Lantern" && item.lamp != null)
                    { item.lamp.color = new Color(1,.72f,.39f); item.lamp.intensity = 2.2f; item.lamp.range = 7; item.lamp.shadows = LightShadows.None; }
                    if (item.description == "Senter")
                    {
                        var visual = item.transform.Find("Forward Senter visual");
                        if (visual != null)
                        {
                            var mesh = visual.GetComponent<MeshFilter>().sharedMesh;
                            var size = mesh.bounds.size;
                            // Preserve the forward beam axis while restoring a round cross-section.
                            float diameter = Mathf.Max(.105f,size.x,size.y);
                            visual.localScale = new Vector3(diameter/Mathf.Max(.001f,size.x),diameter/Mathf.Max(.001f,size.y),.56f/Mathf.Max(.001f,size.z));
                            var box = item.GetComponent<BoxCollider>();
                            if (box != null) { box.center = Vector3.Scale(mesh.bounds.center,visual.localScale); box.size = Vector3.Scale(size,visual.localScale)+Vector3.one*.008f; }
                            if (item.lamp != null) { item.lamp.transform.localPosition = new Vector3(0,0,.29f); item.lamp.color = new Color(.94f,.97f,1); }
                        }
                    }
                }
                int count = Pebbles(scene);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
                System.IO.File.WriteAllText("Logs/equipment-environment-polish.txt","Applied torch material separation and warm lights; lantern warm light; flashlight round cross-section, 56 cm length; ground pebbles="+count+".\n");
                Debug.Log("EQUIPMENT POLISH PASS: ground pebbles="+count);
            }
            finally
            {
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened) EditorSceneManager.CloseScene(scene,true);
            }
        }
        static int Pebbles(Scene scene)
        {
            var existingRoot = scene.GetRootGameObjects().FirstOrDefault(r=>r.name=="Ground pebble clusters");
            var player = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MountainPlayer>(true)).FirstOrDefault();
            if (player == null || player.landmarks == null) return 0;
            var mesh = new Mesh { name="Eight face pebble" };
            mesh.vertices = new[] { Vector3.up*.5f,Vector3.down*.5f,Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f };
            mesh.triangles = new[] { 0,4,3,0,2,4,0,5,2,0,3,5,1,3,4,1,4,2,1,2,5,1,5,3 };
            mesh.RecalculateNormals();
            var root = existingRoot != null ? existingRoot : new GameObject("Ground pebble clusters");
            var material = Material("Weathered pebbles",new Color(.28f,.27f,.23f));
            var random = new System.Random(74321);
            float Rand(float min,float max) => min+(float)random.NextDouble()*(max-min);
            int count=0;
            Physics.SyncTransforms();
            foreach (var landmark in player.landmarks)
            {
                if (landmark == null) continue;
                var combine = new List<CombineInstance>();
                for (int i=0;i<100;i++)
                {
                    float angle=Rand(0,Mathf.PI*2), radius=Rand(3,22);
                    var point=landmark.position+new Vector3(Mathf.Cos(angle)*radius,35,Mathf.Sin(angle)*radius);
                    if (!Physics.Raycast(point,Vector3.down,out var hit,90,~0,QueryTriggerInteraction.Ignore) || hit.normal.y<.86f) continue;
                    string name=hit.collider.name.ToLowerInvariant();
                    bool ground=hit.collider is TerrainCollider || name.Contains("terrain") || name.Contains("ground") || name.Contains("landscape") || name.Contains("trail");
                    if (!ground || name.Contains("water") || hit.collider.attachedRigidbody != null) continue;
                    if (Physics.CheckSphere(hit.point+hit.normal*.18f,.10f,~0,QueryTriggerInteraction.Ignore)) continue;
                    float size=Rand(.035f,.10f);
                    combine.Add(new CombineInstance { mesh=mesh, transform=Matrix4x4.TRS(hit.point+hit.normal*(size*.16f),Quaternion.FromToRotation(Vector3.up,hit.normal)*Quaternion.Euler(0,Rand(0,360),0),new Vector3(size*Rand(1,1.8f),size*.65f,size*Rand(.8f,1.4f))) });
                }
                if (combine.Count==0) continue;
                var combined=new Mesh { name="Pebbles "+landmark.name, indexFormat=IndexFormat.UInt32 };
                combined.CombineMeshes(combine.ToArray());
                string path=Folder+"/Pebbles-"+count+".asset";
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (saved == null) AssetDatabase.CreateAsset(combined,path);
                else { EditorUtility.CopySerialized(combined,saved); Object.DestroyImmediate(combined); combined=saved; }
                var old = root.transform.Find("Pebbles · "+landmark.name);
                var cluster=old != null ? old.gameObject : new GameObject("Pebbles · "+landmark.name,typeof(MeshFilter),typeof(MeshRenderer));
                cluster.transform.SetParent(root.transform,false); cluster.GetComponent<MeshFilter>().sharedMesh=combined;
                var renderer=cluster.GetComponent<MeshRenderer>(); renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                count+=combine.Count;
            }
            Object.DestroyImmediate(mesh);
            return count;
        }
    }
}
