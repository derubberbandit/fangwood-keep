using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.UI;
using Fangwood.World;
using UnityEditor;
using UnityEngine;

namespace Fangwood.Editor
{
    internal static class TestRoomQuest
    {
        internal static HuntQuestDefinition BellQuest() =>
            TestRoomBuilder.LoadOrCreate<HuntQuestDefinition>("Assets/Data/Quests/A Bell for the Lost.asset",
                "A Bell for the Lost", q =>
                {
                    q.giverName = "Edda";
                    q.giverTitle = "KEEPER OF THE SOUTH BELL";
                    q.giverSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Edda.png");
                    q.targetSaveId = "testroom.gravecaller.1";
                    q.offer = "I cut the rope three nights ago. Still the bell rings, and every time it does, another name wears off a grave.\n\nThe Gravecaller waits in the northwest corner. Will you silence it before my son's name is gone?";
                    q.reminder = "Follow the west wall north. Watch for that blue light. When it leaves the creature's hands, step away from where you stood.";
                    q.success = "Did you hear it? A single note, then quiet.\n\nHis name is still there. I traced it with my thumb this morning. Take what I can give you.";
                    q.thanks = "The bell is quiet. Edda has tied a new rope, and the names of the lost are safe.";
                    q.directions = "Speak to Edda by the west store, just left of the southern entrance.";
                    q.gold = 75;
                    q.experience = 400;
                }, "Defeat the Gravecaller in the northwest of the yard. Its cold magic strikes where you stood when it cast.\n\nReturn to Edda by the west store for payment.");

        internal static void Build(GameObject systems, Transform level, HuntQuestDefinition quest)
        {
            var journal = systems.AddComponent<QuestJournal>();
            var keeper = new GameObject(quest.giverName);
            keeper.transform.SetParent(level, false);
            keeper.transform.localPosition = new Vector3(-2.95f, 0, -6.5f);
            var col = keeper.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = Vector3.up * 0.9f;
            col.size = new Vector3(1f, 1.8f, 0.52f);
            var giver = keeper.AddComponent<QuestGiver>();
            giver.quest = quest;
            giver.journal = journal;
            var portrait = new GameObject("Bellkeeper", typeof(SpriteRenderer), typeof(BillboardSprite));
            portrait.transform.SetParent(keeper.transform, false);
            portrait.GetComponent<SpriteRenderer>().sprite = quest.giverSprite;
        }
    }
}
