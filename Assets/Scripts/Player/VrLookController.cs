using UnityEngine;
using UnityEngine.InputSystem;

namespace NutriPick.Player
{
    /// <summary>
    /// Adds phone gyro head tracking on top of the existing gamepad look.
    /// The right stick still turns the body and adds pitch, while the gyro
    /// rotates the camera pivot. Both therefore move the view.
    /// </summary>
    public class VrLookController : MonoBehaviour
    {
        public FirstPersonController player;
        public Transform cameraPivot;
        public GamepadInput input;
        [Range(30f, 360f)] public float lookSpeed = 120f;
        [Range(30f, 89f)] public float pitchLimit = 80f;
        [Tooltip("Degrees added around Z to match the screen orientation. Landscape left is 90.")]
        public float screenRoll = 90f;

        public bool HasGyro { get; private set; }

        private float stickPitch;
        private Quaternion initialHead = Quaternion.identity;
        private bool calibrated;
        private AttitudeSensor attitudeSensor;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<FirstPersonController>();
            if (input == null)
                input = GetComponent<GamepadInput>();
            if (cameraPivot == null)
            {
                var found = transform.Find("CameraPivot");
                if (found != null)
                    cameraPivot = found;
            }

            if (player != null)
                lookSpeed = player.lookSpeed;
        }

        private void OnEnable()
        {
            attitudeSensor = AttitudeSensor.current;
            if (attitudeSensor == null && SystemInfo.supportsGyroscope)
                InputSystem.AddDevice<AttitudeSensor>();

            attitudeSensor = AttitudeSensor.current;
            if (attitudeSensor != null)
            {
                InputSystem.EnableDevice(attitudeSensor);
                HasGyro = true;
            }
        }

        private void Update()
        {
            if (cameraPivot == null)
                return;

            if (HasGyro)
            {
                if (!calibrated)
                {
                    initialHead = RawHead();
                    calibrated = true;
                }

                float yaw = input != null ? input.Look.x * lookSpeed * Time.deltaTime : 0f;
                if (Mathf.Abs(yaw) > 0f)
                    transform.Rotate(0f, yaw, 0f);

                float pitchDelta = input != null ? -input.Look.y * lookSpeed * Time.deltaTime : 0f;
                stickPitch = Mathf.Clamp(stickPitch + pitchDelta, -pitchLimit, pitchLimit);

                Quaternion head = Quaternion.Inverse(initialHead) * RawHead();
                cameraPivot.localRotation = head * Quaternion.Euler(stickPitch, 0f, 0f);
            }
            else
            {
                float yaw = input != null ? input.Look.x * lookSpeed * Time.deltaTime : 0f;
                float pitchDelta = input != null ? -input.Look.y * lookSpeed * Time.deltaTime : 0f;
                transform.Rotate(0f, yaw, 0f);
                stickPitch = Mathf.Clamp(stickPitch + pitchDelta, -pitchLimit, pitchLimit);
                cameraPivot.localRotation = Quaternion.Euler(stickPitch, 0f, 0f);
            }
        }

        public void Calibrate()
        {
            initialHead = RawHead();
            calibrated = true;
        }

        private Quaternion RawHead()
        {
            if (attitudeSensor == null)
                return Quaternion.identity;

            return Convert(attitudeSensor.attitude.ReadValue(), screenRoll);
        }

        private static Quaternion Convert(Quaternion attitude, float roll)
        {
            Quaternion converted = new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w);
            return Quaternion.Euler(90f, 0f, roll) * converted;
        }

        public static Quaternion RelativeHead(
            Quaternion attitude,
            Quaternion initial,
            float screenRoll)
        {
            return Quaternion.Inverse(Convert(initial, screenRoll)) * Convert(attitude, screenRoll);
        }
    }
}
