using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed partial class HikingSettingsHUD
    {
        bool confirmedAdventureAction;
        GameObject confirmationPage;
        Text confirmationText;
        System.Action confirmedAction;

        void ConfirmAdventureAction(string question, System.Action action)
        {
            if (confirmationPage == null)
            {
                confirmationPage = Rect("Adventure confirmation printed page", menuSheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
                Background(confirmationPage.GetComponent<RectTransform>(), new Color(.94f, .86f, .69f));
                confirmationText = BookText(confirmationPage.transform, "", 26, new Vector2(230, 100), new Vector2(360, 150));
                BookText(confirmationPage.transform, "ARUNIKA\nCATATAN PERJALANAN", 25, new Vector2(-230, 60), new Vector2(360, 150));
                StyleBookButton(Button("Confirm adventure action", confirmationPage.transform, Vector2.one * .5f,
                    new Vector2(230, -70), new Vector2(320, 48), "Ya, lanjutkan", () => { var callback = confirmedAction; confirmedAction = null; callback?.Invoke(); }), true);
                StyleBookButton(Button("Cancel adventure action", confirmationPage.transform, Vector2.one * .5f,
                    new Vector2(230, -135), new Vector2(320, 48), "Batal", () => { confirmedAction = null; confirmationPage.SetActive(false); }), false);
            }
            confirmationText.text = question;
            confirmedAction = action;
            confirmationPage.SetActive(true);
            confirmationPage.transform.SetAsLastSibling();
        }

        void RestartWithConfirmation()
        {
            ConfirmAdventureAction("Mulai ulang pendakian?\nKemajuan sesi ini akan hilang.", () =>
            {
                settings.Save(); RestorePause(); Time.timeScale = 1;
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            });
        }
    }
}
