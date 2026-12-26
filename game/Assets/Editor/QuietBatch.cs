using UnityEditor;
using UnityEngine;

/// No test and no tool run may be heard: in batchmode the volume is 0 all the time.
[InitializeOnLoad]
static class QuietBatch
{
    static QuietBatch()
    {
        if (!Application.isBatchMode) return;
        AudioListener.volume = 0;
        EditorApplication.update += () => { if (AudioListener.volume != 0) AudioListener.volume = 0; };
    }
}
