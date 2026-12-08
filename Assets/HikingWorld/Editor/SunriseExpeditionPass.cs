using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HikingWorld.Editor
{
    public static class SunriseExpeditionPass
    {
        const string RootName = "Sunrise expedition additions";
        static MountainPlayer player;
        static HikingExpedition expedition;
        static Transform root;
        static Material wood;
        static Vector3 Ground(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 50, Vector3.down, out var hit, 100, 1 << 8,
                                QueryTriggerInteraction.Ignore))
                position.y = hit.point.y;
            return position;
        }
        static Transform Landmark(string name) => player.landmarks.First(t => t.name == name);
        [MenuItem("Tools/Arunika/Art/30 Sunrise expedition and night camps")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "PGNew")
                throw new InvalidOperationException("Open PGNew in Edit Mode.");
            if (GameObject.Find(RootName) != null)
                throw new InvalidOperationException("Sunrise pass already authored.");
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var clock = player.GetComponent<HikingClock>();
            clock.startHour = 23;
            clock.advanceTime = true;
            clock.gameMinutesPerRealMinute = 12;
            expedition = player.GetComponent<HikingExpedition>() ?? player.gameObject.AddComponent<HikingExpedition>();
            expedition.sunriseViewpoint = Landmark("Sunrise Spur");
            expedition.summit = Landmark("Summit");
            if (player.GetComponent<HikingVitals>() == null)
                player.gameObject.AddComponent<HikingVitals>();
            root = new GameObject(RootName).transform;
            root.SetParent(GameObject.Find("INTERACTABLES").transform);
            wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/HikingWorld/Materials/Arunika fallen wood.mat");
            if (wood == null)
                wood = GameObject.Find("Equipment table").GetComponent<Renderer>().sharedMaterial;
            var items = UnityEngine.Object.FindObjectsByType<HikingInteractable>(FindObjectsSortMode.None);
            var flashlight = items.First(i => i.description == "Flashlight");
            var lantern = items.First(i => i.description == "Lantern");
            var bottle = items.First(i => i.description == "Water bottle");
            foreach (string camp in new[] { "Basecamp", "Pos1", "Pos2", "Pos3", "Forest Shelter", "East Camp",
                                            "Savanna Camp", "Sunrise Spur" })
            {
                Vector3 position = Ground(Landmark(camp).position + new Vector3(3.5f, 0, 2));
                var table = Box(camp + " torch shelf", position + Vector3.up * .75f, new Vector3(1.3f, .12f, .7f));
                Box(camp + " shelf support", position + Vector3.up * .36f, new Vector3(.15f, .72f, .35f));
                var torch = UnityEngine.Object.Instantiate(flashlight.gameObject, root);
                torch.name = camp + " spare torch";
                torch.transform.position = table.transform.position + new Vector3(0, .18f, 0);
                torch.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                torch.GetComponent<HikingInteractable>().lamp.shadows = LightShadows.None;
                Sign(camp + " overnight rest", position + new Vector3(1, 0, .1f), "CAMP REST\nRest until 04:45 WIB",
                     ExpeditionTask.Kind.Rest);
                var fixedLamp = UnityEngine.Object.Instantiate(lantern.gameObject, root);
                fixedLamp.name = camp + " night lantern";
                fixedLamp.transform.position = Ground(position + new Vector3(-1, 0, 1)) + Vector3.up * 1.5f;
                var item = fixedLamp.GetComponent<HikingInteractable>();
                var light = item.lamp;
                UnityEngine.Object.DestroyImmediate(item);
                UnityEngine.Object.DestroyImmediate(fixedLamp.GetComponent<XRGrabInteractable>());
                UnityEngine.Object.DestroyImmediate(fixedLamp.GetComponent<Rigidbody>());
                light.enabled = false;
                light.range = 9;
                light.intensity = 2;
                light.shadows = LightShadows.None;
                var night = fixedLamp.AddComponent<TrailNightLight>();
                night.lamp = light;
                night.player = player;
                night.clock = clock;
                Box(camp + " lantern post", fixedLamp.transform.position - Vector3.up * .75f,
                    new Vector3(.09f, 1.5f, .09f));
            }
            Sign("Sunrise waiting point", Ground(Landmark("Sunrise Spur").position + new Vector3(-3, 0, 0)),
                 "SUNRISE SPUR\nWait until 05:45 · then face east", ExpeditionTask.Kind.Dawn);
            for (int i = 0; i < 5; i++)
            {
                string place = new[] { "Basecamp", "Pos1", "Lakeside Camp", "East Camp", "Forest Shelter" }[i];
                var litter = UnityEngine.Object.Instantiate(bottle.gameObject, root);
                litter.name = "Pack-out bottle at " + place;
                var held = litter.GetComponent<HikingInteractable>();
                UnityEngine.Object.DestroyImmediate(held);
                UnityEngine.Object.DestroyImmediate(litter.GetComponent<XRGrabInteractable>());
                UnityEngine.Object.DestroyImmediate(litter.GetComponent<Rigidbody>());
                litter.transform.position =
                    Ground(Landmark(place).position + new Vector3(2, 0, -2)) + Vector3.up * .16f;
                litter.transform.rotation = Quaternion.Euler(0, i * 57, 80);
                AddTask(litter, ExpeditionTask.Kind.Litter, "Leave no trace", "Pack out discarded bottle");
            }
            Sign("West bridge survey", Ground(new Vector3(305, 183.22f, 560) + new Vector3(1.8f, 0, 0)),
                 "TELAGA ARUNIKA\nInspect east bridge anchorage", ExpeditionTask.Kind.Bridge);
            Sign("East bridge survey", Ground(new Vector3(272.19f, 189.7f, 591.88f) + new Vector3(-1.8f, 0, 0)),
                 "TELAGA ARUNIKA\nInspect west bridge anchorage", ExpeditionTask.Kind.Bridge);
            var checkpoint = UnityEngine.Object.FindObjectsByType<NatureInteraction>(FindObjectsSortMode.None)
                                 .FirstOrDefault(n => n.activity == NatureInteraction.Activity.CaveCheckpoint);
            if (checkpoint != null)
                AddTask(checkpoint.gameObject, ExpeditionTask.Kind.Cave, "Gua Embun shelter", "Record cave field note");
            else
                Sign("Cave field note", Ground(Landmark("Gua Embun").position + new Vector3(1, 0, 3)),
                     "GUA EMBUN\nRecord cave field note", ExpeditionTask.Kind.Cave);
            var animals = UnityEngine.Object.FindObjectsByType<AnimalCompanion>(FindObjectsInactive.Include,
                                                                                FindObjectsSortMode.None);
            foreach (var animal in animals)
            {
                AddTask(animal.gameObject, ExpeditionTask.Kind.Wildlife, animal.animalName,
                        "Greet and record wildlife");
            }
            EditorUtility.SetDirty(clock);
            EditorUtility.SetDirty(expedition);
            EditorUtility.SetDirty(player);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            File.WriteAllText(
                "Assets/HikingWorld/Reports/SunriseAuthoring.txt",
                DateTime.Now.ToString("s") +
                    $"\nStart 23:00 WIB (11 PM), 12x time, sunrise then summit\n8 spare torches, 8 culled night lanterns, 9 camp/wait signs\n5 pack-out bottles, 2 bridge surveys, cave note, {animals.Length} wildlife observation targets\n");
        }
        static GameObject Box(string name, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = wood;
            return go;
        }
        static void Sign(string name, Vector3 position, string label, ExpeditionTask.Kind kind)
        {
            Box(name + " post", position + Vector3.up * .6f, new Vector3(.1f, 1.2f, .1f));
            var board = Box(name, position + Vector3.up * 1.25f, new Vector3(1.4f, .52f, .08f));
            AddTask(board, kind, label.Replace('\n', ' '),
                    kind == ExpeditionTask.Kind.Rest   ? "Rest until 04:45"
                    : kind == ExpeditionTask.Kind.Dawn ? "Wait until 05:45"
                                                       : "Record field note");
            var text = new GameObject("Sign lettering", typeof(TextMesh)).GetComponent<TextMesh>();
            text.transform.SetParent(root);
            text.transform.position = board.transform.position + new Vector3(0, 0, -.05f);
            text.transform.rotation = Quaternion.Euler(0, 180, 0);
            text.text = label;
            text.fontSize = 48;
            text.characterSize = .025f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.95f, .90f, .73f);
        }
        static void AddTask(GameObject go, ExpeditionTask.Kind kind, string title, string hint)
        {
            var action = go.GetComponent<HikingAction>() ?? go.AddComponent<HikingAction>();
            action.title = title;
            action.hint = hint;
            var task = go.GetComponent<ExpeditionTask>() ?? go.AddComponent<ExpeditionTask>();
            task.kind = kind;
            task.expedition = expedition;
        }
    }
}
