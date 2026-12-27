// Hits, arrows, the hero's powers, death, experience, and the waves of raiders.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        // ---------------------------------------------------------------- hits

        void StepFights()
        {
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used) continue;
                ref UnitMind m = ref M[i];
                if (m.Cooldown > 0) m.Cooldown -= m.Fast ? Dt * SpeedOf(U[i].Team) * Rules.DrumSpeed : Dt * SpeedOf(U[i].Team);
                if (m.Working != Working.Fight || U[i].Hp <= 0) continue;
                int e = UnitSlot(m.Enemy), b = e >= 0 ? -1 : BuildingSlot(m.Enemy);
                if (e >= 0 ? !CanBeHit(e) : b < 0) { m.Working = Working.No; continue; }
                V2 to = e >= 0 ? U[e].Pos : B[b].Pos;
                U[i].FacingDeg = Degrees(to - U[i].Pos);
                if (m.Cooldown > 0.0001f) continue;
                m.Cooldown += Rules.Of(U[i].Kind).Every;
                m.LastFight = tick + 1;
                if (U[i].Kind == UnitKind.Avatar) { AvatarStrike(i); continue; }
                float damage = e >= 0 ? DamageTo(i, e) : DamageToBuilding(i);
                if (m.Glad > 0) damage *= Rules.GladDamage;
                if (U[i].Hidden) { U[i].Hidden = false; damage *= Rules.AmbushDamage; }      // out of the wood
                if (Rules.Of(U[i].Kind).Range > 0) Shoot(U[i].Id, U[i].Pos, m.Enemy, to, damage);
                else if (e >= 0) HurtUnit(e, damage, U[i].Id);
                else HurtBuilding(b, damage, U[i].Id);
            }

            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || B[b].Team == Team.Neutral || !Works(b)) continue;
                BuildingRule r = Rules.Of(B[b].Kind);
                if (r.Arrows == 0) continue;
                if (BM[b].ArrowLeft > 0) BM[b].ArrowLeft -= Dt;
                if (BM[b].ArrowLeft <= 0.0001f) ShootFrom(b, r);
            }

            for (int k = 0; k < shotCount; k++)
            {
                shots[k].Left -= Dt;
                if (shots[k].Left > 0) continue;
                Shot s = shots[k];
                shots[k--] = shots[--shotCount];
                int e = UnitSlot(s.Target), b = BuildingSlot(s.Target);
                if (e >= 0 && CanBeHit(e)) HurtUnit(e, s.Damage, s.From); else if (b >= 0) HurtBuilding(b, s.Damage, s.From);
            }

            for (int k = 0; k < stoneCount; k++)
            {
                stones[k].Left -= Dt;
                if (stones[k].Left > 0.0001f) continue;
                V2 p = stones[k].Pos;
                stones[k--] = stones[--stoneCount];
                Land(p);
            }
        }

        float DamageTo(int i, int e)
        {
            UnitRule a = Rules.Of(U[i].Kind), t = Rules.Of(U[e].Kind);
            float attack = U[i].Kind == UnitKind.Avatar ? Rules.AvatarAttack(Player.HeroLevel) : a.Attack;
            if (a.Class == UnitClass.Siege) attack *= Rules.SiegeAgainstUnits;
            float d = Math.Max(1, attack + Rules.AttackBonus(U[i].Kind, U[e].Kind) - (a.Range > 0 ? t.ArmourShot : t.ArmourHit));
            return Ground.Land.HeightAt(U[i].Pos.X, U[i].Pos.Z) - Ground.Land.HeightAt(U[e].Pos.X, U[e].Pos.Z) >= Rules.HighGround ? d * Rules.HighGroundBonus : d;
        }

        float DamageToBuilding(int i)
        {
            float attack = U[i].Kind == UnitKind.Avatar ? Rules.AvatarAttack(Player.HeroLevel) : Rules.Of(U[i].Kind).Attack;
            return Rules.Of(U[i].Kind).Siege ? attack * 2 : Math.Max(1, attack * Rules.BuildingDamage);
        }

        void AvatarStrike(int i)
        {
            int b = BuildingSlot(M[i].Enemy);
            if (b >= 0) { HurtBuilding(b, DamageToBuilding(i), U[i].Id); return; }
            int left = Rules.AvatarTargets, first = UnitSlot(M[i].Enemy);
            HurtUnit(first, DamageTo(i, first), U[i].Id);
            left--;
            for (int j = 0; j < M.Length && left > 0; j++)
            {
                if (j == first || !CanBeHit(j) || U[j].Team != Team.Enemy || (U[j].Pos - U[i].Pos).Length > Rules.AvatarReach + Rules.Of(U[j].Kind).Radius) continue;
                HurtUnit(j, DamageTo(i, j), U[i].Id);
                left--;
            }
        }

        void ShootFrom(int b, in BuildingRule r)
        {
            int a = -1, c = -1, d = -1;      // the three nearest
            float da = r.ArrowRange, dc = r.ArrowRange, dd = r.ArrowRange;
            for (int i = 0; i < M.Length; i++)
            {
                if (!CanBeHit(i) || U[i].Team == B[b].Team || U[i].Team == Team.Neutral || M[i].Job == Job.RunAway) continue;
                float dist = (U[i].Pos - B[b].Pos).Length;
                if (U[i].Hidden && dist > Rules.SpotRadius + r.Size / 2) continue;
                if (dist <= da) { d = c; dd = dc; c = a; dc = da; a = i; da = dist; }
                else if (dist <= dc) { d = c; dd = dc; c = i; dc = dist; }
                else if (dist <= dd) { d = i; dd = dist; }
            }
            if (a < 0) return;
            BM[b].ArrowLeft = Rules.ArrowEvery;
            float damage = r.Role == BuildingRole.Hall && B[b].Team == Team.Player && Setup.Gift == GiftKind.DivineBulwark ? r.ArrowDamage * Rules.BulwarkHallArrows : r.ArrowDamage;
            for (int k = 0; k < r.Arrows; k++)
            {
                int t = k == 1 && c >= 0 ? c : k == 2 && d >= 0 ? d : a;
                Shoot(B[b].Id, B[b].Pos, U[t].Id, U[t].Pos, Math.Max(1, damage - Rules.Of(U[t].Kind).ArmourShot));
            }
        }

        void Shoot(int from, V2 at, int target, V2 to, float damage)
        {
            if (shotCount >= MaxShots) return;
            float time = (to - at).Length / Rules.ArrowSpeed;
            shots[shotCount++] = new Shot { From = from, Target = target, Damage = damage, Left = time };
            Emit(SimEventType.ProjectileFired, from, target, at, to, time);
        }

        void HurtUnit(int i, float damage, int from)
        {
            if (!CanBeHit(i)) return;
            var u = U[i];
            if (NearBanner(i)) damage *= 1 - Rules.BannerArmour;
            u.Hp -= damage;
            u.Hidden = false;
            M[i].LastHitBy = from; M[i].LastHitTick = tick; M[i].LastFight = tick + 1;
            Emit(SimEventType.UnitHit, u.Id, from, u.Pos, default, damage);
            if (u.Hp > 0.001f) return;

            u.Hp = 0;
            bool rises = Setup.Gift == GiftKind.OathOfRebirth && u.Team == Team.Player && Soldier(u.Kind) && !u.Reborn;
            M[i].WillRise = rises;
            M[i].Dying = rises ? Rules.RiseSeconds : Rules.DyingSeconds;
            M[i].Wants = false; M[i].Working = Working.No; M[i].PushSteps = 0; M[i].Enemy = 0;
            u.Activity = Activity.Dying; u.TargetId = 0;
            if (u.Kind == UnitKind.Avatar) avatarLeft = Rules.AvatarReturnSeconds;
            Emit(SimEventType.UnitDied, u.Id, (int)u.Kind, u.Pos, default, rises ? 1 : 0);
            if (u.Team != Team.Enemy) return;
            GiveXp(Rules.Of(u.Kind).Xp);
            if (Setup.Race == Race.Gorrak) { UnitRule r = Rules.Of(u.Kind); Loot(r.Food, r.Wood, r.Gold, r.Stone, Rules.LootPart, u.Pos, from); }
        }

        void HurtBuilding(int b, float damage, int from)
        {
            var s = B[b];
            if (Result == MatchResult.Won && s.Team == Team.Player) return;
            s.Hp -= damage;
            Emit(SimEventType.UnitHit, s.Id, from, s.Pos, default, damage);
            if (s.Hp > 0.001f) return;
            s.Hp = 0;
            if (s.Team == Team.Enemy)
            {
                BuildingRule r = Rules.Of(s.Kind);
                GiveXp(r.Xp);
                if (r.Role == BuildingRole.Hall) Loot(Rules.LootHall, Rules.LootHall, Rules.LootHall, 0, 1, s.Pos, from);
                else Loot(r.Food, r.Wood, r.Gold, r.Stone, Rules.LootBuildingPart, s.Pos, from);
            }
            Emit(SimEventType.BuildingDestroyed, s.Id, (int)s.Kind, s.Pos);
            RemoveBuilding(b);
        }

        void StepDeaths()
        {
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used || U[i].Hp > 0) continue;
                M[i].Dying -= Dt;
                if (M[i].Dying > 0.0001f) continue;
                if (M[i].WillRise)
                {
                    bool free = M[i].FreePop;
                    U[i].Hp = U[i].MaxHp * Rules.RiseHealth;
                    U[i].Reborn = true; U[i].Activity = Activity.Idle;
                    // The Oath: he rises at the Hall, at the place where the trained people meet.
                    int home = BuildingSlot(hallId);
                    V2 meet = home >= 0 ? HomeRally(home) : U[i].Pos, p = Ground.Open(meet) ? meet : Ground.Middle(Ground.NearestOpen(Ground.CellOf(meet)));
                    U[i].Pos = p;
                    M[i] = new UnitMind { Used = true, FreePop = free, Post = p, Goal = p, GroupGoal = p };
                    Emit(SimEventType.UnitReborn, U[i].Id, (int)U[i].Kind, p);
                    continue;
                }
                M[i].Used = false;
                units.Remove(U[i]);
            }
        }

        // ---------------------------------------------------------------- the hero

        void UpdateHero()
        {
            Player.HeroXpForNext = Rules.XpForLevel(Player.HeroLevel + 1);
            for (int k = 0; k < 3; k++)
            {
                Player.PowerUnlocked[k] = Player.HeroLevel >= Rules.LevelOf((PowerKind)k);
                Player.CooldownFull[k] = Rules.CooldownOf((PowerKind)k, Setup.Gift);
            }
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used || U[i].Kind != UnitKind.Avatar) continue;
                float full = Rules.AvatarHp(Player.HeroLevel);
                if (U[i].Hp > 0) U[i].Hp = Math.Max(1, U[i].Hp + full - U[i].MaxHp);
                U[i].MaxHp = full;
            }
        }

        internal void GiveXp(int xp)
        {
            if (xp <= 0 || Result != MatchResult.Running) return;
            Player.HeroXp += xp;
            int level = Rules.LevelForXp(Player.HeroXp);
            while (Player.HeroLevel < level)
            {
                Player.HeroLevel++;
                UpdateHero();
                Emit(SimEventType.LevelUp, Player.HeroLevel, 0, Heart);
            }
        }

        void StepPowers()
        {
            for (int k = 0; k < 3; k++) if (Player.CooldownLeft[k] > 0) Player.CooldownLeft[k] = Math.Max(0, Player.CooldownLeft[k] - Dt);
            if (healLeft <= 0) return;
            healLeft -= Dt;
            float amount = Rules.HealPerSecond * Rules.PowerEffect(Player.HeroLevel) * Dt;
            for (int i = 0; i < M.Length; i++)
                if (Alive(i) && U[i].Team == Team.Player && (U[i].Pos - healPos).Length <= Rules.HealRadius) U[i].Hp = Math.Min(U[i].MaxHp, U[i].Hp + amount);
        }

        int Wind(V2 from, V2 dir, float push, float damage)
        {
            int hit = 0;
            int steps = (int)Math.Round(Rules.WindPushSeconds / Dt);
            float cos = (float)Math.Cos(Rules.WindHalfAngle * Math.PI / 180);
            for (int i = 0; i < M.Length; i++)
            {
                if (!CanBeHit(i) || U[i].Team != Team.Enemy) continue;
                V2 d = U[i].Pos - from;
                float length = d.Length, along = d.X * dir.X + d.Z * dir.Z;
                if (length > Rules.WindRange || along < length * cos && !(length < 1.5f && along >= 0)) continue;
                hit++;
                M[i].PushSteps = steps; M[i].PushWet = false; M[i].Stun = 0;
                M[i].PushStep = dir * (push * (Rules.Of(U[i].Kind).Class == UnitClass.Giant ? Rules.WindTroll : 1) / steps);
                HurtUnit(i, damage, 0);
            }
            return hit;
        }

        /// The meteor lands: 80 in the middle, 30 at the edge, 120 for buildings of the enemy.
        void Land(V2 p)
        {
            float effect = Rules.PowerEffect(Player.HeroLevel);
            for (int i = 0; i < M.Length; i++)
            {
                if (!CanBeHit(i) || U[i].Team != Team.Enemy) continue;
                float d = (U[i].Pos - p).Length;
                if (d <= Rules.MeteorRadius) HurtUnit(i, (Rules.MeteorCentre + (Rules.MeteorEdge - Rules.MeteorCentre) * d / Rules.MeteorRadius) * effect, 0);
            }
            for (int b = 0; b < BM.Length; b++)
                if (BM[b].Used && B[b].Team == Team.Enemy && Gap(p, b) <= Rules.MeteorRadius) HurtBuilding(b, Rules.MeteorBuilding * effect, 0);
        }

        // ---------------------------------------------------------------- waves (9)

        void StartWaveClock()
        {
            if (WaveStart >= 0) return;
            WaveStart = tick;
            SetAnchor(1);
        }

        internal float WaveTime(int number) => number <= mission.Waves.Length ? mission.Waves[number - 1].Time
            : mission.LaterEvery <= 0 || mission.Waves.Length == 0 ? 1e6f
            : mission.Waves[mission.Waves.Length - 1].Time + mission.LaterEvery * (number - mission.Waves.Length);

        void StepWaves()
        {
            if (Result != MatchResult.Running) return;
            if (WaveStart < 0 && (!Setup.WavesWaitForTutorial || Time >= Rules.TutorialLimit)) StartWaveClock();
            if (WaveStart < 0) return;

            int clock = tick - WaveStart + ClockShift, due = (int)Math.Round(WaveTime(NextWave) * Rules.StepsPerSecond);
            bool later = NextWave > mission.Waves.Length;
            bool none = later && (mission.LaterEvery <= 0 || mission.Waves.Length == 0);      // due is far away then
            WaveInfo wave = none ? null : later ? mission.Waves[mission.LaterWave] : mission.Waves[NextWave - 1];
            // Later waves come another way each time.
            V2 Crossing(WaveWay way) => valley.Crossings.Length > (int)way ? valley.Crossings[(int)way].Centre : mission.WavesFrom;
            WaveWay Way(int i) => valley.Crossings.Length == 0 ? 0 : later ? (WaveWay)((NextWave + (Setup.Seed & 0xFFFF)) % valley.Crossings.Length) : wave.Ways[i % wave.Ways.Length];
            if (!hornBlown && clock >= due - (int)(Rules.HornBefore * Rules.StepsPerSecond))
            {
                hornBlown = true;
                Emit(SimEventType.WaveStarted, NextWave, (int)Way(0), Crossing(Way(0)), default, Math.Max(0, due - clock) * Dt);
            }
            if (clock >= due)
            {
                for (int i = 0; i < wave.Units.Length; i++)
                {
                    V2 at = mission.WavesFrom + new V2((i % 4 - 1.5f) * 2.4f + Random01() - 0.5f, -(i / 4) * 2.4f + Random01() - 0.5f);
                    int s = AddUnit(wave.Units[i], Team.Enemy, at);
                    if (s < 0) continue;
                    M[s].Job = Job.Raid; M[s].Wave = NextWave; M[s].Way = Way(i);
                }
                NextWave++;
                hornBlown = false;
            }

            if (wave4Beaten || NextWave <= 4) return;
            for (int i = 0; i < M.Length; i++) if (Alive(i) && M[i].Wave == 4) return;
            wave4Beaten = true;
            SetAnchor(3);
        }

        // ---------------------------------------------------------------- what others see

        void StepActivities()
        {
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used) continue;
                var u = U[i];
                ref UnitMind m = ref M[i];
                if (u.Hp <= 0) { u.Activity = Activity.Dying; continue; }
                if (u.Height > 0) { u.Activity = Activity.Thrown; continue; }
                if (u.Activity == Activity.Held) continue;
                u.Activity = m.PushSteps > 0 || m.Stun > 0 ? Activity.Stunned
                    : m.Working == Working.Fight ? Activity.Attack
                    : m.Working == Working.Gather ? Activity.Gather
                    : m.Working == Working.Build ? Activity.Build
                    : m.Moved ? (u.CarryAmount > 0 ? Activity.Carry : Activity.Walk)
                    : u.Hidden ? Activity.Hide
                    : m.Glad > 0 ? Activity.Cheer
                    : Activity.Idle;
                u.TargetId = m.Enemy != 0 ? m.Enemy : m.Job == Job.Gather || m.Job == Job.Build || m.Job == Job.Haul || m.Job == Job.Graze ? (m.Hungry ? 0 : m.Target) : 0;
            }
        }
    }
}
