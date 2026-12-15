using System;
using System.Collections.Generic;

namespace Fangwood.Save
{
    /// <summary>
    /// Plain serializable snapshot of the game. Content is referenced by GameDataAsset ids, never by asset reference.
    /// Bump <see cref="CurrentVersion"/> when the format changes and handle old versions in SaveSystem.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string sceneName;
        public float partyX, partyY, partyZ, partyYaw;
        public int gold;
        public List<CharacterSave> party = new List<CharacterSave>();
    }

    [Serializable]
    public class CharacterSave
    {
        public string name;
        public string classId;
        public int level = 1;
        public int experience;
        public int hitPoints;
        public int spellPoints;
        public string weaponId;
        public string armorId;
        public string shieldId;
        public List<string> inventoryItemIds = new List<string>();
        public List<string> knownSpellIds = new List<string>();
    }
}
