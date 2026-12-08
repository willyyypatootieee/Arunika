using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Session objective state, separate from UI and scene interaction targets.</summary>
    [RequireComponent(typeof(HikingClock), typeof(MountainPlayer))]
    public sealed class HikingExpedition : MonoBehaviour
    {
        public Transform sunriseViewpoint, summit;
        public int litterGoal = 5, wildlifeGoal = 3;
        public bool HasWater { get; private set; }
        public bool HasLight { get; private set; }
        public bool SunriseSeen { get; private set; }
        public bool SummitReached { get; private set; }
        public float SunriseSeconds { get; private set; }
        public bool Prepared => HasWater && HasLight;
        public int LitterCount => litter.Count;
        public int WildlifeCount => wildlife.Count;
        public bool BridgeSurveyed => bridgeEnds.Count >= 2;
        public bool CaveVisited { get; private set; }
        readonly HashSet<ExpeditionTask> litter = new HashSet<ExpeditionTask>();
        readonly HashSet<ExpeditionTask> wildlife = new HashSet<ExpeditionTask>();
        readonly HashSet<ExpeditionTask> bridgeEnds = new HashSet<ExpeditionTask>();
        MountainPlayer player;
        HikingClock clock;
        HikingSettings settings;
        public string Objective => SummitReached ? "Summit reached · expedition complete"
                                   : SunriseSeen ? "Follow the ridge to the summit"
                                   : !Prepared   ? "Prepare at Basecamp · water + a working torch"
                                                 : "Watch sunrise at Sunrise Spur · 05:45–06:30";
        public string Journal =>
            "EXPEDITION / DAY " + clock.Day + "\n" + Mark(HasWater) + " Drink from your water bottle\n" +
            Mark(HasLight) + " Switch on a portable torch or lantern\n" + Mark(SunriseSeen) +
            " Watch tomorrow's sunrise at Sunrise Spur\n" + Mark(SummitReached) + " Finish the climb at Summit\n\n" +
            "OPTIONAL TRAIL TASKS\n" + Mark(LitterCount >= litterGoal) +
            $" Leave no trace · {LitterCount}/{litterGoal} bottles collected\n" + Mark(WildlifeCount >= wildlifeGoal) +
            $" Wildlife notes · {WildlifeCount}/{wildlifeGoal} animals observed\n" + Mark(BridgeSurveyed) +
            $" Survey Telaga Arunika · {bridgeEnds.Count}/2 bridge ends\n" + Mark(CaveVisited) +
            " Find the shelter inside Gua Embun\n\n" +
            ("Camp rest signs: rest until 04:45 or wait until 05:45.\nSunrise takes 10 seconds of watching the " +
             "eastern " + "sky.\n12 trail minutes pass per real minute; menus pause time.");
        static string Mark(bool done) => done ? "✓  " : "—  ";
        void Awake()
        {
            player = GetComponent<MountainPlayer>();
            clock = GetComponent<HikingClock>();
            settings = GetComponent<HikingSettings>();
        }
        void Update()
        {
            if (Time.deltaTime <= 0 || settings != null && settings.IsOpen)
                return;
            if (Prepared && !SunriseSeen && sunriseViewpoint != null && clock.Day >= 2 && clock.Hour >= 5.75f &&
                clock.Hour <= 6.5f)
            {
                Vector3 toEast = Vector3.ProjectOnPlane(player.ActiveCamera.transform.forward, Vector3.up).normalized;
                bool watching = Vector3.Distance(player.Position, sunriseViewpoint.position) < 24 &&
                                Vector3.Dot(toEast, Vector3.right) > .35f;
                SunriseSeconds = watching ? SunriseSeconds + Time.deltaTime : 0;
                if (SunriseSeconds >= 10)
                {
                    SunriseSeen = true;
                    HikingDiscovery.Notify("Sunrise recorded · follow the ridge to Summit.");
                }
            }
            else if (!SunriseSeen)
                SunriseSeconds = 0;
            if (SunriseSeen && !SummitReached && summit != null &&
                Vector3.Distance(player.Position, summit.position) < 18)
            {
                SummitReached = true;
                HikingDiscovery.Notify("Gunung Arunika · sunrise to summit complete.");
            }
        }
        public void RecordEquipment(HikingInteractable item)
        {
            if (item.description == "Water bottle")
                HasWater = true;
            if (item.lamp != null && item.IsOn)
                HasLight = true;
        }
        public void CollectLitter(ExpeditionTask id)
        {
            if (litter.Add(id))
                HikingDiscovery.Notify($"Leave no trace · {LitterCount}/{litterGoal} bottles packed out.");
        }
        public void ObserveAnimal(ExpeditionTask id)
        {
            if (wildlife.Add(id))
                HikingDiscovery.Notify($"Wildlife notes · {WildlifeCount}/{wildlifeGoal} different animals recorded.");
        }
        public void SurveyBridge(ExpeditionTask id)
        {
            if (bridgeEnds.Add(id))
                HikingDiscovery.Notify(BridgeSurveyed ? "Telaga Arunika bridge survey complete."
                                                      : "Bridge survey · cross the lake and inspect the other end.");
        }
        public void VisitCave()
        {
            CaveVisited = true;
            HikingDiscovery.Notify("Gua Embun shelter found · cave field note complete.");
        }
        public void RestUntil(float hour)
        {
            if (settings != null && settings.IsOpen)
                return;
            clock.AdvanceToHour(hour);
            GetComponent<HikingVitals>()?.Recover();
            HikingDiscovery.Notify("Camp rest complete · " + clock.Display + ". " +
                                   (hour < 5 ? "Pack your torch and head to Sunrise Spur."
                                             : "Face east at Sunrise Spur to watch the dawn."));
        }
    }
}
