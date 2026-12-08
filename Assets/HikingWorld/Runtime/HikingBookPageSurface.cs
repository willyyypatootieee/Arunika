using UnityEngine;

namespace HikingWorld
{
    /// <summary>
    /// Texture and picking adapter for the imported morphing paper. Picking uses the baked
    /// triangles and their original UVs, not a rigid plane or a bounds approximation.
    /// The owner controls when to refresh geometry and when to render its shared page UI.
    /// </summary>
    public sealed class HikingBookPageSurface : MonoBehaviour
    {
        SkinnedMeshRenderer paper;
        Mesh baked;
        readonly System.Collections.Generic.List<Vector3> vertices = new System.Collections.Generic.List<Vector3>(8);
        readonly System.Collections.Generic.List<Vector2> uv = new System.Collections.Generic.List<Vector2>(8);
        int[] triangles;
        MaterialPropertyBlock properties;
        MaterialPropertyBlock originalProperties;
        bool ready;

        public void Initialize(SkinnedMeshRenderer renderer, RenderTexture texture)
        {
            Release();
            if (renderer == null || renderer.sharedMesh == null || texture == null) return;
            paper = renderer;
            baked = new Mesh { name = "Arunika baked paper picking surface" };
            baked.MarkDynamic();
            renderer.sharedMesh.GetUVs(0, uv);
            triangles = renderer.sharedMesh.triangles;
            properties = new MaterialPropertyBlock();
            originalProperties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(originalProperties);
            renderer.GetPropertyBlock(properties);
            // Support both URP and the imported glTF material without cloning a material.
            properties.SetTexture("_BaseMap", texture);
            properties.SetTexture("_MainTex", texture);
            properties.SetTexture("_BaseColorTexture", texture);
            renderer.SetPropertyBlock(properties);
            RefreshGeometry();
        }

        public void RefreshGeometry()
        {
            ready = false;
            if (paper == null || baked == null) return;
            paper.BakeMesh(baked);
            baked.GetVertices(vertices);
            ready = uv.Count == vertices.Count && triangles != null;
        }
        public void SetPrints(Texture front,Texture back,bool turning)
        {
            if(paper==null || properties==null) return;
            properties.SetTexture("_BaseMap",front);
            properties.SetTexture("_BackMap",back);
            properties.SetFloat("_Turning",turning?1:0);
            paper.SetPropertyBlock(properties);
        }
        public Vector3 SampleWorldCenter()
        {
            RefreshGeometry();
            Vector3 center=Vector3.zero;
            foreach(var vertex in vertices) center+=vertex;
            return paper.transform.TransformPoint(center/Mathf.Max(1,vertices.Count));
        }
        public void SetPrintSides(bool frontRight,bool backRight)
        {
            if(paper==null || properties==null) return;
            properties.SetFloat("_RightPage",frontRight?1:0);
            properties.SetFloat("_BackRightPage",backRight?1:0);
            paper.SetPropertyBlock(properties);
        }

        public bool TryGetWorldPoint(Vector2 textureUV, out Vector3 point)
        {
            point = default;
            if (!ready) return false;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector2 e = uv[b] - uv[a], f = uv[c] - uv[a], p = textureUV - uv[a];
                float determinant = e.x * f.y - e.y * f.x;
                if (Mathf.Abs(determinant) < .000001f) continue;
                float u = (p.x * f.y - p.y * f.x) / determinant;
                float v = (e.x * p.y - e.y * p.x) / determinant;
                if (u < 0 || v < 0 || u + v > 1) continue;
                point = paper.transform.TransformPoint(vertices[a] * (1-u-v) + vertices[b] * u + vertices[c] * v);
                return true;
            }
            return false;
        }

        /// <summary>Returns the closest physical sheet hit. Compare distance with scene occluders.</summary>
        public bool Raycast(Ray ray, float maxDistance, out Vector2 textureUV, out float distance)
        {
            textureUV = default;
            distance = maxDistance;
            if (!ready || paper == null || !paper.enabled || !paper.gameObject.activeInHierarchy) return false;
            // Do not normalize the local direction: keeping its scale preserves world ray distance.
            Vector3 origin = paper.transform.InverseTransformPoint(ray.origin);
            Vector3 direction = paper.transform.InverseTransformVector(ray.direction.normalized);
            bool hit = false;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 edge1 = vertices[b] - vertices[a], edge2 = vertices[c] - vertices[a];
                Vector3 p = Vector3.Cross(direction, edge2);
                float determinant = Vector3.Dot(edge1, p);
                // Two-sided paper: the back of a turning sheet is still a physical surface.
                if (Mathf.Abs(determinant) < 1e-8f) continue;
                float inverse = 1 / determinant;
                Vector3 offset = origin - vertices[a];
                float u = Vector3.Dot(offset, p) * inverse;
                if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(offset, edge1);
                float v = Vector3.Dot(direction, q) * inverse;
                if (v < 0 || u + v > 1) continue;
                float t = Vector3.Dot(edge2, q) * inverse;
                if (t < 0 || t >= distance) continue;
                distance = t;
                textureUV = uv[a] * (1 - u - v) + uv[b] * u + uv[c] * v;
                hit = true;
            }
            return hit;
        }

        void Release()
        {
            ready = false;
            if (paper != null && properties != null) paper.SetPropertyBlock(originalProperties);
            if (baked != null)
            {
                if (Application.isPlaying) Destroy(baked);
                else DestroyImmediate(baked);
            }
            baked = null;
            paper = null;
        }

        void OnDestroy() { Release(); }
    }
}
