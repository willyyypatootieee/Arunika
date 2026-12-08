using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class AscentResidents
    {
        [MenuItem("Tools/Arunika/World/Save ascent gameplay scene")]
        static void SaveGameplay()
        {
            var player=Object.FindAnyObjectByType<MountainPlayer>();
            if(player==null || EditorApplication.isPlaying) throw new System.InvalidOperationException("Gameplay Edit Mode required.");
            EditorSceneManager.SaveScene(player.gameObject.scene);
        }
        [MenuItem("Tools/Arunika/World/Add ascent residents")]
        static void Add()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
            var player=Object.FindAnyObjectByType<MountainPlayer>();
            if(player==null) throw new System.InvalidOperationException("Open the gameplay scene first.");
            var existing=GameObject.Find("Ascent residents");
            if(existing!=null)
            {
                var previous=existing.scene;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(existing,player.gameObject.scene);
                EditorSceneManager.MarkSceneDirty(previous);
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
                Debug.Log("Ascent residents assigned to gameplay scene."); return;
            }
            var animals=Object.FindObjectsByType<AnimalCompanion>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            var npc=Object.FindObjectsByType<HikingNPC>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault();
            var deer=animals.FirstOrDefault(a=>a.animalName.Contains("Rusa"));
            var dog=animals.FirstOrDefault(a=>a.animalName.Contains("Anjing"));
            var sites=player.landmarks.Where(l=>l!=null && (l.name.Contains("Pos") || l.name.Contains("Shelter") || l.name.Contains("Savanna") || l.name.Contains("Dry Camp"))).OrderBy(l=>l.position.y).ToArray();
            var root=new GameObject("Ascent residents"); Undo.RegisterCreatedObjectUndo(root,"Add ascent residents");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,player.gameObject.scene);
            int count=0;
            foreach(var site in sites)
            {
                var group=new GameObject(site.name+" trail residents"); group.transform.SetParent(root.transform);
                var residents=new List<GameObject>();
                for(int i=0;i<3;i++)
                {
                    GameObject source=i==0?(npc!=null?npc.gameObject:null):(i==1?(deer!=null?deer.gameObject:null):(dog!=null?dog.gameObject:null));
                    if(source==null) continue;
                    bool found=false; Vector3 position=default;
                    for(int attempt=0;attempt<24;attempt++)
                    {
                        float angle=(i*120+attempt*37)*Mathf.Deg2Rad;
                        Vector3 p=site.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(5+attempt*.6f);
                        if(!Physics.Raycast(p+Vector3.up*80,Vector3.down,out var hit,160,1<<8,QueryTriggerInteraction.Ignore) || hit.normal.y<.88f) continue;
                        if(Physics.CheckCapsule(hit.point+Vector3.up*.5f,hit.point+Vector3.up*1.3f,.35f,~(1<<8),QueryTriggerInteraction.Ignore)) continue;
                        position=hit.point; found=true; break;
                    }
                    if(!found) continue;
                    var clone=Object.Instantiate(source,group.transform);
                    clone.name=(i==0?"Pendaki":i==1?"Rusa":"Anjing")+" · "+site.name;
                    clone.transform.position=position;
                    clone.transform.rotation=Quaternion.Euler(0,site.eulerAngles.y+i*100,0);
                    var walker=clone.GetComponent<WildlifeAgent>();
                    if(walker!=null) { walker.player=player; clone.transform.position+=Vector3.up*walker.groundOffset; walker.wanderRadius=i==0?2:4; }
                    var hiker=clone.GetComponent<HikingNPC>();
                    if(hiker!=null) { hiker.displayName="Pendaki · "+site.name; hiker.dialogue=new[]{"Istirahat sebentar di "+site.name+". Jalur ke atas masih panjang; cek air dan senter sebelum lanjut.","Tetap ikuti penunjuk jalur. Beri ruang untuk satwa dan jangan tinggalkan sampah."}; }
                    var companion=clone.GetComponent<AnimalCompanion>(); if(companion!=null) companion.animalName=clone.name;
                    residents.Add(clone); count++;
                }
                var habitat=group.AddComponent<WildlifeHabitat>(); habitat.player=player; habitat.residents=residents.ToArray(); habitat.activationDistance=85;
            }
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            Debug.Log("ASCENT RESIDENTS added "+count+" NPC/animals at "+sites.Length+" ascent sites; scene marked dirty, not saved.");
        }
    }
}
