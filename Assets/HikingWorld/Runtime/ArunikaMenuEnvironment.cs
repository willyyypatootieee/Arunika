using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Small unlit VR landing environment; no terrain, real-time shadows or extra scene load.</summary>
    public sealed class ArunikaMenuEnvironment : MonoBehaviour
    {
        readonly List<Material> materials = new List<Material>();
        Material Material(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            materials.Add(material);
            return material;
        }

        void Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = label;
            part.transform.SetParent(transform, false);
            part.transform.position = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            part.GetComponent<Renderer>().receiveShadows = false;
            Destroy(part.GetComponent<Collider>());
        }

        public void Build(Camera eye)
        {
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(.018f, .035f, .065f);
            var center = eye.transform.position;
            center.y = eye.transform.position.y - 1.65f;
            var earth = Material(new Color(.055f, .075f, .068f));
            var mountain = Material(new Color(.035f, .065f, .085f));
            var farMountain = Material(new Color(.065f, .095f, .13f));
            var pine = Material(new Color(.025f, .055f, .043f));
            var wood = Material(new Color(.12f, .085f, .055f));
            var glow = Material(new Color(1f, .65f, .22f));
            Shape("Basecamp clearing", PrimitiveType.Cylinder, center - Vector3.up * .15f,
                new Vector3(180, .15f, 180), earth);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2 / 24;
                var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                float height = 12 + (i * 7 % 13);
                var peak = center + direction * (48 + i % 3 * 9);
                Shape("Distant mountain", PrimitiveType.Sphere, peak,
                    new Vector3(25, height, 25), i % 2 == 0 ? mountain : farMountain);
                if (i % 3 == 0) continue;
                var tree = center + direction * (9 + i % 5 * 2);
                Shape("Pine trunk", PrimitiveType.Cylinder, tree + Vector3.up * 1.3f,
                    new Vector3(.25f, 1.3f, .25f), wood);
                for (int tier = 0; tier < 3; tier++)
                    Shape("Pine canopy", PrimitiveType.Sphere, tree + Vector3.up * (2 + tier * .7f),
                        new Vector3(2.2f - tier * .5f, 1.6f, 2.2f - tier * .5f), pine);
            }
            Shape("Moon", PrimitiveType.Sphere, center + new Vector3(-30, 33, 45), Vector3.one * 2.5f,
                Material(new Color(.72f, .80f, .86f)));
            foreach (float side in new[] { -1f, 1f })
            {
                var lantern = center + new Vector3(side * 2, 0, 1.5f);
                Shape("Trail lantern post", PrimitiveType.Cylinder, lantern + Vector3.up * .5f,
                    new Vector3(.08f, .5f, .08f), wood);
                Shape("Trail lantern", PrimitiveType.Cube, lantern + Vector3.up * 1.05f,
                    new Vector3(.16f, .25f, .16f), glow);
            }
        }

        void OnDestroy()
        {
            foreach (var material in materials) Destroy(material);
        }
    }
}
