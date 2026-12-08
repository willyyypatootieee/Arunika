using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        HikingRouteMap illustratedMap;
        RectTransform mapSurface;
        RectTransform mapHeading, mapSubtitle, locationsHeading, mapLegend, mapNorth;
        bool? portraitLayout;
        ArunikaPageTurn bookPageTurn;
        GameObject equipmentGuidePage;
        static readonly string[] PhysicalPages={ "Pause","Journal","Objectives","EquipmentGuide","Controls","Settings" };
        static int PhysicalSpreadFor(string page)
        {
            int index=System.Array.IndexOf(PhysicalPages,page);
            return Mathf.Max(0,index);
        }
        void ApplyPhysicalSpread(int index)
        {
            if(index<0 || index>=PhysicalPages.Length) return;
            applyingPhysicalPage=true;
            try { Show(PhysicalPages[index]); }
            finally { applyingPhysicalPage=false; }
        }
        static readonly Color BookInk = new Color(.20f, .12f, .065f);
        static readonly Color BookPaper = new Color(.96f, .85f, .63f);

        void BuildBookDesign()
        {
            var background = menuSheet.GetComponent<Image>();
            background.sprite = null;
            background.color = new Color(.17f, .075f, .035f);
            var art = Rect("Leather binding and parchment", menuSheet, Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(-12, -12));
            art.SetAsFirstSibling();
            art.gameObject.AddComponent<HikingBookArtwork>().raycastTarget = false;
            menu.GetComponent<Image>().color = new Color(.015f, .075f, .075f, .91f);
            menuSheet.Find("Accent").gameObject.SetActive(false);

            // Replace the old title column, retaining the existing pause/settings callbacks.
            foreach (Transform child in titleContent) child.gameObject.SetActive(false);
            identityPanel.GetComponent<Image>().enabled = false;
            foreach (Transform child in identityPanel) child.gameObject.SetActive(false);
            var mountain = Rect("Expedition mountain engraving", identityPanel, Vector2.one * .5f,
                Vector2.one * .5f, new Vector2(0, -45), new Vector2(350, 270));
            mountain.gameObject.AddComponent<ExpeditionArtwork>().raycastTarget=false;
            BookText(identityPanel, "ARUNIKA", 43, new Vector2(0, 153), new Vector2(370, 60));
            BookText(identityPanel, "J U R N A L   E K S P E D I S I", 14, new Vector2(0, 107), new Vector2(350, 28));
            BookText(identityPanel, "CATATAN PENDAKI", 12, new Vector2(0, -224), new Vector2(350, 26));
            BookText(identityPanel, "Hutan. Jejak. Cahaya pertama.", 16, new Vector2(0, -253), new Vector2(350, 28));
            string[] labels = { "Lanjutkan pendakian", "Peta & penanda jalur", "Perlengkapan ransel", "Catatan ekspedisi", "Pengaturan perjalanan", "Kembali ke basecamp menu", "Akhiri permainan" };
            UnityEngine.Events.UnityAction[] actions = { Begin, OpenJournal, OpenBookInventory, OpenObjectives,
                OpenSettings, ReturnToTitle, Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var caption = Button("Book action " + i, titleContent, Vector2.one * .5f,
                    new Vector2(0, 198 - i * 64), new Vector2(342, 53), labels[i], actions[i]);
                StyleBookButton(caption, index == 0);
                var number = BookText(caption.transform.parent, (i + 1).ToString("00"), 12,
                    new Vector2(-145, 0), new Vector2(30, 25));
                number.color = i == 0 ? BookPaper : new Color(.48f, .32f, .16f);
            }
            var bookNotice = BookText(titleContent, "", 13, new Vector2(0, -270), new Vector2(342, 46));
            subtitle = bookNotice;

            // Journal becomes a real two-column scroll: map remains visible beside destinations.
            foreach (Transform child in journalPage.transform)
                if (child.name == "Book eyebrow" || child.name == "Heading" || child.name.StartsWith("Journal "))
                    child.gameObject.SetActive(false);
            mapHeading = BookText(journalPage.transform, "PETA ARUNIKA", 30, new Vector2(-205, 277), new Vector2(430, 48)).transform.parent.GetComponent<RectTransform>();
            mapSubtitle = BookText(journalPage.transform, "Ikuti jejak. Temukan tujuanmu.", 14, new Vector2(-205, 240), new Vector2(430, 28)).transform.parent.GetComponent<RectTransform>();
            locationsHeading = BookText(journalPage.transform, "LOKASI", 20, new Vector2(255, 277), new Vector2(260, 48)).transform.parent.GetComponent<RectTransform>();
            var search = placesTab.transform.Find("Cari tujuan").GetComponent<RectTransform>();
            search.anchoredPosition = new Vector2(255, 222);
            search.sizeDelta = new Vector2(284, 38);
            foreach (var text in search.GetComponentsInChildren<Text>(true))
                text.rectTransform.parent.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 32);
            search.sizeDelta = new Vector2(284, 38);
            var list = routeList.GetComponent<RectTransform>();
            list.anchoredPosition = new Vector2(255, 42);
            list.sizeDelta = new Vector2(284, 300);
            list.GetComponent<Image>().color = new Color(1, 1, 1, .25f);
            var content = list.Find("Destination list").GetComponent<RectTransform>();
            content.sizeDelta = new Vector2(0, player.landmarks.Length * 58 + 8);
            for (int i = 0; i < destinationRows.Count; i++)
            {
                var row = destinationRows[i].rectTransform;
                row.anchoredPosition = new Vector2(0, -31 - i * 58);
                row.sizeDelta = new Vector2(264, 52);
                var label = row.GetComponentInChildren<Text>();
                label.text = player.landmarks[i].name;
                label.fontSize = 17;
                StyleBookButton(label, false);
            }
            routeRail.SetActive(false);
            list.GetComponent<ScrollRect>().verticalScrollbar = null;
            placesTab.transform.Find("Route map view").gameObject.SetActive(false);
            mapSurface = routeMap.GetComponent<RectTransform>();
            mapSurface.anchoredPosition = new Vector2(-225, 2);
            mapSurface.sizeDelta = new Vector2(420, 420);
            mapSurface.GetComponent<Image>().color = new Color(.83f, .80f, .58f);
            mapSurface.gameObject.AddComponent<RectMask2D>();
            illustratedMap = mapSurface.GetComponentInChildren<HikingRouteMap>(true);
            illustratedMap.raycastTarget = true;
            illustratedMap.onSelectLandmark = SelectDestination;
            routeMap.SetActive(true);
            destinationDetails.rectTransform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(255, -158);
            destinationDetails.rectTransform.parent.GetComponent<RectTransform>().sizeDelta = new Vector2(282, 90);
            destinationDetails.fontSize = 14;
            destinationDetails.color = BookInk;
            PlaceBookButton(placesTab.transform.Find("Visit selected place"), new Vector2(255, -245),
                new Vector2(284, 48), "Pergi ke lokasi", true);
            var back = Button("Close route book", journalPage.transform, Vector2.one * .5f,
                new Vector2(255, -288), new Vector2(284, 38), "Kembali", OpenPause);
            StyleBookButton(back, false);
            mapNorth = BookText(placesTab.transform, "N  /  UTARA", 13, new Vector2(-205, 200), new Vector2(200, 24)).transform.parent.GetComponent<RectTransform>();
            mapLegend = BookText(placesTab.transform, "◆ Kamu     ◆ Tujuan     Lokasi aktual", 12,
                new Vector2(-205, -235), new Vector2(450, 24)).transform.parent.GetComponent<RectTransform>();
            string[] tools = { "+", "−", "◎" };
            UnityEngine.Events.UnityAction[] toolActions = { () => illustratedMap.Zoom(1.3f),
                () => illustratedMap.Zoom(1 / 1.3f), () => illustratedMap.Recenter() };
            for (int i = 0; i < tools.Length; i++)
                StyleBookButton(Button("Map tool " + i, placesTab.transform, Vector2.one * .5f,
                    new Vector2(-373 + i * 58, -289), new Vector2(49, 42), tools[i], toolActions[i]), false);
            SelectDestination(selectedDestination);
            var guide=Rect("Equipment field guide",menuSheet,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            equipmentGuidePage=guide.gameObject;
            BookText(guide,"PERLENGKAPAN",29,new Vector2(-225,270),new Vector2(410,48));
            BookText(guide,"BAWA YANG DIPERLUKAN",13,new Vector2(-225,226),new Vector2(410,28));
            BookText(guide,"RANSEL\nBuka tas untuk melihat barang asli. Seret ke ruang kosong.\n\nPUTAR & RAPIKAN\nPilih barang lalu PUTAR. RAPIKAN mengembalikan susunan.\n\nAMBIL & SIMPAN\nAMBIL memindahkan barang ke hotbar. SIMPAN mengambil barang dekat.",18,
                new Vector2(-225,-6),new Vector2(390,390)).alignment=TextAnchor.UpperLeft;
            BookText(guide,"CAHAYA & JEJAK",29,new Vector2(235,270),new Vector2(410,48));
            BookText(guide,"SENTER · LENTERA · OBOR\nSiapkan penerangan sebelum masuk hutan malam.\n\nPETA MEDAN\nBuku dan gulungan menampilkan survei yang sama. Penanda posisi diperbarui saat bergerak.\n\nKERIKIL\nKerikil lepas di tepi danau bisa dibawa dan ditata bersama perlengkapan.",18,
                new Vector2(235,-6),new Vector2(390,390)).alignment=TextAnchor.UpperLeft;
            StyleBookButton(Button("Guide previous",guide,Vector2.one*.5f,new Vector2(-225,-272),new Vector2(300,44),"Catatan perjalanan",OpenObjectives),false);
            StyleBookButton(Button("Guide next",guide,Vector2.one*.5f,new Vector2(235,-272),new Vector2(300,44),"Kontrol",OpenControls),false);
            equipmentGuidePage.SetActive(false);
            foreach (var page in new[] { settingsPage, controlsPage, objectivesPage })
            {
                foreach (var image in page.GetComponentsInChildren<Image>(true))
                {
                    image.sprite = null;
                    image.color = image.GetComponent<Button>() != null ? new Color(.13f,.23f,.21f) : new Color(.25f,.22f,.15f,.08f);
                }
                foreach (var text in page.GetComponentsInChildren<Text>(true)) text.color = BookInk;
                foreach (var button in page.GetComponentsInChildren<Button>(true))
                {
                    var caption = button.GetComponentInChildren<Text>(true);
                    if (caption != null) StyleBookButton(caption, false);
                }
            }
            LayoutSettingsSpread();
            var leaf = Rect("Animated turning leaf", menuSheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bookPageTurn = leaf.gameObject.AddComponent<ArunikaPageTurn>();
            StyleBookButton(Button("Restart adventure", controlsPage.transform, Vector2.one * .5f,
                new Vector2(0, -225), new Vector2(420, 44), "Mulai ulang pendakian", RestartWithConfirmation), false);
        }

        void FitAdventureMap(bool portrait)
        {
            if (mapSurface == null || portraitLayout == portrait) return;
            portraitLayout = portrait;
            void Place(RectTransform r, float x, float y, float w, float h)
            { r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); }
            Place(mapHeading, portrait ? 0 : -205, 277, 430, 48);
            mapSubtitle.gameObject.SetActive(!portrait);
            locationsHeading.gameObject.SetActive(!portrait);
            mapNorth.gameObject.SetActive(!portrait);
            mapLegend.gameObject.SetActive(!portrait);
            Place(mapSurface, portrait ? 0 : -225, portrait ? 128 : 2, portrait ? 490 : 420, portrait ? 220 : 420);
            Place(placesTab.transform.Find("Cari tujuan").GetComponent<RectTransform>(), portrait ? 0 : 255, portrait ? -8 : 222, portrait ? 490 : 284, 38);
            Place(routeList.GetComponent<RectTransform>(), portrait ? 0 : 255, portrait ? -104 : 42, portrait ? 490 : 284, portrait ? 130 : 300);
            Place(destinationDetails.transform.parent.GetComponent<RectTransform>(), portrait ? 0 : 255, portrait ? -211 : -158, portrait ? 490 : 282, portrait ? 64 : 90);
            Place(placesTab.transform.Find("Visit selected place").GetComponent<RectTransform>(), portrait ? -123 : 255, portrait ? -279 : -245, portrait ? 236 : 284, 44);
            Place(journalPage.transform.Find("Close route book").GetComponent<RectTransform>(), portrait ? 123 : 255, portrait ? -279 : -288, portrait ? 236 : 284, 38);
            for (int i = 0; i < 3; i++)
                Place(placesTab.transform.Find("Map tool " + i).GetComponent<RectTransform>(),
                    portrait ? -199 + i * 58 : -373 + i * 58, portrait ? 47 : -289, 49, 42);
            foreach (var image in destinationRows) image.rectTransform.sizeDelta = new Vector2(portrait ? 470 : 264, 52);
        }

        Text BookText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
        {
            var text = TextAt(parent, value, value, size, position, dimensions);
            text.color = BookInk;
            text.alignment = TextAnchor.MiddleCenter;
            return text;
        }
        static void StyleBookButton(Text caption, bool primary)
        {
            var image = caption.transform.parent.GetComponent<Image>();
            image.sprite = null;
            image.color = primary ? new Color(.13f, .23f, .21f) : new Color(.68f, .64f, .49f, .14f);
            var button = image.GetComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .88f, .59f);
            colors.pressedColor = new Color(.72f, .59f, .37f);
            button.colors = colors;
            caption.color = primary ? BookPaper : BookInk;
            caption.fontSize = 20;
            caption.fontStyle = FontStyle.Bold;
        }
        void PlaceBookButton(Transform target, Vector2 position, Vector2 size, string label, bool primary)
        {
            var rect = target.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var caption = target.GetComponentInChildren<Text>();
            caption.text = label;
            StyleBookButton(caption, primary);
        }
        void OpenBookInventory()
        {
            if (cachedBackpack == null) cachedBackpack = FindAnyObjectByType<HikingBackpack>();
            if (cachedBackpack == null || !cachedBackpack.IsWorn)
            {
                subtitle.text = "Pakai ransel di basecamp terlebih dahulu.";
                HikingDiscovery.Notify("Pakai ransel di basecamp terlebih dahulu.");
                return;
            }
            Begin();
            cachedBackpack.ToggleInventory();
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HikingBookArtwork : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            void Box(float x, float y, float w, float h, Color c)
            {
                int n = vh.currentVertCount;
                vh.AddVert(new Vector2(x,y),c,Vector2.zero); vh.AddVert(new Vector2(x,y+h),c,Vector2.zero);
                vh.AddVert(new Vector2(x+w,y+h),c,Vector2.zero); vh.AddVert(new Vector2(x+w,y),c,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
            for (int i = 0; i < 5; i++)
                Box(r.xMin+7+i*2,r.yMin+9+i*3,r.width-14-i*4,r.height-18-i*6,
                    i%2==0 ? new Color(.65f,.40f,.18f) : new Color(.33f,.17f,.07f));
            Box(r.xMin+20,r.yMin+24,r.width-40,r.height-48,new Color(.96f,.85f,.63f));
            // Layered page shading and stitched leather edging.
            for(int i=0;i<18;i++)
            {
                float alpha=(1-i/18f)*.10f;
                Box(r.xMin+20+i,r.yMin+24,1,r.height-48,new Color(.46f,.25f,.08f,alpha));
                Box(r.xMax-21-i,r.yMin+24,1,r.height-48,new Color(.46f,.25f,.08f,alpha));
                Box(r.xMin+20,r.yMin+24+i,r.width-40,1,new Color(.46f,.25f,.08f,alpha));
            }
            for(float x=r.xMin+17;x<r.xMax-17;x+=14)
            {
                Box(x,r.yMin+12,5,1,new Color(.91f,.69f,.36f));
                Box(x,r.yMax-13,5,1,new Color(.91f,.69f,.36f));
            }
            for(float y=r.yMin+17;y<r.yMax-17;y+=14)
            {
                Box(r.xMin+12,y,1,5,new Color(.91f,.69f,.36f));
                Box(r.xMax-13,y,1,5,new Color(.91f,.69f,.36f));
            }
            // Small deterministic paper fibres, no imported texture or additional draw calls.
            for(int i=0;i<190;i++)
            {
                float x=r.xMin+26+Mathf.Repeat(i*73.31f,r.width-56);
                float y=r.yMin+28+Mathf.Repeat(i*39.71f,r.height-60);
                Box(x,y,3+i%9,.6f,new Color(.58f,.37f,.15f,.065f));
            }
            for(int i=0;i<24;i++)
            {
                float t=i/23f;
                Box(r.center.x-24+i*2,r.yMin+24,2,r.height-48,new Color(.35f,.18f,.06f,.16f*(1-Mathf.Abs(t*2-1))));
            }
            Box(r.center.x-1,r.yMin+24,2,r.height-48,new Color(.43f,.26f,.11f,.45f));
            Box(r.center.x-48,r.yMax-74,23,64,new Color(.48f,.13f,.075f));
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HikingMountainEngraving : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Vector2 P(float x,float y)=>new Vector2(r.xMin+x*r.width,r.yMin+y*r.height);
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
            {
                int n=vh.currentVertCount; vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero);
                vh.AddVert(c,color,Vector2.zero); vh.AddTriangle(n,n+1,n+2);
            }
            var ink=new Color(.35f,.22f,.11f);
            var paper=new Color(.96f,.85f,.63f);
            // Layered ridges, snow cuts and etched slopes instead of one solid triangle.
            Tri(P(.02f,.27f),P(.25f,.68f),P(.57f,.27f),new Color(.62f,.43f,.23f));
            Tri(P(.46f,.27f),P(.76f,.73f),P(.98f,.27f),new Color(.62f,.43f,.23f));
            Tri(P(.10f,.27f),P(.49f,.94f),P(.91f,.27f),ink);
            Tri(P(.49f,.94f),P(.43f,.35f),P(.79f,.27f),new Color(.76f,.57f,.32f));
            Tri(P(.35f,.70f),P(.49f,.94f),P(.60f,.74f),paper);
            Tri(P(.40f,.70f),P(.46f,.82f),P(.44f,.65f),paper);
            Tri(P(.48f,.78f),P(.54f,.82f),P(.57f,.64f),paper);
            for(int i=0;i<18;i++)
            {
                float y=.33f+i*.023f, x=.49f-(.94f-y)*.56f;
                Tri(P(x,y),P(x+.13f,y+.035f),P(x+.045f,y+.004f),paper);
            }
            for(int i=0;i<11;i++)
            {
                float x=.04f+i*.09f, h=.12f+(Mathf.Sin(i*7)+1)*.045f;
                for(int j=0;j<3;j++)
                {
                    float width=.036f-j*.008f;
                    Tri(P(x-width,.12f+j*.045f),P(x,.12f+h+j*.025f),P(x+width,.12f+j*.045f),ink);
                }
            }
        }
    }
}
