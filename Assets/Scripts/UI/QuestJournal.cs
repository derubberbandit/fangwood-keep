using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.Save;
using Fangwood.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>J browses the book. Only a conversation at the giver permits accepting or claiming.</summary>
    public class QuestJournal : GameMenu
    {
        protected override string MenuName => "Journal";
        protected override Vector2 PanelSize => new Vector2(800, 452);
        protected override InputAction ToggleAction(GameInput input) => input.Journal;
        protected override bool ShowMemberTabs => false;

        private HuntQuestDefinition conversation;
        private int page;

        private void OnEnable() => MonsterHealth.AnyDied += Killed;
        protected override void OnDisable()
        {
            MonsterHealth.AnyDied -= Killed;
            base.OnDisable();
        }

        private void Killed(MonsterHealth monster)
        {
            var save = SaveManager.Instance;
            if (save == null || save.database == null) return;
            foreach (var q in save.database.quests)
                if (q != null && q.targetSaveId == SaveableId.For(monster.gameObject) && !save.World.GetBool(q.Id + ".paid"))
                    CombatEvents.RaiseLog($"Journal updated (J)  -  Speak to {q.giverName}.");
        }

        public void Talk(HuntQuestDefinition quest)
        {
            if (GameInput.GameplayBlocked || quest == null) return;
            conversation = quest;
            Open();
        }

        protected override void OnClosing() => conversation = null;

        protected override void Build()
        {
            var save = SaveManager.Instance;
            var book = save != null && save.database != null ? save.database.quests : null;
            bool talking = conversation != null;
            if (!talking && (book == null || book.Count == 0))
            {
                Label("No leads yet.", 32, 52, 420, 42, 22, UiKit.Gold);
                return;
            }
            if (!talking) page = Mathf.Clamp(page, 0, book.Count - 1);
            var q = talking ? conversation : book[page];
            if (q == null) return;
            var stage = HuntQuest.Stage(q, save);
            string heading = talking ? q.giverTitle : "PARTY JOURNAL";
            Label(heading, 26, 13, 620, 26, 16, UiKit.Gold);
            var banner = UiKit.Image(Content, "Portrait field", new Color32(25, 45, 44, 255));
            UiKit.TopLeft(banner.rectTransform, new Vector2(24, -60), new Vector2(208, 300));
            UiBits.Outline(banner.rectTransform, new Color32(162, 124, 66, 255), 2f);
            var portrait = UiKit.Image(Content, "Speaker", Color.white);
            portrait.sprite = q.giverSprite;
            portrait.preserveAspect = true;
            UiKit.TopLeft(portrait.rectTransform, new Vector2(28, -78), new Vector2(200, 250));
            Label("<b>" + q.giverName + "</b>", 24, 315, 208, 40, 20, UiKit.Gold, TextAnchor.MiddleCenter);
            Label("<b>" + q.DisplayName + "</b>", 260, 56, 510, 46, 28, UiKit.Gold);
            string status = stage == HuntStage.Completed ? "COMPLETED" : stage == HuntStage.Return ?
                "READY TO CLAIM" : stage == HuntStage.Accepted ? "IN PROGRESS" : "NEW LEAD";
            Label(status, 261, 104, 510, 26, 15, new Color32(144, 216, 184, 255));

            string body;
            if (talking)
                body = stage == HuntStage.Offered ? q.offer : stage == HuntStage.Accepted ? q.reminder :
                    stage == HuntStage.Return ? q.success : q.thanks;
            else
                body = stage == HuntStage.Offered ? q.directions : stage == HuntStage.Accepted ? q.Description :
                    stage == HuntStage.Return ? "The hunt is over.\n\n" + q.directions : q.thanks;
            Label(body, 261, 150, 501, 165, 20, new Color32(240, 230, 210, 255), TextAnchor.UpperLeft);
            string reward = stage == HuntStage.Completed ? "Received" : "Reward";
            Label($"{reward}    {q.gold} gold    /    {q.experience} shared XP", 261, 316, 505, 38, 17, UiKit.Gold);
            if (talking && (stage == HuntStage.Offered || stage == HuntStage.Return))
            {
                bool accepting = stage == HuntStage.Offered;
                UiKit.Button(Content, accepting ? "Accept the hunt" : "Collect reward", new Vector2(260, -388),
                    new Vector2(213, 38), () =>
                    {
                        if (conversation != q) return;
                        if (accepting) HuntQuest.Accept(q);
                        else HuntQuest.Claim(q);
                        Rebuild();
                    }, new Color32(100, 79, 37, 255));
            }
            else if (!talking && book.Count > 1)
            {
                UiKit.Button(Content, "Previous", new Vector2(24, -388), new Vector2(99, 38),
                    () => { page--; Rebuild(); }, null, page > 0);
                UiKit.Button(Content, "Next", new Vector2(133, -388), new Vector2(99, 38),
                    () => { page++; Rebuild(); }, null, page + 1 < book.Count);
            }
            UiKit.Button(Content, talking ? "Farewell" : "Close journal", new Vector2(602, -388),
                new Vector2(170, 38), Close);
        }

        private void Label(string value, float x, float y, float width, float height, int size,
            Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            UiKit.Label(Content, value, new Vector2(x, -y), new Vector2(width, height), size, color, anchor);
        }
    }
}
