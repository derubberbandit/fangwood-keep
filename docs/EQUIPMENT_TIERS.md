# Equipment Tiers, Treasure and Enchantment — Design

Status: **design proposal, not implemented.** Nothing here changes code yet. Section 11 lists the decisions to settle before
implementation; section 10 splits the work into Atoms.

All names below are original to Fangwood Keep. The structure (graded base items, treasure levels on monsters and chests,
random enchantments, unique artifacts, identify/repair) follows the classic party-RPG pattern, but no item, enchantment or
artifact name is taken from another game.

---

## 1. Goals

- Loot should get visibly better as the party goes deeper, without a level-scaled "everything is +1" treadmill.
- A plain base item should be recognizable at a glance ("that's a Felling Axe, that's good"); enchantments sit on top.
- Utility skills that are currently "No effect yet" get a job: **Appraisal** identifies, **Repair** mends, **Trading** sets prices.
- Every rolled item is a *record* (base + rolled properties), saved as rolled. Re-tuning the tables later never changes items
  the player already owns.
- Old-school readability: numbers are small, shown plainly, and there are few kinds of property.

## 2. What exists today (from the code, December 2026)

| Area | Current state |
|---|---|
| `ItemDefinition` | `type` (Misc/Weapon/Armor/Shield/Helm/Boots/Ring/Amulet/Potion/Scroll/Book), `value`, grid `width/height`, `skill`, weapon dice + `damageBonus` + `recoveryMultiplier` + `isRanged`, `armorClass`, potion restores. Stable id via `GameDataAsset` (`item.longsword`). |
| Equip slots | `EquipSlot { None, Weapon, Armor, Shield }`. Equipping needs the item's skill. |
| Carried items | `ItemInstance` = definition + grid cell. No per-item state. |
| Loot | `MonsterDefinition.goldMin/goldMax` + `loot` (list of `LootDrop { item, chancePercent }`), rolled by `LootRules`, dropped as a `WorldPickup` pile. Placed pickups exist. No chests yet. |
| Skills | 35 skills, Basic/Expert/Master/Grandmaster, rank-based. Appraisal, Repair, Trading, Trapcraft etc. exist as `Utility` skills with no effect. |
| Formulas | Attribute bonus: every 2 points over 10 = +1. AC = armor + shield + temp + skill. Party hit chance `(15+2AR)/(30+2AR+AC)`. |
| Save | v4: equipment stored as `weaponId/armorId/shieldId`, backpack as `InventoryItemSave { id, x, y }`, pickups as `itemIds`. |
| Starter items | Longsword 1d5+2, Mace 1d5+1, Dagger 1d4, Staff 1d3; Plate 12, Chain 8, Leather 5, Robes 1, Kite 5, Round 3; Gravewarden Blade 1d6+3, Brackenhide Jerkin 7, Ashwood Buckler 4. |

The design keeps every existing asset and id. Existing items slot into the tier tables below as they are.

## 3. Base item families and tiers

Each **family** is tied to the skill that uses it. Each family has **five base tiers**. A base tier is an ordinary
`ItemDefinition` asset; nothing about it is random. Tier also sets which treasure levels can produce it (section 4).

Stat ranges are starting points for tuning, chosen so tier 1-2 match today's starter items and tier 5 is roughly
three times tier 1. Enchantments add on top (section 5).

### 3.1 Weapons

Recovery is the existing `recoveryMultiplier` (lower is faster). "2H" marks a proposed two-handed item (open question Q1).

**Sword** (recovery 1.0, 1x4)

| Tier | Name | Damage | Value | Notes |
|---|---|---|---|---|
| 1 | Iron Shortsword | 1d5+1 | 40 | |
| 2 | Longsword *(existing)* | 1d5+2 | 80 | |
| 3 | Fenreach Broadsword | 2d4+3 | 220 | Gravewarden Blade (1d6+3) is a named tier-2/3 side-grade |
| 4 | Thornwarden Blade | 2d5+4 | 600 | |
| 5 | Sunwrought Greatblade | 2d6+6 | 1500 | 2H candidate |

**Dagger** (recovery 0.8, 1x2)

| Tier | Name | Damage | Value |
|---|---|---|---|
| 1 | Skinning Knife | 1d3+1 | 15 |
| 2 | Dagger *(existing)* | 1d4 | 40 |
| 3 | Fenwright Dirk | 1d5+2 | 150 |
| 4 | Wasp Stiletto | 1d6+3 | 450 |
| 5 | Nightglass Kris | 2d4+4 | 1200 |

