# Equipment Tiers, Treasure and Enchantment

Status (16 Dec 2026): **decisions settled, first implementation in.** Section 11 records Krieger's answers. Section 10
says what is built and what is still to do. Everything named here is original to Fangwood Keep: the structure (graded base
items, treasure levels, random enchantments, artifacts, identify/repair) follows the classic party-RPG pattern, but no item,
enchantment or artifact name comes from another game.

---

## 1. Goals

- Loot gets visibly better deeper in, without a level-scaled "everything is +1" treadmill.
- A plain base item is recognizable at a glance ("a Felling Axe, that's good"); enchantments sit on top.
- Utility skills get a job: **Appraisal** identifies, **Repair** mends, **Trading** sets prices.
- Every rolled item is a *record* (base + rolled properties) saved as rolled. Re-tuning tables never changes owned items.
- Old-school readability: small numbers, shown plainly, few kinds of property.

## 2. Equipment slots

Eleven slots per character (decided; gloves added on 16 Dec 2026):

| Slot | Holds |
|---|---|
| Main hand | any melee weapon |
| Off hand | a shield, or a second one-handed weapon that allows it (daggers, one-handed swords) |
| Ranged | bows, crossbows and firearms: the member shoots with it whenever the target is beyond melee reach |
| Body | body armor or robes |
| Helm, Cloak, Gloves, Boots | one each |
| Amulet | one |
| Ring | two |

- A **two-handed** weapon in the main hand leaves the off hand empty: equipping one pushes the off-hand item out, and
  nothing can go into the off hand while it is held.
- **Dual wielding:** an off-hand weapon adds its own dice and bonus to every melee hit; the slower of the two weapons sets
  recovery. Only items marked `offHandAllowed` can go there (daggers and one-handed swords in the starter content).
- Helms, cloaks, gloves, boots, rings and amulets need no skill. Weapons, armor and shields still need their skill.

## 3. Base item families and tiers

Each family is tied to the skill that uses it and has up to five **base tiers**. A base tier is an ordinary
`ItemDefinition` with `baseTier` set; nothing about it is random. Two-handed weapons are **their own families**
(decided), not the top of the one-handed ones. Existing starter items keep their ids and slot in unchanged.

### 3.1 One-handed weapons

| Tier | Sword (1x4, rec 1.0, off hand) | Dagger (1x2, rec 0.8, off hand) | Axe (1x3, rec 1.05) | Spear (1x5, rec 1.0) | Mace (1x3, rec 1.1) |
|---|---|---|---|---|---|
| 1 | Iron Shortsword 1d5+1 | Skinning Knife 1d3+1 | Hatchet 1d6 | Hunting Spear 1d5+1 | Cudgel 1d4+1 |
| 2 | Longsword *(existing)* 1d5+2 | Dagger *(existing)* 1d4 | Bearded Axe 1d8+1 | Boar Spear 1d6+2 | Mace *(existing)* 1d5+1 |
| 3 | Fenreach Broadsword 2d4+3 | Fenwright Dirk 1d5+2 | Felling Axe 2d5+2 | Ashshaft Partisan 2d4+3 | Flanged Mace 2d3+3 |
| 4 | Thornwarden Blade 2d5+4 | Wasp Stiletto 1d6+3 | Reaver's Axe 2d6+3 | Wolfsting Spear 2d5+4 | Warhammer 2d4+4 |
| 5 | Duskmere Sabre 2d5+6 | Nightglass Kris 2d4+4 | Stormcleaver 2d6+5 | Starpoint Spear 2d6+5 | Dawnbell Mace 2d5+5 |

The **Gravewarden Blade** (1d6+3) stays a named find: tier 0 (never rolled at random) with a fixed Gravebane enchantment.

### 3.2 Two-handed weapons

Slower, harder hitting, no shield. Same skills as their one-handed cousins.

