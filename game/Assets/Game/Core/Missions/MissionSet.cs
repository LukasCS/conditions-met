// All valleys and missions of the second build. OWNER OF THIS FOLDER: package 22. One file for each mission: its land, its data, its logic.
// hearth.1 (the first valley) stands in Core/ValleyData.cs and is not changed.
// What a mission shows beside goals and hints: the event MissionSign with the numbers of MissionSigns (Core/ValleyData.cs).
// MissionPlayer.cs is an automatic player for each mission, for tests and for the script runs of the finished game.
using System.Collections.Generic;
using CM.Core;

namespace CM.Missions
{
    public sealed class MissionSet : IMissionSet
    {
        public IEnumerable<ValleyData> Valleys => new[] { WhitePass.Valley(), WalkingWood.Valley(), SilentWood.Valley(), CopperDeep.Valley(), ThreeRings.Valley(), LongRoad.Valley() };

        /// In the order of the campaigns. hearth.1 comes before them, and gorrak.2 uses the land of hearth.1.
        public IEnumerable<MissionData> Missions => new[]
            { WhitePass.Mission(), WalkingWood.Mission(), SilentWood.Mission(), CopperDeep.Mission(), ThreeRings.Mission(), LongRoad.Mission(), OtherSide.Mission() };

        public string Text(string id) => MissionText.Find(id);
    }
}
