using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HikingWorld
{
    /// <summary>Temporary Play Mode verification of the real desktop input path.</summary>
    public sealed class DesktopInputProbe : MonoBehaviour
    {
        Keyboard keyboard;
        IEnumerator Start()
        {
            var player = GetComponent<MountainPlayer>();
            keyboard = Keyboard.current;
            if (keyboard == null || !player.desktopRig.activeSelf)
            {
                Debug.LogError("Desktop keyboard mode required.");
                Destroy(this);
                yield break;
            }
            var lines = new System.Collections.Generic.List<string>();
            player.Travel(0);
            yield return new WaitForSeconds(.5f);
            Vector3 before = player.Position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.5f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            float distance = Vector3.Distance(before, player.Position);
            lines.Add((distance > .7f ? "PASS" : "FAIL") + $" W input moved {distance:F2} m");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F3));
            yield return null;
            yield return null;
            lines.Add((player.Fly ? "PASS" : "FAIL") + " F3 enabled debug flight");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F3));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            lines.Add((!player.Fly ? "PASS" : "FAIL") + " F3 restored walking collision");
            var pet = FindObjectsByType<AnimalCompanion>().First();
            var animal = pet.wildlife;
            animal.enabled = false;
            var box = pet.GetComponent<BoxCollider>();
            Vector3 target = box.bounds.center;
            player.controller.enabled = false;
            player.desktopRig.transform.position = target + Vector3.back * 2 - Vector3.up * 1.1f;
            player.controller.enabled = true;
            Cursor.lockState = CursorLockMode.None;
            player.desktopCamera.transform.LookAt(target);
            yield return null;
            int affection = pet.Affection;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            lines.Add((pet.Affection > affection ? "PASS" : "FAIL") + " E ray interaction pets nearby animal");
            animal.enabled = true;
            player.Travel(0);
            File.WriteAllLines("Assets/HikingWorld/Reports/DesktopInput.txt", lines);
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
        void OnDisable()
        {
            if (keyboard != null)
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }
    }
}
