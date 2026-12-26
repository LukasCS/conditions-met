using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// What lives longer than one scene: the room (S1 to S6), the shrine (S8 to S13), the closed sight, the first stars.
    internal sealed class Shared
    {
        public RoomSet Room;
        public ShrineSet Shrine;
        public Veil Veil;
        public GlowPoints Stars;
        public bool InBattle;           // S11 is over: the battle shows the people, S13 finds them as the battle left them

        public Veil NeedVeil(Services s) => Veil ?? (Veil = new Veil(s.Rig));

        public RoomSet NeedRoom(Services s)
        {
            if (Room != null) return Room;
            DropShrine();
            s.World.Hide();
            Room = new RoomSet(s);
            return Room;
        }

        public void DropRoom()
        {
            Room?.Kill();
            Room = null;
        }

        public ShrineSet NeedShrine(Services s)
        {
            if (Shrine != null) return Shrine;
            DropRoom();
            Backdrop.Restore(s);
            Shrine = new ShrineSet(s);
            return Shrine;
        }

        public void DropShrine()
        {
            Shrine?.Kill();
            Shrine = null;
        }

        public void DropStars() { Stars?.Kill(); Stars = null; }

        /// Clear sight: no veil and no darkness of the rig.
        public void Clear(Services s)
        {
            Veil?.Cover(Color.black, 0);
            s.Rig.SetDarkness(0);
            s.Rig.SetVignette(0);
        }

        public void Tick(Services s, float deltaTime)
        {
            Room?.Tick(deltaTime);
            Shrine?.Tick(deltaTime);
        }

        public void Draw(Services s)
        {
            Veil?.Follow();
            Stars?.Draw(s.Rig.Head.position);
            Shrine?.Draw();
        }
    }
}
