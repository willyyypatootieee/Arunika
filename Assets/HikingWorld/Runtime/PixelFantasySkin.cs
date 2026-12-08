using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>
    /// Runtime bridge for the imported Pixel UI Fantasy Free art.  The game creates UGUI at runtime,
    /// so this keeps its visual language in one place instead of duplicating ad-hoc colours per screen.
    /// </summary>
    public static class PixelFantasySkin
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null)
                    // The kit's BMFont is designed for tiny, all-caps labels. Arunika has long Indonesian
                    // gameplay instructions, so use the shipped readable font while keeping the kit chrome.
                    font = Resources.Load<Font>("ArunikaInterfaceHD");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Sprite(string name)
        {
            if (sprites.TryGetValue(name, out var cached))
                return cached;
            var texture = Resources.Load<Texture2D>("PixelFantasy/" + name);
            if (texture == null)
                return null;
            cached = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                                               Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect,
                                               new Vector4(8, 8, 8, 8));
            sprites[name] = cached;
            return cached;
        }

        public static Sprite ItemIcon(HikingInteractable item)
        {
            if (item == null)
                return null;
            string text = item.description == null ? "" : item.description.ToLowerInvariant();
            if (text.Contains("senter") || text.Contains("torch") || text.Contains("flash")) return Sprite("icon_senter");
            if (text.Contains("lantern")) return Sprite("icon_lantern");
            if (text.Contains("water") || text.Contains("bottle")) return Sprite("icon_water");
            if (text.Contains("compass")) return Sprite("icon_compass");
            if (text.Contains("journal")) return Sprite("icon_journal");
            if (text.Contains("backpack") || text.Contains("ransel")) return Sprite("icon_backpack");
            return Sprite("icon_chest");
        }

        public static void Panel(Image image, bool window = false)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = new Color(.94f,.91f,.83f,.98f);
        }

        public static void Inset(Image image)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Portrait(Image image)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Tab(Image image, bool selected)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = selected ? new Color(.17f,.30f,.26f) : new Color(.86f,.84f,.76f);
        }

        public static void Slider(Image image, bool fill = false)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Slot(Image image, bool selected = false)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Button(Button button, Image image, bool primary = false)
        {
            if (image == null || button == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = primary ? new Color(.20f,.34f,.29f) : new Color(.85f,.83f,.75f);
            button.transition = Selectable.Transition.ColorTint;
            var colors=button.colors;
            colors.normalColor=Color.white; colors.highlightedColor=new Color(1.1f,1.1f,1.05f);
            colors.pressedColor=new Color(.72f,.82f,.76f); colors.fadeDuration=.12f; button.colors=colors;
        }

        public static void Progress(Image image, bool fill)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Text(Text text, int size = 0)
        {
            if (text == null) return;
            var pixelFont = Font;
            if (pixelFont != null)
                text.font = pixelFont;
            if (size > 0)
                text.fontSize = size;
            text.color = new Color(.22f, .16f, .11f);
        }
    }
}
