# Data

Game content as ScriptableObject assets. Every asset has a stable string `id` (see `GameDataAsset`).
Save files store ids, never asset references, so renaming or moving an asset does not break saves.

- Classes/  CharacterClassDefinition assets
- Items/    ItemDefinition assets
- Monsters/ MonsterDefinition assets
- Spells/   SpellDefinition assets
- GameDatabase.asset (create via Create > Fangwood > Game Database) lists everything for id lookup.
