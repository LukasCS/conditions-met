using System;
using UnityEngine;

namespace CM.Audio
{
    /// Voice files are Resources/Voice/<line id>.wav. tools/voices.ps1 makes temporary ones and writes the mark below into them.
    public static class VoiceFiles
    {
        public const string TempMark = "CM-TEMP-VOICE";

        /// The command line switch -novoice turns all voice files off. The captions stay.
        public static bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-novoice") < 0;

        public static AudioClip Load(string lineId) => Enabled ? Resources.Load<AudioClip>("Voice/" + lineId) : null;
    }
}
