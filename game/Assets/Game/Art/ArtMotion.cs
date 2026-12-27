// Movement and side colours of buildings (CM.Contracts.IArtMotion). The points are moved by the graphics card: CMLiving in CMCommon.hlsl reads the number
// that lies on the renderer, in the same places as for units: bits 0-7 phase, 8-11 BuildingMotion, 12-13 side, 14-17 flash.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Art
{
    internal sealed partial class ArtStore : IArtMotion
    {
        /// How far a gate leaf turns when it is open.
        internal const float GateTurn = 98;
        readonly List<MeshRenderer> parts = new List<MeshRenderer>();

        /// A building that stands up, walks and settles. phase01: a step from 0 to 1 while it walks, otherwise the progress. Side and flash stay as they are.
        public void SetBuildingMotion(GameObject building, BuildingMotion motion, float phase01)
        {
            if (building == null) return;
            float round = motion == BuildingMotion.Walking ? Mathf.Repeat(phase01, 1) * 256 : Mathf.Clamp01(phase01) * 255;
            uint value = motion == BuildingMotion.Fixed ? 0 : (uint)Mathf.Min(255, (int)round) | (uint)motion << 8;
            building.GetComponentsInChildren(true, parts);
            foreach (var r in parts) r.SetShaderUserValue(r.GetShaderUserValue() & ~0xFFFu | value);
            parts.Clear();
        }

        /// 0 = closed, 1 = open. The leaves are the children "leaf.l" and "leaf.r" with their hinges in their own middle; they open to +Z, away from who comes from outside.
        public void SetGate(GameObject gate, float open01)
        {
            if (gate == null) return;
            float turn = Mathf.SmoothStep(0, 1, Mathf.Clamp01(open01)) * GateTurn;
            Transform l = gate.transform.Find("leaf.l"), r = gate.transform.Find("leaf.r");
            if (l != null) l.localRotation = Quaternion.Euler(0, -turn, 0);
            if (r != null) r.localRotation = Quaternion.Euler(0, turn, 0);
        }
    }
}
