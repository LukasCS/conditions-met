using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// Puts the 26 joints of a hand model on the joints of an IHand once, for hands that lie still.
    internal static class HandPlacer
    {
        public static void Pose(GameObject model, IHand hand)
        {
            Pose wrist = hand.Joint(HandJoint.Wrist);
            model.transform.SetPositionAndRotation(wrist.position, wrist.rotation);
            for (int i = 0; i < 26; i++)
            {
                Transform t = Look.Find(model.transform, ((HandJoint)i).ToString());
                if (t == null) continue;
                Pose p = hand.Joint((HandJoint)i);
                t.SetPositionAndRotation(p.position, p.rotation);
            }
        }
    }
}
