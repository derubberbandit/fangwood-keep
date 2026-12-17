# Fangwood Keep — Design & Development Context

_Carried over from the first prototype (last updated 2026-08-12) and revised 2026-12-15 for the fresh project._

## 0. Status of this repository (2026-12-15)

This is a fresh Unity 6.5 / URP project. It starts with:
- an organized folder and assembly layout (see AGENTS.md),
- the `FangwoodControls` input actions asset with the controls in section 14,
- ScriptableObject content definitions with stable ids (items, spells, classes, monsters) and a `GameDatabase`,
- JSON save/load (`SaveData` / `SaveSystem` / `SaveManager`, see section 14 for keys) and a placeholder XP curve (`ExperienceTable`),
- the party and combat core ported from the prototype (see AGENTS.md "Current architecture"): real time + continuous-initiative turn-based combat, melee attacks with commitment, targeting, monster AI with animated turn moves, hit/death feedback, generated placeholder audio, a code-built HUD, XP and levels,
- **Fangwood > Build Test Room**, which creates starter classes/items/monsters and the `TestRoom` scene.

Monster attacks now pick a weighted random living member (`CharacterClassDefinition.targetWeight`; the Fighter's higher weight stands in for the prototype's Protect rank). Monster kills award XP split among living members and level-ups apply immediately (training can come later).

The earlier prototype (outside this repo) got further than this document describes in places. Besides the combat systems below, it had early versions of: inventory grid UI, character sheet, skills (MM-style weapon/armor/magic/misc skills), spellbook and spell casting with projectiles, party portraits and party menu, dungeon doors/torches/interaction prompts, a hut/house screen, neutral villagers, monster corpse loot, and directional sprite animation. Treat those as reference implementations to port and clean up, not as finished designs.

### Originality

Fangwood Keep is an original game. Might & Magic VI–VIII are the reference for *mechanics and feel* only. No art, audio, text, names or other assets from those (or any other commercial) games may be used. Prototype art that came from those games stays out of this repo.

## 1. Project vision

Fangwood Keep is a Unity game for a first-person party RPG inspired chiefly by **Might & Magic VI / VII / VIII**.

The goal is not to clone those games line-for-line. The goal is to reproduce the parts of their feel that make the combat/exploration loop distinctive:

- a party of four characters represented through a first-person viewpoint,
- direct first-person movement through a 3D world,
- billboard/sprite-like monsters,
- real-time combat with per-character recovery,
- an Enter-key toggle into turn-based combat,
- turn-based mode that preserves speed differences instead of becoming a conventional round-robin RPG,
- readable old-school systems and immediate controls,
- incremental development in small "Atoms."

The intended eventual project is a modest personal RPG, not a huge production. Favor systems that can support roughly a 10-hour game without requiring AAA content pipelines or overbuilt architecture.

## 2. Development method: "Atoms"

Work has been organized into small numbered Atoms.

An Atom should generally:
- add one coherent behavior,
- be playable/testable immediately,
- use placeholders when final art/audio is unnecessary,
- avoid solving several future problems at once,
- leave a clean seam for the next Atom.

The user prefers seeing concrete progress quickly rather than building an enormous framework before the game is fun.

## 3. Party

Current conceptual party:

1. Fighter
2. Cleric
3. Rogue / Thief
4. Mage

Early prototype values used approximately:

| Member | Max HP | Attack Damage | Recovery |
|---|---:|---:|---:|
| Fighter | 24 | 5 | 1.5 |
| Cleric | 20 | 3 | 1.8 |
| Rogue | 18 | 4 | 0.8 |
| Mage | 14 | 2 | 2.0 |

Later initiative work separated **Reaction Time** from **Recovery Time**.

Example reaction values used during the initiative prototype were approximately:

| Actor | Reaction | Recovery |
|---|---:|---:|
| Rogue | 0.5 | 0.8 |
| Skeleton | 0.9 | 1.2 |
| Fighter | 1.0 | 1.5 |
| Cleric | 1.2 | 1.8 |
| Mage | 1.5 | 2.0 |

