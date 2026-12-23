using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NutriPick.Content;
using NutriPick.Flow;
using NutriPick.Interaction;
using NutriPick.NPC;
using NutriPick.Nutrition;
using NutriPick.Player;
using NutriPick.UI;

namespace NutriPick.Editor
{
    internal static class EditorSceneUtility
    {
        public static readonly string[] CampaignScenePaths =
        {
            "Assets/Scenes/MainVR.unity",
            "Assets/Scenes/Level02_Warteg.unity",
            "Assets/Scenes/Level03_Bazaar.unity"
        };

        private const string NpcFolder = "Assets/Prefabs/NPC";

        public static void EnsureCampaignBuildSettings()
        {
            var scenes = CampaignScenePaths
                .Where(File.Exists)
                .Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();

            EditorBuildSettings.scenes = scenes;
        }

        public static Scene OpenOrEnsureScene(string scenePath)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != scenePath)
                return EditorSceneManager.OpenScene(scenePath);
            return scene;
        }

        public static GameObject InstantiateModel(
            string fbxPath,
            Transform parent,
            string name,
            Vector3 localPosition,
            Quaternion localRotation,
            IReadOnlyDictionary<string, Material> materials,
            bool wrap = true,
            Func<string, string> materialKeyResolver = null,
            ISet<string> missingLog = null,
            string logTag = "NutriPick")
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null)
            {
                Debug.LogError($"[{logTag}] Missing model: {fbxPath}");
                return null;
            }

            if (!wrap)
            {
                var direct = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                direct.name = name;
                direct.transform.SetParent(parent, false);
                direct.transform.localPosition = localPosition;
                direct.transform.localRotation = localRotation;
                direct.transform.localScale = Vector3.one;
                EditorAssetUtility.RemapMaterials(direct, materials, materialKeyResolver, missingLog, logTag);
                return direct;
            }

            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = localPosition;
            wrapper.transform.localRotation = localRotation;
            wrapper.transform.localScale = Vector3.one;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper.transform);
            instance.name = "Model";
            EditorAssetUtility.RemapMaterials(instance, materials, materialKeyResolver, missingLog, logTag);
            return wrapper;
        }

        public static BoxCollider AddBoxCollider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var colliderObject = new GameObject(name);
            colliderObject.transform.SetParent(parent, false);
            var collider = colliderObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            return collider;
        }

        public static GameObject CreateGroundBox(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 size,
            Material material,
            bool addCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;

            if (material != null)
                go.GetComponent<Renderer>().sharedMaterial = material;

            if (!addCollider)
                UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());

            return go;
        }

        public static Light AddPointLight(
            Transform parent,
            string name,
            Vector3 localPosition,
            Color color,
            float range,
            float intensity,
            LightShadows shadows = LightShadows.None,
            float shadowStrength = 1f)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = localPosition;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            light.shadows = shadows;
            if (shadows != LightShadows.None)
                light.shadowStrength = shadowStrength;
            return light;
        }

        public static TextMeshPro CreateWorldText(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            Vector3 localPosition,
            Quaternion localRotation,
            float scale,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = Vector3.one * scale;

            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null)
            {
                tmp.font = font;
                tmp.fontSharedMaterial = font.material;
            }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(20f, 4f);
            tmp.raycastTarget = false;
            return tmp;
        }

        public static void WireCampaignScene(
            LevelFlowController flow,
            ReticleInteractor reticle,
            FirstPersonController player,
            GameObject hudObject,
            LevelDefinition level,
            NutritionRules rules,
            PlateController plate,
            FoodStand[] stands,
            ServeStation serveStation)
        {
            if (flow == null)
                return;

            var hudRoot = hudObject != null ? hudObject.GetComponent<HudRoot>() : null;
            if (hudRoot == null && hudObject != null)
                hudRoot = hudObject.AddComponent<HudRoot>();
            hudRoot?.ResolveMissingReferences();

            flow.level = level;
            flow.rules = rules;
            flow.plate = plate;
            flow.stands = stands;
            flow.serveStation = serveStation;
            flow.player = player;
            flow.input = player != null ? player.GetComponent<GamepadInput>() : null;
            flow.carrier = player != null ? player.GetComponent<HeldFoodCarrier>() : null;
            flow.reticle = reticle;
            flow.hud = hudRoot;
            flow.questOptions = QuestDataBuilder.LoadQuests();

            if (reticle != null)
            {
                reticle.flow = flow;
                reticle.plate = plate;
                reticle.serveStation = serveStation;
                reticle.infoCard = hudRoot != null ? hudRoot.infoCard : null;
                reticle.foodCards = hudRoot != null ? hudRoot.foodCards : null;
                reticle.prompt = hudRoot != null ? hudRoot.prompt : null;
            }
        }

        public static GameObject PlaceNpc(
            Transform parent,
            string prefabName,
            string name,
            Vector3 localPosition,
            float yaw,
            string role,
            string clip,
            bool apron,
            bool cap,
            bool seated,
            float phase,
            Vector3[] waypoints = null,
            string logTag = "NutriPick")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{NpcFolder}/{prefabName}.prefab");
            if (prefab == null)
            {
                Debug.LogError($"[{logTag}] Missing NPC prefab {prefabName}.");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            NpcKitBuilder.ConfigureRole(instance, apron, cap);

            var marker = instance.GetComponent<NpcMarker>();
            if (marker != null)
            {
                marker.role = role;
                marker.seated = seated;
            }

            var animator = instance.GetComponent<NpcAnimator>();
            if (animator != null)
            {
                animator.defaultState = clip;
                animator.phaseOffset = phase;
            }

            var walker = instance.GetComponent<NpcWalker>();
            if (walker != null && waypoints != null && waypoints.Length > 1)
            {
                walker.waypoints = waypoints;
                walker.speed = 0.9f;
                walker.pauseSeconds = 1.3f;
            }

            return instance;
        }
    }
}
