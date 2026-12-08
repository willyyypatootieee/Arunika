using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HikingWorld
{
    public sealed class MenuSceneProbe : MonoBehaviour
    {
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            var lines = new List<string> { DateTime.Now.ToString("s") };
            var menu = FindAnyObjectByType<ArunikaMainMenu>();
            int outfit = menu.preview.outfit, hair = menu.preview.hairstyle, face = menu.preview.face;
            menu.StartHike();
            float deadline = Time.realtimeSinceStartup + 90;
            while (SceneManager.GetActiveScene().name != "PGNew" && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            yield return null;
            var player = FindAnyObjectByType<MountainPlayer>();
            if (player == null)
            {
                lines.Add("FAIL PGNew failed to load");
            }
            else
            {
                var avatar = FindAnyObjectByType<HikingPlayerAvatar>().character;
                lines.Add(
                    (avatar.outfit == outfit && avatar.hairstyle == hair && avatar.face == face ? "PASS " : "FAIL ") +
                    "Selected appearance carried into gameplay scene");
                var hud = player.GetComponent<HikingSettingsHUD>();
                lines.Add((hud.HasStarted && hud.ScreenName == "Trail" && Time.timeScale > 0 ? "PASS " : "FAIL ") +
                          "Fresh hike starts with active gameplay");
                hud.OpenPause();
                hud.ReturnToTitle();
                deadline = Time.realtimeSinceStartup + 60;
                while (SceneManager.GetActiveScene().name != "ArunikaMainMenu" && Time.realtimeSinceStartup < deadline)
                    yield return null;
                yield return null;
                yield return null;
                menu = FindAnyObjectByType<ArunikaMainMenu>();
                lines.Add((menu != null && FindAnyObjectByType<MountainPlayer>() == null && Time.timeScale == 1
                               ? "PASS "
                               : "FAIL ") +
                          "Returning to standalone menu unloads expedition and clears pause");
                lines.Add((menu != null && menu.preview.outfit == outfit && menu.preview.hairstyle == hair &&
                                   menu.preview.face == face
                               ? "PASS "
                               : "FAIL ") +
                          "Character retained on return to menu");
            }
            File.WriteAllLines("Assets/HikingWorld/Reports/MenuSceneRoundTrip.txt", lines);
            Destroy(gameObject);
        }
    }
}