These are prototype tuning values, not permanent game balance.

### Meaning of the two timings

**Reaction Time**
- Initial delay when entering turn-based combat.
- Lower = acts sooner initially.

**Recovery Time**
- Delay after taking an action.
- Lower = acts more frequently over the long run.

This separation is intentional.

## 4. Real-time combat

Real-time combat was developed first.

Important behavior:

- Party members have individual recovery timers.
- A character can attack only when ready.
- Holding **A** should continuously attempt attacks.
- When the current active character attacks and enters recovery, the system should automatically move to another ready party member when possible.
- Real-time recovery counts down using elapsed time.
- Number keys 1–4 allow manual selection outside turn-based mode.
- Monsters detect the party within horizontal aggro range with a clear line of sight. Solid cover blocks sight. Triggers and other monsters do not.
- A valid attack (including a missed shot), hostile spell or damage can draw an individual monster from farther away. Projectiles alert on arrival. This pursuit survives saving and switching modes, ends behind cover and returns to normal detection once in range.
- Monsters attack when in range and when their own recovery/cooldown permits.

The important feel is that the party behaves like four independently recovering combatants sharing one viewpoint.

## 5. Turn-based mode

### Toggle

**Enter** toggles:
- `TURN BASED MODE: OFF`
- `TURN BASED MODE: ON`

The HUD currently displays the mode and can display the current actor.

### Why the first implementation was wrong

An early turn-based implementation effectively produced:

`Fighter -> Cleric -> Rogue -> Mage -> Skeletons`

That was rejected because it did not respect reaction/speed in a meaningful Might & Magic-like way.

Another early problem was that everyone entered turn-based mode with zero recovery and was immediately READY. The manager then had to break a pile of ties rather than simulate initiative.

### Current intended model: continuous initiative timeline

Turn-based combat is **not round based**.

When turn-based mode begins:

1. Living party members and monsters aware of the party receive an initial delay based on Reaction Time. Before each advance, monsters that lose awareness leave the timeline and newly aware monsters join with their own reaction delay. Existing participants keep their recovery.
2. The combat timeline advances to whoever becomes ready first.
3. That actor takes an action.
4. The actor receives its Recovery Time.
5. The timeline advances to the next ready actor.
6. Repeat.

Because it is continuous:
- a fast Rogue can take a second turn before a slow Mage has taken a first turn,
- monsters and party members exist on the same timeline,
- there is no invariant that each combatant gets exactly one turn per "round."

Example sequence:

`Rogue -> Skeleton -> Fighter -> Cleric -> Rogue -> Mage -> ...`

Do not normalize this into rounds.

## 6. Turn-based input and action commitment

When initiative reaches a party member, the combat system waits for party input.

### A key

A is the basic attack action.

Current intended behavior:

- A valid target in range and visible: attack hits normally.
- No target: swing at air.
- Target out of range: attack still happens as a miss.
- Target blocked by line of sight: attack still happens as a miss.
- In all cases, the party member has committed their action and enters recovery.

This avoids "free probing" where an invalid attack costs nothing.

### Holding A

In turn-based mode, holding A should automatically submit an attack whenever initiative reaches a party member.

This is meant to allow rapid low-attention combat, like holding attack in classic Might & Magic.

However, it must NOT make the simulation visually race through an entire action queue in milliseconds.

## 7. Simulation timing vs presentation timing

This distinction is now a core design rule.

**Initiative / recovery timing**
- Determines *who acts next*.
- Uses the simulated combat timeline.
- Fast stats may produce more actions.

**Presentation cadence**
- Determines *how quickly the player sees actions resolve*.
- Provides time for attack sounds, hit reactions, spell visuals, orientation, etc.
- Must not alter combat balance.

A prototype presentation delay of roughly **0.45 seconds after attacks/waits** has been used.

Turn-based monster movement has its own visible duration, followed by a small settling beat (roughly 0.12 seconds in the prototype).

These values are tunable.

Holding A should therefore look approximately like:

`Rogue attacks -> beat -> Skeleton attacks -> beat -> Fighter attacks -> beat -> Skeleton walks -> short beat -> Cleric attacks`

