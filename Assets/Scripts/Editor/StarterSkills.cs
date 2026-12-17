using System.Collections.Generic;
using Fangwood.Data;
using UnityEditor;
using UnityEngine;

namespace Fangwood.Editor
{
    /// <summary>
    /// Starter skill and spell content for Build Test Room: the 35 skills (weapons, armor, magic schools, misc)
    /// and the first six spells, plus class skill access. Existing assets are never overwritten, so tuning done
    /// in the Inspector survives a rebuild; empty class skill/spell lists are filled once.
    /// </summary>
    internal static class StarterSkills
    {
        private const string SkillRoot = "Assets/Data/Skills";
        private const string SpellRoot = "Assets/Data/Spells";

        private static SkillTier T(string summary, float attack = 0, float damage = 0, float ac = 0, float recovery = 0,
            float hp = 0, float sp = 0, float xp = 0) => new SkillTier(summary, attack, damage, ac, recovery, hp, sp, xp);

        public static Dictionary<string, SkillDefinition> Create()
        {
            var all = new Dictionary<string, SkillDefinition>();
            void Add(string name, SkillCategory category, SkillAppliesWhen when, string description,
                SkillTier basic, SkillTier expert, SkillTier master, SkillTier grandmaster)
            {
                all[name] = TestRoomBuilder.LoadOrCreate<SkillDefinition>($"{SkillRoot}/{name}.asset", name, s =>
                {
                    s.category = category;
                    s.appliesWhen = when;
                    s.basic = basic;
                    s.expert = expert;
                    s.master = master;
                    s.grandmaster = grandmaster;
                }, description);
            }

            // ---- weapons: bonuses count while wielding a weapon that uses the skill
            const SkillAppliesWhen wield = SkillAppliesWhen.WieldingThisWeapon;
            Add("Sword", SkillCategory.Weapon, wield, "Blades of a forearm's length or more, used with balance rather than weight.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and 2% quicker recovery per rank", attack: 1, recovery: 0.02f),
                T("+1 attack, +0.5 damage and 2% quicker recovery per rank", attack: 1, damage: 0.5f, recovery: 0.02f),
                T("+2 attack, +0.5 damage and 2% quicker recovery per rank", attack: 2, damage: 0.5f, recovery: 0.02f));
            Add("Dagger", SkillCategory.Weapon, wield, "Short blades: quick, quiet and close.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and 3% quicker recovery per rank", attack: 1, recovery: 0.03f),
                T("+1 attack, +0.5 damage and 3% quicker recovery per rank", attack: 1, damage: 0.5f, recovery: 0.03f),
                T("+1.5 attack, +1 damage and 3% quicker recovery per rank", attack: 1.5f, damage: 1, recovery: 0.03f));
            Add("Axe", SkillCategory.Weapon, wield, "Hafted blades that trade finesse for bite.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and +0.5 damage per rank", attack: 1, damage: 0.5f),
                T("+1 attack and +1 damage per rank", attack: 1, damage: 1),
                T("+1.5 attack, +1 damage and 2% quicker recovery per rank", attack: 1.5f, damage: 1, recovery: 0.02f));
            Add("Spear", SkillCategory.Weapon, wield, "Long shafts that keep a foe at the point.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and +0.5 damage per rank", attack: 1, damage: 0.5f),
                T("+1 attack, +0.5 damage and +0.5 AC per rank", attack: 1, damage: 0.5f, ac: 0.5f),
                T("+1.5 attack, +1 damage and +0.5 AC per rank", attack: 1.5f, damage: 1, ac: 0.5f));
            Add("Mace", SkillCategory.Weapon, wield, "Flanged heads and hammers that crack whatever they meet.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and +0.5 damage per rank", attack: 1, damage: 0.5f),
                T("+1 attack and +1 damage per rank", attack: 1, damage: 1),
                T("+1.5 attack and +1.5 damage per rank", attack: 1.5f, damage: 1.5f));
            Add("Staff", SkillCategory.Weapon, wield, "A long staff held in both hands, as much a guard as a weapon.",
                T("+1 attack per rank", attack: 1),
                T("+1 attack and +0.5 AC per rank", attack: 1, ac: 0.5f),
                T("+1 attack, +0.5 damage and +1 AC per rank", attack: 1, damage: 0.5f, ac: 1),
                T("+1.5 attack, +0.5 damage and +1 AC per rank", attack: 1.5f, damage: 0.5f, ac: 1));
            Add("Bow", SkillCategory.Weapon, wield, BowDescription,
                T("+1 attack per rank", attack: 1),
                T("+1 attack and 2% quicker recovery per rank", attack: 1, recovery: 0.02f),
                T("+1 attack, +0.5 damage and 2% quicker recovery per rank", attack: 1, damage: 0.5f, recovery: 0.02f),
                T("+2 attack, +0.5 damage and 2% quicker recovery per rank", attack: 2, damage: 0.5f, recovery: 0.02f));
            Add("Unarmed", SkillCategory.Weapon, SkillAppliesWhen.Unarmed, "Fists, feet and elbows, when no weapon is in hand.",
                T("+1 attack and +0.5 damage per rank", attack: 1, damage: 0.5f),
                T("+1 attack and +1 damage per rank", attack: 1, damage: 1),
                T("+1.5 attack, +1 damage and 2% quicker recovery per rank", attack: 1.5f, damage: 1, recovery: 0.02f),
                T("+2 attack, +1.5 damage and 3% quicker recovery per rank", attack: 2, damage: 1.5f, recovery: 0.03f));
            Add("Firearms", SkillCategory.Weapon, wield, FirearmsDescription,
                T("+1 attack per rank", attack: 1),
                T("+1.5 attack per rank", attack: 1.5f),
                T("+2 attack per rank", attack: 2),
                T("+2 attack and 2% quicker recovery per rank", attack: 2, recovery: 0.02f));

            // ---- armor
            Add("Leather", SkillCategory.Armor, SkillAppliesWhen.WearingThisArmor, "Moving and fighting in leather and hide.",
                T("+1 AC per rank", ac: 1), T("+1.5 AC per rank", ac: 1.5f), T("+2 AC per rank", ac: 2), T("+2.5 AC per rank", ac: 2.5f));
            Add("Chain", SkillCategory.Armor, SkillAppliesWhen.WearingThisArmor, "Wearing linked mail without being worn down by it.",
                T("+1 AC per rank", ac: 1), T("+1.5 AC per rank", ac: 1.5f), T("+2 AC per rank", ac: 2), T("+2.5 AC per rank", ac: 2.5f));
            Add("Plate", SkillCategory.Armor, SkillAppliesWhen.WearingThisArmor, "Fighting inside a shell of fitted steel.",
                T("+1 AC per rank", ac: 1), T("+1.5 AC per rank", ac: 1.5f), T("+2 AC per rank", ac: 2), T("+2 AC and +1 HP per rank", ac: 2, hp: 1));
            Add("Shield", SkillCategory.Armor, SkillAppliesWhen.UsingThisShield, "Putting a shield where the blow lands.",
                T("+1 AC per rank", ac: 1), T("+1.5 AC per rank", ac: 1.5f), T("+2 AC per rank", ac: 2), T("+2.5 AC per rank", ac: 2.5f));
            Add("Evasion", SkillCategory.Armor, SkillAppliesWhen.Unarmored, "Not being where the blow lands. Only without body armor (robes are fine).",
                T("+1 AC per rank", ac: 1), T("+1.5 AC per rank", ac: 1.5f), T("+2 AC per rank", ac: 2), T("+3 AC per rank", ac: 3));

            // ---- magic schools: no passive bonus; rank scales spell power and mastery unlocks spells
            void School(string name, string description) => Add(name, SkillCategory.Magic, SkillAppliesWhen.Never, description,
                T("Casts the school's Basic spells. Spell power grows with rank."),
                T("Casts Expert spells of the school."),
                T("Casts Master spells of the school."),
                T("Casts Grandmaster spells of the school."));
            School("Fire Magic", "Flame, ember and heat.");
            School("Air Magic", "Wind, lightning and the open sky.");
            School("Water Magic", "Ice, tide and the cold deep.");
            School("Earth Magic", "Stone, root and the weight of the ground.");
            School("Spirit Magic", "The bonds between living things, for help or harm.");
            School("Mind Magic", "Thought, fear and will.");
            School("Mending Magic", "Knitting flesh and easing ailments.");
            School("Radiant Magic", "Pure light, and what it reveals and burns.");
            School("Shadow Magic", "Cold power drawn from darkness and decay.");

            // ---- misc
            Add("Arms Training", SkillCategory.Misc, SkillAppliesWhen.Always, "General drilling with any weapon.",
                T("+0.5 attack per rank", attack: 0.5f),
                T("+1 attack per rank", attack: 1),
                T("+1 attack and +0.5 damage per rank", attack: 1, damage: 0.5f),
                T("+1 attack, +1 damage and 1% quicker recovery per rank", attack: 1, damage: 1, recovery: 0.01f));
            Add("Toughness", SkillCategory.Misc, SkillAppliesWhen.Always, "Hard living and harder training: more hit points.",
                T("+1 HP per rank", hp: 1), T("+2 HP per rank", hp: 2), T("+3 HP per rank", hp: 3), T("+4 HP per rank", hp: 4));
            Add("Meditation", SkillCategory.Misc, SkillAppliesWhen.Always, "Stillness that deepens a caster's reserves. Needs a spell point pool.",
                T("+1 SP per rank", sp: 1), T("+2 SP per rank", sp: 2), T("+3 SP per rank", sp: 3), T("+4 SP per rank", sp: 4));
            Add("Scholarship", SkillCategory.Misc, SkillAppliesWhen.Always, "Learning more from every fight.",
                T("+2% experience per rank", xp: 2), T("+3% experience per rank", xp: 3), T("+4% experience per rank", xp: 4), T("+5% experience per rank", xp: 5));
            void Utility(string name, string description) => Add(name, SkillCategory.Misc, SkillAppliesWhen.Never, description,
                T("No effect yet."), T("No effect yet."), T("No effect yet."), T("No effect yet."));
            Utility("Perception", "Noticing hidden things: secret doors, ambushes, a glint in the dark.");
            Utility("Trapcraft", "Finding and disarming traps on chests and doors.");
            Utility("Appraisal", "Telling what an unknown item is and what it is worth.");
            Utility("Monster Lore", "Knowing a creature's strengths and weaknesses at a glance.");
            Utility("Repair", "Mending broken weapons and armor.");
            Add("Trading", SkillCategory.Misc, SkillAppliesWhen.Never, "Better prices from merchants.",
                T("Each rank adds 1 power. Each point cuts the buy rate by 2 percentage points and raises the sell rate by 1."),
                T("Each rank adds 2 power."), T("Each rank adds 3 power."),
                T("Best rates. Buy at full value and sell at 60% of known value."));
            Utility("Thievery", "Taking what isn't offered without being caught.");
            Utility("Alchemy", "Brewing potions from reagents.");

            UpdateDescription(all["Bow"], OldBowDescription, BowDescription);
            UpdateDescription(all["Firearms"], OldFirearmsDescription, FirearmsDescription);

            AssetDatabase.SaveAssets();
            return all;
        }

        private const string OldBowDescription = "Shooting at range. (Ranged attacks arrive in a later update.)";
        private const string BowDescription = "Bows and crossbows. A character with one in the ranged slot shoots whenever the target is beyond melee reach.";
        private const string OldFirearmsDescription = "Black-powder weapons. Rare, loud and not taught by any guild yet.";
        private const string FirearmsDescription = "Black-powder weapons in the ranged slot: rare, loud and slow to reload. Not taught by any guild yet.";

        /// <summary>Replaces a skill's description only while it is still the old generated text (keeps hand-written text).</summary>
        private static void UpdateDescription(SkillDefinition skill, string oldText, string newText)
        {
            if (skill == null) return;
            var so = new SerializedObject(skill);
            var prop = so.FindProperty("description");
            if (prop == null || prop.stringValue != oldText) return;
            prop.stringValue = newText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Dictionary<string, SpellDefinition> CreateSpells(Dictionary<string, SkillDefinition> skills)
        {
            var all = new Dictionary<string, SpellDefinition>();
            void Add(string name, string description, System.Action<SpellDefinition> setup) =>
                all[name] = TestRoomBuilder.LoadOrCreate($"{SpellRoot}/{name}.asset", name, setup, description);

            Add("Ember Dart", "A dart of glowing embers that flies to one foe.", s =>
            {
                s.school = skills["Fire Magic"]; s.requiredMastery = SkillMastery.Basic;
                s.spellPointCost = 4; s.recovery = 1.5f;
                s.targeting = SpellTargeting.Projectile; s.effect = SpellEffect.Damage;
                s.range = 20f; s.projectileSpeed = 14f;
                s.baseDice = 0; s.dicePerRank = 1; s.diceSides = 4; s.flatAmount = 2;
                s.color = new Color(1f, 0.55f, 0.15f);
            });
            Add("Cinder Burst", "A slow ball of cinders that bursts on impact, burning everything nearby.", s =>
            {
                s.school = skills["Fire Magic"]; s.requiredMastery = SkillMastery.Expert;
                s.spellPointCost = 8; s.recovery = 2f;
                s.targeting = SpellTargeting.ProjectileBurst; s.effect = SpellEffect.Damage;
                s.range = 20f; s.projectileSpeed = 10f; s.radius = 4f;
                s.baseDice = 0; s.dicePerRank = 1; s.diceSides = 6; s.flatAmount = 0;
                s.color = new Color(1f, 0.32f, 0.08f);
            });
            Add("Wisp Light", "Calls a drifting wisp that lights the way around the party.", s =>
            {
                s.school = skills["Fire Magic"]; s.requiredMastery = SkillMastery.Basic;
                s.spellPointCost = 2; s.recovery = 1f;
                s.targeting = SpellTargeting.Party; s.effect = SpellEffect.Light;
                s.durationBase = 120f; s.durationPerRank = 30f;
                s.magnitudeBase = 2f; s.magnitudePerRank = 0.5f;
                s.color = new Color(1f, 0.9f, 0.65f);
            });
            Add("Mend Wounds", "Closes the wounds of the most badly hurt companion.", s =>
            {
                s.school = skills["Mending Magic"]; s.requiredMastery = SkillMastery.Basic;
                s.spellPointCost = 3; s.recovery = 1.5f;
                s.targeting = SpellTargeting.InjuredAlly; s.effect = SpellEffect.Heal;
                s.baseDice = 0; s.dicePerRank = 1; s.diceSides = 3; s.flatAmount = 4;
                s.color = new Color(0.4f, 1f, 0.5f);
            });
            Add("Stone Ward", "Hardens the party's skin like weathered stone for a while.", s =>
            {
                s.school = skills["Earth Magic"]; s.requiredMastery = SkillMastery.Basic;
                s.spellPointCost = 5; s.recovery = 1.5f;
                s.targeting = SpellTargeting.Party; s.effect = SpellEffect.ArmorClass;
                s.durationBase = 90f; s.durationPerRank = 15f;
                s.magnitudeBase = 3f; s.magnitudePerRank = 1f;
                s.color = new Color(0.65f, 0.6f, 0.5f);
            });
            Add("Enfeeble", "Saps one foe's strength: it deals half damage for a while.", s =>
            {
                s.school = skills["Spirit Magic"]; s.requiredMastery = SkillMastery.Basic;
                s.spellPointCost = 4; s.recovery = 1.5f;
                s.targeting = SpellTargeting.Enemy; s.effect = SpellEffect.Weaken;
                s.range = 20f; s.damageMultiplier = 0.5f;
                s.durationBase = 30f; s.durationPerRank = 5f;
                s.color = new Color(0.7f, 0.45f, 1f);
            });

            AssetDatabase.SaveAssets();
            return all;
        }

        /// <summary>Fills a class's skill access and starting spells if they are still empty.</summary>
        public static void FillClass(CharacterClassDefinition c, Dictionary<string, SkillDefinition> skills,
            SpellDefinition[] startingSpells, params (string skill, SkillMastery max, int startingRank)[] access)
        {
            bool changed = false;
            if (c.skills == null || c.skills.Count == 0)
            {
                c.skills = new List<ClassSkillAccess>();
                foreach (var (skill, max, rank) in access)
                    c.skills.Add(new ClassSkillAccess { skill = skills[skill], maxMastery = max, startingRank = rank });
                changed = true;
            }
            if (startingSpells != null && (c.startingSpells == null || c.startingSpells.Count == 0))
            {
                c.startingSpells = new List<SpellDefinition>(startingSpells);
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(c);
        }
    }
}
