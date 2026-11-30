using UnityEngine;

namespace NutriPick.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public CharacterController controller;
        public Transform cameraPivot;
        public GamepadInput input;
        [Header("Movement")]
        [Range(0.5f, 6f)] public float moveSpeed = 2.0f;
        [Header("Sprint")]
        [Range(1f, 4f)] public float sprintMultiplier = 2.0f;
        [Header("Look")]
        [Range(30f, 360f)] public float lookSpeed = 120f;
        public bool applyLookInput = true;
        public bool moveRelativeToHead;
        public float gravity = -9.81f;

        public bool IsSprinting => sprinting;

        private float pitch;
        private float verticalVelocity;
        private bool controlEnabled = true;
        private bool sprinting;

        private void Awake()
        {
            if (controller == null)
                controller = GetComponent<CharacterController>();
            if (input == null)
                input = GetComponent<GamepadInput>();
            if (cameraPivot == null)
            {
                var found = transform.Find("CameraPivot");
                if (found != null)
                    cameraPivot = found;
            }
        }

        private void Start()
        {
            // LevelFlow disables control while the Start Guide / quest menu is open.
            // Do not re-lock the cursor in that case, otherwise the menu cannot be clicked.
            if (controlEnabled)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (!controlEnabled || input == null || controller == null)
                return;

            if (input.SprintTogglePressed)
                sprinting = !sprinting;

            Vector3 forward = moveRelativeToHead && cameraPivot != null ? cameraPivot.forward : transform.forward;
            Vector3 move = ResolveMove(input.Move, forward);
            float speed = moveSpeed * (sprinting ? sprintMultiplier : 1f);
            controller.Move(move * speed * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);

            if (applyLookInput)
            {
                float yaw = input.Look.x * lookSpeed * Time.deltaTime;
                float pitchDelta = -input.Look.y * lookSpeed * Time.deltaTime;
                transform.Rotate(0f, yaw, 0f);

                pitch = Mathf.Clamp(pitch + pitchDelta, -80f, 80f);
                if (cameraPivot != null)
                    cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
            }
        }

        public void SetLookInputEnabled(bool enabled)
        {
            applyLookInput = enabled;
        }

        public static Vector3 ResolveMove(Vector2 stick, Vector3 forward)
        {
            forward = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                return Vector3.zero;

            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return right * stick.x + forward * stick.y;
        }

        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (!enabled)
                sprinting = false;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }
    }
}