not like an instant log dump.

## 8. Monster movement

### Real time

Monsters use ordinary movement toward the party and animate while moving.

### Turn based

An early version simply called movement for the entire turn distance in one frame, creating a 1.5-unit teleport.

That was rejected.

Current intended behavior:
- a monster's turn-based move has a fixed maximum distance (prototype: about 1.5 units),
- it traverses that distance over time using its movement speed,
- its normal movement bob/sway animation plays,
- the initiative manager waits for the visible movement action to complete before resolving the next actor,
- after moving, the monster begins recovery.

Simulation must not run multiple later turns while the monster is still visually walking its current turn.

### Ranged monsters
A positive MonsterDefinition.projectileSpeed makes the monster cast within its attack range. The Gravecaller in the northwest uses cold magic. Bolts aim at the party's position on release. Move more than one metre or break line of sight before impact to avoid damage. Turn-based initiative waits for impact.

## 9. Targeting

The targeting system currently supports:

- automatic nearest-monster targeting,
- left-click manual selection,
- clicking empty world clears the manual selection,
- manual selection does not pass through UI,
- attack range checks,
- line-of-sight checks,
- target HUD name/HP.

A dying/dead monster should cease being a valid combat target immediately even if its death visual remains briefly on screen.

## 10. Monster visuals

Monsters are currently sprite/billboard based.

`BillboardSprite` keeps the monster facing the player's camera horizontally while staying upright.

`MonsterVisual` has evolved to cover:
- movement bob,
- movement sway,
- attack animation,
- hit reaction,
- death reaction.

### Current hit-direction preference

A monster that is hit should:
- briefly tint/flash red,
- **compress/get slightly smaller**, conveying impact/recoil.

It should not swell larger when being hit.

A prototype hit scale around `0.88 * startingScale` was preferred over an enlargement.

Monster attack animation may still expand/lunge, creating a readable contrast:

- attacking -> enlarge/lunge,
- being hit -> compress + red flash.

## 11. Death presentation

Initially `MonsterHealth` destroyed the GameObject immediately when HP reached zero.

For combat feedback, death now conceptually needs two states:

1. **Mechanically dead**
   - removed from targeting,
   - removed/ignored by initiative,
   - cannot act or be hit.

2. **Visually finishing death**
   - sprite can remain briefly,
   - sink/fade/death animation can complete,
   - then GameObject can be destroyed.

This prevents death from looking like instantaneous deletion.

## 12. Party damage

Current monster damage chooses a random living party member.

This is knowingly simple placeholder behavior.

The party tracks individual member HP. If an active member dies, selection advances to another living member. If everyone is dead, the party dies and movement/attack controls are disabled.

Smarter monster target selection is a future Atom rather than something to silently add during unrelated work.

## 13. Atom 13 — combat feedback

Atom 13 is/was the first dedicated combat-presentation pass.

Desired/current features include:

### Monster receives hit
- red hit flash,
- brief compression/squash,
- hit sound,
- presentation time before the next action.

### Monster dies
- immediately stops being a combat participant,
- visible short death reaction such as sink/fade,
- death sound,
- eventual GameObject destruction.

### Party attacks
- attack sound,
- miss/air-swing sound,
- valid attack result,
- invalid/no-target attack still consumes action.

### Party gets hit
- brief red screen feedback,
- struck party member's HUD identity emphasized momentarily,
- party-hit sound.

### Audio

A `CombatAudio` component/system was introduced for placeholder combat sound hooks. Early placeholder sounds may be generated rather than requiring imported production assets.

Final audio assets are not yet the priority. The architecture should make replacing placeholders simple.

## 14. Current controls

Expected controls at this point:

