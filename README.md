# Fangwood Keep

An original first-person party RPG in Unity, inspired by the feel of classic party cRPGs such as Might & Magic VI–VIII: a four-character party, free first-person exploration, and real-time combat you can switch to turn-based at any moment.

- Engine: Unity 6000.5.7f1 (Unity 6.5), URP 17.5, Input System, uGUI + TextMeshPro
- Design brief: [docs/FANGWOOD_CONTEXT.md](docs/FANGWOOD_CONTEXT.md)
- Working rules for contributors and coding agents: [AGENTS.md](AGENTS.md)

## Getting started

1. Install Git LFS (`git lfs install`) before cloning.
2. Open the folder in Unity Hub with editor 6000.5.7f1.
3. Open `Assets/Scenes/TestRoom.unity` and press **Play**. The populated room and its starter data are included. **Fangwood > Build Test Room** regenerates the scene and can overwrite scene edits.

For a standalone build, save scene edits and choose **Fangwood > Build Windows Player** with Windows Build Support installed. This builds the enabled scenes into `Builds/Windows`. Keep `Fangwood Keep.exe` together with its data folder, runtime folders and DLLs.

Press **Esc** while exploring to pause, save, load or quit. From another menu, **Esc** closes that menu first. The pause menu confirms overwrites and loads. Keyboard save and load shortcuts still act immediately.

Use the arrow keys to move and turn. Click a monster to target it, hold **A** to attack, and press **Enter** to toggle turn-based combat. **Space** waits a turn. Click a ready party card or press **1–4** to select a member in real time. The gold border follows initiative in turn-based combat. Cards show HP, spell points or Armor Class, and recovery. The gold point count is available to spend in **Skills (K)**. Press **P** to inspect the active character or right-click a party portrait. Use the character tabs to compare members and hover over stats for details. Press **Esc** to close.

Press **I** for inventory. Left-click an item, then click the paperdoll to equip it or drink a potion. Click a labeled slot to choose a specific hand or ring. Right-click worn gear to put it in the pack. With an item on the cursor, switch tabs to hand it over or right-click to put it back.

Use **K** for skills, **C** for the spellbook, **S** to quick-cast, and **E** to use the object named in the prompt. Left-clicking a nearby object also works.

Press **J** for the party journal. Talk to Edda, the bellkeeper marked in green near the west store, to begin **A Bell for the Lost**. Look for the Gravecaller in the northwest. Keep moving when it casts. Loot the unidentified amulet after the fight and pay Torren 40 gold to identify it. Try it on Maren or Oriel.

Torren, marked in violet outside the east vault, sells supplies, identifies items and repairs broken gear. Select a party member to trade from their pack. Maren can learn Trading from him for 25 gold.

From spawn, face the oak door on the left to open the store. Use the brass lever beside the iron gate on the right to enter the vault. A second lever inside operates the same gate. Blue minimap dots mark closed doors.

All art, audio and text in this project are original or properly licensed.
