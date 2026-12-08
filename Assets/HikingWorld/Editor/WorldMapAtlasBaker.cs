using System;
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
    public static class WorldMapAtlasBaker
    {
        [MenuItem("Tools/Arunika/Repair/Bake surveyed world map")]
        public static void Bake()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before baking map.");
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/PGNew.unity");
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/Scenes/PGNew.unity",OpenSceneMode.Additive);
            var player = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MountainPlayer>(true)).First();
            var points = player.landmarks.Where(t=>t!=null).Select(t=>t.position).ToArray();
            Vector2 min = new Vector2(points.Min(p=>p.x),points.Min(p=>p.z));
            Vector2 max = new Vector2(points.Max(p=>p.x),points.Max(p=>p.z));
            var center = (min+max)*.5f;
            float side = Mathf.Max(max.x-min.x,max.y-min.y)+100;
            min=center-Vector2.one*side*.5f; max=center+Vector2.one*side*.5f;
            bool fog=RenderSettings.fog;
            var ambientMode=RenderSettings.ambientMode;
            Color ambient=RenderSettings.ambientLight;
            float ambientIntensity=RenderSettings.ambientIntensity;
            var previousRT=RenderTexture.active;
            float lodBias=QualitySettings.lodBias;
            var terrains=Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            var treeDistances=terrains.Select(t=>t.treeDistance).ToArray();
            var billboardDistances=terrains.Select(t=>t.treeBillboardDistance).ToArray();
            var lods=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<LODGroup>(true)).ToArray();
            var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Directional).ToArray();
            var enabled=lights.Select(l=>l.enabled).ToArray();
            var cameraObject=new GameObject("Survey map bake camera",typeof(Camera));
            var sun=new GameObject("Survey daylight",typeof(Light));
            var rt=new RenderTexture(4096,4096,24,RenderTextureFormat.ARGB32) { antiAliasing=4 };
            Texture2D pixels=null;
            try
            {
                RenderSettings.fog=false; RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.62f,.67f,.62f); RenderSettings.ambientIntensity=1;
                foreach(var light in lights) light.enabled=false;
                QualitySettings.lodBias=100;
                foreach(var terrain in terrains) { terrain.treeDistance=10000; terrain.treeBillboardDistance=10000; }
                foreach(var lod in lods) lod.ForceLOD(0);
                var daylight=sun.GetComponent<Light>(); daylight.type=LightType.Directional; daylight.intensity=1.3f;
                daylight.color=new Color(1,.96f,.86f); daylight.shadows=LightShadows.None;
                sun.transform.rotation=Quaternion.Euler(62,-35,0);
                var camera=cameraObject.GetComponent<Camera>();
                camera.transform.SetPositionAndRotation(new Vector3(center.x,2000,center.y),Quaternion.Euler(90,0,0));
                camera.orthographic=true; camera.orthographicSize=side*.5f; camera.aspect=1;
                camera.nearClipPlane=.5f; camera.farClipPlane=4000;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.38f,.43f,.32f);
                camera.cullingMask=~(1<<5 | 1<<30); camera.allowHDR=false; camera.allowMSAA=true;
                camera.targetTexture=rt; camera.enabled=false; camera.Render();
                RenderTexture.active=rt; pixels=new Texture2D(4096,4096,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,4096,4096),0,0);
                // Terrain trees may be distance-culled in the survey camera. Plot their real
                // canopy footprints as cartographic forest density, never procedural random dots.
                int canopyCount=0;
                void Canopy(Vector3 position,float radius)
                {
                    int cx=Mathf.RoundToInt((position.x-min.x)/side*4096), cy=Mathf.RoundToInt((position.z-min.y)/side*4096);
                    int r=Mathf.Clamp(Mathf.CeilToInt(radius/side*4096),2,24);
                    for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
                    {
                        float distance=(x*x+y*y)/(float)(r*r);
                        if(distance>1 || cx+x<0 || cy+y<0 || cx+x>=4096 || cy+y>=4096) continue;
                        var old=pixels.GetPixel(cx+x,cy+y);
                        pixels.SetPixel(cx+x,cy+y,Color.Lerp(old,new Color(.13f,.27f,.16f),.65f*(1-distance*.5f)));
                    }
                    canopyCount++;
                }
                foreach(var terrain in terrains)
                    foreach(var tree in terrain.terrainData.treeInstances)
                        Canopy(terrain.transform.position+Vector3.Scale(tree.position,terrain.terrainData.size),Mathf.Max(1.5f,tree.widthScale*2));
                foreach(var region in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<RegionalVegetation>(true)))
                {
                    if(region.groundCover || region.batches==null || region.batches.Length==0) continue;
                    var batch=region.batches.FirstOrDefault(b=>b.level==0 && b.mesh!=null && b.matrices!=null);
                    if(batch==null) continue;
                    foreach(var matrix in batch.matrices)
                    {
                        Vector3 position=matrix.MultiplyPoint3x4(batch.mesh.bounds.center);
                        float radius=Mathf.Max(batch.mesh.bounds.extents.x*matrix.lossyScale.x,batch.mesh.bounds.extents.z*matrix.lossyScale.z);
                        Canopy(position,Mathf.Max(1.2f,radius));
                    }
                }
                foreach(var lod in lods)
                {
                    string name=lod.name.ToLowerInvariant();
                    if(!name.Contains("tree") && !name.Contains("pine") && !name.Contains("fir_") && !name.Contains("spruce")) continue;
                    var renderer=lod.GetComponentsInChildren<Renderer>().FirstOrDefault();
                    if(renderer!=null) Canopy(renderer.bounds.center,Mathf.Max(renderer.bounds.extents.x,renderer.bounds.extents.z));
                }
                var treeRoots=new System.Collections.Generic.HashSet<Transform>();
                foreach(var renderer in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MeshRenderer>(true)))
                {
                    Transform tree=null;
                    for(var t=renderer.transform;t!=null;t=t.parent)
                    {
                        string name=t.name.ToLowerInvariant();
                        if(name.Contains("tree") || name.Contains("pine") || name.Contains("spruce"))
                        { if(!name.Contains("forest") && !name.Contains("group") && !name.Contains("trees")) tree=t; }
                    }
                    if(tree==null || !treeRoots.Add(tree)) continue;
                    var bounds=new Bounds(tree.position,Vector3.zero);
                    foreach(var part in tree.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(part.bounds);
                    if(bounds.size.y>2 && bounds.size.x<50 && bounds.size.z<50)
                        Canopy(bounds.center,Mathf.Max(bounds.extents.x,bounds.extents.z));
                }
                // Reserved white texel for overlay symbols in the shared UI graphic.
                for(int y=4088;y<4096;y++) for(int x=4088;x<4096;x++) pixels.SetPixel(x,y,Color.white);
                pixels.Apply();
                const string folder="Assets/HikingWorld/Runtime/Resources";
                Directory.CreateDirectory(folder);
                string imagePath=folder+"/ArunikaWorldMapImage.png";
                File.WriteAllBytes(imagePath,pixels.EncodeToPNG()); AssetDatabase.ImportAsset(imagePath);
                var importer=(TextureImporter)AssetImporter.GetAtPath(imagePath);
                importer.textureType=TextureImporterType.Default; importer.sRGBTexture=true;
                importer.maxTextureSize=4096; importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled=true; importer.filterMode=FilterMode.Trilinear; importer.anisoLevel=8;
                importer.wrapMode=TextureWrapMode.Clamp; importer.SaveAndReimport();
                string path=folder+"/ArunikaWorldMap.asset";
                var atlas=AssetDatabase.LoadAssetAtPath<HikingWorldMapAtlas>(path);
                if(atlas==null) { atlas=ScriptableObject.CreateInstance<HikingWorldMapAtlas>(); AssetDatabase.CreateAsset(atlas,path); }
                atlas.image=AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath); atlas.minimum=min; atlas.maximum=max;
                EditorUtility.SetDirty(atlas); AssetDatabase.SaveAssets();
                File.WriteAllText("Logs/world-map-bake.txt","4096x4096 north-up orthographic scene survey; XZ min="+min+" max="+max+". Real terrain, trees, roads, water and buildings from visible scene geometry; no synthetic routes.\n");
                Debug.Log("WORLD MAP BAKE PASS: "+min+" to "+max+" real canopy footprints="+canopyCount);
            }
            finally
            {
                RenderTexture.active=previousRT; RenderSettings.fog=fog; RenderSettings.ambientMode=ambientMode;
                RenderSettings.ambientLight=ambient; RenderSettings.ambientIntensity=ambientIntensity;
                QualitySettings.lodBias=lodBias;
                for(int i=0;i<terrains.Length;i++) { terrains[i].treeDistance=treeDistances[i]; terrains[i].treeBillboardDistance=billboardDistances[i]; }
                foreach(var lod in lods) if(lod!=null) lod.ForceLOD(-1);
                for(int i=0;i<lights.Length;i++) if(lights[i]!=null) lights[i].enabled=enabled[i];
                Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(sun);
                rt.Release(); Object.DestroyImmediate(rt); if(pixels!=null) Object.DestroyImmediate(pixels);
                if(opened) EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
