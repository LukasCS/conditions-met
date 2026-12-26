using System;
using UnityEngine;
using UnityEngine.XR.Management;

namespace CM.Player
{
    /// Starts and stops OpenXR from code (DESIGN.md 15.5). Nothing else in the game touches the headset software.
    public static class XrStart
    {
        static bool running;

        /// Why there is no headset picture. Empty when it runs.
        public static string Problem { get; private set; } = "";

        /// False = play on the flat screen.
        public static bool Begin()
        {
            if (running) return true;
            Problem = "";
            XRManagerSettings manager = Manager;
            if (manager == null) { Problem = "This build has no VR settings"; return false; }
            try
            {
                if (manager.activeLoader == null) manager.InitializeLoaderSync();
                if (manager.activeLoader == null) { Problem = "No headset was found"; return false; }
                manager.StartSubsystems();
                running = true;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("CM VR did not start: " + e);
                Problem = "The headset software did not start";
                running = true;
                End();
                return false;
            }
        }

        public static void End()
        {
            if (!running) return;
            running = false;
            XRManagerSettings manager = Manager;
            if (manager == null || manager.activeLoader == null) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        static XRManagerSettings Manager => XRGeneralSettings.Instance == null ? null : XRGeneralSettings.Instance.Manager;
    }
}
