using Fangwood.Data;
using Fangwood.UI;
using UnityEngine;

namespace Fangwood.World
{
    public class QuestGiver : WorldAction
    {
        public HuntQuestDefinition quest;
        public QuestJournal journal;
        public override Vector3 UsePoint => transform.position + Vector3.up;
        public override string Prompt => "Talk to " + quest.giverName;
        public override void Use() => journal.Talk(quest);
    }
}
