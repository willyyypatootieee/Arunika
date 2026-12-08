using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        void LayoutSettingsSpread()
        {
            var heading=settingsPage.transform.Find("Heading");
            if(heading!=null) heading.gameObject.SetActive(false);
            if(settingsPage.transform.Find("Spread headings")==null)
            {
                var headings=new GameObject("Spread headings",typeof(RectTransform));
                headings.transform.SetParent(settingsPage.transform,false);
                BookText(headings.transform,"TAMPILAN",28,new Vector2(-230,275),new Vector2(370,46));
                BookText(headings.transform,"KENYAMANAN",28,new Vector2(230,275),new Vector2(370,46));
            }
            MoveSetting("Graphics preset",-230,195,360,48);
            MoveSetting("Resolution caption",-230,130,360,26);
            MoveSetting("Resolution",-230,90,360,40);
            MoveSetting("Forest range caption",-230,22,360,26);
            MoveSetting("Forest range",-230,-18,360,40);
            MoveSetting("Shadow switch",-230,-106,360,46);
            MoveSetting("Adaptive switch",-230,-169,360,46);
            MoveSetting("Sound caption",230,188,360,26);
            MoveSetting("Sound",230,148,360,40);
            MoveSetting("Sensitivity caption",230,75,360,26);
            MoveSetting("Sensitivity",230,35,360,40);
            MoveSetting("FPS limit",230,-55,360,46);
            MoveSetting("Reset preferences",230,-120,360,46);
            MoveSetting("Save and close",230,-262,360,48);
            foreach(string name in new[]{"FPS limit","Reset preferences","Save and close","Shadow switch","Adaptive switch"})
            {
                var target=settingsPage.transform.Find(name);
                if(target!=null) StyleBookButton(target.GetComponentInChildren<Text>(true),name=="Save and close");
            }
            foreach(var slider in settingsPage.GetComponentsInChildren<Slider>(true))
            {
                var background=slider.GetComponent<Image>();
                background.sprite=null; background.color=new Color(.25f,.22f,.15f,.08f);
                var track=slider.transform.Find("Track").GetComponent<Image>();
                track.sprite=null; track.color=new Color(.27f,.32f,.27f,.45f);
                var handle=slider.handleRect.GetComponent<Image>();
                handle.sprite=null; handle.color=new Color(.12f,.25f,.22f);
                slider.handleRect.sizeDelta=new Vector2(18,0);
            }
        }
        void MoveSetting(string name,float x,float y,float width,float height)
        {
            var target=settingsPage.transform.Find(name) as RectTransform;
            if(target==null) return;
            target.anchoredPosition=new Vector2(x,y); target.sizeDelta=new Vector2(width,height);
        }
    }
}
