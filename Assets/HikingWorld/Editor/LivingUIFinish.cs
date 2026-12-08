using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Art/46 Thin XR menu pointers")]
        public static void ThinMenuPointers()
        {
            Initialize();
            foreach (var visual in player.xrRig.GetComponentsInChildren<
                         UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>(true))
            {
                report.Add(visual.name + " previous line width=" + visual.lineWidth);
                visual.lineWidth = .002f;
                visual.widthCurve = AnimationCurve.Linear(0, 1, 1, 1);
                EditorUtility.SetDirty(visual);
            }
            foreach (var line in player.xrRig.GetComponentsInChildren<LineRenderer>(true))
            {
                report.Add(line.name + " previous line renderer width=" + line.widthMultiplier);
                line.widthMultiplier = .002f;
                line.widthCurve = AnimationCurve.Linear(0, 1, 1, 1);
                EditorUtility.SetDirty(line);
            }
            Save("Thin XR menu pointers 46");
        }
        [MenuItem("Tools/Arunika/Art/45 Readable camp signs")]
        public static void ReadableCampSigns()
        {
            Initialize();
            var signs = GameObject.Find("Sunrise expedition additions").transform;
            const string materialPath = "Assets/HikingWorld/Materials/Camp sign lettering.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                var sample = signs.GetComponentsInChildren<TextMesh>().First(t => t.name == "Sign lettering");
                material = new Material(Shader.Find("Arunika/World Sign Text"));
                material.mainTexture = sample.GetComponent<Renderer>().sharedMaterial.mainTexture;
                AssetDatabase.CreateAsset(material, materialPath);
            }
            int count = 0;
            foreach (var text in signs.GetComponentsInChildren<TextMesh>())
            {
                if (text.name != "Sign lettering")
                    continue;
                var board = signs.GetComponentsInChildren<ExpeditionTask>()
                                .OrderBy(t => Vector3.Distance(t.transform.position, text.transform.position))
                                .First();
                text.transform.rotation = board.transform.rotation;
                text.transform.position = board.transform.position - board.transform.forward * .051f;
                text.GetComponent<Renderer>().sharedMaterial = material;
                var back = board.transform.Find("Reverse face lettering");
                if (back == null)
                {
                    var copy = UnityEngine.Object.Instantiate(text.gameObject, board.transform);
                    copy.name = "Reverse face lettering";
                    copy.transform.SetPositionAndRotation(board.transform.position + board.transform.forward * .051f,
                                                          board.transform.rotation * Quaternion.Euler(0, 180, 0));
                    copy.transform.localScale =
                        new Vector3(1 / board.transform.lossyScale.x, 1 / board.transform.lossyScale.y,
                                    1 / board.transform.lossyScale.z);
                }
                board.transform.Find("Reverse face lettering").GetComponent<Renderer>().sharedMaterial = material;
                count++;
            }
            report.Add("Corrected " + count + " camp/survey signs with readable front and rear lettering.");
            Save("Readable camp signs 45");
        }
    }
}
