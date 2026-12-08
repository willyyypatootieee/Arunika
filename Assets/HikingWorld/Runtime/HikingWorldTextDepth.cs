using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Legacy TextMesh font shaders otherwise draw over opaque equipment.</summary>
    public sealed class HikingWorldTextDepth : MonoBehaviour
    {
        readonly Dictionary<Material,Material> materials = new Dictionary<Material,Material>();
        readonly Dictionary<Renderer,Material> originals = new Dictionary<Renderer,Material>();
        public int CorrectedCount => originals.Count;
        void Start()
        {
            var shader=Shader.Find("Arunika/Depth Tested World Text");
            if(shader==null) return;
            foreach(var text in FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var renderer=text.GetComponent<Renderer>();
                if(renderer==null || renderer.sharedMaterial==null) continue;
                var original=renderer.sharedMaterial;
                if(!materials.TryGetValue(original,out var material))
                {
                    material=new Material(shader) { name=original.name+" (world depth)", mainTexture=original.mainTexture };
                    if(original.HasProperty("_Color")) material.SetColor("_Color",original.GetColor("_Color"));
                    materials.Add(original,material);
                }
                originals.Add(renderer,original);
                renderer.sharedMaterial=material;
            }
        }
        void OnDestroy()
        {
            foreach(var pair in originals) if(pair.Key!=null) pair.Key.sharedMaterial=pair.Value;
            foreach(var material in materials.Values) Destroy(material);
        }
    }
}
