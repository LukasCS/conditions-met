// Keeps GameSettings in a small text file. A missing, broken or strange file never stops the game.
using System;
using System.IO;
using CM.Contracts;
using UnityEngine;

namespace CM.App
{
    public sealed class SettingsFile
    {
        readonly string file;
        string kept = "";
        float look;

        /// file "" = keep nothing.
        public SettingsFile(string file) { this.file = file ?? ""; }

        public GameSettings Load()
        {
            var s = new GameSettings();
            if (file != "" && File.Exists(file))
            {
                try { JsonUtility.FromJsonOverwrite(File.ReadAllText(file), s); }
                catch (Exception e) { Debug.LogWarning("CM SETTINGS could not be read, the normal ones are used: " + e.Message); s = new GameSettings(); }
            }
            Repair(s);
            kept = JsonUtility.ToJson(s, true);
            return s;
        }

        static void Repair(GameSettings s)
        {
            var normal = new GameSettings();
            if (s.SnapDegrees < 15 || s.SnapDegrees > 90) s.SnapDegrees = normal.SnapDegrees;
            s.LandHeightOffset = float.IsNaN(s.LandHeightOffset) ? 0 : Mathf.Clamp(s.LandHeightOffset, -0.4f, 0.4f);
            s.Volume = float.IsNaN(s.Volume) ? normal.Volume : Mathf.Clamp01(s.Volume);
            s.MusicVolume = float.IsNaN(s.MusicVolume) ? normal.MusicVolume : Mathf.Clamp01(s.MusicVolume);
            s.VoiceVolume = float.IsNaN(s.VoiceVolume) ? normal.VoiceVolume : Mathf.Clamp01(s.VoiceVolume);
            s.EffectsVolume = float.IsNaN(s.EffectsVolume) ? normal.EffectsVolume : Mathf.Clamp01(s.EffectsVolume);
        }

        /// Call it every frame: it looks once in two seconds and writes only when something has changed.
        public void Tick(GameSettings s, float seconds) { if ((look += seconds) >= 2) Save(s); }

        public void Save(GameSettings s)
        {
            look = 0;
            if (file == "") return;
            string now = JsonUtility.ToJson(s, true);
            if (now == kept && File.Exists(file)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                // First beside it, then in its place: a power cut never leaves half a file.
                string beside = file + ".new";
                File.WriteAllText(beside, now);
                if (File.Exists(file)) File.Replace(beside, file, null); else File.Move(beside, file);
                kept = now;
            }
            catch (Exception e) { Debug.LogWarning("CM SETTINGS could not be written: " + e.Message); kept = now; }
        }
    }
}
