using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HikingWorld.Editor
{
    /// <summary>Explicit recording choreography, not controller-input validation. Play Mode only.</summary>
    public sealed class ArunikaRecordingDemo : MonoBehaviour
    {
        MountainPlayer player;
        bool running;
        [MenuItem("Tools/Arunika/Recording/Load XR gameplay")]
        static void LoadGameplay()
        {
            if (!EditorApplication.isPlaying) return;
            ArunikaMainMenu.RequestedMode = MountainPlayer.TestingMode.XRSimulator;
            Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene("PGNew");
        }
        [MenuItem("Tools/Arunika/Recording/Prepare XR demo")]
        static void Prepare()
        {
            if (!EditorApplication.isPlaying) { Debug.LogError("Enter XR Simulator Play Mode first."); return; }
            var player = FindAnyObjectByType<MountainPlayer>();
            if (player == null || !player.XRActive) { Debug.LogError("XR rig must be active."); return; }
            var demo = FindAnyObjectByType<ArunikaRecordingDemo>();
            if (demo == null) demo = new GameObject("Recording choreography - runtime only").AddComponent<ArunikaRecordingDemo>();
            demo.player = player;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Debug.Log("ARUNIKA RECORDING READY: waiting for Start XR demo. Scripted interaction-manager demo, not physical OpenXR tracking.");
        }
        [MenuItem("Tools/Arunika/Recording/Start XR demo")]
        static void Begin()
        {
            var demo = FindAnyObjectByType<ArunikaRecordingDemo>();
            if (demo == null || demo.running) return;
            demo.StartCoroutine(demo.Perform());
        }
        IEnumerator Move(Transform target, Vector3 destination, float duration)
        {
            Vector3 start = target.position;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                target.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed/duration)));
                yield return null;
            }
        }
        IEnumerator Perform()
        {
            running = true;
            var view = player.ActiveCamera.transform;
            var hud = player.GetComponent<HikingSettingsHUD>();
            hud?.Begin();
            yield return new WaitForSecondsRealtime(3);
            var hand = new GameObject("Scripted XR demonstration hand");
            hand.transform.position = view.TransformPoint(new Vector3(.3f,-.25f,.55f));
            var rigidbody = hand.AddComponent<Rigidbody>(); rigidbody.isKinematic = true; rigidbody.useGravity = false;
            hand.AddComponent<SphereCollider>().isTrigger = true;
            hand.GetComponent<SphereCollider>().radius = .035f;
            var interactor = hand.AddComponent<XRDirectInteractor>();
            var manager = FindAnyObjectByType<XRInteractionManager>();
            interactor.interactionManager = manager;
            var torch = FindObjectsByType<HikingAnimatedEquipment>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(e => e.kind == HikingAnimatedEquipment.EquipmentKind.Torch);
            var pack = FindAnyObjectByType<HikingBackpack>();
            yield return null;
            if (torch != null && manager != null)
            {
                var grab = torch.GetComponent<XRGrabInteractable>();
                if (grab != null && !grab.isSelected)
                {
                    torch.transform.position = view.TransformPoint(new Vector3(.3f,-.3f,.65f));
                    yield return Move(hand.transform, torch.transform.position, 2);
                    manager.SelectEnter((IXRSelectInteractor)interactor, (IXRSelectInteractable)grab);
                    yield return Move(hand.transform, view.TransformPoint(new Vector3(.22f,-.12f,.45f)), 2);
                    torch.Use();
                    yield return new WaitForSecondsRealtime(3);
                    yield return Move(hand.transform, view.TransformPoint(new Vector3(-.18f,-.1f,.6f)), 3);
                    yield return Move(hand.transform, view.TransformPoint(new Vector3(.35f,-.4f,.7f)), 3);
                    manager.SelectExit((IXRSelectInteractor)interactor, (IXRSelectInteractable)grab);
                }
            }
            yield return new WaitForSecondsRealtime(2);
            if (pack != null)
            {
                if (!pack.IsWorn) pack.Wear();
                yield return new WaitForSecondsRealtime(2);
                if (!pack.IsOpen) pack.ToggleInventory();
                yield return new WaitForSecondsRealtime(6);
                pack.Close();
                yield return new WaitForSecondsRealtime(3);
                pack.Remove();
                yield return new WaitForSecondsRealtime(3);
            }
            Destroy(hand);
            running = false;
            Debug.Log("ARUNIKA RECORDING DEMO COMPLETE. Scripted grab/torch/pack sequence; no physical tracking certification.");
        }
    }
}
