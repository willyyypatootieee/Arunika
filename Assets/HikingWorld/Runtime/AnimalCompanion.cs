using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(HikingAction))]
    public sealed class AnimalCompanion : MonoBehaviour
    {
        public string animalName = "Rusa";
        public WildlifeAgent wildlife;
        public TextMesh label;
        public int Affection { get; private set; }
        public bool Following { get; private set; }
        float nextLabel;
        void OnEnable()
        {
            GetComponent<HikingAction>().onUse.AddListener(Pet);
        }
        void OnDisable()
        {
            GetComponent<HikingAction>().onUse.RemoveListener(Pet);
        }
        public void Pet()
        {
            Affection = Mathf.Min(5, Affection + 1);
            Following = Affection >= 3;
            if (wildlife != null)
                wildlife.Befriend(Following);
            HikingDiscovery.Notify(Following ? animalName + " trusts you and will follow nearby"
                                             : animalName + " enjoyed being petted · trust " + Affection + " / 3");
        }
        void LateUpdate()
        {
            if (label == null || wildlife == null || wildlife.player == null || Time.unscaledTime < nextLabel)
                return;
            nextLabel = Time.unscaledTime + .1f;
            float d = Vector3.Distance(transform.position, wildlife.player.Position);
            label.gameObject.SetActive(d < 5);
            if (d >= 5)
                return;
            label.text = animalName + "\n" +
                         (Following       ? "Companion · following"
                          : Affection > 0 ? "Trust " + Affection + " / 3 · pet again"
                                          : "E / XR select · pet");
            label.transform.rotation = Quaternion.LookRotation(label.transform.position - wildlife.player.Position);
        }
    }
}
