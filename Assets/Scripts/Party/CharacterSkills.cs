using System.Collections.Generic;
using Fangwood.Data;

namespace Fangwood.Party
{
    /// <summary>
    /// One character's learned skills (skill -> rank) and unspent skill points. Runtime state only;
    /// class rules (what may be learned, mastery caps) are checked by PartyMember.
    /// </summary>
    public class CharacterSkills
    {
        public class Entry
        {
            public SkillDefinition Skill { get; }
            public int Rank { get; internal set; }
            public Entry(SkillDefinition skill, int rank) { Skill = skill; Rank = rank; }
        }

        private readonly List<Entry> entries = new List<Entry>();
        private int unspentPoints;

        public IReadOnlyList<Entry> Entries => entries;

        public int UnspentPoints
        {
            get => unspentPoints;
            set => unspentPoints = value < 0 ? 0 : value;
        }

        public bool Knows(SkillDefinition skill) => Find(skill) != null;

        public int RankOf(SkillDefinition skill) => Find(skill)?.Rank ?? 0;

        /// <summary>Adds a skill at the given rank. False if it is already known or invalid.</summary>
        public bool Learn(SkillDefinition skill, int rank = 1)
        {
            if (skill == null || rank <= 0 || Knows(skill)) return false;
            entries.Add(new Entry(skill, ClampRank(rank)));
            return true;
        }

        /// <summary>Sets a rank directly (save files, debug). Rank 0 or less forgets the skill.</summary>
        public void SetRank(SkillDefinition skill, int rank)
        {
            if (skill == null) return;
            var entry = Find(skill);
            if (rank <= 0)
            {
                if (entry != null) entries.Remove(entry);
                return;
            }
            if (entry == null) entries.Add(new Entry(skill, ClampRank(rank)));
            else entry.Rank = ClampRank(rank);
        }

        /// <summary>Cost to raise a known skill by one rank, or -1 if it can't be raised.</summary>
        public int RaiseCost(SkillDefinition skill)
        {
            var entry = Find(skill);
            if (entry == null || entry.Rank >= SkillRules.MaxRank) return -1;
            return SkillRules.RaiseCost(entry.Rank);
        }

        public bool CanRaise(SkillDefinition skill)
        {
            int cost = RaiseCost(skill);
            return cost > 0 && unspentPoints >= cost;
        }

        /// <summary>Spends points to raise a known skill by one rank.</summary>
        public bool TryRaise(SkillDefinition skill)
        {
            if (!CanRaise(skill)) return false;
            var entry = Find(skill);
            unspentPoints -= SkillRules.RaiseCost(entry.Rank);
            entry.Rank++;
            return true;
        }

        public void AddPoints(int amount)
        {
            if (amount > 0) unspentPoints += amount;
        }

        public void Clear()
        {
            entries.Clear();
            unspentPoints = 0;
        }

        private Entry Find(SkillDefinition skill)
        {
            if (skill == null) return null;
            foreach (var entry in entries)
                if (entry.Skill == skill) return entry;
            return null;
        }

        private static int ClampRank(int rank) => rank > SkillRules.MaxRank ? SkillRules.MaxRank : rank;
    }
}
