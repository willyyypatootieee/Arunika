using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        RectTransform menuSheet, identityPanel, titleContent;
        GameObject placesTab, notesTab, faunaTab;
        Text destinationDetails, fieldNotes, faunaNotes;
        HikingHotbar hotbar;
        HikingBackpack cachedBackpack;
        readonly System.Collections.Generic.List<QuickSlotUI> quickSlots =
            new System.Collections.Generic.List<QuickSlotUI>();
        Text backpackCaption;
        Image backpackIcon;
        int selectedDestination;
        readonly System.Collections.Generic.List<Image> destinationRows = new System.Collections.Generic.List<Image>();
        readonly System.Collections.Generic.List<Text> destinationRowLabels = new System.Collections.Generic.List<Text>();
        string destinationFilter = "";
        readonly System.Collections.Generic.List<Image> journalTabs = new System.Collections.Generic.List<Image>();
        static readonly Color Gold = new Color(.83f, .69f, .39f);

        void BuildIdentity(RectTransform sheet)
        {
            menuSheet = sheet;
            // Keep the existing flow and callbacks inside a distinct right-hand content column.
            var children = new Transform[titlePage.transform.childCount];
            for (int i = 0; i < children.Length; i++)
                children[i] = titlePage.transform.GetChild(i);
            titleContent = Rect("Title content", titlePage.transform, Vector2.one * .5f, Vector2.one * .5f,
                                new Vector2(175, 0), new Vector2(600, 680));
            foreach (var child in children)
                child.SetParent(titleContent, false);
            identityPanel = Rect("Expedition identity", titlePage.transform, Vector2.one * .5f, Vector2.one * .5f,
                                 new Vector2(-305, 0), new Vector2(310, 640));
            var identityBackground = Background(identityPanel, Color.white);
            PixelFantasySkin.Portrait(identityBackground);
            var illustration =
                Rect("Moon and mountain artwork", identityPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            illustration.gameObject.AddComponent<CanvasRenderer>();
            illustration.gameObject.AddComponent<ExpeditionArtwork>().raycastTarget = false;
            TextAt(identityPanel, "Coordinates", "CENTRAL JAVA\n07° SOUTH / 110° EAST", 13, new Vector2(0, 263),
                   new Vector2(262, 52))
                .color = Gold;
            TextAt(identityPanel, "Route number", "01 — THE NIGHT ASCENT", 14, new Vector2(0, -190),
                   new Vector2(262, 30))
                .color = Gold;
            TextAt(identityPanel, "Route story", "Leave the lamps behind.\nFollow the forest.\nMeet the first light.",
                   21, new Vector2(0, -250), new Vector2(262, 90));
            title.fontSize = 50;
            title.fontStyle = FontStyle.Bold;
            subtitle.fontSize = 16;
        }
        void FitSheet()
        {
            if (menuSheet == null)
                return;
            if (physicalBook != null)
            {
                FitAdventureMap(false);
                identityPanel.gameObject.SetActive(true);
                identityPanel.anchoredPosition = new Vector2(-235, 0);
                identityPanel.sizeDelta = new Vector2(400, 620);
                titleContent.anchoredPosition = new Vector2(235, 0);
                menuSheet.sizeDelta = new Vector2(960, 680);
                menuSheet.localScale = Vector3.one;
                return;
            }
            bool titleVisible = ScreenName == "Title" || ScreenName == "Pause";
            bool wide = safe.rect.width / Mathf.Max(1, safe.rect.height) > 1.05f;
            FitAdventureMap(!wide);
            identityPanel.gameObject.SetActive(wide);
            identityPanel.anchoredPosition = new Vector2(-235, 0);
            identityPanel.sizeDelta = new Vector2(400, 620);
            titleContent.anchoredPosition = new Vector2(wide ? 235 : 0, 0);
            float width = (ScreenName == "Journal" || titleVisible) && wide ? 960 : 600;
            menuSheet.sizeDelta = new Vector2(width, 680);
            float scale = Mathf.Min(wide ? 1 : 3, (safe.rect.width - 24) / width, (safe.rect.height - 24) / 680);
            menuSheet.localScale = Vector3.one * Mathf.Max(.1f, scale);
        }
        void BuildHotbar()
        {
            hotbar = GetComponent<HikingHotbar>();
            var bar = Rect("Equipment hotbar", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                           new Vector2(0, canvas.renderMode == RenderMode.WorldSpace ? 142 : 28), new Vector2(610, 76));
            var frame = Background(bar, Color.white);
            PixelFantasySkin.Panel(frame, true);
            TextAt(bar, "Hotbar hint", "1–9 PILIH  •  E JATUHKAN  •  L SENTER", 10, new Vector2(-88, 26),
                   new Vector2(410, 15)).color = new Color(.22f, .16f, .11f);
            for (int i = 0; i < HikingHotbar.SlotCount; i++)
            {
                int index = i;
                float x = -262 + i * 57;
                var slotRect = Rect("Hotbar slot " + (i + 1), bar, Vector2.one * .5f, Vector2.one * .5f,
                                    new Vector2(x, -7), new Vector2(50, 50));
                var slotFrame = Background(slotRect, Color.white);
                PixelFantasySkin.Slot(slotFrame);
                var button = slotRect.gameObject.AddComponent<Button>();
                button.targetGraphic = slotFrame;
                button.onClick.AddListener(() => hotbar?.Select(index));
                var iconRect = Rect("Item icon", slotRect, Vector2.one * .5f, Vector2.one * .5f,
                                    new Vector2(0, 5), new Vector2(25, 25));
                var icon = Background(iconRect, Color.clear);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var number = TextAt(slotRect, "Nomor", (i + 1).ToString(), 9, new Vector2(-16, 15), new Vector2(15, 13));
                number.color = new Color(.22f, .16f, .11f);
                var label = TextAt(slotRect, "Nama", "—", 7, new Vector2(0, -17), new Vector2(45, 12));
                label.color = new Color(.22f, .16f, .11f);
                quickSlots.Add(new QuickSlotUI { frame = slotFrame, icon = icon, label = label, button = button });
            }
            var packRect = Rect("Open backpack", bar, Vector2.one * .5f, Vector2.one * .5f, new Vector2(274, -7), new Vector2(52, 50));
            var packFrame = Background(packRect, Color.white);
            PixelFantasySkin.Slot(packFrame);
            var packButton = packRect.gameObject.AddComponent<Button>();
            packButton.targetGraphic = packFrame;
            packButton.onClick.AddListener(() => FindAnyObjectByType<HikingBackpack>()?.ToggleInventory());
            var packIconRect = Rect("Ransel icon", packRect, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, 5), new Vector2(25, 25));
            backpackIcon = Background(packIconRect, Color.white);
            backpackIcon.sprite = PixelFantasySkin.Sprite("icon_backpack");
            backpackIcon.preserveAspect = true;
            backpackIcon.raycastTarget = false;
            backpackCaption = TextAt(packRect, "Ransel", "RANSEL", 7, new Vector2(0, -17), new Vector2(48, 12));
            backpackCaption.color = new Color(.22f, .16f, .11f);
        }
        void BuildJournal()
        {
            TextAt(journalPage.transform, "Book eyebrow", "ARUNIKA / EXPEDITION LOG", 13, new Vector2(0, 302),
                   new Vector2(520, 24))
                .color = Gold;
            TextAt(journalPage.transform, "Heading", "YOUR FIELD JOURNAL", 28, new Vector2(0, 262),
                   new Vector2(520, 44));
            journalTabs.Add(Button("Journal places tab", journalPage.transform, Vector2.one * .5f,
                                   new Vector2(-177, 207), new Vector2(166, 46), "PLACES", () => JournalTab(0))
                                .transform.parent.GetComponent<Image>());
            journalTabs.Add(Button("Journal notes tab", journalPage.transform, Vector2.one * .5f, new Vector2(0, 207),
                                   new Vector2(166, 46), "FIELD NOTES", () => JournalTab(1))
                                .transform.parent.GetComponent<Image>());
            journalTabs.Add(Button("Journal wildlife tab", journalPage.transform, Vector2.one * .5f,
                                   new Vector2(177, 207), new Vector2(166, 46), "WILDLIFE", () => JournalTab(2))
                                .transform.parent.GetComponent<Image>());
            placesTab = Rect("Places tab", journalPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                            .gameObject;
            var search = Rect("Cari tujuan", placesTab.transform, Vector2.one * .5f, Vector2.one * .5f,
                              new Vector2(0, 177), new Vector2(520, 38));
            var searchBackground = Background(search, Color.white);
            PixelFantasySkin.Inset(searchBackground);
            var input = search.gameObject.AddComponent<InputField>();
            var searchText = TextAt(search, "Teks pencarian", "", 15, Vector2.zero, new Vector2(470, 32));
            searchText.alignment = TextAnchor.MiddleLeft;
            searchText.supportRichText = false;
            var placeholder = TextAt(search, "Placeholder", "Cari tujuan…", 15, Vector2.zero, new Vector2(470, 32));
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.color = new Color(.38f, .31f, .22f, .7f);
            input.textComponent = searchText;
            input.placeholder = placeholder;
            input.onValueChanged.AddListener(FilterDestinations);
            var viewport = Rect("Destinations", placesTab.transform, Vector2.one * .5f, Vector2.one * .5f,
                                new Vector2(0, -13), new Vector2(520, 186));
            var viewportBackground = Background(viewport, Color.white);
            PixelFantasySkin.Inset(viewportBackground);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Destination list", viewport, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero,
                               new Vector2(0, player.landmarks.Length * 54));
            content.pivot = new Vector2(.5f, 1);
            for (int i = 0; i < player.landmarks.Length; i++)
            {
                int index = i;
                string text =
                    $"{i + 1:00}   {player.landmarks[i].name}    /    {player.landmarks[i].position.y + 1150:0} m";
                destinationRows.Add(Button("Destination " + i, content, new Vector2(.5f, 1),
                                           new Vector2(-16, -29 - i * 58), new Vector2(464, 52), text,
                                           () => SelectDestination(index))
                                        .transform.parent.GetComponent<Image>());
            }
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            var rail = Rect("Destination scrollbar", placesTab.transform, Vector2.one * .5f, Vector2.one * .5f,
                    new Vector2(245, -13), new Vector2(20, 186));
            var railImage = Background(rail, Color.white);
            PixelFantasySkin.Inset(railImage);
            var sliding = Rect("Sliding area", rail, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12, -12));
            var thumb = Rect("Thumb", sliding, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var thumbImage = Background(thumb, Gold);
            var scrollbar = rail.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = thumb;
            scrollbar.targetGraphic = thumbImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            // A schematic shares the actual landmark coordinates; no second camera or render texture.
            var mapToggle = Button("Route map view", placesTab.transform, Vector2.one * .5f,
                new Vector2(0, 112), new Vector2(464, 36), "PETA JALUR / DAFTAR TUJUAN", () => ToggleRouteMap());
            var mapRect = Rect("Live route map", placesTab.transform, Vector2.one * .5f, Vector2.one * .5f,
                new Vector2(0, -13), new Vector2(464, 186));
            Background(mapRect, new Color(.11f, .18f, .14f));
            var drawing = Rect("Route drawing", mapRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var map = drawing.gameObject.AddComponent<HikingRouteMap>();
            map.player = player;
            map.raycastTarget = false;
            mapRect.gameObject.SetActive(false);
            routeMap = mapRect.gameObject;
            routeList = viewport.gameObject;
            routeRail = rail.gameObject;
            destinationDetails =
                TextAt(placesTab.transform, "Selected place", "", 15, new Vector2(0, -144), new Vector2(510, 72));
            Button("Visit selected place", placesTab.transform, Vector2.one * .5f, new Vector2(0, -231),
                   new Vector2(520, 48), "TRAVEL TO SELECTED PLACE",
                   () =>
                   {
                       Begin();
                       player.Travel(selectedDestination);
                   });
            notesTab = Rect("Notes tab", journalPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                           .gameObject;
            fieldNotes = ScrollableNotes(notesTab.transform, "Expedition notes", 16, 760);
            faunaTab =
                Rect("Wildlife tab", journalPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                    .gameObject;
            faunaNotes = ScrollableNotes(faunaTab.transform, "Habitat guide", 18, 640);
            Button("Journal back", journalPage.transform, Vector2.one * .5f, new Vector2(0, -294), new Vector2(520, 48),
                   "BACK TO EXPEDITION", OpenPause);
            SelectDestination(0);
            JournalTab(0);
        }
        GameObject routeMap, routeList, routeRail;
        void ToggleRouteMap()
        {
            bool show = !routeMap.activeSelf;
            routeMap.SetActive(show);
            routeList.SetActive(!show);
            routeRail.SetActive(!show);
        }
        void SelectDestination(int index)
        {
            selectedDestination = index;
            for (int i = 0; i < destinationRows.Count; i++)
            {
                destinationRows[i].sprite = null;
                destinationRows[i].color = i == index ? new Color(.76f, .58f, .29f) : new Color(.91f, .77f, .52f, .65f);
            }
            if (illustratedMap != null) illustratedMap.selectedLandmark = index;
            string place = player.landmarks[index].name;
            string description =
                place.Contains("Gua")
                    ? "A sheltered rock passage. Bring your Senter and look for the field note inside."
                : place.Contains("Telaga") || place == "Lake" || place == "Tarn"
                    ? "A still-water clearing with shoreline viewpoints. Follow the bank to find a safe approach."
                : place == "Basecamp"
                    ? "Prepare at the equipment table. Pack the Senter, drink water and greet the camp animals."
                : place.Contains("Sunrise")
                    ? "Face east between 05:45 and 06:30 tomorrow. Pause here to record the sunrise."
                : place == "Summit"
                    ? "The final climb beyond the ridge. Watch sunrise before completing your expedition."
                    : "Follow the signed trails. Rest at camps and keep an eye out for nearby wildlife.";
            destinationDetails.text = place.ToUpperInvariant() + "\n" + description;
        }
        void FilterDestinations(string value)
        {
            destinationFilter = value == null ? "" : value.Trim().ToLowerInvariant();
            int visible = 0;
            for (int i = 0; i < destinationRows.Count; i++)
            {
                bool show = string.IsNullOrEmpty(destinationFilter) ||
                            player.landmarks[i].name.ToLowerInvariant().Contains(destinationFilter);
                destinationRows[i].gameObject.SetActive(show);
                if (show)
                    destinationRows[i].rectTransform.anchoredPosition = new Vector2(0, -31 - visible++ * 58);
            }
            if (routeList != null)
            {
                var scroll = routeList.GetComponent<ScrollRect>();
                scroll.content.sizeDelta = new Vector2(0, visible * 58 + 8);
                scroll.verticalNormalizedPosition = 1;
            }
        }
        Text ScrollableNotes(Transform parent, string name, int size, float height)
        {
            var viewport = Rect(name + " viewport", parent, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, -42),
                                new Vector2(520, 420));
            var viewportBackground = Background(viewport, Color.white);
            PixelFantasySkin.Inset(viewportBackground);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect(name + " content", viewport, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -10),
                               new Vector2(-24, height));
            content.pivot = new Vector2(.5f, 1);
            var text = Label(content, "", size);
            text.alignment = TextAnchor.UpperLeft;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 32;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return text;
        }
        void JournalTab(int tab)
        {
            placesTab.SetActive(tab == 0);
            notesTab.SetActive(tab == 1);
            faunaTab.SetActive(tab == 2);
            for (int i = 0; i < journalTabs.Count; i++)
                PixelFantasySkin.Tab(journalTabs[i], i == tab);
        }
        void RefreshFieldBook()
        {
            if (ScreenName != "Trail" && fieldNotes != null && expedition != null)
                fieldNotes.text = expedition.Journal;
            if (ScreenName != "Trail" && faunaNotes != null)
                faunaNotes.text =
                    "WATCH, GREET, REMEMBER\n\nRUSA / DEER\nForest edges near Pos1, Pos2 and the lakes.\n\nAYAM / " +
                    "CHICKENS\nSmall flocks around Basecamp and camp clearings.\n\nANJING & KUCING / DOGS & " +
                    "KITTIES\nMeet the camp companions. Pet them to earn trust.\n\nKUDA / HORSES\nLook in the open " +
                    "grass " + "near the lower camps.\n\n" +
                    (expedition != null ? $"FIELD RECORD  ·  {expedition.WildlifeCount} animals greeted" : "");
            for (int i = 0; i < quickSlots.Count; i++)
            {
                var item = hotbar != null ? hotbar.Get(i) : null;
                bool selected = hotbar != null && hotbar.SelectedIndex == i;
                if (quickSlots[i].initialized && quickSlots[i].lastItem == item &&
                    quickSlots[i].lastSelected == selected && quickSlots[i].lastDescription == (item != null ? item.description : null)) continue;
                quickSlots[i].initialized = true;
                quickSlots[i].lastItem = item;
                quickSlots[i].lastSelected = selected;
                quickSlots[i].lastDescription = item != null ? item.description : null;
                quickSlots[i].icon.sprite = PixelFantasySkin.ItemIcon(item);
                quickSlots[i].icon.color = item != null ? Color.white : Color.clear;
                quickSlots[i].label.text = item == null ? "—" : ShortName(item.description);
                PixelFantasySkin.Slot(quickSlots[i].frame, hotbar != null && hotbar.SelectedIndex == i);
                quickSlots[i].button.interactable = item != null;
            }
            if (backpackCaption != null)
            {
                if (cachedBackpack == null) cachedBackpack = FindAnyObjectByType<HikingBackpack>();
                var backpack = cachedBackpack;
                bool available = backpack != null && backpack.IsWorn;
                backpackCaption.text = available ? backpack.Count + "/12 · I" : "TERKUNCI";
                backpackIcon.color = available ? Color.white : new Color(.35f, .35f, .35f);
            }
        }

        static string ShortName(string description)
        {
            if (string.IsNullOrEmpty(description)) return "ITEM";
            string upper = description.ToUpperInvariant();
            return upper.Length > 8 ? upper.Substring(0, 8) : upper;
        }

        sealed class QuickSlotUI
        {
            public bool initialized, lastSelected;
            public HikingInteractable lastItem;
            public string lastDescription;
            public Image frame, icon;
            public Text label;
            public Button button;
        }
    }

    /// <summary>Small opaque UI illustration: no render texture or extra camera.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ExpeditionArtwork : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width, r.yMin + y * r.height);
            void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
            {
                int n = vh.currentVertCount;
                vh.AddVert(a, tint, Vector2.zero);
                vh.AddVert(b, tint, Vector2.zero);
                vh.AddVert(c, tint, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
            }
            for (int j = 0; j < 40; j++)
            {
                float a = j * Mathf.PI * 2 / 40, b = (j + 1) * Mathf.PI * 2 / 40;
                var center = P(.7f, .70f);
                Triangle(center, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 24,
                         center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 24, new Color(.9f, .86f, .67f));
            }
            // Layered expedition print: alpine ridge, mist, forest and winding
            // footpath. Normalized geometry stays crisp on paper and mobile.
            for (int layer = 0; layer < 5; layer++)
            {
                Color tint = Color.Lerp(new Color(.48f,.57f,.50f),new Color(.08f,.20f,.18f),layer/4f);
                float bottom = .10f;
                for (int i = 0; i < 80; i++)
                {
                    float x = i / 80f, next = (i + 1) / 80f;
                    float H(float t) => .18f+(4-layer)*.105f +
                        Mathf.Exp(-Mathf.Pow((t-(.55f-layer*.07f))*4,2))*(.28f-layer*.035f)+
                        Mathf.Sin(t*19+layer)*.025f+Mathf.Sin(t*47+layer)*.01f;
                    Triangle(P(x, bottom), P(x, H(x)), P(next, H(next)), tint);
                    Triangle(P(x, bottom), P(next, H(next)), P(next, bottom), tint);
                }
            }
            for(int i=0;i<29;i++)
            {
                float x=i/28f,y=.16f+.06f*Mathf.Sin(i*1.7f),h=.055f+(i%4)*.012f;
                var ink=new Color(.07f,.17f,.14f);
                Triangle(P(x-.022f,y),P(x,y+h),P(x+.022f,y),ink);
                Triangle(P(x-.016f,y+h*.33f),P(x,y+h*1.3f),P(x+.016f,y+h*.33f),ink);
            }
            for(int i=0;i<28;i++)
            {
                float y=.1f+i*.008f,next=y+.009f;
                float X(float t)=>.56f+Mathf.Sin(t*22)*(.36f-t)*.22f;
                float w=Mathf.Lerp(.018f,.003f,i/28f);
                var trail=new Color(.77f,.65f,.43f);
                Triangle(P(X(y)-w,y),P(X(y)+w,y),P(X(next),next),trail);
            }
        }
    }
}
