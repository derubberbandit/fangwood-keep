using System.Collections.Generic;
using System.IO;
using Fangwood.Audio;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Magic;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.UI;
using Fangwood.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Fangwood.Editor
{
    /// <summary>
    /// Fangwood > Build Test Room: creates starter content (classes, items, monsters, GameDatabase)
    /// if missing, then (re)builds Assets/Scenes/TestRoom.unity with a walled arena, the party rig,
    /// game systems and a few monsters. Safe to run again: existing data assets are kept as they are
    /// (so your tuning survives); only the scene contents are regenerated.
    /// </summary>
    public static class TestRoomBuilder
    {
        private const string DataRoot = "Assets/Data";
        private const string MaterialRoot = "Assets/Art/Materials";
        private const string ScenePath = "Assets/Scenes/TestRoom.unity";
        private const string ControlsPath = "Assets/Input/FangwoodControls.inputactions";

        [MenuItem("Fangwood/Build Test Room")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var content = CreateStarterContent();
            BuildScene(content);
            Debug.Log("Fangwood: Test Room built. Press Play. Arrows move, A attacks, S quick-casts, C spellbook, K skills, I inventory, E interacts, Enter toggles turn-based, Space waits, F5/F9 quick save/load.");
        }

        // ---------------------------------------------------------------- content

        private class StarterContent
        {
            public CharacterClassDefinition fighter, cleric, rogue, mage;
            public HuntQuestDefinition bellQuest;
            public MonsterDefinition skeleton, rat, gravecaller;
            public ItemDefinition tonic, draught, blade, jerkin, buckler;
            public GameDatabase database;
        }

        private static StarterContent CreateStarterContent()
        {
            var longsword = Weapon("Longsword", 1, 5, 2, 1.0f, 1, 4);
            var mace = Weapon("Mace", 1, 5, 1, 1.1f, 1, 3);
            var dagger = Weapon("Dagger", 1, 4, 0, 0.8f, 1, 2);
            var staff = Weapon("Staff", 1, 3, 0, 1.1f, 1, 4);
            var plate = Wearable("Plate Armor", ItemType.Armor, 12, 3, 4);
            var chain = Wearable("Chain Mail", ItemType.Armor, 8, 3, 3);
            var leather = Wearable("Leather Armor", ItemType.Armor, 5, 2, 3);
            var robes = Wearable("Robes", ItemType.Armor, 1, 2, 3);
            var kite = Wearable("Kite Shield", ItemType.Shield, 5, 2, 3);
            var round = Wearable("Round Shield", ItemType.Shield, 3, 2, 2);

            // Loot and pickups (original names).
            var tonic = Potion("Redroot Tonic", 15, 0, 20, "A bitter red brew of boiled root and honey. Knits small wounds closed.");
            var draught = Potion("Mossglass Draught", 0, 10, 30, "Pale green and faintly cold. Clears the head and refills a caster's reserves.");
            var blade = Weapon("Gravewarden Blade", 1, 6, 3, 1.0f, 1, 4);
            Describe(blade, "A long blade of dark iron, taken from a barrow's guardian. Heavier in the hand than it looks.");
            var jerkin = Wearable("Brackenhide Jerkin", ItemType.Armor, 7, 2, 3);
            Describe(jerkin, "Boiled leather stitched over a padded coat, stained with fern sap.");
            var buckler = Wearable("Ashwood Buckler", ItemType.Shield, 4, 2, 2);
            Describe(buckler, "A small round shield of ash planks bound in iron.");
            var dust = Misc("Grave Dust", 5, "A pouch of grey dust from a skeleton's joints. Some alchemist might pay for it.");

            var skills = StarterSkills.Create();
            SetItemSkill(longsword, skills["Sword"]);
            SetItemSkill(mace, skills["Mace"]);
            SetItemSkill(dagger, skills["Dagger"]);
            SetItemSkill(staff, skills["Staff"]);
            SetItemSkill(plate, skills["Plate"]);
            SetItemSkill(chain, skills["Chain"]);
            SetItemSkill(leather, skills["Leather"]);
            SetItemSkill(kite, skills["Shield"]);
            SetItemSkill(round, skills["Shield"]);
            SetItemSkill(blade, skills["Sword"]);
            SetItemSkill(jerkin, skills["Leather"]);
            SetItemSkill(buckler, skills["Shield"]);
            SetValue(longsword, 50); SetValue(mace, 40); SetValue(dagger, 20); SetValue(staff, 15);
            SetValue(plate, 300); SetValue(chain, 150); SetValue(leather, 40); SetValue(robes, 10);
            SetValue(kite, 80); SetValue(round, 35); SetValue(blade, 180); SetValue(jerkin, 90); SetValue(buckler, 60);
            var spells = StarterSkills.CreateSpells(skills);
            SetDamageType(spells["Ember Dart"], DamageType.Fire);
            SetDamageType(spells["Cinder Burst"], DamageType.Fire);

            var existingItems = new Dictionary<string, ItemDefinition>();
            foreach (var item in new[] { longsword, mace, dagger, staff, plate, chain, leather, robes, kite, round, tonic, draught, blade, jerkin, buckler })
                existingItems[item.name] = item;
            StarterEquipment.Create(skills, existingItems);
            UniqueTreasures.Create();

            var c = new StarterContent
            {
                fighter = Class("Fighter", new CharacterAttributes { might = 14, intellect = 8, personality = 8, endurance = 16, accuracy = 12, speed = 10, luck = 10 },
                    SpellPointAttribute.None, 0, 175, longsword, plate, kite),
                cleric = Class("Cleric", new CharacterAttributes { might = 10, intellect = 10, personality = 16, endurance = 12, accuracy = 10, speed = 8, luck = 10 },
                    SpellPointAttribute.Personality, 20, 100, mace, chain, round),
                rogue = Class("Rogue", new CharacterAttributes { might = 12, intellect = 10, personality = 8, endurance = 10, accuracy = 14, speed = 22, luck = 14 },
                    SpellPointAttribute.None, 0, 100, dagger, leather, null),
                mage = Class("Mage", new CharacterAttributes { might = 8, intellect = 18, personality = 10, endurance = 6, accuracy = 8, speed = 6, luck = 10 },
                    SpellPointAttribute.Intellect, 20, 100, staff, robes, null),
                bellQuest = TestRoomQuest.BellQuest(),
                gravecaller = Gravecaller(),
                skeleton = Monster("Skeleton", level: 3, hp: 12, ac: 6, dice: 1, sides: 4, reaction: 0.9f, recovery: 1.2f,
                    speed: 2f, xp: 60, color: new Color(0.88f, 0.86f, 0.76f), height: 1.8f),
                rat = Monster("Giant Rat", level: 1, hp: 5, ac: 2, dice: 1, sides: 2, reaction: 0.5f, recovery: 0.8f,
                    speed: 3f, xp: 20, color: new Color(0.45f, 0.32f, 0.22f), height: 0.8f),
            };

            c.tonic = tonic; c.draught = draught; c.blade = blade; c.jerkin = jerkin; c.buckler = buckler;
            FillStartingItems(c.fighter, tonic, tonic);
            FillStartingItems(c.cleric, tonic, tonic);
            FillStartingItems(c.rogue, tonic);
            FillStartingItems(c.mage, tonic, draught);
            FillLoot(c.skeleton, 4, 14, (tonic, 40f), (dust, 30f), (blade, 10f));
            FillLoot(c.rat, 0, 3, (tonic, 15f));
            UpgradeMonster(c.skeleton, MonsterFamily.Undead, 2, 25f, r => { r.cold = 20; r.poison = 50; });
            UpgradeMonster(c.rat, MonsterFamily.Beast, 1, 5f, null);

            StarterSkills.FillClass(c.fighter, skills, null,
                ("Sword", SkillMastery.Grandmaster, 1), ("Plate", SkillMastery.Grandmaster, 1), ("Shield", SkillMastery.Master, 1),
                ("Arms Training", SkillMastery.Master, 1), ("Axe", SkillMastery.Master, 0), ("Spear", SkillMastery.Master, 0),
                ("Bow", SkillMastery.Master, 0), ("Toughness", SkillMastery.Master, 0));
            StarterSkills.FillClass(c.cleric, skills, new[] { spells["Mend Wounds"], spells["Enfeeble"] },
                ("Mace", SkillMastery.Master, 1), ("Mending Magic", SkillMastery.Grandmaster, 1), ("Spirit Magic", SkillMastery.Grandmaster, 1),
                ("Chain", SkillMastery.Expert, 1), ("Shield", SkillMastery.Master, 1), ("Mind Magic", SkillMastery.Master, 0),
                ("Meditation", SkillMastery.Master, 0), ("Trading", SkillMastery.Expert, 0));
            StarterSkills.FillClass(c.rogue, skills, null,
                ("Dagger", SkillMastery.Grandmaster, 1), ("Leather", SkillMastery.Master, 1), ("Perception", SkillMastery.Master, 1),
                ("Trapcraft", SkillMastery.Grandmaster, 1), ("Bow", SkillMastery.Master, 0), ("Evasion", SkillMastery.Master, 0),
                ("Thievery", SkillMastery.Master, 0), ("Appraisal", SkillMastery.Expert, 0));
            StarterSkills.FillClass(c.mage, skills, new[] { spells["Ember Dart"], spells["Cinder Burst"], spells["Wisp Light"], spells["Stone Ward"] },
                ("Staff", SkillMastery.Expert, 1), ("Fire Magic", SkillMastery.Grandmaster, 1), ("Earth Magic", SkillMastery.Master, 1),
                ("Meditation", SkillMastery.Master, 1), ("Air Magic", SkillMastery.Grandmaster, 0), ("Water Magic", SkillMastery.Master, 0),
                ("Alchemy", SkillMastery.Master, 0), ("Scholarship", SkillMastery.Expert, 0));
            // Someone has to identify and mend loot: Rogue Appraisal, Fighter Repair (rank 1, added once).
            EnsureStartingSkill(c.rogue, skills["Appraisal"], SkillMastery.Expert);
            EnsureStartingSkill(c.fighter, skills["Repair"], SkillMastery.Expert);
            // Ranged attacks: the Fighter starts with a crossbow, the Rogue with a shortbow (Bow rank 1, added once).
            EnsureStartingSkill(c.fighter, skills["Bow"], SkillMastery.Master);
            EnsureStartingSkill(c.rogue, skills["Bow"], SkillMastery.Master);
            FillStartingRanged(c.fighter, StarterEquipment.Find("Light Crossbow"));
            FillStartingRanged(c.rogue, StarterEquipment.Find("Shortbow"));

            var database = LoadOrCreate<GameDatabase>($"{DataRoot}/GameDatabase.asset", "GameDatabase", null);
            if (database.lootAtlas == null)
                database.lootAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Loot.png");
            database.classes = FindAll<CharacterClassDefinition>();
            database.items = FindAll<ItemDefinition>();
            database.spells = FindAll<SpellDefinition>();
            database.monsters = FindAll<MonsterDefinition>();
            database.quests = FindAll<HuntQuestDefinition>();
            database.skills = FindAll<SkillDefinition>();
            database.enchantments = FindAll<EnchantmentDefinition>();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            c.database = database;
            return c;
        }

        private static ItemDefinition Weapon(string name, int dice, int sides, int bonus, float recovery, int w, int h) =>
            LoadOrCreate<ItemDefinition>($"{DataRoot}/Items/{name}.asset", name, i =>
            {
                i.type = ItemType.Weapon;
                i.damageDiceCount = dice;
                i.damageDiceSides = sides;
                i.damageBonus = bonus;
                i.recoveryMultiplier = recovery;
                i.width = w;
                i.height = h;
            });

        private static ItemDefinition Potion(string name, int hp, int sp, int value, string description) =>
            LoadOrCreate<ItemDefinition>($"{DataRoot}/Items/{name}.asset", name, i =>
            {
                i.type = ItemType.Potion;
                i.restoreHitPoints = hp;
                i.restoreSpellPoints = sp;
                i.value = value;
                i.width = 1;
                i.height = 1;
            }, description);

        private static ItemDefinition Misc(string name, int value, string description) =>
            LoadOrCreate<ItemDefinition>($"{DataRoot}/Items/{name}.asset", name, i =>
            {
                i.type = ItemType.Misc;
                i.value = value;
            }, description);

        /// <summary>Sets a description only if the asset has none (keeps hand-written text).</summary>
        private static void Describe(ItemDefinition item, string description)
        {
            var so = new SerializedObject(item);
            var prop = so.FindProperty("description");
            if (!string.IsNullOrEmpty(prop.stringValue)) return;
            prop.stringValue = description;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Gives starter items a price once (the default is 1); hand-set values are kept.</summary>
        private static void SetValue(ItemDefinition item, int value)
        {
            if (item.value != 1) return;
            item.value = value;
            EditorUtility.SetDirty(item);
        }

        private static void FillStartingItems(CharacterClassDefinition c, params ItemDefinition[] items)
        {
            if (c.startingItems != null && c.startingItems.Count > 0) return; // keep hand-set kits
            c.startingItems = new List<ItemDefinition>(items);
            EditorUtility.SetDirty(c);
        }

        /// <summary>Gives a class a starting ranged weapon if it has none yet.</summary>
        private static void FillStartingRanged(CharacterClassDefinition c, ItemDefinition weapon)
        {
            if (c == null || weapon == null || c.startingRangedWeapon != null) return;
            c.startingRangedWeapon = weapon;
            EditorUtility.SetDirty(c);
        }

        private static void FillLoot(MonsterDefinition m, int goldMin, int goldMax, params (ItemDefinition item, float chance)[] drops)
        {
            if (m.goldMax <= 0)
            {
                m.goldMin = goldMin;
                m.goldMax = goldMax;
            }
            if (m.loot == null || m.loot.Count == 0)
            {
                m.loot = new List<LootDrop>();
                foreach (var d in drops) m.loot.Add(new LootDrop { item = d.item, chancePercent = d.chance });
            }
            EditorUtility.SetDirty(m);
        }

        private static void SetDamageType(SpellDefinition spell, DamageType type)
        {
            if (spell == null || spell.damageType != DamageType.Physical) return;
            spell.damageType = type;
            EditorUtility.SetDirty(spell);
        }

        /// <summary>Fills a monster's treasure fields once (while its family is still None): family, level, a random drop.</summary>
        private static void UpgradeMonster(MonsterDefinition m, MonsterFamily family, int treasureLevel, float randomChance,
            System.Action<Resistances> resist)
        {
            if (m.family != MonsterFamily.None) return;
            m.family = family;
            m.treasureLevel = treasureLevel;
            if (m.resistances == null) m.resistances = new Resistances();
            resist?.Invoke(m.resistances);
            if (m.loot == null) m.loot = new List<LootDrop>();
            m.loot.Add(new LootDrop { chancePercent = randomChance, randomTreasureLevel = -1 });
            EditorUtility.SetDirty(m);
        }

        /// <summary>Gives a class a skill at rank 1 if it doesn't start with it (adding access if needed).</summary>
        private static void EnsureStartingSkill(CharacterClassDefinition c, SkillDefinition skill, SkillMastery max)
        {
            if (c == null || skill == null) return;
            if (c.skills == null) c.skills = new List<ClassSkillAccess>();
            var access = c.skills.Find(a => a != null && a.skill == skill);
            if (access == null) c.skills.Add(new ClassSkillAccess { skill = skill, maxMastery = max, startingRank = 1 });
            else if (access.startingRank <= 0) access.startingRank = 1;
            else return;
            EditorUtility.SetDirty(c);
        }

        private static ItemDefinition Wearable(string name, ItemType type, int ac, int w, int h) =>
            LoadOrCreate<ItemDefinition>($"{DataRoot}/Items/{name}.asset", name, i =>
            {
                i.type = type;
                i.armorClass = ac;
                i.width = w;
                i.height = h;
            });

        private static CharacterClassDefinition Class(string name, CharacterAttributes attributes, SpellPointAttribute sp, int baseSp,
            int targetWeight, ItemDefinition weapon, ItemDefinition armor, ItemDefinition shield) =>
            LoadOrCreate<CharacterClassDefinition>($"{DataRoot}/Classes/{name}.asset", name, c =>
            {
                c.startingAttributes = attributes;
                c.spellPointAttribute = sp;
                c.baseSpellPoints = baseSp;
                c.spellPointsPerLevel = baseSp > 0 ? 3 : 0;
                c.targetWeight = targetWeight;
                c.startingWeapon = weapon;
                c.startingArmor = armor;
                c.startingShield = shield;
            });

        internal static MonsterDefinition Gravecaller() =>
            LoadOrCreate<MonsterDefinition>($"{DataRoot}/Monsters/Gravecaller.asset", "Gravecaller", m =>
            {
                m.family = MonsterFamily.Undead;
                m.level = 4;
                m.hitPoints = 16;
                m.armorClass = 7;
                m.attackRange = 8.5f;
                m.aggroRange = 10f;
                m.reactionTime = 1.15f;
                m.recovery = 2.4f;
                m.damageDiceSides = 5;
                m.damageBonus = 1;
                m.attackDamageType = DamageType.Cold;
                m.projectileSpeed = 8f;
                m.resistances.cold = 40;
                m.resistances.poison = 50;
                m.experience = 100;
                m.goldMin = 18;
                m.goldMax = 32;
                UniqueTreasures.BindLantern(m);
                m.placeholderColor = new Color(0.4f, 0.82f, 1f);
                m.spriteHeight = 2f;
            }, "A shade bound to the old stones. Its frost bolts strike where you stood.");

        private static MonsterDefinition Monster(string name, int level, int hp, int ac, int dice, int sides, float reaction, float recovery,
            float speed, int xp, Color color, float height) =>
            LoadOrCreate<MonsterDefinition>($"{DataRoot}/Monsters/{name}.asset", name, m =>
            {
                m.level = level;
                m.hitPoints = hp;
                m.armorClass = ac;
                m.damageDiceCount = dice;
                m.damageDiceSides = sides;
                m.reactionTime = reaction;
                m.recovery = recovery;
                m.moveSpeed = speed;
                m.experience = xp;
                m.placeholderColor = color;
                m.spriteHeight = height;
            });

        private static void SetItemSkill(ItemDefinition item, SkillDefinition skill)
        {
            if (item.skill != null) return; // keep hand-set values
            item.skill = skill;
            EditorUtility.SetDirty(item);
        }

        /// <summary>Loads an existing asset untouched, or creates it and runs setup once.</summary>
        internal static T LoadOrCreate<T>(string path, string displayName, System.Action<T> setup, string description = null) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = displayName;
            setup?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            // Give GameDataAssets their display name and id.
            if (asset is GameDataAsset)
            {
                var so = new SerializedObject(asset);
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("id").stringValue = IdFor(asset, displayName);
                if (description != null) so.FindProperty("description").stringValue = description;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return asset;
        }

        private static string IdFor(ScriptableObject asset, string displayName)
        {
            string prefix = asset is HuntQuestDefinition ? "quest" : asset is ItemDefinition ? "item" : asset is MonsterDefinition ? "monster" : asset is CharacterClassDefinition ? "class"
                : asset is SkillDefinition ? "skill" : asset is SpellDefinition ? "spell" : "data";
            return prefix + "." + displayName.Trim().ToLowerInvariant().Replace(' ', '_');
        }

        private static List<T> FindAll<T>() where T : ScriptableObject
        {
            var list = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            return list;
        }

        // ---------------------------------------------------------------- scene

        private static void BuildScene(StarterContent content)
        {
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Keep lighting and post-processing; regenerate everything else.
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<Light>() != null || root.GetComponent<Volume>() != null) continue;
                Object.DestroyImmediate(root);
            }

            var stone = Material("Stone", new Color(0.42f, 0.40f, 0.38f));
            var floorMat = Material("Floor", new Color(0.30f, 0.27f, 0.22f));
            var pillarMat = Material("Pillar", new Color(0.35f, 0.33f, 0.40f));

            var level = new GameObject("Level");
            Block(level.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), floorMat);
            Block(level.transform, "Wall N", new Vector3(0, 2, 15), new Vector3(30, 4, 1), stone);
            Block(level.transform, "Wall S", new Vector3(0, 2, -15), new Vector3(30, 4, 1), stone);
            Block(level.transform, "Wall E", new Vector3(15, 2, 0), new Vector3(1, 4, 30), stone);
            Block(level.transform, "Wall W", new Vector3(-15, 2, 0), new Vector3(1, 4, 30), stone);
            Block(level.transform, "Pillar A", new Vector3(-4, 1.5f, 0), new Vector3(1.5f, 3, 1.5f), pillarMat);
            Block(level.transform, "Pillar B", new Vector3(4, 1.5f, 2), new Vector3(1.5f, 3, 1.5f), pillarMat);

            var systems = new GameObject("Game Systems");
            var input = systems.AddComponent<GameInput>();
            var so = new SerializedObject(input);
            so.FindProperty("actions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            systems.AddComponent<GameModeManager>();
            systems.AddComponent<CombatTurnManager>();
            systems.AddComponent<AudioSource>();
            systems.AddComponent<CombatAudio>();
            systems.AddComponent<PlayerHUD>().partyPortraits = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Party.png");
            systems.AddComponent<SpellbookUI>();
            systems.AddComponent<SkillsUI>();
            systems.AddComponent<CharacterSheetUI>();
            systems.AddComponent<InventoryUI>().paperdoll = new PaperdollArt
            {
                heroes = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollHeroes.png"),
                armor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollArmor.png"),
                weapons = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollWeapons.png"),
                regalia = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollRegalia.png"),
                alcove = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollAlcove.png"),
                arsenal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/DollArsenal.png"),
            };
            systems.AddComponent<PauseMenu>();
            systems.AddComponent<LootManager>();
            systems.AddComponent<SaveManager>().database = content.database;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Party rig: the CharacterController capsule is the party's body; the camera is its eyes.
            var party = new GameObject("Party");
            party.transform.position = new Vector3(0, 1f, -10f);
            var cc = party.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = Vector3.zero;
            party.AddComponent<FirstPersonController>();
            var pm = party.AddComponent<PartyManager>();
            // Bonus skill points let the test room try the skills screen at once (Oriel can reach Expert Fire for Cinder Burst).
            pm.startingParty = new[]
            {
                new PartyMemberSetup { name = "Aldric", characterClass = content.fighter, bonusSkillPoints = 10 },
                new PartyMemberSetup { name = "Maren", characterClass = content.cleric, bonusSkillPoints = 10 },
                new PartyMemberSetup { name = "Vex", characterClass = content.rogue, bonusSkillPoints = 10 },
                new PartyMemberSetup { name = "Oriel", characterClass = content.mage, bonusSkillPoints = 10 },
            };
            party.AddComponent<TargetingSystem>();
            party.AddComponent<PlayerAttack>();
            party.AddComponent<SpellCaster>();

            var camGo = new GameObject("Party Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(party.transform, false);
            camGo.transform.localPosition = new Vector3(0, 0.6f, 0);
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;

            var monsters = new GameObject("Monsters");
            SpawnMonster(monsters.transform, content.skeleton, new Vector3(-2, 0, 6), "testroom.skeleton.1");
            SpawnMonster(monsters.transform, content.skeleton, new Vector3(3, 0, 8), "testroom.skeleton.2");
            SpawnMonster(monsters.transform, content.rat, new Vector3(0, 0, 4), "testroom.rat.1");

            SpawnGravecaller(monsters.transform, content.gravecaller);

            var pickups = new GameObject("Pickups");
            Pickup(pickups.transform, "testroom.pickup.tonic", new Vector3(1.5f, 0, -8f), 0, content.tonic);
            Pickup(pickups.transform, "testroom.pickup.jerkin", new Vector3(-5.5f, 0, -1.5f), 0, content.jerkin);
            Pickup(pickups.transform, "testroom.pickup.buckler", new Vector3(6f, 0, 3f), 25, content.buckler, content.draught);
            Pickup(pickups.transform, "testroom.pickup.coins", new Vector3(-8f, 0, 10f), 40);
            var chest = Pickup(pickups.transform, "testroom.pickup.chest", new Vector3(8f, 0, 10f), 0);
            chest.treasureLevel = 3;
            chest.randomSlots = 4;
            var hoard = Pickup(pickups.transform, "testroom.pickup.hoard", new Vector3(-8f, 0, -8f), 0);
            hoard.treasureLevel = 5;
            hoard.randomSlots = 3;
            TestRoomDoors.Build(level.transform, party.transform, pickups.transform);
            TestRoomQuest.Build(systems, level.transform, content.bellQuest);
            TestRoomLighting.Build(level.transform);
            TestRoomShop.Build(systems, level.transform, content.database);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = party;
        }

        internal static void SpawnGravecaller(Transform parent, MonsterDefinition definition) =>
            SpawnMonster(parent, definition, new Vector3(-10, 0, 7), "testroom.gravecaller.1");

        private static void SpawnMonster(Transform parent, MonsterDefinition definition, Vector3 position, string saveId)
        {
            var root = new GameObject(definition.DisplayName);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<SaveableId>().SetId(saveId);

            var cc = root.AddComponent<CharacterController>();
            cc.height = Mathf.Max(0.6f, definition.spriteHeight);
            cc.radius = Mathf.Min(0.4f, cc.height * 0.4f);
            cc.center = new Vector3(0, cc.height / 2f + 0.02f, 0);

            var health = root.AddComponent<MonsterHealth>();
            health.definition = definition;
            root.AddComponent<MonsterAI>();

            var billboard = new GameObject("Billboard", typeof(BillboardSprite));
            billboard.transform.SetParent(root.transform, false);
            var sprite = new GameObject("Sprite", typeof(SpriteRenderer), typeof(MonsterVisual));
            sprite.transform.SetParent(billboard.transform, false);
        }

        private static WorldPickup Pickup(Transform parent, string saveId, Vector3 position, int gold, params ItemDefinition[] items)
        {
            var go = new GameObject("Pickup " + saveId.Substring(saveId.LastIndexOf('.') + 1));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<SaveableId>().SetId(saveId);
            var pickup = go.AddComponent<WorldPickup>();
            pickup.gold = gold;
            pickup.items = new List<ItemDefinition>(items);
            return pickup;
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.isStatic = true;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        internal static Material Material(string name, Color color)
        {
            string path = $"{MaterialRoot}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            Directory.CreateDirectory(MaterialRoot);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
