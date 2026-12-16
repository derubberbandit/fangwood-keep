using System;
using System.Collections.Generic;
using System.Globalization;
using Fangwood.Data;

namespace Fangwood.Save
{
    /// <summary>
    /// Plain serializable snapshot of the game. Content is referenced by GameDataAsset ids, never by asset reference,
    /// and scene objects by SaveableId ids. Bump <see cref="CurrentVersion"/> when the format changes and add a step
    /// to SaveSystem.Migrate.
    ///
    /// Version history:
    /// 1 - party, position/yaw, gold (skeleton).
    /// 2 - adds save time/label, camera pitch, active member, character attributes, monsters, world flags.
    /// 3 - adds character skills, skill points, known spells, quick spell, party effects, monster weaken.
    /// 4 - adds character backpacks (item id + grid cell; replaces the never-used inventoryItemIds) and
    ///     world pickups (loot piles and placed items with what is left in them).
    /// 5 - items become records (ItemSave: id, identified, broken, treasure level, rolled enchantments).
    ///     Equipment is a slot list (replaces weaponId/armorId/shieldId); pickups store items (replaces itemIds).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 5;

        public int version = CurrentVersion;
        /// <summary>UTC time the save was written, ISO 8601 ("o" format).</summary>
        public string savedAtUtc;
        /// <summary>Short human-readable description for a slot list.</summary>
        public string label;

        public string sceneName;
        public float partyX, partyY, partyZ, partyYaw;
        public float partyPitch;
        public int activeMemberIndex;
        public int gold;
        public List<CharacterSave> party = new List<CharacterSave>();

        /// <summary>Timed spell effects on the whole party (Stone Ward, Wisp Light).</summary>
        public List<PartyEffectSave> partyEffects = new List<PartyEffectSave>();

        /// <summary>Monsters of <see cref="sceneName"/>, keyed by SaveableId. Killed ones stay listed with dead = true.</summary>
        public List<MonsterSave> monsters = new List<MonsterSave>();

        /// <summary>Everything else that changes in the world (doors, chests, quest flags), keyed by stable id.</summary>
        public WorldState world = new WorldState();

        /// <summary>
        /// Pickups of <see cref="sceneName"/>: every pickup placed in the scene (empty = taken) and every loot pile
        /// dropped during play.
        /// </summary>
        public List<PickupSave> pickups = new List<PickupSave>();
    }

    /// <summary>One item as rolled: its definition id, condition and rolled enchantments.</summary>
    [Serializable]
    public class ItemSave
    {
        public string id;
        /// <summary>Missing in version 4 saves, so it defaults to true there.</summary>
        public bool identified = true;
        public bool broken;
        public int treasureLevel;
        public List<EnchantmentSave> enchantments = new List<EnchantmentSave>();
    }

    [Serializable]
    public class EnchantmentSave
    {
        public string id;
        public int magnitude;
    }

    [Serializable]
    public class InventoryItemSave : ItemSave
    {
        /// <summary>Top-left grid cell. -1 means "anywhere it fits".</summary>
        public int x = -1, y = -1;
    }

    [Serializable]
    public class EquippedItemSave : ItemSave
    {
        /// <summary>The EquipSlot name ("MainHand", "Ring2", ...).</summary>
        public string slot;
    }

    [Serializable]
    public class PickupSave
    {
        /// <summary>SaveableId of a pickup placed in the scene. Empty for a loot pile dropped during play.</summary>
        public string id;
        public float x, y, z;
        public int gold;
        /// <summary>What is left in it (version 5+).</summary>
        public List<ItemSave> items = new List<ItemSave>();
        /// <summary>Version 4 item ids. Read only by migration.</summary>
        public List<string> itemIds = new List<string>();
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
        /// <summary>Null/empty in version 1 saves: the class starting attributes are used.</summary>
        public CharacterAttributes attributes;
        /// <summary>Equipped items by slot (version 5+).</summary>
        public List<EquippedItemSave> equipment = new List<EquippedItemSave>();
        /// <summary>Version 1-4 equipment. Read only by migration.</summary>
        public string weaponId;
        public string armorId;
        public string shieldId;
        /// <summary>The backpack (version 4+).</summary>
        public List<InventoryItemSave> inventory = new List<InventoryItemSave>();
        /// <summary>Version 1-3 placeholder that nothing ever filled. Read only by migration.</summary>
        public List<string> inventoryItemIds = new List<string>();
        public List<string> knownSpellIds = new List<string>();
        /// <summary>Empty in saves from before skills: the class starting skills are used.</summary>
        public List<SkillSave> skills = new List<SkillSave>();
        public int skillPoints;
        public string quickSpellId;
    }

    [Serializable]
    public class SkillSave
    {
        public string id;
        public int rank;
    }

    [Serializable]
    public class PartyEffectSave
    {
        /// <summary>The spell that made the effect; its definition says what the effect does.</summary>
        public string spellId;
        public float remaining;
        public float magnitude;
    }

    [Serializable]
    public class MonsterSave
    {
        public string id;
        /// <summary>For sanity checks and future respawning; the scene object decides what the monster is.</summary>
        public string definitionId;
        public bool dead;
        public bool provoked;
        public int hitPoints;
        public float x, y, z, yaw;
        /// <summary>Seconds of Weaken left (0 = none) and its damage multiplier.</summary>
        public float weakenRemaining;
        public float weakenMultiplier = 1f;
    }

    /// <summary>
    /// Key/value store for world state. JsonUtility can't serialize dictionaries, so it is a list
    /// with lookups by key. Keys should be stable ids, e.g. "door.cellar_gate.open".
    /// </summary>
    [Serializable]
    public class WorldState
    {
        [Serializable]
        public class Entry
        {
            public string key;
            public string value;
        }

        public List<Entry> entries = new List<Entry>();

        public bool Has(string key) => Find(key) != null;

        public string GetString(string key, string fallback = null) => Find(key)?.value ?? fallback;

        public void SetString(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            var entry = Find(key);
            if (entry == null) entries.Add(new Entry { key = key, value = value });
            else entry.value = value;
        }

        public bool GetBool(string key, bool fallback = false) =>
            bool.TryParse(GetString(key), out var b) ? b : fallback;

        public void SetBool(string key, bool value) => SetString(key, value ? "true" : "false");

        public int GetInt(string key, int fallback = 0) =>
            int.TryParse(GetString(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : fallback;

        public void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));

        public void Remove(string key) => entries.RemoveAll(e => e.key == key);

        public void Clear() => entries.Clear();

        public WorldState Clone()
        {
            var copy = new WorldState();
            foreach (var e in entries) copy.entries.Add(new Entry { key = e.key, value = e.value });
            return copy;
        }

        private Entry Find(string key)
        {
            foreach (var e in entries)
                if (e.key == key) return e;
            return null;
        }
    }
}