**Axe** (recovery 1.05, 1x3)

| Tier | Name | Damage | Value |
|---|---|---|---|
| 1 | Hatchet | 1d6 | 30 |
| 2 | Bearded Axe | 1d8+1 | 90 |
| 3 | Felling Axe | 2d5+2 | 250 |
| 4 | Reaver's Axe | 2d6+3 | 650 |
| 5 | Thunderbite Greataxe | 3d5+4 | 1600 (2H candidate) |

**Spear** (recovery 1.0, 1x5; Spear skill already gives AC at Master)

| Tier | Name | Damage | Value |
|---|---|---|---|
| 1 | Hunting Spear | 1d5+1 | 30 |
| 2 | Boar Spear | 1d6+2 | 85 |
| 3 | Ashshaft Partisan | 2d4+3 | 230 |
| 4 | Glaivehook | 2d5+4 | 620 |
| 5 | Skyreach Halberd | 2d6+6 | 1550 (2H candidate) |

**Mace** (recovery 1.1, 1x3)

| Tier | Name | Damage | Value |
|---|---|---|---|
| 1 | Cudgel | 1d4+1 | 20 |
| 2 | Mace *(existing)* | 1d5+1 | 70 |
| 3 | Flanged Mace | 2d3+3 | 210 |
| 4 | Warhammer | 2d4+4 | 580 |
| 5 | Earthshaker Maul | 2d6+5 | 1450 (2H candidate) |

**Staff** (recovery 1.1, 1x4, 2H by nature). Staves carry a small base **spell point bonus** (new field) so casters want better ones.

| Tier | Name | Damage | Base SP | Value |
|---|---|---|---|---|
| 1 | Staff *(existing)* | 1d3 | 0 | 15 |
| 2 | Quarterstaff | 1d4+1 | +2 | 60 |
| 3 | Ironshod Staff | 1d6+2 | +4 | 200 |
| 4 | Runewood Staff | 2d4+2 | +7 | 550 |
| 5 | Stormheart Staff | 2d5+3 | +10 | 1400 |

**Bow** (ranged, recovery 1.2, 1x4; needs the ranged-attack Atom)

| Tier | Name | Damage | Value |
|---|---|---|---|
| 1 | Shortbow | 1d5 | 40 |
| 2 | Hunting Bow | 1d6+1 | 100 |
| 3 | Longbow | 1d8+2 | 260 |
| 4 | Hornbow | 2d5+2 | 700 |
| 5 | Galeheart Warbow | 2d6+4 | 1700 |

**Firearms** (rare; only tiers 4-5 exist, only from treasure level 5+)

| Tier | Name | Damage | Recovery | Value |
|---|---|---|---|---|
| 4 | Wheelock Dragoon | 2d6+2 | 1.3 | 1500 |
| 5 | Thunder-Musket | 3d6+4 | 1.6 | 3500 |

### 3.2 Body armor

| Tier | Leather (2x3) | AC | Chain (3x3) | AC | Plate (3x4) | AC |
|---|---|---|---|---|---|---|
| 1 | Padded Jack | 3 | Ringmail Shirt | 6 | Breastplate and Tassets | 9 |
| 2 | Leather Armor *(existing)* | 5 | Chain Mail *(existing)* | 8 | Plate Armor *(existing)* | 12 |
| 3 | Brackenhide Jerkin *(existing)* | 7 | Double Hauberk | 11 | Fieldplate | 16 |
| 4 | Drakescale Coat | 10 | Riverscale Hauberk | 14 | Bastion Plate | 20 |
| 5 | Nightwing Leathers | 13 | Moonlink Mail | 17 | Dawnforged Plate | 24 |

Values roughly: leather 30/80/200/550/1300, chain 70/150/380/900/2200, plate 150/300/700/1600/3800.

**Robes** (no armor skill, compatible with Evasion) have three tiers and trade AC for spell points:
Robes *(existing)* AC 1 / Scholar's Robe AC 2 +3 SP / Warded Vestment AC 3 +6 SP.

### 3.3 Shields (Shield skill)

| Tier | Name | AC | Value |
|---|---|---|---|
| 1 | Round Shield *(existing)*, Ashwood Buckler *(existing, side-grade)* | 3 / 4 | 30 / 45 |
| 2 | Kite Shield *(existing)* | 5 | 90 |
| 3 | Ironbound Heater | 8 | 240 |
| 4 | Wolfsong Shield | 11 | 600 |
| 5 | Lanternward Shield | 14 | 1500 |

