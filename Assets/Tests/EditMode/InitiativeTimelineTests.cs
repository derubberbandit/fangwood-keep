using System.Collections.Generic;
using Fangwood.Combat;
using NUnit.Framework;

namespace Fangwood.Tests
{
    /// <summary>Locks in the continuous-initiative invariants from AGENTS.md.</summary>
    public class InitiativeTimelineTests
    {
        private class Actor : ICombatant
        {
            public string CombatName { get; }
            public bool CanAct { get; set; } = true;
            public float ReactionTime { get; }
            public float Recovery { get; }
            public float RecoveryRemaining { get; set; }

            public Actor(string name, float reaction, float recovery)
            {
                CombatName = name;
                ReactionTime = reaction;
                Recovery = recovery;
            }
        }

        /// <summary>Runs the timeline for n actions, each actor using its own recovery.</summary>
        private static List<string> Run(InitiativeTimeline timeline, int actions)
        {
            var order = new List<string>();
            for (int i = 0; i < actions; i++)
            {
                var next = (Actor)timeline.NextReady();
                if (next == null) break;
                order.Add(next.CombatName);
                next.RecoveryRemaining = next.Recovery;
            }
            return order;
        }

        [Test]
        public void NobodyStartsReady_EveryoneIsPlacedAtReactionTime()
        {
            var a = new Actor("A", 1.0f, 1.5f);
            var b = new Actor("B", 0.5f, 0.8f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { a, b });

            Assert.AreEqual(1.0f, a.RecoveryRemaining, 1e-5);
            Assert.AreEqual(0.5f, b.RecoveryRemaining, 1e-5);
        }

        [Test]
        public void FirstActorIsLowestReaction_NotListOrder()
        {
            var fighter = new Actor("Fighter", 1.0f, 1.5f);
            var cleric = new Actor("Cleric", 1.2f, 1.8f);
            var rogue = new Actor("Rogue", 0.5f, 0.8f);
            var mage = new Actor("Mage", 1.5f, 2.0f);
            var skeleton = new Actor("Skeleton", 0.9f, 1.2f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { fighter, cleric, rogue, mage, skeleton });

            var order = Run(timeline, 4);
            CollectionAssert.AreEqual(new[] { "Rogue", "Skeleton", "Fighter", "Cleric" }, order);
        }

        [Test]
        public void FastActorActsSeveralTimesBeforeSlowActorActsOnce()
        {
            var fast = new Actor("Fast", 0.5f, 0.5f);
            var slow = new Actor("Slow", 3.0f, 3.0f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { fast, slow });

            var order = Run(timeline, 7);
            int fastBeforeSlow = order.IndexOf("Slow");
            Assert.GreaterOrEqual(fastBeforeSlow, 5, string.Join(",", order));
        }

        [Test]
        public void NotRoundBased_CountsFollowSpeedRatio()
        {
            var fast = new Actor("Fast", 1f, 1f);
            var slow = new Actor("Slow", 2f, 2f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { fast, slow });

            var order = Run(timeline, 30);
            int fastCount = order.FindAll(n => n == "Fast").Count;
            int slowCount = order.FindAll(n => n == "Slow").Count;
            Assert.AreEqual(20, fastCount);
            Assert.AreEqual(10, slowCount);
        }

        [Test]
        public void ClockJumpsToNextReadyActor()
        {
            var a = new Actor("A", 0.7f, 1f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { a });
            timeline.NextReady();
            Assert.AreEqual(0.7f, timeline.Clock, 1e-5);
        }

        [Test]
        public void DeadActorsAreSkipped()
        {
            var a = new Actor("A", 0.5f, 1f) { CanAct = false };
            var b = new Actor("B", 1.0f, 1f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { a, b });
            Assert.AreSame(b, timeline.NextReady());
        }

        [Test]
        public void NobodyAbleToAct_ReturnsNull()
        {
            var a = new Actor("A", 0.5f, 1f) { CanAct = false };
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { a });
            Assert.IsNull(timeline.NextReady());
        }

        [Test]
        public void ExactTie_LowerReactionWins_ThenEarlierAdded()
        {
            var party = new Actor("Party", 1f, 1f);
            var monster = new Actor("Monster", 1f, 1f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { party, monster });
            Assert.AreSame(party, timeline.NextReady());
        }

        [Test]
        public void ActorAddedMidFight_StartsAtItsReactionFromNow()
        {
            var a = new Actor("A", 1f, 10f);
            var timeline = new InitiativeTimeline();
            timeline.Begin(new ICombatant[] { a });
            var first = (Actor)timeline.NextReady();
            first.RecoveryRemaining = first.Recovery;

            var late = new Actor("Late", 0.5f, 1f);
            timeline.Add(late);
            Assert.AreSame(late, timeline.NextReady());
            Assert.AreEqual(1.5f, timeline.Clock, 1e-5);
        }
    }
}
