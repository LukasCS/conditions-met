// What the logic of a mission may do with the simulation (IMissionHost), and the step of the mission. OWNER: package 21.
// Everything it changes is part of the state (Sim.State.cs). Missions see only the interface.
using System;

namespace CM.Core
{
    internal sealed partial class Sim : IMissionHost
    {
        ISim IMissionHost.Sim => this;
        public int[] Numbers => numbers;
        public float[] Values => values;
        public int HallId => hallId;
        float IMissionHost.Random01() => Random01();

        void StepMission()
        {
            if (Result != MatchResult.Running) return;
            if (logic != null) logic.Step(this);
            // Without a building to break, the player has won as soon as every goal that is needed is done.
            if (totemId != 0 || Result != MatchResult.Running || goals.Count == 0) return;
            bool all = true, any = false;
            for (int i = 0; i < goals.Count; i++)
            {
                if (mission.Goals[i].Optional) continue;
                any = true;
                if (!goals[i].Done) all = false;
            }
            if (any && all) WinAt(Heart);
        }

        public int Spawn(UnitKind kind, Team team, V2 pos) { int s = AddUnit(kind, team, Inside(pos)); return s < 0 ? 0 : U[s].Id; }

        public int SpawnBuilding(BuildingKind kind, Team team, V2 pos, int quarterTurns = 0, float progress = 1) =>
            AddBuilding(kind, team, Rules.Snap(kind, pos), quarterTurns, progress)?.Id ?? 0;

        public int OpenPassage(V2 a, V2 b, Team team)
        {
            if (passages.Count >= Rules.MaxPassages) return 0;
            var w = new PassageState { Id = ++serial * SlotBits + PassageMark, A = Stand(a), B = Stand(b), Team = team, Progress = 1 };
            passages.Add(w);
            Emit(SimEventType.PassageOpened, w.Id, 0, w.A, w.B);
            return w.Id;
        }

        /// Where people meet at the Hall. It goes along with a Hall that walks.
        V2 HomeRally(int hall) => B[hall].Pos.X == mission.Home.X && B[hall].Pos.Z == mission.Home.Z ? mission.Rally : Inside(B[hall].Pos + (mission.Rally - mission.Home));

        /// The nearest place where a person can stand.
        V2 Stand(V2 p) { p = Inside(p); return Ground.Open(p) ? p : Ground.Middle(Ground.NearestOpen(Ground.CellOf(p))); }

        public void Remove(int id)
        {
            int u = UnitSlot(id), b = BuildingSlot(id);
            if (u >= 0) { M[u].Used = false; units.Remove(U[u]); }
            else if (b >= 0) RemoveBuilding(b);
        }

        public void GiveTo(int id, Team team)
        {
            int u = UnitSlot(id), b = BuildingSlot(id);
            if (u >= 0) { U[u].Team = team; U[u].Hidden = false; GiveJob(u, Job.None); }
            else if (b >= 0) { B[b].Team = team; BM[b].Queue = 0; BM[b].HeldOpen = false; ShowQueue(b); if (Standing(b)) PutOnGround(b, true); }
        }

        public void Order(int unit, MissionOrder order, V2 point, int target = 0)
        {
            int s = UnitSlot(unit);
            if (s < 0 || U[s].Hp <= 0 || U[s].Below || U[s].Height > 0) return;
            point = Stand(point);
            switch (order)
            {
                case MissionOrder.None: GiveJob(s, Job.None); break;
                case MissionOrder.Guard: GiveJob(s, Job.Guard); M[s].Post = M[s].Goal = M[s].GroupGoal = point; break;
                case MissionOrder.Raid: GiveJob(s, Job.Raid); M[s].Stage = 1; break;
                case MissionOrder.Leave: GiveJob(s, Job.Leave); M[s].Goal = M[s].GroupGoal = point; break;
                case MissionOrder.Attack: GiveJob(s, Job.Attack, target); M[s].Enemy = target; break;
                default:
                    GiveJob(s, order == MissionOrder.March ? Job.March : Job.Move);
                    paths[s * Rules.MaxPath] = point;
                    M[s].PathCount = 1; M[s].Offset = default;
                    SetPathGoal(s);
                    break;
            }
        }

        public void Damage(int id, float amount, int from = 0)
        {
            int u = UnitSlot(id), b = BuildingSlot(id);
            if (u >= 0) HurtUnit(u, amount, from); else if (b >= 0) HurtBuilding(b, amount, from);
        }

        public UnitState Unit(int id) { int s = UnitSlot(id); return s < 0 ? null : U[s]; }
        public BuildingState Building(int id) { int s = BuildingSlot(id); return s < 0 ? null : B[s]; }
        public int StartedBuilding(int index) => startedIds[index];

        public void SetGoal(int index, int have, bool done = false, bool failed = false)
        {
            GoalState g = goals[index];
            done |= g.Done || !failed && have >= mission.Goals[index].Need;
            if (g.Have == have && g.Done == done && g.Failed == failed) return;
            g.Have = have; g.Done = done; g.Failed = failed;
            if (done) g.Shown = true;
            Emit(SimEventType.GoalChanged, index, have, Heart, default, done ? 1 : failed ? -1 : 0);
        }

        public void ShowGoal(int index, bool shown)
        {
            if (goals[index].Shown == shown) return;
            goals[index].Shown = shown;
            Emit(SimEventType.GoalChanged, index, goals[index].Have, Heart, default, goals[index].Done ? 1 : 0);
        }

        public void Hint(int index) => Emit(SimEventType.Hint, index, 0, Heart);
        public void Sign(int number, V2 pos, float value = 0) => Emit(SimEventType.MissionSign, number, 0, pos, default, value);

        public void SetWeather(WeatherKind kind, float amount)
        {
            bool news = kind != weather;
            weather = kind; weatherAmount = amount;
            if (news) Emit(SimEventType.WeatherChanged, (int)kind, 0, Heart, default, amount);
        }

        public void SetHour(float value) => hour = value;
        void IMissionHost.SetAnchor(int number) => SetAnchor(number);
        public void StartWaves() => StartWaveClock();
        public void Win(V2 pos) => WinAt(pos);
        public void Lose(V2 pos) => LoseAt(pos);
    }
}
