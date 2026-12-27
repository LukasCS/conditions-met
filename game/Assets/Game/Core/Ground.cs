// The grid of a match: which cells are closed, the buildings in them, and the flow fields for finding ways.
// Three kinds of ways. Own: of the player. Raider: of the enemy, who may go through houses of the player at a price, because he can
// break them. Breaking: of the player when there is no other way, through walls and houses of the enemy.
using System;

namespace CM.Core
{
    internal sealed class Ground
    {
        public const int N = ValleyMap.Cells, Count = N * N;
        const int FieldMax = 32, FieldsPerStep = 2, HouseCost = 60;
        public const ushort Far = ushort.MaxValue;
        public const byte Rock = 4, OwnGate = 5, EnemyGate = 6;
        public const byte Own = 0, Raider = 1, Breaking = 2;

        public readonly ValleyMap Land;
        public readonly byte[] Building = new byte[Count];      // slot + 1 of the building in this cell
        public readonly byte[] Shut = new byte[Count];          // 0 open, 1 water, 2 own building, 3 enemy building, 4 rock, 5 and 6 closed gates
        public int Version = 1;

        // Fields are a memory of finished work and part of the state, because only two are made in one step.
        readonly ushort[][] fields = new ushort[FieldMax][];
        readonly int[] goal = new int[FieldMax], made = new int[FieldMax], used = new int[FieldMax];
        readonly byte[] who = new byte[FieldMax];
        int budget;

        // working memory, empty between two calls
        readonly int[] bucket = new int[128], next = new int[Count], before = new int[Count];
        static readonly int[] Dx = { 0, 1, 0, -1, 1, 1, -1, -1 }, Dz = { 1, 0, -1, 0, 1, -1, -1, 1 };

        public Ground(ValleyMap land)
        {
            Land = land;
            for (int i = 0; i < Count; i++) Shut[i] = (byte)(land.Dry[i] ? 0 : land.Rock[i] ? Rock : 1);
            for (int i = 0; i < FieldMax; i++) { fields[i] = new ushort[Count]; goal[i] = -1; }
        }

        /// Part of Sim.Sync. The fields belong to the state, but only the memory of finished work, so a hash leaves them out.
        public void Sync(StateArchive a)
        {
            a.I(ref Version);
            if (a.Hashing) return;
            a.A(Building); a.A(Shut); a.I(ref budget);
            a.A(goal); a.A(made); a.A(used); a.A(who);
            for (int i = 0; i < FieldMax; i++) if (goal[i] >= 0) a.A(fields[i]);
        }

        public static int CellOf(V2 p)
        {
            int x = (int)(p.X * 0.5f), z = (int)(p.Z * 0.5f);
            return (z < 0 ? 0 : z >= N ? N - 1 : z) * N + (x < 0 ? 0 : x >= N ? N - 1 : x);
        }

        public static V2 Middle(int cell) => new V2(cell % N * 2 + 1, cell / N * 2 + 1);
        public bool Open(V2 p) => p.X >= 0 && p.Z >= 0 && p.X < 256 && p.Z < 256 && Shut[CellOf(p)] == 0;

        /// Marks or clears the cells whose middle lies in the building. A cell that is only touched stays open, so that there is always
        /// room at the wall, also at the totem and the huts, which do not lie on the grid. Farms are entered but people can walk on them.
        /// shut: what the cells become. quiet: a gate that opens and closes by itself changes no way, so no field has to be made again.
        public void Put(int slot, BuildingKind kind, V2 pos, bool there, byte shut, bool quiet = false)
        {
            float half = Rules.Of(kind).Size / 2 - 0.01f;
            for (int z = 0; z < N; z++)
            {
                if (Math.Abs(z * 2 + 1 - pos.Z) > half) continue;
                for (int x = 0; x < N; x++)
                {
                    if (Math.Abs(x * 2 + 1 - pos.X) > half) continue;
                    int c = z * N + x;
                    if (!Land.Dry[c]) continue;
                    Building[c] = (byte)(there ? slot + 1 : 0);
                    Shut[c] = there ? shut : (byte)0;
                }
            }
            if (!quiet) Version++;
        }

        public int NearestOpen(int cell)
        {
            if (Shut[cell] == 0) return cell;
            int cx = cell % N, cz = cell / N;
            for (int r = 1; r < N; r++)
            {
                int best = -1, bestD = int.MaxValue;
                for (int z = cz - r; z <= cz + r; z++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (Math.Max(Math.Abs(x - cx), Math.Abs(z - cz)) != r || x < 0 || z < 0 || x >= N || z >= N || Shut[z * N + x] != 0) continue;
                        int d = (x - cx) * (x - cx) + (z - cz) * (z - cz);
                        if (d < bestD) { bestD = d; best = z * N + x; }
                    }
                if (best >= 0) return best;
            }
            return cell;
        }

