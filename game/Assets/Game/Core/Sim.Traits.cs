// What the peoples do by themselves, without a command: the banner, hiding, growing, healing, drums, carts, herds, loot, wonders. OWNER: package 21.
// It asks for the people of the UNIT where the enemy may have it too, and for the people of the MATCH where only the player can.
// In a match of the Hearthfolk without a banner, a market and an age above 2 nothing here changes anything.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        bool wonder;      // the wonder of the player stands (state)

        static bool OfPeople(UnitKind kind, Race race) => Peoples.Of(kind).Race == race;
        static bool IsMachine(UnitKind kind) => Rules.Of(kind).Class == UnitClass.Siege;
        static bool IsCart(UnitKind kind) => kind == UnitKind.TradeCart || kind == UnitKind.OreCart;
        /// Carts, beasts and drummers carry no weapon.
        static bool Fights(UnitKind kind) => Rules.Of(kind).Attack > 0;
        /// Who rises again with the Oath of Rebirth: people and creatures of the army, no workers, machines, carts or cattle. Not the Avatar.
        static bool Soldier(UnitKind kind) => !Worker(kind) && !IsMachine(kind) && !IsCart(kind) && kind != UnitKind.HerdBeast && kind != UnitKind.Avatar;

        /// The Liraen do not touch a tree before it is full-grown. Everything else can be used at once.
        bool Ripe(int n) => Nd[n].Amount > 0 && (Setup.Race != Race.Liraen || Nd[n].Kind != ResourceKind.Wood || Nd[n].Amount >= Rules.TreeWood);

        void StepTraits()
        {
            wonder = false;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || B[b].BuildProgress < 1) continue;
                BuildingRule r = Rules.Of(B[b].Kind);
                if (r.Role == BuildingRole.Wonder && B[b].Team == Team.Player) wonder = true;
                if (r.Walk == BuildingWalk.Rooted && B[b].Hp < B[b].MaxHp) B[b].Hp = Math.Min(B[b].MaxHp, B[b].Hp + Rules.LivingWallHeal * Dt);      // living wood
            }

            if (Setup.Race == Race.Liraen && tick % (int)(Rules.SeedGrowSeconds / (Rules.SeedSteps - 1) * Rules.StepsPerSecond) == 0)
                for (int n = 0; n < nodeCount; n++)
                    if (Nd[n].Kind == ResourceKind.Wood && Nd[n].Amount > 0 && Nd[n].Amount < Rules.TreeWood) Nd[n].Amount = Math.Min(Rules.TreeWood, Nd[n].Amount + Rules.TreeWood / Rules.SeedSteps);

            bool drums = false;
            for (int i = 0; i < M.Length && !drums; i++) drums = Alive(i) && U[i].Kind == UnitKind.Drummer;
            bool healing = wonder && Setup.Race == Race.Liraen, always = wonder && Setup.Race == Race.Gorrak;
            for (int i = 0; i < M.Length; i++)
            {
                if (!Alive(i)) continue;
                ref UnitMind m = ref M[i];
                if (m.NoThrow > 0) m.NoThrow -= Dt;
                if (m.Glad > 0) m.Glad -= Dt;
                if (healing && U[i].Team == Team.Player) U[i].Hp = Math.Min(U[i].MaxHp, U[i].Hp + Rules.MotherTreeHeal * Dt);
                if ((tick + i) % 10 != 0) continue;
                m.Fast = always && U[i].Team == Team.Player || drums && DrumsNear(i);
                if (OfPeople(U[i].Kind, Race.Liraen))
                    U[i].Hidden = m.Working != Working.Fight && U[i].Activity != Activity.Held && !IsMachine(U[i].Kind)
                        && (m.LastFight == 0 || tick - m.LastFight > Rules.HideAgainSeconds * Rules.StepsPerSecond) && TreesNear(U[i].Pos, Rules.HideRadius, 1) > 0;
            }
            if (Player.BannerUp && tick % 10 == 0) CallToBanner();
        }

        bool DrumsNear(int i)
        {
            if (!OfPeople(U[i].Kind, Race.Gorrak)) return false;
            for (int j = 0; j < M.Length; j++)
                if (U[j].Kind == UnitKind.Drummer && Alive(j) && U[j].Team == U[i].Team && (U[j].Pos - U[i].Pos).Length <= Rules.DrumRadius) return true;
            return false;
        }

        /// How many trees that give cover stand so near, at most `most`.
        int TreesNear(V2 p, float radius, int most)
        {
            int n = 0, cells = (int)(radius / 2) + 1, cx = (int)(p.X / 2), cz = (int)(p.Z / 2);
            for (int z = Math.Max(0, cz - cells); z <= Math.Min(Ground.N - 1, cz + cells); z++)
                for (int x = Math.Max(0, cx - cells); x <= Math.Min(Ground.N - 1, cx + cells); x++)
                {
                    int k = nodeAt[z * Ground.N + x] - 1;
                    if (k < 0 || Nd[k].Kind != ResourceKind.Wood || Nd[k].Amount * 2 < Rules.TreeWood || (Nd[k].Pos - p).Length > radius) continue;
                    if (++n >= most) return n;
                }
            return n;
        }

        // ---------------------------------------------------------------- Hearthfolk: near the banner

        /// Near the banner in the hand of the hero, near a Bannerlord, or anywhere when the Everbanner stands.
        bool NearBanner(int i)
        {
            bool own = U[i].Team == Team.Player && Setup.Race == Race.Hearthfolk;
            if (own && (wonder || Player.BannerUp && (U[i].Pos - Player.Banner).Length <= Rules.BannerRadius)) return true;
            if (!own && !OfPeople(U[i].Kind, Race.Hearthfolk)) return false;
            for (int j = 0; j < M.Length; j++)
                if (U[j].Kind == UnitKind.Bannerlord && Alive(j) && U[j].Team == U[i].Team && (U[j].Pos - U[i].Pos).Length <= Rules.BannerRadius) return true;
            return false;
        }

        /// Whoever has nothing to do comes, and everybody gets his place around the banner.
        void CallToBanner()
        {
            int n = 0;
            for (int i = 0; i < M.Length; i++)
            {
                if (!CanBeHit(i) || U[i].Team != Team.Player || IsCart(U[i].Kind)) continue;
                if (M[i].Job == Job.None && M[i].Landing <= 0 && (U[i].Pos - Player.Banner).Length <= Rules.BannerCall) GiveJob(i, Job.Follow);
                if (M[i].Job != Job.Follow) continue;
                double a = n * 2.399963;
                M[i].Offset = new V2((float)Math.Cos(a), (float)Math.Sin(a)) * (1.5f * (float)Math.Sqrt(n + 0.8));
                n++;
            }
        }

        void DecideFollow(int i, ref UnitMind m)
        {
            if (!Player.BannerUp) { GiveJob(i, Job.None); return; }
            V2 middle = Stand(Player.Banner), own = Inside(middle + m.Offset);
            m.GroupGoal = middle;
            m.Goal = m.Post = Ground.Open(own) && Ground.LineOpen(middle, own) ? own : middle;
            if ((U[i].Pos - m.Goal).Length > (m.Stuck > 1 ? 5 : 1.2f)) WantPlace(ref m, m.Goal, middle);
        }

        // ---------------------------------------------------------------- carts: trade carts of the Hearthfolk, ore carts of the Dorrim

        /// The place where a cart of this kind is filled: the market, or a food cellar that has room for one more.
        int FindCartWork(int i)
        {
            BuildingKind kind = U[i].Kind == UnitKind.OreCart ? BuildingKind.FoodCellar : BuildingKind.Market;
            int best = -1;
            float bestD = float.MaxValue;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || B[b].Team != U[i].Team || B[b].Kind != kind || !Works(b) || kind == BuildingKind.FoodCellar && !CellarFree(b, i)) continue;
                float d = (B[b].Pos - U[i].Pos).Length;
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        bool CellarFree(int b, int except)
        {
            int n = 0;
            for (int j = 0; j < M.Length; j++) if (j != except && M[j].Used && M[j].Job == Job.Haul && M[j].Target == B[b].Id && U[j].Hp > 0) n++;
            return n < Rules.CellarCarts;
        }

        void DecideHaul(int i, ref UnitMind m)
        {
            var u = U[i];
            bool ore = u.Kind == UnitKind.OreCart;
            int from = BuildingSlot(m.Target);
            if (from < 0) { GiveJob(i, Job.None); return; }
            if (!m.Delivering)
            {
                if (Gap(u.Pos, from) > (m.Stuck > 0.5f ? 4.5f : 2.4f)) { WantBuilding(i, ref m, from); return; }
                m.Load += Dt;
                if (m.Load < (ore ? Rules.CellarSeconds : Rules.CartWait)) return;
                int to = CartGoal(u.Kind, from);
                if (to < 0) return;
                float load = ore ? Rules.CartFood * (wonder && Setup.Race == Race.Dorrim ? Rules.CrownGather : 1) : Math.Max(Rules.CartGoldLeast, (B[to].Pos - B[from].Pos).Length * Rules.CartGoldPerMetre);
                if (Setup.Gift == GiftKind.HandsOfPlenty) load *= Rules.PlentyGather;
                u.CarryKind = ore ? ResourceKind.Food : ResourceKind.Gold; u.CarryAmount = (int)load;
                m.Delivering = true; m.Load = 0; m.Stuck = 0;
                return;
            }
            int goal = CartGoal(u.Kind, from);
            if (goal < 0) return;
            if (Gap(u.Pos, goal) > (m.Stuck > 0.5f ? 4.5f : 2.4f)) { WantBuilding(i, ref m, goal); return; }
            m.Load += Dt;
            if (!ore && m.Load < Rules.CartWait) return;
            if (u.CarryKind == ResourceKind.Food) Player.Food += u.CarryAmount; else Player.Gold += u.CarryAmount;
            Emit(SimEventType.ResourceDelivered, u.Id, (int)u.CarryKind, u.Pos, default, u.CarryAmount);
            u.CarryAmount = 0; u.CarryKind = ResourceKind.None;
            m.Delivering = false; m.Load = 0; m.Stuck = 0;
        }

        /// Ore carts go to the nearest place that takes goods, trade carts to the Hall, however far it is.
        int CartGoal(UnitKind kind, int from)
        {
            int hall = BuildingSlot(hallId), best = -1;
            if (kind == UnitKind.TradeCart && hall >= 0) return hall;
            float bestD = float.MaxValue;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!Works(b) || B[b].Team != Team.Player || !Rules.Of(B[b].Kind).DropPoint) continue;
                float d = (B[b].Pos - B[from].Pos).Length;
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        // ---------------------------------------------------------------- Gorrak: the herd, and what is taken from a beaten enemy

        int FindPen(int i)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!Works(b) || B[b].Team != U[i].Team || B[b].Kind != BuildingKind.HerdPen) continue;
                int n = 0;
                for (int j = 0; j < M.Length; j++) if (j != i && M[j].Used && M[j].Job == Job.Graze && M[j].Target == B[b].Id && U[j].Hp > 0) n++;
                float d = (B[b].Pos - U[i].Pos).Length;
                if (n < Rules.HerdBeasts && d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        /// It stays around its pen, also when the pen walks, and gives food without a herder.
        void DecideGraze(int i, ref UnitMind m)
        {
            int pen = BuildingSlot(m.Target);
            if (pen < 0) { GiveJob(i, Job.None); return; }
            double a = i * 2.399963;
            V2 place = Stand(B[pen].Pos + new V2((float)Math.Cos(a), (float)Math.Sin(a)) * Rules.HerdRadius);
            if ((U[i].Pos - place).Length > (m.Stuck > 1 ? 6 : 1.5f)) WantPlace(ref m, place, place);
            if ((U[i].Pos - B[pen].Pos).Length > Rules.HerdRadius * 2) return;
            m.Load += Rules.HerdFood * (Setup.Gift == GiftKind.HandsOfPlenty ? Rules.PlentyGather : 1) * Dt;
            if (m.Load < Rules.Carry) return;
            m.Load -= Rules.Carry;
            Player.Food += Rules.Carry;
            Emit(SimEventType.ResourceDelivered, U[i].Id, (int)ResourceKind.Food, U[i].Pos, default, Rules.Carry);
        }

        /// Carts and herd beasts find their work by themselves.
        bool FindOwnWork(int i)
        {
            if (U[i].Team != Team.Player || (tick + i) % 20 != 0) return false;
            int b = IsCart(U[i].Kind) ? FindCartWork(i) : U[i].Kind == UnitKind.HerdBeast ? FindPen(i) : -1;
            if (b < 0) return false;
            GiveJob(i, U[i].Kind == UnitKind.HerdBeast ? Job.Graze : Job.Haul, B[b].Id);
            return true;
        }

        void Loot(int food, int wood, int gold, int stone, float part, V2 pos, int by)
        {
            if (Setup.Race != Race.Gorrak || Result != MatchResult.Running) return;
            void Take(ref int have, int n, ResourceKind kind)
            {
                n = (int)(n * part);
                if (n <= 0) return;
                have += n;
                Emit(SimEventType.ResourceDelivered, by, (int)kind, pos, default, n);
            }
            Take(ref Player.Food, food, ResourceKind.Food); Take(ref Player.Wood, wood, ResourceKind.Wood);
            Take(ref Player.Gold, gold, ResourceKind.Gold); Take(ref Player.Stone, stone, ResourceKind.Stone);
        }
    }
}
