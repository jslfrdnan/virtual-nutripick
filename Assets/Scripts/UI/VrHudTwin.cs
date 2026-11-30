using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using NutriPick.Utilities;

namespace NutriPick.UI
{
    /// <summary>
    /// Creates a world-space copy of the HUD for the right eye and keeps it in
    /// sync with the original. Each HUD lives on its own layer so the left
    /// camera only renders the left copy and the right camera only the right.
    /// </summary>
    public class VrHudTwin : MonoBehaviour
    {
        public GameObject Clone { get; private set; }
        public bool IsActive => Clone != null;

        private const int LeftHudLayer = 28;
        private const int RightHudLayer = 29;
        private const float HudDistance = 1.5f;

        private Canvas sourceCanvas;
        private CanvasScaler sourceScaler;
        private GraphicRaycaster sourceRaycaster;
        private Coroutine mirrorLoop;

        private Transform originalParent;
        private int originalSibling;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Vector3 originalScale;
        private RenderMode originalRenderMode;
        private Camera originalWorldCamera;
        private float originalPlaneDistance;
        private bool originalScalerEnabled;
        private bool originalRaycasterEnabled;
        private int originalLayer;
        private int leftMask;
        private int rightMask;
        private Camera leftEyeCamera;
        private Vector2 originalSizeDelta;

