using UnityEngine;
using UnityEngine.InputSystem;

namespace Fangwood.Core
{
    /// <summary>
    /// Single owner of the FangwoodControls actions asset. Gameplay scripts read actions from here
    /// instead of polling Keyboard.current, so rebinding happens in the asset only.
    ///
    /// Menus call BlockGameplay()/UnblockGameplay() (counted, so nested menus work). While blocked,
    /// the Exploration and Combat maps report nothing; the UI map keeps working.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        [SerializeField] private InputActionAsset actions;

        private static int blockCount;
        public static bool GameplayBlocked => blockCount > 0;

        public InputAction Move { get; private set; }
        public InputAction Turn { get; private set; }
        public InputAction Look { get; private set; }
        public InputAction RecenterLook { get; private set; }
        public InputAction Interact { get; private set; }
        public InputAction PointerPosition { get; private set; }
        public InputAction Select { get; private set; }

        public InputAction Attack { get; private set; }
        public InputAction ToggleTurnBased { get; private set; }
        public InputAction Wait { get; private set; }
        public InputAction CastQuickSpell { get; private set; }
        private InputAction[] selectMember;

        // System map (save/load). Optional: an older actions asset without it just has no save keys.
        public InputAction QuickSave { get; private set; }
        public InputAction QuickLoad { get; private set; }
        // Menu toggles (System map). Menus read these with MenuPressed, which works while gameplay is blocked.
        public InputAction Spellbook { get; private set; }
        public InputAction Skills { get; private set; }
        public InputAction Journal { get; private set; }
        public InputAction CharacterSheet { get; private set; }
        public InputAction Inventory { get; private set; }
        public InputAction CloseMenu { get; private set; }
        private InputAction[] saveSlot;
        private InputAction[] loadSlot;
        public const int SlotCount = 3;

        private InputActionMap exploration;
        private InputActionMap combat;
        private InputActionMap system;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            blockCount = 0;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("GameInput: a second instance was destroyed.", this);
                Destroy(this);
                return;
            }
            Instance = this;

            if (actions == null)
            {
                Debug.LogError("GameInput: assign Assets/Input/FangwoodControls.inputactions.", this);
                enabled = false;
                return;
            }

            exploration = actions.FindActionMap("Exploration", true);
            combat = actions.FindActionMap("Combat", true);

            Move = exploration.FindAction("Move", true);
            Turn = exploration.FindAction("Turn", true);
            Look = exploration.FindAction("Look", true);
            RecenterLook = exploration.FindAction("RecenterLook", true);
            Interact = exploration.FindAction("Interact", true);
            PointerPosition = exploration.FindAction("PointerPosition", true);
            Select = exploration.FindAction("Select", true);

            Attack = combat.FindAction("Attack", true);
            ToggleTurnBased = combat.FindAction("ToggleTurnBased", true);
            Wait = combat.FindAction("Wait", true);
            CastQuickSpell = combat.FindAction("CastQuickSpell", false);
            selectMember = new InputAction[4];
            for (int i = 0; i < 4; i++)
                selectMember[i] = combat.FindAction("SelectMember" + (i + 1), true);

            system = actions.FindActionMap("System", false);
            if (system != null)
            {
                QuickSave = system.FindAction("QuickSave", false);
                QuickLoad = system.FindAction("QuickLoad", false);
                Spellbook = system.FindAction("Spellbook", false);
                Skills = system.FindAction("Skills", false);
                Journal = system.FindAction("Journal", false);
                CharacterSheet = system.FindAction("CharacterSheet", false);
                Inventory = system.FindAction("Inventory", false);
                CloseMenu = system.FindAction("CloseMenu", false);
                saveSlot = new InputAction[SlotCount];
                loadSlot = new InputAction[SlotCount];
                for (int i = 0; i < SlotCount; i++)
                {
                    saveSlot[i] = system.FindAction("SaveSlot" + (i + 1), false);
                    loadSlot[i] = system.FindAction("LoadSlot" + (i + 1), false);
                }
            }
            else
            {
                Debug.LogWarning("GameInput: FangwoodControls has no System map, so save/load keys are off.", this);
            }
        }

        private void OnEnable()
        {
            exploration?.Enable();
            combat?.Enable();
            system?.Enable();
        }

        private void OnDisable()
        {
            exploration?.Disable();
            combat?.Disable();
            system?.Disable();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void BlockGameplay() => blockCount++;
        public static void UnblockGameplay() => blockCount = Mathf.Max(0, blockCount - 1);

        // Convenience reads that respect the gameplay block.

        public bool IsHeld(InputAction action) => !GameplayBlocked && action != null && action.IsPressed();
        public bool WasPressed(InputAction action) => !GameplayBlocked && action != null && action.WasPressedThisFrame();
        /// <summary>Pressed this frame, even while gameplay is blocked (menu open/close keys).</summary>
        public bool MenuPressed(InputAction action) => action != null && action.WasPressedThisFrame();
        public float ReadAxis(InputAction action) => GameplayBlocked || action == null ? 0f : action.ReadValue<float>();

        /// <summary>Index 0-3 of a party-member select key pressed this frame, or -1.</summary>
        public int SelectedMemberThisFrame()
        {
            if (GameplayBlocked || selectMember == null) return -1;
            for (int i = 0; i < selectMember.Length; i++)
                if (selectMember[i].WasPressedThisFrame()) return i;
            return -1;
        }

        /// <summary>Slot index 0-2 whose save key (Shift+F1-F3) was pressed this frame, or -1.</summary>
        public int SaveSlotPressedThisFrame() => FirstPressed(saveSlot);

        /// <summary>Slot index 0-2 whose load key (Ctrl+F1-F3) was pressed this frame, or -1.</summary>
        public int LoadSlotPressedThisFrame() => FirstPressed(loadSlot);

        private static int FirstPressed(InputAction[] slotActions)
        {
            if (GameplayBlocked || slotActions == null) return -1;
            for (int i = 0; i < slotActions.Length; i++)
                if (slotActions[i] != null && slotActions[i].WasPressedThisFrame()) return i;
            return -1;
        }

        public Vector2 PointerScreenPosition =>
            PointerPosition != null ? PointerPosition.ReadValue<Vector2>() : Vector2.zero;
    }
}
