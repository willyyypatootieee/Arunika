using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HikingWorld
{
    [ExecuteAlways]
    public sealed class RegionalVegetation : MonoBehaviour
    {
        [Serializable]
        public sealed class DrawBatch
        {
            public Mesh mesh;
            public Material[] materials;
            public Matrix4x4[] matrices;
            public int level;
        }
        public Bounds worldBounds;
        public DrawBatch[] batches;
        public bool groundCover;
        [Tooltip("Optional per-region limit, before the quality multiplier. Zero uses the default.")]
        public float drawDistance;
        public Vector2 lodDistances = new Vector2(35, 110);
        public static float DistanceMultiplier = 1;
        public static float DensityMultiplier = 1;
        public static int VisibleRegions { get; private set; }
        public static int DrawCalls { get; private set; }
        public static int VisibleInstances { get; private set; }
        static readonly Plane[] planes = new Plane[6];
        static readonly Unity.Profiling.ProfilerMarker renderMarker = new Unity.Profiling.ProfilerMarker("Arunika.Vegetation.RenderAll");
        static readonly HashSet<RegionalVegetation> regions = new HashSet<RegionalVegetation>();
        readonly Matrix4x4[][] treeLods = new Matrix4x4[3][];
        readonly int[] treeCounts = new int[3];
        Camera lodCamera;
        Vector3 lodEye;
        float nextLodUpdate, cachedRange, cachedDensity;
        void OnEnable()
        {
            if (regions.Count == 0)
                RenderPipelineManager.beginCameraRendering += RenderAll;
            regions.Add(this);
        }
        void OnDisable()
        {
            regions.Remove(this);
            if (regions.Count == 0)
                RenderPipelineManager.beginCameraRendering -= RenderAll;
        }
        static void RenderAll(ScriptableRenderContext context, Camera camera)
        {
            if (camera == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection)
                return;
            using (renderMarker.Auto())
            {
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            VisibleRegions = DrawCalls = VisibleInstances = 0;
            foreach (var region in regions)
                if (region != null)
                    region.Render(camera);
            }
        }
        void Render(Camera camera)
        {
            if (batches == null || (camera.cullingMask & (1 << gameObject.layer)) == 0)
                return;
            float distance =
                (camera.transform.position - worldBounds.ClosestPoint(camera.transform.position)).magnitude;
            float range = (drawDistance > 0 ? drawDistance : groundCover ? 95 : 720) * DistanceMultiplier;
            if (distance > range)
                return;
            if (!GeometryUtility.TestPlanesAABB(planes, worldBounds))
                return;
            VisibleRegions++;
            if (!groundCover)
            {
                RenderTrees(camera, range);
                return;
            }
            int level = distance < lodDistances.x * DistanceMultiplier   ? 0
                        : distance < lodDistances.y * DistanceMultiplier ? 1
                                                                         : 2;
            foreach (var batch in batches)
            {
                if (batch.level != level || batch.mesh == null || batch.matrices == null || batch.matrices.Length == 0)
                    continue;
                if (batch.materials == null)
                    continue;
                int count =
                    Mathf.Clamp(Mathf.CeilToInt(batch.matrices.Length * (distance < 25 ? 1 : DensityMultiplier)), 1,
                                Mathf.Min(1023, batch.matrices.Length));
                VisibleInstances += count;
                for (int i = 0; i < Mathf.Min(batch.mesh.subMeshCount, batch.materials.Length); i++)
                {
                    if (batch.materials[i] == null)
                        continue;
                    DrawCalls++;
                    Graphics.DrawMeshInstanced(batch.mesh, i, batch.materials[i], batch.matrices, count, null,
                                               ShadowCastingMode.Off, true, gameObject.layer, camera,
                                               LightProbeUsage.Off);
                }
            }
        }
        void RenderTrees(Camera camera, float range)
        {
            if(batches.Length==0 || batches[0]==null) return;
            // Select each tree, not the whole 64m cell: a nearby cell previously forced
            // every tree in it to use the expensive near mesh and produced large LOD pops.
            var source = batches[0].matrices;
            if (source == null)
                return;
            var eye = camera.transform.position;
            // Reuse instance classification while the view stays nearby. Frustum
            // and region-distance culling above still run for every camera/frame.
            bool rebuild = !Application.isPlaying || lodCamera != camera || Time.unscaledTime >= nextLodUpdate ||
                (eye-lodEye).sqrMagnitude > 1 || cachedRange != range || cachedDensity != DensityMultiplier;
            if (rebuild)
            {
            lodCamera = camera; lodEye = eye; cachedRange = range; cachedDensity = DensityMultiplier;
            nextLodUpdate = Time.unscaledTime + .15f;
            for (int l = 0; l < 3; l++)
            {
                treeCounts[l] = 0;
                if (treeLods[l] == null || treeLods[l].Length != source.Length)
                    treeLods[l] = new Matrix4x4[source.Length];
            }
            for (int j = 0; j < source.Length; j++)
            {
                var matrix = source[j];
                Vector3 p = matrix.GetColumn(3);
                float d = (new Vector2(p.x - eye.x, p.z - eye.z)).sqrMagnitude;
                if (d > range * range)
                    continue;
                if (d > 625 && (j * 0.61803398875f) % 1 > DensityMultiplier)
                    continue;
                // Existing crossed-card impostors replace mid-distance full meshes.
                // Preserve close silhouettes and every instance's authored collider.
                float near = Mathf.Min(lodDistances.x,12) * DistanceMultiplier, mid = Mathf.Min(lodDistances.y,38) * DistanceMultiplier;
                int l = d < near * near ? 0 : d < mid * mid ? 1 : 2;
                treeLods[l][treeCounts[l]++] = matrix;
            }
            }
            foreach (var batch in batches)
            {
                int l = batch.level;
                if (l < 0 || l > 2 || batch.mesh == null || batch.materials == null)
                    continue;
                int count = treeCounts[l];
                if (count == 0)
                    continue;
                VisibleInstances += count;
                for (int s = 0; s < Mathf.Min(batch.mesh.subMeshCount, batch.materials.Length); s++)
                {
                    if (batch.materials[s] == null)
                        continue;
                    DrawCalls++;
                    Graphics.DrawMeshInstanced(batch.mesh, s, batch.materials[s], treeLods[l], Mathf.Min(count, 1023),
                                               null, ShadowCastingMode.Off, true, gameObject.layer, camera,
                                               LightProbeUsage.Off);
                }
            }
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(worldBounds.center, worldBounds.size);
        }
    }
}
