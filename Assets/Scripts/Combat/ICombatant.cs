namespace Fangwood.Combat
{
    /// <summary>
    /// Anything that takes part in the initiative timeline: party members and monsters.
    /// RecoveryRemaining is the time until this actor may act again (0 = ready).
    /// </summary>
    public interface ICombatant
    {
        string CombatName { get; }

        /// <summary>False when dead or otherwise out of the fight.</summary>
        bool CanAct { get; }

        /// <summary>Delay to the first action when turn-based combat begins. Lower is faster.</summary>
        float ReactionTime { get; }

        float RecoveryRemaining { get; set; }
    }
}
