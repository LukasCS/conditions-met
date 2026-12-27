// Draws each mission from above, for looking at the plan of a valley without Unity:
//   pwsh tools/check.ps1 -Missions -Filter DrawPlans        pictures in the folder CM_PLANS, or artifacts/shots
// North is up. Blue = player, red = enemy, white = nobody. Yellow ring = goal, orange = where waves begin, violet = passage. OWNER: package 22.
#if !UNITY_5_3_OR_NEWER
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CM.Core;
using CM.Missions;
using NUnit.Framework;

namespace CM.Tests.MissionTests
{
    public class PlanPictures
    {
        const int Scale = 3, Size = 256 * Scale;
        byte[] rgb;

        void Dot(int x, int y, int r, int g, int b, float a = 1)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = (y * Size + x) * 3;
            rgb[i] = (byte)(rgb[i] * (1 - a) + r * a); rgb[i + 1] = (byte)(rgb[i + 1] * (1 - a) + g * a); rgb[i + 2] = (byte)(rgb[i + 2] * (1 - a) + b * a);
        }

        static (int x, int y) At(V2 p) => ((int)(p.X * Scale), Size - 1 - (int)(p.Z * Scale));

        void Disc(V2 p, float radius, int r, int g, int b, float a = 1, float inner = 0)
        {
            var (cx, cy) = At(p);
            int n = (int)Math.Ceiling(radius * Scale);
            for (int y = -n; y <= n; y++) for (int x = -n; x <= n; x++) { float d = (float)Math.Sqrt(x * x + y * y) / Scale; if (d <= radius && d >= inner) Dot(cx + x, cy + y, r, g, b, a); }
        }

        void Box(V2 p, float half, int r, int g, int b)
        {
            var (cx, cy) = At(p);
            int n = (int)(half * Scale);
            for (int y = -n; y <= n; y++) for (int x = -n; x <= n; x++) { bool edge = Math.Abs(x) >= n - 1 || Math.Abs(y) >= n - 1; Dot(cx + x, cy + y, edge ? 20 : r, edge ? 20 : g, edge ? 20 : b); }
        }

        void Way(V2 a, V2 b, int r, int g, int bl)
        {
            int n = (int)((b - a).Length * 2);
            for (int i = 0; i < n; i++) if (i % 6 < 3) Disc(a + (b - a) * ((float)i / n), 0.7f, r, g, bl);
        }

