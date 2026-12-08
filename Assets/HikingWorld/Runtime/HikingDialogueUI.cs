using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    /// <summary>Shared paused dialogue page, with an isolated live character portrait.</summary>
    public sealed partial class HikingSettingsHUD
    {
        GameObject dialoguePage, portraitActor, portraitCameraObject;
        RectTransform dialogueCard;
        RenderTexture dialoguePortrait;
        Text speakerName, dialogueText, replyOne, replyTwo;
        HikingNPC speaker;
        bool answered;
        string fullDialogue;
        float revealed;
        static readonly Color Parchment = new Color(.96f, .89f, .77f);
        static readonly Color DialogueInk = new Color(.24f, .15f, .075f);

        void BuildDialogue()
        {
            dialoguePage = Rect("NPC dialogue", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            Background(dialoguePage.GetComponent<RectTransform>(), new Color(0, 0, 0, .20f));
            dialogueCard = Rect("Parchment conversation", dialoguePage.transform, new Vector2(.5f, 0),
                                new Vector2(.5f, 0), new Vector2(0, 176), new Vector2(1080, 292));
            var portraitFrame = Rect("Portrait gold frame", dialogueCard, Vector2.one * .5f, Vector2.one * .5f,
                                     new Vector2(-424, 0), new Vector2(208, 272));
            Frame(portraitFrame, new Color(.06f, .10f, .13f));
            var portraitRect = Rect("NPC portrait", portraitFrame, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero,
                                    new Vector2(190, 252));
            var portraitImage = portraitRect.gameObject.AddComponent<RawImage>();
            portraitImage.raycastTarget = false;
            dialoguePortrait = new RenderTexture(256, 320, 24);
            portraitImage.texture = dialoguePortrait;
            var paper = Rect("Dialogue parchment", dialogueCard, Vector2.one * .5f, Vector2.one * .5f,
                             new Vector2(112, 0), new Vector2(828, 272));
            Frame(paper, Parchment);
            speakerName = TextAt(paper, "Speaker name", "", 23, new Vector2(0, 99), new Vector2(772, 32));
            speakerName.color = new Color(.45f, .28f, .11f);
            speakerName.fontStyle = FontStyle.Bold;
            dialogueText = TextAt(paper, "Indonesian dialogue", "", 23, new Vector2(0, 43), new Vector2(772, 72));
            dialogueText.color = DialogueInk;
            dialogueText.alignment = TextAnchor.UpperLeft;
            replyOne = DialogueChoice(paper, "Dialogue choice route", -27, () => ChooseDialogue(0));
            replyTwo = DialogueChoice(paper, "Dialogue choice advice", -87, () => ChooseDialogue(1));
            dialoguePage.SetActive(false);
        }
        void Frame(RectTransform rect, Color color)
        {
            Background(rect, color);
            var edge = rect.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(.73f, .48f, .23f);
            edge.effectDistance = new Vector2(4, -4);
            // Small stepped corner details evoke the reference's pixel-art gold border.
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                {
                    var corner = Rect("Gold corner", rect, Vector2.one * .5f, Vector2.one * .5f,
                                      new Vector2(x * (rect.sizeDelta.x / 2 - 9), y * (rect.sizeDelta.y / 2 - 9)),
                                      new Vector2(12, 12));
                    Background(corner, new Color(.85f, .64f, .35f)).raycastTarget = false;
                }
        }
        Text DialogueChoice(Transform parent, string name, float y, UnityEngine.Events.UnityAction action)
        {
            var label = Button(name, parent, Vector2.one * .5f, new Vector2(45, y), new Vector2(682, 50), "", action);
            var image = label.transform.parent.GetComponent<Image>();
            image.color = new Color(.77f, .53f, .29f);
            var button = label.transform.parent.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .9f, .62f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.74f, .61f, .4f);
            button.colors = colors;
            label.fontSize = 21;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2, -2);
            outline.effectColor = new Color(.92f, .75f, .48f);
            return label;
        }
        public void OpenDialogue(HikingNPC npc)
        {
            if (npc == null || canvas == null)
                return;
            if (dialoguePage == null)
                BuildDialogue();
            speaker = npc;
            answered = false;
            Show("Dialogue");
            speakerName.text = npc.displayName;
            SetDialogueLine(npc.LastLine);
            replyOne.text = "›  Saya ingin tahu arah jalurnya.";
            replyTwo.text = "›  Ada saran sebelum saya lanjut?";
            BuildPortrait(npc);
        }
        void SetDialogueLine(string line)
        {
            fullDialogue = line ?? "";
            revealed = 0;
            dialogueText.text = "";
        }
        void ChooseDialogue(int choice)
        {
            if (ScreenName != "Dialogue" || speaker == null)
                return;
            if (revealed < fullDialogue.Length)
            {
                revealed = fullDialogue.Length;
                dialogueText.text = fullDialogue;
                return;
            }
            if (answered)
            {
                speaker = null;
                Close();
                return;
            }
            answered = true;
            SetDialogueLine(speaker.Reply(choice));
            replyOne.text = "›  Terima kasih. Sampai bertemu lagi!";
            replyTwo.text = "›  Baik, saya lanjut mendaki.";
        }
        void BuildPortrait(HikingNPC npc)
        {
            ClearPortrait();
            portraitActor = Instantiate(npc.gameObject, new Vector3(10000, 10000, 10000), Quaternion.Euler(0, 180, 0));
            portraitActor.name = "Dialogue portrait actor";
            foreach (var script in portraitActor.GetComponentsInChildren<MonoBehaviour>(true))
                script.enabled = false;
            foreach (var collider in portraitActor.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var text in portraitActor.GetComponentsInChildren<TextMesh>(true))
                text.gameObject.SetActive(false);
            foreach (var t in portraitActor.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 2;
            var animator = portraitActor.GetComponent<Animator>();
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.SetFloat("Vert", 0);
            animator.SetFloat("State", 0);
            animator.Update(0);
            portraitCameraObject = new GameObject("Dialogue portrait camera", typeof(Camera));
            var camera = portraitCameraObject.GetComponent<Camera>();
            camera.cullingMask = 1 << 2;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.07f, .10f, .14f);
            camera.targetTexture = dialoguePortrait;
            camera.transform.position = portraitActor.transform.position + new Vector3(0, 1.48f, -1.7f);
            camera.transform.LookAt(portraitActor.transform.position + Vector3.up * 1.42f);
            camera.fieldOfView = 33;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 4;
            var light = portraitCameraObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = 3;
            light.range = 5;
            light.cullingMask = 1 << 2;
        }
        void UpdateDialogue()
        {
            if (dialoguePage == null)
                return;
            bool open = ScreenName == "Dialogue";
            dialoguePage.SetActive(open);
            if (!open)
            {
                ClearPortrait();
                return;
            }
            float scale = Mathf.Clamp(Mathf.Min((safe.rect.width - 32) / 1080, (safe.rect.height - 32) / 292), .1f, 1);
            dialogueCard.localScale = Vector3.one * scale;
            dialogueCard.anchoredPosition =
                new Vector2(0, canvas.renderMode == RenderMode.WorldSpace ? 320 : 24 + 146 * scale);
            revealed = Mathf.Min(fullDialogue.Length, revealed + Time.unscaledDeltaTime * 48);
            dialogueText.text = fullDialogue.Substring(0, Mathf.FloorToInt(revealed));
        }
        void ClearPortrait()
        {
            if (portraitCameraObject != null)
                Destroy(portraitCameraObject);
            if (portraitActor != null)
                Destroy(portraitActor);
            portraitCameraObject = portraitActor = null;
        }
        void DestroyDialogue()
        {
            ClearPortrait();
            if (dialoguePortrait != null)
            {
                dialoguePortrait.Release();
                Destroy(dialoguePortrait);
            }
        }
    }
}
