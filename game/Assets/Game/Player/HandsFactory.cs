using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    public static class HandsFactory
    {
        /// Script: the public class ScriptHands, moved by a script or a play test. Otherwise PlayerHands, which takes the mouse
        /// when the rig is flat, and controllers or real hands when it is not.
        public static IHands Create(HandMode mode, IPlayerRig rig)
        {
            var own = rig as PlayerRig;
            if (own == null && mode != HandMode.Script) throw new System.ArgumentException("The rig must come from RigFactory");
            if (mode == HandMode.Script)
            {
                var script = new ScriptHands(own == null ? null : own.Offset);
                if (Application.isPlaying)
                {
                    script.StartFrames();
                    var drive = rig.Root.gameObject.AddComponent<HandsDriver>();
                    drive.Script = script;
                    if (own != null) drive.Moving = new Locomotion(own);
                }
                return script;
            }
            var hands = new PlayerHands(own);
            rig.Root.gameObject.AddComponent<HandsDriver>().Hands = hands;
            return hands;
        }
    }

    /// Reads the hands before everybody else in the frame.
    [DefaultExecutionOrder(-100)]
    internal sealed class HandsDriver : MonoBehaviour
    {
        public PlayerHands Hands;
        public ScriptHands Script;
        public Locomotion Moving;

        void Update()
        {
            // Real time: gestures stay the same while the game runs slower, for example with the building palm open.
            float dt = Mathf.Min(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime, 0.05f);
            Hands?.Step(dt);
            if (Script == null) return;
            Script.BeginFrame();
            Moving?.Step(Script, Script, dt);
        }

        void OnDestroy() { Hands?.Destroy(); }
    }
}
