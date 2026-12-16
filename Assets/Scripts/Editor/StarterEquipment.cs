using System.Collections.Generic;
using Fangwood.Data;
using UnityEditor;

namespace Fangwood.Editor
{
    /// <summary>
    /// Tiered base items and the enchantment catalogue for Build Test Room (docs/EQUIPMENT_TIERS.md).
    /// Like the other starter content, existing assets are never overwritten: new fields on older assets are only
    /// filled in while they still have their defaults (base tier 0).
    /// </summary>
    internal static class StarterEquipment
    {
        private const string ItemRoot = "Assets/Data/Items/Tiers";
        private const string EnchantRoot = "Assets/Data/Enchantments";

        private static Dictionary<string, SkillDefinition> skills;

        public static void Create(Dictionary<string, SkillDefinition> skillsByName, Dictionary<string, ItemDefinition> existing)
        {
            skills = skillsByName;
            var enchantments = CreateEnchantments();
            UpgradeExisting(existing, enchantments);
            CreateWeapons();
            CreateArmor();
            CreateAccessories();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- existing starter items

        private static void UpgradeExisting(Dictionary<string, ItemDefinition> items, Dictionary<string, EnchantmentDefinition> enchantments)
        {
            void Tier(string name, int tier, bool twoHanded = false, bool offHand = false, int sp = 0)
            {
                if (!items.TryGetValue(name, out var item) || item == null || item.baseTier != 0) return;
                item.baseTier = tier;
                item.twoHanded = twoHanded;
                item.offHandAllowed = offHand;
                if (sp > 0) item.spellPointBonus = sp;
                EditorUtility.SetDirty(item);
            }
            Tier("Longsword", 2, offHand: true);
            Tier("Dagger", 2, offHand: true);
            Tier("Mace", 2);
            Tier("Staff", 1, twoHanded: true);
            Tier("Leather Armor", 2);
            Tier("Chain Mail", 2);
            Tier("Plate Armor", 2);
            Tier("Robes", 1);
            Tier("Round Shield", 1);
            Tier("Ashwood Buckler", 1);
            Tier("Kite Shield", 2);
            Tier("Brackenhide Jerkin", 3);
            Tier("Redroot Tonic", 1);
            Tier("Mossglass Draught", 2);

            // The Gravewarden Blade stays a named find (tier 0, never random) and now carries a fixed enchantment.
            if (items.TryGetValue("Gravewarden Blade", out var blade) && blade != null &&
                (blade.fixedEnchantments == null || blade.fixedEnchantments.Count == 0) &&
                enchantments.TryGetValue("Gravebane", out var gravebane))
            {
                blade.fixedEnchantments = new List<EnchantmentRoll> { new EnchantmentRoll(gravebane, 1) };
                blade.offHandAllowed = true;
                EditorUtility.SetDirty(blade);
            }
        }

        /// <summary>A tiered base item created by <see cref="Create"/>, by name (null if missing).</summary>
        public static ItemDefinition Find(string name) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemRoot}/{name}.asset");

        // ---------------------------------------------------------------- new base items

        private static ItemDefinition Make(string name, ItemType type, string skill, int tier, int value, int w, int h,
            System.Action<ItemDefinition> setup, string description = null)
        {
            return TestRoomBuilder.LoadOrCreate<ItemDefinition>($"{ItemRoot}/{name}.asset", name, i =>
            {
                i.type = type;
                i.skill = skill != null && skills.TryGetValue(skill, out var s) ? s : null;
                i.baseTier = tier;
                i.value = value;
                i.width = w;
                i.height = h;
                setup?.Invoke(i);
            }, description);
        }

        private static void Weapon(string name, string skill, int tier, int dice, int sides, int bonus, int value, float recovery,
            int w, int h, bool twoHanded = false, bool offHand = false, bool ranged = false, int sp = 0) =>
            Make(name, ItemType.Weapon, skill, tier, value, w, h, i =>
            {
                i.damageDiceCount = dice;
                i.damageDiceSides = sides;
                i.damageBonus = bonus;
                i.recoveryMultiplier = recovery;
                i.twoHanded = twoHanded;
                i.offHandAllowed = offHand;
                i.isRanged = ranged;
                i.spellPointBonus = sp;
            });

        private static void Wearable(string name, ItemType type, string skill, int tier, int ac, int value, int w, int h, int sp = 0) =>
            Make(name, type, skill, tier, value, w, h, i =>
            {
                i.armorClass = ac;
                i.spellPointBonus = sp;
            });

