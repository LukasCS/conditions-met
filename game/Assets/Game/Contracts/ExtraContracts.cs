// Assets/Game/Contracts/ExtraContracts.cs
// Additions to AppContracts.cs. DESIGN.md 18 has no way for these calls, but the packages need them from each other.
// The objects in Services implement them:   if (services.World is IValleyMood mood) mood.SetFading(0.4f);
// Only the lead changes this file.
using System.Collections.Generic;
using CM.Core;
using UnityEngine;

namespace CM.Contracts
{
    /// Implemented by the IHands object of CM.Player. Used by CM.Battle and CM.Story.
    /// The results of the gesture recognition, the same for hands, controllers, mouse and script.
    public interface IHandGestures
    {
        /// True for one frame when wind is thrown. Direction in world space, unit length.
        bool WindThrown(Side side, out Vector3 direction);
        /// True for one frame when the fist strikes down. Point = where the hand is, in world space.
        bool MeteorStruck(Side side, out Vector3 point);
        /// True while the hand is flat, palm down and still over units (heal). Battle decides whether heal was chosen.
        bool HealHeld(Side side);
        /// True while the hand sweeps over units to select them (palm down sweep, grip with trigger, Shift and drag).
        bool SweepHeld(Side side);
        /// True for one frame: palm up and closed, short press of B or Y, or Escape.
        bool ClearSelectionDown { get; }
        /// True while the building palm is open (off hand palm up, off hand X or A held, or Tab).
        bool BuildPalmOpen { get; }
    }

    /// Implemented by the IValleyWorld object of CM.World. Used by CM.Story and CM.Battle.
    public interface IValleyMood
    {
        /// Trees, bushes and gold rocks. The world draws them, nobody else does. Call it after Show and whenever a node
        /// may have changed; a call without a change must be cheap. A node with Amount 0 falls or disappears.
        void SetNodes(IReadOnlyList<NodeState> nodes);
        /// 0 = sunrise (S8), 1 = morning (S12).
        void SetHour(float hour01);
        /// 0 = free sun, 1 = the sun is behind a cloud (S8 step 5).
        void SetSunCover(float amount01);
        /// 0 = no grey line, 1 = the Fading at its largest.
        void SetFading(float amount01);
        /// Victory: colour comes back in a wave from this point through the valley (S13).
        void StartColourWave(Vector3 from);
        /// Wind power: grass, leaves, smoke and trees bend. Radius in world metres.
        void Gust(Vector3 origin, Vector3 direction, float radius);
    }

    /// Shows one hand of the hero: moves the 26 joint objects of a hand model with the joints of an IHand.
    /// CM.App makes one for each hand. Story and Battle reach them with HandView.Of. Ghost hands can use an own one.
    public sealed class HandView : MonoBehaviour
    {
        static readonly HandView[] Hero = new HandView[2];
        readonly Transform[] joints = new Transform[26];
        IHand hand;
        GameObject model;

        /// The shown hand of the hero, or null (for example in edit mode tests).
        public static HandView Of(Side side) => Hero[(int)side];

        /// Not shown while true (S6, the dark).
        public bool Hidden;
        /// Changes a joint before it is shown, for example the fingers that open by themselves in S5. null = no change.
        public System.Func<HandJoint, Pose, Pose> Change;
        public GameObject Model => model;

        public static HandView Create(Transform parent)
        {
            var go = new GameObject("HandView");
            go.transform.SetParent(parent, false);
            return go.AddComponent<HandView>();
        }

        /// Makes this the hand that Of returns.
        public HandView AsHero(Side side) { Hero[(int)side] = this; return this; }

        /// Call it again with another id to change the look (a gift).
        public void Show(IHand source, IArt art, string artId)
        {
            hand = source;
            if (model != null) Destroy(model);
            model = art.Create(artId, transform);
            for (int i = 0; i < joints.Length; i++) joints[i] = Find(model.transform, ((HandJoint)i).ToString());
        }

