using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CM.Story
{
    /// The bedroom of S1 to S5: all things on their places, the light, the ten years, the fridge, the last can.
    /// The models and the places ("spot.") come from CM.Art, see ArtGuide.cs. The room lies around 0,0,0.
    internal sealed class RoomSet
    {
        public const int Years = 6;             // six clicks, more than a year each
        const int Cans = 12, Boxes = 6, Pages = 10;
        const float PopSeconds = 0.5f, FridgeOpen = 105;

        sealed class Pile { public Transform T; public float From, Shown; }

        // Used only when the shell has no place for a thing: x, y, z, turn. Middle of the floor = 0,0,0. Desk at +Z.
        static readonly Dictionary<string, Vector4> Places = new Dictionary<string, Vector4>
        {
            { "room.bed", new Vector4(-1.05f, 0, 0.1f, 90) }, { "room.desk", new Vector4(0.2f, 0, 1.4f, 180) }, { "room.chair", new Vector4(0.2f, 0, 0.75f, 0) },
            { "room.monitor", new Vector4(0.2f, 0.74f, 1.55f, 180) }, { "room.keyboard", new Vector4(0.15f, 0.74f, 1.25f, 180) },
            { "room.mouse", new Vector4(0.52f, 0.74f, 1.25f, 180) }, { "room.lamp", new Vector4(0.85f, 0.74f, 1.5f, 180) },
            { "room.shelf", new Vector4(1.4f, 0, 0.1f, -90) }, { "room.window", new Vector4(-0.95f, 1.45f, 1.8f, 180) },
            { "room.photo", new Vector4(1.35f, 1.15f, 0.1f, -90) }, { "room.letter", new Vector4(1.35f, 0.8f, 0.1f, -90) },
            { "room.calendar", new Vector4(1.6f, 1.5f, 0.9f, -90) }, { "room.fridge", new Vector4(1.15f, 0, -1.45f, 0) },
        };

        readonly Services s;
        readonly List<Pile> piles = new List<Pile>();
        readonly Transform[] pages = new Transform[Pages];
        readonly Vector3[] pageHome = new Vector3[Pages];
        readonly float[] pageFall = new float[Pages];
        readonly GameObject shell, window;
        readonly Transform view, inside;
        readonly GameObject daylight;
        readonly Material dayGlow;
        readonly Dictionary<string, GameObject> things = new Dictionary<string, GameObject>();
        readonly Light lamp, screenLight, windowLight, fridgeLight;
        float years, door, doorWanted, day, shownDay = -1, lampPower = 1;
        // the can after it was taken
        IHand canHand;
        Vector3 canSpeed, canFrom;
        Quaternion canTurnFrom;
        float canFly = 1, canRoll;
        bool canFalls;

        public readonly GameObject Root;
        public readonly MonitorScreen Screen;
        public GameObject Can { get; }
        public Transform FridgeDoor { get; }

        public RoomSet(Services services)
        {
            s = services;
            Root = new GameObject("Room");
            shell = s.Art.Create("room.shell", Root.transform);
            foreach (string id in Places.Keys) things[id] = Put(id);
            window = things["room.window"];
            view = window.transform.Find("view");
            // The model outside is a night. By day this bright sky lies over it, the houses stay as pale shapes.
            daylight = new Shape().Panel(1.45f, 1.35f, new Color(0.34f, 0.36f, 0.38f), new Color(0.50f, 0.60f, 0.74f)).Make("Daylight", window.transform, dayGlow = new Material(Look.Glow), false);
            daylight.transform.localPosition = new Vector3(0, 0, -0.125f);

            GameObject calendar = things["room.calendar"];
            for (int i = 0; i < Pages; i++)
            {
                pages[i] = calendar.transform.Find("page." + (i + 1));
                pageFall[i] = -1;
                if (pages[i] != null) pageHome[i] = pages[i].localPosition;
            }

            for (int i = 0; i < Boxes; i++) AddPile("room.pizzabox", i, Boxes, 0.35f);
            for (int i = 0; i < Cans; i++) AddPile("room.can", i, Cans, 0.1f);

            GameObject fridge = things["room.fridge"];
            FridgeDoor = fridge.transform.Find("door");
            inside = fridge.transform.Find("inside");
            Transform canPlace = Look.Find(fridge.transform, "spot.room.can");
            Can = s.Art.Create("room.can", canPlace != null ? canPlace : fridge.transform);
            if (canPlace == null) Can.transform.localPosition = new Vector3(0, 0.9f, 0.1f);

            Transform bulb = Look.Find(things["room.lamp"].transform, "bulb");
            lamp = NewLight("Lamp light", (bulb != null ? bulb.position : things["room.lamp"].transform.position + Vector3.up * 0.35f) + window.transform.forward * 0.26f + Vector3.up * 0.06f, Look.Warm, 1.5f, 4.2f, true);
            Transform glass = Look.Find(things["room.monitor"].transform, "screen");
            Screen = new MonitorScreen(s, glass != null ? glass : things["room.monitor"].transform, glass != null);
            screenLight = NewLight("Screen light", Screen.Middle + Screen.Front * 0.3f, new Color(0.45f, 0.62f, 1f), 0.4f, 3.4f, false);
            windowLight = NewLight("Window light", window.transform.position + window.transform.forward * 0.35f, new Color(0.5f, 0.6f, 0.9f), 0.2f, 3.6f, false);
            fridgeLight = NewLight("Fridge light", fridge.transform.position + Vector3.up * 0.8f + fridge.transform.forward * 0.45f, new Color(0.8f, 0.93f, 1f), 0, 3f, false);
            Backdrop.Inside(s, new Color(0.075f, 0.07f, 0.135f));
            SetYears(0);
            SetFridge(0, true);
        }

        public GameObject this[string id] => things[id];
        public Vector3 ChairFloor { get { Vector3 p = things["room.chair"].transform.position; p.y = 0; return p; } }
        public Vector3 FridgeFront => things["room.fridge"].transform.forward;
        /// Where he stands beside the open fridge.
        public Vector3 FridgeFloor { get { Vector3 p = things["room.fridge"].transform.position + FridgeFront * 0.92f - things["room.fridge"].transform.right * 0.12f; p.y = 0; return p; } }
        public Vector3 HandlePlace { get { Transform h = Look.Find(things["room.fridge"].transform, "handle"); return h != null ? h.position : things["room.fridge"].transform.position + Vector3.up + FridgeFront * 0.35f; } }
        public float YawTo(Vector3 from, string id) => Look.YawOf(things[id].transform.position - from);

        Transform SpotOf(string name) => Look.Find(shell.transform, "spot." + name);

        GameObject Put(string id)
        {
            Transform spot = SpotOf(id);
            GameObject go = s.Art.Create(id, spot != null ? spot : Root.transform);
            if (spot != null) return go;
            Vector4 p = Places[id];
            go.transform.SetPositionAndRotation(new Vector3(p.x, p.y, p.z), Quaternion.Euler(0, p.w, 0));
            return go;
        }

        void AddPile(string id, int i, int count, float first)
        {
            Transform spot = SpotOf(id + "." + (i + 1));
            GameObject go = s.Art.Create(id, spot != null ? spot : Root.transform);
            if (spot == null) go.transform.position = new Vector3(-0.3f - i * 0.12f % 0.9f, 0, -0.4f + i % 4 * 0.13f);
            piles.Add(new Pile { T = go.transform, From = Mathf.Lerp(first, Years - 0.6f, i / (count - 1f)) });
        }

        Light NewLight(string name, Vector3 at, Color colour, float power, float range, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = colour; l.intensity = power; l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.8f; l.shadowBias = 0.12f; l.shadowNormalBias = 0.8f; l.shadowNearPlane = 0.15f;
            if (shadows) l.GetUniversalAdditionalLightData().usePipelineSettings = false;     // or the two numbers above do nothing
            return l;
        }

        // ---------------------------------------------------------------- the ten years

        public float YearsNow => years;

        /// 0 = the first evening, 6 = ten years later. Cans and boxes grow, pages fall, dust and grey come.
        public void SetYears(float value)
        {
            bool back = value < years;
            years = value;
            float old = value / Years;
            int gone = Mathf.RoundToInt(old * Pages);
            for (int i = 0; i < Pages; i++)
            {
                if (pages[i] == null) continue;
                if (i < gone && pageFall[i] < 0) pageFall[i] = back ? 1 : 0;
                if (i >= gone) { pageFall[i] = -1; pages[i].gameObject.SetActive(true); pages[i].localPosition = pageHome[i]; pages[i].localRotation = Quaternion.identity; }
            }
            Age(shell, old * 0.55f, Color.Lerp(Color.white, new Color(0.84f, 0.80f, 0.74f), old));
            foreach (string id in new[] { "room.bed", "room.shelf", "room.desk", "room.chair", "room.calendar", "room.fridge" })
                Age(things[id], old * 0.35f, Color.Lerp(Color.white, new Color(0.88f, 0.84f, 0.78f), old));
            Age(things["room.photo"], old * 0.75f, Color.Lerp(Color.white, new Color(0.62f, 0.60f, 0.56f), old));
            Age(things["room.letter"], old * 0.4f, Color.Lerp(Color.white, new Color(0.86f, 0.78f, 0.6f), old));
        }

        static void Age(GameObject thing, float grey, Color tint) => ShaderNames.SetLook(thing, 0, grey, tint);

        /// All piles and pages at once at their end, without falling or growing.
        public void Settle()
        {
            foreach (var p in piles) p.Shown = years >= p.From ? 1 : 0;
            for (int i = 0; i < Pages; i++) if (pageFall[i] >= 0) pageFall[i] = 1;
            ShowPiles(0);
            canFly = 1;
        }

        void ShowPiles(float deltaTime)
        {
            foreach (var p in piles)
            {
                p.Shown = Mathf.MoveTowards(p.Shown, years >= p.From ? 1 : 0, deltaTime / PopSeconds);
                bool on = p.Shown > 0;
                if (p.T.gameObject.activeSelf != on) p.T.gameObject.SetActive(on);
                p.T.localScale = Vector3.one * Mathf.Max(0.001f, Look.Smooth(p.Shown));
            }
            for (int i = 0; i < Pages; i++)
            {
                if (pages[i] == null || pageFall[i] < 0) continue;
                pageFall[i] = Mathf.Min(1, pageFall[i] + deltaTime / 0.9f);
                float f = pageFall[i];
                pages[i].localPosition = pageHome[i] + new Vector3(Mathf.Sin(f * 7) * 0.05f, -1.1f * f * f, 0.10f * f);
                pages[i].localRotation = Quaternion.Euler(-50 * f, 0, 35 * f);
                if (f >= 1 && pages[i].gameObject.activeSelf) pages[i].gameObject.SetActive(false);
            }
        }

        /// 0 = night, 1 = day. Behind the window and in the room.
        public void SetDay(float value) => day = Mathf.Clamp01(value);

        /// Light of the small warm lamp, 0..1.
        public void SetLamp(float power) => lampPower = power;

        // ---------------------------------------------------------------- fridge and can

        /// 0 = closed, 1 = open.
        public void SetFridge(float open, bool atOnce = false) { doorWanted = open; if (atOnce) { door = open; ShowDoor(); } }
        public float FridgeNow => door;

        void ShowDoor()
        {
            if (FridgeDoor != null) FridgeDoor.localRotation = Quaternion.Euler(0, FridgeOpen * Look.Smooth(door), 0);
            if (inside != null && inside.gameObject.activeSelf != door > 0.02f) inside.gameObject.SetActive(door > 0.02f);
            fridgeLight.intensity = 1.5f * door;
        }

        public bool CanTaken => canHand != null;
        public bool CanDropped => canFalls;
        public Side CanSide => canHand != null ? canHand.Side : Side.Right;

        /// The can comes into this hand and stays there, also when the fingers of the player open.
        public void TakeCan(IHand hand)
        {
            canHand = hand; canFly = 0; canFalls = false;
            canFrom = Can.transform.position; canTurnFrom = Can.transform.rotation;
            Can.transform.SetParent(Root.transform, true);
            Can.transform.localScale = Vector3.one;
        }

        /// The fingers have opened. It falls, hits the floor and rolls towards the desk.
        public void DropCan()
        {
            if (canFalls) return;
            Can.transform.SetParent(Root.transform, true);
            canHand = null; canFalls = true;
            canSpeed = Look.Flat(new Vector3(0, 0, 1.2f) - Can.transform.position) * 0.35f;
        }

        void MoveCan(float deltaTime)
        {
            Transform t = Can.transform;
            if (canHand != null)
            {
                canFly = Mathf.Min(1, canFly + deltaTime / 0.2f);
                Pose palm = canHand.Palm;
                // The can lies across the palm, under the fingers.
                Quaternion turn = palm.rotation * Quaternion.Euler(0, 0, 90);
                Vector3 at = palm.position - palm.up * 0.045f + palm.forward * 0.015f - turn * Vector3.up * 0.058f;
                t.SetPositionAndRotation(Vector3.Lerp(canFrom, at, Look.Smooth(canFly)), Quaternion.Slerp(canTurnFrom, turn, canFly));
                return;
            }
            if (!canFalls) return;
            const float radius = 0.033f;
            Vector3 p = t.position;
            canSpeed.y -= 9.81f * deltaTime;
            p += canSpeed * deltaTime;
            Vector3 way = Look.Flat(canSpeed);
            Quaternion lying = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up) * Quaternion.Euler(90, 0, 0);
            if (p.y <= radius)
            {
                p.y = radius;
                if (canSpeed.y < -0.4f) { s.Audio.Play("room.can", p, Mathf.Clamp01(-canSpeed.y / 3)); canSpeed.y *= -0.3f; canSpeed.x *= 1.25f; canSpeed.z *= 1.25f; }
                else canSpeed.y = 0;
                float slow = Mathf.Exp(-deltaTime * 0.55f);
                canSpeed.x *= slow; canSpeed.z *= slow;
            }
            // It stops at the legs of the desk.
            if (p.z > 1.0f || Mathf.Abs(p.x) > 1.45f) { canSpeed.x = canSpeed.z = 0; }
            canRoll += new Vector2(canSpeed.x, canSpeed.z).magnitude * deltaTime / radius * Mathf.Rad2Deg;
            t.SetPositionAndRotation(p, Quaternion.Slerp(t.rotation, lying * Quaternion.Euler(0, canRoll, 0), deltaTime * 9));
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(float deltaTime)
        {
            ShowPiles(deltaTime);
            MoveCan(deltaTime);
            if (door != doorWanted) { door = Mathf.MoveTowards(door, doorWanted, deltaTime / 0.7f); ShowDoor(); }
            Screen.Tick(deltaTime);
            screenLight.intensity = Screen.Power;
            screenLight.color = Screen.LightColour;
            lamp.intensity = 1.25f * lampPower;
            windowLight.intensity = Mathf.Lerp(0.18f, 1.5f, day);
            windowLight.color = Color.Lerp(new Color(0.5f, 0.6f, 0.95f), new Color(0.95f, 0.93f, 0.88f), day);
            if (Mathf.Abs(day - shownDay) < 0.005f) return;
            shownDay = day;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.075f, 0.07f, 0.135f), new Color(0.26f, 0.27f, 0.32f), day);
            dayGlow.SetColor("_Color", Color.white * day);
            if (daylight.activeSelf != day > 0.01f) daylight.SetActive(day > 0.01f);
        }

        public void Kill()
        {
            Screen.Kill();
            Look.Kill(Root);
            Look.Kill(dayGlow);
        }
    }
}
