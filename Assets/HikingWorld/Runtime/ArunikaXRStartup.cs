using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

namespace HikingWorld
{
    /// <summary>Initialize XR after a visible landing frame, not before Unity loads its first scene.</summary>
    public static class ArunikaXRStartup
    {
        public static bool Ready => XRGeneralSettings.Instance != null &&
            XRGeneralSettings.Instance.Manager != null && XRGeneralSettings.Instance.Manager.activeLoader != null;

        public static IEnumerator Initialize()
        {
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null) yield break;
            if (manager.activeLoader == null)
                yield return manager.InitializeLoader();
            if (manager.activeLoader != null) manager.StartSubsystems();
            else Debug.LogWarning("Arunika: no supported OpenXR runtime. Continuing with screen/touch controls.");
        }
    }
}
