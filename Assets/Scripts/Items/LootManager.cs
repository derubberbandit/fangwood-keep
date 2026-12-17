using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.Save;
using UnityEngine;

namespace Fangwood.Items
{
    /// <summary>
    /// Loot in one scene: drops a pile (gold + loot table items) where a monster dies, handles pickups requested
    /// by WorldInteraction, and saves/restores every pickup.
    /// Taken gold goes to the shared party purse; items go to the active member's backpack, then the others'.
    /// Whatever fits nowhere stays on the ground.
    /// </summary>
    public class LootManager : MonoBehaviour
    {
        public static LootManager Instance { get; private set; }

        [Tooltip("How far away (metres) the party can take a pickup from.")]
        [Min(0.5f)] public float pickupRange = 3f;
        [Tooltip("Minimum facing dot product for E to offer a pickup without pointing at it.")]
        [Range(-1f, 1f)] public float interactFacing = 0.3f;
        [Tooltip("Content for random loot. Empty = the SaveManager's database.")]
        public GameDatabase database;

        private LootArt art;
        public LootArt Art => art ?? (art = new LootArt(Database != null ? Database.lootAtlas : null));

        private GameDatabase Database => database != null ? database : SaveManager.Instance != null ? SaveManager.Instance.database : null;

        /// <summary>Pickups placed in the scene, by save id. A null value means it has been emptied/taken.</summary>
        private readonly Dictionary<string, WorldPickup> scenePickups = new Dictionary<string, WorldPickup>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            Instance = this;
            // Ids are taken before anything is destroyed so hierarchy-path ids match between sessions (like monsters).
            foreach (var pickup in FindObjectsByType<WorldPickup>(FindObjectsInactive.Include))
            {
                if (pickup.gameObject.scene != gameObject.scene || pickup.IsDropped) continue;
                string id = SaveableId.For(pickup.gameObject);
                if (scenePickups.ContainsKey(id))
                    Debug.LogWarning($"LootManager: duplicate save id '{id}'. Give these pickups distinct SaveableId ids.", pickup);
                else
                    scenePickups[id] = pickup;
            }
        }

        private void OnDestroy()
        {
            art?.Release();
            if (Instance == this) Instance = null;
        }
        private void OnEnable() => MonsterHealth.AnyDied += OnMonsterDied;
        private void OnDisable() => MonsterHealth.AnyDied -= OnMonsterDied;

        private void OnMonsterDied(MonsterHealth monster)
        {
            var roll = LootRules.Roll(GameRandom.Source, monster.definition, Database, SaveManager.Instance?.World);
            if (roll.IsEmpty) return;
            SpawnPile(GroundPoint(monster.transform.position), roll.gold, roll.items);
        }

        /// <summary>Takes whatever fits: gold to the purse, items to backpacks. The pickup disappears once empty.</summary>
        public void Take(WorldPickup pickup)
        {
            var party = PartyManager.Instance;
            if (pickup == null || party == null) return;
            EnsureRolled(pickup);

            if (pickup.gold > 0)
            {
                party.AddGold(pickup.gold);
                CombatEvents.RaiseLog($"Found {pickup.gold} gold.");
                pickup.gold = 0;
            }

            var contents = pickup.Contents;
            for (int i = 0; i < contents.Count; i++)
            {
                var item = contents[i];
                if (item == null) continue;
                string name = item.Name;
                var receiver = party.GiveItem(item);
                if (receiver != null)
                {
                    CombatEvents.RaiseLog($"{receiver.Name} takes the {name}.");
                    contents[i] = null;
                }
                else
                {
                    CombatEvents.RaiseLog($"No room in any pack for the {name}.");
                }
            }
            contents.RemoveAll(i => i == null);

            if (pickup.IsEmpty) Remove(pickup);
            else pickup.RefreshArt();
        }

