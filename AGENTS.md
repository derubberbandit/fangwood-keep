# AGENTS.md — Fangwood Keep

## What this repository is

Fangwood Keep is a small, original Unity first-person party RPG inspired primarily by Might & Magic VI, VII, and VIII.

Engine: Unity 6.5 (6000.5.7f1), URP 17.5, Input System (actions asset), uGUI + TextMeshPro.

This project restarts an earlier prototype (kept outside this repo). Prototype code may be ported here Atom by Atom; port it into the folder/namespace layout below rather than copying it wholesale.

The intended feel is:
- first-person exploration with a four-character party,
- real-time combat that can be toggled into turn-based combat at any time,
- continuous recovery/initiative rather than conventional one-turn-per-round combat,
- deliberately old-school, readable mechanics,
- simple placeholder implementation first, then audiovisual/content polish.

This is a personal project. Prefer small, understandable changes over elaborate abstractions.

## Originality rule

The game is original: its own name, world, characters, art, audio and text.
- Shipped/committed content must be original or properly licensed. Note the source and license of any third-party asset in the folder's README.
- "Inspired by" means mechanics and feel, not assets or names.
- **Local placeholders:** during prototyping the owner may use placeholder art they already have (including art from the games that inspired this one) on their own machine only. It lives in `Assets/_Placeholder/`, which is gitignored, so it never reaches the repo or a build meant for anyone else. Agents do not download, extract or copy such assets; the owner places them there.
- Code never references placeholder files by path or name. Hook art up through data assets (e.g. `MonsterDefinition.sprite`), so swapping in original art is a data change.
- Everything in `Assets/_Placeholder/` must be replaced with original art before any public build or release.

## Project layout

- `Assets/Scripts/` — one assembly (`Fangwood.asmdef`), namespaces match folders:
  `Core`, `Combat`, `Party`, `Monsters`, `Items`, `Magic`, `World`, `UI`, `Audio`, `Data`, `Save`; editor-only code in `Scripts/Editor/` (`Fangwood.Editor.asmdef`).
- `Assets/Tests/EditMode/` — EditMode tests (run from Window > General > Test Runner). Keep rules testable by putting them in plain C# like `CombatFormulas`.
- `Assets/Data/` — content as ScriptableObject assets (Classes, Items, Monsters, Spells) plus a `GameDatabase` asset.
- `Assets/Input/FangwoodControls.inputactions` — all bindings. Read input through this asset (InputActionReference or the asset), not hard-coded `Keyboard.current` checks.
- `Assets/Scenes/`, `Assets/Prefabs/`, `Assets/Art/`, `Assets/Audio/`, `Assets/Settings/` (URP assets).
- `docs/` — design brief, outside Assets so Unity does not import it.

## Content data rules