        public void Initialize(Camera leftCamera, Camera rightCamera)
        {
            Dispose();

            sourceCanvas = GetComponent<Canvas>();
            sourceScaler = GetComponent<CanvasScaler>();
            sourceRaycaster = GetComponent<GraphicRaycaster>();

            originalParent = transform.parent;
            originalSibling = transform.GetSiblingIndex();
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;
            originalScale = transform.localScale;
            originalRenderMode = sourceCanvas != null ? sourceCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            originalWorldCamera = sourceCanvas != null ? sourceCanvas.worldCamera : null;
            originalPlaneDistance = sourceCanvas != null ? sourceCanvas.planeDistance : 1f;
            originalScalerEnabled = sourceScaler != null && sourceScaler.enabled;
            originalRaycasterEnabled = sourceRaycaster != null && sourceRaycaster.enabled;
            originalLayer = gameObject.layer;
            originalSizeDelta = (transform as RectTransform) != null ? ((RectTransform)transform).sizeDelta : Vector2.zero;
            leftEyeCamera = leftCamera;

            leftMask = leftCamera.cullingMask;
            rightMask = rightCamera.cullingMask;
            leftCamera.cullingMask = leftMask & ~(1 << RightHudLayer);
            rightCamera.cullingMask = rightMask & ~(1 << LeftHudLayer);

            ConfigureCanvas(sourceCanvas, leftCamera);
            SetLayerRecursively(gameObject, LeftHudLayer);

            Clone = new GameObject(gameObject.name + "_RightEye", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Clone.layer = RightHudLayer;
            var cloneCanvas = Clone.GetComponent<Canvas>();
            ConfigureCanvas(cloneCanvas, rightCamera);
            var cloneRaycaster = Clone.GetComponent<GraphicRaycaster>();
            if (cloneRaycaster != null)
                cloneRaycaster.enabled = false;

            mirrorLoop = StartCoroutine(MirrorLoop());
        }

        private void ConfigureCanvas(Canvas canvas, Camera camera)
        {
            if (canvas == null)
                return;

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = null;
            canvas.planeDistance = originalPlaneDistance;

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
                scaler.enabled = false;

            var rect = canvas.transform as RectTransform;
            if (rect != null)
                rect.sizeDelta = new Vector2(1600f, 900f);

            float vertical = camera.fieldOfView * Mathf.Deg2Rad;
            float horizontal = 2f * Mathf.Atan(Mathf.Tan(vertical * 0.5f) * (16f / 9f));
            float worldWidth = 2f * HudDistance * Mathf.Tan(horizontal * 0.5f);
            float scale = worldWidth / 1600f;

            canvas.transform.SetParent(camera.transform, false);
            canvas.transform.localPosition = new Vector3(0f, 0f, HudDistance);
            canvas.transform.localRotation = Quaternion.identity;
            canvas.transform.localScale = Vector3.one * scale;
        }

        public void Dispose()
        {
            if (mirrorLoop != null)
            {
                StopCoroutine(mirrorLoop);
                mirrorLoop = null;
            }

            if (Clone != null)
            {
                Destroy(Clone);
                Clone = null;
            }

            if (sourceCanvas != null)
            {
                sourceCanvas.renderMode = originalRenderMode;
                sourceCanvas.worldCamera = originalWorldCamera;
                sourceCanvas.planeDistance = originalPlaneDistance;
                transform.SetParent(originalParent, false);
                transform.SetSiblingIndex(originalSibling);
                transform.localPosition = originalPosition;
                transform.localRotation = originalRotation;
                transform.localScale = originalScale;
            }

            if (sourceScaler != null)
                sourceScaler.enabled = originalScalerEnabled;
            if (sourceRaycaster != null)
                sourceRaycaster.enabled = originalRaycasterEnabled;

            SetLayerRecursively(gameObject, originalLayer);
            if (leftEyeCamera != null)
                leftEyeCamera.cullingMask = leftMask;
            if (transform is RectTransform rect)
                rect.sizeDelta = originalSizeDelta;
        }

        private IEnumerator MirrorLoop()
        {
            var wait = new WaitForSecondsRealtime(0.1f);
            while (true)
            {
                yield return wait;
                if (Clone == null)
                    yield break;
                Mirror(transform, Clone.transform);
            }
        }

        private void Mirror(Transform source, Transform target)
        {
            if (source == null || target == null)
                return;
            if (source.name == "EventSystem" || target.name == "EventSystem")
                return;

            if (target != Clone.transform && target.gameObject.activeSelf != source.gameObject.activeSelf)
                target.gameObject.SetActive(source.gameObject.activeSelf);

            while (target.childCount > source.childCount)
            {
                var extra = target.GetChild(target.childCount - 1);
                extra.SetParent(null, false);
                Destroy(extra.gameObject);
            }

            for (int i = 0; i < source.childCount; i++)
            {
                if (i >= target.childCount)
                {
                    var copy = Instantiate(source.GetChild(i).gameObject, target, false);
                    copy.name = source.GetChild(i).name;
                    StripInput(copy);
                    SetLayerRecursively(copy, RightHudLayer);
                }

                if (i < target.childCount)
                    Mirror(source.GetChild(i), target.GetChild(i));
            }

            CopyVisual(source, target);
        }

        private static void StripInput(GameObject root)
        {
            foreach (var eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                eventSystem.gameObject.SetActive(false);
            foreach (var raycaster in root.GetComponentsInChildren<GraphicRaycaster>(true))
                raycaster.enabled = false;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private static void CopyVisual(Transform source, Transform target)
        {
            var sourceText = source.GetComponent<TMP_Text>();
            var targetText = target.GetComponent<TMP_Text>();
            if (sourceText != null && targetText != null)
            {
                if (targetText.text != sourceText.text)
                    targetText.text = sourceText.text;
                targetText.color = sourceText.color;
                targetText.fontSize = sourceText.fontSize;
                targetText.alignment = sourceText.alignment;
                targetText.textWrappingMode = sourceText.textWrappingMode;
            }

            var sourceImage = source.GetComponent<Image>();
            var targetImage = target.GetComponent<Image>();
            if (sourceImage != null && targetImage != null)
            {
                targetImage.sprite = sourceImage.sprite;
                targetImage.color = sourceImage.color;
                targetImage.type = sourceImage.type;
                targetImage.fillAmount = sourceImage.fillAmount;
                targetImage.preserveAspect = sourceImage.preserveAspect;
            }
        }
    }
}
