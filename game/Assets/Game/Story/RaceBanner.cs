using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// The standing banner of a people, for the choice of the people (S10) and of the campaign.
    internal static class RaceBanner
    {
        public static GameObject Make(RaceInfo info, Transform parent) =>
            Make("Race " + info.Name, parent, info.ClothHex, info.SignHex, (c, colour) => Sign(c, info.Race, colour));

        /// name = name of the object. The pole stands at its zero point, the front of the cloth looks to -Z.
        public static GameObject Make(string name, Transform parent, string clothHex, string signHex, System.Action<Shape, Color> drawSign)
        {
            Color wood = Look.Lin("#6B4428"), cloth = Look.Lin(clothHex), sign = Look.Lin(signHex);
            GameObject go = new Shape().Rod(Vector3.zero, Vector3.up * 1.72f, 0.022f, 0.018f, wood).Rod(new Vector3(-0.25f, 1.62f, 0), new Vector3(0.25f, 1.62f, 0), 0.014f, 0.014f, wood)
                .Rod(Vector3.up * 1.72f, Vector3.up * 1.82f, 0.03f, 0, sign, 8).Rod(Vector3.zero, Vector3.up * 0.05f, 0.11f, 0.09f, Look.Lin("#8C857C"), 14).Make(name, parent, Look.Painted);
            // Cloth in soft folds, two tails at the end, front and back.
            var c = new Shape();
            const int Across = 10, Down = 14;
            Vector3 P(float u, float v)
            {
                float tail = v * (0.9f + 0.10f * Mathf.Abs(u) * 2);
                return new Vector3(u * 0.44f, 1.60f - tail * 0.92f, -0.018f + Mathf.Sin(u * 11 + v * 3) * 0.012f * (0.3f + v));
            }
            for (int y = 0; y < Down; y++)
                for (int x = 0; x < Across; x++)
                {
                    float u0 = x / (float)Across - 0.5f, u1 = (x + 1f) / Across - 0.5f, v0 = y / (float)Down, v1 = (y + 1f) / Down;
                    bool edge = x == 0 || x == Across - 1 || y == 0;
                    Color low = (edge ? sign * 0.8f : cloth) * Mathf.Lerp(0.95f, 0.62f, v1), high = (edge ? sign * 0.8f : cloth) * Mathf.Lerp(0.95f, 0.62f, v0);
                    low.a = high.a = 1;
                    c.Quad(P(u0, v1), P(u0, v0), P(u1, v0), P(u1, v1), low, high);
                    c.Quad(P(u1, v1) + Vector3.forward * 0.002f, P(u1, v0) + Vector3.forward * 0.002f, P(u0, v0) + Vector3.forward * 0.002f, P(u0, v1) + Vector3.forward * 0.002f, low, high);
                }
            drawSign(c, sign);
            c.Make("Cloth", go.transform, Look.Painted);
            return go;
        }

        /// A simple sign for each people: a hearth, a tree, a mountain, a horned mask.
        public static void Sign(Shape c, Race race, Color colour)
        {
            c.At = Matrix4x4.Translate(new Vector3(0, 1.16f, -0.040f));
            void Bar(float x0, float y0, float x1, float y1, float w) => c.Rod(new Vector3(x0, y0) * 0.01f, new Vector3(x1, y1) * 0.01f, w * 0.01f, w * 0.01f, colour, 6);
            switch (race)
            {
                case Race.Hearthfolk:
                    Bar(-11, -10, -11, 2, 1.2f); Bar(11, -10, 11, 2, 1.2f); Bar(-13, 1, 0, 13, 1.2f); Bar(13, 1, 0, 13, 1.2f); Bar(-11, -10, 11, -10, 1.2f);
                    Bar(0, -8, -4, -2, 1.1f); Bar(0, -8, 4, -2, 1.1f); Bar(-4, -2, 0, 5, 1.1f); Bar(4, -2, 0, 5, 1.1f);
                    break;
                case Race.Liraen:
                    Bar(0, -12, 0, 12, 1.2f);
                    for (int i = 0; i < 3; i++) { Bar(0, -5 + i * 5, -10 + i * 2, 3 + i * 4.5f, 1); Bar(0, -5 + i * 5, 10 - i * 2, 3 + i * 4.5f, 1); }
                    break;
                case Race.Dorrim:
                    Bar(-13, -9, -3, 10, 1.3f); Bar(-3, 10, 3, 0, 1.3f); Bar(3, 0, 6, 5, 1.3f); Bar(6, 5, 13, -9, 1.3f); Bar(-13, -9, 13, -9, 1.3f);
                    break;
                default:
                    Bar(-7, 4, -5, -9, 1.3f); Bar(7, 4, 5, -9, 1.3f); Bar(-5, -9, 5, -9, 1.3f); Bar(-7, 4, 7, 4, 1.3f); Bar(-7, 4, -13, 13, 1.2f); Bar(7, 4, 13, 13, 1.2f);
                    Bar(-4, -1, -2, -2, 1.1f); Bar(4, -1, 2, -2, 1.1f);
                    break;
            }
            c.At = Matrix4x4.identity;
        }
    }
}