### 3.4 Accessory slots (proposed new slots, Q2)

`ItemType` already has Helm, Boots, Ring and Amulet. Proposed slots: Helm, Boots, Gloves, Cloak, Belt, Amulet, Ring x2.
Helms/boots/gloves/cloaks have small base AC; belts, rings and amulets have **no base stats**: they exist to carry
enchantments, so a plain ring is worth almost nothing and a ring is always rolled with at least one enchantment.

| Tier | Helm | AC | Boots | AC | Gloves | AC | Cloak | AC |
|---|---|---|---|---|---|---|---|---|
| 1 | Leather Cap | 1 | Soft Boots | 1 | Work Gloves | 1 | Wool Mantle | 1 |
| 2 | Iron Skullcap | 2 | Riding Boots | 2 | Studded Gloves | 1 | Oilskin Cloak | 2 |
| 3 | Nasal Helm | 3 | Greaved Boots | 3 | Mail Gauntlets | 2 | Fenwalker Cloak | 2 |
| 4 | Barbute | 5 | Ironclad Sabatons | 4 | Plated Gauntlets | 3 | Ravenfeather Cloak | 3 |
| 5 | Crowned Greathelm | 6 | Stridewarden Boots | 5 | Dawnforged Gauntlets | 4 | Starlit Mantle | 4 |

Whether helms/boots/gloves need an armor skill (e.g. plate helm needs Plate) is left open; the simple default is **no skill
needed** for accessories.

## 4. Treasure levels

Every source of random loot has a **treasure level (TL) from 1 to 6**. TL decides base tier, how often items are enchanted,
how strong the enchantments are, and the chance of specials and artifacts.

### 4.1 Where TL comes from

- **Monsters:** new `MonsterDefinition.treasureLevel` (1-6). Rough guide: monster level 1-4 → TL1, 5-9 → TL2, 10-19 → TL3,
  20-34 → TL4, 35-59 → TL5, 60+ → TL6. Bosses are set by hand one or two higher.
