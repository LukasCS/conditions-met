// Trees, rocks, animals, clouds. At most 400 triangles each, because the valley has hundreds of them.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Nature
    {
        static Model Done(string id, Kit k, float shade = 0.9f, bool ground = true) { k.Darken(shade, ground, 26, 0.45f); return new Model(id, k); }

        /// Wings are child objects "wing.l" and "wing.r": CM.World may turn them round Z. Without that the bird sails.
        public static Model Bird(string id)
        {
            var k = new Kit(); Color c = P.Hex(0xE9E4DC), dark = P.Hex(0x5B6478);
            k.Use(c); k.Tube(new[] { V(0, 0, -0.42f), V(0, 0.02f, -0.10f), V(0, 0.03f, 0.16f), V(0, 0.06f, 0.34f), V(0, 0.05f, 0.44f) }, t => 0.025f + 0.115f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)) + (t > 0.7f ? 0.02f : 0), 7);
            k.Use(P.Hex(0xF0A030)); using (k.At(V(0, 0.05f, 0.44f), V(90, 0, 0))) k.Turn(4, 0.035f, 0, 0, 0.12f);
            k.Use(dark); k.Sheet(2, 1, (u, v) => V((u - 0.5f) * Lerp(0.30f, 0.10f, v), 0.01f, Lerp(-0.64f, -0.36f, v)));
            var m = Done(id, k, 0.4f, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var w = new Kit(); int side = s;
                w.Use(c); w.Sheet(4, 2, (u, v) => V(side * (side > 0 ? u : 1 - u) * 0.82f, 0.13f * Mathf.Sin((side > 0 ? u : 1 - u) * 2.2f), Lerp(-0.17f, 0.13f, v) * (1 - 0.72f * Mathf.Pow(side > 0 ? u : 1 - u, 2)) - 0.12f * (side > 0 ? u : 1 - u)), true, (u, v) => P.Mix(c, dark, (side > 0 ? u : 1 - u) > 0.7f || v < 0.2f ? 0.75f : 0));
                m.Add(new Model(s < 0 ? "wing.l" : "wing.r", w), V(s * 0.05f, 0.05f, 0.06f));
            }
            return m;
        }

        public static Model Cloud(string id)
        {
            // About 24 m long. Light above, blue shade below, so it also looks right from above.
            var k = new Kit { Bottom = 0.72f, Top = 1.05f };
            k.Use(P.Hex(0xF4F1F2));
            k.Lump(V(0, 0, 0), V(8.0f, 3.4f, 5.2f), 1, 0.22f, 51, false, 1.6f, 0.45f); k.Lump(V(-7.0f, -0.6f, 0.8f), V(5.2f, 2.2f, 3.8f), 1, 0.24f, 52, false, 1.7f, 0.42f);
            k.Lump(V(6.8f, -0.5f, -0.6f), V(5.6f, 2.5f, 4.0f), 1, 0.24f, 53, false, 1.6f, 0.45f); k.Lump(V(1.6f, 2.2f, 0.4f), V(4.6f, 2.8f, 3.6f), 1, 0.22f, 54, false, 1.6f);
            for (int i = 0; i < k.Col.Count; i++) { float t = Mathf.Clamp01(k.Nor[i].y * 0.5f + 0.5f); Color c = P.Mix(P.Hex(0xA9B4D8), P.Hex(0xFFF8EE), t); c.a = 0.62f; k.Col[i] = c; }     // shines a little: light goes through
            return new Model(id, k);
        }

        // ---- more, not in the list of the design ----

        public static Model GrassTuft(string id, int kind)
        {
            var k = new Kit { Bottom = 0.45f, Top = 1.1f }; k.Bend = p => Mathf.Max(0, p.y) * 0.5f;
            int n = kind == 2 ? 7 : 6;
            for (int i = 0; i < n; i++)
            {
                float v = Hash(i, kind, 80), h = kind == 2 ? 1.1f + 0.7f * v : 0.35f + 0.25f * v; Color c = kind == 2 ? P.Hex(0x7E9A48) : P.Mix(P.Grass, P.Hex(0xA9C65A), v);
                using (k.At(Polar(i * 137, 0.10f + 0.16f * v), V(0, i * 137, 0)))
                    k.Sheet(1, 2, (a, b) => V((a - 0.5f) * 0.085f * (1.05f - b), h * b, 0.28f * h * b * b), true, (a, b) => P.Mul(c, 0.55f + 0.6f * b));
                if (kind == 1 && i < 5) { Color f = i % 3 == 0 ? P.Hex(0xF2D34E) : i % 3 == 1 ? P.Hex(0xEDEBF2) : P.Hex(0xC97BD8); Vector3 at = Polar(i * 137, 0.26f + 0.2f * v, 0.36f + 0.2f * v); k.Use(P.Grass); k.Beam(V(at.x, 0, at.z), at, 0.018f, 0.018f); k.Use(f); using (k.At(at)) k.Turn(5, 0, -0.03f, 0.085f, 0.02f, 0.03f, 0.035f, 0, 0.06f); }
                if (kind == 2 && i % 2 == 0) { k.Use(P.Hex(0x7A4A2B)); using (k.At(Polar(i * 137, 0.10f + 0.16f * v) + Polar(i * 137, 0.28f * h, h - 0.05f))) k.Turn(5, 0, -0.02f, 0.045f, 0.02f, 0.045f, 0.24f, 0, 0.30f); }
            }
            return new Model(id, k);
        }
    }
}
