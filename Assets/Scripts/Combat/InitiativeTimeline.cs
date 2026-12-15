using System.Collections.Generic;

namespace Fangwood.Combat
{
    /// <summary>
    /// Continuous initiative timeline for turn-based mode. NOT rounds.
    ///
    /// Begin() puts every actor on the timeline at its Reaction Time. NextReady() jumps the clock
    /// forward to the earliest actor and returns it; the caller performs the action and then sets that
    /// actor's RecoveryRemaining to its Recovery Time. A fast actor can therefore act several times
    /// before a slow one acts once.
    ///
    /// Ties (two actors ready at the same instant) go to the lower Reaction Time, then to whoever
    /// was added first (the party is added before monsters).
    ///
    /// This class only decides order. Presentation pacing (animation, sound, delays) lives elsewhere
    /// and must never change the order.
    /// </summary>
    public class InitiativeTimeline
    {
        private readonly List<ICombatant> actors = new List<ICombatant>();

        /// <summary>Simulated combat time since Begin(), in seconds.</summary>
        public float Clock { get; private set; }

        public IReadOnlyList<ICombatant> Actors => actors;

        public void Begin(IEnumerable<ICombatant> combatants)
        {
            actors.Clear();
            Clock = 0f;
            foreach (var actor in combatants)
                Add(actor);
        }

        /// <summary>Adds an actor mid-fight. It starts at its Reaction Time from now.</summary>
        public void Add(ICombatant actor)
        {
            if (actor == null || actors.Contains(actor)) return;
            actors.Add(actor);
            actor.RecoveryRemaining = actor.ReactionTime > 0f ? actor.ReactionTime : 0.01f;
        }

        public void Remove(ICombatant actor) => actors.Remove(actor);

        public void Clear()
        {
            actors.Clear();
            Clock = 0f;
        }

        /// <summary>
        /// Advances the clock to the next actor that can act and returns it, or null if nobody can.
        /// Does not change the returned actor's recovery: the caller does that after the action.
        /// </summary>
        public ICombatant NextReady()
        {
            actors.RemoveAll(a => a == null);

            float soonest = float.PositiveInfinity;
            foreach (var actor in actors)
            {
                if (!actor.CanAct) continue;
                if (actor.RecoveryRemaining < soonest) soonest = actor.RecoveryRemaining;
            }

            if (float.IsPositiveInfinity(soonest)) return null;

            if (soonest > 0f)
            {
                Clock += soonest;
                foreach (var actor in actors)
                {
                    if (!actor.CanAct) continue;
                    actor.RecoveryRemaining = actor.RecoveryRemaining - soonest;
                    if (actor.RecoveryRemaining < 0f) actor.RecoveryRemaining = 0f;
                }
            }

            ICombatant best = null;
            foreach (var actor in actors)
            {
                if (!actor.CanAct || actor.RecoveryRemaining > 0f) continue;
                if (best == null || actor.ReactionTime < best.ReactionTime) best = actor;
            }
            return best;
        }
    }
}
