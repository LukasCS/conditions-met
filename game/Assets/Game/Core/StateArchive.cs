// One list of the state for three uses: write it, read it, or compute its hash. Whoever adds a field to the simulation adds ONE line
// in Sim.State.cs, and copy, save file and hash are all right. A test compares every field after a copy and finds a forgotten one.
using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace CM.Core
{
    public sealed class StateArchive
    {
        readonly BinaryWriter writer;
        readonly BinaryReader reader;
        ulong hash = 14695981039346656037UL;

        StateArchive(BinaryWriter w, BinaryReader r) { writer = w; reader = r; }
        public static StateArchive Write(Stream to) => new StateArchive(new BinaryWriter(to), null);
        public static StateArchive Read(Stream from) => new StateArchive(null, new BinaryReader(from));
        public static StateArchive Hash() => new StateArchive(null, null);

        public bool Reading => reader != null;
        public bool Hashing => reader == null && writer == null;
        public ulong Value => hash;
        void Mix(int v) { hash = (hash ^ (uint)v) * 1099511628211UL; }

        public void I(ref int v) { if (reader != null) v = reader.ReadInt32(); else if (writer != null) writer.Write(v); else Mix(v); }
        public void U(ref uint v) { int i = (int)v; I(ref i); v = (uint)i; }
        public void F(ref float v) { if (reader != null) v = reader.ReadSingle(); else if (writer != null) writer.Write(v); else Mix(BitConverter.SingleToInt32Bits(v)); }
        public void T(ref bool v) { if (reader != null) v = reader.ReadBoolean(); else if (writer != null) writer.Write(v); else Mix(v ? 1 : 0); }
        public void P(ref V2 v) { float x = v.X, z = v.Z; F(ref x); F(ref z); if (reader != null) v = new V2(x, z); }

        public void S(ref string v)
        {
            if (reader != null) v = reader.ReadString();
            else if (writer != null) writer.Write(v ?? "");
            else foreach (char c in v ?? "") Mix(c);
        }

        /// Any enum: a.E(kind, k => kind = k) would make memory, so it is written as a number: kind = (UnitKind)a.N((int)kind);
        public int N(int v) { I(ref v); return v; }
        public float N(float v) { F(ref v); return v; }
        public bool N(bool v) { T(ref v); return v; }

        /// A whole array of plain numbers. Its length is part of the format.
        public void A<TItem>(TItem[] v) where TItem : unmanaged
        {
            Span<byte> bytes = MemoryMarshal.AsBytes(v.AsSpan());
            if (reader != null)
            {
                for (int at = 0; at < bytes.Length;)
                {
                    int n = reader.Read(bytes.Slice(at));
                    if (n <= 0) throw new EndOfStreamException();
                    at += n;
                }
            }
            else if (writer != null) writer.Write(bytes);
            else foreach (byte b in bytes) Mix(b);
        }

        /// A number that must be the same when it is read. Finds a list that is out of step at once, not in the middle of a match.
        public void Mark(int number)
        {
            int v = number;
            I(ref v);
            if (v != number) throw new InvalidDataException("the saved state is not what this version expects (mark " + number + ", found " + v + ")");
        }

        public static byte[] Pack(byte[] raw)
        {
            using (var to = new MemoryStream())
            {
                using (var zip = new DeflateStream(to, CompressionLevel.Fastest, true)) zip.Write(raw, 0, raw.Length);
                return to.ToArray();
            }
        }

        public static byte[] Unpack(byte[] packed)
        {
            using (var to = new MemoryStream())
            {
                using (var zip = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress)) zip.CopyTo(to);
                return to.ToArray();
            }
        }
    }

    /// A whole simulation as bytes. The save file of CM.Save keeps one for the present moment and one for each moment to return to.
    public static class SimSave
    {
        const int Magic = 0x4D53434D;            // "MCSM"
        /// One higher whenever a line in Sim.State.cs is added, taken away or moved. An older save is then refused with OldSaveException.
        public const int Version = 2;

        /// Exact, not packed, some milliseconds. Call it on the main thread between two steps. Pack (slower) may run on another thread.
        public static byte[] Write(ISim sim)
        {
            using (var to = new MemoryStream(1 << 20))
            {
                var a = StateArchive.Write(to);
                a.Mark(Magic); a.N(Version);
                string id = sim.Setup.MissionId, valley = sim.Setup.ValleyId;
                a.S(ref id); a.S(ref valley);
                ((Sim)sim).Sync(a);
                a.Mark(Magic);
                return to.ToArray();
            }
        }

        /// Throws OldSaveException for another version and InvalidDataException, EndOfStreamException or others for damaged bytes. The caller catches Exception.
        public static ISim Read(byte[] bytes)
        {
            using (var from = new MemoryStream(bytes))
            {
                var a = StateArchive.Read(from);
                a.Mark(Magic);
                int version = a.N(0);
                if (version != Version) throw new OldSaveException(version);
                string id = "", valley = "";
                a.S(ref id); a.S(ref valley);
                if (!MissionBook.Has(id) || !MissionBook.HasValley(valley)) throw new InvalidDataException("unknown mission " + id + " or valley " + valley);
                var sim = Sim.Empty(id, valley);
                sim.Sync(a);
                a.Mark(Magic);
                return sim;
            }
        }

        public static byte[] Pack(byte[] raw) => StateArchive.Pack(raw);
        public static byte[] Unpack(byte[] packed) => StateArchive.Unpack(packed);
    }

    public sealed class OldSaveException : IOException
    {
        public readonly int Version;
        public OldSaveException(int version) : base("this save was made by version " + version + " of the rules, now it is " + SimSave.Version) { Version = version; }
    }
}
