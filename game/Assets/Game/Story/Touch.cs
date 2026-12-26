using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// A thing the player can touch, press or pick up. The hand may be near it, or point at it with the ray.
    internal sealed class Touchable
    {
        public readonly string Id;
        public readonly GameObject Go;
        public Bounds Local;                    // in the space of the object

        public bool On = true;                  // off = the hands do not see it
        public bool CanTake;                    // a pinch lifts it, it follows the hand
        public bool GoesHome = true;            // slowly back to its place after letting go
        public float Hint;                      // 0..1 light that says "use me"
        public float Grey;                      // dust, age
        public Color Tint = Color.white;
        public bool ShowsLook = true;           // false: somebody else sets the look of this model

        // Set by Toucher in every frame.
        public bool Hover, Touched, Pressed, Released;   // Touched, Pressed and Released are true for one frame
        public bool WasTouched, WasPressed;     // stay true until the scene clears them: a hand that is faster than the scene is not forgotten
        public float Near = 9;                  // real metres from the nearest hand, 0 while a ray rests on it
        public IHand HeldBy;                    // the hand that pressed it and has not opened yet
        public float HeldFor;
        public Side LastSide;

        internal Vector3 HomeAt, GrabAt, FromAt;
        internal Quaternion HomeTurn, GrabTurn, FromTurn;
        internal float Fly, Return = -1, Glow, ShownGlow = -1, ShownGrey = -1;
        internal Color ShownTint;

        public Touchable(string id, GameObject go, Bounds? local = null)
        {
            Id = id; Go = go;
            Local = local ?? Measure(go);
            Rest();
        }

        /// The place it goes back to is where it is now.
        public void Rest() { HomeAt = Go.transform.localPosition; HomeTurn = Go.transform.localRotation; }

        public Vector3 Middle => Go.transform.TransformPoint(Local.center);
        public bool AtHome => HeldBy == null && Return < 0;

        /// Real metres are world metres / scale.
        public float DistanceTo(Vector3 world, float scale)
        {
            Vector3 p = Go.transform.InverseTransformPoint(world);
            return Vector3.Distance(world, Go.transform.TransformPoint(Local.ClosestPoint(p))) / scale;
        }

        /// World metres along the ray, or -1. Things far away are easier to hit: 3 degrees around them count as well.
        public float RayHit(Ray ray)
        {
            Vector3 origin = Go.transform.InverseTransformPoint(ray.origin), dir = Go.transform.InverseTransformDirection(ray.direction);
            Vector3 s = Go.transform.lossyScale;
            dir = new Vector3(dir.x / Safe(s.x), dir.y / Safe(s.y), dir.z / Safe(s.z));
            Bounds b = Local;
            float extra = Vector3.Distance(ray.origin, Middle) * 0.04f / Safe(s.x);
            b.Expand(extra);
            var local = new Ray(origin, dir);
            if (!b.IntersectRay(local, out float t)) return -1;
            return Vector3.Distance(ray.origin, Go.transform.TransformPoint(local.GetPoint(Mathf.Max(0, t))));
        }

        static float Safe(float f) => Mathf.Abs(f) < 1e-4f ? 1e-4f : f;

        static Bounds Measure(GameObject go)
        {
            bool any = false;
            var b = new Bounds(Vector3.zero, Vector3.one * 0.05f);
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || f.sharedMesh.vertexCount == 0) continue;
                Bounds m = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    Vector3 p = go.transform.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }
    }

    /// Finds what the two hands touch. The same for controllers, real hands, mouse and script.
    internal sealed class Toucher
    {
        public const float HoverDistance = 0.06f, ContactDistance = 0.012f, FlySeconds = 0.2f, HomeSeconds = 1.4f;

        readonly Services s;
        readonly List<Touchable> things = new List<Touchable>();
        readonly Touchable[] over = new Touchable[2], held = new Touchable[2], contact = new Touchable[2];
        readonly bool[] was = new bool[2];
        readonly bool[] first = { true, true };
        readonly LineRenderer[] rays = new LineRenderer[2];
        readonly Transform parent;
        float time;

        public Toucher(Services services, Transform parent) { s = services; this.parent = parent; }

        public IReadOnlyList<Touchable> Things => things;
        /// True for one frame when any hand closes, also on nothing.
        public bool AnyPress { get; private set; }

        public Touchable Add(Touchable t) { things.Add(t); return t; }

        public void Remove(Touchable t)
        {
            things.Remove(t);
            for (int i = 0; i < 2; i++)
            {
                if (held[i] == t) held[i] = null;
                if (over[i] == t) over[i] = null;
                if (contact[i] == t) contact[i] = null;
            }
        }

        public Touchable Find(string id) { foreach (var t in things) if (t.Id == id) return t; return null; }

        public void Tick(float deltaTime)
        {
            time += deltaTime;
            AnyPress = false;
            float scale = s.Rig.Scale;
            foreach (var t in things)
            {
                t.Hover = t.Touched = t.Pressed = t.Released = false;
                t.Near = 9;
            }
            for (int i = 0; i < 2; i++) TickHand(i, i == 0 ? s.Hands.Left : s.Hands.Right, scale, deltaTime);
            for (int i = 0; i < things.Count; i++) Show(things[i], deltaTime);
        }

        void TickHand(int i, IHand hand, float scale, float deltaTime)
        {
            bool closed = hand.Tracked && (hand.PinchHeld || hand.GripHeld);
            if (first[i]) { first[i] = false; was[i] = closed; }      // a hand that is closed at the start of a scene must open first
            bool down = closed && !was[i];
            was[i] = closed;
            if (down) AnyPress = true;
            Side side = hand.Side;

            Touchable mine = held[i];
            if (mine != null)
            {
                mine.Hover = true; mine.Near = 0; mine.HeldFor += deltaTime;
                ShowRay(i, false, default, default, scale);
                if (closed && mine.On) { if (mine.CanTake) Carry(mine, hand, deltaTime); return; }
                held[i] = null; mine.HeldBy = null; mine.Released = true;
                if (mine.CanTake)
                {
                    s.Audio.Play("ui.drop", mine.Middle, 0.6f);
                    mine.Return = mine.GoesHome ? 0 : -1;
                    mine.FromAt = mine.Go.transform.localPosition; mine.FromTurn = mine.Go.transform.localRotation;
                }
                return;
            }

            Touchable best = null;
            float bestDistance = HoverDistance, bestRay = float.MaxValue;
            bool near = false;
            if (hand.Tracked)
            {
                Vector3 tip = hand.Joint(HandJoint.IndexTip).position, pinch = hand.PinchPoint;
                foreach (var t in things)
                {
                    if (!t.On || t.HeldBy != null || !t.Go.activeInHierarchy) continue;
                    float d = Mathf.Min(t.DistanceTo(tip, scale), t.DistanceTo(pinch, scale));
                    t.Near = Mathf.Min(t.Near, d);
                    if (d < bestDistance) { bestDistance = d; best = t; near = true; }
                }
                if (!near)
                    foreach (var t in things)
                    {
                        if (!t.On || t.HeldBy != null || !t.Go.activeInHierarchy) continue;
                        float d = t.RayHit(hand.Aim);
                        if (d >= 0 && d < bestRay) { bestRay = d; best = t; }
                    }
            }

            if (best != over[i])
            {
                over[i] = best;
                if (best != null) { s.Audio.Play("ui.hover", best.Middle, 0.35f); hand.Pulse(0.15f, 0.02f); }
            }
            ShowRay(i, best != null && !near && hand.Source != HandSourceKind.Mouse, hand.Aim.origin, best != null ? hand.Aim.GetPoint(bestRay) : default, scale);

            bool touching = near && bestDistance <= ContactDistance;
            if (touching && contact[i] != best) { best.Touched = best.WasTouched = true; best.LastSide = side; hand.Pulse(0.3f, 0.03f); }
            contact[i] = touching ? best : null;
            if (best == null) return;
            best.Hover = true;
            best.LastSide = side;
            if (!near) best.Near = 0;
            if (!down) return;

            best.Pressed = best.Touched = best.WasPressed = best.WasTouched = true;
            best.HeldBy = hand; best.HeldFor = 0;
            held[i] = best;
            hand.Pulse(0.5f, 0.05f);
            if (!best.CanTake) return;
            s.Audio.Play("ui.pick", best.Middle, 0.6f);
            best.Return = -1;
            best.Fly = 0;
            Transform g = best.Go.transform;
            best.FromAt = g.position; best.FromTurn = g.rotation;
            // Near: it stays in the fingers as it was taken. From far: it comes to the fingers and turns to the eyes.
            Quaternion palm = hand.Palm.rotation;
            if (near)
            {
                best.GrabTurn = Quaternion.Inverse(palm) * g.rotation;
                best.GrabAt = Quaternion.Inverse(palm) * (g.position - hand.PinchPoint);
            }
            else
            {
                Quaternion toEyes = Quaternion.LookRotation(Look.Flat(s.Rig.Head.position - hand.PinchPoint), Vector3.up);
                best.GrabTurn = Quaternion.Inverse(palm) * toEyes;
                best.GrabAt = Quaternion.Inverse(palm) * -(toEyes * Vector3.Scale(best.Local.center, g.lossyScale));
            }
        }

        static void Carry(Touchable t, IHand hand, float deltaTime)
        {
            t.Fly = Mathf.Min(1, t.Fly + deltaTime / FlySeconds);
            Quaternion palm = hand.Palm.rotation;
            Vector3 at = hand.PinchPoint + palm * t.GrabAt;
            Quaternion turn = palm * t.GrabTurn;
            float k = Look.Smooth(t.Fly);
            t.Go.transform.SetPositionAndRotation(Vector3.Lerp(t.FromAt, at, k), Quaternion.Slerp(t.FromTurn, turn, k));
        }

        void Show(Touchable t, float deltaTime)
        {
            if (t.Return >= 0)
            {
                t.Return += deltaTime / HomeSeconds;
                float k = Look.Smooth(t.Return);
                t.Go.transform.localPosition = Vector3.Lerp(t.FromAt, t.HomeAt, k);
                t.Go.transform.localRotation = Quaternion.Slerp(t.FromTurn, t.HomeTurn, k);
                if (t.Return >= 1) t.Return = -1;
            }
            if (!t.ShowsLook) return;
            float breath = 0.75f + 0.25f * Mathf.Sin(time * 2.4f);
            float want = !t.On ? 0 : t.HeldBy != null ? 0.1f : Mathf.Max(t.Hover ? 0.55f : 0, t.Hint * breath);
            t.Glow = Mathf.MoveTowards(t.Glow, want, deltaTime * 2.5f);
            if (Mathf.Abs(t.Glow - t.ShownGlow) < 0.01f && Mathf.Abs(t.Grey - t.ShownGrey) < 0.01f && t.Tint == t.ShownTint) return;
            t.ShownGlow = t.Glow; t.ShownGrey = t.Grey; t.ShownTint = t.Tint;
            ShaderNames.SetLook(t.Go, t.Glow, t.Grey, t.Tint);
        }

        void ShowRay(int i, bool on, Vector3 from, Vector3 to, float scale)
        {
            if (rays[i] == null)
            {
                if (!on) return;
                var go = new GameObject("Ray");
                go.transform.SetParent(parent, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = Look.Line;
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.numCapVertices = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.startColor = new Color(1, 0.8f, 0.5f, 0.05f);
                line.endColor = new Color(1, 0.8f, 0.5f, 0.7f);
                rays[i] = line;
            }
            if (rays[i].enabled != on) rays[i].enabled = on;
            if (!on) return;
            rays[i].startWidth = 0.002f * scale; rays[i].endWidth = 0.004f * scale;
            rays[i].SetPosition(0, from); rays[i].SetPosition(1, to);
        }
    }
}
