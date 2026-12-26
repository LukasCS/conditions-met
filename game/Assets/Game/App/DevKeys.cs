// Developer keys of the flat mode (DESIGN.md 16). F1 and F9 always, the others only with -dev. They are no part of the game.
using System;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CM.App
{
    internal sealed class DevKeys : MonoBehaviour
    {
        public GameApp App;
        bool onlyLook, numbers;
        float frame = 1 / 60f;
        int pictures;
        GUIStyle style;

        public void OnlyLook(GameApp app) { App = app; onlyLook = true; }

        void Update()
        {
            frame = Mathf.Lerp(frame, Time.unscaledDeltaTime, 0.05f);
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) numbers = !numbers;
            if (k.f9Key.wasPressedThisFrame) App.SavePicture("F9-" + DateTime.Now.ToString("HHmmss") + "-" + ++pictures, Screen.width, Screen.height);
            if (onlyLook) return;
            if (k.f2Key.wasPressedThisFrame && !App.Ended && App.Returning == null) { App.Next(); return; }
            if (k.f3Key.wasPressedThisFrame) NextGift();
            ISim sim = App.StageId == StageIds.Battle && App.Returning == null ? App.Battle.Sim : null;
            if (sim == null) return;
            if (k.f4Key.wasPressedThisFrame) SimDev.AddResources(sim, 500);
            if (k.f5Key.wasPressedThisFrame) SimDev.NextWaveNow(sim);
            if (k.f6Key.wasPressedThisFrame) SimDev.Win(sim);
            if (k.f7Key.wasPressedThisFrame) SimDev.Lose(sim);
            if (k.pKey.wasPressedThisFrame) App.Battle.Speed = App.Battle.Speed >= 16 ? 1 : App.Battle.Speed * 4;
        }

        /// The gift belongs to the beginning of a valley, so a running battle begins again with it.
        void NextGift()
        {
            RunState run = App.Services.Run;
            run.Gift = (GiftKind)((int)run.Gift % 7 + 1);
            if (App.StageId == StageIds.Battle && App.Returning == null) App.GoTo(StageIds.Battle);
        }

        void OnGUI()
        {
            if (!numbers || App.Services == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = false };
            string text = $"{App.StageId}   {frame * 1000:0.0} ms, {1 / Mathf.Max(frame, 1e-4f):0} pictures per second, scene {App.StageMilliseconds:0.00} ms";
            ISim sim = App.StageId == StageIds.Battle ? App.Battle.Sim : null;
            if (sim != null)
            {
                Command c = App.Battle.LastCommand;
                text += $"\n{sim.Units.Count} units, {sim.Buildings.Count} buildings, time {sim.Time:0} s x {App.Battle.Speed:0}, life {App.Services.Run.Life}, gift {App.Services.Run.Gift}"
                      + $"\nlast command {(c == null ? "none" : c.Type.ToString())}, last refusal {App.Battle.LastRefusal}, tutorial {App.Battle.TutorialStep}";
            }
            GUI.color = Color.black; GUI.Label(new Rect(17, 13, 1400, 120), text, style);
            GUI.color = Color.white; GUI.Label(new Rect(16, 12, 1400, 120), text, style);
        }
    }
}
