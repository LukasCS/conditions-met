namespace CM.Core
{
    public static class SimFactory
    {
        public static ISim Create(MatchSetup setup) => new Sim(setup);
    }

    /// Shortcuts for the developer keys F4 to F7 of flat mode and for tests. The game itself never calls them.
    public static class SimDev
    {
        public static void AddResources(ISim sim, int amount) { sim.Player.Food += amount; sim.Player.Wood += amount; sim.Player.Gold += amount; sim.Player.Stone += amount; }
        /// Returns the id of the new unit, 0 when there is no room.
        public static int Spawn(ISim sim, UnitKind kind, Team team, V2 pos) { var s = (Sim)sim; int slot = s.AddUnit(kind, team, pos); return slot < 0 ? 0 : s.U[slot].Id; }
        /// A finished building without cost. Returns its id.
        public static int Build(ISim sim, BuildingKind kind, Team team, V2 pos) => ((Sim)sim).AddBuilding(kind, team, Rules.Snap(kind, pos), 0, 1)?.Id ?? 0;
        public static void NextWaveNow(ISim sim) => ((Sim)sim).NextWaveNow();
        public static void GiveXp(ISim sim, int xp) => ((Sim)sim).GiveXp(xp);
        public static void Win(ISim sim) => ((Sim)sim).Topple(false);
        public static void Lose(ISim sim) => ((Sim)sim).Topple(true);
    }
}
