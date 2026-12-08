using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HikingWorld
{
    /// <summary>Temporary runtime regression probe; exercises movement, obstruction and shared input commands.</summary>
    public sealed class TraversalProbe : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        Keyboard keyboard;
        Keyboard simulatedKeyboard;
        MountainPlayer player;
        HikingInput input;
        GameObject ceiling;
        void Result(bool pass, string label)
        {
            lines.Add((pass ? "PASS " : "FAIL ") + label);
        }
        IEnumerator Start()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
            keyboard = Keyboard.current;
            // Keep a held physical movement key from walking the probe off its test landing.
            if (keyboard != null)
                InputSystem.DisableDevice(keyboard);
            player.Travel(0);
            yield return new WaitForSeconds(.6f);
            float before = player.Position.y;
            input.RequestJump();
            float maximum = before;
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                maximum = Mathf.Max(maximum, player.Position.y);
                yield return null;
            }
            Result(maximum - before > .25f, $"Shared jump apex {maximum-before:F2} m ({player.ActiveMode})");
            yield return new WaitForSeconds(.8f);
            if (player.desktopRig.activeSelf)
            {
                float standing = player.controller.height;
                input.ToggleCrouch();
                yield return new WaitForSeconds(.4f);
                Result(player.IsCrouched && player.controller.height < 1.15f,
                       "Crouch changes collision capsule and eye height");
                ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ceiling.name = "Temporary crouch clearance probe";
                ceiling.transform.position = player.desktopRig.transform.position + Vector3.up * 1.55f;
                ceiling.transform.localScale = new Vector3(2, .3f, 2);
                Physics.SyncTransforms();
                input.ToggleCrouch();
                yield return new WaitForSeconds(.35f);
                Result(player.IsCrouched && player.controller.height < 1.15f, "Standing blocked by overhead geometry");
                Destroy(ceiling);
                yield return new WaitForSeconds(.5f);
                Result(!player.IsCrouched && Mathf.Abs(player.controller.height - standing) < .1f,
                       "Stand after leaving obstruction");
                if (keyboard != null)
                {
                    // Isolate from the physical keyboard's state sync when re-enabled.
                    simulatedKeyboard = InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(simulatedKeyboard, new KeyboardState());
                    yield return null;
                    float jumpStart = player.Position.y, jumpPeak = jumpStart;
                    bool sawKey = false, sawJump = false;
                    string jumpState =
                        $"grounded={player.controller.isGrounded} crouched={player.IsCrouched} blocked={input.blockGameplay} current={Keyboard.current?.deviceId} simulated={simulatedKeyboard.deviceId}";
                    InputSystem.QueueStateEvent(simulatedKeyboard, new KeyboardState(Key.Space));
                    for (float t = 0; t < .65f; t += Time.deltaTime)
                    {
                        jumpPeak = Mathf.Max(jumpPeak, player.Position.y);
                        sawKey |= simulatedKeyboard.spaceKey.isPressed;
                        sawJump |= input.Jump;
                        yield return null;
                    }
                    Result(
                        jumpPeak - jumpStart > .25f,
                        $"Keyboard Space input produces {jumpPeak-jumpStart:F2} m jump; key={sawKey} command={sawJump} {jumpState}");
                    InputSystem.RemoveDevice(simulatedKeyboard);
                    simulatedKeyboard = null;
                }
                yield return new WaitForSeconds(.7f);
                var push = FindObjectsByType<HikingPushable>().First();
                Vector3 start = push.transform.position;
                Result(push.BeginDesktop(), "Desktop can acquire grounded pushable");
                push.SetDesktopMotion(Vector3.right, 1);
                yield return new WaitForSeconds(.65f);
                push.EndDesktop();
                float pushed = Vector3.Distance(start, push.transform.position);
                Result(pushed > .15f, $"Push displaced rigidbody {pushed:F2} m");
                push.BeginDesktop();
                push.SetDesktopMotion(Vector3.right, -1);
                yield return new WaitForSeconds(.5f);
                push.EndDesktop();
                Result(Vector3.Distance(start, push.transform.position) < pushed,
                       "Pull returns toward original position");
                // Disable hardware input for one frame to prove commands are not gated on Keyboard.current.
                if (keyboard != null)
                    InputSystem.DisableDevice(keyboard);
                player.Travel(0);
                yield return new WaitForSeconds(.4f);
                var moveStart = player.Position;
                input.SetMove(Vector2.up);
                yield return new WaitForSeconds(.3f);
                input.SetMove(Vector2.zero);
                Result(Vector3.ProjectOnPlane(player.Position - moveStart, Vector3.up).magnitude > .2f,
                       "Touch movement command works without enabled keyboard");
                if (keyboard != null)
                    InputSystem.EnableDevice(keyboard);
            }
            else
            {
                var xr = GetComponent<XRHikingTraversal>();
                float standing = xr.controller.height;
                input.ToggleCrouch();
                yield return new WaitForSeconds(.6f);
                Result(xr.Crouched && xr.controller.height < standing - .3f, "XR assisted crouch lowers capsule");
                input.ToggleCrouch();
                yield return new WaitForSeconds(.6f);
                Result(!xr.Crouched && Mathf.Abs(xr.controller.height - standing) < .15f,
                       "XR assisted crouch restores standing height");
                float speed = xr.moveProvider.moveSpeed;
                input.SetSprint(true);
                yield return null;
                yield return null;
                Result(xr.moveProvider.moveSpeed > speed * 1.3f, "XR brisk command increases locomotion speed");
                input.SetSprint(false);
            }
            var backpack = FindObjectsByType<HikingInteractable>()
                               .First(i => i.description == "Backpack")
                               .GetComponent<HikingBackpack>();
            backpack.Toggle();
            Result(backpack.IsOpen, "Backpack opens interactive inventory");
            var equipment = FindObjectsByType<HikingInteractable>().First(i => i.description == "Compass");
            var original = equipment.transform.position;
            equipment.transform.position = backpack.transform.position + Vector3.up * .5f;
            Result(backpack.Store(equipment) && !equipment.gameObject.activeSelf && backpack.Count == 1,
                   "Inventory stores actual equipment");
            Result(!backpack.Store(backpack.GetComponent<HikingInteractable>()), "Inventory rejects storing itself");
            Result(backpack.Retrieve(0) && equipment.gameObject.activeSelf && backpack.Count == 0,
                   "Inventory retrieves the same equipment");
            equipment.transform.position = original;
            backpack.Close();
            Result(!backpack.IsOpen && !player.InventoryOpen, "Inventory closes and releases movement");
            foreach (var checkpoint in FindObjectsByType<CaveExpedition>().OrderBy(c => c.checkpoint))
                checkpoint.GetComponent<HikingAction>().Use();
            Result(CaveExpedition.Completed, "Ordered cave expedition records all three checkpoints");
            Result(FindObjectsByType<AudioListener>().Count(l => l.enabled && l.gameObject.activeInHierarchy) == 1,
                   "One active AudioListener");
            player.Travel(0);
            File.WriteAllLines("Assets/HikingWorld/Reports/Traversal-" + player.ActiveMode.Replace(" ", "-") + ".txt",
                               lines);
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
        void OnDisable()
        {
            if (ceiling != null)
                Destroy(ceiling);
            if (simulatedKeyboard != null)
                InputSystem.RemoveDevice(simulatedKeyboard);
            if (keyboard != null)
            {
                InputSystem.EnableDevice(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            input?.ClearTouch();
        }
    }
}