| Tier | Greatsword (Sword, 2x5, rec 1.25) | Greataxe (Axe, 2x4, rec 1.3) | Polearm (Spear, 2x5, rec 1.25) | Maul (Mace, 2x4, rec 1.35) | Staff (Staff, 1x4, rec 1.1, +SP) |
|---|---|---|---|---|---|
| 1 | Woodsman's Greatsword 2d4+2 | Woodcutter's Greataxe 2d4+2 | Bill Hook 2d4+2 | Stonebreaker Sledge 2d4+2 | Staff *(existing)* 1d3 |
| 2 | Barrowblade 2d5+3 | Bearded Greataxe 2d5+3 | Woodland Glaive 2d5+3 | Iron Maul 2d5+3 | Quarterstaff 1d4+1, +2 SP |
| 3 | Oathless Greatsword 2d6+5 | Headsman's Axe 2d6+5 | Fenwatch Halberd 2d6+5 | Cragmaul 2d6+5 | Ironshod Staff 1d6+2, +4 SP |
| 4 | Thornwarden Greatblade 3d5+6 | Wyrmsplitter 3d5+6 | Glaivehook 3d5+6 | Gravebell Maul 3d5+6 | Runewood Staff 2d4+2, +7 SP |
| 5 | Sunwrought Greatblade 3d6+8 | Thunderbite Greataxe 3d6+8 | Skyreach Halberd 3d6+8 | Earthshaker Maul 3d6+8 | Stormheart Staff 2d5+3, +10 SP |

### 3.3 Ranged

| Tier | Bow (Bow, rec 1.2) | Crossbow (Bow, 2x3/2x4, rec 1.4) | Firearms (rare, treasure level 5+ in practice) |
|---|---|---|---|
| 1 | Shortbow 1d5 | Light Crossbow 1d6+1 | |
| 2 | Hunting Bow 1d6+1 | Hunter's Crossbow 1d8+2 | |
| 3 | Longbow 1d8+2 | Heavy Crossbow 2d5+3 | |
| 4 | Hornbow 2d5+2 | Windlass Arbalest 2d6+5 | Wheellock Dragoon 2d6+2, rec 1.3 |
| 5 | Galeheart Warbow 2d6+4 | Thornhollow Arbalest 3d5+6 | Thunder-Musket 3d6+4, rec 1.6 |

Shots add no Might bonus; the ranged weapon's skill adds attack (and, from Expert, damage and quicker recovery).

### 3.4 Body armor, robes and shields

| Tier | Leather (2x3) | AC | Chain (3x3) | AC | Plate (3x4) | AC | Shield (Shield skill) | AC |
|---|---|---|---|---|---|---|---|---|
| 1 | Padded Jack | 3 | Ringmail Shirt | 6 | Breastplate and Tassets | 9 | Round Shield *(existing)*, Ashwood Buckler *(existing)* | 3 / 4 |
| 2 | Leather Armor *(existing)* | 5 | Chain Mail *(existing)* | 8 | Plate Armor *(existing)* | 12 | Kite Shield *(existing)* | 5 |
| 3 | Brackenhide Jerkin *(existing)* | 7 | Double Hauberk | 11 | Fieldplate | 16 | Ironbound Heater | 8 |
| 4 | Drakescale Coat | 10 | Riverscale Hauberk | 14 | Bastion Plate | 20 | Wolfsong Shield | 11 |
| 5 | Nightwing Leathers | 13 | Moonlink Mail | 17 | Dawnforged Plate | 24 | Lanternward Shield | 14 |

Robes need no skill and work with Evasion: Robes *(existing)* AC 1 / Scholar's Robe AC 2, +3 SP / Warded Vestment AC 3, +6 SP.

### 3.5 Accessories

| Tier | Helm | AC | Cloak | AC | Gloves | AC | Boots | AC | Ring | Amulet |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Leather Cap | 1 | Wool Mantle | 1 | Work Gloves | 1 | Soft Boots | 1 | Copper Band | Bone Charm |
| 2 | Iron Skullcap | 2 | Oilskin Cloak | 2 | Studded Gloves | 2 | Riding Boots | 2 | Silver Ring | Copper Torc |
| 3 | Nasal Helm | 3 | Fenwalker Cloak | 2 | Mailed Mitts | 3 | Greaved Boots | 3 | Gold Signet | Silver Locket |
| 4 | Barbute | 5 | Ravenfeather Cloak | 3 | Plated Gauntlets | 4 | Ironclad Sabatons | 4 | Moonstone Ring | Jade Pendant |
| 5 | Crowned Greathelm | 6 | Starlit Mantle | 4 | Emberforged Gauntlets | 5 | Stridewarden Boots | 5 | Starsilver Ring | Starsilver Amulet |

