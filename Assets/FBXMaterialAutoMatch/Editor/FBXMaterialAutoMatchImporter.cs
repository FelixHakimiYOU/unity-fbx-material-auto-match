using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace FBXMaterialAutoMatch
{
    internal static class FBXMaterialAutoMatchImporter
    {
        internal const string ToolDisplayName = "FBX Material Auto Match";

        private static bool VerboseLogging
        {
            get => EditorPrefs.GetBool(FBXMaterialAutoMatchConfig.VerboseLoggingEditorPrefKey, false);
            set => EditorPrefs.SetBool(FBXMaterialAutoMatchConfig.VerboseLoggingEditorPrefKey, value);
        }

        private sealed class TextureSet
        {
            public Texture2D Albedo;
            public Texture2D Normal;
            public Texture2D MetallicSmoothness;
            public Texture2D Emission;
            public Texture2D Occlusion;
        }

        private sealed class MaterialSlot
        {
            public string Name;
        }

        [MenuItem("Tools/FBX Material Auto Match/Build Materials For Selected Model")]
        internal static void BuildMaterialsForSelectedModel()
        {
            var selectedObject = Selection.activeObject;
            if (selectedObject == null)
            {
                EditorUtility.DisplayDialog(ToolDisplayName, "Please select an FBX asset or a model instance in the scene.", "OK");
                return;
            }

            if (!TryResolveModelPath(selectedObject, out var modelPath))
            {
                EditorUtility.DisplayDialog(ToolDisplayName, "Selection is not an FBX asset or model instance.", "OK");
                return;
            }

            BuildForModelPath(modelPath, true);
        }

        [MenuItem("Tools/FBX Material Auto Match/Build Materials For Selection")]
        internal static void BuildMaterialsForSelection()
        {
            var modelPaths = GetSelectedModelPaths().Distinct().ToArray();
            if (modelPaths.Length == 0)
            {
                EditorUtility.DisplayDialog(ToolDisplayName, "Please select one or more FBX assets, folders, or model instances.", "OK");
                return;
            }

            var builtCount = 0;
            foreach (var modelPath in modelPaths)
            {
                if (BuildForModelPath(modelPath, false))
                {
                    builtCount++;
                }
            }

            EditorUtility.DisplayDialog(ToolDisplayName, $"Processed {builtCount}/{modelPaths.Length} selected FBX file(s).", "OK");
        }

        [MenuItem("Tools/FBX Material Auto Match/Rebuild All Materials In Project")]
        internal static void RebuildAllMaterials()
        {
            var modelGuids = AssetDatabase.FindAssets("t:Model");
            var builtCount = 0;

            foreach (var guid in modelGuids)
            {
                var modelPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!modelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (BuildForModelPath(modelPath, false))
                {
                    builtCount++;
                }
            }

            EditorUtility.DisplayDialog(ToolDisplayName, $"Processed {builtCount} FBX file(s). Check the Console for warnings.", "OK");
        }

        private static bool BuildForModelPath(string modelPath, bool showDialogs)
        {
            var shader = Shader.Find(FBXMaterialAutoMatchConfig.ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[{ToolDisplayName}] Shader not found: {FBXMaterialAutoMatchConfig.ShaderName}");
                if (showDialogs)
                {
                    EditorUtility.DisplayDialog(ToolDisplayName, $"Shader not found: {FBXMaterialAutoMatchConfig.ShaderName}", "OK");
                }

                return false;
            }

            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[{ToolDisplayName}] Could not load ModelImporter for {modelPath}");
                return false;
            }

            var materialSlots = GetMaterialSlots(modelPath);
            if (materialSlots.Count == 0)
            {
                Debug.LogWarning($"[{ToolDisplayName}] No embedded material slots found in {modelPath}");
                return false;
            }

            var modelDirectory = Path.GetDirectoryName(modelPath)?.Replace("\\", "/") ?? "Assets";
            var modelName = Path.GetFileNameWithoutExtension(modelPath);
            var modelNameCandidates = GetModelNameCandidates(modelName);
            var textureSearchFolders = GetTextureSearchFolders(modelDirectory);
            var outputMaterialFolder = EnsureMaterialFolder(modelDirectory);

            LogVerbose($"Model: {modelName}");
            LogVerbose($"Model candidates: {string.Join(", ", modelNameCandidates)}");
            LogVerbose($"Texture folders: {string.Join(", ", textureSearchFolders)}");

            var remappedCount = 0;

            foreach (var slotMaterial in materialSlots)
            {
                var textureSet = FindTexturesForSlot(modelNameCandidates, slotMaterial.Name, textureSearchFolders);
                if (!HasAnyTexture(textureSet))
                {
                    Debug.LogWarning($"[{ToolDisplayName}] No textures found for slot '{slotMaterial.Name}' in model '{modelName}'.");
                    continue;
                }

                var material = CreateOrUpdateMaterial(outputMaterialFolder, modelName, slotMaterial.Name, shader, textureSet);
                var sourceId = new AssetImporter.SourceAssetIdentifier(typeof(Material), slotMaterial.Name);
                importer.AddRemap(sourceId, material);
                remappedCount++;
            }

            if (remappedCount == 0)
            {
                if (showDialogs)
                {
                    EditorUtility.DisplayDialog(ToolDisplayName, "No matching texture sets were found for this model.", "OK");
                }

                return false;
            }

            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();

            if (showDialogs)
            {
                EditorUtility.DisplayDialog(ToolDisplayName, $"Updated {remappedCount} material slot(s) for {modelName}.", "OK");
            }

            return true;
        }

        private static bool TryResolveModelPath(Object selectedObject, out string modelPath)
        {
            modelPath = AssetDatabase.GetAssetPath(selectedObject);
            if (modelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (selectedObject is GameObject gameObject)
            {
                var prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);
                if (!string.IsNullOrWhiteSpace(prefabPath) &&
                    prefabPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    modelPath = prefabPath;
                    return true;
                }
            }

            return false;
        }

        private static string[] GetTextureSearchFolders(string modelDirectory)
        {
            var candidateFolders = new List<string>
            {
                modelDirectory + "/" + FBXMaterialAutoMatchConfig.TextureFolderName,
                modelDirectory,
                modelDirectory + "/Textures"
            };

            var parentDirectory = GetParentAssetPath(modelDirectory);
            if (!string.IsNullOrWhiteSpace(parentDirectory))
            {
                candidateFolders.Add(parentDirectory + "/" + FBXMaterialAutoMatchConfig.TextureFolderName);
                candidateFolders.Add(parentDirectory);
                candidateFolders.Add(parentDirectory + "/Textures");
            }

            return candidateFolders
                .Where(AssetDatabase.IsValidFolder)
                .Distinct()
                .ToArray();
        }

        private static List<MaterialSlot> GetMaterialSlots(string modelPath)
        {
            var embeddedMaterials = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<Material>()
                .Select(material => material.name)
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .Select(name => new MaterialSlot { Name = name })
                .ToList();

            if (embeddedMaterials.Count > 0)
            {
                return embeddedMaterials;
            }

            var prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefabRoot == null)
            {
                return new List<MaterialSlot>();
            }

            return prefabRoot
                .GetComponentsInChildren<Renderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material != null && !string.IsNullOrWhiteSpace(material.name))
                .Select(material => material.name)
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .Select(name => new MaterialSlot { Name = name })
                .ToList();
        }

        private static string GetParentAssetPath(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return null;
            }

            var normalized = assetPath.Replace("\\", "/").TrimEnd('/');
            var lastSlashIndex = normalized.LastIndexOf('/');
            if (lastSlashIndex <= 0)
            {
                return null;
            }

            return normalized.Substring(0, lastSlashIndex);
        }

        private static string EnsureMaterialFolder(string modelDirectory)
        {
            var folderPath = modelDirectory + "/" + FBXMaterialAutoMatchConfig.DefaultMaterialsFolderName;
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return folderPath;
            }

            AssetDatabase.CreateFolder(modelDirectory, FBXMaterialAutoMatchConfig.DefaultMaterialsFolderName);
            return folderPath;
        }

        private static TextureSet FindTexturesForSlot(IReadOnlyList<string> modelNameCandidates, string slotName, string[] searchFolders)
        {
            var candidateTexturePaths = new List<string>();
            foreach (var folder in searchFolders)
            {
                candidateTexturePaths.AddRange(GetTexturePathsInFolder(folder));
            }

            candidateTexturePaths = candidateTexturePaths
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .ToList();

            LogVerbose($"Slot '{slotName}' candidate texture count: {candidateTexturePaths.Count}");

            foreach (var modelName in modelNameCandidates)
            {
                var textures = new TextureSet();
                var prefix = BuildPrefix(modelName, slotName);
                LogVerbose($"Trying prefix '{prefix}' for slot '{slotName}'");

                foreach (var path in candidateTexturePaths)
                {
                    var fileName = Path.GetFileNameWithoutExtension(path);
                    if (!IsMatch(fileName, prefix))
                    {
                        continue;
                    }

                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture == null)
                    {
                        continue;
                    }

                    LogVerbose($"Matched candidate texture '{fileName}' for slot '{slotName}'");

                    if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.AlbedoSuffixes))
                    {
                        textures.Albedo = texture;
                    }
                    else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.NormalSuffixes))
                    {
                        textures.Normal = texture;
                    }
                    else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.MetallicSmoothnessSuffixes))
                    {
                        textures.MetallicSmoothness = texture;
                    }
                    else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.EmissionSuffixes))
                    {
                        textures.Emission = texture;
                    }
                    else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.OcclusionSuffixes))
                    {
                        textures.Occlusion = texture;
                    }
                }

                if (HasAnyTexture(textures))
                {
                    return textures;
                }
            }

            var slotOnlyTextures = FindTexturesBySlotOnly(slotName, candidateTexturePaths);
            if (HasAnyTexture(slotOnlyTextures))
            {
                LogVerbose($"Fell back to slot-only texture matching for slot '{slotName}'.");
                return slotOnlyTextures;
            }

            return new TextureSet();
        }

        private static TextureSet FindTexturesBySlotOnly(string slotName, IReadOnlyList<string> candidateTexturePaths)
        {
            var textures = new TextureSet();
            var slotToken = "_" + NormalizeToken(slotName) + "_";

            foreach (var path in candidateTexturePaths)
            {
                var fileName = Path.GetFileNameWithoutExtension(path);
                var normalizedFileName = NormalizeToken(fileName);
                if (!normalizedFileName.Contains(slotToken, System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null)
                {
                    continue;
                }

                if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.AlbedoSuffixes))
                {
                    textures.Albedo = texture;
                }
                else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.NormalSuffixes))
                {
                    textures.Normal = texture;
                }
                else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.MetallicSmoothnessSuffixes))
                {
                    textures.MetallicSmoothness = texture;
                }
                else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.EmissionSuffixes))
                {
                    textures.Emission = texture;
                }
                else if (MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.OcclusionSuffixes))
                {
                    textures.Occlusion = texture;
                }
            }

            return textures;
        }

        private static IEnumerable<string> GetTexturePathsInFolder(string folder)
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (var guid in guids)
            {
                yield return AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        private static string BuildPrefix(string modelName, string slotName)
        {
            return NormalizeToken(modelName) + "_" + NormalizeToken(slotName) + "_";
        }

        private static bool IsMatch(string fileName, string normalizedPrefix)
        {
            return NormalizeToken(fileName).StartsWith(normalizedPrefix, System.StringComparison.OrdinalIgnoreCase);
        }

        internal static bool MatchesAnySuffix(string fileName, IReadOnlyList<string> suffixes)
        {
            var normalizedFileName = NormalizeToken(fileName);
            foreach (var suffix in suffixes)
            {
                if (normalizedFileName.EndsWith(NormalizeToken(suffix), System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeToken(string value)
        {
            var normalized = value.Trim();
            normalized = Regex.Replace(normalized, @"\s*_\s*", "_");
            normalized = Regex.Replace(normalized, @"\s+", "_");
            normalized = Regex.Replace(normalized, @"_+", "_");
            normalized = normalized.Trim('_');
            return normalized;
        }

        private static List<string> GetModelNameCandidates(string modelName)
        {
            var candidates = new List<string> { modelName };
            var duplicateSuffixTrimmed = Regex.Replace(modelName, @"\s+\d+$", string.Empty);
            if (!string.Equals(duplicateSuffixTrimmed, modelName, System.StringComparison.Ordinal))
            {
                candidates.Add(duplicateSuffixTrimmed);
            }

            return candidates
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool HasAnyTexture(TextureSet textureSet)
        {
            return textureSet.Albedo != null ||
                   textureSet.Normal != null ||
                   textureSet.MetallicSmoothness != null ||
                   textureSet.Emission != null ||
                   textureSet.Occlusion != null;
        }

        private static Material CreateOrUpdateMaterial(string outputFolder, string modelName, string slotName, Shader shader, TextureSet textureSet)
        {
            var materialName = slotName;
            var materialPath = $"{outputFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            if (material == null)
            {
                material = new Material(shader)
                {
                    name = materialName
                };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            SetTexture(material, "_BaseMap", textureSet.Albedo);
            SetTexture(material, "_BumpMap", textureSet.Normal);
            SetTexture(material, "_MetallicGlossMap", textureSet.MetallicSmoothness);
            SetTexture(material, "_EmissionMap", textureSet.Emission);
            SetTexture(material, "_OcclusionMap", textureSet.Occlusion);

            if (textureSet.Normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.DisableKeyword("_NORMALMAP");
            }

            if (textureSet.Emission != null)
            {
                material.EnableKeyword("_EMISSION");
            }
            else
            {
                material.DisableKeyword("_EMISSION");
            }

            if (textureSet.MetallicSmoothness != null && material.HasProperty("_SmoothnessTextureChannel"))
            {
                material.SetFloat("_SmoothnessTextureChannel", 0f);
            }

            EditorUtility.SetDirty(material);
            Debug.Log($"[{ToolDisplayName}] Updated material '{materialName}' for model '{modelName}'.");
            return material;
        }

        private static void SetTexture(Material material, string propertyName, Texture texture)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetTexture(propertyName, texture);
            }
        }

        [MenuItem("Tools/FBX Material Auto Match/Verbose Logging")]
        internal static void ToggleVerboseLogging()
        {
            VerboseLogging = !VerboseLogging;
            Debug.Log($"[{ToolDisplayName}] Verbose logging {(VerboseLogging ? "enabled" : "disabled")}.");
        }

        [MenuItem("Tools/FBX Material Auto Match/Verbose Logging", true)]
        private static bool ToggleVerboseLoggingValidate()
        {
            Menu.SetChecked("Tools/FBX Material Auto Match/Verbose Logging", VerboseLogging);
            return true;
        }

        internal static bool GetVerboseLogging()
        {
            return VerboseLogging;
        }

        private static IEnumerable<string> GetSelectedModelPaths()
        {
            foreach (var selectedObject in Selection.objects)
            {
                if (TryResolveModelPath(selectedObject, out var modelPath))
                {
                    yield return modelPath;
                    continue;
                }

                var assetPath = AssetDatabase.GetAssetPath(selectedObject);
                if (string.IsNullOrWhiteSpace(assetPath) || !AssetDatabase.IsValidFolder(assetPath))
                {
                    continue;
                }

                var folderGuids = AssetDatabase.FindAssets("t:Model", new[] { assetPath });
                foreach (var guid in folderGuids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    {
                        yield return path;
                    }
                }
            }
        }

        private static void LogVerbose(string message)
        {
            if (VerboseLogging)
            {
                Debug.Log($"[{ToolDisplayName}] {message}");
            }
        }
    }
}
