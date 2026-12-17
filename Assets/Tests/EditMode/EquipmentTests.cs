using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Party;
using Fangwood.Save;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    /// <summary>Tiers, slots, enchantments, identify/break/repair rules, random loot and save v5.</summary>
    public class EquipmentTests
    {
        private readonly List<Object> created = new List<Object>();
        private SkillDefinition swordSkill, daggerSkill, shieldSkill, appraisal;
        private ItemDefinition sword, dagger, greatsword, shield, ring, helm, potion;
        private EnchantmentDefinition oakheart, ironbark, emberbrand, gravebane, appraiserRanks;
        private CharacterClassDefinition fighter;
        private GameDatabase database;

        private T Make<T>(string id = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            if (id != null && asset is GameDataAsset data)
                typeof(GameDataAsset).GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(data, id);
            return asset;
        }

        private ItemDefinition Item(string id, ItemType type, int tier, SkillDefinition skill = null, int w = 1, int h = 1)
        {
            var item = Make<ItemDefinition>(id);
            item.name = id;
            item.type = type;
            item.baseTier = tier;
            item.skill = skill;
            item.width = w;
            item.height = h;
            return item;
        }

        private EnchantmentDefinition Enchantment(string id, EnchantmentKind kind, EnchantEffect effect, EnchantTarget on, string affix)
        {
            var e = Make<EnchantmentDefinition>(id);
            e.kind = kind;
            e.effect = effect;
            e.allowedOn = on;
            e.affix = affix;
            e.minTreasureLevel = 1;
            return e;
        }

        [SetUp]
        public void SetUp()
        {
            swordSkill = Make<SkillDefinition>("skill.sword");
            swordSkill.name = "Sword";
            daggerSkill = Make<SkillDefinition>("skill.dagger");
            shieldSkill = Make<SkillDefinition>("skill.shield");
            appraisal = Make<SkillDefinition>("skill.appraisal");

            sword = Item("item.sword", ItemType.Weapon, 2, swordSkill, 1, 4);
            sword.damageDiceCount = 1; sword.damageDiceSides = 6; sword.damageBonus = 2;
            dagger = Item("item.dagger", ItemType.Weapon, 2, daggerSkill, 1, 2);
            dagger.damageDiceCount = 1; dagger.damageDiceSides = 4; dagger.offHandAllowed = true; dagger.recoveryMultiplier = 0.8f;
            greatsword = Item("item.greatsword", ItemType.Weapon, 3, swordSkill, 2, 5);
            greatsword.damageDiceCount = 2; greatsword.damageDiceSides = 6; greatsword.twoHanded = true; greatsword.recoveryMultiplier = 1.25f;
            shield = Item("item.shield", ItemType.Shield, 1, shieldSkill, 2, 2);
            shield.armorClass = 4;
            ring = Item("item.ring", ItemType.Ring, 1);
            helm = Item("item.helm", ItemType.Helm, 1, null, 2, 2);
            helm.armorClass = 2;
            potion = Item("item.tonic", ItemType.Potion, 1);
            potion.restoreHitPoints = 10;

            oakheart = Enchantment("ench.oakheart", EnchantmentKind.Standard, EnchantEffect.Attribute, EnchantTarget.Any, "of the Oakheart");
            oakheart.attribute = AttributeKind.Might;
            ironbark = Enchantment("ench.ironbark", EnchantmentKind.Standard, EnchantEffect.ArmorClass, EnchantTarget.Wearables | EnchantTarget.Jewelry, "of Ironbark");
            ironbark.scale = 0.5f;
            ironbark.pricePerPoint = 50;
            emberbrand = Enchantment("ench.emberbrand", EnchantmentKind.Special, EnchantEffect.ElementalDamage, EnchantTarget.MeleeWeapon, "Emberbrand");
            emberbrand.damageType = DamageType.Fire;
            emberbrand.diceSides = 6;
            emberbrand.priceMultiplier = 2f;
            emberbrand.minTreasureLevel = 3;
            gravebane = Enchantment("ench.gravebane", EnchantmentKind.Special, EnchantEffect.Bane, EnchantTarget.MeleeWeapon, "Gravebane");
            gravebane.monsterFamily = MonsterFamily.Undead;
            gravebane.minTreasureLevel = 3;
            appraiserRanks = Enchantment("ench.assayer", EnchantmentKind.Standard, EnchantEffect.SkillRanks, EnchantTarget.Jewelry, "of the Assayer");
            appraiserRanks.skill = appraisal;

            fighter = Make<CharacterClassDefinition>("class.fighter");
            fighter.baseHitPoints = 20;
            fighter.baseRecovery = 1f;
            fighter.startingAttributes = new CharacterAttributes();
            fighter.startingWeapon = sword;
            fighter.skills = new List<ClassSkillAccess>
            {
                new ClassSkillAccess { skill = swordSkill, maxMastery = SkillMastery.Master, startingRank = 1 },
                new ClassSkillAccess { skill = daggerSkill, maxMastery = SkillMastery.Master, startingRank = 1 },
                new ClassSkillAccess { skill = shieldSkill, maxMastery = SkillMastery.Master, startingRank = 1 },
                new ClassSkillAccess { skill = appraisal, maxMastery = SkillMastery.Expert, startingRank = 1 },
            };

            database = Make<GameDatabase>();
            database.classes.Add(fighter);
            database.items.AddRange(new[] { sword, dagger, greatsword, shield, ring, helm, potion });
            database.enchantments.AddRange(new[] { oakheart, ironbark, emberbrand, gravebane, appraiserRanks });
        }

        [Test]
        public void UniqueTreasureRespectsCategoryLevelAndSavedClaims()
        {
            helm.uniqueKind = UniqueKind.Artifact;
            helm.randomUnique = true;
            helm.value = 3000;
            var world = new WorldState();
            ItemInstance Roll(int level, LootCategory category) =>
                LootRules.RollRandomItem(new FixedRandom(0), database, level, category, world);
            Assert.AreNotSame(helm, Roll(4, LootCategory.Armor)?.Definition);
            Assert.AreNotSame(helm, Roll(6, LootCategory.Weapon)?.Definition);
            var first = Roll(5, LootCategory.Armor);
            Assert.AreSame(helm, first.Definition);
            Assert.IsFalse(first.Identified);
            Assert.IsFalse(ItemRules.CanBreak(first));
            Assert.AreEqual(8, ItemRules.ItemLevel(first));
            Assert.AreEqual(0, TradeRules.BuyPrice(first, 0));
            Assert.AreEqual(375, TradeRules.SellPrice(first, 0));
            first.Identified = true;
            Assert.AreEqual(1500, TradeRules.SellPrice(first, 30));
            world = world.Clone();
            Assert.IsTrue(world.Has("artifact.found." + helm.Id));
            Assert.AreNotSame(helm, Roll(6, LootCategory.Any)?.Definition);
            var monster = Make<MonsterDefinition>();
            monster.loot.Add(new LootDrop { item = helm, chancePercent = 100 });
            Assert.IsEmpty(LootRules.Roll(new FixedRandom(0), monster, database, world).items);
        }

        [Test]
        public void UnknownRelicAlreadyCostsLuckAndStopsPotionHealing()
        {
            var m = new PartyMember("Aldric", fighter);
            helm.uniqueKind = UniqueKind.Relic;
            helm.luckPenalty = 20;
            helm.blocksHealingPotions = true;
            var relic = new ItemInstance(helm);
            m.Equip(relic, EquipSlot.Helm);
            Assert.IsFalse(relic.Identified);
            Assert.AreEqual(-20, m.EquipmentBonuses.Attribute(AttributeKind.Luck));
            m.TakeDamage(2);
            Assert.AreEqual(DrinkCheck.HealingBlocked, m.CheckDrink(potion));
            Assert.AreEqual(-1, m.Drink(potion));
            Assert.AreEqual(1, m.Heal(1));
            m.Unequip(EquipSlot.Helm);
            Assert.AreEqual(1, m.Drink(potion));
            Assert.AreEqual(0, m.EquipmentBonuses.Attribute(AttributeKind.Luck));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static ItemInstance With(ItemDefinition definition, params (EnchantmentDefinition e, int m)[] rolls)
        {
            var item = new ItemInstance(definition) { TreasureLevel = 3 };
            foreach (var r in rolls) item.Enchantments.Add(new EnchantmentRoll(r.e, r.m));
            return item;
        }

        // ---------------------------------------------------------------- slots

        [Test]
        public void TwoHandedWeapon_PushesOutTheOffHand_AndBlocksIt()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.IsNotNull(m.Equip(shield));
            Assert.AreSame(shield, m.Shield);

            var displaced = m.Equip(new ItemInstance(greatsword), EquipSlot.MainHand);
            Assert.AreEqual(2, displaced.Count, "the old sword and the shield");
            Assert.AreSame(sword, displaced[0].Definition);
            Assert.AreSame(shield, displaced[1].Definition);
            Assert.IsNull(m.EquippedItem(EquipSlot.OffHand));
            Assert.AreEqual(EquipCheck.HandsFull, m.CheckEquip(new ItemInstance(shield), EquipSlot.OffHand));
        }

        [Test]
        public void EquipTwoHandedFromBackpack_PutsBothOldItemsInThePack()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Equip(shield);
            var big = new ItemInstance(greatsword);
            Assert.IsTrue(m.Inventory.TryAdd(big));
            Assert.AreEqual(EquipCheck.Ok, m.TryEquipFromInventory(big));
            Assert.AreSame(greatsword, m.Weapon);
            Assert.AreEqual(2, m.Inventory.Items.Count);
        }

        [Test]
        public void OffHandDagger_AddsItsDamage_AndTheSlowerWeaponSetsRecovery()
        {
            var m = new PartyMember("Aldric", fighter);
            int before = m.MaxMeleeDamage; // 1d6+2 = 8
            Assert.AreEqual(EquipCheck.Ok, m.CheckEquip(new ItemInstance(dagger), EquipSlot.OffHand));
            m.Equip(new ItemInstance(dagger), EquipSlot.OffHand);
            Assert.AreSame(dagger, m.OffHandWeapon);
            Assert.AreEqual(before + 4, m.MaxMeleeDamage);
            Assert.AreEqual(1f, m.AttackRecoveryTime, 1e-4f, "the sword (1.0) is slower than the dagger (0.8)");
            Assert.AreEqual(EquipCheck.NotEquippable, m.CheckEquip(new ItemInstance(sword), EquipSlot.OffHand), "swords here aren't off-hand weapons");
        }

        [Test]
        public void Rings_FillBothRingSlots()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(EquipSlot.Ring1, m.SlotFor(ring));
            m.Equip(ring);
            Assert.AreEqual(EquipSlot.Ring2, m.SlotFor(ring));
            m.Equip(ring);
            Assert.IsNotNull(m.EquippedItem(EquipSlot.Ring1));
            Assert.IsNotNull(m.EquippedItem(EquipSlot.Ring2));
        }

        [Test]
        public void Gloves_HaveTheirOwnSlot_AndTakeWornEnchantments()
        {
            var gloves = Item("item.gloves", ItemType.Gloves, 1, null, 2, 2);
            gloves.armorClass = 1;
            Assert.AreEqual(EquipSlot.Gloves, gloves.Slot);
            Assert.AreEqual(LootCategory.Armor, gloves.Category);
            Assert.IsTrue((ironbark.allowedOn & gloves.EnchantTarget) != 0, "worn enchantments can roll on gloves");
            Assert.IsTrue((EnchantTarget.Accessories & EnchantTarget.Gloves) != 0);

            var m = new PartyMember("Aldric", fighter);
            int ac = m.ArmorClass;
            Assert.AreEqual(EquipCheck.Ok, m.CheckEquip(new ItemInstance(gloves), EquipSlot.Gloves));
            Assert.AreEqual(EquipCheck.NotEquippable, m.CheckEquip(new ItemInstance(gloves), EquipSlot.Helm));
            m.Equip(new ItemInstance(gloves), EquipSlot.Gloves);
            Assert.AreEqual(ac + 1, m.ArmorClass);
            CollectionAssert.Contains(PartyMember.Slots, EquipSlot.Gloves);
        }

        // ---------------------------------------------------------------- bonuses

        [Test]
        public void Enchantments_FeedFormulas_UnidentifiedGivesBaseOnly_BrokenGivesNothing()
        {
            var m = new PartyMember("Aldric", fighter);
            int ac = m.ArmorClass;
            var cap = With(helm, (ironbark, 3), (oakheart, 4));
            m.Equip(cap, EquipSlot.Helm);
            Assert.AreEqual(ac + 2 + 3, m.ArmorClass);
            Assert.AreEqual(14, m.EffectiveAttributes.might);
            Assert.AreEqual(10, m.Attributes.might, "base attributes are untouched");

            cap.Identified = false;
            m.EquipmentChanged();
            Assert.AreEqual(ac + 2, m.ArmorClass, "unidentified: base AC only");
            Assert.AreEqual(10, m.EffectiveAttributes.might);

            cap.Identified = true;
            cap.Broken = true;
            m.EquipmentChanged();
            Assert.AreEqual(ac, m.ArmorClass, "broken: nothing");
        }

        [Test]
        public void BrokenWeapon_FightsUnarmed()
        {
            var m = new PartyMember("Aldric", fighter);
            m.EquippedItem(EquipSlot.MainHand).Broken = true;
            m.EquipmentChanged();
            Assert.IsNull(m.Weapon);
            Assert.AreEqual(2, m.MaxMeleeDamage, "1d2 fists");
            StringAssert.Contains("(broken)", m.WeaponName);
        }

        [Test]
        public void MeleeHit_AddsRiders_DoublesForBane_AndRespectsResistance()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Unequip(EquipSlot.MainHand);
            m.Equip(With(sword, (emberbrand, 2), (gravebane, 1)), EquipSlot.MainHand);

            var plain = m.RollMeleeHit(new MaxRandom(), MonsterFamily.Beast, null);
            Assert.AreEqual(8, plain.physical);
            Assert.AreEqual(8 + 12, plain.total, "2d6 fire at max");
            Assert.IsFalse(plain.bane);

            var undead = m.RollMeleeHit(new MaxRandom(), MonsterFamily.Undead, new Resistances { fire = 50 });
            Assert.IsTrue(undead.bane);
            Assert.AreEqual(16, undead.physical);
            Assert.AreEqual(16 + 6, undead.total, "fire halved by 50 resistance");
        }

        [Test]
        public void ResistedDamage_HalvesAtFifty()
        {
            Assert.AreEqual(10, CombatFormulas.ResistedDamage(10, 0));
            Assert.AreEqual(5, CombatFormulas.ResistedDamage(10, 50));
            Assert.AreEqual(5, CombatFormulas.ResistedDamage(7, 20), "7 x 50/70 = 5");
            Assert.AreEqual(0, CombatFormulas.ResistedDamage(0, 10));
        }

        [Test]
        public void SkillRankEnchantment_RaisesIdentifyPower()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(1, m.SkillPowerById(ItemRules.AppraisalSkillId));
            m.Equip(With(ring, (appraiserRanks, 3)), EquipSlot.Ring1);
            Assert.AreEqual(4, m.SkillPowerById(ItemRules.AppraisalSkillId), "item ranks add to rank (4) but never raise mastery (Basic)");
        }

        // ---------------------------------------------------------------- item rules

        [Test]
        public void Names_Value_AndDifficulty()
        {
            var plain = new ItemInstance(sword);
            sword.value = 100;
            Assert.AreEqual(sword.DisplayName, plain.Name);
            Assert.AreEqual(2, ItemRules.ItemLevel(plain));

            var fancy = With(sword, (emberbrand, 1), (oakheart, 4));
            Assert.AreEqual("Emberbrand item.sword of the Oakheart", fancy.Name);
            Assert.AreEqual(4, ItemRules.ItemLevel(fancy), "treasure level 3, +1 for a special");
            Assert.AreEqual(8, ItemRules.IdentifyDifficulty(fancy));
            Assert.AreEqual((100 + 4 * 25) * 2, ItemRules.Value(fancy));

            fancy.Identified = false;
            Assert.AreEqual("Sword (unidentified)", fancy.Name);
            Assert.AreEqual(25, ItemRules.KnownValue(fancy));

            Assert.AreEqual(4, ItemRules.SkillPower(4, SkillMastery.Basic));
            Assert.AreEqual(8, ItemRules.SkillPower(4, SkillMastery.Expert));
            Assert.AreEqual(21, ItemRules.SkillPower(7, SkillMastery.Master));
            Assert.AreEqual(int.MaxValue, ItemRules.SkillPower(10, SkillMastery.Grandmaster));
            Assert.IsTrue(ItemRules.CanIdentify(fancy, 8));
            Assert.IsFalse(ItemRules.CanIdentify(fancy, 7));
        }

        [Test]
        public void BreakRandomEquipped_SkipsUnbreakableAndBroken()
        {
            var steadfast = Enchantment("ench.steadfast", EnchantmentKind.Special, EnchantEffect.Unbreakable, EnchantTarget.Any, "Steadfast");
            var m = new PartyMember("Aldric", fighter);
            m.Unequip(EquipSlot.MainHand);
            m.Equip(With(sword, (steadfast, 1)), EquipSlot.MainHand);
            Assert.IsNull(m.BreakRandomEquipped(new FixedRandom(0f)), "only an unbreakable sword");
            m.Equip(helm);
            var broken = m.BreakRandomEquipped(new FixedRandom(0f));
            Assert.AreSame(helm, broken.Definition);
            Assert.IsNull(m.BreakRandomEquipped(new FixedRandom(0f)), "the helm is already broken");
        }

        // ---------------------------------------------------------------- random loot

        [Test]
        public void RandomItem_FollowsTierWeights_JewelryIsAlwaysEnchanted_AndEnchantedComesUnidentified()
        {
            // TL1: tier weights 80/20 -> a low roll picks tier 1. Never enchanted at TL1 (except jewelry).
            var low = LootRules.RollRandomItem(new FixedRandom(0.01f), database, 1, LootCategory.Weapon);
            Assert.IsNotNull(low);
            Assert.AreEqual(2, low.Definition.baseTier, "the only weapons are tier 2 and 3; TL1 allows tier 2 only");
            Assert.AreEqual(0, low.Enchantments.Count);
            Assert.IsTrue(low.Identified);

            var jewel = LootRules.RollRandomItem(new FixedRandom(0.01f), database, 2, LootCategory.Jewelry);
            Assert.AreSame(ring, jewel.Definition);
            Assert.AreEqual(1, jewel.Enchantments.Count);
            Assert.IsFalse(jewel.Identified);
            Assert.AreEqual(2, jewel.TreasureLevel);

            // TL6 with a roll of 0: enchanted, special (Emberbrand is the first special that fits a weapon), band value 3.
            var top = LootRules.RollRandomItem(new FixedRandom(0f), database, 6, LootCategory.Weapon);
            Assert.AreSame(emberbrand, top.Enchantments[0].enchantment);
            Assert.AreEqual(3, top.Enchantments[0].magnitude);
            Assert.IsFalse(top.Identified);
        }

        [Test]
        public void StandardMagnitude_UsesTheTreasureLevelRangeAndScale()
        {
            var row = database.treasure.Row(4); // +6 to +10
            Assert.AreEqual(10, LootRules.Magnitude(new MaxRandom(), oakheart, row, 4));
            Assert.AreEqual(6, LootRules.Magnitude(new FixedRandom(0f), oakheart, row, 4));
            Assert.AreEqual(5, LootRules.Magnitude(new MaxRandom(), ironbark, row, 4), "AC scale 0.5");
        }

        [Test]
        public void MonsterLoot_RandomEntriesUseTheMonstersTreasureLevel()
        {
            var monster = Make<MonsterDefinition>("monster.ghoul");
            monster.treasureLevel = 6;
            monster.loot = new List<LootDrop> { new LootDrop { chancePercent = 100f, randomTreasureLevel = -1, randomCategory = LootCategory.Weapon } };
            var roll = LootRules.Roll(new FixedRandom(0f), monster, database);
            Assert.AreEqual(1, roll.items.Count);
            Assert.AreEqual(6, roll.items[0].TreasureLevel);
            Assert.AreEqual(0, LootRules.Roll(new FixedRandom(0f), monster).items.Count, "no database, no random items");
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void RolledItems_RoundTripThroughSave()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Unequip(EquipSlot.MainHand);
            m.Equip(With(sword, (emberbrand, 2)), EquipSlot.MainHand);
            var packed = With(helm, (oakheart, 7));
            packed.Identified = false;
            packed.Broken = true;
            Assert.IsTrue(m.Inventory.TryPlace(packed, 3, 1));

            var json = SaveSystem.ToJson(new SaveData { party = { m.ToSave() } });
            var restored = PartyMember.FromSave(SaveSystem.FromJson(json).party[0], database);

            var main = restored.EquippedItem(EquipSlot.MainHand);
            Assert.AreSame(sword, main.Definition);
            Assert.AreEqual(1, main.Enchantments.Count);
            Assert.AreSame(emberbrand, main.Enchantments[0].enchantment);
            Assert.AreEqual(2, main.Enchantments[0].magnitude);
            Assert.AreEqual(3, main.TreasureLevel);

            var item = restored.Inventory.ItemAt(3, 1);
            Assert.AreSame(helm, item.Definition);
            Assert.IsFalse(item.Identified);
            Assert.IsTrue(item.Broken);
            Assert.AreEqual(7, item.Enchantments[0].magnitude);
        }

        [Test]
        public void Version4Save_MovesEquipmentIntoSlots_AndPickupIdsIntoItems()
        {
            const string v4 = "{\"version\":4,\"sceneName\":\"TestRoom\"," +
                              "\"party\":[{\"name\":\"Aldric\",\"classId\":\"class.fighter\",\"level\":1,\"hitPoints\":20," +
                              "\"weaponId\":\"item.dagger\",\"shieldId\":\"item.shield\",\"inventory\":[{\"id\":\"item.tonic\",\"x\":2,\"y\":3}]}]," +
                              "\"pickups\":[{\"id\":\"\",\"gold\":3,\"itemIds\":[\"item.ring\"]}]}";
            var data = SaveSystem.FromJson(v4);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(2, data.party[0].equipment.Count);
            Assert.AreEqual("item.ring", data.pickups[0].items[0].id);
            Assert.IsTrue(data.pickups[0].items[0].identified);

            var m = PartyMember.FromSave(data.party[0], database);
            Assert.AreSame(dagger, m.Weapon);
            Assert.AreSame(shield, m.Shield);
            var tonic = m.Inventory.ItemAt(2, 3);
            Assert.AreSame(potion, tonic.Definition);
            Assert.IsTrue(tonic.Identified, "old saves have no 'identified' field: it defaults to true");
        }
    }
}