Rings and amulets have no stats of their own: they exist to carry enchantments and are always rolled with one.
Values for every item are in the assets (`Assets/Data/Items/Tiers`), roughly tripling per tier.

## 4. Treasure levels

Every source of random loot has a **treasure level (TL) 1-6**.

### 4.1 Where TL comes from

- **Monsters:** `MonsterDefinition.treasureLevel`. Rough guide: monster level 1-4 → TL1, 5-9 → TL2, 10-19 → TL3,
  20-34 → TL4, 35-59 → TL5, 60+ → TL6; bosses one or two higher. Test Room: rat TL1, skeleton TL2.
- **Loot table entries:** a `LootDrop` names a fixed item (as before) **or**, with the item empty, sets
  `randomTreasureLevel` (1-6, or -1 for the monster's own TL) and a `randomCategory` (Any, Weapon, Armor, Jewelry,
  Consumable).
- **Chests:** a placed `WorldPickup` with `treasureLevel` and `randomSlots`. Each slot is a random item, or (25%) gold from
  the TL's range. Slots are rolled once, the first time anything needs the contents (taking, saving), and are saved as
  rolled from then on, so reloading never re-rolls a chest. Test Room: a TL3 chest (4 slots) and a TL5 hoard (3 slots).

### 4.2 What TL rolls

Tunable on the GameDatabase asset (`treasure`):

| TL | Base tier weights T1/T2/T3/T4/T5 | Enchant chance | Standard magnitude | Special chance | Second enchantment | Gold per chest slot |
|---|---|---|---|---|---|---|
| 1 | 80 / 20 / 0 / 0 / 0 | 0% | +1 | 0% | 0% | 5-30 |
| 2 | 40 / 50 / 10 / 0 / 0 | 15% | +1 to +3 | 0% | 0% | 20-80 |
| 3 | 10 / 45 / 40 / 5 / 0 | 30% | +3 to +6 | 10% | 0% | 60-200 |
| 4 | 0 / 20 / 50 / 30 / 0 | 40% | +6 to +10 | 20% | 0% | 150-500 |
| 5 | 0 / 0 / 30 / 50 / 20 | 50% | +10 to +15 | 30% | 25% | 400-1200 |
| 6 | 0 / 0 / 10 / 45 / 45 | 60% | +15 to +20 | 40% | 25% | 1000-3000 |

Category weights: weapon 30, armor (body, shield, helm, cloak, gloves, boots) 35, jewelry 15, consumable 20.

Rolling one item: category → base tier by the weights (among tiers that have items) → a base item of that tier →
enchant check (always for rings and amulets) → special or standard → maybe a second, standard enchantment (never the same
one twice) → **unidentified** if it has any enchantment or its base tier is 4+.

## 5. Enchantments

`EnchantmentDefinition` assets (`Assets/Data/Enchantments`, id prefix `ench.`). A rolled enchantment is that id plus a
magnitude.

### 5.1 Standard (suffix, magnitude from the TL row times a scale, rounded up)

| Asset | Suffix | Effect | Scale | Allowed on |
|---|---|---|---|---|
| Oakheart / Lamplight / Hearthsong / Deeproot / Falconsight / Quickwater / Fair Wind | of the Oakheart, … | +Might / Intellect / Personality / Endurance / Accuracy / Speed / Luck | ×1 | anything |
| Hale Blood | of Hale Blood | +max HP | ×1.5 | worn items, jewelry |
| Wellspring | of the Wellspring | +max SP (only with a real SP pool) | ×1.5 | worn items, jewelry |
| Ironbark | of Ironbark | +AC | ×0.5 | worn items, jewelry |
| Emberward / Frostward / Stormward / Venomward / Mindward / Graveward | of Emberward, … | +fire / cold / storm / poison / mind / shadow resistance | ×1 | worn items, jewelry |
| Assayer, Tinker, Haggler, Keen Eyes, Nimble Fingers, Drillyard, Stillwater, Scribe | of the Assayer, … | +ranks in Appraisal, Repair, Trading, Perception, Trapcraft, Arms Training, Meditation, Scholarship | ×0.25 (TL2 +1 … TL6 +5) | jewelry |
| Wildwood | of the Wildwood | +all seven attributes | ×1/3 | jewelry, TL5+ |

