// The whole game from the first room to "Rest", played by the script hands (DESIGN.md 17.4). It also makes the pictures of every scene.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CM.App;
using CM.Contracts;
using CM.Core;
using CM.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public class StoryPlayTests : PlayBase
    {
        [UnityTest, Timeout(Limit)]
        public IEnumerator BootReachesRoom()
        {
            yield return Start();
            Assert.AreEqual(StageIds.Fitting, App.StageId);
            yield return Do(Bot.Play(StageIds.Fitting));
            Assert.AreEqual(StageIds.Room, App.StageId);
            yield return Wait(4);
            NoMagenta(App.Services.Rig.Camera, "the room");
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        /// A picture each few seconds of the game and what the camera did.
        IEnumerator Photographer(List<string> moved)
        {
            string stage = ""; float inside = 0, next = 0; Vector3 root = default; bool known = false;
            while (App != null && !App.Ended)
            {
                yield return new WaitForEndOfFrameOrNull();
                if (App == null || App.Ended) yield break;
                string now = App.Returning != null ? StageIds.Return : App.StageId;
                if (now != stage) { stage = now; inside = 0; next = 1; known = false; }
                inside += Time.deltaTime;
                var rig = (PlayerRig)App.Services.Rig;
                // In the story only a blink in the dark may move the player.
                bool story = now != StageIds.Battle && now != StageIds.Return;
                if (story && known && !rig.Blinking && (rig.Root.position - root).sqrMagnitude > 1e-6f) moved.Add($"{now} {inside:0.0} s: {root} to {rig.Root.position}");
                root = rig.Root.position; known = !rig.Blinking;
                if (inside < next) continue;
                next += now == StageIds.Battle ? 6 : 4;
                App.SavePicture($"full-{now}-{Mathf.FloorToInt(inside):000}", 960, 540);
            }
        }

        sealed class WaitForEndOfFrameOrNull : CustomYieldInstruction { bool first = true; public override bool keepWaiting { get { bool f = first; first = false; return f; } } }

        [UnityTest, Timeout(Limit)]
        public IEnumerator FullStoryByScript()
        {
            DeleteOldShots("full-");
            yield return Start();
            var moved = new List<string>();
            App.StartCoroutine(Photographer(moved));
            float begun = Time.time;
            foreach (string id in StageIds.Story.Take(StageIds.Story.Count - 1))
            {
                float at = Time.time;
                yield return Do(Bot.Play(id, 1));
                Debug.Log($"CM TIME {id} {Time.time - at:0} s");
            }
            Assert.AreEqual(StageIds.Battle, App.StageId);
            Assert.AreEqual(GiftKind.StormSovereign, App.Services.Run.Gift);
            Assert.AreEqual(GiftKind.StormSovereign, Sim.Setup.Gift);

            // The first wood by his own hand.
            int wood = Sim.Player.Wood;
            yield return Wait(6);
            yield return Do(Bot.Lift(UnitKind.Villager));
            yield return Wait(1);
            yield return Do(Bot.DropOnTree());
            yield return Do(Bot.Until(() => Sim.Player.Wood > wood, 90, "the first wood"));

            yield return Do(Bot.Select(UnitKind.Swordsman));
            V2 hall = Sim.Buildings.First(b => b.Kind == BuildingKind.Hall).Pos;
            yield return Do(Bot.Line(new V2(hall.X + 14, hall.Z - 10), new V2(hall.X + 40, hall.Z - 12), new V2(hall.X + 55, hall.Z)));
            yield return Do(Bot.Build(BuildingKind.House, Bot.FreePlace(BuildingKind.House, new V2(hall.X - 16, hall.Z - 12))));
            yield return Wait(1);
            Assert.IsTrue(Sim.Buildings.Any(b => b.Kind == BuildingKind.House), "no house: " + App.Battle.LastRefusal);
            yield return Wait(14);
            SimDev.NextWaveNow(Sim);
            yield return Do(Bot.Until(() => Sim.Units.Any(u => u.Team == Team.Enemy && (u.Pos - hall).Length < 40), 90, "the raiders come"));
            yield return Wait(16);
            int lives = App.Services.Run.Life;
            SimDev.Win(Sim);
            yield return Do(Bot.Until(() => App.StageId == StageIds.End, 30, "the end"));
            Assert.AreEqual(1, lives);
            Assert.IsNotNull(CM.Story.StoryStages.Result);
            yield return Wait(26);
            yield return Do(Bot.Play(StageIds.End));
            Assert.AreEqual(StageIds.Between, App.StageId);
            Assert.IsTrue(App.Flow.Progress.HasWon("hearth.1"));
            yield return Wait(6);
            yield return Do(Bot.Play(StageIds.Between, 1, "rest"));
            Assert.IsTrue(App.Ended);
            Debug.Log($"CM TIME all {Time.time - begun:0} s");

            var expected = StageIds.Story.Take(StageIds.Story.Count - 1).Append(StageIds.Battle).Append(StageIds.End).Append(StageIds.Between);
            CollectionAssert.AreEqual(expected, App.Visited);
            Assert.IsEmpty(moved, "the camera moved without a blink:\n" + string.Join("\n", moved.Take(10)));
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        /// He may look at the floor or at the ceiling when it gets dark: "conditions met" stands where he looks.
        [UnityTest, Timeout(Limit)]
        public IEnumerator LettersAreInSight()
        {
            foreach (float pitch in new[] { 55f, 0f, -45f })
            {
                yield return Start(StageIds.Dark);
                Transform head = App.Services.Rig.Head;
                yield return Wait(1);
                head.localRotation = Quaternion.Euler(pitch, 30, 0);
                yield return Do(Bot.Until(() => App.StageId == StageIds.Letters, 60, "the letters"));
                yield return Wait(4);
                var text = Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Exclude).First(t => t.text == "conditions met");
                Assert.Less(Vector3.Angle(head.forward, text.transform.position - head.position), 22, "looking " + pitch + " degrees down");
            }
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator EachGiftCanBeTaken()
        {
            yield return Start(StageIds.Gifts);
            for (int g = 1; g <= 7; g++)
            {
                if (App.StageId != StageIds.Gifts) App.GoTo(StageIds.Gifts);
                yield return Do(Bot.Play(StageIds.Gifts, g));
                Assert.AreEqual((GiftKind)g, App.Services.Run.Gift);
                yield return null; yield return null;
                HandView view = HandView.Of(Side.Right);
                Assert.AreEqual(ArtIds.Hand(Side.Right, (GiftKind)g), view.Model.name, "the hand does not show the gift");
                App.GoTo(StageIds.Battle);
                yield return Wait(3);
                Assert.AreEqual((GiftKind)g, Sim.Setup.Gift);
                int Count(UnitKind k) => Sim.Units.Count(u => u.Kind == k && u.Team == Team.Player);
                if (g == (int)GiftKind.LegionsCall)
                {
                    // "You start with 8 soldiers and 4 archers."
                    Assert.AreEqual(8, Count(UnitKind.Swordsman)); Assert.AreEqual(4, Count(UnitKind.Archer));
                }
                else { Assert.AreEqual(2, Count(UnitKind.Swordsman)); Assert.AreEqual(0, Count(UnitKind.Archer)); }
                Assert.AreEqual(g == (int)GiftKind.AvatarOfWar ? 1 : 0, Count(UnitKind.Avatar));
                NoMagenta(App.Services.Rig.Camera, "the battle with gift " + g);
                App.SavePicture("play-gift-" + g, 1280, 720);
            }
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }
    }
}
