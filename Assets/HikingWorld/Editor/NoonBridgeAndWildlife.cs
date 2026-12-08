using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        static GameObject Box(string name, Vector3 p, Vector3 size, Material material, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.layer = 8;
            return go;
        }
        static void Teleportable(GameObject go)
        {
            var area = go.AddComponent<TeleportationArea>();
            area.interactionLayers = 1 << 31;
        }
        [MenuItem("Tools/Arunika/Art/22 Canopy bridge and wildlife habitats")]
        public static void BridgeAndWildlife()
        {
            Initialize();
            if (root.Find("Canopy bridge") != null)
                throw new InvalidOperationException("Bridge stage already applied.");
            IndexRoutes();
            var bridge = Group("Canopy bridge", root);
            var timber = Material("Noon bridge cedar", "Universal Render Pipeline/Lit", new Color(.36f, .24f, .13f));
            timber.SetFloat("_Smoothness", .18f);
            timber.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                                              "Assets/Holotna/Mountain/Textures/Bridge01_ALB.png"));
            var stone = Material("Noon bridge abutment", "Universal Render Pipeline/Lit", new Color(.28f, .30f, .25f));
            // Choose a connected trail section with a real hollow beneath, near the centre of the hiking progression.
            Vector3 start = Vector3.zero, end = Vector3.zero;
            float best = float.MinValue;
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.Contains("erosion"))
                    continue;
                var vertices = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < vertices.Length; i += 60)
                {
                    var a = f.transform.TransformPoint((vertices[i] + vertices[i + 5]) * .5f);
                    if (a.z < 340 || a.z > 760)
                        continue;
                    for (int j = i + 120; j + 5 < vertices.Length && j < i + 1200; j += 60)
                    {
                        var b = f.transform.TransformPoint((vertices[j] + vertices[j + 5]) * .5f);
                        float span = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                        if (span < 28 || span > 48 || Mathf.Abs(b.y - a.y) > span * .16f)
                            continue;
                        float minGap = 1000, sumGap = 0;
                        for (int s = 1; s < 10; s++)
                        {
                            var p = Vector3.Lerp(a, b, s / 10f);
                            float gap = p.y - Ground(p).y;
                            minGap = Mathf.Min(minGap, gap);
                            sumGap += gap;
                        }
                        float score = sumGap / 9 - Mathf.Abs(a.z - 530) * .005f;
                        if (minGap < -.25f || score <= best)
                            continue;
                        best = score;
                        start = a;
                        end = b;
                    }
                }
            }
            if (best == float.MinValue)
                throw new InvalidOperationException("No clear bridge corridor found; no bridge authored.");
            start += Vector3.up * .12f;
            end += Vector3.up * .12f;
            var direction = (end - start).normalized;
            var right = Vector3.Cross(Vector3.up, direction).normalized;
            float length = Vector3.Distance(start, end);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holotna/Mountain/Prefabs/Bridge01.prefab");
            int modules = Mathf.CeilToInt(length / 8);
            float moduleLength = length / modules;
            for (int i = 0; i < modules; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "Canopy footbridge bay " + (i + 1);
                go.transform.SetParent(bridge, false);
                go.transform.rotation = Quaternion.LookRotation(direction);
                go.transform.localScale = new Vector3(1.12f, 1, moduleLength / 9.06f);
                go.transform.position = Vector3.Lerp(start, end, (i + .5f) / modules);
                foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = timber;
                foreach (var collider in go.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(collider);
                var deck = Box("Canopy footbridge walkable deck " + i, go.transform.position - Vector3.up * .1f,
                               new Vector3(2.25f, .2f, moduleLength + .05f), timber, bridge);
                deck.transform.rotation = Quaternion.LookRotation(direction);
                Teleportable(deck);
                for (int side = -1; side <= 1; side += 2)
                {
                    var rail = Box("Canopy footbridge continuous handrail",
                                   go.transform.position + right * side * 1.18f + Vector3.up * .95f,
                                   new Vector3(.10f, .12f, moduleLength + .05f), timber, bridge);
                    rail.transform.rotation = Quaternion.LookRotation(direction);
                    var guard = rail.AddComponent<BoxCollider>();
                    guard.center = new Vector3(0, -3.5f, 0);
                    guard.size = new Vector3(1, 8, 1);
                }
            }
            foreach (var p in new[] { start, end })
            {
                var g = Ground(p);
                Stone("Embedded bridge abutment", g - Vector3.up * .45f,
                      new Vector3(3.8f, Mathf.Max(.6f, p.y - g.y + .35f), 2.8f), bridge, stone);
                var marker = Group("Jembatan Kanopi", bridge);
                marker.position = p + right * 2 + Vector3.up * 1.5f;
                var label = marker.gameObject.AddComponent<TextMesh>();
                label.text = "JEMBATAN KANOPI\n" + Mathf.RoundToInt(length) + " m · FOREST CROSSING";
                label.fontSize = 42;
                label.characterSize = .055f;
                label.anchor = TextAnchor.MiddleCenter;
                label.color = new Color(.96f, .87f, .61f);
                marker.rotation = Quaternion.LookRotation(-direction);
            }
            var destination =
                Group("Canopy Bridge", GameObject.Find("LANDMARKS") != null ? GameObject.Find("LANDMARKS").transform
                                                                            : player.landmarks[0].parent);
            destination.position = start + Vector3.up * .18f;
            player.landmarks = player.landmarks.Concat(new[] { destination }).ToArray();
            EditorUtility.SetDirty(player);
            // Remove instanced foliage inside the walking/handrail envelope, keeping adjacent forest density.
            int cleared = 0;
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                var source = region.batches.FirstOrDefault(b => b.level == 0);
                if (source == null)
                    continue;
                var matrices = source.matrices
                                   .Where(m =>
                                          {
                                              Vector3 p = m.GetColumn(3);
                                              float t = Mathf.Clamp01(Vector3.Dot(p - start, direction) / length);
                                              var q = Vector3.Lerp(start, end, t);
                                              return new Vector2(p.x - q.x, p.z - q.z).magnitude >
                                                     (region.groundCover ? 1.8f : 4.5f);
                                          })
                                   .ToArray();
                if (matrices.Length == source.matrices.Length)
                    continue;
                cleared += source.matrices.Length - matrices.Length;
                foreach (var batch in region.batches)
                    batch.matrices = matrices.ToArray();
                EditorUtility.SetDirty(region);
            }
            var wildlife = Group("Noon wildlife habitats", root);
            var templates = Object.FindObjectsByType<WildlifeAgent>()
                                .Where(a => a.GetComponent<AnimalCompanion>() != null)
                                .ToArray();
            int animals = 0;
            foreach (string place in new[] { "Pos1", "Pos2", "FireRegion", "Pos3", "Grassland", "Forest Shelter",
                                             "Telaga Rimba", "Telaga Pakis" })
            {
                var landmark = player.landmarks.First(t => t.name == place);
                var habitat = Group(place + " wildlife habitat", wildlife);
                var residents = new List<GameObject>();
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = landmark.position;
                    bool found = false;
                    for (int attempt = 0; attempt < 40; attempt++)
                    {
                        float angle = Rand(0, Mathf.PI * 2), radius = Rand(12, 33);
                        p = Ground(landmark.position +
                                   new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius));
                        if (RouteDistance(p) < 3 ||
                            Physics.CheckSphere(p + Vector3.up * .65f, .65f, ~(1 << 8), QueryTriggerInteraction.Ignore))
                            continue;
                        if (!Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 4, 1 << 8) ||
                            hit.normal.y < .9f)
                            continue;
                        // Exclude visible water basins using surface bounds.
                        if (GameObject.Find("WORLD/Water")
                                .GetComponentsInChildren<MeshRenderer>()
                                .Any(r => r.sharedMaterial != null &&
                                          r.sharedMaterial.shader.name == "Arunika/Alpine Water" &&
                                          r.bounds.Contains(new Vector3(p.x, r.bounds.center.y, p.z))))
                            continue;
                        found = true;
                        break;
                    }
                    if (!found)
                        continue;
                    var template = templates[animals % templates.Length];
                    var animal = Object.Instantiate(template.gameObject, habitat);
                    animal.name = template.name + " habitat " + (animals + 1);
                    animal.transform.position = p + Vector3.up * template.groundOffset;
                    animal.GetComponent<WildlifeAgent>().wanderRadius = 9;
                    animal.GetComponent<WildlifeAgent>().player = player;
                    animal.GetComponent<AnimalCompanion>().animalName += " · " + place;
                    residents.Add(animal);
                    animals++;
                }
                var controller = habitat.gameObject.AddComponent<WildlifeHabitat>();
                controller.player = player;
                controller.residents = residents.ToArray();
            }
            report.Add(
                $"Canopy bridge: {length:F1}m, {modules} bays, start={start}, end={end}, mean hollow {best:F1}m; {cleared} foliage instances cleared; walkable collision and XR teleport decks.");
            report.Add($"Added {animals} pettable animated animals in 8 proximity-activated habitats.");
            Save("Bridge and wildlife");
        }
    }
}