- **Loot table entries:** a `LootDrop` can still name a fixed item (today's behaviour) **or** say "one random item of TL n",
  optionally limited to a category (weapon, armor, accessory, consumable). An entry with no TL uses the monster's TL.
- **Chests and placed pickups:** `WorldPickup` gets `treasureLevel` and a number of random slots. Random contents are rolled
  **once, when first opened**, and then saved as rolled (so reloading cannot re-roll a chest).

### 4.2 What TL rolls

| TL | Base tier weights (T1/T2/T3/T4/T5) | Enchant chance | Standard magnitude | Special chance (of enchanted) | Artifact chance | Gold per random slot |
|---|---|---|---|---|---|---|
| 1 | 80 / 20 / 0 / 0 / 0 | 0% | — | 0% | 0% | 5-30 |
| 2 | 40 / 50 / 10 / 0 / 0 | 15% | +1 to +3 | 0% | 0% | 20-80 |
| 3 | 10 / 45 / 40 / 5 / 0 | 30% | +3 to +6 | 10% | 0% | 60-200 |
| 4 | 0 / 20 / 50 / 30 / 0 | 40% | +6 to +10 | 20% | 0% | 150-500 |
| 5 | 0 / 0 / 30 / 50 / 20 | 50% | +10 to +15 | 30% | 0.5% | 400-1200 |
| 6 | 0 / 0 / 10 / 45 / 45 | 60% | +15 to +20 | 40% | 2% | 1000-3000 |

Random item category weights (all TLs, tunable): weapon 30, body armor 15, shield 8, accessory 22 (rings and amulets
count here), consumable 20, scroll/book 5. Rings and amulets are always enchanted.

Rolling order for one random item:
1. Artifact check (TL5-6 only; picks an artifact not yet found this game, else falls through).
2. Category, then a base item of that category from the tier weights.
3. Enchant check. If enchanted: special check; a special item gets one special enchantment, otherwise one standard one.
   At TL5-6 an enchanted item has a 25% chance of a **second** enchantment (one standard + one special at most; never two
   of the same stat).
4. Identification: anything enchanted, or base tier 4-5, drops **unidentified** (section 7).

## 5. Enchantments

An enchantment is a data asset (`EnchantmentDefinition`, section 9). A rolled enchantment is that id plus a magnitude.

### 5.1 Standard enchantments (a stat, magnitude rolled from the TL row)

Shown as a suffix: *Felling Axe of the Oakheart*. "Scale" converts the TL magnitude into the actual bonus.

| Id | Suffix | Effect | Scale | Allowed on |
|---|---|---|---|---|
| `ench.oakheart` | of the Oakheart | +Might | ×1 | any |
| `ench.lamplight` | of Lamplight | +Intellect | ×1 | any |
| `ench.hearthsong` | of the Hearthsong | +Personality | ×1 | any |
| `ench.deeproot` | of Deeproot | +Endurance | ×1 | any |
| `ench.falconsight` | of Falconsight | +Accuracy | ×1 | any |
| `ench.quickwater` | of Quickwater | +Speed | ×1 | any |
| `ench.fairwind` | of the Fair Wind | +Luck | ×1 | any |
| `ench.haleblood` | of Hale Blood | +max HP | ×1.5 | armor, shield, accessory |
| `ench.wellspring` | of the Wellspring | +max SP | ×1.5 | armor, accessory, staff |
| `ench.ironbark` | of Ironbark | +AC | ×0.5 | armor, shield, accessory |
| `ench.emberward` … | of Emberward / Frostward / Stormward / Venomward / Mindward / Graveward | +resistance to fire / cold / storm / poison / mind / shadow | ×1 | armor, shield, accessory (needs damage types, Q7) |
| `ench.skill.*` | of the Assayer (Appraisal), the Tinker (Repair), the Haggler (Trading), Keen Eyes (Perception), Nimble Fingers (Trapcraft), the Drillyard (Arms Training), Stillwater (Meditation), the Scribe (Scholarship) | +skill ranks | ÷4, round up (TL2 +1 … TL6 +5) | accessory only |
| `ench.wildwood` | of the Wildwood | +all seven attributes | ÷3, round up | ring, amulet; TL5+ only |

Skill-rank bonuses add to rank for the skill's effect only; they never raise a mastery and never unlock a skill the
character doesn't have.

### 5.2 Special enchantments (named effects, TL3+)

Shown as a prefix: *Emberbrand Felling Axe*. Magnitude is fixed per TL band (3-4 / 5 / 6) rather than rolled.

**Weapons**

| Id | Prefix | Effect (TL3-4 / TL5 / TL6) | Min TL |
|---|---|---|---|
| `ench.emberbrand` | Emberbrand | +fire damage per hit 1d6 / 2d6 / 3d6 | 3 |
| `ench.rimebrand` | Rimebrand | +cold damage per hit, same | 3 |
| `ench.stormbrand` | Stormbrand | +storm damage per hit 1d8 / 2d8 / 3d8 | 4 |
| `ench.venomed` | Venomed | +poison damage per hit 1d4 / 2d4 / 3d4, and target deals 10% less damage for a while | 3 |
| `ench.keenedge` | Keen-edged | +3 / +5 / +8 flat damage | 3 |
| `ench.truestrike` | Truestriking | +5 / +8 / +12 attack rating | 3 |
| `ench.waspquick` | Wasp-quick | recovery ×0.85 / ×0.8 / ×0.75 | 4 |
| `ench.hindering` | Hindering | on hit, pushes the target's next action later by +0.3s / +0.5s / +0.8s (works in both modes; it's a delay on the initiative timeline, not a stun) | 4 |
| `ench.leechfang` | Leechfang | heals the wielder 10% / 15% / 20% of damage dealt | 5 |
| `ench.manathirst` | Manathirsting | restores 1 / 2 / 3 SP per hit | 4 |
| `ench.gravebane` etc. | Gravebane (undead), Wyrmbane (dragons), Fiendbane (demons), Brutebane (beasts), Giantbane (giants) | double weapon damage against that monster family (needs `MonsterDefinition.family`, Q8) | 3 |

**Armor, shields, accessories**

