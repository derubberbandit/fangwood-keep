using UnityEngine;

namespace Fangwood.Party
{
    /// <summary>
    /// XP needed per level. Placeholder curve: level n needs 1000 * n * (n - 1) / 2 total XP
    /// (0, 1000, 3000, 6000, ...). Swap the formula when balancing.
    /// </summary>
    public static class ExperienceTable
    {
        public static int TotalForLevel(int level)
        {
            level = Mathf.Max(1, level);
            return 1000 * level * (level - 1) / 2;
        }

        public static int LevelForExperience(int experience)
        {
            int level = 1;
            while (TotalForLevel(level + 1) <= experience) level++;
            return level;
        }
    }
}
