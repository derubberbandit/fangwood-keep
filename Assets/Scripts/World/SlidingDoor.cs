using Fangwood.Combat;
using Fangwood.Save;
using UnityEngine;

namespace Fangwood.World
{
    /// <summary>The frame stays put for interaction. Only the solid leaf slides into the wall.</summary>
    [RequireComponent(typeof(SaveableId))]
    public class SlidingDoor : WorldAction
    {
        public BoxCollider leaf;
        public bool switchOnly;
        public float travel = 2.15f;
        [Min(0.05f)] public float duration = 0.65f;
        public bool IsOpen { get; private set; }
        public bool Moving => progress != (IsOpen ? 1f : 0f);
        private float progress;
        private Vector3 closedPosition;
        private string saveKey;

        public override string Prompt => switchOnly ? name + "  -  Use the brass lever" :
            (IsOpen ? "Close " : "Open ") + name;

        private void Awake()
        {
            closedPosition = leaf.transform.localPosition;
            saveKey = GetComponent<SaveableId>().Id;
        }

        private void Start()
        {
            // SaveManager restores world flags before other Start methods.
            var save = SaveManager.Instance;
            // A save from before the room existed may put an actor inside the panel.
            // Merely standing against a closed door must not open it on load.
            IsOpen = (save != null && save.World.GetBool(saveKey)) || Occupied(restoring: true);
            progress = IsOpen ? 1f : 0f;
            PositionLeaf();
        }

        public override void Use()
        {
            if (switchOnly) CombatEvents.RaiseLog("A brass lever controls the " + name + ".");
            else Toggle();
        }

        public void Toggle()
        {
            if (IsOpen && Occupied())
            {
                CombatEvents.RaiseLog("The doorway is blocked.");
                return;
            }
            SetOpen(!IsOpen);
            CombatEvents.RaiseLog(name + (IsOpen ? " opens." : " closes."));
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            if (SaveManager.Instance != null) SaveManager.Instance.World.SetBool(saveKey, open);
        }

        private bool Occupied(bool restoring = false)
        {
            // Check the whole opening, including a small margin around the moving panel.
            var extent = Vector3.Scale(leaf.size, leaf.transform.lossyScale) * 0.5f;
            extent += restoring ? new Vector3(-0.1f, 0f, -0.1f) : new Vector3(0.04f, 0f, 0.12f);
            extent.x = Mathf.Max(0.01f, extent.x);
            extent.z = Mathf.Max(0.01f, extent.z);
            foreach (var hit in Physics.OverlapBox(transform.TransformPoint(closedPosition), extent,
                         transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit is CharacterController) return true;
            return false;
        }

        private void Update()
        {
            if (!Moving || Time.deltaTime <= 0f) return;
            if (!IsOpen && Occupied())
            {
                SetOpen(true);
                CombatEvents.RaiseLog("The doorway is blocked. The door slides back.");
            }
            progress = Mathf.MoveTowards(progress, IsOpen ? 1f : 0f, Time.deltaTime / duration);
            PositionLeaf();
        }

        private void PositionLeaf()
        {
            leaf.transform.localPosition = closedPosition + Vector3.right * (travel * Mathf.SmoothStep(0f, 1f, progress));
        }
    }
}
