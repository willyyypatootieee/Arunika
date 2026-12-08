using UnityEngine;
using UnityEngine.Rendering;

namespace HikingWorld
{
    /// <summary>Authored skinned variants share one Creative Characters skeleton.</summary>
    public sealed class HikingCharacter : MonoBehaviour
    {
        public GameObject[] outfits, hairstyles, faces;
        public bool loadPlayerProfile;
        public int outfit, hairstyle, face;
        [Range(150, 190)] public float heightCentimeters = 170;
        public const string ProfileKey = "Arunika.Character.";
        Vector3 authoredScale;
        void OnEnable()
        {
            if (authoredScale == Vector3.zero)
                authoredScale = transform.localScale;
        }
        void Awake()
        {
            if (loadPlayerProfile)
                Load();
            else
                Apply();
        }
        public void Load()
        {
            outfit = PlayerPrefs.GetInt(ProfileKey + "Outfit", 0);
            hairstyle = PlayerPrefs.GetInt(ProfileKey + "Hair", 0);
            face = PlayerPrefs.GetInt(ProfileKey + "Face", 0);
            heightCentimeters = PlayerPrefs.GetFloat(ProfileKey + "HeightCm", 170);
            Apply();
        }
        public void Save()
        {
            PlayerPrefs.SetInt(ProfileKey + "Outfit", outfit);
            PlayerPrefs.SetInt(ProfileKey + "Hair", hairstyle);
            PlayerPrefs.SetInt(ProfileKey + "Face", face);
            PlayerPrefs.SetFloat(ProfileKey + "HeightCm", heightCentimeters);
            PlayerPrefs.Save();
        }
        public void CycleOutfit()
        {
            outfit = (outfit + 1) % outfits.Length;
            Apply();
        }
        public void CycleHair()
        {
            hairstyle = (hairstyle + 1) % hairstyles.Length;
            Apply();
        }
        public void CycleFace()
        {
            face = (face + 1) % faces.Length;
            Apply();
        }
        public void Apply()
        {
            heightCentimeters = Mathf.Clamp(heightCentimeters, 150, 190);
            if (authoredScale == Vector3.zero)
                authoredScale = transform.localScale;
            transform.localScale = authoredScale * (heightCentimeters / 170f);
            Activate(outfits, ref outfit);
            Activate(hairstyles, ref hairstyle);
            Activate(faces, ref face);
        }
        static void Activate(GameObject[] options, ref int selected)
        {
            if (options == null || options.Length == 0)
                return;
            selected = Mathf.Clamp(selected, 0, options.Length - 1);
            for (int i = 0; i < options.Length; i++)
                if (options[i] != null)
                    options[i].SetActive(i == selected);
        }
        public void FirstPersonHead()
        {
            // Outfit names vary. Retain rig, shadows and collision physics.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
