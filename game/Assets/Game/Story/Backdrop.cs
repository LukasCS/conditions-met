using CM.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Story
{
    /// The light and the background around a scene that is not the valley. The valley itself belongs to CM.World.
    internal static class Backdrop
    {
        static bool kept, fog;
        static AmbientMode mode;
        static Color sky, equator, ground, light;
        static float intensity;
        static Material skybox;
        static CameraClearFlags clear;
        static Color clearColour;

        /// Black everywhere, with this soft light on things.
        public static void Inside(Services s, Color ambient)
        {
            if (!kept)
            {
                kept = true;
                fog = RenderSettings.fog; mode = RenderSettings.ambientMode; light = RenderSettings.ambientLight; intensity = RenderSettings.ambientIntensity;
                sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
                skybox = RenderSettings.skybox;
                clear = s.Rig.Camera.clearFlags; clearColour = s.Rig.Camera.backgroundColor;
            }
            s.Rig.Camera.clearFlags = CameraClearFlags.SolidColor;
            s.Rig.Camera.backgroundColor = Color.black;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
        }

        /// Everything as it was before the first call of Inside. Call it before the valley is shown.
        public static void Restore(Services s)
        {
            if (!kept) return;
            kept = false;
            RenderSettings.fog = fog; RenderSettings.ambientMode = mode; RenderSettings.ambientLight = light; RenderSettings.ambientIntensity = intensity;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
            RenderSettings.skybox = skybox;
            if (s.Rig.Camera == null) return;
            s.Rig.Camera.clearFlags = clear; s.Rig.Camera.backgroundColor = clearColour;
        }
    }
}
