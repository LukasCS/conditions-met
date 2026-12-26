using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// The shrine above the valley: Ysmere, seven stones, seven broken banners, the six soldiers, the living village.
    /// It is built once for S8 and stays where it is until the end: the same place at human size and as a giant.
    internal sealed class ShrineSet
    {
        public const float Facing = 118, YsmereYaw = 96, YsmereAway = 3f, StoneAway = 1.1f, StoneHigh = 1.1f;
        public const string Valley = "hearthmere";
        static readonly Vector2 Centre2 = new Vector2(30, 118);

        readonly Services s;
        public readonly GameObject Root;
        public readonly GameObject Ysmere;
        public readonly GameObject[] Stones = new GameObject[7], Banners = new GameObject[7];
        public readonly List<Actor> Soldiers = new List<Actor>(), People = new List<Actor>();
        readonly List<GameObject> houses = new List<GameObject>();
        public readonly GlowPoints Lights;
        public WristRings Rings { get; private set; }
        public Vector3 Centre { get; }              // on the stone floor
        public ISim Sim { get; private set; }

        float kneel, kneelTo, talk, talkTo, offer, offerTo, fading = 0.35f, fadingTo = 0.35f, cover, coverTo, stones, stonesTo, chest = 1.05f;
        Vector3 gaze, gazeTo;
        float gazeFor;
        System.Func<Vector3> gazeAt;

        public ShrineSet(Services services)
        {
            s = services;
            Sim = SimFactory.Create(new MatchSetup { Gift = GiftKind.None });
            ShowValley(0);
            Root = new GameObject("Shrine");
            Vector3 ground = s.World.ToWorld(new V2(Centre2.x, Centre2.y));
            GameObject floor = s.Art.Create("shrine.floor", Root.transform);
            floor.transform.position = ground;
            Centre = new Vector3(ground.x, Top(floor, ground), ground.z);
            GameObject arch = s.Art.Create("shrine.arch", Root.transform);
            Vector3 archAt = Centre + Look.Yaw(Facing + 180) * 3.4f;
            arch.transform.SetPositionAndRotation(archAt, Quaternion.Euler(0, Facing, 0));

            Ysmere = s.Art.Create("goddess.ysmere", Root.transform);
            Ysmere.transform.SetPositionAndRotation(Centre + Look.Yaw(YsmereYaw) * YsmereAway, Quaternion.Euler(0, YsmereYaw + 180, 0));
            for (int i = 0; i < 7; i++)
            {
                Stones[i] = s.Art.Create("shrine.stone", Root.transform);
                Stones[i].transform.rotation = Quaternion.Euler(0, StoneYaw(i) + 180, 0);
                Banners[i] = s.Art.Create("shrine.banner", Root.transform);
                float yaw = -16 + i * 12.5f;
                Vector3 at = ground + Look.Yaw(yaw) * (5.3f + i % 2 * 0.7f);
                Banners[i].transform.SetPositionAndRotation(s.World.ToWorld(new V2(at.x, at.z)), Quaternion.Euler(0, yaw + 180 + (i * 37 % 30 - 15), 0));
            }
            Lights = new GlowPoints(Root.transform);
            Rings = new WristRings(s, Root.transform);
            gaze = gazeTo = Centre + Vector3.up * 1.6f;
            PlaceStones();
            Goddess();
        }

        static float Top(GameObject floor, Vector3 ground)
        {
            float top = ground.y;
            bool any = false;
            foreach (var r in floor.GetComponentsInChildren<Renderer>()) { top = any ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y; any = true; }
            return Mathf.Clamp(top, ground.y, ground.y + 0.8f);
        }

        static float StoneYaw(int i) => Facing + (i - 3) * 27;
        public Vector3 StoneTop(int i) => Centre + Look.Yaw(StoneYaw(i)) * StoneAway + Vector3.up * chest;
        public Vector3 GiftPlace(int i)
        {
            Transform spot = Stones[i].transform.Find("spot.gift");
            return spot != null ? spot.position : StoneTop(i);
        }

        /// The valley around it, at this hour (0 = sunrise, 1 = morning).
        public void ShowValley(float hour)
        {
            s.World.Show(Valley, Sim.Map);
            s.Rig.Camera.clearFlags = CameraClearFlags.Skybox;
            if (!(s.World is IValleyMood mood)) return;
            mood.SetNodes(Sim.Nodes);
            mood.SetHour(hour);
            mood.SetFading(fading);
            mood.SetSunCover(cover);
        }

        // ---------------------------------------------------------------- people

        /// Buildings and people of the valley. sim = the battle that has just been won, null = the first morning.
        public void Populate(ISim sim = null)
        {
            Empty();
            if (sim != null) Sim = sim;
            foreach (var b in Sim.Buildings)
            {
                GameObject go = s.Art.Create(ArtIds.Building(b.Kind, Sim.Player.Age), Root.transform);
                go.transform.SetPositionAndRotation(s.World.ToWorld(b.Pos), Quaternion.Euler(0, b.QuarterTurns * 90, 0));
                houses.Add(go);
            }
            foreach (var u in Sim.Units)
                People.Add(new Actor(s, Root.transform, u.Kind, u.Team, new Vector2(u.Pos.X, u.Pos.Z), u.FacingDeg));
        }

        public void CallSoldiers()
        {
            if (Soldiers.Count > 0) return;
            // On the path that goes down to the village, in two rows, looking up to the shrine.
            Vector2 middle = Centre2 + Flat(142) * 10.5f;
            for (int i = 0; i < 6; i++)
            {
                Vector2 at = middle + Flat(142 + 90) * ((i % 3 - 1) * 1.7f) + Flat(142) * (i / 3 * 1.8f);
                Soldiers.Add(new Actor(s, Root.transform, UnitKind.Swordsman, Team.Player, at, 142 + 180));
            }
        }

        public void Empty()
        {
            foreach (var h in houses) Look.Kill(h);
            foreach (var a in People) a.Kill();
            foreach (var a in Soldiers) a.Kill();
            houses.Clear(); People.Clear(); Soldiers.Clear();
        }

        public static Vector2 Flat(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static Vector2 At(float yaw, float away) => Centre2 + Flat(yaw) * away;

        // ---------------------------------------------------------------- Ysmere

        public void Kneel(bool down) => kneelTo = down ? 1 : 0;
        public void Offer(bool open) => offerTo = open ? 1 : 0;
        public void Talk(bool on) => talkTo = on ? 1 : 0;
        public void Gaze(System.Func<Vector3> at) { gazeAt = at; }
        public float KneelNow => kneel;
        /// 0..1: the grey line in the north, and the sun behind a cloud.
        public void SetFading(float amount) => fadingTo = amount;
        public void SetSunCover(float amount) => coverTo = amount;
        /// The seven stones come out of the ground to the height of his chest.
        public void RaiseStones(bool up) => stonesTo = up ? 1 : 0;
        public bool StonesUp => stones >= 1;

        public void Settle()
        {
            kneel = kneelTo; offer = offerTo; talk = talkTo; stones = stonesTo; fading = fadingTo; cover = coverTo;
            PlaceStones(); Goddess(); Mood();
        }

        void Goddess()
        {
            Look.Tell(Ysmere, "SetKneel", Look.Smooth(kneel));
            Look.Tell(Ysmere, "SetTalk", talk);
            Look.Tell(Ysmere, "SetOffer", Look.Smooth(offer));
            Look.Tell(Ysmere, "SetCracks", fading);
            Look.Tell(Ysmere, "LookAtPoint", gaze);
        }

        void Mood()
        {
            if (!(s.World is IValleyMood mood)) return;
            mood.SetFading(fading);
            mood.SetSunCover(cover);
        }

        void PlaceStones()
        {
            float eyes = s.Rig.Level == ViewLevel.Human ? s.Rig.Head.position.y - Centre.y : 1.6f;
            if (s.Rig.Level == ViewLevel.Human) chest = Mathf.Clamp(eyes - 0.52f, 0.66f, 1.2f);
            float up = Mathf.Lerp(-1.35f, chest - StoneHigh, Look.Smooth(stones));
            for (int i = 0; i < 7; i++) Stones[i].transform.position = Centre + Look.Yaw(StoneYaw(i)) * StoneAway + Vector3.up * up;
            bool show = stones > 0.001f;
            foreach (var g in Stones) if (g.activeSelf != show) g.SetActive(show);
        }

        /// The light behind her with this number (1..7), or null.
        public Transform HerLight(int number) => Look.Find(Ysmere.transform, "light." + number);

        // ---------------------------------------------------------------- every frame

        public void Tick(float deltaTime)
        {
            foreach (var a in People) a.Tick(deltaTime);
            foreach (var a in Soldiers) a.Tick(deltaTime);
            bool moved = kneel != kneelTo || offer != offerTo;
            kneel = Mathf.MoveTowards(kneel, kneelTo, deltaTime / 2.6f);
            offer = Mathf.MoveTowards(offer, offerTo, deltaTime / 1.8f);
            talk = Mathf.MoveTowards(talk, talkTo, deltaTime / 0.35f);
            if (gazeAt != null) gazeTo = gazeAt();
            gaze = Vector3.Lerp(gaze, gazeTo, 1 - Mathf.Exp(-deltaTime * 2.2f));
            Goddess();
            if (stones != stonesTo)
            {
                stones = Mathf.MoveTowards(stones, stonesTo, deltaTime / 2.2f);
                PlaceStones();
            }
            if (fading != fadingTo || cover != coverTo)
            {
                fading = Mathf.MoveTowards(fading, fadingTo, deltaTime / 9);
                cover = Mathf.MoveTowards(cover, coverTo, deltaTime / 2.4f);
                Mood();
            }
            Rings?.Tick(deltaTime);
        }

        public void Draw() => Lights.Draw(s.Rig.Head.position);

        /// The battle begins: it shows its own people, houses and wrists. The shrine and Ysmere stay on their hill.
        public void LeaveToBattle()
        {
            Empty();
            Rings?.Kill(); Rings = null;
            Lights.All.Clear(); Lights.Draw(s.Rig.Head.position);
            offerTo = kneelTo = talkTo = 0;
            stonesTo = 1;
            Settle();
        }

        public void Kill()
        {
            Empty();
            Rings?.Kill();
            Lights.Kill();
            Look.Kill(Root);
            s.World.Hide();
        }
    }
}