| Input | Action |
|---|---|
| Enter | Toggle Real Time / Turn Based |
| A | Attack |
| Hold A, RT | Keep attacking whenever party members become ready |
| Hold A, TB | Auto-submit attack when initiative reaches a party member |
| Space, TB | Temporary Wait/pass action |
| 1 / 2 / 3 / 4 | Select party member in real time |
| Up Arrow | Move forward |
| Down Arrow | Move backward |
| Left Arrow | Turn left |
| Right Arrow | Turn right |
| Page Up / Page Down | Vertical look |
| Insert | Recenter vertical look |
| Left Mouse | Select a monster or use a nearby door, lever or pickup |
| E | Use the prompted object in reach. Point at an object or face it. |
| P / right-click portrait | Character sheet for the active or clicked member. Tabs inspect other members without changing initiative. Hover over rows for details. P or Esc closes. |
| J | Party journal. Speak to a quest giver with E or left-click to accept and collect rewards. |
| I | Inventory (Esc closes) |
| F5 / F9 | Quick save / quick load. During projectile flight the game asks you to retry saving after impact. |
| Shift+F1 / F2 / F3 | Save to slot 1 / 2 / 3 |
| Ctrl+F1 / F2 / F3 | Load slot 1 / 2 / 3 |

Mouse is intentionally visible/free rather than permanently locked to camera look.

Check actual code for the latest binding before editing.

## 15. Script map (prototype; port as needed)

### `BillboardSprite.cs`
Keeps billboard monster art facing the camera while preserving upright orientation.

### `FirstPersonController.cs`
Handles:
- forward/back movement,
- keyboard turning,
- vertical look,
- movement lockout in turn-based mode.

### `GameModeManager.cs`
Owns Real Time / Turn Based state and Enter toggle.

### `PartyMember.cs`
Serializable party-character runtime data:
- name,
- HP,
- attack damage,
- reaction/recovery values,
- current recovery,
- ready/dead state.

### `PartyManager.cs`
Owns:
- four party members,
- active member,
- party recovery advancement,
- member selection,
- incoming monster damage,
- party death.

### `PlayerAttack.cs`
Owns:
- attack input,
- real-time auto-cycling through ready members,
- turn-based action submission,
- attack/miss commitment,
- attack range/LOS result.

### `CombatTurnManager.cs`
Owns:
- beginning/ending turn-based initiative,
- combat timeline advancement,
- determining the next ready actor,
- waiting for party input,
- automatic monster turns,
- pausing for animated actions,
- action presentation cadence.

This class is central. Avoid turning it back into a round-robin iterator.

### `MonsterAI.cs`
Owns:
- aggro,
- real-time pursuit,
- real-time attack,
- monster recovery,
- turn-based attack/movement action,
- animated turn movement.

### `MonsterHealth.cs`
Owns:
- monster health,
- mechanical death state,
- death handoff to visuals.

### `MonsterVisual.cs`
Owns lightweight sprite feedback:
- movement,
- attack,
- hit,
- death.

### `CombatAudio.cs`
Owns combat sound playback/hooks and currently may supply placeholders.

### `TargetingSystem.cs`
Owns:
- manual target,
- automatic target,
- nearest-monster search,
- LOS.

### `PlayerHUD.cs`
Owns:
- party HP,
- per-member HP,
- names/active highlight,
- recovery display,
- target panel,
- game-mode/current-actor display,
- party-hit feedback introduced around Atom 13.
- party cards with numeric HP, SP or Armor Class, unspent skill points, readiness and recovery. The gold border follows the active member in real time and the current party actor in turn-based combat. `PortraitArt` shares the four portraits from `Party.png` with the character sheet and generates fallback faces for other names.
- top-right minimap (`Minimap`).

### `PlayerHealth.cs`
Earlier/simple aggregate player-health script. Party health has since moved primarily into `PartyManager`; inspect whether this script is still in active use before building anything on it.

## 16. Unity-specific cautions discovered during development

### Serialized defaults

Public/serialized values already stored in a scene or prefab can survive changes to C# default initializers.

Example problem:
- add a new `reactionTime` field with a sensible code default,
- existing serialized objects may retain zero,
- everybody becomes immediately ready and initiative appears broken.

Whenever adding/tuning serialized fields:
- account for existing scene data,
- mention Inspector values that must be verified,
- avoid assuming recompilation resets objects to code defaults.

### Coroutines / visible action completion

