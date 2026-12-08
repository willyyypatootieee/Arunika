using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed class XRFieldOverlay : MonoBehaviour
    {
        public MountainPlayer player;
        public Text text;
        float next;
        void Update()
        {
            if (player == null || text == null || Time.unscaledTime < next)
                return;
            next = Time.unscaledTime + .25f;
            text.enabled = player.showHUD;
            text.text = "ARUNIKA · " + (player.environment != null ? player.environment.CurrentRegion : "Trail") +
                        "\n" + $"{player.Position.y+1150:F0} m  ·  Cave {CaveExpedition.Stage}/3\n" +
                        "A jump · B crouch · grip & move logs\n" + HikingDiscovery.LastMessage;
        }
    }
}
