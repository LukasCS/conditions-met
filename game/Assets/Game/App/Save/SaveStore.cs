// The save file. OWNER OF THIS FOLDER: package 26. Contracts: ISaveStore, SaveGame (SecondContracts.cs).
// The file holds: a mark, the version, the length and SHA-256 of the rest, and the rest packed. So half a file or a changed byte is always noticed.
// Beside it stands the save of before (".old"). A new save is first written beside them (".new"). A file that can not be read is never
// thrown away: it is put aside (".damaged"), so that it does not take the place of the good save of before.
using System;
using System.IO;
using System.Security.Cryptography;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Save
{
    public sealed class SaveStore : ISaveStore
    {
        readonly string file;
        /// file "" = keep nothing (automatic runs).
        public SaveStore(string file) { this.file = file ?? ""; }

        public bool Exists => file != "" && (File.Exists(file) || File.Exists(file + ".old"));

        public bool Write(SaveGame save)
        {
            if (file == "") return false;
            try
            {
                byte[] bytes = SaveFormat.ToBytes(save);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
                string beside = file + ".new";
                File.WriteAllBytes(beside, bytes);
                if (File.Exists(file)) File.Replace(beside, file, file + ".old"); else File.Move(beside, file);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("CM SAVE could not be written: " + e.Message); return false; }
        }

        public SaveGame Read(out SaveState state)
        {
            state = SaveState.None;
            if (file == "") return null;
            foreach (string name in new[] { file, file + ".old" })
            {
                bool whole = false;
                try
                {
                    if (!File.Exists(name)) continue;
                    byte[] bytes = File.ReadAllBytes(name);
                    whole = true;
                    SaveGame save = SaveFormat.FromBytes(bytes, out bool older);
                    state = older ? SaveState.Older : SaveState.Good;
                    return save;
                }
                catch (Exception e)
                {
                    state = SaveState.Damaged;
                    Debug.LogWarning("CM SAVE " + Path.GetFileName(name) + " can not be used: " + e.Message);
                    if (whole && name == file) PutAside();
                }
            }
            return null;
        }

        void PutAside()
        {
            try { File.Copy(file, file + ".damaged", true); File.Delete(file); }
            catch (Exception e) { Debug.LogWarning("CM SAVE could not be put aside: " + e.Message); }
        }

        public void Delete()
        {
            foreach (string end in new[] { "", ".old", ".new" })
                try { if (file != "" && File.Exists(file + end)) File.Delete(file + end); } catch (Exception e) { Debug.LogWarning("CM SAVE could not be deleted: " + e.Message); }
        }
    }

    public static class SaveFormat
    {
        const int Magic = 0x5653434D;            // "MCSV"
        /// One higher when the list below changes. SimSave.Version is separate: a war of older rules is left out, the progress stays.
        public const int Version = 1;

        [Serializable]
        sealed class Head
        {
            public string StageId = "", MissionId = "";
            public bool StoryDone, InWar;
            public int Gift, Race, Life = 1, HeroLevel = 1, HeroXp, EnemiesBeaten, UnitsLost;
            public CampaignProgress Progress = new CampaignProgress();
        }

        public static byte[] ToBytes(SaveGame save)
        {
            RunState r = save.Run;
            var head = new Head
            {
                StageId = save.StageId ?? "", MissionId = r.MissionId ?? "", StoryDone = save.StoryDone, InWar = save.Battle != null, Gift = (int)r.Gift, Race = (int)r.Race,
                Life = r.Life, HeroLevel = r.HeroLevel, HeroXp = r.HeroXp, EnemiesBeaten = save.Battle?.EnemiesBeaten ?? 0, UnitsLost = save.Battle?.UnitsLost ?? 0, Progress = save.Progress
            };
            var body = new MemoryStream();
            using (var w = new BinaryWriter(body))
            {
                w.Write(JsonUtility.ToJson(head));
                if (save.Battle != null)
                {
                    Put(w, SimSave.Write(save.Battle.Now));
                    w.Write(save.Battle.Moments.Count);
                    foreach (BattleMoment m in save.Battle.Moments) { w.Write(m.Number); Put(w, SimSave.Write(m.Sim)); Put(w, m.Picture); }
                }
            }
            byte[] packed = StateArchive.Pack(body.ToArray());
            var all = new MemoryStream();
            using (var w = new BinaryWriter(all)) { w.Write(Magic); w.Write(Version); w.Write(packed.Length); w.Write(Sum(packed)); w.Write(packed); }
            return all.ToArray();
        }

        /// Throws when the bytes are not a whole save of this version. older = the war in it was made by older rules and is left out.
        public static SaveGame FromBytes(byte[] bytes, out bool older)
        {
            older = false;
            byte[] packed;
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("this is not a save");
                int version = r.ReadInt32();
                if (version != Version) throw new InvalidDataException("version " + version);
                int length = r.ReadInt32();
                byte[] sum = r.ReadBytes(32);
                if (length != bytes.Length - 44) throw new InvalidDataException("a part is missing");
                packed = r.ReadBytes(length);
                if (!Sum(packed).AsSpan().SequenceEqual(sum)) throw new InvalidDataException("something in it was changed");
            }
            using (var r = new BinaryReader(new MemoryStream(StateArchive.Unpack(packed))))
            {
                Head head = JsonUtility.FromJson<Head>(r.ReadString());
                var save = new SaveGame
                {
                    StageId = head.StageId, StoryDone = head.StoryDone, Progress = head.Progress ?? new CampaignProgress(),
                    Run = new RunState { Gift = (GiftKind)head.Gift, Race = (Race)head.Race, Life = head.Life, HeroLevel = head.HeroLevel, HeroXp = head.HeroXp, MissionId = head.MissionId }
                };
                if (!head.InWar) return save;
                try
                {
                    var war = new BattleSnapshot { Now = SimSave.Read(Take(r)), EnemiesBeaten = head.EnemiesBeaten, UnitsLost = head.UnitsLost };
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        int number = r.ReadInt32();
                        war.Moments.Add(new BattleMoment { Number = number, Sim = SimSave.Read(Take(r)), Picture = Take(r) });
                    }
                    save.Battle = war;
                }
                catch (OldSaveException) { older = true; }
                // The sum was right, so the file is whole. A war that this game does not know is left out, and the progress stays.
                catch (Exception e) when (e is ArgumentException || e is IOException || e is InvalidDataException) { older = true; }
                return save;
            }
        }

        static byte[] Sum(byte[] bytes) { using (var sha = SHA256.Create()) return sha.ComputeHash(bytes); }
        static void Put(BinaryWriter w, byte[] bytes) { w.Write(bytes == null ? -1 : bytes.Length); if (bytes != null) w.Write(bytes); }
        static byte[] Take(BinaryReader r) { int n = r.ReadInt32(); return n < 0 ? null : r.ReadBytes(n); }
    }
}
