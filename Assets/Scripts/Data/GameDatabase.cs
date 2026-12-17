using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    /// <summary>
    /// One asset that lists all content, so runtime code and save/load can find things by id.
    /// Use the context menu "Collect All Content" (editor) to refill the lists from the project.
    /// </summary>
    [CreateAssetMenu(menuName = "Fangwood/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        [Tooltip("Seven columns by four rows of 32 px inventory and pickup sprites.")]
        public Texture2D lootAtlas;
        public List<CharacterClassDefinition> classes = new List<CharacterClassDefinition>();
        public List<ItemDefinition> items = new List<ItemDefinition>();
        public List<SpellDefinition> spells = new List<SpellDefinition>();
        public List<HuntQuestDefinition> quests = new List<HuntQuestDefinition>();
        public List<MonsterDefinition> monsters = new List<MonsterDefinition>();
        public List<SkillDefinition> skills = new List<SkillDefinition>();
        public List<EnchantmentDefinition> enchantments = new List<EnchantmentDefinition>();

        [Tooltip("Random loot tuning per treasure level.")]
        public TreasureSettings treasure = new TreasureSettings();

        private Dictionary<string, GameDataAsset> byId;

        public T Get<T>(string id) where T : GameDataAsset
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (byId == null) BuildIndex();
            return byId.TryGetValue(id, out var asset) ? asset as T : null;
        }

        public void BuildIndex()
        {
            byId = new Dictionary<string, GameDataAsset>();
            Add(classes); Add(items); Add(spells); Add(monsters); Add(quests); Add(skills); Add(enchantments);
        }

        private void Add<T>(List<T> list) where T : GameDataAsset
        {
            if (list == null) return;
            foreach (var asset in list)
            {
                if (asset == null) continue;
                if (byId.ContainsKey(asset.Id))
                    Debug.LogError($"GameDatabase: duplicate id '{asset.Id}' ({asset.name})", asset);
                else
                    byId.Add(asset.Id, asset);
            }
        }

        private void OnEnable() => byId = null;
    }
}