        /// Free straight way, looked at every metre. onlyWater: houses do not count.
        public bool LineOpen(V2 a, V2 b, bool onlyWater = false)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, length = (float)Math.Sqrt(dx * dx + dz * dz);
            int n = (int)length + 1;
            dx /= n; dz /= n;
            for (int i = 1; i <= n; i++)
            {
                byte s = Shut[CellOf(new V2(a.X + dx * i, a.Z + dz * i))];
                if (onlyWater ? s == 1 || s == Rock : s != 0) return false;
            }
            return true;
        }

        public void NewStep() { budget = FieldsPerStep; }

        /// Number of the field to this cell, or -1 when it cannot be made in this step. An old field is used until its turn comes.
        public int Field(int goalCell, byte forWhom, int tick)
        {
            int found = -1, oldest = 0;
            for (int i = 0; i < FieldMax; i++)
            {
                if (goal[i] == goalCell && who[i] == forWhom) { found = i; break; }
                if (goal[i] < 0 ? goal[oldest] >= 0 : goal[oldest] >= 0 && used[i] < used[oldest]) oldest = i;
            }
            if (found >= 0)
            {
                used[found] = tick;
                if (made[found] != Version && budget > 0) { budget--; Make(found); }
                return found;
            }
            if (budget <= 0) return -1;
            budget--;
            goal[oldest] = goalCell; who[oldest] = forWhom; used[oldest] = tick;
            Make(oldest);
            return oldest;
        }

        public ushort Distance(int field, int cell) => fields[field][cell];

        /// The neighbour that is nearest to the goal, or -1 when none is nearer.
        public int Down(int field, int cell)
        {
            var f = fields[field];
            int cx = cell % N, cz = cell / N, best = -1, bestD = f[cell];
            for (int k = 0; k < 8; k++)
            {
                int x = cx + Dx[k], z = cz + Dz[k];
                if ((uint)x >= N || (uint)z >= N) continue;
                int c = z * N + x;
                if (f[c] >= bestD) continue;
                if (k >= 4 && (Shut[cz * N + x] != 0 || Shut[z * N + cx] != 0)) continue;
                bestD = f[c]; best = c;
            }
            return best;
        }

        // Dijkstra with a ring of buckets. Raiders may go through own houses at a price, because they can break them.
        void Make(int index)
        {
            var f = fields[index];
            byte r = who[index];
            made[index] = Version;
            Array.Fill(f, Far);
            Array.Fill(bucket, -1);
            int start = goal[index];
            byte home = Building[start];
            f[start] = 0; next[start] = -1; before[start] = -1; bucket[0] = start;
            int waiting = 1;
            for (int d = 0; waiting > 0; d++)
            {
                while (bucket[d & 127] >= 0)
                {
                    int cell = bucket[d & 127];
                    bucket[d & 127] = next[cell];
                    if (next[cell] >= 0) before[next[cell]] = -1;
                    waiting--;
                    int cx = cell % N, cz = cell / N;
                    for (int k = 0; k < 8; k++)
                    {
                        int x = cx + Dx[k], z = cz + Dz[k];
                        if ((uint)x >= N || (uint)z >= N) continue;
                        int c = z * N + x;
                        int price = Price(c, r, home);
                        if (price < 0) continue;
                        if (k >= 4 && (Price(cz * N + x, r, home) != 0 || Price(z * N + cx, r, home) != 0)) continue;
                        int nd = d + price + (k < 4 ? 10 : 14);
                        if (nd >= f[c]) continue;
                        if (f[c] != Far)      // take it out of its old bucket
                        {
                            if (before[c] >= 0) next[before[c]] = next[c]; else bucket[f[c] & 127] = next[c];
                            if (next[c] >= 0) before[next[c]] = before[c];
                            waiting--;
                        }
                        f[c] = (ushort)nd;
                        int head = bucket[nd & 127];
                        next[c] = head; before[c] = -1;
                        if (head >= 0) before[head] = c;
                        bucket[nd & 127] = c;
                        waiting++;
                    }
                }
            }
        }

        int Price(int cell, byte forWhom, byte home)
        {
            byte s = Shut[cell];
            if (s == 0 || home != 0 && Building[cell] == home) return 0;
            if (forWhom == Raider) return s == 2 || s == OwnGate ? HouseCost : s == EnemyGate ? 0 : -1;
            return s == OwnGate ? 0 : forWhom == Breaking && (s == 3 || s == EnemyGate) ? HouseCost : -1;
        }
    }
}