        void LateUpdate()
        {
            if (hand == null || model == null) return;
            bool visible = hand.Tracked && !Hidden;
            if (model.activeSelf != visible) model.SetActive(visible);
            if (!visible) return;
            // Joint poses are in world space, so a giant has giant hands when the parent has the scale of the rig.
            Pose wrist = Get(HandJoint.Wrist);
            model.transform.SetPositionAndRotation(wrist.position, wrist.rotation);
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null) continue;
                Pose p = Get((HandJoint)i);
                joints[i].SetPositionAndRotation(p.position, p.rotation);
            }
        }

        Pose Get(HandJoint joint)
        {
            Pose p = hand.Joint(joint);
            return Change == null ? p : Change(joint, p);
        }

        static Transform Find(Transform from, string name)
        {
            if (from.name == name) return from;
            for (int i = 0; i < from.childCount; i++)
            {
                var hit = Find(from.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }
    }

    /// The names that all packages use in shaders. CM.Art writes the shaders in Assets/Game/Art/Resources.
    /// Shader.Find("CM/Painted") works everywhere, also in the finished game. Simple versions of all six exist from the start.
    ///   CM/Painted  things: vertex colour rgb x _Tint, light of the main light with shadows
    ///   CM/Unit     as Painted, with the body part animation of CM.Art
    ///   CM/Land     the ground: vertex colour rgb, a = 0..1 grass that bends
    ///   CM/Water    river and lake: _Color, _FoamColor, _FlowSpeed; uv.y runs along the river in metres, uv.x across 0..1
    ///   CM/Glow     additive, no light: vertex colour x _Color, a = strength
    ///   CM/Sky      for RenderSettings.skybox: _TopColor, _HorizonColor, _GroundColor, _SunColor, _SunDirection (towards the sun)
    /// All except Glow and Sky obey RenderSettings.fog (haze) and the globals below.
    public static class ShaderNames
    {
        public const string Painted = "CM/Painted", Unit = "CM/Unit", Land = "CM/Land", Water = "CM/Water", Glow = "CM/Glow", Sky = "CM/Sky";

        public static readonly int Tint = Shader.PropertyToID("_Tint");       // colour that multiplies, white = no change
        public static readonly int GlowAmount = Shader.PropertyToID("_Glow"); // 0..1, warm light on a thing that can be used
        public static readonly int Grey = Shader.PropertyToID("_Grey");       // 0..1, colour goes away: age, dust, the Fading

        /// Global vector, set by CM.World: xyz = centre of the last gust, w = its radius now, 0 = none.
        public static readonly int Gust = Shader.PropertyToID("_CMGust");
        /// Global vector, set by CM.World: xyz = direction of the wind, w = strength 0..1.
        public static readonly int Wind = Shader.PropertyToID("_CMWind");
        /// Global vector, set by CM.World: x = z line in world metres north of which the land is grey, y = width of the change, z = amount 0..1.
        public static readonly int Fading = Shader.PropertyToID("_CMFading");
        /// Global vector, set by CM.World: xyz = centre of the wave of colour, w = radius. Inside it _CMFading has no effect.
        public static readonly int ColourWave = Shader.PropertyToID("_CMColourWave");
        /// Global vector, set by CM.World: x, y = x and z of the burnt ground of the enemy camp, z = its radius, w = strength 0..1.
        /// The wave of colour takes it away. Radius 0 = none.
        public static readonly int Ash = Shader.PropertyToID("_CMAsh");

        static MaterialPropertyBlock block;

        /// Changes the look of a thing made by IArt, with all its parts. The shared material stays as it is.
        public static void SetLook(GameObject thing, float glow01, float grey01, Color tint)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat(GlowAmount, glow01);
            block.SetFloat(Grey, grey01);
            block.SetColor(Tint, tint);
            foreach (var r in thing.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(block);
        }
    }
}