- Items, spells, classes and monsters are ScriptableObjects deriving from `GameDataAsset`, each with a stable string `id` (e.g. `item.short_sword`).
- Save files store ids, never asset references or instance IDs. Do not change an id once saves may reference it.
- Keep definitions (static data, ScriptableObject) separate from runtime state (plain C# classes / MonoBehaviours).
- New content types follow the same pattern and get registered in `GameDatabase`.

## Before changing code

1. Read `docs/FANGWOOD_CONTEXT.md`.
2. Inspect the current scripts before assuming the context document is perfectly up to date.
3. Treat current code as the implementation source of truth and the context document as the design-intent source of truth.
4. If code and design intent conflict, explain the discrepancy before making a large rewrite.
5. Preserve working behavior unless the task explicitly changes it.

## Development style

Work in small "Atoms": one narrowly scoped feature or improvement at a time.

For each Atom:
- identify the minimum scripts that need changing,
- avoid unrelated refactors,
- keep Unity Inspector setup minimal,
- prefer values exposed in the Inspector when tuning will be useful,
- keep debugging straightforward,
- preserve compatibility with existing scene objects where practical,
- remember that Unity serializes public/serialized fields, so changing C# defaults may not update existing scene/prefab values.

Do not over-engineer systems that are still prototypes.

## Core combat invariants

These are important and should not be accidentally replaced with a conventional round system.

### Real-time mode
- Recovery counts down in real time.
- Holding A repeatedly attacks whenever a party member is ready.
- After an acting party member enters recovery, selection moves to another ready member when possible.
- Monsters pursue and attack in real time.

### Turn-based mode
- Enter toggles Real Time / Turn Based.
- Turn-based combat uses a continuous initiative timeline, NOT rounds.
- Reaction Time controls the delay to an actor's first action when turn-based mode begins.
- Recovery Time controls the delay after each subsequent action.
- Lower values are faster.
- A fast actor may act multiple times before a slow actor acts once.
- The timeline jumps to the next actor who becomes ready.
- Holding A may auto-submit party attacks, but action presentation must remain visibly paced.
- Combat order/simulation speed and audiovisual presentation pacing are separate concepts.
- Monster turn-based movement is animated; it must not teleport.
- Initiative waits while a monster's turn-movement animation is visibly resolving.

### Attacking
- Pressing/holding A is an attack commitment, not merely "attack if valid."
- A party member may swing at air.
- No target, out-of-range target, or blocked line of sight still consumes that party member's action and starts recovery.
- A successful hit damages the target and triggers hit feedback.
- A miss should still have attack/miss feedback.

## Current architecture

Ported from the prototype (Atom "party and combat core", 2026-12-15) and reorganised:

- `Core/GameInput` — owns `FangwoodControls`; all gameplay input goes through it. `GameInput.BlockGameplay()/UnblockGameplay()` for menus.
- `Core/GameModeManager` — RT/TB state, Enter toggle, `ModeChanged` event.
- `Combat/InitiativeTimeline` — pure C# continuous initiative (no UnityEngine). `Combat/CombatFormulas` — pure hit/damage/HP/speed rules. `Combat/RandomSource` — injectable randomness (`GameRandom.Source`).
- `Combat/CombatTurnManager` — drives the timeline in TB mode and owns presentation pacing (beats, waiting for animated actions).
- `Combat/PlayerAttack` — attack commitment (air swings cost the action), RT cycling, TB auto-submit, Wait, 1–4 selection.
- `Combat/TargetingSystem` — click selection, nearest target, range and LOS.
- `Combat/CombatEvents` — presentation-only events (swing, miss, monster attack, log lines).
- `Party/PartyMember` — runtime character built from a `CharacterClassDefinition` (implements `ICombatant`, XP/levels, save/load). `Party/PartyManager` — the party, selection, damage, XP on monster death, gold, events.
- `Monsters/MonsterHealth` (two-stage death, `Living` registry, events), `MonsterAI` (`ICombatant`, RT pursuit, animated TB moves), `MonsterVisual` (bob, lunge, compress+red hit, sink/fade death), `BillboardSprite`, `PlaceholderSprites` (generated silhouette).
- `World/FirstPersonController`, `Audio/CombatAudio` (event-driven, generated placeholder tones), `UI/PlayerHUD` (built in code).
- `Editor/TestRoomBuilder` — menu **Fangwood > Build Test Room** creates starter data and the TestRoom scene. `Editor/StarterSkills` holds the starter skills, spells and class skill access (fills empty lists on existing assets, never overwrites tuning).
- Skills (Atom "spells and skills", 2026-12-15): `Data/SkillDefinition` (category, when its bonus applies, per-rank bonuses for each mastery tier), `CharacterClassDefinition.skills` (learnable skills, best mastery, starting rank), `ItemDefinition.skill`. Runtime: `Party/CharacterSkills` (ranks + unspent points), `Party/SkillRules` (pure: mastery at ranks 4/7/10 capped by class, raise cost = next rank, 5 points per level, `SkillBonuses`). `PartyMember` folds skill bonuses into attack rating, melee damage, AC, attack recovery, max HP/SP and XP.
- Magic: `Data/SpellDefinition` (school skill, required mastery, SP cost, recovery, targeting, effect, rank scaling), `Magic/SpellRules` (pure), `Magic/SpellCaster` (on the party rig; a cast is an action: SP + recovery, completes the TB turn, hostile spells with no valid target still go off), `Magic/SpellProjectile` (placeholder bolt; TB waits for its flight via `ProjectileFlight.AnyPending`). Timed effects run on `Core/GameClock` (frame time in RT, initiative time in TB): party effects in `PartyManager.Effects`, monster Weaken in `MonsterHealth`.
- `UI/GameMenu` base (blocks gameplay input and pauses RT via `Core/GamePause`), `UI/SpellbookUI` (C), `UI/SkillsUI` (K).
- Inventory and loot (Atom "inventory and loot", 2026-12-15): `Items/InventoryGrid` + `ItemInstance` (pure: per-member 14x9 grid, items cover width x height cells, no overlap). `PartyMember.Inventory`, `CheckEquip`/`Equip`/`Unequip`/`TryEquipFromInventory`/`TryUnequipToInventory` (weapon, armor, shield slots; an item that names a skill needs rank 1+ in it), `CheckDrink`/`Drink` (potions: `ItemDefinition.restoreHitPoints/SpellPoints`). Gold is the shared `PartyManager.Gold`; `PartyManager.GiveItem` fills the active member's pack first. `Items/LootRules` (pure: gold range + independent chance per `MonsterDefinition.loot` entry). `Items/WorldPickup` (gold + items on the ground, trigger collider, placeholder box) and `Items/LootManager` (drops a pile where a monster dies, E takes the nearest pickup in front, left-click takes a clicked one, saves/restores pickups). `UI/InventoryUI` (I): stats, paperdoll, grid, hover inspect, pick-up/put-down with the cursor, right-click quick use. Drinking from the inventory is a free action for now.
- Ranged attacks (Atom "ranged combat", 2026-12-16): a working bow, crossbow or firearm in the ranged slot (`PartyMember.RangedWeapon`) makes A shoot whenever the target is not within melee reach (`PartyMember.ChooseAttack`), including with no target (the arrow flies off; the action is still spent). Shots use `RangedAttackRating` / `RollRangedHit` / `RangedRecoveryTime`: the ranged weapon's skill (Bow covers crossbows, Firearms) via `RangedSkillBonuses`, no Might bonus, and only the ranged slot's weapon enchantments (`EquipmentBonuses.Ranged`; the hands' are `EquipmentBonuses.Melee`). `Combat/WeaponProjectile` is the placeholder arrow; damage lands on arrival and turn-based waits for the flight via `ProjectileFlight.AnyPending`. `CharacterClassDefinition.startingRangedWeapon`. Range/speed are on `PlayerAttack` in the Inspector. Ammunition is unlimited. Arrows and spell bolts leave from the shooter's place in the portrait row (`PartyManager.ProjectileOrigin`, width `projectileSpread`).
- HUD (Atom "portraits and minimap", 2026-12-16): `UI/PlayerHUD` draws a bottom row of oval-framed portraits (procedural pixel faces from `UI/PortraitArt`, stable per name + class) with vertical HP (left) and SP (right) bars, a recovery bar, a frame coloured by condition (green / yellow under 50% HP / red under 25% / dark dead, dimmed while recovering), a gold ring on the active member, a gold + for unspent skill points, and a hover tooltip with the old detail text. Left-click a portrait selects a ready member in RT. `UI/Minimap` (top right, north-up, + / - zoom) bakes the level once at start by probing colliders (wall = solid at chest height, floor = solid underfoot; monsters, pickups, characters and triggers ignored), then shows the party arrow, monsters (red) and pickups (gold). Sizes are Inspector fields on PlayerHUD.
- The HUD threat gem reads MonsterAI.AssessThreat without altering provocation. Green is clear, amber means pursuit, red means a hostile is in attack range.
- Tests: `Assets/Tests/EditMode` (timeline invariants, formulas, party/XP/save round trip).

Not yet ported from the prototype: directional sprite animation, more villagers and house screens.

## Planned early

XP/levels and save/load are planned early so later systems are built to be saved. When adding runtime state, ask "how does this get saved?" and keep it expressible in `SaveData` with ids.

## Current combat-feedback direction

Atom 13 introduced/targets:
- visible monster hit reaction,
- monster death reaction instead of instant visual disappearance,
- party-hit HUD/screen feedback,
- attack/hit/miss/death/monster-attack audio hooks,
- feedback fitted inside the turn-action presentation window.

Current visual preference:
- monster attack may expand/lunge,
- monster being hit should compress slightly (smaller), not grow,
- hit feedback may briefly tint red.

## Controls currently expected

- Enter: toggle Real Time / Turn Based
- A: attack (a member with a bow/crossbow/firearm shoots when the target is beyond melee reach)
  - Real Time: hold to attack whenever somebody is ready
  - Turn Based: hold to auto-submit party attack actions when initiative reaches a party member
- Space: temporary turn-based Wait/pass action
- 1–4: manually select party member in real-time mode
- Arrow Up/Down: forward/back
- Arrow Left/Right: turn
- Page Up/Page Down: vertical look
- Insert: recenter vertical look
- S: cast the active member's quick spell (TB: the member whose turn it is)
- J opens the party journal. Use E or click near Edda to accept and turn in her hunt. Torches toggle independently and persist by SaveableId.
- P or right-click a HUD portrait opens CharacterSheetUI. Its member tabs are for inspection only. P or Esc closes the sheet.
- C: spellbook (cast, or set the quick spell); K: skills screen (spend skill points); I: inventory; Esc closes any of them. Menus pause Real Time.
- E or left-click uses a nearby door, switch or pickup through WorldInteraction. The HUD shows the E target. TestRoomDoors builds both side rooms.
- Mouse left click: manually select a monster
- Mouse remains visible/free in the Might & Magic style

Verify current bindings in code before modifying them.

## Avoid these regressions

- Do not restore fixed Fighter -> Cleric -> Rogue -> Mage -> Monsters turn order.
- Do not introduce "everyone acts once per round" unless explicitly requested.
- Do not make holding A process the whole action queue in a split second.
- Do not tie presentation delays directly to initiative/recovery values.
- Do not make invalid attacks free. The same goes for hostile spells: no target still spends SP and recovery.
- Do not teleport monsters during turn-based movement.
- Do not require a mouse-lock FPS control scheme unless explicitly requested.
- Do not silently replace the old-school party-RPG feel with modern action-RPG conventions.

## Git

- Git LFS tracks binary assets (see `.gitattributes`). Add new binary extensions there before committing them.
- Commit `.meta` files with their assets. Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`.
- Scenes and prefabs are text (Force Text serialization); keep scene edits focused to limit merge pain.

## When handing work back

State:
- what changed,
- which scripts changed,
- any Unity Inspector action required,
- what exact behavior to test,
- any known edge cases.

For nontrivial changes, prefer showing the reasoning at the system-design level, not dumping unnecessary implementation narration.