Skill ranks from items add to the rank for the skill's effect, but never raise its mastery and never teach a skill the
character doesn't have.

### 5.2 Special (prefix, fixed value per TL band 1-4 / 5 / 6)

**Weapons** (also roll on ranged weapons; a weapon's effects count only for its own kind of attack: the hands' for
melee hits, the ranged slot's for shots. Truestriking's attack rating counts for both, like other attack bonuses.)

| Prefix | Effect | Values | Min TL |
|---|---|---|---|
| Emberbrand / Rimebrand | +fire / cold damage per hit | 1d6 / 2d6 / 3d6 | 3 |
| Stormbrand | +storm damage per hit | 1d8 / 2d8 / 3d8 | 4 |
| Venomed | +poison damage per hit | 1d4 / 2d4 / 3d4 | 3 |
| Keen-edged | +flat damage | +3 / +5 / +8 | 3 |
| Truestriking | +attack rating (also rolls on gloves) | +5 / +8 / +12 | 3 |
| Wasp-quick | attack recovery faster | 15% / 20% / 25% | 4 |
| Hindering | each hit pushes the target's next action later (works in both modes: a delay on the initiative timeline, not a stun) | 0.3 / 0.5 / 0.8 s | 4 |
| Leechfang | heals the wielder a share of damage dealt | 10% / 15% / 20% | 5 |
| Manathirsting | SP per hit | 1 / 2 / 3 | 4 |
| Gravebane / Brutebane / Wyrmbane / Fiendbane / Giantbane | double weapon damage against undead / beasts / dragons / demons / giants | | 3-4 |

**Armor, shields, jewelry**

| Prefix | Effect | Values | Allowed on | Min TL |
|---|---|---|---|---|
| Mossmending | regain HP every 10 s of game time | 1 / 2 / 3 | body armor, jewelry | 4 |
| Welling | regain SP every 10 s | 1 / 2 / 3 | jewelry | 4 |
| Watchful | turn-based reaction time faster | 15% / 20% / 30% | helm, amulet | 4 |
| Brambleback | melee attackers who hit take damage | 1d4 / 2d4 / 3d4 | body armor, shield | 4 |
| Warding | +all non-physical resistances | +5 / +10 / +15 | shield, cloak, amulet | 4 |
| Steadfast | the item can't break | | weapons, worn items | 3 |
| Learned | +experience | 5% / 8% / 12% | jewelry | 5 |

Elemental riders are added per part after the target's resistance; a bane doubles the physical part only. The best
Wasp-quick, Watchful and Hindering count; the others add up.

### 5.3 Naming

`[special prefix] [base name] [standard suffix]`, e.g. *Hindering Glaivehook of Quickwater*. Named items with fixed
enchantments keep their own name. Unidentified items show their kind: *Axe (unidentified)*, *Great sword (unidentified)*,
*Ring (unidentified)*.

## 6. Damage types and resistances

Decided: in now. `DamageType` = Physical, Fire, Cold, Storm, Poison, Mind, Shadow.

- Resistance points reduce damage of a type to **50 / (50 + points)**: 50 halves it, 150 quarters it.
- Party resistances come from equipment. Monsters have `resistances` (Physical included) and an `attackDamageType`.
- Spells have a `damageType` (Ember Dart and Cinder Burst are Fire). Test Room skeletons resist cold 20 and poison 50.

## 7. Artifacts and relics

Both kinds are hand-authored unique items: an `ItemDefinition` with fixed enchantments (magnitudes may exceed the TL tables).
Decided: **both** routes, random at TL5-6 once per game and hand-placed in quests and lairs. Finding one sets world flag
`artifact.found.<id>` so the random roller never picks it again.

- **Artifact:** strictly good, can't break, fixed high value, needs Appraisal at Master or a sage to identify.
- **Relic:** stronger, with an always-on drawback and optional class restriction; identifying reveals the drawback.

