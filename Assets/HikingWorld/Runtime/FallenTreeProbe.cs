using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    /// <summary>Temporary play-mode check using the real shared input and CharacterController.</summary>
    public sealed class FallenTreeProbe : MonoBehaviour
    {
        MountainPlayer player;
        HikingInput input;
        Keyboard keyboard;
        readonly List<string> lines = new List<string>();
        IEnumerator Start()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
            keyboard = Keyboard.current;
            if (!player.desktopRig.activeSelf)
            {
                Destroy(this);
                yield break;
            }
            GetComponent<HikingSettingsHUD>().Begin();
            if (keyboard != null)
                InputSystem.DisableDevice(keyboard);
            Cursor.lockState = CursorLockMode.None;
            foreach (var obstacle in FindObjectsByType<TrailObstacle>().OrderBy(o => o.name))
            {
                input.SetMove(Vector2.zero);
                if (input.Crouch)
                    input.ToggleCrouch();
                player.Travel(0);
                player.controller.enabled = false;
                player.desktopRig.transform.position = obstacle.approach + Vector3.up * .12f;
                player.desktopRig.transform.rotation = obstacle.transform.rotation;
                player.controller.enabled = true;
                yield return new WaitForSeconds(.45f);
                if (obstacle.crouch)
                {
                    input.ToggleCrouch();
                    yield return new WaitForSeconds(.4f);
                }
                bool jumped = false;
                float time = 0;
                while (time < 3.5f)
                {
                    float along = Vector3.Dot(player.desktopRig.transform.position - obstacle.transform.position,
                                              obstacle.transform.forward);
                    if (!obstacle.crouch && !jumped && along > -1.3f)
                    {
                        input.RequestJump();
                        jumped = true;
                    }
                    input.SetMove(Vector2.up);
                    time += Time.deltaTime;
                    if (along > 1.3f)
                        break;
                    yield return null;
                }
                input.SetMove(Vector2.zero);
                float crossed = Vector3.Dot(player.desktopRig.transform.position - obstacle.transform.position,
                                            obstacle.transform.forward);
                lines.Add((crossed > 1.3f ? "PASS " : "FAIL ") + obstacle.name + " shared " +
                          (obstacle.crouch ? "crouch" : "jump") + " crossing; exit distance=" + crossed.ToString("F2"));
                if (input.Crouch)
                    input.ToggleCrouch();
                yield return new WaitForSeconds(.3f);
            }
            player.Travel(0);
            File.WriteAllLines("Assets/HikingWorld/Reports/FallenTreeRuntime.txt", lines);
            Debug.Log(string.Join("\n", lines));
            Destroy(this);
        }
        void OnDisable()
        {
            input?.ClearTouch();
            if (keyboard != null)
                InputSystem.EnableDevice(keyboard);
        }
    }
}
