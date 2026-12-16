using System.IO;
using Fangwood.Data;
using Fangwood.Party;
using Fangwood.Save;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    public class SaveTests
    {
        private CharacterClassDefinition fighter;
        private ItemDefinition sword;
        private ItemDefinition plate;
        private GameDatabase database;
        private string tempDirectory;

        [SetUp]
        public void SetUp()
        {
            sword = ScriptableObject.CreateInstance<ItemDefinition>();
            sword.type = ItemType.Weapon;
            SetId(sword, "item.longsword");

            plate = ScriptableObject.CreateInstance<ItemDefinition>();
            plate.type = ItemType.Armor;
            plate.armorClass = 12;
            SetId(plate, "item.plate_armor");

            fighter = ScriptableObject.CreateInstance<CharacterClassDefinition>();
            fighter.baseHitPoints = 18;
            fighter.hitPointsPerLevel = 4;
            fighter.startingAttributes = new CharacterAttributes { might = 14, endurance = 16 };
            fighter.startingWeapon = sword;
            SetId(fighter, "class.fighter");

            database = ScriptableObject.CreateInstance<GameDatabase>();
            database.classes.Add(fighter);
            database.items.Add(sword);
            database.items.Add(plate);

            tempDirectory = Path.Combine(Path.GetTempPath(), "FangwoodSaveTests_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.Directory = tempDirectory;
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.Directory = null;
            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);
            Object.DestroyImmediate(database);
            Object.DestroyImmediate(fighter);
            Object.DestroyImmediate(sword);
            Object.DestroyImmediate(plate);
        }

        private SaveData MakeSave()
        {
            var aldric = new PartyMember("Aldric", fighter);
            aldric.AddExperience(1500);
            aldric.Attributes.might = 19;
            aldric.TakeDamage(7);

            var data = new SaveData
            {
                savedAtUtc = "2026-12-15T12:00:00.0000000Z",
                label = "Aldric Lv 2, TestRoom",
                sceneName = "TestRoom",
                partyX = 1.5f, partyY = 1f, partyZ = -10.25f, partyYaw = 270f, partyPitch = -12f,
                activeMemberIndex = 1,
                gold = 321,
            };
            data.party.Add(aldric.ToSave());
            data.party.Add(new PartyMember("Brann", fighter).ToSave());
            data.monsters.Add(new MonsterSave { id = "testroom.skeleton.1", definitionId = "monster.skeleton", hitPoints = 7, x = -2f, y = 0.1f, z = 6f, yaw = 90f });
            data.monsters.Add(new MonsterSave { id = "testroom.rat.1", definitionId = "monster.giant_rat", dead = true });
            data.world.SetBool("door.cellar.open", true);
            data.world.SetInt("quest.rats.killed", 3);
            return data;
        }

        [Test]
        public void Json_RoundTrip_KeepsEverything()
        {
            var original = MakeSave();
            var loaded = SaveSystem.FromJson(SaveSystem.ToJson(original));

            Assert.IsNotNull(loaded);
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
            Assert.AreEqual(original.savedAtUtc, loaded.savedAtUtc);
            Assert.AreEqual(original.label, loaded.label);
            Assert.AreEqual("TestRoom", loaded.sceneName);
            Assert.AreEqual(1.5f, loaded.partyX);
            Assert.AreEqual(-10.25f, loaded.partyZ);
            Assert.AreEqual(270f, loaded.partyYaw);
            Assert.AreEqual(-12f, loaded.partyPitch);
            Assert.AreEqual(1, loaded.activeMemberIndex);
            Assert.AreEqual(321, loaded.gold);

            Assert.AreEqual(2, loaded.party.Count);
            var c = loaded.party[0];
            Assert.AreEqual("Aldric", c.name);
            Assert.AreEqual("class.fighter", c.classId);
            Assert.AreEqual(2, c.level);
            Assert.AreEqual(1500, c.experience);
            Assert.AreEqual(19, c.attributes.might);
            Assert.AreEqual(1, c.equipment.Count);
            Assert.AreEqual("item.longsword", c.equipment[0].id);
            Assert.AreEqual("MainHand", c.equipment[0].slot);

            Assert.AreEqual(2, loaded.monsters.Count);
            Assert.AreEqual("testroom.skeleton.1", loaded.monsters[0].id);
            Assert.AreEqual(7, loaded.monsters[0].hitPoints);
            Assert.AreEqual(90f, loaded.monsters[0].yaw);
            Assert.IsFalse(loaded.monsters[0].dead);
            Assert.IsTrue(loaded.monsters[1].dead);

            Assert.IsTrue(loaded.world.GetBool("door.cellar.open"));
            Assert.AreEqual(3, loaded.world.GetInt("quest.rats.killed"));
        }

        [Test]
        public void PartyMember_RoundTripThroughFile_KeepsProgressAttributesAndEquipment()
        {
            var original = new PartyMember("Aldric", fighter);
            original.AddExperience(3200);
            original.Attributes.endurance = 20;
            original.TakeDamage(5);

            var data = new SaveData();
            data.party.Add(original.ToSave());
            data.party[0].equipment.Add(new EquippedItemSave { id = plate.Id, slot = "Armor" }); // equip something that isn't starting gear
            SaveSystem.Write("1", data);

            Assert.IsTrue(SaveSystem.TryRead("1", out var loaded));
            var restored = PartyMember.FromSave(loaded.party[0], database);

            Assert.AreEqual("Aldric", restored.Name);
            Assert.AreSame(fighter, restored.Class);
            Assert.AreEqual(original.Level, restored.Level);
            Assert.AreEqual(original.Experience, restored.Experience);
            Assert.AreEqual(20, restored.Attributes.endurance);
            Assert.AreEqual(original.MaxHitPoints, restored.MaxHitPoints);
            Assert.AreEqual(original.CurrentHitPoints, restored.CurrentHitPoints);
            Assert.AreSame(sword, restored.Weapon);
            Assert.AreSame(plate, restored.Armor);
            Assert.IsNull(restored.Shield);
        }

        [Test]
        public void DeadMember_StaysDead()
        {
            var member = new PartyMember("Aldric", fighter);
            member.TakeDamage(999);
            var restored = PartyMember.FromSave(SaveSystem.FromJson(SaveSystem.ToJson(WithParty(member))).party[0], database);
            Assert.IsTrue(restored.IsDead);
        }

        [Test]
        public void Slots_AreSeparateFiles_AndCanBeDeleted()
        {
            var a = MakeSave(); a.gold = 1;
            var b = MakeSave(); b.gold = 2;
            SaveSystem.Write(SaveSystem.QuickSlot, a);
            SaveSystem.Write("2", b);

            Assert.IsTrue(SaveSystem.TryRead(SaveSystem.QuickSlot, out var qa));
            Assert.IsTrue(SaveSystem.TryRead("2", out var qb));
            Assert.AreEqual(1, qa.gold);
            Assert.AreEqual(2, qb.gold);
            Assert.IsFalse(SaveSystem.Exists("3"));
            Assert.IsFalse(SaveSystem.TryRead("3", out _));
            Assert.IsFalse(File.Exists(SaveSystem.PathFor("2") + ".tmp"));

            SaveSystem.Delete("2");
            Assert.IsFalse(SaveSystem.Exists("2"));
        }

        [Test]
        public void Overwrite_ReplacesTheSlot()
        {
            var first = MakeSave(); first.gold = 10;
            var second = MakeSave(); second.gold = 20;
            SaveSystem.Write("1", first);
            SaveSystem.Write("1", second);
            Assert.IsTrue(SaveSystem.TryRead("1", out var loaded));
            Assert.AreEqual(20, loaded.gold);
        }

        [Test]
        public void Version1Save_MigratesAndUsesClassAttributes()
        {
            const string v1 = "{\"version\":1,\"sceneName\":\"TestRoom\",\"partyX\":2.0,\"partyY\":1.0,\"partyZ\":3.0,\"partyYaw\":45.0,\"gold\":50," +
                              "\"party\":[{\"name\":\"Aldric\",\"classId\":\"class.fighter\",\"level\":1,\"experience\":10,\"hitPoints\":20,\"spellPoints\":0," +
                              "\"weaponId\":\"item.longsword\",\"armorId\":\"\",\"shieldId\":\"\",\"inventoryItemIds\":[],\"knownSpellIds\":[]}]}";

            var data = SaveSystem.FromJson(v1);

            Assert.IsNotNull(data);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(50, data.gold);
            Assert.IsNotNull(data.monsters);
            Assert.AreEqual(0, data.monsters.Count);
            Assert.IsNotNull(data.world);
            Assert.IsNull(data.party[0].attributes);

            var member = PartyMember.FromSave(data.party[0], database);
            Assert.AreEqual(14, member.Attributes.might); // from the class, not JsonUtility's defaults
            Assert.AreEqual("item.longsword", member.Weapon != null ? member.Weapon.Id : null, "old weaponId moved to the main hand");
            Assert.AreEqual(20, member.CurrentHitPoints);
        }

        [Test]
        public void NewerVersion_IsRejected()
        {
            var json = SaveSystem.ToJson(MakeSave()).Replace(
                $"\"version\": {SaveData.CurrentVersion}", $"\"version\": {SaveData.CurrentVersion + 1}");
            Assert.IsNull(SaveSystem.FromJson(json));
        }

        [Test]
        public void Garbage_IsRejected()
        {
            Assert.IsNull(SaveSystem.FromJson(""));
            Assert.IsNull(SaveSystem.FromJson("this is not json"));
        }

        [Test]
        public void WorldState_SetGetOverwriteRemove()
        {
            var world = new WorldState();
            Assert.IsFalse(world.GetBool("chest.a.opened"));
            Assert.AreEqual(5, world.GetInt("missing", 5));

            world.SetBool("chest.a.opened", true);
            world.SetInt("counter", 1);
            world.SetInt("counter", 2);
            Assert.IsTrue(world.GetBool("chest.a.opened"));
            Assert.AreEqual(2, world.GetInt("counter"));
            Assert.AreEqual(2, world.entries.Count);

            var copy = world.Clone();
            world.Remove("counter");
            Assert.IsFalse(world.Has("counter"));
            Assert.IsTrue(copy.Has("counter"));
        }

        [Test]
        public void SaveableId_ExplicitIdWins_OtherwiseHierarchyPathWithSiblingIndex()
        {
            var parent = new GameObject("Monsters");
            var first = new GameObject("Skeleton");
            var second = new GameObject("Skeleton");
            first.transform.SetParent(parent.transform);
            second.transform.SetParent(parent.transform);
            try
            {
                string a = SaveableId.For(first);
                string b = SaveableId.For(second);
                Assert.AreNotEqual(a, b);
                Assert.AreEqual("Monsters#" + parent.transform.GetSiblingIndex() + "/Skeleton#1", b);

                second.AddComponent<SaveableId>().SetId("testroom.skeleton.2");
                Assert.AreEqual("testroom.skeleton.2", SaveableId.For(second));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        private static SaveData WithParty(PartyMember member)
        {
            var data = new SaveData();
            data.party.Add(member.ToSave());
            return data;
        }

        private static void SetId(GameDataAsset asset, string id)
        {
            var field = typeof(GameDataAsset).GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(asset, id);
        }
    }
}
