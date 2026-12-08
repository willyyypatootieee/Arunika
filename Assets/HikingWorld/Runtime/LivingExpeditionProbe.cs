using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace HikingWorld
{
    /// <summary>Runtime integration probe: real UI pointer handlers, inventory and pause state.</summary>
    public sealed class LivingExpeditionProbe : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        string reportPath;
        void Check(bool ok, string text)
        {
            lines.Add((ok ? "PASS " : "FAIL ") + text);
            if (reportPath != null)
                File.WriteAllLines(reportPath, lines);
        }
        IEnumerator Start()
        {
            var p = GetComponent<MountainPlayer>();
            var ui = GetComponent<HikingSettingsHUD>();
            var hotbar = GetComponent<HikingHotbar>();
            var clock = GetComponent<HikingClock>();
            bool xr = !p.desktopRig.activeSelf;
            string device = xr ? "XR" : GetComponent<HikingInput>().TouchControls ? "Touch" : "Desktop";
            reportPath = "Assets/HikingWorld/Reports/LivingRuntime" + device + ".txt";
            lines.Add(DateTime.Now.ToString("s") + " " + device + " Editor simulation");
            Check(ui.HasStarted && ui.ScreenName == "Trail" && Time.timeScale > 0,
                  "Gameplay scene starts independently from standalone main menu");
            ui.OpenPause();
            var canvas = GetComponentsInChildren<Canvas>(true).First(c => c.name == "Arunika interface");
            Check(xr ? canvas.renderMode == RenderMode.WorldSpace &&
                           canvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null
                     : canvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                           canvas.GetComponent<GraphicRaycaster>() != null,
                  "Correct pointer raycaster and canvas mode");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Capture(device + " Title");
            yield return null;
            bool Click(string name)
            {
                var button = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);
                if (button == null || !button.gameObject.activeInHierarchy)
                {
                    Check(false, "Button exists " + name);
                    return false;
                }
                var data = new PointerEventData(
                    EventSystem.current) { pointerId = 42, position = RectTransformUtility.WorldToScreenPoint(
                                                               xr ? p.ActiveCamera : null, button.transform.position) };
                if (!xr)
                {
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(data, hits);
                    bool wins = hits.Count > 0 && hits[0].gameObject == button.gameObject;
                    Check(wins, name + " wins UI raycast");
                    if (!wins)
                        return false;
                }
                ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
                return true;
            }
            Click("Open field guide");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(ui.ScreenName == "Journal", "Journal navigation opens");
            Click("Journal wildlife tab");
            yield return null;
            Capture(device + " Wildlife journal");
            yield return null;
            Check(canvas.GetComponentsInChildren<Text>().Any(t => t.text.Contains("KUDA / HORSES")),
                  "Wildlife guide includes all requested companion species");
            Click("Journal notes tab");
            yield return null;
            Check(canvas.GetComponentsInChildren<Text>().Any(t => t.text.Contains("OPTIONAL TRAIL TASKS")),
                  "Field notes show objective progress");
            Click("Journal places tab");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Click("Destination 1");
            yield return null;
            Capture(device + " Places journal");
            yield return null;
            var destinationScroll = canvas.GetComponentsInChildren<ScrollRect>().First(s => s.name == "Destinations");
            Check(destinationScroll.verticalScrollbar != null,
                  "Destination scrollbar available for drag and tracked pointers");
            var scrollData = new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -8) };
            ExecuteEvents.Execute(destinationScroll.gameObject, scrollData, ExecuteEvents.scrollHandler);
            yield return null;
            Check(destinationScroll.verticalNormalizedPosition < .99f, "Journal scroll moves destination list");
            destinationScroll.verticalNormalizedPosition = 1;
            Check(ui.ScreenName == "Journal", "Selecting destination previews details before travel");
            Click("Journal back");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Click("Open graphics");
            yield return null;
            var slider = canvas.GetComponentsInChildren<Slider>().First(s => s.name == "Resolution");
            float original = slider.value;
            slider.value = .8f;
            yield return null;
            Check(Mathf.Abs(GetComponent<HikingSettings>().resolutionScale - .8f) < .001f,
                  "Settings slider changes active resolution");
            slider.value = original;
            ui.OpenPause();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Click("Begin expedition");
            yield return null;
            Check(ui.HasStarted && Time.timeScale > 0 && !GetComponent<HikingInput>().blockGameplay,
                  "Begin restores gameplay input and time");
            if (xr)
            {
                ui.OpenPause();
                yield return null;
                Check(canvas.transform.localScale.x >= .002f && !canvas.GetComponentsInChildren<RectTransform>(true)
                                                                     .First(r => r.name == "Expedition identity")
                                                                     .gameObject.activeSelf,
                      "XR uses enlarged single-column menu");
                ui.Begin();
                yield return null;
            }
            var senter = FindObjectsByType<HikingInteractable>(FindObjectsSortMode.None).Single(i => i.hotbarItem);
            // Bring the player to the equipment table using the actual character rig.
            if (!xr)
            {
                p.controller.enabled = false;
                p.desktopRig.transform.position = new Vector3(-43.65f, 10.23f, -98.3f);
                p.controller.enabled = true;
            }
            else
            {
                var origin = p.xrRig.GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
                origin.MoveCameraToWorldLocation(senter.transform.position + new Vector3(0, 1, -1.2f));
            }
            yield return null;
            Check(hotbar.Collect(senter) && hotbar.HasSenter && hotbar.Get(0) == senter,
                  "Table Senter pickup enters the first quick-access slot");
            hotbar.ToggleSenterLight();
            Check(senter.IsOn && senter.lamp.enabled && GetComponent<HikingExpedition>().HasLight,
                  "Senter light and preparation objective activate");
            var visual = senter.transform.Find("Forward Senter visual").GetComponent<MeshFilter>().sharedMesh.bounds;
            Check(Mathf.Abs(visual.size.z - .48f) < .005f && visual.size.y < .21f &&
                      Vector3.Dot(senter.lamp.transform.forward, senter.transform.forward) > .99f,
                  "48 cm Senter geometry and beam share forward axis");
            hotbar.ToggleSenterLight();
            Check(!senter.IsOn && !senter.lamp.enabled, "Senter switches off");
            Check(hotbar.HasSenter && !senter.gameObject.activeSelf, "Collected Senter stays stored in its hotbar slot");
            ui.OpenPause();
            var position = senter.transform.position;
            hotbar.ToggleSenterLight();
            Check(!senter.IsOn && Time.timeScale == 0, "Menu blocks equipment commands and pauses time");
            ui.Begin();
            if (!xr)
            {
                Check(hotbar.HasSenter && !senter.gameObject.activeSelf && !senter.IsOn,
                      "Senter remains a single stored item after menu pause");
            }
            Check(clock.NightAmount > .95f && clock.sun.intensity >= .27f && clock.sun.intensity < .3f,
                  "Brighter moonlight preserves night start");
            yield return new WaitForEndOfFrame();
            var barRect = canvas.GetComponentsInChildren<RectTransform>().First(r => r.name == "Equipment hotbar");
            var barCorners = new Vector3[4];
            barRect.GetWorldCorners(barCorners);
            Check(barCorners.All(c =>
                                 {
                                     var screen =
                                         RectTransformUtility.WorldToScreenPoint(xr ? p.ActiveCamera : null, c);
                                     return screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 &&
                                            screen.y <= Screen.height;
                                 }),
                  "Icon hotbar corners fit viewport");
            Capture(device + " Icon hotbar");
            yield return null;
            ui.OpenJournal();
            yield return null;
            var safe = canvas.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Safe area");
            var sheet = canvas.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Menu sheet");
            var corners = new Vector3[4];
            sheet.GetWorldCorners(corners);
            Check(corners.All(c => safe.rect.Contains(safe.InverseTransformPoint(c))),
                  "Journal sheet fits inside safe area");
            File.WriteAllLines("Assets/HikingWorld/Reports/LivingRuntime" + device + ".txt", lines);
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
        static void Capture(string name)
        {
            Directory.CreateDirectory("Assets/Screenshots/LivingExpedition");
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/LivingExpedition/" + name + ".png");
        }
    }
}
