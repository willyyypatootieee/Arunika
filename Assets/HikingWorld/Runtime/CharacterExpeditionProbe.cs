using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HikingWorld
{
    public sealed class CharacterExpeditionProbe : MonoBehaviour
    {
        public bool mobile;
        readonly List<string> lines = new List<string>();
        string path;
        void Check(bool ok, string message)
        {
            lines.Add((ok ? "PASS " : "FAIL ") + message);
            File.WriteAllLines(path, lines);
        }
        IEnumerator Start()
        {
            var menu = FindAnyObjectByType<ArunikaMainMenu>();
            string device = menu != null ? menu.previewXR ? "XR" : mobile ? "Mobile" : "Desktop" : "World";
            path = "Assets/HikingWorld/Reports/CharacterProbe" + (menu != null ? "Menu" : "") + device + ".txt";
            lines.Add(DateTime.Now.ToString("s") + " Editor simulation");
            if (menu != null)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                var profile = menu.preview;
                int outfit = profile.outfit, hair = profile.hairstyle, face = profile.face;
                foreach (string name in new[] { "Customize outfit", "Customize hair", "Customize face",
                                                "Rotate character" })
                {
                    var button = menu.MenuCanvas.GetComponentsInChildren<Button>().Single(b => b.name == name);
                    var data = new PointerEventData(EventSystem.current) {
                        position = RectTransformUtility.WorldToScreenPoint(
                            menu.previewXR ? menu.MenuCanvas.worldCamera : null, button.transform.position)
                    };
                    if (!menu.previewXR)
                    {
                        var hits = new List<RaycastResult>();
                        EventSystem.current.RaycastAll(data, hits);
                        Check(hits.Count > 0 && hits[0].gameObject == button.gameObject, name + " wins UI raycast");
                    }
                    ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
                    yield return null;
                }
                Check(profile.outfit == (outfit + 1) % 3 && profile.hairstyle == (hair + 1) % 3 &&
                          profile.face == (face + 1) % 3,
                      "Customization buttons change all three appearance choices");
                Check(profile.outfits.Count(o => o.activeSelf) == 1 &&
                          profile.hairstyles.Count(o => o.activeSelf) == 1 &&
                          profile.faces.Count(o => o.activeSelf) == 1,
                      "Exactly one variant per category visible");
                int selected = profile.outfit;
                var previous = menu.MenuCanvas.GetComponentsInChildren<Button>().Single(
                    b => b.name == "Customize outfit previous");
                previous.onClick.Invoke();
                yield return null;
                Check(profile.outfit == (selected + profile.outfits.Length - 1) % profile.outfits.Length,
                      "Previous arrow reverses outfit selection");
                var home = profile.transform.position;
                menu.Select(0, 1);
                yield return null;
                var sliding = profile.transform.position;
                yield return new WaitForSecondsRealtime(.5f);
                Check(Vector3.Distance(sliding, profile.transform.position) > .01f,
                      "Selection slide animates and settles");
                var rotation = profile.transform.rotation;
                menu.RotatePreview(60);
                yield return new WaitForSecondsRealtime(.5f);
                Check(Quaternion.Angle(rotation, profile.transform.rotation) > 40,
                      "Interactive preview rotation animates");
                int savedOutfit = PlayerPrefs.GetInt(HikingCharacter.ProfileKey + "Outfit", 0),
                    savedHair = PlayerPrefs.GetInt(HikingCharacter.ProfileKey + "Hair", 0),
                    savedFace = PlayerPrefs.GetInt(HikingCharacter.ProfileKey + "Face", 0);
                profile.Save();
                var clone = Instantiate(profile);
                clone.Load();
                Check(clone.outfit == profile.outfit && clone.hairstyle == profile.hairstyle &&
                          clone.face == profile.face,
                      "Appearance persists to a fresh character instance");
                Destroy(clone.gameObject);
                PlayerPrefs.SetInt(HikingCharacter.ProfileKey + "Outfit", savedOutfit);
                PlayerPrefs.SetInt(HikingCharacter.ProfileKey + "Hair", savedHair);
                PlayerPrefs.SetInt(HikingCharacter.ProfileKey + "Face", savedFace);
                PlayerPrefs.Save();
                Check(menu.MenuCanvas.renderMode ==
                          (menu.previewXR ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay),
                      "Standalone menu canvas uses requested device mode");
                var animator = profile.GetComponent<Animator>();
                Check(animator.avatar != null && animator.avatar.isValid &&
                          animator.GetCurrentAnimatorClipInfo(0).Length > 0,
                      "Character uses valid humanoid avatar and playing animation");
                var safe = menu.MenuCanvas.GetComponentsInChildren<RectTransform>().First(r => r.name == "Safe area");
                var sheet = menu.MenuCanvas.GetComponentsInChildren<RectTransform>().First(r => r.name ==
                                                                                                "Character menu sheet");
                var corners = new Vector3[4];
                sheet.GetWorldCorners(corners);
                Check(corners.All(c => safe.rect.Contains(safe.InverseTransformPoint(c))),
                      "Character menu fits safe area");
                if (mobile)
                {
                    Check(Screen.width == 1280 && Screen.height == 720, "Mobile landscape viewport is 1280x720");
                    var button =
                        menu.MenuCanvas.GetComponentsInChildren<Button>().Single(b => b.name == "Customize outfit");
                    var buttonRect = (RectTransform)button.transform;
                    buttonRect.GetWorldCorners(corners);
                    Check(Vector3.Distance(corners[0], corners[1]) >= 44,
                          "Mobile customization tap target at least 44 screen pixels");
                    var touch = InputSystem.AddDevice<Touchscreen>();
                    try
                    {
                        int before = profile.outfit;
                        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
                        InputSystem.QueueStateEvent(
                            touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began,
                                                    position = point });
                        yield return null;
                        yield return null;
                        InputSystem.QueueStateEvent(
                            touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended,
                                                    position = point });
                        yield return null;
                        yield return null;
                        Check(profile.outfit == (before + 1) % 3,
                              "Input System touchscreen press/release changes outfit through UI module");
                    }
                    finally
                    {
                        InputSystem.RemoveDevice(touch);
                    }
                }
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Assets/Screenshots/CharacterMenu" + device + ".png");
            }
            else
            {
                var player = FindAnyObjectByType<MountainPlayer>();
                player.GetComponent<HikingSettingsHUD>().Begin();
                var forest = FindAnyObjectByType<ForestCollision>();
                Check(forest != null && forest.IndexedTrees > 30000,
                      "Instanced tree collision indexed: " + forest.IndexedTrees);
                var tree = FindObjectsByType<RegionalVegetation>(FindObjectsSortMode.None)
                               .First(r => !r.groundCover && r.batches.Length > 0 && r.batches[0].matrices.Length > 0)
                               .batches[0]
                               .matrices[0];
                var original = player.desktopRig.transform.position;
                player.controller.enabled = false;
                player.desktopRig.transform.position = (Vector3)tree.GetColumn(3) + Vector3.back * 2;
                player.controller.enabled = true;
                forest.Refresh();
                Physics.SyncTransforms();
                Check(forest.ActiveColliders > 0 &&
                          Physics.Raycast((Vector3)tree.GetColumn(3) + Vector3.up + Vector3.back * 2, Vector3.forward,
                                          4, 1 << 8),
                      "Nearby instanced trunk blocks a chest-height ray");
                float startZ = player.desktopRig.transform.position.z;
                for (int i = 0; i < 40; i++)
                {
                    player.controller.Move(Vector3.forward * .1f);
                    yield return null;
                }
                Check(player.desktopRig.transform.position.z < startZ + 1.95f,
                      "CharacterController cannot walk through trunk");
                player.controller.enabled = false;
                player.desktopRig.transform.position = original;
                player.controller.enabled = true;
                foreach (string species in new[] { "Horse", "Kitty", "Chicken" })
                {
                    var animal = FindObjectsByType<WildlifeAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                     .Where(a => a.name.StartsWith(species))
                                     .OrderBy(a => Vector3.Distance(a.transform.position, original))
                                     .First();
                    player.controller.enabled = false;
                    player.desktopRig.transform.position = animal.transform.position + Vector3.back * 8;
                    player.controller.enabled = true;
                    yield return new WaitForSeconds(2);
                    Vector3 from = animal.transform.position;
                    float maxDistance = 0, maxAnimation = 0;
                    for (float elapsed = 0; elapsed < 18; elapsed += Time.deltaTime)
                    {
                        maxDistance = Mathf.Max(maxDistance, Vector3.Distance(from, animal.transform.position));
                        if (animal.animator != null)
                            maxAnimation = Mathf.Max(maxAnimation, animal.animator.GetFloat("Vert"));
                        yield return null;
                    }
                    Check(maxDistance > .4f && maxAnimation > .1f,
                          species + " actually moves " + maxDistance.ToString("F2") + " m; animation drive " +
                              maxAnimation.ToString("F2") + " state=" + animal.State);
                }
                var npcs = FindObjectsByType<HikingNPC>(FindObjectsSortMode.None);
                Check(npcs.Length == 12, "12 Indonesian NPCs placed");
                var npc = npcs.OrderBy(n => Vector3.Distance(n.transform.position, original)).First();
                player.controller.enabled = false;
                player.desktopRig.transform.position = npc.transform.position + Vector3.back * 8;
                player.controller.enabled = true;
                var npcStart = npc.transform.position;
                yield return new WaitForSeconds(10);
                Check(Vector3.Distance(npcStart, npc.transform.position) > .3f, "NPC patrol changes position");
                npc.GetComponent<HikingAction>().Use();
                Check(npc.Conversations == 1 && !string.IsNullOrEmpty(npc.LastLine),
                      "Shared action triggers Indonesian dialogue");
                player.controller.enabled = false;
                player.desktopRig.transform.position = original;
                player.controller.enabled = true;
            }
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
    }
}
