using UnityEngine;

namespace HikingWorld
{
    [RequireComponent(typeof(MountainPlayer))]
    public sealed class HikingHUD : MonoBehaviour
    {
        MountainPlayer player;
        HikingInput input;
        Vector2 scroll;
        GUIStyle heading, body, caption, button;
        readonly Color ink = new Color(.035f, .065f, .055f, .86f);
        readonly Color accent = new Color(.81f, .75f, .52f);
        string lastMessage;
        float messageUntil;
        void Awake()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
        }
        void Update()
        {
            if (lastMessage == HikingDiscovery.LastMessage)
                return;
            lastMessage = HikingDiscovery.LastMessage;
            messageUntil = Time.unscaledTime + 6;
        }
        static void Panel(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void OnGUI()
        {
            if (GetComponent<HikingSettingsHUD>() != null)
                return;
            if (player == null || player.ActiveMode != "Desktop Debug" || (!player.showHUD && !player.TravelMenu) ||
                input != null && input.blockGameplay)
                return;
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
                body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
                caption = new GUIStyle(body) { fontSize = 11 };
                button = new GUIStyle(GUI.skin.button) { fontSize = 14, alignment = TextAnchor.MiddleLeft,
                                                         padding = new RectOffset(16, 8, 5, 5) };
            }
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Clamp(Screen.height / 900f, .65f, 1.6f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            if (player.showHUD)
            {
                Panel(new Rect(28, 28, 272, 108), ink);
                Panel(new Rect(28, 28, 3, 108), accent);
                GUI.color = accent;
                GUI.Label(new Rect(45, 38, 240, 18), "A R U N I K A  /  TRAIL JOURNAL", caption);
                GUI.color = Color.white;
                GUI.Label(new Rect(45, 59, 240, 26),
                          player.environment != null ? player.environment.CurrentRegion : "Mountain trail", heading);
                GUI.Label(new Rect(45, 88, 240, 18),
                          $"{player.Position.y+1150:F0} m    ·    {HikingDiscovery.Discoveries} discoveries", caption);
                GUI.Label(new Rect(45, 109, 240, 18),
                          (player.IsCrouched ? "CROUCHED" : "HIKING") + "    /    CAVE " + CaveExpedition.Stage +
                              " / 3",
                          caption);
                if (!player.TravelMenu && !player.InventoryOpen)
                {
                    Panel(new Rect(width * .5f - 2, height * .5f - 2, 4, 4), new Color(1, 1, 1, .65f));
                    string prompt = player.InteractionText;
                    bool touch = input != null && input.TouchControls;
                    if (touch)
                        prompt = prompt.Replace("E ", "USE · ")
                                     .Replace("R/F push/pull", "PUSH / PULL")
                                     .Replace("R push · F pull · E release", "PUSH / PULL · USE release");
                    float promptY = touch ? height * .64f : height - 130;
                    float promptWidth = Mathf.Min(470, width - 48);
                    if (!string.IsNullOrEmpty(prompt))
                    {
                        Panel(new Rect((width - promptWidth) * .5f, promptY, promptWidth, 54), ink);
                        GUI.Label(new Rect((width - promptWidth) * .5f + 16, promptY + 10, promptWidth - 32, 42),
                                  prompt, body);
                    }
                    else if (Time.unscaledTime < messageUntil)
                    {
                        Panel(new Rect(width * .5f - 270, height - 140, 540, 60), ink);
                        GUI.Label(new Rect(width * .5f - 252, height - 130, 504, 46), lastMessage, body);
                    }
                    if (!touch)
                    {
                        GUI.color = new Color(1, 1, 1, .65f);
                        GUI.Label(new Rect(28, height - 37, width - 56, 22),
                                  "WASD walk   SHIFT brisk   SPACE jump   CTRL / C crouch   E use   R / F push-pull  " +
                                      " F2 journal",
                                  caption);
                        GUI.color = Color.white;
                    }
                }
            }
            if (player.TravelMenu)
            {
                float panelWidth = Mathf.Min(480, width - 56), panelHeight = Mathf.Min(680, height - 80),
                      x = (width - panelWidth) * .5f;
                Panel(new Rect(x, 40, panelWidth, panelHeight), ink);
                Panel(new Rect(x, 40, panelWidth, 3), accent);
                GUI.Label(new Rect(x + 24, 61, panelWidth - 48, 30), "FIELD JOURNAL", heading);
                GUI.Label(new Rect(x + 24, 95, panelWidth - 48, 36), "Choose a destination · F2 returns to the trail",
                          caption);
                scroll = GUI.BeginScrollView(new Rect(x + 18, 135, panelWidth - 36, panelHeight - 117), scroll,
                                             new Rect(0, 0, panelWidth - 58, player.landmarks.Length * 43));
                for (int i = 0; i < player.landmarks.Length; i++)
                    if (GUI.Button(new Rect(0, i * 43, panelWidth - 62, 36), $"{i+1:00}    {player.landmarks[i].name}",
                                   button))
                    {
                        player.Travel(i);
                        player.ToggleTravel();
                    }
                GUI.EndScrollView();
            }
            GUI.color = Color.white;
            GUI.matrix = previous;
        }
    }
}
