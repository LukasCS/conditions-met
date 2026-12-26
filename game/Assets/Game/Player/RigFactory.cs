using CM.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CM.Player
{
    public static class RigFactory
    {
        /// Auto starts the headset if there is one. Flat and Script never touch OpenXR.
        public static IPlayerRig Create(HandMode mode, GameSettings settings)
        {
            bool vr = mode == HandMode.Auto && !Application.isBatchMode && XrStart.Begin();
            var rig = new GameObject("Rig").AddComponent<PlayerRig>();
            rig.Make(settings, !vr);
            if (vr)
            {
                QualitySettings.vSyncCount = 0;         // the headset gives the beat
                Application.targetFrameRate = -1;
                // Controllers go on working when another window of the desktop has the focus.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            }
            else if (!Application.isBatchMode)
            {
                Application.targetFrameRate = 90;
                if (mode == HandMode.Auto) rig.ShowNotice(XrStart.Problem + ". Flat mode for developers.");
            }
            return rig;
        }
    }
}
