using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed partial class ArunikaMainMenu
    {
        ArunikaPageTurn menuPageTurn;
        RectTransform menuPaper;
        void RedesignExpeditionBook()
        {
            var binding = sheet.GetComponent<Image>();
            binding.sprite = null;
            binding.color = new Color(.10f,.065f,.045f);
            var paper = Rect("Expedition book binding", sheet, Vector2.zero, new Vector2(960,640));
            menuPaper = paper;
            paper.SetAsFirstSibling();
            paper.gameObject.AddComponent<HikingBookArtwork>().raycastTarget = false;
            foreach (var page in new[] { landingPage, settingsPage, loadingPage, customizationPage })
            {
                foreach (var image in page.GetComponentsInChildren<Image>(true))
                {
                    if (image.GetComponent<Button>() != null)
                    {
                        image.sprite = null;
                        image.color = new Color(.13f,.23f,.21f);
                        var button = image.GetComponent<Button>();
                        button.transition = Selectable.Transition.ColorTint;
                        var colors = button.colors;
                        colors.highlightedColor = new Color(.85f,.95f,.89f);
                        colors.pressedColor = new Color(.61f,.73f,.65f);
                        button.colors = colors;
                    }
                    else if (image.GetComponent<RawImage>() == null && image != loadingFill &&
                        image.GetComponent<Slider>() == null && image.transform.childCount == 0)
                    {
                        image.sprite = null;
                        image.color = new Color(.25f,.22f,.15f,.12f);
                    }
                }
                foreach (var text in page.GetComponentsInChildren<Text>(true))
                    text.color = text.GetComponentInParent<Button>() != null ? new Color(.97f,.91f,.77f) : new Color(.19f,.23f,.20f);
            }
            // The landing spread has no nested cards. The book is the interface.
            foreach (string name in new[] { "Expedition briefing", "Route ribbon", "Route illustration frame", "Landing divider" })
            {
                var target = landingPage.transform.Find(name);
                if (target != null) target.gameObject.SetActive(false);
            }
            var engraving = Rect("Mountain bookplate", landingPage.transform, new Vector2(-255,20),new Vector2(310,260));
            AddArtwork(engraving);
            Label("A R U N I K A",landingPage.transform,new Vector2(-255,220),new Vector2(350,50),36);
            Label("FIELD JOURNAL  /  VOL. 01",landingPage.transform,new Vector2(-255,172),new Vector2(350,28),13);
            Label("Hutan. Jejak. Cahaya pertama.",landingPage.transform,new Vector2(-255,-165),new Vector2(350,28),15);
            foreach (string name in new[] { "Settings surface", "Loading card" })
                foreach (var page in new[] { settingsPage, loadingPage })
                {
                    var surface = page.transform.Find(name);
                    if (surface != null) surface.GetComponent<Image>().enabled = false;
                }
            var track = loadingFill.transform.parent.GetComponent<Image>();
            track.sprite = null; track.color = new Color(.12f,.23f,.20f,.15f);
            loadingFill.sprite = null; loadingFill.color = new Color(.18f,.37f,.30f);
            var leaf = Rect("Animated menu leaf",sheet,Vector2.zero,new Vector2(960,640));
            menuPageTurn = leaf.gameObject.AddComponent<ArunikaPageTurn>();
            menuPageTurn.Turn();
            RefreshCustomization();
            for (int category = 0; category < CategoryCount; category++)
                for (int option = 0; option < VisibleChoices; option++)
                    if (thumbnailFrames[category, option] != null)
                        thumbnailFrames[category, option].GetComponent<Button>().transition = Selectable.Transition.None;
            var heightControl = customizationPage.transform.Find("Tinggi pendaki");
            var heightTrack = heightControl.GetComponent<Image>();
            heightTrack.sprite = null;
            heightTrack.color = new Color(.13f,.23f,.21f,.12f);
            var handle = heightControl.Find("Pegangan").GetComponent<Image>();
            handle.sprite = null;
            handle.color = new Color(.13f,.23f,.21f);
        }
        void FitMenuBook(bool portrait)
        {
            if (menuPaper == null || menuPageTurn == null) return;
            bool compact = portrait && activePage != customizationPage;
            sheet.sizeDelta = new Vector2(compact ? 600 : 960,640);
            menuPaper.sizeDelta = sheet.sizeDelta;
            menuPageTurn.rectTransform.sizeDelta = sheet.sizeDelta;
            landingPage.GetComponent<RectTransform>().anchoredPosition = new Vector2(compact ? -190 : 0,0);
            foreach (Transform child in landingPage.transform)
            {
                if (child.name == "Expedition briefing" || child.name == "Route ribbon" ||
                    child.name == "Route illustration frame" || child.name == "Landing divider") continue;
                if (child.GetComponent<RectTransform>().anchoredPosition.x < -80) child.gameObject.SetActive(!compact);
            }
            var loadingArt = loadingPage.transform.Find("Loading mountain artwork");
            if (loadingArt != null) loadingArt.gameObject.SetActive(!compact);
            loadingPage.GetComponent<RectTransform>().anchoredPosition = new Vector2(compact ? -88 : 0,0);
        }
    }
}
