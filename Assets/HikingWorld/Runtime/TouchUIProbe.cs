using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HikingWorld
{
    public sealed class TouchUIProbe : MonoBehaviour
    {
        IEnumerator Start()
        {
            var results = new List<string>();
            var player = GetComponent<MountainPlayer>();
            var input = GetComponent<HikingInput>();
            var controls = FindObjectsByType<HikingTouchControl>();
            if (controls.Length == 0)
            {
                File.WriteAllText("Assets/HikingWorld/Reports/TouchUI.txt", "FAIL No touch controls");
                Destroy(this);
                yield break;
            }
            player.Travel(0);
            yield return new WaitForSeconds(.5f);
            var jump = controls.First(c => c.command == HikingTouchControl.Command.Jump);
            var position = RectTransformUtility.WorldToScreenPoint(null, jump.transform.position);
            var data = new PointerEventData(EventSystem.current) { pointerId = 10, position = position };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            bool target = hits.Count > 0 && hits[0].gameObject == jump.gameObject;
            results.Add((target ? "PASS" : "FAIL") + " Jump button wins UI raycast");
            float before = player.Position.y, maximum = before;
            if (target)
                ExecuteEvents.Execute(jump.gameObject, data, ExecuteEvents.pointerDownHandler);
            for (float t = 0; t < .65f; t += Time.deltaTime)
            {
                maximum = Mathf.Max(maximum, player.Position.y);
                yield return null;
            }
            ExecuteEvents.Execute(jump.gameObject, data, ExecuteEvents.pointerUpHandler);
            results.Add((maximum - before > .25f ? "PASS" : "FAIL") +
                        $" Touch pointer jump apex {maximum-before:F2} m");
            var crouch = controls.First(c => c.command == HikingTouchControl.Command.Crouch);
            ExecuteEvents.Execute(crouch.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(crouch.gameObject, data, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(.4f);
            results.Add((player.IsCrouched ? "PASS" : "FAIL") + " Touch crouch button");
            input.ToggleCrouch();
            results.Add((controls.Length >= 10 ? "PASS" : "FAIL") + " Touch control count " + controls.Length);
            var journal = controls.First(c => c.command == HikingTouchControl.Command.Journal);
            ExecuteEvents.Execute(journal.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(journal.gameObject, data, ExecuteEvents.pointerUpHandler);
            yield return null;
            results.Add((player.TravelMenu ? "PASS" : "FAIL") + " Touch journal opens");
            player.ToggleTravel();
            var backpack = FindObjectsByType<HikingBackpack>().First();
            backpack.Toggle();
            yield return null;
            var close = GameObject.Find("Backpack inventory/Panel/TUTUP · I");
            data.position = RectTransformUtility.WorldToScreenPoint(null, close.transform.position);
            hits.Clear();
            EventSystem.current.RaycastAll(data, hits);
            bool closeTarget = hits.Count > 0 && hits[0].gameObject == close;
            results.Add((closeTarget ? "PASS" : "FAIL") + " Inventory close wins touch raycast");
            if (closeTarget)
                ExecuteEvents.Execute(close, data, ExecuteEvents.pointerClickHandler);
            results.Add((!backpack.IsOpen && !player.InventoryOpen ? "PASS" : "FAIL") +
                        " Touch closes inventory and restores controls");
            yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/Arunika/TouchHUD.png");
            File.WriteAllLines("Assets/HikingWorld/Reports/TouchUI.txt", results);
            Debug.Log(string.Join("\n", results));
            Destroy(this);
        }
    }
}
