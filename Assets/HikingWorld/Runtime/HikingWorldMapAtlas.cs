using UnityEngine;

namespace HikingWorld
{
    /// <summary>One north-up surveyed image and its exact XZ bounds, shared by every map surface.</summary>
    public sealed class HikingWorldMapAtlas : ScriptableObject
    {
        public Texture2D image;
        public Vector2 minimum, maximum;
        public static HikingWorldMapAtlas Load() => Resources.Load<HikingWorldMapAtlas>("ArunikaWorldMap");
    }
}