Any action that takes visible time in turn-based mode cannot simply be launched while the turn manager continues its tight resolution loop.

The manager must know an action is still presenting/resolving and wait before advancing.

## 17. Bugs/design problems already solved

Do not accidentally reintroduce these:

1. **Fixed party order in turn-based mode**
   - Wrong: Fighter -> Cleric -> Rogue -> Mage -> monsters.
   - Correct: reaction/recovery timeline.

2. **Everyone starts READY**
   - Wrong: zero initial delay for all combatants.
   - Correct: initialize first action from Reaction Time.

3. **Recovery used as both reaction and recovery**
   - Wrong: one stat forced to serve two different purposes.
   - Correct: Reaction Time and Recovery Time are distinct.

4. **Turn monster teleport**
   - Wrong: move 1.5 units in one frame.
   - Correct: animate movement over time.

5. **Invalid attack is free**
   - Wrong: no target/range/LOS -> return without consuming action.
   - Correct: attacking air/missing is still an action.

6. **Hold A blitzes the whole turn queue**
   - Wrong: simulation resolves party/monster actions nearly frame-by-frame.
   - Correct: separate audiovisual presentation cadence.

7. **Hit animation makes monster bigger**
   - Undesired.
   - Preferred: compress it slightly when hit.

8. **`Random` namespace ambiguity**
   - Adding `using System;` alongside Unity can make `Random` ambiguous.
   - Where Unity random selection is intended, use `UnityEngine.Random.Range(...)` explicitly.

## 18. Near-term roadmap

The exact atom numbering after Atom 13 has not been permanently locked, but the likely sequence discussed was:

### Next: proper monster attack targeting
Move beyond purely random party-member targeting while keeping the initial implementation understandable.

### Basic character stats
Introduce Might & Magic-style attributes and derive some combat values rather than hardcoding everything.

### Weapons
Equipped weapons begin determining:
- damage,
- recovery,
- possibly range/type.

### Ranged attacks (done: ranged combat atom)
A member with a working bow, crossbow or firearm in the ranged slot shoots instead of swinging whenever the target is
beyond melee reach (or there is no target: the arrow flies off and the action is still spent). Bow skill covers bows
and crossbows; Firearms works the same way but no class can learn it yet. Shots: Accuracy + ranged weapon skill for
attack, weapon dice + skill/enchantment damage (no Might), the ranged weapon's own recovery (bows 1.2, crossbows 1.4),
ranged-slot weapon enchantments only. A visible arrow carries the hit; turn-based waits for its flight. Ammunition is
unlimited. Starting kit: Fighter Light Crossbow, Rogue Shortbow (both Bow rank 1).
Later: monsters with ranged attacks, ammunition if it ever adds something, a distance penalty to hit.

### First spell (done: spells and skills atom)
Six starter spells as `SpellDefinition` assets: Ember Dart (Fire bolt), Cinder Burst (Fire, Expert, burst), Wisp Light (Fire, party light),
Mend Wounds (Mending, heals the most injured), Stone Ward (Earth, party AC), Enfeeble (Spirit, target deals half damage).
Casting costs SP and recovery like an attack and fits the initiative timeline; power scales with school skill rank, mastery gates spells.
35 MM-style skills with Basic/Expert/Master/Grandmaster tiers feed combat formulas; 5 skill points per level.
Later: learning new skills and masteries from trainers, spell scrolls/books, more spells per school.

### Planned early (new project)
- XP and leveling: monsters grant XP (`MonsterDefinition.experience`), levels via `ExperienceTable`, MM-style training can come later.
- Save/load (done, first version): `SaveManager` captures party (stats, HP/SP, XP/level, attributes, equipment ids, gold), position/facing, scene, monsters (alive/dead, HP, position) by `SaveableId`, and `WorldState` key/value flags into versioned JSON in `Application.persistentDataPath`. Loading reloads the scene, then applies the save; the game resumes in Real Time with recovery cleared. New systems with state should write to `SaveManager.Instance.World` or extend `SaveData` (bump `CurrentVersion`, add a step to `SaveSystem.Migrate`).

