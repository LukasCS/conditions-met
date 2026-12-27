// The ONE list of everything a match remembers. Copy (Return by Death), the save file and the hash all go through Sync.
// Whoever adds a field to Sim, UnitMind, BuildingMind, UnitState ... adds a line here and makes SimSave.Version one higher.
using System;
using System.Collections.Generic;
using System.IO;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        [ThreadStatic] static MemoryStream copies;

        public ISim Copy()
        {
            var bytes = copies ?? (copies = new MemoryStream(1 << 20));
            bytes.SetLength(0);
            Sync(StateArchive.Write(bytes));
            bytes.Position = 0;
            var s = Empty(Setup.MissionId, Setup.ValleyId);
            s.Sync(StateArchive.Read(bytes));
            return s;
        }

        public ulong StateHash() { var a = StateArchive.Hash(); Sync(a); return a.Value; }

        internal static Sim Empty(string missionId, string valleyId) => new Sim(MissionBook.Of(missionId), ValleyData.MapOf(valleyId)) { Setup = new MatchSetup { MissionId = missionId, ValleyId = valleyId } };

        internal void Sync(StateArchive a)
        {
            // ---- the match
            SyncSetup(a, Setup);
            a.Mark(1);
            a.I(ref tick); a.U(ref random); Result = (MatchResult)a.N((int)Result);
            a.I(ref serial); a.I(ref unitCursor); a.I(ref buildingCursor); a.I(ref hallId); a.I(ref totemId);
            a.I(ref WaveStart); a.I(ref NextWave); a.I(ref ClockShift); a.T(ref hornBlown); a.T(ref wave4Beaten);
            a.F(ref healLeft); a.P(ref healPos); a.F(ref avatarLeft); a.T(ref wonder);
            weather = (WeatherKind)a.N((int)weather); a.F(ref weatherAmount); a.F(ref hour);
            a.A(numbers); a.A(values); a.A(startedIds);
            foreach (GoalState g in goals) { a.I(ref g.Have); a.T(ref g.Done); a.T(ref g.Failed); a.T(ref g.Shown); }

            // ---- the player
            a.Mark(2);
            TeamState p = Player;
            a.I(ref p.Food); a.I(ref p.Wood); a.I(ref p.Gold); a.I(ref p.Stone); a.I(ref p.Population); a.I(ref p.PopulationCap); a.I(ref p.Age); a.F(ref p.AgeProgress);
            a.I(ref p.HeroLevel); a.I(ref p.HeroXp); a.I(ref p.HeroXpForNext);
            a.A(p.CooldownLeft); a.A(p.CooldownFull); a.A(p.PowerUnlocked);
            a.T(ref p.BannerUp); a.P(ref p.Banner); a.T(ref p.Preparing); p.Prepared = (BuildingKind)a.N((int)p.Prepared); a.F(ref p.PrepareProgress);

            // ---- units. A hash needs only the living ones, a copy takes every slot, so that both go on in exactly the same way
            a.Mark(3);
            for (int i = 0; i < U.Length; i++)
            {
                if (a.Hashing && !M[i].Used) continue;
                SyncUnit(a, U[i]);
                SyncMind(a, ref M[i]);
                if (a.Hashing) for (int k = 0; k < M[i].PathCount; k++) a.P(ref paths[i * Rules.MaxPath + k]);
            }
            if (!a.Hashing) a.A(paths);
            SyncOrder(a, units, U, u => u.Id & (SlotBits - 1));

            // ---- buildings
            a.Mark(4);
            for (int i = 0; i < B.Length; i++)
            {
                if (a.Hashing && !BM[i].Used) continue;
                SyncBuilding(a, B[i]);
                ref BuildingMind m = ref BM[i];
                a.T(ref m.Used); a.I(ref m.Queue); a.I(ref m.Worker); a.I(ref m.RallyNode); a.F(ref m.TrainLeft); a.F(ref m.ArrowLeft); a.I(ref m.Builders); a.T(ref m.HeldOpen); a.T(ref m.OnWay); a.P(ref m.Way);
                if (a.Hashing) for (int k = 0; k < m.Queue; k++) a.N((int)queues[i * Rules.MaxQueue + k]);
            }
            if (!a.Hashing) a.A(queues);
            SyncOrder(a, buildings, B, b => (b.Id & (SlotBits - 1)) - FirstBuilding);

            // ---- things to gather, and ways under the ground
            a.Mark(5);
            a.I(ref nodeCount);
            if (a.Reading) { nodes.Clear(); for (int i = 0; i < nodeCount; i++) nodes.Add(Nd[i]); }
            for (int i = 0; i < nodeCount; i++) { NodeState n = Nd[i]; a.I(ref n.Id); n.Kind = (ResourceKind)a.N((int)n.Kind); a.P(ref n.Pos); a.I(ref n.Amount); }
            if (!a.Hashing) a.A(nodeAt);
            int count = a.N(passages.Count);
            if (a.Reading) { passages.Clear(); while (passages.Count < count) passages.Add(new PassageState()); }
            foreach (PassageState w in passages) { a.I(ref w.Id); w.Team = (Team)a.N((int)w.Team); a.P(ref w.A); a.P(ref w.B); a.F(ref w.Progress); a.I(ref w.Inside); }

            // ---- in the air
            a.Mark(6);
            a.I(ref shotCount); a.I(ref stoneCount);
            if (!a.Hashing) { a.A(shots); a.A(stones); }
            else
            {
                for (int i = 0; i < shotCount; i++) { a.I(ref shots[i].Target); a.I(ref shots[i].From); a.F(ref shots[i].Left); a.F(ref shots[i].Damage); }
                for (int i = 0; i < stoneCount; i++) { a.F(ref stones[i].Left); a.P(ref stones[i].Pos); }
            }

            // ---- commands that wait for the next step, and news that nobody has read
            a.Mark(7);
            count = a.N(commands.Count);
            if (a.Reading) { commands.Clear(); for (int i = 0; i < count; i++) { var c = new Command(); SyncCommand(a, c); commands.Enqueue(c); } }
            else foreach (Command c in commands) SyncCommand(a, c);
            if (!a.Hashing)
            {
                count = a.N(events.Count);
                if (a.Reading) events.Clear();
                for (int i = 0; i < count; i++)
                {
                    SimEvent e = a.Reading ? default : events[i];
                    e.Type = (SimEventType)a.N((int)e.Type); a.I(ref e.A); a.I(ref e.B); a.P(ref e.Pos); a.P(ref e.Pos2); a.F(ref e.Value); e.Reason = (RefuseReason)a.N((int)e.Reason);
                    if (a.Reading) events.Add(e);
                }
            }

            a.Mark(8);
            Ground.Sync(a);
        }

        // ---------------------------------------------------------------- the parts

        static void SyncSetup(StateArchive a, MatchSetup s)
        {
            a.S(ref s.MissionId); a.S(ref s.ValleyId); s.Race = (Race)a.N((int)s.Race); s.Gift = (GiftKind)a.N((int)s.Gift);
            a.I(ref s.Seed); a.I(ref s.HeroLevel); a.I(ref s.HeroXp); a.I(ref s.Life); a.T(ref s.WavesWaitForTutorial);
        }

        static void SyncUnit(StateArchive a, UnitState u)
        {
            a.I(ref u.Id); u.Kind = (UnitKind)a.N((int)u.Kind); u.Team = (Team)a.N((int)u.Team); a.P(ref u.Pos); a.F(ref u.FacingDeg); a.F(ref u.Hp); a.F(ref u.MaxHp);
            u.Activity = (Activity)a.N((int)u.Activity); a.I(ref u.TargetId); u.CarryKind = (ResourceKind)a.N((int)u.CarryKind); a.I(ref u.CarryAmount);
            a.T(ref u.Reborn); a.T(ref u.Hidden); a.T(ref u.Below); a.F(ref u.Height);
        }

        static void SyncMind(StateArchive a, ref UnitMind m)
        {
            a.T(ref m.Used); a.T(ref m.Loop); a.T(ref m.FreePop); a.T(ref m.Delivering); a.T(ref m.Wants); a.T(ref m.Hungry); a.T(ref m.PushWet); a.T(ref m.WillRise); a.T(ref m.Moved);
            m.Job = (Job)a.N((int)m.Job); m.SavedJob = (Job)a.N((int)m.SavedJob); m.Working = (Working)a.N((int)m.Working);
            a.I(ref m.Target); a.I(ref m.SavedTarget); a.I(ref m.EndTarget);
            a.P(ref m.Goal); a.P(ref m.GroupGoal); a.P(ref m.Offset); a.P(ref m.Post);
            a.I(ref m.PathCount); a.I(ref m.PathIndex); a.I(ref m.Enemy); a.I(ref m.LastHitBy); a.I(ref m.LastHitTick);
            a.F(ref m.Cooldown); a.F(ref m.Stun); a.F(ref m.Landing); a.F(ref m.NoLift); a.F(ref m.Dying); a.F(ref m.Load); a.F(ref m.Stuck);
            a.P(ref m.Place); a.P(ref m.PushStep); a.I(ref m.PushSteps);
            a.I(ref m.Wave); a.I(ref m.Stage); m.Way = (WaveWay)a.N((int)m.Way);
            a.P(ref m.Want); a.P(ref m.Next); a.P(ref m.NextGoal); a.I(ref m.WantCell); a.I(ref m.NextLeft);
            a.I(ref m.Passage); a.T(ref m.PassageBack); a.F(ref m.PassageLeft); a.I(ref m.PassageFrom);
            a.I(ref m.LastFight); a.I(ref m.Blocker); a.F(ref m.NoThrow); a.F(ref m.Glad); a.T(ref m.Fast);
        }

        static void SyncBuilding(StateArchive a, BuildingState b)
        {
            a.I(ref b.Id); b.Kind = (BuildingKind)a.N((int)b.Kind); b.Team = (Team)a.N((int)b.Team); a.P(ref b.Pos); a.I(ref b.QuarterTurns); a.F(ref b.Hp); a.F(ref b.MaxHp);
            a.F(ref b.BuildProgress); b.Training = (UnitKind)a.N((int)b.Training); a.I(ref b.QueueLength); a.F(ref b.TrainProgress); a.P(ref b.Rally);
            b.Motion = (BuildingMotion)a.N((int)b.Motion); a.P(ref b.MoveGoal); a.F(ref b.MoveProgress); a.F(ref b.FacingDeg); a.T(ref b.GateOpen);
        }

        static void SyncCommand(StateArchive a, Command c)
        {
            c.Type = (CommandType)a.N((int)c.Type); a.I(ref c.Target); a.P(ref c.Point); a.P(ref c.Direction); a.T(ref c.Loop);
            c.Unit = (UnitKind)a.N((int)c.Unit); c.Building = (BuildingKind)a.N((int)c.Building); a.I(ref c.QuarterTurns); a.I(ref c.Count);
            int n = a.N(c.Units.Length); if (a.Reading) c.Units = n == 0 ? Array.Empty<int>() : new int[n];
            a.A(c.Units);
            n = a.N(c.Path.Length); if (a.Reading) c.Path = n == 0 ? Array.Empty<V2>() : new V2[n];
            a.A(c.Path);
        }

        /// The order of a list of living things. They themselves stand in their slots.
        static void SyncOrder<TState>(StateArchive a, List<TState> list, TState[] slots, Func<TState, int> slotOf)
        {
            int count = a.N(list.Count);
            if (a.Reading) { list.Clear(); for (int i = 0; i < count; i++) list.Add(slots[a.N(0)]); }
            else for (int i = 0; i < count; i++) a.N(slotOf(list[i]));
        }
    }
}
