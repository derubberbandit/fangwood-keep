using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fangwood.Save
{
    /// <summary>
    /// Reads and writes SaveData as JSON files (save_&lt;slot&gt;.json) in Application.persistentDataPath.
    /// File handling and version migration only; SaveManager gathers and applies scene state.
    /// </summary>
    public static class SaveSystem
    {
        public const string QuickSlot = "quick";

        private static string directoryOverride;

        /// <summary>Folder the saves live in. Tests point this at a temp folder; set null to restore.</summary>
        public static string Directory
        {
            get => directoryOverride ?? Application.persistentDataPath;
            set => directoryOverride = value;
        }

        public static string PathFor(string slot) => Path.Combine(Directory, $"save_{slot}.json");

        public static string ToJson(SaveData data)
        {
            data.version = SaveData.CurrentVersion;
            return JsonUtility.ToJson(data, true);
        }

        /// <summary>Parses and migrates. Null if the text is not a save or is from a newer game version.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"Save file is not valid JSON: {e.Message}");
                return null;
            }
            return Migrate(data) ? data : null;
        }

        /// <summary>Brings an older save up to CurrentVersion in place. False if it can't be read.</summary>
        public static bool Migrate(SaveData data)
        {
            if (data == null) return false;
            if (data.version < 1 || data.version > SaveData.CurrentVersion)
            {
                Debug.LogWarning($"Save version {data.version} is not supported (this build reads 1-{SaveData.CurrentVersion}).");
                return false;
            }

            // 1 -> 2: only new fields. Make sure none is null. Character attributes are left alone:
            // PartyMember.FromSave falls back to the class's starting attributes when they are missing.
            if (data.party == null) data.party = new List<CharacterSave>();
            if (data.partyEffects == null) data.partyEffects = new List<PartyEffectSave>();
            if (data.monsters == null) data.monsters = new List<MonsterSave>();
            if (data.world == null) data.world = new WorldState();
            if (data.world.entries == null) data.world.entries = new List<WorldState.Entry>();
            if (data.version < 2)
            {
                // JsonUtility fills a missing nested class with defaults (all 10s), which would wipe the
                // class's attributes. Version 1 never stored attributes, so drop them.
                foreach (var character in data.party)
                    if (character != null) character.attributes = null;
            }

            // 2 -> 3: only new fields. Empty skill/spell lists make PartyMember.FromSave use the class defaults.
            foreach (var character in data.party)
            {
                if (character == null) continue;
                if (character.skills == null) character.skills = new List<SkillSave>();
                if (character.knownSpellIds == null) character.knownSpellIds = new List<string>();
            }
            if (data.version < 3)
                foreach (var monster in data.monsters)
                    if (monster != null) { monster.weakenRemaining = 0f; monster.weakenMultiplier = 1f; }

            // 3 -> 4: backpacks and pickups. Any ids in the old inventoryItemIds list become backpack items placed
            // wherever they fit (x/y -1). A missing pickups list means pickups keep their scene state.
            if (data.pickups == null) data.pickups = new List<PickupSave>();
            foreach (var pickup in data.pickups)
                if (pickup != null && pickup.itemIds == null) pickup.itemIds = new List<string>();
            foreach (var character in data.party)
            {
                if (character == null) continue;
                if (character.inventory == null) character.inventory = new List<InventoryItemSave>();
                if (data.version < 4 && character.inventoryItemIds != null)
                    foreach (var id in character.inventoryItemIds)
                        if (!string.IsNullOrEmpty(id)) character.inventory.Add(new InventoryItemSave { id = id });
                character.inventoryItemIds = new List<string>();
            }

            // 4 -> 5: items become records. Old ids become identified, unbroken items with nothing rolled on them;
            // the three old equipment ids move into the matching slots.
            foreach (var pickup in data.pickups)
            {
                if (pickup == null) continue;
                if (pickup.items == null) pickup.items = new List<ItemSave>();
                if (data.version < 5)
                    foreach (var id in pickup.itemIds)
                        if (!string.IsNullOrEmpty(id)) pickup.items.Add(new ItemSave { id = id });
                pickup.itemIds = new List<string>();
            }
            foreach (var character in data.party)
            {
                if (character == null) continue;
                if (character.equipment == null) character.equipment = new List<EquippedItemSave>();
                if (data.version < 5)
                {
                    AddEquipped(character, character.weaponId, "MainHand");
                    AddEquipped(character, character.armorId, "Armor");
                    AddEquipped(character, character.shieldId, "OffHand");
                }
                character.weaponId = character.armorId = character.shieldId = null;
                foreach (var item in character.inventory)
                    if (item != null && item.enchantments == null) item.enchantments = new List<EnchantmentSave>();
            }

            data.version = SaveData.CurrentVersion;
            return true;
        }

        private static void AddEquipped(CharacterSave character, string id, string slot)
        {
            if (!string.IsNullOrEmpty(id)) character.equipment.Add(new EquippedItemSave { id = id, slot = slot });
        }

        public static void Write(string slot, SaveData data)
        {
            System.IO.Directory.CreateDirectory(Directory);
            string path = PathFor(slot);
            // Write a temp file first so a crash mid-write never destroys the previous save.
            string temp = path + ".tmp";
            File.WriteAllText(temp, ToJson(data));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public static bool TryRead(string slot, out SaveData data)
        {
            data = null;
            var path = PathFor(slot);
            if (!File.Exists(path)) return false;
            try { data = FromJson(File.ReadAllText(path)); }
            catch (IOException e)
            {
                Debug.LogWarning($"Could not read {path}: {e.Message}");
                return false;
            }
            return data != null;
        }

        public static bool Exists(string slot) => File.Exists(PathFor(slot));
        public static void Delete(string slot) { if (Exists(slot)) File.Delete(PathFor(slot)); }
    }
}
