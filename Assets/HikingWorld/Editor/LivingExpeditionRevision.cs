using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        const string LivingRoot = "Living expedition 39";
        [MenuItem("Tools/Arunika/Art/39 Living camps and Senter")]
        public static void LivingCamps()
        {
            Initialize();
            IndexRoutes();
            if (root.Find(LivingRoot) != null)
                throw new InvalidOperationException("Living camps already authored.");
            var group = Group(LivingRoot, root);
            BuildSenter(group);
            AddLivingAnimals(group);
            VaryForest(group);
            player.GetComponent<HikingClock>().moonIntensity = .28f;
            EditorUtility.SetDirty(player.GetComponent<HikingClock>());
            Save("Living camps 39");
        }
        static void BuildSenter(Transform group)
        {
            if (player.GetComponent<HikingHotbar>() == null)
                player.gameObject.AddComponent<HikingHotbar>();
            var holder = Group("Senter · equipment table", GameObject.Find("INTERACTABLES").transform);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FBX/Senter.glb");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(holder, false);
            model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            // Slightly larger than the initial 34 cm pass: visible on the table and comfortable to grab in XR.
            model.transform.localScale = Vector3.one * .092f;
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            model.transform.position -= bounds.center;
            foreach (var c in model.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            holder.position = new Vector3(-43.65f, 10.975f, -96.22f);
            var collider = holder.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(.30f, .30f, .56f);
            var body = holder.gameObject.AddComponent<Rigidbody>();
            body.mass = .25f;
            body.isKinematic = true;
            holder.gameObject.AddComponent<XRGrabInteractable>();
            var item = holder.gameObject.AddComponent<HikingInteractable>();
            item.description = "Senter";
            item.hotbarItem = true;
            var beam = Group("Senter focused beam", holder);
            beam.localPosition = new Vector3(0, 0, .30f);
            var light = beam.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 32;
            light.spotAngle = 54;
            light.innerSpotAngle = 25;
            light.intensity = 7;
            light.color = new Color(1, .94f, .80f);
            light.shadows = LightShadows.None;
            light.enabled = false;
            item.lamp = light;
            var label = Group("Senter table instructions", group);
            label.position = new Vector3(-43.65f, 11.30f, -96.20f);
            label.rotation = Quaternion.Euler(0, 180, 0);
            var text = label.gameObject.AddComponent<TextMesh>();
            text.text = "";
            text.fontSize = 1;
            text.characterSize = .001f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(.98f, .87f, .6f);
            report.Add("Senter.glb normalized to 34 cm on the equipment table; shared pickup/hotbar/on-off/place " +
                       "commands, 32m shadow-free beam.");
        }
        static void AddLivingAnimals(Transform group)
        {
            var water = LakeFilters().Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            var occupied = new List<Vector3>();
            var species = new[] { "Chicken", "Dog", "Kitty", "Horse", "Deer" };
            var places = new[] { "Basecamp",  "Lakeside Camp", "Pos1",         "Forest Shelter", "Dry Camp",
                                 "East Camp", "Savanna Camp",  "Telaga Rimba", "Telaga Pakis" };
            int total = 0;
            for (int site = 0; site < places.Length; site++)
            {
                var location = player.landmarks.First(l => l.name == places[site]);
                var habitat = Group(places[site] + " mixed animal group", group);
                var residents = new List<GameObject>();
                foreach (string kind in species)
                {
                    int count = kind == "Chicken" ? (site < 2 ? 5 : 2)
                                : kind == "Deer"  ? (site > 1 ? 3 : 1)
                                : kind == "Horse" ? (site < 3 || site == 6 ? 2 : 0)
                                                  : (site < 7 ? 2 : 0);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 p = Vector3.zero;
                        bool found = false;
                        for (int attempt = 0; attempt < 100; attempt++)
                        {
                            float angle = Rand(0, Mathf.PI * 2),
                                  radius = Rand(kind == "Deer" ? 10 : 4, kind == "Horse" ? 19 : 15);
                            p = Ground(location.position +
                                       new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius));
                            if (RouteDistance(p) < 2.6f || occupied.Any(q => Vector3.Distance(p, q) < 2.2f))
                                continue;
                            if (water.Any(b => b.Contains(new Vector3(p.x, b.center.y, p.z))))
                                continue;
                            if (!Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 4, 1 << 8) ||
                                hit.normal.y < .93f)
                                continue;
                            if (Physics.CheckSphere(p + Vector3.up * (kind == "Horse" ? 1.15f : .7f),
                                                    kind == "Horse" ? .75f : .4f, ~0, QueryTriggerInteraction.Ignore))
                                continue;
                            found = true;
                            break;
                        }
                        if (!found)
                            continue;
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/" +
                                                                               kind + "_001.prefab");
                        var animal = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                        animal.name = kind + " · " + places[site] + " " + (i + 1);
                        animal.transform.SetParent(habitat, false);
                        foreach (var behaviour in animal.GetComponentsInChildren<MonoBehaviour>(true))
                            if (behaviour.GetType().Namespace == "ithappy.Animals_FREE")
                                behaviour.enabled = false;
                        animal.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Rand(0, 360), 0));
                        animal.transform.localScale *= Rand(.85f, 1.12f);
                        var rs = animal.GetComponentsInChildren<Renderer>();
                        var bounds = rs[0].bounds;
                        foreach (var r in rs)
                            bounds.Encapsulate(r.bounds);
                        float offset = p.y - bounds.min.y;
                        animal.transform.position += Vector3.up * offset;
                        foreach (var c in animal.GetComponentsInChildren<Collider>())
                            Object.DestroyImmediate(c);
                        var box = animal.AddComponent<BoxCollider>();
                        box.center = animal.transform.InverseTransformPoint(bounds.center + Vector3.up * offset);
                        box.size =
                            new Vector3(bounds.size.x, bounds.size.y, bounds.size.z) / animal.transform.lossyScale.x;
                        var agent = animal.AddComponent<WildlifeAgent>();
                        agent.player = player;
                        agent.animator = animal.GetComponentInChildren<Animator>();
                        agent.groundOffset = offset;
                        agent.wanderRadius = kind == "Deer" ? 8 : 4;
                        agent.walkSpeed = kind == "Chicken" || kind == "Kitty" ? .4f : .7f;
                        var action = animal.AddComponent<HikingAction>();
                        action.title = kind;
                        action.hint = "greet & record";
                        action.cooldown = 1;
                        var companion = animal.AddComponent<AnimalCompanion>();
                        companion.animalName = (kind == "Kitty"     ? "Kucing"
                                                : kind == "Dog"     ? "Anjing"
                                                : kind == "Horse"   ? "Kuda"
                                                : kind == "Chicken" ? "Ayam"
                                                                    : "Rusa") +
                                               " · " + places[site];
                        companion.wildlife = agent;
                        var label = Group("Companion name", animal.transform);
                        label.position = bounds.center + Vector3.up * (offset + bounds.extents.y + .25f);
                        companion.label = label.gameObject.AddComponent<TextMesh>();
                        companion.label.fontSize = 40;
                        companion.label.characterSize = .022f;
                        companion.label.anchor = TextAnchor.MiddleCenter;
                        companion.label.alignment = TextAlignment.Center;
                        var task = animal.AddComponent<ExpeditionTask>();
                        task.kind = ExpeditionTask.Kind.Wildlife;
                        task.expedition = player.GetComponent<HikingExpedition>();
                        residents.Add(animal);
                        occupied.Add(p);
                        total++;
                    }
                }
                var controller = habitat.gameObject.AddComponent<WildlifeHabitat>();
                controller.player = player;
                controller.residents = residents.ToArray();
                controller.activationDistance = 85;
                report.Add(
                    places[site] + " new animals: " +
                    string.Join(", ",
                                residents.GroupBy(a => a.name.Split(' ')[0]).Select(g => g.Key + " " + g.Count())));
            }
            report.Add("Added " + total + " animated, pettable, journal-recorded animals with habitat culling.");
        }
        [MenuItem("Tools/Arunika/Art/41 Camp horses")]
        public static void CampHorses()
        {
            Initialize();
            IndexRoutes();
            var parent = root.Find(LivingRoot);
            if (parent == null || parent.Find("Camp horses") != null)
                throw new InvalidOperationException("Stage 39 required, once only.");
            var group = Group("Camp horses", parent);
            int count = 0;
            foreach (string place in new[] { "Basecamp", "Lakeside Camp", "Pos1", "Savanna Camp" })
            {
                var marker = player.landmarks.First(l => l.name == place);
                var residents = new List<GameObject>();
                var habitat = Group(place + " horses", group);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = default;
                    bool found = false;
                    for (int attempt = 0; attempt < 150; attempt++)
                    {
                        float a = Rand(0, Mathf.PI * 2), r = Rand(7, 23);
                        p = Ground(marker.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                        if (RouteDistance(p) < 3.5f ||
                            residents.Any(o => Vector3.Distance(o.transform.position, p) < 3))
                            continue;
                        if (!Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 4, 1 << 8) ||
                            hit.normal.y < .93f)
                            continue;
                        if (Physics.CheckSphere(p + Vector3.up * 1.15f, .75f, ~0, QueryTriggerInteraction.Ignore))
                            continue;
                        found = true;
                        break;
                    }
                    if (!found)
                        continue;
                    var horse = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/ithappy/Animals_FREE/Prefabs/Horse_001.prefab"));
                    horse.name = "Horse · " + place + " " + (i + 1);
                    horse.transform.SetParent(habitat, false);
                    horse.transform.SetPositionAndRotation(p + Vector3.up * .06f, Quaternion.Euler(0, Rand(0, 360), 0));
                    foreach (var b in horse.GetComponentsInChildren<MonoBehaviour>())
                        if (b.GetType().Namespace == "ithappy.Animals_FREE")
                            b.enabled = false;
                    var box = horse.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, .8f, .1f);
                    box.size = new Vector3(.6f, 1.65f, 2.4f);
                    var agent = horse.AddComponent<WildlifeAgent>();
                    agent.player = player;
                    agent.animator = horse.GetComponentInChildren<Animator>();
                    agent.groundOffset = .06f;
                    agent.wanderRadius = 4;
                    agent.walkSpeed = .7f;
                    var action = horse.AddComponent<HikingAction>();
                    action.title = "Kuda · camp horse";
                    action.hint = "greet & record";
                    var companion = horse.AddComponent<AnimalCompanion>();
                    companion.animalName = "Kuda · " + place;
                    companion.wildlife = agent;
                    var label = Group("Horse name", horse.transform);
                    label.localPosition = new Vector3(0, 2, 0);
                    companion.label = label.gameObject.AddComponent<TextMesh>();
                    companion.label.fontSize = 40;
                    companion.label.characterSize = .025f;
                    companion.label.anchor = TextAnchor.MiddleCenter;
                    var task = horse.AddComponent<ExpeditionTask>();
                    task.kind = ExpeditionTask.Kind.Wildlife;
                    task.expedition = player.GetComponent<HikingExpedition>();
                    residents.Add(horse);
                    count++;
                }
                var c = habitat.gameObject.AddComponent<WildlifeHabitat>();
                c.player = player;
                c.residents = residents.ToArray();
                c.activationDistance = 85;
            }
            report.Add("Added " + count + " animated camp horses after correcting ground-clearance sampling.");
            Save("Camp horses 41");
        }
        static void VaryForest(Transform group)
        {
            int varied = 0, giants = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.groundCover || !region.name.StartsWith("Dense canopy") || region.batches.Length == 0)
                    continue;
                var matrices = region.batches[0].matrices.ToArray();
                for (int i = 0; i < matrices.Length; i++)
                {
                    Vector3 p = matrices[i].GetColumn(3);
                    float roll = Rand(0, 1);
                    float factor = roll < .16f                           ? Rand(.58f, .78f)
                                   : roll > .91f && RouteDistance(p) > 8 ? Rand(1.25f, 1.55f)
                                                                         : Rand(.90f, 1.12f);
                    if (factor > 1.24f)
                        giants++;
                    matrices[i] =
                        matrices[i] * Matrix4x4.Scale(new Vector3(factor * Rand(.92f, 1.07f), factor, factor));
                    varied++;
                }
                foreach (var b in region.batches)
                    b.matrices = matrices;
                var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.one);
                foreach (var m in matrices)
                    bounds.Encapsulate((Vector3)m.GetColumn(3));
                bounds.Expand(new Vector3(30, 95, 30));
                region.worldBounds = bounds;
                EditorUtility.SetDirty(region);
            }
            // Broadleaf silhouettes mix into the spruce forest around accessible landmarks.
            var broadleaf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holotna/Mountain/Prefabs/Tree01A.prefab");
            var filters = broadleaf.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray();
            var sourceMats = filters[0].GetComponent<Renderer>().sharedMaterials;
            var mats = new Material[sourceMats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Object.Instantiate(sourceMats[i]);
                mats[i].name = "Living broadleaf " + i;
                mats[i].enableInstancing = true;
                AssetDatabase.CreateAsset(mats[i], Folder + "/Materials/" + mats[i].name + ".mat");
            }
            var waters = LakeFilters().Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            int added = 0;
            foreach (var landmark in player.landmarks.Where(l => l.position.y < 300 && !l.name.Contains("Gua")))
            {
                var matrices = new List<Matrix4x4>();
                for (int i = 0; i < 55; i++)
                {
                    float a = Rand(0, Mathf.PI * 2), r = Rand(15, 58);
                    var p = Ground(landmark.position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                    if (DenseExcluded(p, 5, waters))
                        continue;
                    float s = Rand(1.1f, 2.7f);
                    matrices.Add(
                        Matrix4x4.TRS(p - Vector3.up * .12f, Quaternion.Euler(0, Rand(0, 360), 0), Vector3.one * s));
                }
                if (matrices.Count == 0)
                    continue;
                var cell =
                    Group(landmark.name + " broadleaf grove", group).gameObject.AddComponent<RegionalVegetation>();
                cell.drawDistance = 230;
                cell.lodDistances = new Vector2(22, 65);
                cell.worldBounds = new Bounds(landmark.position + Vector3.up * 12, new Vector3(160, 110, 160));
                cell.batches = Enumerable.Range(0, 3)
                                   .Select(i => new RegionalVegetation.DrawBatch {
                                       mesh = filters[Mathf.Min(i, filters.Length - 1)].sharedMesh, materials = mats,
                                       matrices = matrices.ToArray(), level = i
                                   })
                                   .ToArray();
                added += matrices.Count;
            }
            report.Add(
                $"Varied {varied} spruce scales including {giants} larger mature trees; added {added} broadleaf trees with three LODs around camps/lakes/trails.");
        }
        [MenuItem("Tools/Arunika/Testing/Inspect living expedition sources")]
        public static void InspectLivingSources()
        {
            Initialize();
            var lines = new List<string>();
            foreach (string path in new[] { "Assets/FBX/Senter.glb",
                                            "Assets/ithappy/Animals_FREE/Prefabs/Kitty_001.prefab",
                                            "Assets/ithappy/Animals_FREE/Prefabs/Dog_001.prefab",
                                            "Assets/ithappy/Animals_FREE/Prefabs/Horse_001.prefab",
                                            "Assets/Holotna/Mountain/Prefabs/Tree01A.prefab",
                                            "Assets/Holotna/Mountain/Prefabs/Tree01B.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                lines.Add("SOURCE " + path + " exists=" + (prefab != null));
                if (prefab == null)
                    continue;
                foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                    lines.Add(
                        $"  {r.name} bounds={r.bounds} materials={string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name + "/" + m.shader.name : "null"))}");
                foreach (var a in prefab.GetComponentsInChildren<Animator>(true))
                    lines.Add("  Animator " + a.runtimeAnimatorController);
            }
            foreach (var group in Object
                         .FindObjectsByType<WildlifeAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .GroupBy(a => a.name.Split(' ')[0]))
                lines.Add("ANIMALS " + group.Key + " " + group.Count());
            foreach (var item in Object.FindObjectsByType<HikingInteractable>())
                if (Vector3.Distance(item.transform.position, player.landmarks[0].position) < 40)
                    lines.Add($"GEAR {item.name} {item.description} at {item.transform.position}");
            foreach (var r in Object.FindObjectsByType<Renderer>())
                if (r.name.IndexOf("table", StringComparison.OrdinalIgnoreCase) >= 0)
                    lines.Add($"TABLE {r.name} pos={r.transform.position} bounds={r.bounds}");
            foreach (var l in player.landmarks)
                lines.Add($"LANDMARK {l.name} {l.position}");
            File.WriteAllLines(Folder + "/Reports/LivingSources.txt", lines);
        }
    }
}
