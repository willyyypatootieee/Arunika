using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>
    /// Small diegetic label for equipment. It follows the item, always faces the active view,
    /// and deliberately has no raycaster: it describes interaction without becoming another UI target.
    /// </summary>
    [RequireComponent(typeof(HikingInteractable))]
    public sealed class HikingWorldPrompt : MonoBehaviour
    {
        HikingInteractable item;
        MountainPlayer player;
        Canvas canvas;
        Text caption;
        string desktopCaption, xrCaption;
        HikingBackpack backpack;

        void Awake()
        {
            item = GetComponent<HikingInteractable>();
            backpack = GetComponent<HikingBackpack>();
            desktopCaption = item.description.ToUpperInvariant() + "\n" + (item.description == "Backpack" ? "E · PAKAI RANSEL" : "E · AMBIL");
            xrCaption = item.description.ToUpperInvariant() + "\nGRIP · AMBIL";
            // The Senter has one clear control path after pickup (L / activation). Its world label
            // duplicated the reticle prompt and visually collided with the HUD, so it intentionally has none.
            if (!item.hotbarItem)
                Build();
        }

        void Build()
        {
            var root = new GameObject("Equipment prompt", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.up * .28f;
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 54);
            root.transform.localScale = Vector3.one * .0015f;

            var background = new GameObject("Prompt background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            var backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color(.018f, .035f, .03f, .86f);

            var text = new GameObject("Prompt text", typeof(RectTransform), typeof(Text));
            text.transform.SetParent(root.transform, false);
            var textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8, 4);
            textRect.offsetMax = new Vector2(-8, -4);
            caption = text.GetComponent<Text>();
            caption.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.fontSize = 15;
            caption.fontStyle = FontStyle.Bold;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = new Color(.98f, .88f, .62f);
            caption.raycastTarget = false;
        }

        void LateUpdate()
        {
            if (player == null)
                player = FindAnyObjectByType<MountainPlayer>();
            if (item.hotbarItem || player == null || player.ActiveCamera == null || canvas == null)
                return;

            bool worn = backpack != null && backpack.IsWorn;
            bool held = player.HeldItem == item;
            Vector3 toItem = transform.position - player.ActiveCamera.transform.position;
            bool closeEnough = toItem.sqrMagnitude <= 7.3f;
            bool inView = Vector3.Dot(player.ActiveCamera.transform.forward, toItem.normalized) > .78f;
            canvas.gameObject.SetActive(closeEnough && inView && !worn && !held && !player.InventoryOpen && !player.ReadingScroll && Time.timeScale>0);
            if (!canvas.gameObject.activeSelf)
                return;

            var view = player.ActiveCamera.transform;
            canvas.transform.rotation = Quaternion.LookRotation(canvas.transform.position - view.position, Vector3.up);
            string value = player.XRActive ? xrCaption : desktopCaption;
            if (caption.text != value) caption.text = value;
        }
    }
}
