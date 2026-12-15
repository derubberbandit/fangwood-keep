using Fangwood.Core;
using UnityEngine;

namespace Fangwood.World
{
    /// <summary>
    /// Old-school first-person movement on the keyboard: forward/back, turn, vertical look.
    /// The mouse stays free and visible (it is used to click monsters and UI).
    /// Movement is locked in turn-based mode; turning and looking stay available.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Min(0f)] public float moveSpeed = 5f;
        [Min(0f)] public float turnSpeed = 90f;
        [Min(0f)] public float lookSpeed = 60f;
        [Range(0f, 89f)] public float maxLookAngle = 75f;

        private CharacterController controller;
        private Transform cameraTransform;
        private float verticalVelocity;
        private float pitch;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            var cam = GetComponentInChildren<Camera>();
            cameraTransform = cam != null ? cam.transform : null;
        }

        /// <summary>Vertical look angle in degrees (positive looks down).</summary>
        public float Pitch => pitch;

        /// <summary>Places the party (used by save/load). Safe while the CharacterController is enabled.</summary>
        public void Teleport(Vector3 position, float yaw, float newPitch)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            bool wasEnabled = controller.enabled;
            controller.enabled = false; // a CharacterController overrides direct position changes
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = wasEnabled;
            verticalVelocity = 0f;
            pitch = Mathf.Clamp(newPitch, -maxLookAngle, maxLookAngle);
            if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null) return;

            bool turnBased = GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased;
            bool defeated = Party.PartyManager.Instance != null && Party.PartyManager.Instance.IsDefeated;

            float forward = turnBased || defeated ? 0f : input.ReadAxis(input.Move);
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += Physics.gravity.y * Time.deltaTime;
            Vector3 velocity = transform.forward * forward * moveSpeed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            if (!defeated)
                transform.Rotate(0f, input.ReadAxis(input.Turn) * turnSpeed * Time.deltaTime, 0f);

            if (cameraTransform != null)
            {
                pitch -= input.ReadAxis(input.Look) * lookSpeed * Time.deltaTime; // Page Up looks up
                if (input.WasPressed(input.RecenterLook)) pitch = 0f;
                pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }
    }
}