| Id | Prefix | Effect | Allowed on | Min TL |
|---|---|---|---|---|
| `ench.mossmending` | Mossmending | regenerate 1 / 2 / 3 HP per 10 s (game clock) | armor, accessory | 4 |
| `ench.welling` | Welling | regenerate 1 / 2 / 3 SP per 10 s | accessory, staff | 4 |
| `ench.watchful` | Watchful | reaction time ×0.85 / ×0.8 / ×0.7 when turn-based starts | helm, amulet | 4 |
| `ench.brambleback` | Brambleback | melee attackers take 1d4 / 2d4 / 3d6 damage | body armor, shield | 4 |
| `ench.warding` | Warding | +5 / +10 / +15 to all resistances | shield, cloak, amulet | 4 |
| `ench.fleetfoot` | Fleetfoot | +10% / +15% / +20% party walking speed (best one counts) | boots | 4 |
| `ench.glimmering` | Glimmering | the item gives off a small light while worn (like a weak Wisp Light) | helm, amulet, ring, staff | 3 |
| `ench.steadfast` | Steadfast | the item can't break | any | 3 |
| `ench.learned` | Learned | +5% / +8% / +12% experience | ring, amulet | 5 |

Special enchantments never stack with themselves on one character except where noted; damage riders from two weapons don't
apply because there is one weapon slot.

### 5.3 Naming

Full name = `[special prefix] [base name] [standard suffix]`, e.g. *Hindering Glaivehook of Quickwater*. Unidentified items
show only the family's generic name and a mark: *Axe (unidentified)*, *Ring (unidentified)*.

## 6. Artifacts and relics

Both are **hand-authored unique items**: an `ItemDefinition` with fixed enchantments (any magnitudes, can exceed the TL
tables) and `uniqueness = Artifact` or `Relic`. Each can exist **once per game**: finding one sets world flag
`artifact.found.<id>`, and the random roller never picks it again. They can also be placed by hand in a chest or quest.

- **Artifact:** strictly good. Can't break, sells for a fixed high value, needs Appraisal at Master (or a sage) to identify.
- **Relic:** much stronger, with a **drawback that is always on** while equipped, plus optional class restriction.
  Identifying a relic reveals the drawback; an unidentified relic can't be equipped (or, if Q3 allows equipping
  unidentified items, relics are the exception).

Example artifacts:
- **Thornmother's Kiss** (dagger, base Nightglass Kris): Venomed (TL6) + Leechfang (TL5), +12 Speed.
- **Lanternheart** (amulet): +25 SP, Glimmering, +3 Radiant Magic ranks.
- **Bellwarden's Maul** (mace, base Earthshaker Maul): Gravebane, Truestriking (TL6), Steadfast.
- **Stride of the Long Road** (boots, base Stridewarden Boots): Fleetfoot (TL6), +15 Endurance.

Example relics:
- **The Hungering Edge** (sword): +4d6 damage per hit and heals 5 HP on every kill, but every miss *or swing at air* costs
  the wielder 3 HP. (Fits the "attacking air still commits" rule.)
- **Crown of the Drowned King** (helm): +30 Intellect, +30 Personality, +4 Water Magic ranks; −20 Luck and the wearer can't
  be healed by potions.
- **Shroud of the Last Watch** (cloak): +20 AC, recovery ×0.85; reaction time ×1.5 (always acts late when turn-based starts).
- **Oathbreaker's Gauntlets** (gloves, Fighter/Rogue only): +20 Might, +20 Accuracy; the wearer can't cast spells or
  drink SP potions.

Proposed count for the first content pass: 6 artifacts and 4 relics.

## 7. Identify, break and repair

### 7.1 Item level

Every rolled item has an **item level** used for identify and repair difficulty:
`itemLevel = max(baseTier, rolledTreasureLevel if enchanted)`, +1 if it has a special enchantment. Range 1-7.
Artifacts and relics are level 8.

### 7.2 Identify (Appraisal)

- **Skill power** = rank × (1 Basic / 2 Expert / 3 Master); Grandmaster identifies anything.
- **Difficulty** = 2 × itemLevel. Success if power ≥ difficulty. Deterministic, no roll: a failed check means "not yet",
  and it unlocks when rank or mastery goes up. The best Appraisal in the party is used automatically when an item is
  picked up; the player can also click an item to retry.
- **Merchants** (later, with shops) identify for 10% of the item's identified value. A sage NPC identifies artifacts.
- Unidentified items: show generic name and base picture, sell for 25% of base value, and either can't be equipped or
  are equipped without their enchantments taking effect (Q3).

Example: a TL4 Felling Axe with a special enchantment is level 5 → difficulty 10 → Expert rank 5 or Master rank 4.

### 7.3 Breaking

No durability bar. Items break only from specific events:
- monster attacks with a new `MonsterDefinition.breakChancePercent` (rust beasts, acid oozes, crushers): on a hit, that
  chance to break one random equipped item of the struck character;