        private static void CreateWeapons()
        {
            // One-handed (tier 2 of sword, dagger and mace are the existing starter items).
            Weapon("Iron Shortsword", "Sword", 1, 1, 5, 1, 40, 1.0f, 1, 3, offHand: true);
            Weapon("Fenreach Broadsword", "Sword", 3, 2, 4, 3, 220, 1.0f, 1, 4, offHand: true);
            Weapon("Thornwarden Blade", "Sword", 4, 2, 5, 4, 600, 1.0f, 1, 4, offHand: true);
            Weapon("Duskmere Sabre", "Sword", 5, 2, 5, 6, 1500, 1.0f, 1, 4, offHand: true);

            Weapon("Skinning Knife", "Dagger", 1, 1, 3, 1, 15, 0.8f, 1, 2, offHand: true);
            Weapon("Fenwright Dirk", "Dagger", 3, 1, 5, 2, 150, 0.8f, 1, 2, offHand: true);
            Weapon("Wasp Stiletto", "Dagger", 4, 1, 6, 3, 450, 0.8f, 1, 2, offHand: true);
            Weapon("Nightglass Kris", "Dagger", 5, 2, 4, 4, 1200, 0.8f, 1, 2, offHand: true);

            Weapon("Hatchet", "Axe", 1, 1, 6, 0, 30, 1.05f, 1, 3);
            Weapon("Bearded Axe", "Axe", 2, 1, 8, 1, 90, 1.05f, 1, 3);
            Weapon("Felling Axe", "Axe", 3, 2, 5, 2, 250, 1.05f, 1, 3);
            Weapon("Reaver's Axe", "Axe", 4, 2, 6, 3, 650, 1.05f, 1, 3);
            Weapon("Stormcleaver", "Axe", 5, 2, 6, 5, 1600, 1.05f, 1, 3);

            Weapon("Hunting Spear", "Spear", 1, 1, 5, 1, 30, 1.0f, 1, 5);
            Weapon("Boar Spear", "Spear", 2, 1, 6, 2, 85, 1.0f, 1, 5);
            Weapon("Ashshaft Partisan", "Spear", 3, 2, 4, 3, 230, 1.0f, 1, 5);
            Weapon("Wolfsting Spear", "Spear", 4, 2, 5, 4, 620, 1.0f, 1, 5);
            Weapon("Starpoint Spear", "Spear", 5, 2, 6, 5, 1550, 1.0f, 1, 5);

            Weapon("Cudgel", "Mace", 1, 1, 4, 1, 20, 1.1f, 1, 3);
            Weapon("Flanged Mace", "Mace", 3, 2, 3, 3, 210, 1.1f, 1, 3);
            Weapon("Warhammer", "Mace", 4, 2, 4, 4, 580, 1.1f, 1, 3);
            Weapon("Dawnbell Mace", "Mace", 5, 2, 5, 5, 1450, 1.1f, 1, 3);

            // Two-handed families: their own weapons, more damage, slower, no shield.
            Weapon("Quarterstaff", "Staff", 2, 1, 4, 1, 60, 1.1f, 1, 4, twoHanded: true, sp: 2);
            Weapon("Ironshod Staff", "Staff", 3, 1, 6, 2, 200, 1.1f, 1, 4, twoHanded: true, sp: 4);
            Weapon("Runewood Staff", "Staff", 4, 2, 4, 2, 550, 1.1f, 1, 4, twoHanded: true, sp: 7);
            Weapon("Stormheart Staff", "Staff", 5, 2, 5, 3, 1400, 1.1f, 1, 4, twoHanded: true, sp: 10);

            Weapon("Woodsman's Greatsword", "Sword", 1, 2, 4, 2, 60, 1.25f, 2, 5, twoHanded: true);
            Weapon("Barrowblade", "Sword", 2, 2, 5, 3, 130, 1.25f, 2, 5, twoHanded: true);
            Weapon("Oathless Greatsword", "Sword", 3, 2, 6, 5, 340, 1.25f, 2, 5, twoHanded: true);
            Weapon("Thornwarden Greatblade", "Sword", 4, 3, 5, 6, 900, 1.25f, 2, 5, twoHanded: true);
            Weapon("Sunwrought Greatblade", "Sword", 5, 3, 6, 8, 2200, 1.25f, 2, 5, twoHanded: true);

            Weapon("Woodcutter's Greataxe", "Axe", 1, 2, 4, 2, 55, 1.3f, 2, 4, twoHanded: true);
            Weapon("Bearded Greataxe", "Axe", 2, 2, 5, 3, 120, 1.3f, 2, 4, twoHanded: true);
            Weapon("Headsman's Axe", "Axe", 3, 2, 6, 5, 330, 1.3f, 2, 4, twoHanded: true);
            Weapon("Wyrmsplitter", "Axe", 4, 3, 5, 6, 880, 1.3f, 2, 4, twoHanded: true);
            Weapon("Thunderbite Greataxe", "Axe", 5, 3, 6, 8, 2100, 1.3f, 2, 4, twoHanded: true);

            Weapon("Bill Hook", "Spear", 1, 2, 4, 2, 50, 1.25f, 2, 5, twoHanded: true);
            Weapon("Woodland Glaive", "Spear", 2, 2, 5, 3, 120, 1.25f, 2, 5, twoHanded: true);
            Weapon("Fenwatch Halberd", "Spear", 3, 2, 6, 5, 320, 1.25f, 2, 5, twoHanded: true);
            Weapon("Glaivehook", "Spear", 4, 3, 5, 6, 860, 1.25f, 2, 5, twoHanded: true);
            Weapon("Skyreach Halberd", "Spear", 5, 3, 6, 8, 2050, 1.25f, 2, 5, twoHanded: true);

            Weapon("Stonebreaker Sledge", "Mace", 1, 2, 4, 2, 45, 1.35f, 2, 4, twoHanded: true);
            Weapon("Iron Maul", "Mace", 2, 2, 5, 3, 110, 1.35f, 2, 4, twoHanded: true);
            Weapon("Cragmaul", "Mace", 3, 2, 6, 5, 310, 1.35f, 2, 4, twoHanded: true);
            Weapon("Gravebell Maul", "Mace", 4, 3, 5, 6, 840, 1.35f, 2, 4, twoHanded: true);
            Weapon("Earthshaker Maul", "Mace", 5, 3, 6, 8, 2000, 1.35f, 2, 4, twoHanded: true);

            // Ranged slot: shot whenever the target is out of melee reach. Crossbows use the Bow skill: slower, harder hitting.
            Weapon("Shortbow", "Bow", 1, 1, 5, 0, 40, 1.2f, 1, 4, ranged: true);
            Weapon("Hunting Bow", "Bow", 2, 1, 6, 1, 100, 1.2f, 1, 4, ranged: true);
            Weapon("Longbow", "Bow", 3, 1, 8, 2, 260, 1.2f, 1, 5, ranged: true);
            Weapon("Hornbow", "Bow", 4, 2, 5, 2, 700, 1.2f, 1, 4, ranged: true);
            Weapon("Galeheart Warbow", "Bow", 5, 2, 6, 4, 1700, 1.2f, 1, 5, ranged: true);
            Weapon("Light Crossbow", "Bow", 1, 1, 6, 1, 50, 1.4f, 2, 3, ranged: true);
            Weapon("Hunter's Crossbow", "Bow", 2, 1, 8, 2, 130, 1.4f, 2, 3, ranged: true);
            Weapon("Heavy Crossbow", "Bow", 3, 2, 5, 3, 320, 1.4f, 2, 3, ranged: true);
            Weapon("Windlass Arbalest", "Bow", 4, 2, 6, 5, 850, 1.4f, 2, 4, ranged: true);
            Weapon("Thornhollow Arbalest", "Bow", 5, 3, 5, 6, 2000, 1.4f, 2, 4, ranged: true);
            Weapon("Wheellock Dragoon", "Firearms", 4, 2, 6, 2, 1500, 1.3f, 1, 3, ranged: true);
            Weapon("Thunder-Musket", "Firearms", 5, 3, 6, 4, 3500, 1.6f, 1, 5, ranged: true);
        }

