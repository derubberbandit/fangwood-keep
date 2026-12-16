using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Items;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Fangwood.World
{
    [RequireComponent(typeof(PartyManager))]
    public class WorldInteraction : MonoBehaviour
    {
        private Camera eye;
        private PartyManager party;
        private readonly Collider[] nearby = new Collider[48];
        public WorldAction Focus { get; private set; }

        private void Awake()
        {
            party = GetComponent<PartyManager>();
            eye = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            var input = GameInput.Instance;
            Focus = null;
            if (input == null || eye == null || party.IsDefeated || GameInput.GameplayBlocked) return;

            WorldAction pointed = null;
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                Ray ray = eye.ScreenPointToRay(input.PointerScreenPosition);
                if (Physics.Raycast(ray, out var hit, 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                    pointed = hit.collider.GetComponentInParent<WorldAction>();
            }

            // A click is precise. Never redirect a missed click to a different nearby object.
            if (pointed != null && pointed.isActiveAndEnabled && input.WasPressed(input.Select))
            {
                if (CanReach(pointed)) pointed.Use();
                else CombatEvents.RaiseLog("That is out of reach.");
                return;
            }

            Focus = pointed != null && CanReach(pointed) ? pointed : InFront();
            if (Focus != null && input.WasPressed(input.Interact)) Focus.Use();
        }

        private bool CanReach(WorldAction action)
        {
            if (!action.isActiveAndEnabled) return false;
            Vector3 point = action.UsePoint;
            Vector3 delta = point - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > action.Range * action.Range) return false;
            // Ignore pickup triggers but never reach through a wall or a closed gate.
            return !Physics.Linecast(eye.transform.position, point, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<WorldAction>() == action;
        }

        private WorldAction InFront()
        {
            var loot = LootManager.Instance;
            float radius = loot != null ? Mathf.Max(3f, loot.pickupRange) : 3f;
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius + 1f, nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.PositiveInfinity;
            WorldAction result = null;
            for (int i = 0; i < count; i++)
            {
                var action = nearby[i].GetComponentInParent<WorldAction>();
                if (action == null || action == result) continue;
                Vector3 delta = action.UsePoint - transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                float facing = distance < 0.1f ? 1f : Vector3.Dot(transform.forward, delta / distance);
                float threshold = action is WorldPickup && loot != null ? loot.interactFacing : 0.65f;
                if (facing < threshold) continue;
                // Prefer a usable lever over its locked door, then favour what the party faces.
                float score = distance + (1f - facing) * 2f;
                if (action is SlidingDoor door && door.switchOnly) score += 4f;
                if (score >= best || !CanReach(action)) continue;
                best = score;
                result = action;
            }
            return result;
        }
    }
}
