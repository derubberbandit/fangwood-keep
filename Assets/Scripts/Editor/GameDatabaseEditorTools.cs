using System.Collections.Generic;
using Fangwood.Data;
using UnityEditor;
using UnityEngine;

namespace Fangwood.Editor
{
    public static class GameDatabaseEditorTools
    {
        [MenuItem("CONTEXT/GameDatabase/Collect All Content")]
        private static void CollectAll(MenuCommand command)
        {
            var db = (GameDatabase)command.context;
            Undo.RecordObject(db, "Collect All Content");
            db.classes = FindAll<CharacterClassDefinition>();
            db.items = FindAll<ItemDefinition>();
            db.spells = FindAll<SpellDefinition>();
            db.monsters = FindAll<MonsterDefinition>();
            db.quests = FindAll<HuntQuestDefinition>();
            db.skills = FindAll<SkillDefinition>();
            db.enchantments = FindAll<EnchantmentDefinition>();
            db.BuildIndex();
            EditorUtility.SetDirty(db);
            Debug.Log($"GameDatabase: {db.classes.Count} classes, {db.items.Count} items, {db.spells.Count} spells, {db.monsters.Count} monsters, {db.quests.Count} quests, {db.skills.Count} skills, {db.enchantments.Count} enchantments.");
        }

        private static List<T> FindAll<T>() where T : ScriptableObject
        {
            var result = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            return result;
        }
    }
}
