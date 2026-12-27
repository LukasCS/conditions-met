// What the command line says (DESIGN.md 15.5 and 16).
//   -flat            no headset: mouse and keyboard, for developers
//   -dev             with -flat: the keys F2 to F7 and P
//   -script FILE     with a file of commands, see ScriptRunner.cs. No headset, nobody needs to touch anything
//   -shots FOLDER    where pictures of F9 and of the script go
//   -start S8        begins with this scene
//   -quitAfter 15    ends the program after so many seconds
//   -save FILE       keeps the save of the campaign in this file. Without it a script, -start, -dev and batch mode keep nothing
//   -novoice         only captions (read by CM.Audio)
using System;
using System.Globalization;
using System.IO;
using CM.Contracts;
using UnityEngine;

namespace CM.App
{
    public sealed class AppOptions
    {
        /// A play test puts its own options here before it loads the scene. Used once.
        public static AppOptions Next;

        public HandMode Mode = HandMode.Auto;
        public bool Dev;
        public string Script = "", Shots = "", Start = "";
        public float QuitAfter;
        /// Empty: nothing is read and nothing is kept.
        public string SettingsFile = "";
        /// The save of the campaign. Empty: nothing is read and nothing is kept.
        public string SaveFile = "";
        /// The program closes itself after the last scene.
        public bool QuitAtEnd;

        public static AppOptions Take()
        {
            AppOptions o = Next ?? From(Environment.GetCommandLineArgs(), Application.isBatchMode, Application.isEditor);
            Next = null;
            return o;
        }

        public static AppOptions From(string[] args, bool batch, bool editor)
        {
            string After(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : ""; }
            bool Has(string name) => Array.IndexOf(args, name) >= 0;
            var o = new AppOptions { Script = editor ? "" : After("-script"), Shots = After("-shots"), Start = After("-start") };
            float.TryParse(After("-quitAfter"), NumberStyles.Float, CultureInfo.InvariantCulture, out o.QuitAfter);
            bool flat = batch || Has("-flat");
            o.Mode = o.Script != "" ? HandMode.Script : flat ? HandMode.Flat : HandMode.Auto;
            o.Dev = flat && Has("-dev") && !batch;
            // Automatic runs never touch the settings of the player.
            if (!batch && o.Script == "") o.SettingsFile = Path.Combine(Application.persistentDataPath, "settings.json");
            // Only a normal start of the game uses the save of the player. The editor has one of its own.
            string own = After("-save");
            if (own != "") o.SaveFile = Path.GetFullPath(own);
            else if (!batch && o.Script == "" && o.Start == "" && !o.Dev) o.SaveFile = Path.Combine(Application.persistentDataPath, editor ? "save-editor.bin" : "save.bin");
            o.QuitAtEnd = !editor && o.Script == "";
            return o;
        }

        public string ShotsFolder
        {
            get
            {
                if (Shots != "") return Shots;
                string own = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts"));
                return Path.Combine(Directory.Exists(own) ? own : Application.persistentDataPath, "shots");
            }
        }
    }
}