        [TestCaseSource(typeof(PlayerTests), nameof(PlayerTests.Ids)), Explicit("pictures for looking at")]
        public void DrawPlans(string id)
        {
            MissionData m = MissionBook.Of(id);
            ValleyMap land = ValleyData.MapOf(m.ValleyId);
            ISim s = PlayerTests.Make(id);
            rgb = new byte[Size * Size * 3];
            var ground = land.Data.Climate switch
            {
                Climate.SnowPass => (205, 214, 224), Climate.DeepForest => (92, 118, 78), Climate.CopperMountain => (168, 132, 102), Climate.Steppe => (178, 164, 112), Climate.GlassEdge => (150, 144, 138), _ => (128, 158, 92)
            };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float px = (x + 0.5f) / Scale, pz = (Size - y - 0.5f) / Scale;
                    var p = new V2(px, pz);
                    float light = 1 + (land.HeightAt(px, pz) - land.HeightAt(Math.Min(255, px + 1), Math.Max(0, pz - 1))) * -0.35f;
                    light = Math.Max(0.45f, Math.Min(1.35f, light));
                    var c = land.IsWater(p) ? (70, 120, 165) : land.IsRock(px, pz) ? (96, 88, 84) : !land.Walkable(p) ? (110, 98, 92) : ground;
                    if (land.InCave(p)) light *= 0.62f;
                    int i = (y * Size + x) * 3;
                    rgb[i] = (byte)Math.Min(255, c.Item1 * light); rgb[i + 1] = (byte)Math.Min(255, c.Item2 * light); rgb[i + 2] = (byte)Math.Min(255, c.Item3 * light);
                }
            foreach (Circle c in land.Data.Crossings) Disc(new V2(c.X, c.Z), c.R, 190, 160, 110, 0.6f);
            foreach (NodeState n in s.Nodes)
                if (n.Kind == ResourceKind.Wood) Disc(n.Pos, 1.1f, 38, 82, 44); else if (n.Kind == ResourceKind.Food) Disc(n.Pos, 1.1f, 200, 60, 110); else if (n.Kind == ResourceKind.Gold) Disc(n.Pos, 2.2f, 235, 196, 60); else Disc(n.Pos, 2.2f, 190, 190, 196);
            foreach (BuildingState b in s.Buildings) { float half = Rules.Of(b.Kind).Size / 2; if (b.Team == Team.Enemy) Box(b.Pos, half, 200, 60, 50); else if (b.Team == Team.Player) Box(b.Pos, half, 60, 110, 210); else Box(b.Pos, half, 240, 236, 220); }
            foreach (var w in m.Passages) { Way(w.A, w.B, 150, 90, 200); Disc(w.A, 4, 150, 90, 200, 1, 2.5f); Disc(w.B, 4, 150, 90, 200, 1, 2.5f); }
            foreach (UnitState u in s.Units) { Disc(u.Pos, 1.5f, 15, 15, 15); if (u.Team == Team.Enemy) Disc(u.Pos, 1.1f, 235, 50, 40); else if (u.Team == Team.Player) Disc(u.Pos, 1.1f, 80, 150, 255); else Disc(u.Pos, 1.1f, 255, 255, 255); }
            if (m.Waves.Length > 0) Disc(m.WavesFrom, 5, 245, 140, 30, 1, 3.5f);
            Disc(land.Data.Shrine, 3, 90, 230, 220, 1, 1.5f);
            if (m.WinBuilding >= 0) Goal(m.Buildings[m.WinBuilding].Pos, 9);
            switch (id)
            {
                case "hearth.2":
                    Goal(WhitePass.Beyond, WhitePass.BeyondRadius); Disc(WhitePass.SlideAt, MissionSigns.SlideRadius, 235, 60, 60, 0.8f, MissionSigns.SlideRadius - 1);
                    for (int i = 0; i <= WhitePass.Huts.Length; i++) Way(i == 0 ? WhitePass.Start : WhitePass.Huts[i - 1], i == WhitePass.Huts.Length ? WhitePass.Beyond : WhitePass.Huts[i], 60, 60, 60);
                    foreach (V2 h in WhitePass.Huts) Disc(h, WhitePass.HutWarm, 240, 150, 60, 0.8f, WhitePass.HutWarm - 0.8f);
                    break;
                case "liraen.1": Goal(WalkingWood.Grove, WalkingWood.GroveRadius); break;
                case "liraen.2":
                    Goal(SilentWood.East, SilentWood.EastRadius);
                    foreach (V2[] round in SilentWood.Rounds) for (int i = 0; i < round.Length; i++) Way(round[i], round[(i + 1) % round.Length], 230, 60, 50);
                    break;
                case "gorrak.1":
                    Goal(LongRoad.South, LongRoad.SouthRadius);
                    for (int i = 0; i < LongRoad.Road.Length; i++) Way(i == 0 ? LongRoad.North : LongRoad.Road[i - 1], LongRoad.Road[i], 60, 60, 60);
                    break;
            }
            string folder = Environment.GetEnvironmentVariable("CM_PLANS") ?? Path.Combine("artifacts", "shots");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "plan-" + id + ".png"), Png());
            TestContext.WriteLine(id + ": trees " + s.Nodes.Count(n => n.Kind == ResourceKind.Wood));
        }

        void Goal(V2 p, float radius) => Disc(p, radius, 250, 220, 60, 1, radius - 1.2f);

        // ---------------------------------------------------------------- a small writer for PNG files

        byte[] Png()
        {
            var raw = new byte[Size * (Size * 3 + 1)];
            for (int y = 0; y < Size; y++) Array.Copy(rgb, y * Size * 3, raw, y * (Size * 3 + 1) + 1, Size * 3);
            var packed = new MemoryStream();
            packed.Write(new byte[] { 0x78, 0x9c });
            using (var z = new DeflateStream(packed, CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
            uint a = 1, b = 0;
            foreach (byte v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; }
            packed.Write(new[] { (byte)(b >> 8), (byte)b, (byte)(a >> 8), (byte)a });
            var file = new MemoryStream();
            file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var head = new byte[13];
            head[2] = Size >> 8; head[3] = Size & 255; head[6] = Size >> 8; head[7] = Size & 255; head[8] = 8; head[9] = 2;
            Part(file, "IHDR", head); Part(file, "IDAT", packed.ToArray()); Part(file, "IEND", new byte[0]);
            return file.ToArray();
        }

        static void Part(Stream file, string name, byte[] data)
        {
            void Number(uint n) => file.Write(new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n });
            byte[] all = System.Text.Encoding.ASCII.GetBytes(name).Concat(data).ToArray();
            uint crc = 0xffffffff;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
            Number((uint)data.Length); file.Write(all); Number(crc ^ 0xffffffff);
        }
    }
}
#endif