### Inventory and loot (done, first version)
Per-member 14x9 grid backpacks (items take width x height cells), weapon/armor/shield slots that feed the existing formulas (equipping needs the item's skill), shared party gold, monster loot tables (`MonsterDefinition.goldMin/goldMax/loot`) dropped as a pile on death instead of gold going straight to the purse, placed pickups, potions (Redroot Tonic heals, Mossglass Draught restores SP), hover inspect, save v4 (backpack cells, pickups). Later: ring/amulet/helm/boot slots, two-handed weapons, a ranged slot, shops (item `value`), identify/unidentified items, dragging potions onto portraits, whether drinking in combat should cost recovery.

### Quartermaster
Torren stands east of the gate. The violet minimap dot marks him. ShopUI offers unlimited starter supplies, sales from the selected backpack, paid identification and repairs. No buyback yet. Maren can learn Trading from Torren for 25 gold, then spend skill points on it. Inventory, gold and trained skills use the existing save format.

### First quest
Edda offers A Bell for the Lost. HuntQuestDefinition links a named monster's SaveableId to dialogue and a one-time reward. The journal (J) is read-only. Acceptance and payment flags live in WorldState, and the kill is read from SaveManager, so an early kill still counts. Green minimap dots identify quest givers.

### Doors and environmental interactions
The west store has a hand-operated oak door. The east vault has an iron gate controlled by brass levers on both sides. WorldInteraction selects one visible WorldAction for E or a click. Interactions are free in either combat mode. Closed doors block movement and sight, and appear as blue minimap dots. The party and monsters can obstruct closing. Each door saves its destination in WorldState by stable id. Both levers follow the gate.

Later:
- more monster types,
- More NPCs and quest types beyond the first hunt,
- broader world/content systems.

Do not rush into all of these at once.

## 19. Desired collaboration style

When proposing a change:

- explain the behavior first,
- identify why the current behavior happens,
- keep the implementation small,
- make tuning values explicit,
- distinguish gameplay simulation from presentation,
- call out required Inspector changes,
- give a concrete test case.

The project benefits from iterative playtesting. Prefer "make one thing work, test it, then improve it" over speculative framework construction.

## 20. Current test scenarios

Useful regression tests:

### Real-time attack cycling
1. Stand near a Skeleton.
2. Hold A.
3. Ready party members should attack as their recovery allows.
4. Active party selection should cycle appropriately.

### Air swing
1. Have no valid enemy in attack range.
2. Attack.
3. Current actor should still enter recovery.
4. Miss/attack feedback should play.

### Turn-based initial initiative
1. Enter turn-based mode with multiple party members and Skeletons.
2. First actions should reflect Reaction Time.
3. It should not always begin Fighter -> Cleric -> Rogue -> Mage.

### Fast actor frequency
1. Use strongly different recovery values.
2. Verify a fast actor can act more than once before a slow actor returns.

### Hold-A pacing in turn-based mode
1. Hold A continuously.
2. Party turns should submit automatically.
3. Actions should retain visible/audio spacing rather than processing in milliseconds.

### Monster turn movement
1. Enter turn-based mode with a Skeleton outside attack range.
2. Skeleton should visibly walk its turn distance.
3. Initiative should not advance until the movement presentation completes.

### Hit feedback
1. Hit a Skeleton.
2. It should flash red and compress slightly.
3. It should not enlarge as the hit response.

### Death feedback
1. Land a lethal hit.
2. Skeleton should stop participating immediately.
3. Its death visual should finish before the object disappears.

### Party hit feedback
1. Allow a Skeleton to attack.
2. One living member should take damage.
3. HUD/screen/audio feedback should make the hit readable.

## 21. Final principle

The reference point is the *feel* of Might & Magic VI/VII/VIII:
fast, somewhat chaotic real-time party combat that can become readable turn-based tactical combat without changing the underlying notion that every combatant has their own speed and recovery.

When uncertain between a conventional modern RPG solution and a simple solution that preserves that identity, preserve the Fangwood/Might & Magic combat identity first.
