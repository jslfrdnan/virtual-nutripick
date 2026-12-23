using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NutriPick.Editor
{
    internal static class EditorAssetUtility
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
                return;

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static void EnsureFolders(params string[] paths)
        {
            if (paths == null)
                return;

            foreach (var path in paths)
                EnsureFolder(path);
        }

        public static void ConfigureStaticModelImporter(string path, bool generateSecondaryUV, string logTag)
        {
            if (!File.Exists(path))
            {
                Debug.LogError($"[{logTag}] Missing FBX: {path}");
                return;
            }

            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return;

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importBlendShapes = false;
            importer.generateSecondaryUV = generateSecondaryUV;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();
        }

        public static Dictionary<string, Material> EnsureUrpMaterials(
            string folder,
            IReadOnlyDictionary<string, MaterialSpec> palette,
            Func<string, bool> isUnlitPredicate = null,
            Func<string, Texture2D> textureResolver = null,
            string logTag = "NutriPick")
        {
            EnsureFolder(folder);
            var result = new Dictionary<string, Material>();

            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (litShader == null)
            {
                Debug.LogError($"[{logTag}] URP Lit shader not found.");
                return result;
            }

            foreach (var pair in palette)
            {
                bool isUnlit = pair.Value.unlit || (isUnlitPredicate != null && isUnlitPredicate(pair.Key));
                var shader = isUnlit && unlitShader != null ? unlitShader : litShader;
                var path = $"{folder}/{pair.Key}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = shader;
                material.SetColor("_BaseColor", pair.Value.color);

                if (isUnlit && textureResolver != null)
                {
                    var texture = textureResolver(pair.Key);
                    if (texture != null)
                    {
                        material.SetTexture("_BaseMap", texture);
                        material.SetColor("_BaseColor", Color.white);
                    }
                }

                if (!isUnlit)
                {
                    material.SetFloat("_Metallic", pair.Value.metallic);
                    material.SetFloat("_Smoothness", pair.Value.smoothness);
                }

                if (pair.Value.transparent)
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_AlphaClip", 0f);
                    material.SetFloat("_ZWrite", 0f);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = (int)RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster", false);
                }

                if (pair.Value.emission.HasValue)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", pair.Value.emission.Value);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                EditorUtility.SetDirty(material);
                result[pair.Key] = material;
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        public static string NormalizeMaterialName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
                return string.Empty;

            return rawName.Replace(" (Instance)", string.Empty).Split('.')[0].Trim();
        }

        public static void RemapMaterials(
            GameObject root,
            IReadOnlyDictionary<string, Material> materials,
            Func<string, string> keyResolver = null,
            ISet<string> missingLog = null,
            string logTag = "NutriPick")
        {
            if (root == null || materials == null)
                return;

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (int index = 0; index < shared.Length; index++)
                {
                    if (shared[index] == null)
                        continue;

                    var key = NormalizeMaterialName(shared[index].name);
                    if (keyResolver != null)
                        key = keyResolver(key);

                    if (materials.TryGetValue(key, out var replacement))
                    {
                        shared[index] = replacement;
                    }
                    else if (missingLog != null && missingLog.Add(key))
                    {
                        Debug.LogWarning($"[{logTag}] No URP material for '{key}' on {renderer.name}.");
                    }
                }

                renderer.sharedMaterials = shared;
            }
        }

        public static Bounds CalculateBounds(GameObject root, bool localCenter = true)
        {
            if (root == null)
                return new Bounds(Vector3.zero, Vector3.one * 0.1f);

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(Vector3.zero, Vector3.one * 0.1f);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            if (!localCenter)
                return bounds;

            return new Bounds(root.transform.InverseTransformPoint(bounds.center), bounds.size);
        }
    }
}
