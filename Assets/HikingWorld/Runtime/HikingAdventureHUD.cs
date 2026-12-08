using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        Text adventureCompass, equipmentState;
        RectTransform adventureCompassPlate;
        RectTransform miniMapPlate;
        RectTransform adventureStamina;
        RectTransform adventureHotbar, adventureEquipmentState;
        readonly RectTransform[] adventureShortcutRects = new RectTransform[4];
        RectTransform cleanObjective, cleanIdentity, cleanStamina;
        HikingAnimatedEquipment torchEquipment;
        float nextEquipmentSearch;
        CanvasGroup pickupGroup;
        float nextNavigationRefresh;
        static readonly string[] CompassBearings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        void BuildAdventureHUD()
        {
            // Show only real game state: this project has stamina, not health or thirst meters.
            foreach (string name in new[] { "Location", "Clock plate", "Settings toggle", "Journal toggle",
                "Current objective", "Breathing", "Stamina track" })
            {
                var old = hud.transform.Find(name);
                if (old != null) old.gameObject.SetActive(false);
            }
            var oldHotbar = hud.transform.Find("Equipment hotbar").GetComponent<RectTransform>();
            adventureHotbar = oldHotbar;
            oldHotbar.anchoredPosition = new Vector2(0, 55);
            oldHotbar.GetComponent<Image>().sprite = null;
            oldHotbar.GetComponent<Image>().color = new Color(.035f, .11f, .105f, .94f);
            foreach (var text in oldHotbar.GetComponentsInChildren<Text>(true)) text.color = BookPaper;
            var promptPlate = hud.transform.Find("Interaction plate").GetComponent<RectTransform>();
            promptPlate.anchoredPosition = new Vector2(0, 119);
            promptPlate.GetComponent<Image>().sprite = null;
            promptPlate.GetComponent<Image>().color = new Color(.035f, .11f, .105f, .8f);
            promptPlate.sizeDelta=new Vector2(540,64);
            pickupGroup=promptPlate.gameObject.AddComponent<CanvasGroup>();
            pickupGroup.blocksRaycasts=false;
            var pickupAccent=Rect("Pickup accent",promptPlate,new Vector2(0,0),new Vector2(0,1),new Vector2(2,0),new Vector2(3,-14));
            Background(pickupAccent,Gold).raycastTarget=false;
            prompt.alignment=TextAnchor.MiddleCenter;
            prompt.rectTransform.sizeDelta=new Vector2(506,54);
            prompt.color = BookPaper;
            notice.color = BookPaper;
            var brand = AdventurePlate("Adventure identity", new Vector2(0, 1), new Vector2(139, -53), new Vector2(246, 76));
            cleanIdentity = brand;
            var logo = BookText(brand, "ARUNIKA", 25, new Vector2(0, 11), new Vector2(218, 32));
            logo.color = BookPaper;
            var region = BookText(brand, "", 12, new Vector2(0, -19), new Vector2(218, 22));
            region.color = Gold;
            regionLabel = region;
            var stamina = AdventurePlate("Adventure stamina", new Vector2(0, 1), new Vector2(139, -110), new Vector2(246, 28));
            cleanStamina = stamina;
            var track = Rect("Stamina fill area", stamina, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12, -12));
            adventureStamina = Rect("Stamina actual", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Background(adventureStamina, new Color(.57f, .70f, .30f)).raycastTarget = false;
            var compass = AdventurePlate("Adventure compass", new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(300, 38));
            adventureCompassPlate = compass;
            adventureCompass = BookText(compass, "", 16, Vector2.zero, new Vector2(280, 30));
            adventureCompass.color = BookPaper;
            compass.GetComponent<Image>().enabled=false;
            compass.GetComponent<Outline>().enabled=false;
            adventureCompass.raycastTarget=false;
            adventureCompass.fontSize=14;
            var compassShadow=adventureCompass.gameObject.AddComponent<Shadow>();
            compassShadow.effectColor=new Color(0,0,0,.8f);
            compassShadow.effectDistance=new Vector2(1,-1);
            miniMapPlate = AdventurePlate("Trail minimap", new Vector2(0, 0), new Vector2(96, 181), new Vector2(154, 154));
            miniMapPlate.gameObject.AddComponent<RectMask2D>();
            var miniDrawing = Rect("Minimap drawing", miniMapPlate, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14, -14));
            var miniMap = miniDrawing.gameObject.AddComponent<HikingRouteMap>();
            miniMap.player = player;
            miniMap.raycastTarget = false;
            var miniButton = miniMapPlate.gameObject.AddComponent<Button>();
            miniButton.targetGraphic = miniMapPlate.GetComponent<Image>();
            miniButton.targetGraphic.raycastTarget = true;
            miniButton.onClick.AddListener(OpenHeldScroll);
            BookText(miniMapPlate, "N", 12, new Vector2(0, 62), new Vector2(24, 20)).color = Gold;
            var objective = AdventurePlate("Adventure objective", Vector2.one, new Vector2(-160, -64), new Vector2(288, 98));
            cleanObjective = objective;
            var heading = BookText(objective, "TUJUAN SAAT INI", 12, new Vector2(0, 31), new Vector2(260, 22));
            heading.color = Gold;
            objectiveLabel = BookText(objective, "", 14, new Vector2(0, -8), new Vector2(260, 58));
            objectiveLabel.color = BookPaper;
            var state = AdventurePlate("Equipment status", new Vector2(1, 0), new Vector2(-155, 155), new Vector2(270, 38));
            adventureEquipmentState = state;
            equipmentState = BookText(state, "", 12, Vector2.zero, new Vector2(254, 30));
            equipmentState.color = BookPaper;
            string[] labels = { "PETA", "BUKU", "RANSEL", "OBOR" };
            UnityEngine.Events.UnityAction[] actions = { OpenHeldScroll, OpenPause, OpenBookInventory, ToggleAdventureTorch };
            for (int i = 0; i < labels.Length; i++)
            {
                var caption = Button("Adventure shortcut " + i, hud.transform, new Vector2(1, 0),
                    new Vector2(-244 + i * 61, 113), new Vector2(58, 36), labels[i], actions[i]);
                StyleBookButton(caption, false);
                caption.fontSize = 10;
                adventureShortcutRects[i] = caption.transform.parent.GetComponent<RectTransform>();
            }
        }
        void OpenHeldScroll()
        {
            var hotbar = player.GetComponent<HikingHotbar>();
            for (int i = 0; hotbar != null && i < HikingHotbar.SlotCount; i++)
            {
                var item = hotbar.Get(i);
                var equipment = item != null ? item.GetComponent<HikingAnimatedEquipment>() : null;
                if (equipment == null || equipment.kind != HikingAnimatedEquipment.EquipmentKind.ScrollMap) continue;
                hotbar.Select(i); equipment.SetOpen(!equipment.IsOpen); return;
            }
            HikingDiscovery.Notify("Ambil gulungan peta di meja perlengkapan terlebih dahulu");
        }
        RectTransform AdventurePlate(string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(name, hud.transform, anchor, anchor, position, size);
            Background(rect, new Color(.035f, .11f, .105f, .94f)).raycastTarget = false;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.66f, .50f, .25f, .85f);
            outline.effectDistance = new Vector2(1, -1);
            return rect;
        }
        void RefreshAdventureHUD()
        {
            if (adventureCompass == null) return;
            bool narrow = safe.rect.width < 850;
            adventureCompassPlate.anchoredPosition = new Vector2(0, narrow ? -158 : -30);
            adventureHotbar.localScale = Vector3.one * (narrow ? .88f : 1);
            adventureEquipmentState.anchoredPosition = new Vector2(-155, narrow ? 205 : 155);
            for (int i = 0; i < adventureShortcutRects.Length; i++)
                if (adventureShortcutRects[i] != null) adventureShortcutRects[i].anchoredPosition =
                    new Vector2(-244 + i * 61, narrow ? 163 : 113);
            // Navigation belongs in the book, not in six permanent HUD panels.
            cleanIdentity.gameObject.SetActive(false);
            cleanObjective.gameObject.SetActive(false);
            miniMapPlate.gameObject.SetActive(false);
            adventureEquipmentState.gameObject.SetActive(false);
            adventureHotbar.gameObject.SetActive(!input.TouchControls && !player.XRActive && player.HeldItem != null);
            cleanStamina.gameObject.SetActive(vitals != null && vitals.Stamina < .98f);
            cleanStamina.anchorMin = cleanStamina.anchorMax = new Vector2(.5f,0);
            cleanStamina.anchoredPosition = new Vector2(0,100);
            cleanStamina.sizeDelta = new Vector2(160,10);
            adventureCompassPlate.sizeDelta = new Vector2(narrow?290:440,50);
            adventureCompass.rectTransform.sizeDelta=adventureCompassPlate.sizeDelta;
            adventureCompassPlate.anchoredPosition = new Vector2(0,-30);
            for (int i = 0; i < adventureShortcutRects.Length; i++)
            {
                if (adventureShortcutRects[i] == null) continue;
                adventureShortcutRects[i].gameObject.SetActive(i == 1 || (input.TouchControls && i == 3));
                adventureShortcutRects[i].anchoredPosition = new Vector2(i == 1 ? -55 : -120, 66);
                adventureShortcutRects[i].sizeDelta = new Vector2(58,48);
            }
            if(Time.unscaledTime>=nextNavigationRefresh)
            {
                nextNavigationRefresh=Time.unscaledTime+.1f;
                float yaw = player.ActiveCamera != null ? Mathf.Repeat(player.ActiveCamera.transform.eulerAngles.y,360) : 0;
                Vector3 position=player.transform.position;
                adventureCompass.text = CompassBearings[Mathf.RoundToInt(yaw / 45) % 8] + "  " + (Mathf.RoundToInt(yaw)%360).ToString("000") + "°\n" +
                    "X " + position.x.ToString("F0") + "   Z " + position.z.ToString("F0") + "   Y " + position.y.ToString("F0") + " m";
            }
            adventureStamina.anchorMax = new Vector2(vitals != null ? vitals.Stamina : 1, 1);
            if (Time.unscaledTime >= nextEquipmentSearch)
            {
                nextEquipmentSearch = Time.unscaledTime + 2;
                if (cachedBackpack == null) cachedBackpack = FindAnyObjectByType<HikingBackpack>();
                if (torchEquipment == null)
                    foreach (var equipment in FindObjectsByType<HikingAnimatedEquipment>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (equipment.kind == HikingAnimatedEquipment.EquipmentKind.Torch) { torchEquipment = equipment; break; }
            }
            equipmentState.text = "OBOR " + (torchEquipment != null && torchEquipment.IsLit ? "MENYALA" : "MATI") +
                "  /  RANSEL " + (cachedBackpack != null && cachedBackpack.IsWorn ? "DIPAKAI" : "LEPAS");
            bool showPrompt=!player.InventoryOpen && !player.ReadingScroll && !string.IsNullOrWhiteSpace(player.InteractionText);
            if(pickupGroup!=null)
            {
                pickupGroup.alpha=Mathf.MoveTowards(pickupGroup.alpha,showPrompt?1:0,Time.unscaledDeltaTime*9);
                prompt.transform.parent.gameObject.SetActive(showPrompt || pickupGroup.alpha>0);
            }
            else prompt.transform.parent.gameObject.SetActive(showPrompt);
            prompt.fontSize=18;
            prompt.font=PixelFantasySkin.Font;
            var interaction = hud.transform.Find("Interaction plate");
            if (interaction != null) interaction.gameObject.SetActive(showPrompt);
        }
        void ToggleAdventureTorch()
        {
            // Do not remotely ignite an uncollected torch on the equipment table.
            var held = player.HeldItem != null ? player.HeldItem.GetComponent<HikingAnimatedEquipment>() : null;
            if (held != null && held.kind == HikingAnimatedEquipment.EquipmentKind.Torch) held.Use();
            else if (torchEquipment != null && torchEquipment.IsEquipped) torchEquipment.Use();
            else HikingDiscovery.Notify("Pegang obor terlebih dahulu.");
        }
        void AdventureShortcuts()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || ScreenName == "Dialogue") return;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.GetComponent<InputField>() != null) return;
            if (keyboard.bKey.wasPressedThisFrame) { if (ScreenName == "Trail") OpenPause(); else Begin(); }
            if (keyboard.mKey.wasPressedThisFrame) { if (ScreenName == "Journal") Begin(); else OpenJournal(); }
            if (ScreenName == "Trail" && keyboard.tKey.wasPressedThisFrame) ToggleAdventureTorch();
        }
    }
}
