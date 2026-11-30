using UnityEngine;
using UnityEngine.InputSystem;
using NutriPick.UI;

namespace NutriPick.Player
{
    /// <summary>
    /// Enables the cheap VR Box mode: phone gyro head tracking and a
    /// side-by-side stereo pair rendered by two ordinary cameras.
    /// Desktop behaviour stays untouched.
    /// </summary>
    public class VrModeController : MonoBehaviour
    {
        public Camera leftCamera;
        public Transform cameraPivot;
        public FirstPersonController player;
        public GamepadInput input;
        public bool forceVrInEditor;
        [Range(60f, 110f)] public float fieldOfView = 90f;
        [Range(0f, 0.08f)] public float eyeSeparation = 0.032f;

        public bool IsVrActive { get; private set; }
        public Camera RightCamera => rightCamera;

        private Camera rightCamera;
        private VrLookController lookController;
        private VrHudTwin hudTwin;
        private bool originalApplyLook;
        private float originalFieldOfView;
        private Vector3 originalLeftLocalPosition;
        private Rect originalLeftRect;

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
            if (leftCamera == null && cameraPivot != null)
                leftCamera = cameraPivot.GetComponentInChildren<Camera>();
        }

        private void Start()
        {
            bool androidGyro = Application.platform == RuntimePlatform.Android && SystemInfo.supportsGyroscope;
            if (forceVrInEditor || androidGyro)
                EnableVr();
        }

        private void Update()
        {
            if (!Application.isEditor || Keyboard.current == null)
                return;
            if (!Keyboard.current.f10Key.wasPressedThisFrame)
                return;

            if (IsVrActive)
                DisableVr();
            else
                EnableVr();
        }

        public void EnableVr()
        {
            if (IsVrActive || leftCamera == null)
                return;

            IsVrActive = true;

            if (Application.platform == RuntimePlatform.Android)
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            originalFieldOfView = leftCamera.fieldOfView;
            originalLeftLocalPosition = leftCamera.transform.localPosition;
            originalLeftRect = leftCamera.rect;

            leftCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            leftCamera.fieldOfView = fieldOfView;
            leftCamera.transform.localPosition = new Vector3(-eyeSeparation * 0.5f, originalLeftLocalPosition.y, originalLeftLocalPosition.z);

            var rightObject = Instantiate(leftCamera.gameObject, cameraPivot != null ? cameraPivot : leftCamera.transform.parent);
            rightObject.name = "RightEyeCamera";
            rightCamera = rightObject.GetComponent<Camera>();
            rightCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            rightCamera.fieldOfView = fieldOfView;
            rightCamera.transform.localPosition = new Vector3(eyeSeparation * 0.5f, originalLeftLocalPosition.y, originalLeftLocalPosition.z);
            rightCamera.tag = "Untagged";
            foreach (var listener in rightObject.GetComponentsInChildren<AudioListener>(true))
                Destroy(listener);

            if (player != null)
            {
                originalApplyLook = player.applyLookInput;
                player.SetLookInputEnabled(false);
                lookController = player.gameObject.AddComponent<VrLookController>();
                lookController.player = player;
                lookController.input = input;
                lookController.cameraPivot = cameraPivot;
                lookController.lookSpeed = player.lookSpeed;
                lookController.screenRoll = 90f;
                lookController.Calibrate();
            }

            var hud = GameObject.Find("FigmaHUD");
            if (hud != null)
            {
                hudTwin = hud.GetComponent<VrHudTwin>();
                if (hudTwin == null)
                    hudTwin = hud.AddComponent<VrHudTwin>();
                hudTwin.Initialize(leftCamera, rightCamera);
            }
        }

        public void DisableVr()
        {
            if (!IsVrActive)
                return;

            IsVrActive = false;

            if (rightCamera != null)
                Destroy(rightCamera.gameObject);

            if (leftCamera != null)
            {
                leftCamera.rect = originalLeftRect;
                leftCamera.fieldOfView = originalFieldOfView;
                leftCamera.transform.localPosition = originalLeftLocalPosition;
            }

            if (lookController != null)
            {
                Destroy(lookController);
                lookController = null;
            }

            if (player != null)
                player.SetLookInputEnabled(originalApplyLook);

            if (hudTwin != null)
                hudTwin.Dispose();
        }
    }
}