        private static void CreateArmor()
        {
            Wearable("Padded Jack", ItemType.Armor, "Leather", 1, 3, 30, 2, 3);
            Wearable("Drakescale Coat", ItemType.Armor, "Leather", 4, 10, 550, 2, 3);
            Wearable("Nightwing Leathers", ItemType.Armor, "Leather", 5, 13, 1300, 2, 3);

            Wearable("Ringmail Shirt", ItemType.Armor, "Chain", 1, 6, 70, 3, 3);
            Wearable("Double Hauberk", ItemType.Armor, "Chain", 3, 11, 380, 3, 3);
            Wearable("Riverscale Hauberk", ItemType.Armor, "Chain", 4, 14, 900, 3, 3);
            Wearable("Moonlink Mail", ItemType.Armor, "Chain", 5, 17, 2200, 3, 3);

            Wearable("Breastplate and Tassets", ItemType.Armor, "Plate", 1, 9, 150, 3, 4);
            Wearable("Fieldplate", ItemType.Armor, "Plate", 3, 16, 700, 3, 4);
            Wearable("Bastion Plate", ItemType.Armor, "Plate", 4, 20, 1600, 3, 4);
            Wearable("Dawnforged Plate", ItemType.Armor, "Plate", 5, 24, 3800, 3, 4);

            Wearable("Scholar's Robe", ItemType.Armor, null, 2, 2, 80, 2, 3, sp: 3);
            Wearable("Warded Vestment", ItemType.Armor, null, 3, 3, 300, 2, 3, sp: 6);

            Wearable("Ironbound Heater", ItemType.Shield, "Shield", 3, 8, 240, 2, 3);
            Wearable("Wolfsong Shield", ItemType.Shield, "Shield", 4, 11, 600, 2, 3);
            Wearable("Lanternward Shield", ItemType.Shield, "Shield", 5, 14, 1500, 2, 3);
        }