- chest/door traps that aren't disarmed (Trapcraft), which can break an item in the opener's pack;
- relic or curse effects.

Artifacts, relics and Steadfast items never break. A broken item stays where it is, is shown red, sells for 10% and gives
**nothing** while broken: no AC, no enchantments; a broken weapon attacks as unarmed (Q5 alternative: auto-unequip).

### 7.4 Repair

Same power/difficulty formula as Appraisal, using the **Repair** skill (best in party, automatic on clicking the item).
Smiths repair for 20% of the item's value. Repair never fails destructively.

## 8. Pricing

- **Base value** comes from the base asset (`ItemDefinition.value`).
- **Identified value** = (base value + Σ standard enchantment magnitude × enchantment `pricePerPoint`) × Π special
  `priceMultiplier`. Starting numbers: attributes 25 gold/point, HP/SP 15, AC 50, resistances 15, skill ranks 150,
  all-attributes 200; specials ×1.5 (Glimmering, Steadfast) to ×3 (Leechfang, Wasp-quick).
  Example: Felling Axe (250) of the Oakheart +8 (200) = 450; Emberbrand version ×2 = 900.
- **Artifacts and relics** have a fixed `value` and can't be bought, only sold (for 50%).
- **Merchant prices** (with the Trading skill, when shops arrive): buy at value × (1.5 − Trading power × 0.02, floor 1.0);
  sell at value × (0.3 + Trading power × 0.01, cap 0.6). Unidentified sells at 25% of base value, broken at 10%.

## 9. Data model and save format

### 9.1 Changes to existing assets

