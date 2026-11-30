using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NutriPick.Flow;
using NutriPick.Player;
using NutriPick.UI;

namespace NutriPick.Tests
{
    public class VrModeTests
    {
        [SetUp]
        public void SetUp()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.ResetSession();
                GameSession.Instance.MarkIntroSeen();
                GameSession.Instance.sessionActive = true;
            }
        }

        [UnityTest]
        public IEnumerator DesktopStartsWithoutStereoCameras()
        {
            SceneManager.LoadScene("MainVR");
            yield return null;
            yield return null;

            var vr = Object.FindFirstObjectByType<VrModeController>();
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Assert.IsNotNull(vr, "VrModeController missing.");
            Assert.IsFalse(vr.IsVrActive, "Desktop should not start in VR mode.");
            Assert.AreEqual(1, cameras.Count(camera => camera.name == "Main Camera"), "Desktop should keep one main camera.");
            Assert.IsNull(GameObject.Find("RightEyeCamera"), "Desktop must not create a right-eye camera.");
        }

        [Test]
        public void MoveDirectionUsesHeadForward()
        {
            var forward = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
            var move = FirstPersonController.ResolveMove(new Vector2(0f, 1f), forward);
            Assert.That(move.x, Is.EqualTo(1f).Within(0.01f));
            Assert.That(Mathf.Abs(move.z), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator EnablingVrBuildsStereoCamerasAndMirroredHud()
        {
            SceneManager.LoadScene("MainVR");
            yield return null;
            yield return null;

            var flow = Object.FindFirstObjectByType<LevelFlowController>();
            var vr = Object.FindFirstObjectByType<VrModeController>();
            Assert.IsNotNull(flow, "LevelFlowController missing.");
            Assert.IsNotNull(vr, "VrModeController missing.");
            TestQuestUtility.StartLevel(flow);

            vr.EnableVr();
            yield return null;

            Assert.IsTrue(vr.IsVrActive, "VR mode should be active.");
            Assert.IsNotNull(vr.RightCamera, "Right-eye camera missing.");
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            Assert.AreEqual(VrModeController.EyeRect(aspect, true), vr.leftCamera.rect);
            Assert.AreEqual(VrModeController.EyeRect(aspect, false), vr.RightCamera.rect);
            Assert.That(vr.leftCamera.aspect, Is.EqualTo(16f / 9f).Within(0.01f));
            Assert.That(vr.RightCamera.aspect, Is.EqualTo(16f / 9f).Within(0.01f));
            Assert.That(vr.leftCamera.fieldOfView, Is.EqualTo(60f).Within(0.01f));
            Assert.IsFalse(vr.leftCamera.cullingMask == vr.RightCamera.cullingMask, "Eye masks should differ.");

            var hud = GameObject.Find("FigmaHUD");
            Assert.IsNotNull(hud, "HUD missing.");
            var twin = hud.GetComponent<VrHudTwin>();
            Assert.IsNotNull(twin, "HUD twin missing.");
            Assert.IsTrue(twin.IsActive, "Right-eye HUD should be active.");
            Assert.AreEqual(28, hud.layer, "Left HUD should use its own layer.");
            Assert.AreEqual(29, twin.Clone.layer, "Right HUD should use its own layer.");

            var status = hud.GetComponentInChildren<MealStatusBarPresenter>(true);
            Assert.IsNotNull(status, "Meal status presenter missing.");
            yield return new WaitForSecondsRealtime(0.3f);

            var cloneTexts = twin.Clone.GetComponentsInChildren<TMP_Text>(true).Select(text => text.text).ToArray();
            Assert.Contains(status.countsLabel.text, cloneTexts, "Right HUD should mirror the task text.");

            vr.DisableVr();
            yield return null;
            yield return null;

            Assert.IsFalse(vr.IsVrActive, "VR mode should be off.");
            Assert.IsNull(GameObject.Find("RightEyeCamera"), "Right-eye camera should be removed.");
            Assert.IsNull(GameObject.Find("FigmaHUD_RightEye"), "Right-eye HUD should be removed.");
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, hud.GetComponent<Canvas>().renderMode,
                "The HUD should return to desktop overlay mode.");
        }
    }
}
