using System.IO;
using UnityEngine;

namespace Fangwood.Save
{
    /// <summary>
    /// Reads and writes SaveData as JSON in Application.persistentDataPath.
    /// Gathering state from the scene (and applying it back) is a later Atom; this only handles files.
    /// </summary>
    public static class SaveSystem
    {
        public static string PathFor(string slot) =>
            Path.Combine(Application.persistentDataPath, $"save_{slot}.json");

        public static void Write(string slot, SaveData data)
        {
            data.version = SaveData.CurrentVersion;
            File.WriteAllText(PathFor(slot), JsonUtility.ToJson(data, true));
        }

        public static bool TryRead(string slot, out SaveData data)
        {
            data = null;
            var path = PathFor(slot);
            if (!File.Exists(path)) return false;
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return data != null;
        }

        public static bool Exists(string slot) => File.Exists(PathFor(slot));
        public static void Delete(string slot) { if (Exists(slot)) File.Delete(PathFor(slot)); }
    }
}
