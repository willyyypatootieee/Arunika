using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace HikingWorld.Editor
{
    [InitializeOnLoad]
    public static class MenuPointerVerification
    {
        static MenuPointerVerification()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Arunika.PointerTest",false))
                { next=EditorApplication.timeSinceStartup+8; EditorApplication.update+=WaitForMenu; }
            };
        }
        static void WaitForMenu()
        {
            if(EditorApplication.timeSinceStartup<next) return;
            EditorApplication.update-=WaitForMenu; SessionState.SetBool("Arunika.PointerTest",false); Run();
        }
        static Vector2 point;
        static int phase;
        static Mouse testMouse;
        static double next;
        static readonly List<string> lines=new List<string>();
        [MenuItem("Tools/Arunika/Repair/Verify menu mouse pointer")]
        static void Run()
        {
            if(!EditorApplication.isPlaying)
            {
                SessionState.SetBool("Arunika.PointerTest",true);
                EditorApplication.isPlaying=true; return;
            }
            lines.Clear();
            var gameView=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if(gameView!=null) EditorWindow.GetWindow(gameView).Focus();
            var button=Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).FirstOrDefault(b=>b.name=="Mulai pendakian");
            if(button==null) { Debug.LogError("Menu start button not found"); return; }
            var canvas=button.GetComponentInParent<Canvas>();
            point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,button.GetComponent<RectTransform>().TransformPoint(button.GetComponent<RectTransform>().rect.center));
            var data=new PointerEventData(EventSystem.current) { position=point };
            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,hits);
            lines.Add("Point "+point+" button interactable "+button.IsInteractable()+" cursor "+Cursor.lockState+" module "+EventSystem.current.currentInputModule);
            foreach(var hit in hits) lines.Add("HIT "+hit.gameObject.name+" via "+hit.module+" depth "+hit.depth);
            lines.Add("Mouse "+Mouse.current+" focused "+Application.isFocused);
            phase=0; next=EditorApplication.timeSinceStartup;
            testMouse=InputSystem.AddDevice<Mouse>("Menu verification mouse");
            EditorApplication.update-=Step; EditorApplication.update+=Step;
        }
        static void Step()
        {
            if(EditorApplication.timeSinceStartup<next) return;
            next=EditorApplication.timeSinceStartup+.4;
            if(phase<3 && testMouse!=null)
            {
                InputSystem.QueueStateEvent(testMouse,new MouseState { position=point }.WithButton(MouseButton.Left,phase==1));
                InputSystem.Update();
                lines.Add("Phase "+phase+" mouse "+testMouse.position.ReadValue()+" pressed "+testMouse.leftButton.isPressed);
            }
            else
            {
                lines.Add("Customization visible "+Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Any(b=>b.name=="Mulai dari kustomisasi"));
                if(testMouse!=null) InputSystem.RemoveDevice(testMouse);
                File.WriteAllLines("Logs/MenuPointerVerification.txt",lines);
                Debug.Log(string.Join("\n",lines)); EditorApplication.update-=Step;
            }
            phase++;
        }
    }
}
