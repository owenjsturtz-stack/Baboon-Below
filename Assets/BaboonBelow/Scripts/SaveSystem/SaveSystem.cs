using System;
using UnityEngine;

namespace BB
{
    /// <summary>Reads and writes the save file, and keeps a backup of it.</summary>
    public static class SaveSystem
    {
        public static SaveData Data = new SaveData();
        static string SaveDirectory => string.IsNullOrEmpty(overrideDir) ? Application.persistentDataPath : overrideDir;
        public static string Folder => SaveDirectory;

        public static string overrideDir;
        static float dirtyAt = -1;
        static string Path => System.IO.Path.Combine(SaveDirectory, "baboon_save.json");

        public static void Load()
        {
            Data = null;
            foreach (var part in new[] { Path, Path + ".bak" })
            {
                try
                {
                    if (System.IO.File.Exists(part))
                    {
                        Data = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(part));
                        if (Data != null)
                            break;
                    }
                }
                catch (Exception error)
                {
                    Debug.LogWarning("Save file problem: " + error.Message);
                }
            }

            if (Data == null)
                Data = new SaveData();
            if (Data.up == null || Data.up.Length < 12)
                Array.Resize(ref Data.up, 12);
            if (Data.kindKills == null || Data.kindKills.Length < 24)
                Array.Resize(ref Data.kindKills, 24);
            if (Data.worn == null || Data.worn.Length < 4)
                Array.Resize(ref Data.worn, 4);
            Data.level = Mathf.Max(1, Data.level);
            Data.realms |= 1;
            if (Data.friends == null)
                Data.friends = new FriendData();
            if (string.IsNullOrEmpty(Data.uid))
            {
                Data.uid = Guid.NewGuid().ToString("N").Substring(0, 12);
                Dirty();
            }

            // people who played the first version: arms only from now on, and no free levels lost
            if (Data.version < 2)
            {
                Data.version = 2;
                if (Data.bestFloor >= 3)
                    Data.realms |= 2;
                if (Data.bestFloor >= 5)
                    Data.realms |= 4;
                Dirty();
            }

            if (Data.run == null)
                Data.run = new SavedRun();
            if (Data.weapons.Count == 0)
            {
                Data.weapons.Add(0);
                Data.weapons.Add(1);
            }
        }

        public static void Dirty()
        {
            if (dirtyAt < 0)
                dirtyAt = UnityEngine.Time.unscaledTime + 1.5f;
        }

        public static void Tick()
        {
            if (dirtyAt >= 0 && UnityEngine.Time.unscaledTime > dirtyAt)
                Write();
        }

        public static void Write()
        {
            dirtyAt = -1;
            try
            {
                System.IO.Directory.CreateDirectory(SaveDirectory);
                string json = JsonUtility.ToJson(Data, true);
                string tmp = Path + ".tmp";
                System.IO.File.WriteAllText(tmp, json);
                if (System.IO.File.Exists(Path))
                    System.IO.File.Copy(Path, Path + ".bak", true);
                System.IO.File.Copy(tmp, Path, true);
                System.IO.File.Delete(tmp);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not save: " + error.Message);
            }
        }
    }
}