        private static void CreateAccessories()
        {
            Wearable("Leather Cap", ItemType.Helm, null, 1, 1, 15, 2, 2);
            Wearable("Iron Skullcap", ItemType.Helm, null, 2, 2, 50, 2, 2);
            Wearable("Nasal Helm", ItemType.Helm, null, 3, 3, 140, 2, 2);
            Wearable("Barbute", ItemType.Helm, null, 4, 5, 400, 2, 2);
            Wearable("Crowned Greathelm", ItemType.Helm, null, 5, 6, 1000, 2, 2);

            Wearable("Soft Boots", ItemType.Boots, null, 1, 1, 15, 2, 2);
            Wearable("Riding Boots", ItemType.Boots, null, 2, 2, 45, 2, 2);
            Wearable("Greaved Boots", ItemType.Boots, null, 3, 3, 130, 2, 2);
            Wearable("Ironclad Sabatons", ItemType.Boots, null, 4, 4, 380, 2, 2);
            Wearable("Stridewarden Boots", ItemType.Boots, null, 5, 5, 950, 2, 2);

            Wearable("Wool Mantle", ItemType.Cloak, null, 1, 1, 15, 2, 3);
            Wearable("Oilskin Cloak", ItemType.Cloak, null, 2, 2, 45, 2, 3);
            Wearable("Fenwalker Cloak", ItemType.Cloak, null, 3, 2, 130, 2, 3);
            Wearable("Ravenfeather Cloak", ItemType.Cloak, null, 4, 3, 380, 2, 3);
            Wearable("Starlit Mantle", ItemType.Cloak, null, 5, 4, 950, 2, 3);

            Wearable("Work Gloves", ItemType.Gloves, null, 1, 1, 15, 2, 2);
            Wearable("Studded Gloves", ItemType.Gloves, null, 2, 2, 45, 2, 2);
            Wearable("Mailed Mitts", ItemType.Gloves, null, 3, 3, 130, 2, 2);
            Wearable("Plated Gauntlets", ItemType.Gloves, null, 4, 4, 380, 2, 2);
            Wearable("Emberforged Gauntlets", ItemType.Gloves, null, 5, 5, 950, 2, 2);

            // Rings and amulets have no stats of their own: they always roll an enchantment.
            Wearable("Copper Band", ItemType.Ring, null, 1, 0, 10, 1, 1);
            Wearable("Silver Ring", ItemType.Ring, null, 2, 0, 30, 1, 1);
            Wearable("Gold Signet", ItemType.Ring, null, 3, 0, 80, 1, 1);
            Wearable("Moonstone Ring", ItemType.Ring, null, 4, 0, 200, 1, 1);
            Wearable("Starsilver Ring", ItemType.Ring, null, 5, 0, 500, 1, 1);

            Wearable("Bone Charm", ItemType.Amulet, null, 1, 0, 15, 1, 1);
            Wearable("Copper Torc", ItemType.Amulet, null, 2, 0, 40, 1, 1);
            Wearable("Silver Locket", ItemType.Amulet, null, 3, 0, 100, 1, 1);
            Wearable("Jade Pendant", ItemType.Amulet, null, 4, 0, 250, 1, 1);
            Wearable("Starsilver Amulet", ItemType.Amulet, null, 5, 0, 600, 1, 1);
        }

        // ---------------------------------------------------------------- enchantments

