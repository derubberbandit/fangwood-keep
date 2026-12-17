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
    /// <summary>Rolls a fixed float for every Value() call and the lowest face for Range.</summary>
    internal class FixedRandom : IRandomSource
    {
        private readonly float value;
        public FixedRandom(float value) { this.value = value; }
        public float Value() => value;
        public int Range(int minInclusive, int maxExclusive) => minInclusive;
    }

    public class InventoryTests
    {
        private readonly List<Object> created = new List<Object>();
        private SkillDefinition swordSkill, plateSkill;
        private ItemDefinition sword, axe, plate, potion, ring, longThing;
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

        private ItemDefinition Item(string id, ItemType type, int w, int h, SkillDefinition skill = null)
        {
            var item = Make<ItemDefinition>(id);
            item.type = type;
            item.width = w;
            item.height = h;
            item.skill = skill;
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            swordSkill = Make<SkillDefinition>("skill.sword");
            plateSkill = Make<SkillDefinition>("skill.plate");
            sword = Item("item.sword", ItemType.Weapon, 1, 4, swordSkill);
            sword.damageDiceCount = 1; sword.damageDiceSides = 6; sword.damageBonus = 2;
            axe = Item("item.axe", ItemType.Weapon, 2, 3, swordSkill);
            plate = Item("item.plate", ItemType.Armor, 3, 4, plateSkill);
            plate.armorClass = 12;
            potion = Item("item.tonic", ItemType.Potion, 1, 1);
            potion.restoreHitPoints = 10;
            ring = Item("item.ring", ItemType.Ring, 1, 1);
            longThing = Item("item.pole", ItemType.Misc, 1, 20);

            fighter = Make<CharacterClassDefinition>("class.fighter");
            fighter.baseHitPoints = 20;
            fighter.startingAttributes = new CharacterAttributes();
            fighter.startingWeapon = sword;
            fighter.startingItems = new List<ItemDefinition> { potion, potion };
            fighter.skills = new List<ClassSkillAccess> { new ClassSkillAccess { skill = swordSkill, maxMastery = SkillMastery.Master, startingRank = 1 } };

            database = Make<GameDatabase>();
            database.classes.Add(fighter);
            database.items.AddRange(new[] { sword, axe, plate, potion, ring });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        // ---------------------------------------------------------------- grid

        [Test]
        public void Grid_ItemsCoverTheirFootprint_AndCannotOverlap()
        {
            var grid = new InventoryGrid(6, 5);
            var placed = new ItemInstance(plate);
            Assert.IsTrue(grid.TryPlace(placed, 1, 0));
            Assert.AreSame(placed, grid.ItemAt(3, 3));
            Assert.IsNull(grid.ItemAt(4, 0));
            Assert.IsNull(grid.ItemAt(1, 4));

            Assert.IsFalse(grid.CanPlace(potion, 2, 2), "inside the plate");
            Assert.IsFalse(grid.CanPlace(axe, 0, 0), "2 wide from column 0 overlaps column 1");
            Assert.IsTrue(grid.CanPlace(axe, 4, 0));
        }

        [Test]
        public void Grid_RejectsPlacesOutsideTheGrid()
        {
            var grid = new InventoryGrid(6, 5);
            Assert.IsFalse(grid.CanPlace(potion, -1, 0));
            Assert.IsFalse(grid.CanPlace(plate, 4, 0), "3 wide at column 4 of 6");
            Assert.IsFalse(grid.CanPlace(plate, 0, 2), "4 tall at row 2 of 5");
            Assert.IsTrue(grid.CanPlace(plate, 3, 1));
            Assert.IsNull(grid.TryAdd(longThing), "taller than the whole grid");
        }

        [Test]
        public void Grid_TryAdd_UsesFirstFreeSpot_RowByRow()
        {
            var grid = new InventoryGrid(3, 3);
            var a = grid.TryAdd(potion);
            var b = grid.TryAdd(potion);
            Assert.AreEqual((0, 0), (a.X, a.Y));
            Assert.AreEqual((1, 0), (b.X, b.Y));
            var tall = grid.TryAdd(axe); // 2x3 needs all three rows, and row 0 is blocked in columns 0-1 (column 2 is too narrow)
            Assert.IsNull(tall);
            Assert.AreEqual(2, grid.Items.Count);
        }

        [Test]
        public void Grid_MovingAnItem_IgnoresItsOwnCells()
        {
            var grid = new InventoryGrid(6, 5);
            var item = grid.TryAdd(plate);
            Assert.IsTrue(grid.TryPlace(item, 1, 1), "overlaps only its old spot");
            Assert.AreEqual(1, grid.Items.Count);
            Assert.AreEqual((1, 1), (item.X, item.Y));
        }

        [Test]
        public void Grid_FullGrid_RejectsMore()
        {
            var grid = new InventoryGrid(2, 2);
            for (int i = 0; i < 4; i++) Assert.IsNotNull(grid.TryAdd(potion));
            Assert.IsNull(grid.TryAdd(potion));
            Assert.IsTrue(grid.Remove(grid.ItemAt(1, 1)));
            Assert.IsNotNull(grid.TryAdd(potion));
        }

        // ---------------------------------------------------------------- equipment

        [Test]
        public void NewMember_GetsStartingItemsInTheBackpack()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(2, m.Inventory.Items.Count);
            Assert.AreSame(sword, m.Weapon);
        }

        [Test]
        public void Equipping_NeedsTheItemsSkill()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(EquipCheck.Ok, m.CheckEquip(axe));
            Assert.AreEqual(EquipCheck.MissingSkill, m.CheckEquip(plate));
            Assert.AreEqual(EquipCheck.NotEquippable, m.CheckEquip(potion));
            Assert.AreEqual(EquipCheck.Ok, m.CheckEquip(ring), "rings need no skill");

            m.Skills.Learn(plateSkill, 1);
            Assert.AreEqual(EquipCheck.Ok, m.CheckEquip(plate));
        }

        [Test]
        public void EquipFromBackpack_SwapsTheOldItemIntoTheBackpack_AndFeedsFormulas()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Skills.Learn(plateSkill, 1);
            int acBefore = m.ArmorClass;
            var armor = m.Inventory.TryAdd(plate);

            Assert.AreEqual(EquipCheck.Ok, m.TryEquipFromInventory(armor));
            Assert.AreSame(plate, m.Armor);
            Assert.IsFalse(m.Inventory.Contains(armor));
            Assert.AreEqual(acBefore + 12, m.ArmorClass);

            var axeItem = m.Inventory.TryAdd(axe);
            Assert.AreEqual(EquipCheck.Ok, m.TryEquipFromInventory(axeItem));
            Assert.AreSame(axe, m.Weapon);
            Assert.IsTrue(HasItem(m.Inventory, sword), "the old sword went into the backpack");
        }

        [Test]
        public void EquipFromBackpack_WithNoRoomForTheOldItem_ChangesNothing()
        {
            var tiny = Make<CharacterClassDefinition>("class.tiny");
            tiny.baseHitPoints = 10;
            tiny.baseSpellPoints = 8;
            var vigor = Make<EnchantmentDefinition>("enchantment.vigor");
            vigor.effect = EnchantEffect.MaxHitPoints;
            sword.fixedEnchantments.Add(new EnchantmentRoll(vigor, 6));
            sword.spellPointBonus = 5;
            tiny.startingAttributes = new CharacterAttributes();
            tiny.startingWeapon = sword; // 1x4: can't fit where a 1x1 was
            tiny.skills = fighter.skills;
            var m = new PartyMember("Pip", tiny);
            // Fill all but one cell of the backpack with potions, then put a dagger-sized weapon in the last cell.
            var dagger = Item("item.dagger", ItemType.Weapon, 1, 1, swordSkill);
            while (m.Inventory.TryAdd(potion) != null) { }
            var lastPotion = m.Inventory.Items[m.Inventory.Items.Count - 1];
            m.Inventory.Remove(lastPotion);
            var daggerItem = m.Inventory.TryAdd(dagger);

            Assert.AreEqual(16, m.CurrentHitPoints);
            Assert.AreEqual(13, m.CurrentSpellPoints);
            Assert.AreEqual(EquipCheck.NoRoomForOldItem, m.TryEquipFromInventory(daggerItem));
            Assert.AreEqual(16, m.CurrentHitPoints, "A rejected swap must not cost HP.");
            Assert.AreEqual(13, m.CurrentSpellPoints, "A rejected swap must not cost SP.");
            Assert.AreSame(sword, m.Weapon);
            Assert.IsTrue(m.Inventory.Contains(daggerItem));
        }

        [Test]
        public void Unequip_ToBackpack_AndDeadMembersCanBeStripped()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.IsTrue(m.TryUnequipToInventory(EquipSlot.MainHand));
            Assert.IsNull(m.Weapon);
            Assert.IsTrue(HasItem(m.Inventory, sword));
            Assert.AreEqual("Fists", m.WeaponName);

            m.Equip(sword);
            m.TakeDamage(999);
            Assert.AreEqual(EquipCheck.Dead, m.CheckEquip(axe));
            Assert.AreSame(sword, m.Unequip(EquipSlot.MainHand).Definition);
        }

        [Test]
        public void DamageRange_FollowsTheWeapon()
        {
            var m = new PartyMember("Aldric", fighter); // Might 10: no bonus
            Assert.AreEqual(3, m.MinMeleeDamage);
            Assert.AreEqual(8, m.MaxMeleeDamage);
            Assert.AreEqual(8, m.RollMeleeDamage(new MaxRandom()));
        }

        // ---------------------------------------------------------------- potions

        [Test]
        public void Potion_HealsUpToMax_AndIsRefusedWhenUnneeded()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(DrinkCheck.NothingToRestore, m.CheckDrink(potion));
            m.TakeDamage(4);
            Assert.AreEqual(4, m.Drink(potion), "heals only what is missing");
            Assert.AreEqual(m.MaxHitPoints, m.CurrentHitPoints);
            Assert.AreEqual(DrinkCheck.NotConsumable, m.CheckDrink(sword));
            m.TakeDamage(999);
            Assert.AreEqual(DrinkCheck.Dead, m.CheckDrink(potion));
            Assert.AreEqual(-1, m.Drink(potion));
        }

        // ---------------------------------------------------------------- loot

        [Test]
        public void Loot_EachEntryRollsOnItsOwn()
        {
            var table = new List<LootDrop>
            {
                new LootDrop { item = potion, chancePercent = 50f },
                new LootDrop { item = sword, chancePercent = 10f },
                new LootDrop { item = plate, chancePercent = 100f },
                new LootDrop { item = axe, chancePercent = 0f },
                null,
            };
            var low = LootRules.RollItems(new FixedRandom(0.05f), table);   // 5: under 50 and 10
            CollectionAssert.AreEqual(new[] { potion, sword, plate }, low);
            var mid = LootRules.RollItems(new FixedRandom(0.3f), table);    // 30: under 50 only
            CollectionAssert.AreEqual(new[] { potion, plate }, mid);
            var high = LootRules.RollItems(new FixedRandom(0.999f), table); // 99.9: only the sure thing
            CollectionAssert.AreEqual(new[] { plate }, high);
        }

        [Test]
        public void Loot_GoldIsInRange_AndZeroMaxMeansNone()
        {
            Assert.AreEqual(4, LootRules.RollGold(new FixedRandom(0f), 4, 14));
            Assert.AreEqual(14, LootRules.RollGold(new MaxRandom(), 4, 14));
            Assert.AreEqual(0, LootRules.RollGold(new MaxRandom(), 5, 0));
            Assert.AreEqual(3, LootRules.RollGold(new MaxRandom(), 9, 3), "min above max is clamped");

            var monster = Make<MonsterDefinition>("monster.rat");
            monster.goldMin = 1; monster.goldMax = 3;
            monster.loot = new List<LootDrop> { new LootDrop { item = potion, chancePercent = 15f } };
            var roll = LootRules.Roll(new FixedRandom(0.1f), monster);
            Assert.AreEqual(1, roll.gold);
            Assert.AreEqual(1, roll.items.Count);
            Assert.AreSame(potion, roll.items[0].Definition);
            Assert.IsTrue(roll.items[0].Identified);
            Assert.IsTrue(LootRules.Roll(new FixedRandom(0.5f), Make<MonsterDefinition>()).IsEmpty);
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Backpack_SurvivesSaveAndLoad_InTheSameCells()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Inventory.Clear();
            Assert.IsTrue(m.Inventory.TryPlace(new ItemInstance(plate), 5, 2));
            Assert.IsTrue(m.Inventory.TryPlace(new ItemInstance(potion), 13, 8));
            m.TryUnequipToInventory(EquipSlot.MainHand);

            var json = SaveSystem.ToJson(WithParty(m));
            var restored = PartyMember.FromSave(SaveSystem.FromJson(json).party[0], database);

            Assert.IsNull(restored.Weapon);
            Assert.AreEqual(3, restored.Inventory.Items.Count);
            Assert.AreSame(plate, restored.Inventory.ItemAt(5, 2).Definition);
            Assert.AreSame(potion, restored.Inventory.ItemAt(13, 8).Definition);
            Assert.IsTrue(HasItem(restored.Inventory, sword));
        }

        [Test]
        public void Version3Save_MigratesOldInventoryIds_AndGetsEmptyPickups()
        {
            const string v3 = "{\"version\":3,\"sceneName\":\"TestRoom\",\"gold\":7," +
                              "\"party\":[{\"name\":\"Aldric\",\"classId\":\"class.fighter\",\"level\":1,\"hitPoints\":20," +
                              "\"weaponId\":\"item.sword\",\"inventoryItemIds\":[\"item.tonic\",\"item.plate\"],\"knownSpellIds\":[],\"skills\":[]}]}";
            var data = SaveSystem.FromJson(v3);
            Assert.IsNotNull(data);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.IsNotNull(data.pickups);
            Assert.AreEqual(0, data.pickups.Count);
            Assert.AreEqual(2, data.party[0].inventory.Count);
            Assert.AreEqual(0, data.party[0].inventoryItemIds.Count);

            var restored = PartyMember.FromSave(data.party[0], database);
            Assert.AreEqual(2, restored.Inventory.Items.Count, "both placed wherever they fit");
            Assert.IsTrue(HasItem(restored.Inventory, plate));
            Assert.AreEqual(7, data.gold);
        }

        [Test]
        public void Pickups_RoundTripThroughJson()
        {
            var data = new SaveData();
            data.pickups.Add(new PickupSave { id = "testroom.pickup.tonic" });
            var pile = new PickupSave { x = 1f, y = 0f, z = -3.5f, gold = 12 };
            pile.items.Add(new ItemSave { id = "item.tonic" });
            data.pickups.Add(pile);

            var loaded = SaveSystem.FromJson(SaveSystem.ToJson(data));
            Assert.AreEqual(2, loaded.pickups.Count);
            Assert.AreEqual("testroom.pickup.tonic", loaded.pickups[0].id);
            Assert.AreEqual(0, loaded.pickups[0].items.Count);
            Assert.AreEqual(12, loaded.pickups[1].gold);
            Assert.AreEqual(-3.5f, loaded.pickups[1].z);
            Assert.AreEqual(1, loaded.pickups[1].items.Count);
            Assert.AreEqual("item.tonic", loaded.pickups[1].items[0].id);
            Assert.IsTrue(loaded.pickups[1].items[0].identified);
        }

        private static SaveData WithParty(PartyMember m)
        {
            var data = new SaveData();
            data.party.Add(m.ToSave());
            return data;
        }

        private static bool HasItem(InventoryGrid grid, ItemDefinition definition)
        {
            foreach (var item in grid.Items)
                if (item.Definition == definition) return true;
            return false;
        }
    }
}
