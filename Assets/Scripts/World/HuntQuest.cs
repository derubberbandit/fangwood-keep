using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Party;
using Fangwood.Save;

namespace Fangwood.World
{
    public enum HuntStage { Offered, Accepted, Return, Completed }

    /// <summary>Use the existing kill record so a victory before meeting the giver still counts.</summary>
    public static class HuntQuest
    {
        public static HuntStage Stage(HuntQuestDefinition quest, SaveManager save)
        {
            if (save.World.GetBool(quest.Id + ".paid")) return HuntStage.Completed;
            if (save.WasKilled(quest.targetSaveId)) return HuntStage.Return;
            return save.World.GetBool(quest.Id + ".accepted") ? HuntStage.Accepted : HuntStage.Offered;
        }

        public static bool Accept(HuntQuestDefinition quest)
        {
            var save = SaveManager.Instance;
            if (Stage(quest, save) != HuntStage.Offered) return false;
            save.World.SetBool(quest.Id + ".accepted", true);
            CombatEvents.RaiseLog($"Journal updated (J)  -  {quest.DisplayName}");
            return true;
        }

        public static bool Claim(HuntQuestDefinition quest)
        {
            var save = SaveManager.Instance;
            var party = PartyManager.Instance;
            if (party == null || party.IsDefeated || Stage(quest, save) != HuntStage.Return) return false;
            // Mark paid first, before gold or level-up listeners can run.
            save.World.SetBool(quest.Id + ".paid", true);
            party.AddGold(quest.gold);
            party.AwardExperience(quest.experience);
            CombatEvents.RaiseLog($"{quest.DisplayName} completed. Received {quest.gold} gold.");
            return true;
        }
    }
}
