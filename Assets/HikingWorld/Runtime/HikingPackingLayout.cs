using UnityEngine;

namespace HikingWorld
{
    /// <summary>Shared geometric packing rules. Distances are in compartment-local metres.</summary>
    public static class HikingPackingLayout
    {
        public const float Radius = .05f;
        public static bool Fits(Vector2 point, int moving, Vector2[] occupied)
        {
            if (float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y)) return false;
            if (Mathf.Abs(point.x) > .205f || Mathf.Abs(point.y) > .13f) return false;
            for (int i = 0; i < occupied.Length; i++)
                if (i != moving && (point - occupied[i]).sqrMagnitude < Radius * Radius * 4) return false;
            return true;
        }
        public static string Key(HikingInteractable item)
        {
            return string.IsNullOrEmpty(item.PackingIdentity) ? HierarchyKey(item) : item.PackingIdentity;
        }
        public static string HierarchyKey(HikingInteractable item)
        {
            string path = "";
            for (var t = item.transform; t != null; t = t.parent)
                path = "/" + t.name + "[" + t.GetSiblingIndex() + "]" + path;
            return "Arunika.Packing.v1." + item.gameObject.scene.path + path;
        }
        public static void Save(HikingInteractable item, Vector2 point, float angle)
        {
            string key = Key(item);
            PlayerPrefs.SetFloat(key + ".x", point.x); PlayerPrefs.SetFloat(key + ".y", point.y);
            PlayerPrefs.SetFloat(key + ".angle", angle);
        }
        public static bool Load(HikingInteractable item, out Vector2 point, out float angle)
        {
            string key = Key(item);
            point = new Vector2(PlayerPrefs.GetFloat(key + ".x"), PlayerPrefs.GetFloat(key + ".y"));
            angle = PlayerPrefs.GetFloat(key + ".angle");
            return PlayerPrefs.HasKey(key + ".x");
        }
    }
}
