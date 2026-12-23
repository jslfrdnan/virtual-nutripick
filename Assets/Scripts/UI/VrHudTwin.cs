using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
        private const float HudReferenceWidth = 1600f;
        private const float HudReferenceHeight = 900f;
        private const float MirrorIntervalSeconds = 0.1f;

        private struct MirrorBinding
        {
            public Transform source;
            public Transform target;
            public TMP_Text sourceText;
            public TMP_Text targetText;
            public Image sourceImage;
            public Image targetImage;
            public bool isRoot;
        }

        private readonly List<MirrorBinding> bindings = new List<MirrorBinding>();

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
        private bool structureDirty = true;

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
            originalSizeDelta = transform is RectTransform rect ? rect.sizeDelta : Vector2.zero;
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

            structureDirty = true;
            SyncMirror();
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

            if (canvas.transform is RectTransform rect)
                rect.sizeDelta = new Vector2(HudReferenceWidth, HudReferenceHeight);

            float vertical = camera.fieldOfView * Mathf.Deg2Rad;
            float horizontal = 2f * Mathf.Atan(Mathf.Tan(vertical * 0.5f) * (HudReferenceWidth / HudReferenceHeight));
            float worldWidth = 2f * HudDistance * Mathf.Tan(horizontal * 0.5f);
            float scale = worldWidth / HudReferenceWidth;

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

            bindings.Clear();
            structureDirty = true;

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
            var wait = new WaitForSecondsRealtime(MirrorIntervalSeconds);
            while (true)
            {
                yield return wait;
                if (Clone == null)
                    yield break;
                SyncMirror();
            }
        }

        private void SyncMirror()
        {
            if (Clone == null)
                return;

            if (structureDirty || HasHierarchyChanged())
            {
                bindings.Clear();
                SyncHierarchyAndBind(transform, Clone.transform, true);
                structureDirty = false;
            }

            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.source == null || binding.target == null)
                {
                    structureDirty = true;
                    continue;
                }

                if (!binding.isRoot && binding.target.gameObject.activeSelf != binding.source.gameObject.activeSelf)
                    binding.target.gameObject.SetActive(binding.source.gameObject.activeSelf);

                CopyVisual(binding);
            }
        }

        private bool HasHierarchyChanged()
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.source == null || binding.target == null)
                    return true;
                if (binding.source.childCount != binding.target.childCount)
                    return true;
            }

            return bindings.Count == 0;
        }

        private void SyncHierarchyAndBind(Transform source, Transform target, bool isRoot)
        {
            if (source == null || target == null)
                return;
            if (source.name == "EventSystem" || target.name == "EventSystem")
                return;

            if (!isRoot && target.gameObject.activeSelf != source.gameObject.activeSelf)
                target.gameObject.SetActive(source.gameObject.activeSelf);

            while (target.childCount > source.childCount)
            {
                var extra = target.GetChild(target.childCount - 1);
                extra.SetParent(null, false);
                Destroy(extra.gameObject);
            }

            for (int i = 0; i < source.childCount; i++)
            {
                var sourceChild = source.GetChild(i);
                if (i >= target.childCount)
                {
                    var copy = Instantiate(sourceChild.gameObject, target, false);
                    copy.name = sourceChild.name;
                    StripInput(copy);
                    SetLayerRecursively(copy, RightHudLayer);
                }

                if (i < target.childCount)
                    SyncHierarchyAndBind(sourceChild, target.GetChild(i), false);
            }

            bindings.Add(new MirrorBinding
            {
                source = source,
                target = target,
                sourceText = source.GetComponent<TMP_Text>(),
                targetText = target.GetComponent<TMP_Text>(),
                sourceImage = source.GetComponent<Image>(),
                targetImage = target.GetComponent<Image>(),
                isRoot = isRoot
            });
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

        private static void CopyVisual(in MirrorBinding binding)
        {
            if (binding.sourceText != null && binding.targetText != null)
            {
                if (binding.targetText.text != binding.sourceText.text)
                    binding.targetText.text = binding.sourceText.text;
                binding.targetText.color = binding.sourceText.color;
                binding.targetText.fontSize = binding.sourceText.fontSize;
                binding.targetText.alignment = binding.sourceText.alignment;
                binding.targetText.textWrappingMode = binding.sourceText.textWrappingMode;
            }

            if (binding.sourceImage != null && binding.targetImage != null)
            {
                binding.targetImage.sprite = binding.sourceImage.sprite;
                binding.targetImage.color = binding.sourceImage.color;
                binding.targetImage.type = binding.sourceImage.type;
                binding.targetImage.fillAmount = binding.sourceImage.fillAmount;
                binding.targetImage.preserveAspect = binding.sourceImage.preserveAspect;
            }
        }
    }
}