`ItemDefinition` (all new fields default to today's behaviour, so existing assets and the Build Test Room keep working):

| Field | Type | Meaning |
|---|---|---|
| `baseTier` | int 0-5 | 0 = never rolled randomly (quest items, potions keep their own rules) |
| `family` | enum `ItemFamily` | Sword, Dagger, …, Leather, Chain, Plate, Robe, Shield, Helm, Boots, Gloves, Cloak, Belt, Ring, Amulet, Consumable, Misc. Drives the generic unidentified name and roll category. |
| `twoHanded` | bool | Blocks the shield slot (Q1) |
| `spellPointBonus` | int | Staves, robes |
| `enchantable` | bool | default true for equipment |
| `uniqueness` | enum `None / Artifact / Relic` | |
| `fixedEnchantments` | list of `EnchantmentRoll` | Artifacts, relics, named items like Gravewarden Blade |
| `allowedClasses` | list of `CharacterClassDefinition` | empty = any |

`EquipSlot` gains Helm, Boots, Gloves, Cloak, Belt, Amulet, Ring1, Ring2 (Q2). `Slot` maps types to slots; rings go in
whichever ring slot is free.

`MonsterDefinition`: `treasureLevel` (1-6), `family` (for banes, Q8), `breakChancePercent`.

`LootDrop`: keeps `item` + `chancePercent`, adds `randomTreasureLevel` (0 = use the fixed item; −1 = use the monster's TL)
and `randomCategory` (Any by default).

`WorldPickup`: `treasureLevel`, `randomSlots`, `rolled` flag.

### 9.2 New assets

- `EnchantmentDefinition : GameDataAsset` (id prefix `ench`): `kind` (Standard/Special), affix text, `allowedFamilies`
  (flags), `minTreasureLevel`, roll `weight`, `effect` (enum: Attribute, MaxHP, MaxSP, ArmorClass, Resistance, SkillRanks,
  AllAttributes, ElementalDamage, FlatDamage, AttackRating, RecoveryMultiplier, TargetDelay, LifeSteal, SpellPointsOnHit,
  BaneDamage, RegenHP, RegenSP, ReactionMultiplier, Thorns, MoveSpeed, Light, Unbreakable, ExperiencePercent),
  effect parameters (which attribute/skill/element/family), magnitude `scale` or per-band values, `pricePerPoint` or
  `priceMultiplier`.
- `TreasureRules` (one ScriptableObject in `GameDatabase`): the TL table from 4.2 and category weights, all in the
  Inspector.
- `GameDatabase.enchantments` list, filled by the editor tools like the other content lists.

### 9.3 Runtime

- `ItemInstance` gains state: `identified` (default true), `broken`, `List<EnchantmentRoll> enchantments`
  (rolled ones; fixed ones are read from the definition), `rolledTreasureLevel`. Name, value and stats are computed from
  definition + state, never stored.
- Equipment slots hold `ItemInstance`s instead of `ItemDefinition`s. `WorldPickup.items` and `LootRoll.items` become
  `ItemInstance` lists.
- `PartyMember` gets an `EquipmentBonuses` total, recalculated on equip/unequip/break/repair, used the same way
  `SkillBonuses` is: attributes feed the existing attribute bonus formula, AC adds into `CombatFormulas.ArmorClass`,
  attack into `AttackRating`, recovery multipliers into weapon recovery, HP/SP into the max formulas.
- `LootRules` gets a pure `RollRandomItem(IRandomSource, TreasureRules, int tl, category, database)` so it is EditMode
  testable like the current loot rules.

### 9.4 Save version 5

New serializable `ItemSave { string id; bool identified = true; bool broken; int tl; List<EnchantSave> enchants; }`
with `EnchantSave { string id; int magnitude; }`.

| v4 | v5 |
|---|---|
| `CharacterSave.weaponId / armorId / shieldId` | `CharacterSave.equipment: List<EquippedSave { string slot; ItemSave item; }>` (old fields kept, read only by migration) |
| `InventoryItemSave { id, x, y }` | `InventoryItemSave { ItemSave item; x, y }` (old `id` kept for migration) |
| `PickupSave.itemIds` | `PickupSave.items: List<ItemSave>`, plus `rolled` |
| — | world flags `artifact.found.<id>` (existing `WorldState`) |

Migration 4 → 5: every old item id becomes an identified, unbroken `ItemSave` with no rolled enchantments; equipment ids
move into the three matching slots. Unknown enchantment ids on load are dropped with a warning, like unknown item ids today.
Rolled magnitudes are stored, so re-tuning tables never changes owned items.

## 10. Implementation Atoms (suggested order)

1. **Item instances carry state + save v5.** No gameplay change; existing items load as identified/unbroken. Tests:
   migration, round trip.
2. **Enchantment data + equipment bonuses.** `EnchantmentDefinition`, fixed enchantments on Gravewarden Blade as a first
   example, `EquipmentBonuses` into formulas, names/tooltips in inventory hover.
3. **Base tier content pass.** Families/tiers as assets via Build Test Room (existing assets untouched).
4. **Treasure levels and random rolling.** `TreasureRules`, monster TL, random loot entries, chest roll-once.
5. **Identify with Appraisal.** Unidentified display, auto-identify on pickup, retry on click.
6. **Breaking and Repair.** Monster break chance, broken display, Repair skill.
7. **Extra equipment slots** (can move earlier; rings/amulets make enchantments far more interesting).
8. **Shops and pricing with Trading.**
9. **Artifacts and relics.**
10. **Specials that need other systems:** damage types/resistances, monster families, regeneration on the game clock, light.

## 11. Open design questions

- **Q1 Two-handed weapons.** Should tier-5 swords/axes/spears/maces and all staves be two-handed (no shield)? Dual wielding?
- **Q2 Slots.** Helm, Boots, Gloves, Cloak, Belt, Amulet, two Rings — all of them, or a smaller set?
- **Q3 Unidentified items.** Can't be equipped at all, or equipped with base stats only and enchantments hidden until
  identified?
- **Q4 Breaking sources.** Only special monster attacks and traps (proposed), or also ordinary wear?
- **Q5 Broken equipped items.** Stay in the slot doing nothing (proposed), or drop back into the pack?
- **Q6 Failed identify/repair.** Deterministic "not until your rank is higher" (proposed), or a chance roll that can be
  retried, perhaps with a cost?
- **Q7 Damage types and resistances.** Introduce fire/cold/storm/poison/mind/shadow now (needed for elemental weapons and
  resistance suffixes), or ship enchantments without them first?
- **Q8 Monster families** for bane enchantments: which families (undead, beasts, dragons, demons, giants, humanoids…)?
- **Q9 Artifacts.** Random at TL5-6 once per game (proposed) plus hand-placed, or only hand-placed in quests and lairs?
- **Q10 Relic drawbacks.** Are always-on drawbacks and class restrictions the right flavour, and how harsh?
- **Q11 Power ceiling.** Is +20 to an attribute at TL6 (+10 attribute bonus) the right top end, given 2 points = +1?
- **Q12 Tier count.** Five base tiers per family, or fewer (three or four) to keep content small at first?