        private static Dictionary<string, EnchantmentDefinition> CreateEnchantments()
        {
            var all = new Dictionary<string, EnchantmentDefinition>();

            void Standard(string name, string affix, EnchantEffect effect, EnchantTarget on, float scale, int price,
                System.Action<EnchantmentDefinition> extra = null, int minLevel = 1, int weight = 10) =>
                all[name] = TestRoomBuilder.LoadOrCreate<EnchantmentDefinition>($"{EnchantRoot}/{name}.asset", name, e =>
                {
                    e.kind = EnchantmentKind.Standard;
                    e.affix = affix;
                    e.effect = effect;
                    e.allowedOn = on;
                    e.scale = scale;
                    e.pricePerPoint = price;
                    e.minTreasureLevel = minLevel;
                    e.weight = weight;
                    extra?.Invoke(e);
                });

            void Special(string name, EnchantEffect effect, EnchantTarget on, int minLevel, int[] bands, float priceMultiplier,
                System.Action<EnchantmentDefinition> extra = null, int weight = 10) =>
                all[name] = TestRoomBuilder.LoadOrCreate<EnchantmentDefinition>($"{EnchantRoot}/{name}.asset", name, e =>
                {
                    e.kind = EnchantmentKind.Special;
                    e.affix = name;
                    e.effect = effect;
                    e.allowedOn = on;
                    e.minTreasureLevel = minLevel;
                    e.bandValues = bands;
                    e.priceMultiplier = priceMultiplier;
                    e.weight = weight;
                    extra?.Invoke(e);
                });

            const EnchantTarget worn = EnchantTarget.Wearables | EnchantTarget.Jewelry;
            // Weapon specials roll on bows, crossbows and firearms too; on those they count for shots.
            const EnchantTarget melee = EnchantTarget.Weapons;

            // Standard: suffixes.
            Standard("Oakheart", "of the Oakheart", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Might);
            Standard("Lamplight", "of Lamplight", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Intellect);
            Standard("Hearthsong", "of the Hearthsong", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Personality);
            Standard("Deeproot", "of Deeproot", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Endurance);
            Standard("Falconsight", "of Falconsight", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Accuracy);
            Standard("Quickwater", "of Quickwater", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Speed);
            Standard("Fair Wind", "of the Fair Wind", EnchantEffect.Attribute, EnchantTarget.Any, 1f, 25, e => e.attribute = AttributeKind.Luck);
            Standard("Hale Blood", "of Hale Blood", EnchantEffect.MaxHitPoints, worn, 1.5f, 15);
            Standard("Wellspring", "of the Wellspring", EnchantEffect.MaxSpellPoints, worn, 1.5f, 15);
            Standard("Ironbark", "of Ironbark", EnchantEffect.ArmorClass, worn, 0.5f, 50);
            Standard("Emberward", "of Emberward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Fire);
            Standard("Frostward", "of Frostward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Cold);
            Standard("Stormward", "of Stormward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Storm);
            Standard("Venomward", "of Venomward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Poison);
            Standard("Mindward", "of Mindward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Mind);
            Standard("Graveward", "of Graveward", EnchantEffect.Resistance, worn, 1f, 15, e => e.damageType = DamageType.Shadow);

            void SkillRanks(string name, string affix, string skill) =>
                Standard(name, affix, EnchantEffect.SkillRanks, EnchantTarget.Jewelry, 0.25f, 150,
                    e => e.skill = skills.TryGetValue(skill, out var s) ? s : null, weight: 4);
            SkillRanks("Assayer", "of the Assayer", "Appraisal");
            SkillRanks("Tinker", "of the Tinker", "Repair");
            SkillRanks("Haggler", "of the Haggler", "Trading");
            SkillRanks("Keen Eyes", "of Keen Eyes", "Perception");
            SkillRanks("Nimble Fingers", "of Nimble Fingers", "Trapcraft");
            SkillRanks("Drillyard", "of the Drillyard", "Arms Training");
            SkillRanks("Stillwater", "of Stillwater", "Meditation");
            SkillRanks("Scribe", "of the Scribe", "Scholarship");
            Standard("Wildwood", "of the Wildwood", EnchantEffect.AllAttributes, EnchantTarget.Jewelry, 1f / 3f, 200, minLevel: 5, weight: 3);

            // Special: prefixes.
            Special("Emberbrand", EnchantEffect.ElementalDamage, melee, 3, new[] { 1, 2, 3 }, 2f, e => { e.damageType = DamageType.Fire; e.diceSides = 6; });
            Special("Rimebrand", EnchantEffect.ElementalDamage, melee, 3, new[] { 1, 2, 3 }, 2f, e => { e.damageType = DamageType.Cold; e.diceSides = 6; });
            Special("Stormbrand", EnchantEffect.ElementalDamage, melee, 4, new[] { 1, 2, 3 }, 2.2f, e => { e.damageType = DamageType.Storm; e.diceSides = 8; });
            Special("Venomed", EnchantEffect.ElementalDamage, melee, 3, new[] { 1, 2, 3 }, 1.8f, e => { e.damageType = DamageType.Poison; e.diceSides = 4; });
            Special("Keen-edged", EnchantEffect.FlatDamage, melee, 3, new[] { 3, 5, 8 }, 1.8f);
            Special("Truestriking", EnchantEffect.AttackRating, EnchantTarget.Weapons | EnchantTarget.Gloves, 3, new[] { 5, 8, 12 }, 1.7f);
            Special("Wasp-quick", EnchantEffect.FasterRecovery, melee, 4, new[] { 15, 20, 25 }, 2.5f);
            Special("Hindering", EnchantEffect.TargetDelay, melee, 4, new[] { 3, 5, 8 }, 2.2f);
            Special("Leechfang", EnchantEffect.LifeSteal, melee, 5, new[] { 10, 15, 20 }, 3f);
            Special("Manathirsting", EnchantEffect.SpellPointsOnHit, melee, 4, new[] { 1, 2, 3 }, 2f);
            Special("Gravebane", EnchantEffect.Bane, melee, 3, new[] { 1, 1, 1 }, 1.8f, e => e.monsterFamily = MonsterFamily.Undead);
            Special("Brutebane", EnchantEffect.Bane, melee, 3, new[] { 1, 1, 1 }, 1.8f, e => e.monsterFamily = MonsterFamily.Beast);
            Special("Wyrmbane", EnchantEffect.Bane, melee, 4, new[] { 1, 1, 1 }, 1.8f, e => e.monsterFamily = MonsterFamily.Dragon);
            Special("Fiendbane", EnchantEffect.Bane, melee, 4, new[] { 1, 1, 1 }, 1.8f, e => e.monsterFamily = MonsterFamily.Demon);
            Special("Giantbane", EnchantEffect.Bane, melee, 4, new[] { 1, 1, 1 }, 1.8f, e => e.monsterFamily = MonsterFamily.Giant);
            Special("Mossmending", EnchantEffect.RegenHitPoints, EnchantTarget.BodyArmor | EnchantTarget.Jewelry, 4, new[] { 1, 2, 3 }, 2.5f);
            Special("Welling", EnchantEffect.RegenSpellPoints, EnchantTarget.Jewelry, 4, new[] { 1, 2, 3 }, 2.5f);
            Special("Watchful", EnchantEffect.FasterReaction, EnchantTarget.Helm | EnchantTarget.Amulet, 4, new[] { 15, 20, 30 }, 2f);
            Special("Brambleback", EnchantEffect.Thorns, EnchantTarget.BodyArmor | EnchantTarget.Shield, 4, new[] { 1, 2, 3 }, 2f, e => e.diceSides = 4);
            Special("Warding", EnchantEffect.AllResistances, EnchantTarget.Shield | EnchantTarget.Cloak | EnchantTarget.Amulet, 4, new[] { 5, 10, 15 }, 2f);
            Special("Steadfast", EnchantEffect.Unbreakable, EnchantTarget.Weapons | EnchantTarget.Wearables, 3, new[] { 1, 1, 1 }, 1.5f);
            Special("Learned", EnchantEffect.ExperiencePercent, EnchantTarget.Jewelry, 5, new[] { 5, 8, 12 }, 2.5f);

            // Assets made before ranged attacks allowed weapon specials on melee weapons only. Widen those still at
            // that old default (anything hand-tuned is left alone).
            foreach (var name in new[] { "Emberbrand", "Rimebrand", "Stormbrand", "Venomed", "Keen-edged", "Wasp-quick", "Hindering",
                         "Leechfang", "Manathirsting", "Gravebane", "Brutebane", "Wyrmbane", "Fiendbane", "Giantbane" })
            {
                if (!all.TryGetValue(name, out var e) || e == null || e.allowedOn != EnchantTarget.MeleeWeapon) continue;
                e.allowedOn = EnchantTarget.Weapons;
                EditorUtility.SetDirty(e);
            }

            AssetDatabase.SaveAssets();
            return all;
        }
    }
}
