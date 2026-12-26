// Temporary voices (tools/voices.ps1) must not be in a public build (DESIGN.md 12.4). This runs inside every Unity build.
//   Normal build (a test build of the owner): builds, and puts DO_NOT_PUBLISH_temporary_voices.txt next to the program.
//   Public build (environment CM_PUBLIC_BUILD=1 or command line -publicBuild): stops with an error.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CM.Audio
{
    public sealed class TempVoiceGuard : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public const string Note = "DO_NOT_PUBLISH_temporary_voices.txt";

        public int callbackOrder => 0;

        public static bool PublicBuild =>
            Environment.GetEnvironmentVariable("CM_PUBLIC_BUILD") == "1" ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-publicBuild") >= 0;

        /// Voice files under this Assets folder that carry the temporary mark.
        public static List<string> Find(string assetsFolder)
        {
            var found = new List<string>();
            byte[] mark = Encoding.ASCII.GetBytes(VoiceFiles.TempMark);
            foreach (string file in Directory.GetFiles(assetsFolder, "*.wav", SearchOption.AllDirectories))
                if (file.Replace('\\', '/').Contains("/Resources/Voice/") && Contains(File.ReadAllBytes(file), mark)) found.Add(file);
            return found;
        }

        public static void Check(IReadOnlyList<string> temporary, bool publicBuild)
        {
            if (temporary.Count == 0) return;
            string what = temporary.Count + " temporary voice files are in Resources/Voice";
            if (publicBuild)
                throw new BuildFailedException("CM PUBLIC BUILD REFUSED: " + what + ". Remove them (pwsh tools/voices.ps1 -Remove) or record real ones.");
            Debug.LogWarning("CM " + what + ". This build is for testing only, do not publish it.");
        }

        public void OnPreprocessBuild(BuildReport report) => Check(Find(Application.dataPath), PublicBuild);

        public void OnPostprocessBuild(BuildReport report)
        {
            string folder = Path.GetDirectoryName(report.summary.outputPath);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            string note = Path.Combine(folder, Note);
            if (Find(Application.dataPath).Count > 0)
                File.WriteAllText(note, "This build holds temporary computer voices made with the Windows speech program. Do not publish it.\n");
            else if (File.Exists(note)) File.Delete(note);
        }

        static bool Contains(byte[] all, byte[] part)
        {
            for (int i = 0; i + part.Length <= all.Length; i++)
            {
                int k = 0;
                while (k < part.Length && all[i + k] == part[k]) k++;
                if (k == part.Length) return true;
            }
            return false;
        }
    }
}
#endif