        /// <summary>Puts an item on the ground just in front of the party (inventory overflow).</summary>
        public void DropInFrontOfParty(ItemInstance item)
        {
            var party = PartyManager.Instance;
            if (item == null || party == null) return;
            var at = party.transform.position + party.transform.forward * 1.2f;
            SpawnPile(GroundPoint(at), 0, new List<ItemInstance> { item });
            CombatEvents.RaiseLog($"The {item.Name} is left on the ground.");
        }

        public WorldPickup SpawnPile(Vector3 position, int gold, List<ItemInstance> items)
        {
            var go = new GameObject("Loot Pile");
            go.transform.position = position;
            var pickup = go.AddComponent<WorldPickup>();
            pickup.IsDropped = true;
            pickup.Rolled = true;
            pickup.gold = Mathf.Max(0, gold);
            if (items != null) pickup.Contents.AddRange(items);
            return pickup;
        }

        /// <summary>Rolls a chest's random slots the first time anything needs its contents.</summary>
        public void EnsureRolled(WorldPickup pickup)
        {
            if (pickup == null || !pickup.HasUnrolledSlots) return;
            pickup.Rolled = true;
            for (int i = 0; i < pickup.randomSlots; i++)
            {
                var item = LootRules.RollChestSlot(GameRandom.Source, Database, pickup.treasureLevel, out int gold, SaveManager.Instance?.World);
                pickup.gold += gold;
                if (item != null) pickup.Contents.Add(item);
            }
        }

        private void Remove(WorldPickup pickup)
        {
            if (!pickup.IsDropped)
            {
                foreach (var pair in scenePickups)
                    if (pair.Value == pickup) { scenePickups[pair.Key] = null; break; }
            }
            pickup.gameObject.SetActive(false); // leaves WorldPickup.All at once
            Destroy(pickup.gameObject);
        }

        /// <summary>The floor under a point (or the point itself if there is no floor).</summary>
        private static Vector3 GroundPoint(Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.point;
            return point;
        }

        // ---------------------------------------------------------------- save/load

        public void Capture(List<PickupSave> list)
        {
            foreach (var pair in scenePickups)
            {
                var save = new PickupSave { id = pair.Key };
                if (pair.Value != null) { EnsureRolled(pair.Value); Fill(save, pair.Value); }
                list.Add(save);
            }
            foreach (var pickup in WorldPickup.All)
            {
                if (!pickup.IsDropped || pickup.IsEmpty || pickup.gameObject.scene != gameObject.scene) continue;
                var save = new PickupSave();
                Fill(save, pickup);
                list.Add(save);
            }
        }

        private static void Fill(PickupSave save, WorldPickup pickup)
        {
            var p = pickup.transform.position;
            save.x = p.x; save.y = p.y; save.z = p.z;
            save.gold = pickup.gold;
            foreach (var item in pickup.Contents)
                if (item != null) save.items.Add(item.ToSave<ItemSave>());
        }

        /// <summary>Applies saved pickups to the freshly loaded scene. Placed pickups missing from the save keep their scene contents.</summary>
        public void Apply(List<PickupSave> saved, GameDatabase database)
        {
            if (saved == null) return;
            foreach (var entry in saved)
            {
                if (entry == null) continue;
                var items = new List<ItemInstance>();
                if (entry.items != null && database != null)
                    foreach (var itemSave in entry.items)
                    {
                        var item = ItemInstance.FromSave(itemSave, database);
                        if (item != null) items.Add(item);
                    }

                if (string.IsNullOrEmpty(entry.id))
                {
                    if (entry.gold > 0 || items.Count > 0)
                        SpawnPile(new Vector3(entry.x, entry.y, entry.z), entry.gold, items);
                    continue;
                }

                if (!scenePickups.TryGetValue(entry.id, out var pickup))
                {
                    Debug.LogWarning($"LootManager: saved pickup '{entry.id}' is not in this scene; skipped.", this);
                    continue;
                }
                if (pickup == null) continue;
                pickup.gold = entry.gold;
                pickup.Rolled = true;
                pickup.Contents.Clear();
                pickup.Contents.AddRange(items);
                if (pickup.IsEmpty) Remove(pickup);
                else pickup.RefreshArt();
            }
        }
    }
}
