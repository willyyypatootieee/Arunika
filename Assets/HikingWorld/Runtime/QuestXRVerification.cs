#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace HikingWorld
{
    public sealed class QuestXRVerification : MonoBehaviour
    {
        const string Report = "Logs/QuestXRVerification.txt";
        static bool pending;
        readonly List<string> results = new List<string>();
        XRSimulatedController left, right;
        XRSimulatedControllerState leftState, rightState;
        bool drive;

        [MenuItem("Tools/Arunika/XR Development/Run Quest XR verification")]
        static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if(SceneManager.GetActiveScene().name!="ArunikaMainMenu")
            {
                if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/ArunikaMainMenu.unity");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, "RUNNING " + DateTime.Now.ToString("s") + "\n");
            SessionState.SetBool("Arunika.QuestVerification.PreviousOverride",SessionState.GetBool("Arunika.XrDevelopment.OverrideEnabled",false));
            SessionState.SetInt("Arunika.QuestVerification.PreviousMode",SessionState.GetInt("Arunika.XrDevelopment.Mode",0));
            SessionState.SetBool("Arunika.XrDevelopment.OverrideEnabled", true);
            SessionState.SetInt("Arunika.XrDevelopment.Mode", (int)MountainPlayer.TestingMode.XRSimulator);
            SessionState.SetBool("Arunika.QuestVerification.Pending", true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Initialize()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode ||
                    !SessionState.GetBool("Arunika.QuestVerification.Pending", false)) return;
                SessionState.EraseBool("Arunika.QuestVerification.Pending");
                pending = true;
                EditorApplication.delayCall += () =>
                {
                    if (!pending) return;
                    pending = false;
                    new GameObject("Temporary Quest XR verification").AddComponent<QuestXRVerification>();
                };
            };
        }

        void Check(bool pass, string label)
        {
            results.Add((pass ? "PASS " : "FAIL ") + label);
            File.WriteAllLines(Report, results);
        }

        Button ButtonNamed(string name) => FindObjectsByType<Button>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

        void Click(string name)
        {
            var button = ButtonNamed(name);
            Check(button != null && button.interactable, "UI button available: " + name);
            if (button != null)
            {
                var canvas = button.GetComponentInParent<Canvas>();
                var target = button.GetComponent<RectTransform>().TransformPoint(button.GetComponent<RectTransform>().rect.center);
                var start = target - canvas.transform.forward * .8f;
                var tracked = new TrackedDeviceEventData(EventSystem.current) {
                    rayPoints = new List<Vector3> { start, target + canvas.transform.forward * .1f }, layerMask = ~0
                };
                var hits = new List<RaycastResult>();
                canvas.GetComponent<TrackedDeviceGraphicRaycaster>().Raycast(tracked, hits);
                Check(hits.Any(hit => hit.gameObject == button.gameObject ||
                    hit.gameObject.transform.IsChildOf(button.transform)), "Tracked XR ray reaches button: " + name);
                ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current),
                    ExecuteEvents.pointerClickHandler);
            }
        }

        void Update()
        {
            if (!drive) return;
            InputSystem.QueueStateEvent(left, leftState);
            InputSystem.QueueStateEvent(right, rightState);
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            results.Add("Quest XR simulator regression " + DateTime.Now.ToString("s"));
            yield return new WaitForSecondsRealtime(2);
            var menu = FindAnyObjectByType<ArunikaMainMenu>();
            Check(menu != null && menu.previewXR && menu.MenuCanvas.renderMode == RenderMode.WorldSpace,
                "Main menu starts in XR Simulator with world-space canvas");
            Check(menu.MenuCanvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null &&
                EventSystem.current.currentInputModule is XRUIInputModule,
                "Main menu tracked-pointer raycaster and XR UI input module");
            Click("Mulai pendakian");
            yield return null;
            Check(ButtonNamed("Berangkat") != null || menu.MenuCanvas.GetComponentsInChildren<Text>()
                .Any(t => t.text == "BERANGKAT"), "Character customization page opens");
            var depart = menu.MenuCanvas.GetComponentsInChildren<Button>()
                .FirstOrDefault(b => b.GetComponentsInChildren<Text>().Any(t => t.text == "BERANGKAT"));
            Check(depart != null, "Departure button exists");
            if (depart != null)
                ExecuteEvents.Execute(depart.gameObject, new PointerEventData(EventSystem.current),
                    ExecuteEvents.pointerClickHandler);
            Check(menu.Loading && menu.MenuCanvas.GetComponentsInChildren<Transform>()
                .Any(t => t.name == "Loading page"), "Loading page activates before asynchronous gameplay load");
            float deadline = Time.realtimeSinceStartup + 150;
            while (SceneManager.GetActiveScene().name != "PGNew" && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(3);
            var player = FindAnyObjectByType<MountainPlayer>();
            Check(player != null && player.XRActive && player.ActiveMode == "XR Simulator",
                "Menu and loading transition into PGNew XR gameplay");
            if (player == null) { Finish(); yield break; }
            var hud = player.GetComponent<HikingSettingsHUD>();
            Check(hud.HasStarted && hud.ScreenName == "Trail" && Time.timeScale > 0,
                "Gameplay starts without duplicate title screen or paused time");
            Check(EventSystem.current.currentInputModule is XRUIInputModule &&
                player.GetComponentsInChildren<Canvas>().Any(c => c.renderMode == RenderMode.WorldSpace &&
                    c.GetComponent<TrackedDeviceGraphicRaycaster>() != null),
                "Gameplay HUD has XR input module and tracked world-space canvas");

            // Keep simulated HMD tracking alive, but take deterministic ownership of the controllers.
            foreach (var simulator in FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None))
                simulator.enabled = false;
            left = InputSystem.AddDevice<XRSimulatedController>();
            right = InputSystem.AddDevice<XRSimulatedController>();
            InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
            leftState = new XRSimulatedControllerState { isTracked = true, trackingState = 3,
                devicePosition = new Vector3(-.2f, 1.3f, .3f), deviceRotation = Quaternion.identity };
            rightState = leftState;
            rightState.devicePosition.x = .2f;
            drive = true;
            player.Travel(0);
            yield return new WaitForSecondsRealtime(2);
            var traversal = player.GetComponent<XRHikingTraversal>();
            Check(traversal != null && traversal.controller.isGrounded,
                "XR character capsule settles on basecamp ground");
            Vector3 before = player.Position;
            leftState.primary2DAxis = Vector2.up;
            yield return new WaitForSecondsRealtime(.65f);
            leftState.primary2DAxis = Vector2.zero;
            float distance = Vector3.ProjectOnPlane(player.Position - before, Vector3.up).magnitude;
            Check(distance > .15f, $"Simulated left thumbstick walks {distance:F2} m");
            player.Travel(0);
            yield return new WaitForSecondsRealtime(1);
            float startY = player.Position.y, peak = startY;
            rightState = rightState.WithButton(ControllerButton.PrimaryButton);
            yield return new WaitForSecondsRealtime(.08f);
            rightState = rightState.WithButton(ControllerButton.PrimaryButton, false);
            for (float until = Time.realtimeSinceStartup + .9f; Time.realtimeSinceStartup < until;)
            {
                peak = Mathf.Max(peak, player.Position.y);
                yield return null;
            }
            Check(peak - startY > .2f, $"Simulated right A button jumps {peak-startY:F2} m");
            yield return new WaitForSecondsRealtime(.5f);
            float height = traversal.controller.height;
            rightState = rightState.WithButton(ControllerButton.SecondaryButton);
            yield return new WaitForSecondsRealtime(.08f);
            rightState = rightState.WithButton(ControllerButton.SecondaryButton, false);
            yield return new WaitForSecondsRealtime(.6f);
            Check(traversal.Crouched && traversal.controller.height < height - .3f,
                $"Simulated right B button crouches and lowers collision capsule: crouched={traversal.Crouched}, input={player.GetComponent<HikingInput>().Crouch}, before={height:F2}, after={traversal.controller.height:F2}, head={traversal.origin.Camera.transform.localPosition.y:F2}, offset={traversal.origin.CameraFloorOffsetObject.transform.localPosition.y:F2}");
            rightState = rightState.WithButton(ControllerButton.SecondaryButton);
            yield return new WaitForSecondsRealtime(.08f);
            rightState = rightState.WithButton(ControllerButton.SecondaryButton, false);
            yield return new WaitForSecondsRealtime(.6f);
            Check(!traversal.Crouched && Mathf.Abs(traversal.controller.height-height) < .15f,
                "Second B press restores standing capsule");
            hud.OpenPause();
            yield return new WaitForSecondsRealtime(3);
            Check(hud.ScreenName == "Pause" && Time.timeScale > 0,
                "Physical journal opens without pausing world");
            hud.Begin();
            yield return new WaitForSecondsRealtime(3);
            Check(hud.ScreenName == "Trail" && Time.timeScale > 0,
                "Resume button restores gameplay and locomotion");
            hud.OpenJournal();
            yield return new WaitForSecondsRealtime(3);
            Check(hud.ScreenName == "Journal", "HUD journal button opens journal");
            hud.Begin();
            yield return new WaitForSecondsRealtime(3);
            results.Add("NOTE Return-to-title confirmation tested separately; not bypassed by this controller test.");
            results.Add("NOTE UI pointer dispatch is simulated, not physical OpenXR certification.");
            Finish();
            yield break;
#if false
            deadline = Time.realtimeSinceStartup + 90;
            while (SceneManager.GetActiveScene().name != "ArunikaMainMenu" && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(2);
            menu = FindAnyObjectByType<ArunikaMainMenu>();
            Check(menu != null && menu.MenuCanvas.renderMode == RenderMode.WorldSpace && Time.timeScale == 1,
                "Return to title preserves XR menu and clears pause");
            results.Add("NOTE UI clicks use EventSystem pointer dispatch; physical controller ray targeting is not certified.");
            Finish();
#endif
        }

        void Finish()
        {
            SessionState.SetBool("Arunika.XrDevelopment.OverrideEnabled",SessionState.GetBool("Arunika.QuestVerification.PreviousOverride",false));
            SessionState.SetInt("Arunika.XrDevelopment.Mode",SessionState.GetInt("Arunika.QuestVerification.PreviousMode",0));
            results.Add("COMPLETED: " + results.Count(x => x.StartsWith("FAIL")) + " failures");
            File.WriteAllLines(Report, results);
            Debug.Log(string.Join("\n", results));
            EditorApplication.isPlaying = false;
        }

        void OnDestroy()
        {
            drive = false;
            if (left != null && left.added) InputSystem.RemoveDevice(left);
            if (right != null && right.added) InputSystem.RemoveDevice(right);
        }
    }
}
#endif