In TestRoom the Gravecaller always drops Lanternheart (+25 maximum SP for casters and 1 SP every 10 game seconds).
Random item rolls have a 5% chance at TL5 and 10% at TL6 to choose an eligible unique before ordinary gear.
The current random pool includes Stride of the Long Road (+15 Endurance) and Crown of the Drowned King
(+30 Intellect and Personality, −20 Luck, blocks potion healing). The crown still allows mana restoration and healing spells.
Torren charges 40 gold for identification. Party identification requires Master Appraisal with power 16 or better.
Both kinds sell for half their shown value. Selling an item leaves its claim in place. Saving can reserve a unique in an unopened chest.

Other design sketches and variants: Thornmother's Kiss (dagger: Venomed + Leechfang, +12 Speed), Lanternheart (amulet: +25 SP, +3 Radiant Magic),
Bellwarden's Maul (Gravebane, Truestriking, Steadfast), Stride of the Long Road (boots: +15 Endurance). Relics: The
Hungering Edge (sword: +4d6 damage, but every miss or swing at air costs the wielder 3 HP), Crown of the Drowned King
(+30 Intellect and Personality; −20 Luck, potions don't heal), Shroud of the Last Watch (+20 AC, faster recovery; always
acts late when turn-based starts), Oathbreaker's Gauntlets (gloves: +Might and attack, but the wearer can't use a shield).

## 8. Identify, break and repair

### 8.1 Item level

`itemLevel = max(baseTier, treasure level if enchanted)`, +1 with a special enchantment (1-7). Artifacts and relics are level 8.

### 8.2 Identify (Appraisal)

- **Power** = rank (plus item ranks) × 1 / 2 / 3 at Basic / Expert / Master mastery; Grandmaster identifies anything.
- **Difficulty** = 2 × item level. The party's best power is used automatically when an item is picked up and whenever the
  inventory screen opens. A failed check simply means "not yet" until rank or mastery rises. (Whether failures should
  ever allow a retry roll is left for later, as decided.)
- **Unidentified items can be equipped and work with their base stats only** (decided): AC, weapon damage and staff/robe
  SP count; enchantments don't, until identified. They show a quarter of their base value.

### 8.3 Breaking

No durability bar. Items break only from (decided):
- **special monster attacks:** `MonsterDefinition.breakChancePercent` on a hit;
- **death:** when a member dies, 50% chance one equipped item breaks;
- **heavy blows:** a single hit of at least 35% of max HP, 10% chance;
- **traps:** once trapped chests and doors exist.

The chances are on the PartyManager in the Inspector. Steadfast items (and artifacts and relics) never break.
**A broken item stays in its slot and does nothing** (decided): no AC, no enchantments, a broken weapon fights as fists.
It is shown red and is worth a tenth.

### 8.4 Repair

Same power/difficulty rule using the **Repair** skill, automatic when the inventory opens. Torren repairs gear for 20% of full value, rounded up. Identification costs 5 gold per item level.

In the Test Room, the Rogue now starts with Appraisal 1 and the Fighter with Repair 1 so the rules can be tried. Rank 1 at
Basic is power 1, which is below every difficulty: spend skill points to see them work (rank 4 at Expert is power 8).

## 9. Pricing

- **Identified value** = (base value + Σ standard magnitude × price per point) × Π special multipliers.
  Price per point: attributes 25, HP/SP 15, AC 50, resistances 15, skill ranks 150, all attributes 200. Special
  multipliers: ×1.5 (Steadfast) to ×3 (Leechfang). Example: Felling Axe (250) of the Oakheart +8 (+200) = 450; as an
  Emberbrand Felling Axe of the Oakheart, ×2 = 900.
- Shown value: a quarter of base unidentified, a tenth when broken.
- **Shops** buy at value × (1.5 − Trading power × 0.02, floor 1.0); sell at value × (0.3 + Trading power × 0.01,
  cap 0.6). Artifacts sell for 50% and are never sold by merchants.

## 10. Data model, save format and build status

### 10.1 What is built (first implementation)

