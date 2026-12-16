using Fangwood.Core;
using Fangwood.Monsters;
using Fangwood.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Fangwood.Combat
{
    /// <summary>
    /// Which monster attacks go at. A left-clicked monster stays selected until it dies or the player
    /// clicks empty world; otherwise the nearest living monster within range is the target.
    /// Also answers range and line-of-sight questions.
    /// </summary>
    public class TargetingSystem : MonoBehaviour
    {
        [Min(1f)] public float targetingRange = 30f;
        [Tooltip("Layers that block line of sight and clicks. Default: everything.")]
        public LayerMask blockingLayers = Physics.DefaultRaycastLayers;

        public MonsterHealth SelectedTarget { get; private set; }
        public MonsterHealth CurrentTarget { get; private set; }

        private Camera viewCamera;

        private void Awake() => viewCamera = GetComponentInChildren<Camera>();

        private void Update()
        {
            HandleClickSelection();

            if (SelectedTarget == null || SelectedTarget.IsDead) SelectedTarget = null;
            CurrentTarget = SelectedTarget != null ? SelectedTarget : FindNearest(targetingRange);
        }

        private void HandleClickSelection()
        {
            var input = GameInput.Instance;
            if (input == null || viewCamera == null || !input.WasPressed(input.Select)) return;

            // Clicks on the HUD never select through it.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Ray ray = viewCamera.ScreenPointToRay(input.PointerScreenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, targetingRange, blockingLayers, QueryTriggerInteraction.Collide))
            {
                if (hit.collider.GetComponentInParent<WorldAction>() != null) return;
                var monster = hit.collider.GetComponentInParent<MonsterHealth>();
                if (monster != null && !monster.IsDead)
                {
                    SelectedTarget = monster;
                    return;
                }
            }
            SelectedTarget = null; // clicking empty world clears the manual choice
        }

        public MonsterHealth FindNearest(float maxRange)
        {
            MonsterHealth best = null;
            float bestDistance = maxRange;
            foreach (var monster in MonsterHealth.Living)
            {
                float d = Vector3.Distance(transform.position, monster.transform.position);
                if (d <= bestDistance)
                {
                    best = monster;
                    bestDistance = d;
                }
            }
            return best;
        }

        public float HorizontalDistanceTo(MonsterHealth monster)
        {
            Vector3 offset = monster.transform.position - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        public Vector3 AimPoint(MonsterHealth monster)
        {
            var c = monster.GetComponent<Collider>();
            return c != null && c.enabled ? c.bounds.center : monster.transform.position + Vector3.up * 0.9f;
        }

        /// <summary>True if a ray from the eye reaches this monster before anything else.</summary>
        public bool HasLineOfSight(MonsterHealth monster)
        {
            if (monster == null || monster.IsDead) return false;
            Vector3 origin = viewCamera != null ? viewCamera.transform.position : transform.position + Vector3.up;
            Vector3 toTarget = AimPoint(monster) - origin;

            if (Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, toTarget.magnitude + 0.5f,
                    blockingLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.GetComponentInParent<MonsterHealth>() == monster;
            }
            return false;
        }
    }
}
