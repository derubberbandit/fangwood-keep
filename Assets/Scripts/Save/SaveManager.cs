using System;
using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fangwood.Save
{
    /// <summary>
    /// Gathers scene state into SaveData and applies it back.
    ///
    /// Loading always reloads the saved scene first and applies the save in the fresh scene's Start, so nothing
    /// from the current session (combat mode, initiative, dying monsters, coroutines) can leak into the loaded game.
    /// The game comes back in Real Time mode with everyone ready; recovery timers are not saved.
    ///
    /// Keys (FangwoodControls "System" map): F5 quick save, F9 quick load, Shift+F1-F3 save slot, Ctrl+F1-F3 load slot.
    /// </summary>
    [DefaultExecutionOrder(-50)] // Start before the HUD and other systems read the party
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [Tooltip("Content lookup for save files. Filled automatically in the editor if left empty.")]
        public GameDatabase database;

        /// <summary>A save waiting for its scene to finish loading.</summary>
        private static SaveData pendingLoad;
        private static string pendingSlot;

        private WorldState world = new WorldState();
        private readonly Dictionary<MonsterHealth, string> monsterIds = new Dictionary<MonsterHealth, string>();
        /// <summary>Monsters killed in this scene so far: id -> definition id.</summary>
        private readonly Dictionary<string, string> killedMonsters = new Dictionary<string, string>();
        private string loadedMessage;

        /// <summary>Runtime world flags (doors, chests, quests). Saved and restored with the game.</summary>
        public WorldState World => world;

        public bool WasKilled(string id) => !string.IsNullOrEmpty(id) && killedMonsters.ContainsKey(id);

        public static string SlotName(int index) => (index + 1).ToString();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            pendingLoad = null;
            pendingSlot = null;
        }

        private void Awake()
        {
            Instance = this;
            CacheMonsterIds();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
        private void OnEnable() => MonsterHealth.AnyDied += OnMonsterDied;
        private void OnDisable() => MonsterHealth.AnyDied -= OnMonsterDied;

        private void Start()
        {
            if (pendingLoad == null) return;
            var data = pendingLoad;
            string slot = pendingSlot;
            pendingLoad = null;
            pendingSlot = null;
            Apply(data);
            loadedMessage = $"Game loaded ({DescribeSlot(slot)}).";
        }

        private void Update()
        {
            if (loadedMessage != null)
            {
                // One frame late so the HUD has subscribed to the log.
                CombatEvents.RaiseLog(loadedMessage);
                loadedMessage = null;
            }

            var input = GameInput.Instance;
            if (input == null) return;

            if (input.WasPressed(input.QuickSave)) Save(SaveSystem.QuickSlot);
            else if (input.WasPressed(input.QuickLoad)) Load(SaveSystem.QuickSlot);

            int saveSlot = input.SaveSlotPressedThisFrame();
            if (saveSlot >= 0) Save(SlotName(saveSlot));
            int loadSlot = input.LoadSlotPressedThisFrame();
            if (loadSlot >= 0) Load(SlotName(loadSlot));
        }

        // ---------------------------------------------------------------- saving

        public bool Save(string slot)
        {
            var party = PartyManager.Instance;
            if (party == null)
            {
                Debug.LogWarning("SaveManager: no PartyManager in the scene; nothing to save.", this);
                return false;
            }
            if (party.IsDefeated)
            {
                CombatEvents.RaiseLog("The party has fallen. Load a game instead.");
                return false;
            }

            if (ProjectileFlight.AnyPending)
            {
                CombatEvents.RaiseLog("Wait for the shot to land, then save again.");
                return false;
            }

            try
            {
                SaveSystem.Write(slot, Capture());
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                CombatEvents.RaiseLog("Save failed. See the Console.");
                return false;
            }

            Debug.Log($"Saved to {SaveSystem.PathFor(slot)}");
            CombatEvents.RaiseLog($"Game saved ({DescribeSlot(slot)}).");
            return true;
        }

        /// <summary>Snapshot of the current scene.</summary>
        public SaveData Capture()
        {
            var data = new SaveData
            {
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                sceneName = gameObject.scene.name,
            };

            var party = PartyManager.Instance;
            if (party != null)
            {
                Transform t = party.transform;
                data.partyX = t.position.x;
                data.partyY = t.position.y;
                data.partyZ = t.position.z;
                data.partyYaw = t.eulerAngles.y;
                var controller = party.GetComponent<FirstPersonController>();
                data.partyPitch = controller != null ? controller.Pitch : 0f;
                data.activeMemberIndex = party.ActiveMemberIndex;
                data.gold = party.Gold;
                foreach (var member in party.Members) data.party.Add(member.ToSave());
                foreach (var effect in party.Effects)
                    data.partyEffects.Add(new PartyEffectSave { spellId = effect.Spell.Id, remaining = effect.Remaining, magnitude = effect.Magnitude });

                var lead = party.Members.Count > 0 ? party.Members[0] : null;
                data.label = lead != null ? $"{lead.Name} Lv {lead.Level}, {data.sceneName}" : data.sceneName;
            }

            CaptureMonsters(data.monsters);
            if (LootManager.Instance != null) LootManager.Instance.Capture(data.pickups);
            data.world = world.Clone(); // Capturing unopened chests may reserve unique treasure.
            return data;
        }

        private void CaptureMonsters(List<MonsterSave> list)
        {
            foreach (var killed in killedMonsters)
                list.Add(new MonsterSave { id = killed.Key, definitionId = killed.Value, dead = true });

            foreach (var pair in monsterIds)
            {
                var monster = pair.Key;
                if (monster == null || monster.IsDead || killedMonsters.ContainsKey(pair.Value)) continue;
                Transform t = monster.transform;
                list.Add(new MonsterSave
                {
                    id = pair.Value,
                    definitionId = monster.definition != null ? monster.definition.Id : null,
                    hitPoints = monster.CurrentHitPoints,
                    provoked = monster.Provoked,
                    x = t.position.x, y = t.position.y, z = t.position.z,
                    yaw = t.eulerAngles.y,
                    weakenRemaining = monster.WeakenRemaining,
                    weakenMultiplier = monster.WeakenMultiplierForSave,
                });
            }
        }

        // ---------------------------------------------------------------- loading

        public bool Load(string slot)
        {
            if (!SaveSystem.TryRead(slot, out var data))
            {
                CombatEvents.RaiseLog(SaveSystem.Exists(slot)
                    ? $"Could not read {DescribeSlot(slot)}. See the Console."
                    : $"No saved game in {DescribeSlot(slot)}.");
                return false;
            }

            string sceneName = string.IsNullOrEmpty(data.sceneName) ? gameObject.scene.name : data.sceneName;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"SaveManager: scene '{sceneName}' is not in Build Settings, so the save can't be loaded.", this);
                CombatEvents.RaiseLog($"Can't load: scene {sceneName} is missing.");
                return false;
            }

            pendingLoad = data;
            pendingSlot = slot;
            SceneManager.LoadScene(sceneName);
            return true;
        }

        /// <summary>Applies a save to the current (freshly loaded) scene.</summary>
        public void Apply(SaveData data)
        {
            ApplyParty(data);
            ApplyMonsters(data.monsters);
            if (LootManager.Instance != null) LootManager.Instance.Apply(data.pickups, database);
            world = data.world != null ? data.world.Clone() : new WorldState();
        }

        private void ApplyParty(SaveData data)
        {
            var party = PartyManager.Instance;
            if (party == null) return;

            if (database == null)
            {
                Debug.LogError("SaveManager: assign the GameDatabase, or the party can't be restored.", this);
            }
            else
            {
                var members = new List<PartyMember>();
                foreach (var save in data.party)
                {
                    var member = save != null ? PartyMember.FromSave(save, database) : null;
                    if (member != null) members.Add(member);
                }
                if (members.Count > 0)
                {
                    party.SetMembers(members, data.gold);
                    party.SelectMember(data.activeMemberIndex);
                }
                else
                {
                    Debug.LogError("SaveManager: no party member in the save could be restored; keeping the starting party.", this);
                }

                var effects = new List<PartyEffect>();
                if (data.partyEffects != null)
                    foreach (var e in data.partyEffects)
                    {
                        var spell = e != null ? database.Get<SpellDefinition>(e.spellId) : null;
                        if (spell != null) effects.Add(new PartyEffect(spell, e.remaining, e.magnitude));
                        else if (e != null) Debug.LogWarning($"SaveManager: unknown spell id '{e.spellId}' in party effects; skipped.", this);
                    }
                party.SetEffects(effects);
            }

            var position = new Vector3(data.partyX, data.partyY, data.partyZ);
            var controller = party.GetComponent<FirstPersonController>();
            if (controller != null) controller.Teleport(position, data.partyYaw, data.partyPitch);
            else party.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, data.partyYaw, 0f));
        }

        private void ApplyMonsters(List<MonsterSave> saved)
        {
            var byId = new Dictionary<string, MonsterHealth>();
            foreach (var pair in monsterIds)
                if (pair.Key != null) byId[pair.Value] = pair.Key;

            foreach (var entry in saved)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                if (!byId.TryGetValue(entry.id, out var monster))
                {
                    if (entry.dead) killedMonsters[entry.id] = entry.definitionId; // keep it dead in the next save
                    else Debug.LogWarning($"SaveManager: saved monster '{entry.id}' is not in this scene; skipped.", this);
                    continue;
                }

                if (entry.dead)
                {
                    killedMonsters[entry.id] = entry.definitionId;
                    monsterIds.Remove(monster);
                    monster.RemoveAsAlreadyDead();
                    continue;
                }

                monster.RestoreHitPoints(entry.hitPoints);
                monster.RestoreWeaken(entry.weakenRemaining, entry.weakenMultiplier);
                monster.Provoked = entry.provoked;
                var cc = monster.GetComponent<CharacterController>();
                bool ccEnabled = cc != null && cc.enabled;
                if (cc != null) cc.enabled = false;
                monster.transform.SetPositionAndRotation(new Vector3(entry.x, entry.y, entry.z), Quaternion.Euler(0f, entry.yaw, 0f));
                if (cc != null) cc.enabled = ccEnabled;
            }
        }

        // ---------------------------------------------------------------- monsters

        /// <summary>
        /// Ids are taken once when the scene starts, before anything is destroyed, so hierarchy-path ids
        /// (which include sibling indexes) match between the session that saved and the one that loads.
        /// </summary>
        private void CacheMonsterIds()
        {
            monsterIds.Clear();
            var seen = new HashSet<string>();
            foreach (var monster in FindObjectsByType<MonsterHealth>(FindObjectsInactive.Include))
            {
                if (monster.gameObject.scene != gameObject.scene) continue;
                string id = SaveableId.For(monster.gameObject);
                if (!seen.Add(id))
                {
                    Debug.LogWarning($"SaveManager: duplicate save id '{id}'. Give these monsters distinct SaveableId ids.", monster);
                    continue;
                }
                monsterIds[monster] = id;
            }
        }

        private void OnMonsterDied(MonsterHealth monster)
        {
            if (!monsterIds.TryGetValue(monster, out var id))
            {
                // Spawned after the scene started: its path id is still fine as long as it has a SaveableId.
                id = SaveableId.For(monster.gameObject);
            }
            killedMonsters[id] = monster.definition != null ? monster.definition.Id : null;
        }

        private static string DescribeSlot(string slot) =>
            slot == SaveSystem.QuickSlot ? "quick save" : $"slot {slot}";

#if UNITY_EDITOR
        private void Reset() => FindDatabase();
        private void OnValidate() { if (database == null) FindDatabase(); }

        private void FindDatabase()
        {
            var guids = UnityEditor.AssetDatabase.FindAssets("t:GameDatabase");
            if (guids.Length == 0) return;
            database = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
        }
#endif
    }
}
