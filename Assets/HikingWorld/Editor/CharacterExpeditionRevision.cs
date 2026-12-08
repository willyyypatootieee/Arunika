using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        const string Characters = "Assets/ithappy/Creative_Characters_FREE/";
        const string CharacterPrefab = "Assets/HikingWorld/Prefabs/ArunikaHiker.prefab";
        [MenuItem("Tools/Arunika/Testing/Dialogue presentation probe")]
        public static void DialogueProbe()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            var target = Object.FindAnyObjectByType<MountainPlayer>();
            if (target == null)
                throw new InvalidOperationException("Open PGNew before running the dialogue probe.");
            target.gameObject.AddComponent<DialoguePresentationProbe>();
        }
        [MenuItem("Tools/Arunika/Art/48 Repair character animation rig")]
        public static void RepairCharacterAnimation()
        {
            var prefab = PrefabUtility.LoadPrefabContents(CharacterPrefab);
            var animator = prefab.GetComponent<Animator>();
            var avatars =
                AssetDatabase.LoadAllAssetsAtPath(Characters + "Meshes/Base_Mesh.fbx").OfType<Avatar>().ToArray();
            if (avatars.Length > 0)
                animator.avatar = avatars[0];
            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var lines = new List<string> { "Avatar " + animator.avatar +
                                           " valid=" + (animator.avatar != null && animator.avatar.isValid) };
            foreach (var clip in animator.runtimeAnimatorController.animationClips.Take(2))
            {
                lines.Add("Clip " + clip.name + " human=" + clip.humanMotion);
                foreach (var binding in AnimationUtility.GetCurveBindings(clip).Take(8))
                    lines.Add(binding.path + " " + binding.propertyName);
            }
            lines.AddRange(prefab.GetComponentsInChildren<Transform>(true)
                               .Where(t => t.name == "Skeleton" || t.name == "Root")
                               .Select(t => t.name + " active=" + t.gameObject.activeInHierarchy));
            File.WriteAllLines(Folder + "/Reports/CharacterAnimation.txt", lines);
            PrefabUtility.SaveAsPrefabAsset(prefab, CharacterPrefab);
            PrefabUtility.UnloadPrefabContents(prefab);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Arunika/Testing/Character runtime probe")]
        public static void RunCharacterProbe()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            Application.runInBackground = true;
            new GameObject("Character verification").AddComponent<CharacterExpeditionProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Character touch mode")]
        public static void CharacterTouchMode()
        {
            Initialize();
            player.mode = MountainPlayer.TestingMode.Desktop;
            player.GetComponent<HikingInput>().previewTouchControls = true;
        }
        [MenuItem("Tools/Arunika/Testing/Character desktop mode")]
        public static void CharacterDesktopMode()
        {
            Initialize();
            player.mode = MountainPlayer.TestingMode.Desktop;
            player.GetComponent<HikingInput>().previewTouchControls = false;
        }
        [MenuItem("Tools/Arunika/Testing/Standalone menu XR mode")]
        public static void MenuXRMode()
        {
            Object.FindAnyObjectByType<ArunikaMainMenu>().previewXR = true;
        }
        [MenuItem("Tools/Arunika/Testing/Standalone menu desktop mode")]
        public static void MenuDesktopMode()
        {
            Object.FindAnyObjectByType<ArunikaMainMenu>().previewXR = false;
        }
        [MenuItem("Tools/Arunika/Testing/Mobile landscape viewport")]
        public static void MobileLandscapeViewport()
        {
            SetMobileViewport(1280, 720);
        }
        [MenuItem("Tools/Arunika/Testing/Mobile portrait viewport")]
        public static void MobilePortraitViewport()
        {
            SetMobileViewport(540, 960);
        }
        static void SetMobileViewport(int width, int height)
        {
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance").GetValue(null);
            var groupType = sizesType.GetProperty("currentGroupType").GetValue(sizes);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
            var sizeType = assembly.GetType("UnityEditor.GameViewSize");
            var kindType = assembly.GetType("UnityEditor.GameViewSizeType");
            var size = Activator.CreateInstance(
                sizeType,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic,
                 null, new object[] { Enum.Parse(kindType, "FixedResolution"), width, height, "Arunika mobile " + width + "x" + height },
                null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            var gameView = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            if (!SessionState.GetBool("Arunika.ViewportSaved", false))
            {
                SessionState.SetInt("Arunika.PreviousViewport",
                                    (int)gameView.GetType().GetProperty("selectedSizeIndex").GetValue(gameView));
                SessionState.SetBool("Arunika.ViewportSaved", true);
            }
            gameView.GetType().GetProperty("selectedSizeIndex").SetValue(gameView, index);
            gameView.Focus();
        }
        [MenuItem("Tools/Arunika/Testing/Restore viewport")]
        public static void RestoreViewport()
        {
            if (!SessionState.GetBool("Arunika.ViewportSaved", false))
                return;
            var view = EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
            view.GetType()
                .GetProperty("selectedSizeIndex")
                .SetValue(view, SessionState.GetInt("Arunika.PreviousViewport", 0));
            SessionState.SetBool("Arunika.ViewportSaved", false);
        }
        [MenuItem("Tools/Arunika/Testing/Standalone mobile input probe")]
        public static void MobileMenuProbe()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            Application.runInBackground = true;
            new GameObject("Mobile character verification").AddComponent<CharacterExpeditionProbe>().mobile = true;
        }
        [MenuItem("Tools/Arunika/Art/49 Compact player proportions")]
        public static void CompactPlayer()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required");
            Initialize();
            Undo.RecordObjects(new Object[] { player.controller, player.desktopCamera.transform,
                                              Object.FindAnyObjectByType<HikingPlayerAvatar>().transform },
                               "Compact player proportions");
            player.controller.height = 1.65f;
            player.controller.center = Vector3.up * .825f;
            player.controller.radius = .25f;
            var position = player.desktopCamera.transform.localPosition;
            position.y = 1.52f;
            player.desktopCamera.transform.localPosition = position;
            Object.FindAnyObjectByType<HikingPlayerAvatar>().transform.localScale = Vector3.one * .92f;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        [MenuItem("Tools/Arunika/Testing/Menu scene round trip")]
        public static void TestMenuRoundTrip()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            new GameObject("Menu round trip probe").AddComponent<MenuSceneProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Audit character expedition")]
        public static void AuditCharacterExpedition()
        {
            Initialize();
            var lines = new List<string> { DateTime.Now.ToString("s") };
            var f = Object.FindObjectsByType<MeshFilter>()
                        .Where(m => AssetDatabase.GetAssetPath(m.sharedMesh) == "Assets/FBX/Untitled.glb")
                        .ToArray();
            lines.Add((f.All(m => m.GetComponent<MeshCollider>() != null) ? "PASS " : "FAIL ") + "Untitled colliders " +
                      f.Count(m => m.GetComponent<MeshCollider>() != null) + "/" + f.Length);
            lines.Add((Object.FindObjectsByType<HikingNPC>().Length == 12 ? "PASS " : "FAIL ") + "12 NPCs");
            var style = Object.FindAnyObjectByType<HikingPlayerAvatar>().character;
            lines.Add((style.outfits.Length == 3 && style.hairstyles.Length == 3 && style.faces.Length == 3 ? "PASS "
                                                                                                            : "FAIL ") +
                      "Player 3x3x3 customization");
            lines.Add((EditorBuildSettings.scenes[0].path.EndsWith("ArunikaMainMenu.unity") ? "PASS " : "FAIL ") +
                      "Standalone main menu first in build");
            lines.Add((!player.GetComponent<HikingSettingsHUD>().showStartMenu ? "PASS " : "FAIL ") +
                      "Gameplay starts without embedded title");
            File.WriteAllLines(Folder + "/Reports/CharacterAudit.txt", lines);
        }
        [MenuItem("Tools/Arunika/Art/47 Characters collision and standalone menu")]
        public static void BuildCharacterExpedition()
        {
            Initialize();
            if (root.Find("Character expedition 47/Player Creative Character") != null)
                throw new InvalidOperationException("Character stage already applied.");
            // Preserve the currently loaded scene, including changes made outside this revision.
            if (!File.Exists("/home/willy/UnityBackups/PGNew-live-before-characters-20261004.unity"))
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),
                                             "/home/willy/UnityBackups/PGNew-live-before-characters-20261004.unity",
                                             true);
            var group = root.Find("Character expedition 47");
            if (group == null)
                group = Group("Character expedition 47", root);
            int collisionCount = 0;
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                                                                   FindObjectsSortMode.None))
            {
                if (AssetDatabase.GetAssetPath(f.sharedMesh) != "Assets/FBX/Untitled.glb" ||
                    f.GetComponent<Collider>() != null)
                    continue;
                f.gameObject.layer = 8;
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                collisionCount++;
            }
            var forest = group.GetComponent<ForestCollision>();
            if (forest == null)
                forest = group.gameObject.AddComponent<ForestCollision>();
            forest.player = player;
            FixSenterGeometry();
            Directory.CreateDirectory(Folder + "/Prefabs");
            var template = BuildHiker();
            PrefabUtility.SaveAsPrefabAsset(template, CharacterPrefab);
            Object.DestroyImmediate(template);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefab);
            var avatar = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            avatar.name = "Player Creative Character";
            avatar.transform.SetParent(group, false);
            avatar.GetComponent<HikingCharacter>().loadPlayerProfile = true;
            var follower = avatar.AddComponent<HikingPlayerAvatar>();
            follower.player = player;
            follower.character = avatar.GetComponent<HikingCharacter>();
            avatar.transform.position = player.desktopRig.transform.position;
            string[] places = { "Basecamp",      "Basecamp",       "Basecamp", "Pos1",         "Pos1",      "Pos2",
                                "Lakeside Camp", "Forest Shelter", "Pos3",     "Savanna Camp", "East Camp", "Summit" };
            string[] names = { "Pak Budi · Penjaga basecamp",
                               "Mbak Rani · Pemandu",
                               "Dimas · Pendaki",
                               "Sari · Relawan",
                               "Pak Joko · Porter",
                               "Nadia · Pendaki",
                               "Bayu · Penjaga telaga",
                               "Wulan · Peneliti",
                               "Agus · Pemandu",
                               "Lestari · Fotografer",
                               "Rizky · Pendaki",
                               "Bu Dewi · Penjaga puncak" };
            string[][] words = {
                new[] { "Selamat datang di Arunika! Ambil senter di meja sebelum berangkat.",
                        "Isi air minum dulu, ya. Jangan tinggalkan sampah di gunung." },
                new[] { "Kita mulai pukul sebelas malam. Berjalan pelan dan jaga napas.",
                        "Kalau lelah, istirahat di pos. Jangan memaksakan diri." },
                new[] { "Aku sedang bersiap mendaki. Pakaian hangat sudah siap!",
                        "Senter punya tiga tingkat terang. Pakai yang paling nyaman." },
                new[] { "Selamat sampai di Pos Satu! Jalur selanjutnya lebih menanjak.",
                        "Ada batang tumbang di jalur. Merunduk atau lompat dengan hati-hati." },
                new[] { "Permisi, saya membawa perlengkapan ke pos.",
                        "Jangan memberi makanan sembarangan pada satwa, ya." },
                new[] { "Pemandangan hutan malam indah sekali.", "Ikuti papan penunjuk agar tidak tersesat." },
                new[] { "Selamat datang di telaga. Tetap di tepian yang aman.",
                        "Airnya tenang, tetapi jangan berenang di malam hari." },
                new[] { "Aku mencatat satwa di sekitar hutan ini.", "Coba sapa kucing dan kuda di perkemahan." },
                new[] { "Dari sini kita menuju padang rumput dan punggungan.",
                        "Jangan lupa cek air dan stamina sebelum lanjut." },
                new[] { "Aku menunggu cahaya pertama di padang rumput.",
                        "Datang ke Sunrise Spur sebelum pukul enam pagi." },
                new[] { "Sebentar lagi fajar. Pastikan jalurmu tetap aman.",
                        "Hadap ke timur saat matahari mulai terbit." },
                new[] { "Selamat tiba di puncak Arunika! Bagaimana pendakianmu?",
                        "Terima kasih sudah menjaga gunung. Bawa turun semua sampahmu." }
            };
            for (int i = 0; i < places.Length; i++)
            {
                var marker = player.landmarks.First(l => l.name == places[i]);
                Vector3 p = Ground(marker.position + new Vector3(4 + i % 3 * 2.5f, 0, -3 - i % 2 * 3));
                var npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                npc.name = names[i];
                npc.transform.SetParent(group, false);
                npc.transform.position = p + Vector3.up * .02f;
                var style = npc.GetComponent<HikingCharacter>();
                style.outfit = i % 3;
                style.hairstyle = i % 3;
                style.face = i % 3;
                style.Apply();
                var c = npc.AddComponent<CapsuleCollider>();
                c.center = Vector3.up * .88f;
                c.height = 1.76f;
                c.radius = .26f;
                var walker = npc.AddComponent<WildlifeAgent>();
                walker.player = player;
                walker.animator = npc.GetComponent<Animator>();
                walker.wanderRadius = 5;
                walker.walkSpeed = .85f;
                walker.groundOffset = .02f;
                var action = npc.AddComponent<HikingAction>();
                action.title = names[i];
                action.hint = "berbicara";
                action.cooldown = .8f;
                var talk = npc.AddComponent<HikingNPC>();
                talk.displayName = names[i];
                talk.dialogue = words[i];
                var speech = Group("Percakapan", npc.transform);
                speech.localPosition = Vector3.up * 2.2f;
                talk.speech = speech.gameObject.AddComponent<TextMesh>();
                talk.speech.fontSize = 48;
                talk.speech.characterSize = .026f;
                talk.speech.anchor = TextAnchor.MiddleCenter;
                talk.speech.alignment = TextAlignment.Center;
                talk.speech.color = new Color(1, .94f, .75f);
                speech.gameObject.SetActive(false);
            }
            foreach (var agent in Object.FindObjectsByType<WildlifeAgent>(FindObjectsInactive.Include,
                                                                          FindObjectsSortMode.None))
            {
                agent.enabled = true;
                foreach (var b in agent.GetComponentsInChildren<MonoBehaviour>(true))
                    if (b.GetType().Namespace == "ithappy.Animals_FREE")
                        b.enabled = false;
                if (agent.animator != null)
                {
                    agent.animator.applyRootMotion = false;
                    agent.animator.enabled = true;
                }
                EditorUtility.SetDirty(agent);
            }
            player.GetComponent<HikingSettingsHUD>().showStartMenu = false;
            player.mode = MountainPlayer.TestingMode.Desktop;
            player.GetComponent<HikingInput>().previewTouchControls = false;
            report.Add(
                $"Untitled mesh colliders {collisionCount}; nearby tree trunk pool; 12 Indonesian-speaking walking NPCs; Creative Characters player.");
            Save("Character expedition 47");
            BuildStandaloneMenu(prefab);
        }
        static GameObject BuildHiker()
        {
            var rootObject = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "Prefabs/Base_Mesh.prefab"));
            rootObject.name = "Arunika Hiker";
            foreach (var r in rootObject.GetComponentsInChildren<Renderer>(true))
                r.gameObject.SetActive(false);
            foreach (var b in rootObject.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(b);
            foreach (var c in rootObject.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            var bones = rootObject.GetComponentsInChildren<Transform>(true)
                            .GroupBy(t => t.name)
                            .ToDictionary(g => g.Key, g => g.First());
            GameObject Part(string path, string name)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "Prefabs/" + path + ".prefab");
                var source = asset.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var go = new GameObject(name);
                go.transform.SetParent(rootObject.transform, false);
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = source.sharedMesh;
                r.sharedMaterials = source.sharedMaterials;
                r.bones = source.bones.Select(b => bones[b.name]).ToArray();
                r.rootBone = bones[source.rootBone.name];
                r.localBounds = source.localBounds;
                return go;
            }
            Part("Body/Body_010", "Body");
            Part("Pants/Pants_009", "Trail pants");
            Part("Shoes/Shoe_Sneakers_009", "Trail shoes");
            var style = rootObject.AddComponent<HikingCharacter>();
            style.outfits = new[] { Part("Outwear/Outwear_004", "Outfit 1"), Part("Outwear/Outwear_043", "Outfit 2"),
                                    Part("Outwear/Outwear_050", "Outfit 3") };
            style.hairstyles =
                new[] { Part("Hairstyle/Hairstyle_Male_001", "Hair 1"), Part("Hairstyle/Hairstyle_Male_005", "Hair 2"),
                        Part("Hairstyle Single/Hairstyle_Male_Single_006", "Hair 3") };
            style.faces =
                new[] { Part("Faces/Male_emotion_usual_001", "Face 1"), Part("Faces/Male_emotion_happy_002", "Face 2"),
                        Part("Faces/Male_emotion_angry_003", "Face 3") };
            style.Apply();
            var animator = rootObject.GetComponent<Animator>();
            if (animator == null)
                animator = rootObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                Characters + "Animations/Animation_Controllers/Character_Movement.controller");
            animator.applyRootMotion = false;
            return rootObject;
        }
        [MenuItem("Tools/Arunika/Art/Repair Senter mesh alignment")]
        public static void FixSenterGeometry()
        {
            Initialize();
            var item = Object.FindObjectsByType<HikingInteractable>().Single(i => i.hotbarItem);
            var source =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FBX/Senter.glb").GetComponentInChildren<MeshFilter>();
            var mesh = Object.Instantiate(source.sharedMesh);
            mesh.name = "Senter forward normalized";
            var vertices = mesh.vertices;
            var b = mesh.bounds;
            int axis = b.size.x > b.size.y ? 0 : 1;
            if (b.size.z > b.size[axis])
                axis = 2;
            Vector3 along = Vector3.zero;
            along[axis] = 1;
            float low = 0, high = 0;
            foreach (var v in vertices)
            {
                var d = v - b.center;
                float radial = (d - along * d[axis]).sqrMagnitude;
                if (d[axis] < -b.extents[axis] * .6f)
                    low = Mathf.Max(low, radial);
                if (d[axis] > b.extents[axis] * .6f)
                    high = Mathf.Max(high, radial);
            }
            if (low > high)
                along = -along;
            var q = Quaternion.FromToRotation(along, Vector3.forward);
            // 48 cm makes the torch visible on the table and comfortable to aim/grab in XR.
            float scale = .48f / b.size[axis];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = q * (vertices[i] - b.center) * scale;
            mesh.vertices = vertices;
            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++)
                normals[i] = q * normals[i];
            mesh.normals = normals;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Directory.CreateDirectory(Folder + "/Meshes");
            string path = Folder + "/Meshes/SenterForward.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
                AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            foreach (var r in item.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            var visual = item.transform.Find("Forward Senter visual");
            if (visual == null)
                visual = Group("Forward Senter visual", item.transform);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            var f = visual.GetComponent<MeshFilter>();
            if (f == null)
                f = visual.gameObject.AddComponent<MeshFilter>();
            f.sharedMesh = mesh;
            var renderer = visual.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = visual.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.GetComponent<Renderer>().sharedMaterials;
            renderer.enabled = true;
            item.transform.localScale = Vector3.one;
            item.transform.rotation = Quaternion.identity;
            var box = item.GetComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size + Vector3.one * .008f;
            var table = GameObject.Find("Equipment table").GetComponent<Renderer>().bounds;
            item.transform.position = new Vector3(-43.65f, table.max.y + box.size.y * .5f + .008f, -96.22f);
            item.lamp.transform.localPosition = new Vector3(0, 0, .25f);
            item.lamp.transform.localRotation = Quaternion.identity;
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
        }
        static void BuildStandaloneMenu(GameObject prefab)
        {
            string menuPath = "Assets/Scenes/ArunikaMainMenu.unity";
            if (File.Exists(menuPath))
                throw new InvalidOperationException("Menu scene already exists; preserve and edit it explicitly.");
            var gameplay = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var go = new GameObject("Standalone character menu");
            var menu = go.AddComponent<ArunikaMainMenu>();
            var preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            preview.name = "Character preview";
            preview.transform.position = new Vector3(100, 0, 0);
            preview.transform.rotation = Quaternion.Euler(0, 180, 0);
            menu.preview = preview.GetComponent<HikingCharacter>();
            var camera = new GameObject("Portrait camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.position = new Vector3(100, 1.1f, -3.1f);
            camera.transform.LookAt(new Vector3(100, .9f, 0));
            camera.fieldOfView = 38;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.10f, .18f, .16f);
            menu.previewCamera = camera;
            var view = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            view.tag = "MainCamera";
            view.transform.position = new Vector3(0, 1.65f, -4);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.015f, .025f, .025f);
            menu.menuCamera = view;
            var light = new GameObject("Portrait key", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.transform.rotation = Quaternion.Euler(35, -30, 0);
            RenderSettings.ambientLight = new Color(.55f, .60f, .57f);
            RenderSettings.fog = false;
            var xr = Object.Instantiate(player.xrRig);
            xr.name = "Menu XR rig";
            xr.transform.position = new Vector3(0, 0, -4);
            SceneManager.MoveGameObjectToScene(xr, scene);
            menu.xrRig = xr;
            xr.SetActive(false);
            foreach (var movement in xr
                         .GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(
                             true))
                movement.enabled = false;
            if (player.simulator != null)
            {
                menu.simulator = Object.Instantiate(player.simulator);
                SceneManager.MoveGameObjectToScene(menu.simulator, scene);
                menu.simulator.SetActive(false);
            }
            EditorSceneManager.SaveScene(scene, menuPath);
            var entries = EditorBuildSettings.scenes.Where(s => s.path != menuPath && s.path != gameplay.path).ToList();
            entries.Insert(0, new EditorBuildSettingsScene(gameplay.path, true));
            entries.Insert(0, new EditorBuildSettingsScene(menuPath, true));
            EditorBuildSettings.scenes = entries.ToArray();
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(gameplay);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Arunika/Testing/Inspect characters and collision sources")]
        public static void InspectCharacterSources()
        {
            Initialize();
            var lines = new List<string>();
            foreach (var path in new[] { Characters + "Prefabs/Base_Mesh.prefab",
                                         Characters + "Prefabs/Outwear/Outwear_004.prefab", "Assets/FBX/Untitled.glb",
                                         "Assets/FBX/Senter.glb" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                lines.Add("ASSET " + path);
                foreach (var t in asset.GetComponentsInChildren<Transform>(true))
                    if (t.parent == asset.transform || t.GetComponent<Renderer>() != null ||
                        t.GetComponent<Animator>() != null)
                    {
                        lines.Add(
                            $"  {t.name} active={t.gameObject.activeSelf} scale={t.localScale} rot={t.localEulerAngles}");
                        var s = t.GetComponent<SkinnedMeshRenderer>();
                        if (s != null)
                            lines.Add(
                                $"    SKIN {s.sharedMesh?.name} bones={s.bones.Length} root={s.rootBone?.name} enabled={s.enabled} bounds={s.localBounds}");
                    }
            }
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,
                                                                   FindObjectsSortMode.None))
            {
                var source = AssetDatabase.GetAssetPath(f.sharedMesh);
                if (source.StartsWith("Assets/FBX/"))
                    lines.Add(
                        $"FBX SCENE {f.name} asset={source} position={f.transform.position} scale={f.transform.lossyScale} bounds={f.GetComponent<Renderer>()?.bounds} colliders={f.GetComponents<Collider>().Length}");
            }
            foreach (var path in new[] {
                         Characters + "Animations/Animation_Controllers/Character_Movement.controller",
                         "Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Horse.controller",
                         "Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Kitty.controller",
                         "Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Chicken.controller"
                     })
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                lines.Add("CONTROLLER " + path);
                if (c == null)
                    continue;
                foreach (var p in c.parameters)
                    lines.Add($"  {p.name} {p.type} default={p.defaultFloat}");
                foreach (var s in c.layers[0].stateMachine.states)
                    lines.Add($"  state {s.state.name} motion={s.state.motion?.name}");
            }
            File.WriteAllLines(Folder + "/Reports/CharacterSources.txt", lines);
        }
    }
}
