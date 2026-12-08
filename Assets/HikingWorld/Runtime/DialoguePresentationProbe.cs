using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    public sealed class DialoguePresentationProbe : MonoBehaviour
    {
        Keyboard keyboard;
        Mouse mouse;
        IEnumerator Start()
        {
            keyboard = Keyboard.current;
            mouse = Mouse.current;
            if (keyboard != null)
                InputSystem.DisableDevice(keyboard);
            if (mouse != null)
                InputSystem.DisableDevice(mouse);
            var player = GetComponent<MountainPlayer>();
            var hud = GetComponent<HikingSettingsHUD>();
            var npc = FindObjectsByType<HikingNPC>(FindObjectsSortMode.None)
                          .OrderBy(n => Vector3.Distance(n.transform.position, player.Position))
                          .First();
            string device = player.desktopRig.activeSelf ? "Desktop" : "XR";
            var lines = new List<string> { System.DateTime.Now.ToString("s") + " " + device + " Editor simulation" };
            void Check(bool ok, string text)
            {
                lines.Add((ok ? "PASS " : "FAIL ") + text);
            }
            npc.Talk();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(hud.ScreenName == "Dialogue" && Time.timeScale == 0 && GetComponent<HikingInput>().blockGameplay,
                  "Conversation pauses traversal and world");
            var page = GetComponentsInChildren<RectTransform>(true).First(r => r.name == "NPC dialogue");
            var canvas = page.GetComponentInParent<Canvas>();
            var actor = GameObject.Find("Dialogue portrait actor");
            Check(actor != null && !actor.GetComponent<WildlifeAgent>().enabled &&
                      actor.GetComponentsInChildren<Collider>().All(c => !c.enabled),
                  "Portrait clone has no movement or physics");
            var raw = page.GetComponentInChildren<RawImage>();
            Check(raw.texture is RenderTexture && ((RenderTexture)raw.texture).IsCreated(),
                  "NPC portrait renders into dedicated texture");
            yield return new WaitForSecondsRealtime(4);
            Check(page.GetComponentsInChildren<Text>().Any(t => t.text == npc.LastLine),
                  "Indonesian line finishes typewriter while paused");
            var card = page.GetComponentsInChildren<RectTransform>().First(r => r.name == "Parchment conversation");
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            Check(corners.All(c =>
                              {
                                  var p = RectTransformUtility.WorldToScreenPoint(
                                      player.desktopRig.activeSelf ? null : player.ActiveCamera, c);
                                  return p.x >= 0 && p.x <= Screen.width && p.y >= 0 && p.y <= Screen.height;
                              }),
                  "Dialogue card fits viewport");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/NPCDialogue" + device + ".png");
            yield return new WaitForSecondsRealtime(1);
            var button = page.GetComponentsInChildren<Button>().First(b => b.name == "Dialogue choice route");
            var data = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(
                    player.desktopRig.activeSelf ? null : player.ActiveCamera, button.transform.position)
            };
            if (player.desktopRig.activeSelf)
            {
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(data, hits);
                Check(hits.Count > 0 && hits[0].gameObject == button.gameObject,
                      "Dialogue response wins UI raycast; top=" + (hits.Count > 0 ? hits[0].gameObject.name : "none") +
                          " page=" + hud.ScreenName);
            }
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
            yield return null;
            Check(npc.LastLine.Contains("penunjuk"), "Route choice produces branch response: " + npc.LastLine);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
            yield return null;
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
            yield return null;
            yield return null;
            Check(hud.ScreenName == "Trail" && Time.timeScale > 0 && !GetComponent<HikingInput>().blockGameplay,
                  "Farewell resumes gameplay");
            Check(GameObject.Find("Dialogue portrait actor") == null &&
                      GameObject.Find("Dialogue portrait camera") == null,
                  "Closing releases portrait objects");
            File.WriteAllLines("Assets/HikingWorld/Reports/Dialogue" + device + ".txt", lines);
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
        void OnDisable()
        {
            if (keyboard != null)
                InputSystem.EnableDevice(keyboard);
            if (mouse != null)
                InputSystem.EnableDevice(mouse);
        }
    }
}