| Area | Code |
|---|---|
| Item data | `ItemDefinition`: `baseTier`, `enchantable`, `fixedEnchantments`, `twoHanded`, `offHandAllowed`, `spellPointBonus`; `ItemType.Cloak`, `ItemType.Gloves`; `EquipSlot` MainHand, OffHand, Ranged, Armor, Helm, Cloak, Boots, Amulet, Ring1, Ring2, Gloves (appended so saved numbers stay valid) |
| Enchantments | `EnchantmentDefinition` (kind, affix, effect and parameters, scale / band values, allowed items, min TL, weight, price); `EnchantmentRoll` |
| Damage types | `DamageType`, `Resistances`, `MonsterFamily` (`DamageTypes.cs`); `CombatFormulas.ResistedDamage` |
| Treasure | `TreasureSettings` on `GameDatabase` (+ `enchantments` list); `MonsterDefinition.treasureLevel`, `family`, `resistances`, `attackDamageType`, `breakChancePercent`; `LootDrop.randomTreasureLevel/randomCategory`; `WorldPickup.treasureLevel/randomSlots` |
| Items in play | `ItemInstance` (definition + identified, broken, treasure level, rolled enchantments); `ItemRules` (names, level, difficulty, value, text); `LootRules.RollRandomItem` |
| Characters | `PartyMember`: eleven slots holding item instances, `EquipmentBonuses` (cached) feeding attributes, HP, SP, AC, attack, damage, recovery, reaction, resistances, XP, skill ranks; dual wield, two-handed rules; `RollMeleeHit` with riders and banes |
| Party | `PartyManager`: identify/repair with the best Appraisal/Repair, breaking on death and heavy hits, item regeneration |
| Combat hooks | `PlayerAttack` (riders, banes, life steal, SP on hit, Hindering), `MonsterAI` (monster damage type vs resistances, break chance, Brambleback), `SpellCaster` (spell damage type vs monster resistances) |
| UI | Inventory screen: eleven slots, item names/colours (gold = enchanted, pale = unidentified, red = broken), enchantment lines, attributes and resistances |
| Content | `StarterEquipment` (editor): about 90 base items and 45 enchantments; existing items get their tiers once |
| Save | version 5 (below), with migration from 4 |

### 10.2 Save version 5

`ItemSave { id, identified = true, broken, treasureLevel, enchantments: [{ id, magnitude }] }` is used for backpack items
(`InventoryItemSave` adds x, y), equipment (`EquippedItemSave` adds the slot name) and pickup contents
(`PickupSave.items`). Migration 4 → 5: old equipment ids move into MainHand / Armor / OffHand, pickup item ids become
items, and everything old counts as identified and unbroken. Unknown enchantment ids load with a warning and are dropped.
Because equipment is saved by slot name, adding the gloves slot needed no new save version.

### 10.3 Still to do (suggested order)

1. ~~Ranged attacks~~ (done 16 Dec 2026: the ranged slot shoots, weapon specials roll on and count for ranged weapons).
2. ~~Shops and pricing~~ (first pass complete). Torren uses the best living trader. The party pays rounded-up prices and receives rounded-down proceeds. Equipped items can be serviced but must be unequipped before sale.
3. More unique items and optional class restrictions.
4. Traps that break items; potions and scrolls as random loot beyond the two starter potions.
5. Movement-speed and light enchantments (left out for now), and the decision on failed identify/repair retries.

## 11. Decisions

Answered by Krieger on 16 Dec 2026:

1. **Two-handed weapons** are their own weapon types, not the top tier of one-handed families.
2. **Slots:** amulet, two rings, helmet, body armor, cloak, one slot per hand (weapon or shield), one ranged slot, boots.
   No belt. A gloves slot was added afterwards (16 Dec 2026).
3. **Unidentified items** can be equipped, with base stats only.
4. **Breaking** comes from special attacks, traps, death and large damage.
5. **Broken equipped items** stay in the slot and do nothing.
6. **Failed identify/repair:** later. For now the check is deterministic (no roll, retry when stronger).
7. **Damage types and resistances:** yes, now.
8. **Monster families for banes:** yes (undead, beasts, dragons, demons, giants; humanoids exist as a family without a
   bane yet).
9. **Artifacts:** both random (TL5-6, once per game) and hand-placed.

Still open (using the proposals until decided):

10. How harsh relic drawbacks are, and class restrictions.
11. Power ceiling: is +20 to an attribute at TL6 (+10 attribute bonus) the right top end?
12. Five tiers per family (built) or fewer.
13. Which one-handed weapons may go in the off hand (built: daggers and one-handed swords), and whether that should need
    Expert or Master in the weapon's skill.
