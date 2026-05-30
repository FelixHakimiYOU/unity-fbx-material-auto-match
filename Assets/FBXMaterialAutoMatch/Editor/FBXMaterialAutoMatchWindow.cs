using UnityEditor;
using UnityEngine;

namespace FBXMaterialAutoMatch
{
    internal sealed class FBXMaterialAutoMatchWindow : EditorWindow
    {
        private Vector2 _scrollPosition;
        private bool _showEnglishGuide = true;
        private bool _showChineseGuide = true;

        [MenuItem("Tools/FBX Material Auto Match/Window")]
        private static void OpenWindow()
        {
            var window = GetWindow<FBXMaterialAutoMatchWindow>(FBXMaterialAutoMatchImporter.ToolDisplayName);
            window.minSize = new Vector2(500f, 620f);
            window.Show();
        }

        private void OnGUI()
        {
            var titleStyle = BuildTitleStyle();
            var subtitleStyle = BuildSubtitleStyle();
            var cardStyle = BuildCardStyle();
            var sectionTitleStyle = BuildSectionTitleStyle();
            var richLabelStyle = BuildRichLabelStyle();
            var codeStyle = BuildCodeStyle();
            var footerStyle = BuildFooterStyle();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            EditorGUILayout.Space(12f);
            DrawHero(titleStyle, subtitleStyle, footerStyle);
            EditorGUILayout.Space(12f);

            DrawCard(cardStyle, () => DrawSelectionSection(sectionTitleStyle));
            DrawCard(cardStyle, () => DrawBatchSection(sectionTitleStyle));
            DrawCard(cardStyle, () => DrawSettingsSection(sectionTitleStyle, richLabelStyle));
            DrawCard(cardStyle, () => DrawNamingSection(sectionTitleStyle, richLabelStyle));
            DrawCard(cardStyle, () => DrawUsageSection(sectionTitleStyle, richLabelStyle, codeStyle));

            EditorGUILayout.Space(12f);
            EditorGUILayout.EndScrollView();
        }

        private void DrawHero(GUIStyle titleStyle, GUIStyle subtitleStyle, GUIStyle footerStyle)
        {
            var bannerRect = EditorGUILayout.GetControlRect(false, 116f);
            EditorGUI.DrawRect(bannerRect, new Color(0.15f, 0.18f, 0.22f, 1f));

            var accentRect = new Rect(bannerRect.x, bannerRect.y, 8f, bannerRect.height);
            EditorGUI.DrawRect(accentRect, new Color(0.78f, 0.53f, 0.20f, 1f));

            GUILayout.BeginArea(new Rect(bannerRect.x + 18f, bannerRect.y + 14f, bannerRect.width - 28f, bannerRect.height - 20f));
            GUILayout.Label(FBXMaterialAutoMatchImporter.ToolDisplayName, titleStyle);
            GUILayout.Label(FBXMaterialAutoMatchConfig.Version, footerStyle);
            GUILayout.Label("Build or update Unity materials by matching FBX material slots to textures already imported in the project.", subtitleStyle);
            GUILayout.Space(8f);
            GUILayout.Label("Author: Felix.YOU", footerStyle);
            GUILayout.Label("From: Adelaide University", footerStyle);
            GUILayout.EndArea();
        }

        private void DrawSelectionSection(GUIStyle sectionTitleStyle)
        {
            GUILayout.Label("Selection", sectionTitleStyle);

            var activeObject = Selection.activeObject;
            EditorGUILayout.LabelField("Active Selection", activeObject != null ? activeObject.name : "None");
            EditorGUILayout.Space(6f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Build Selected Model", GUILayout.Height(34f)))
                {
                    FBXMaterialAutoMatchImporter.BuildMaterialsForSelectedModel();
                }

                if (GUILayout.Button("Build Selection", GUILayout.Height(34f)))
                {
                    FBXMaterialAutoMatchImporter.BuildMaterialsForSelection();
                }
            }
        }

        private void DrawBatchSection(GUIStyle sectionTitleStyle)
        {
            GUILayout.Label("Batch", sectionTitleStyle);
            EditorGUILayout.LabelField("Process every FBX in the project using the current matching rules.");
            EditorGUILayout.Space(6f);

            if (GUILayout.Button("Rebuild All Materials In Project", GUILayout.Height(34f)))
            {
                FBXMaterialAutoMatchImporter.RebuildAllMaterials();
            }
        }

        private void DrawSettingsSection(GUIStyle sectionTitleStyle, GUIStyle richLabelStyle)
        {
            GUILayout.Label("Debug", sectionTitleStyle);

            var verbose = FBXMaterialAutoMatchImporter.GetVerboseLogging();
            EditorGUI.BeginChangeCheck();
            var newVerbose = EditorGUILayout.ToggleLeft("Verbose Logging", verbose);
            if (EditorGUI.EndChangeCheck() && newVerbose != verbose)
            {
                FBXMaterialAutoMatchImporter.ToggleVerboseLogging();
            }

            EditorGUILayout.Space(6f);
            GUILayout.Label($"<b>Shader</b>: {FBXMaterialAutoMatchConfig.ShaderName}", richLabelStyle);
            GUILayout.Label($"<b>Texture Folder Hint</b>: {FBXMaterialAutoMatchConfig.TextureFolderName}", richLabelStyle);
            GUILayout.Label($"<b>Material Folder Name</b>: {FBXMaterialAutoMatchConfig.DefaultMaterialsFolderName}", richLabelStyle);
        }

        private void DrawNamingSection(GUIStyle sectionTitleStyle, GUIStyle richLabelStyle)
        {
            GUILayout.Label("Supported Suffixes", sectionTitleStyle);
            DrawSuffixGroup("Albedo", FBXMaterialAutoMatchConfig.AlbedoSuffixes, richLabelStyle);
            DrawSuffixGroup("Normal", FBXMaterialAutoMatchConfig.NormalSuffixes, richLabelStyle);
            DrawSuffixGroup("Metallic / Mask", FBXMaterialAutoMatchConfig.MetallicSmoothnessSuffixes, richLabelStyle);
            DrawSuffixGroup("Emission", FBXMaterialAutoMatchConfig.EmissionSuffixes, richLabelStyle);
            DrawSuffixGroup("AO / Occlusion", FBXMaterialAutoMatchConfig.OcclusionSuffixes, richLabelStyle);
        }

        private void DrawUsageSection(GUIStyle sectionTitleStyle, GUIStyle richLabelStyle, GUIStyle codeStyle)
        {
            GUILayout.Label("Usage Guide / 使用说明", sectionTitleStyle);

            _showEnglishGuide = EditorGUILayout.Foldout(_showEnglishGuide, "English Guide", true);
            if (_showEnglishGuide)
            {
                EditorGUILayout.Space(4f);
                DrawGuideBlock(
                    new[]
                    {
                        "1. Import your FBX model into the Unity project.",
                        "2. Keep textures near the FBX, ideally inside a folder named TEX or Textures.",
                        "3. Select one FBX, multiple FBXs, or a folder in the Project window.",
                        "4. Click Build Selected Model or Build Selection.",
                        "5. If matching fails, enable Verbose Logging and review the Console output."
                    },
                    "AssetFolder/\n  Model.fbx\n  Materials/\n  TEX/\n    Model_SLOT_AlbedoTransparency.png\n    Model_SLOT_Normal.png\n    Model_SLOT_MetallicSmoothness.png",
                    richLabelStyle,
                    codeStyle,
                    "Recommended Folder Layout");
            }

            EditorGUILayout.Space(8f);
            _showChineseGuide = EditorGUILayout.Foldout(_showChineseGuide, "中文说明", true);
            if (_showChineseGuide)
            {
                EditorGUILayout.Space(4f);
                DrawGuideBlock(
                    new[]
                    {
                        "1. 先把你的 FBX 模型导入到 Unity 项目中。",
                        "2. 贴图尽量放在 FBX 附近，推荐放在名为 TEX 或 Textures 的文件夹中。",
                        "3. 在 Project 窗口中选中单个 FBX、多个 FBX，或者整个文件夹。",
                        "4. 点击 Build Selected Model 或 Build Selection 执行自动匹配。",
                        "5. 如果匹配失败，开启 Verbose Logging，再查看 Console 输出。"
                    },
                    "AssetFolder/\n  Model.fbx\n  Materials/\n  TEX/\n    Model_材质槽_AlbedoTransparency.png\n    Model_材质槽_Normal.png\n    Model_材质槽_MetallicSmoothness.png",
                    richLabelStyle,
                    codeStyle,
                    "推荐文件夹结构");
            }
        }

        private static void DrawGuideBlock(string[] lines, string example, GUIStyle richLabelStyle, GUIStyle codeStyle, string exampleTitle)
        {
            foreach (var line in lines)
            {
                GUILayout.Label(line, richLabelStyle);
            }

            EditorGUILayout.Space(6f);
            GUILayout.Label($"<b>{exampleTitle}</b>", richLabelStyle);
            EditorGUILayout.SelectableLabel(example, codeStyle, GUILayout.MinHeight(98f));
        }

        private static void DrawSuffixGroup(string label, string[] suffixes, GUIStyle richLabelStyle)
        {
            GUILayout.Label($"<b>{label}</b>: {string.Join(", ", suffixes)}", richLabelStyle);
            EditorGUILayout.Space(2f);
        }

        private static void DrawCard(GUIStyle cardStyle, System.Action drawContent)
        {
            using (new EditorGUILayout.VerticalScope(cardStyle))
            {
                drawContent.Invoke();
            }

            EditorGUILayout.Space(10f);
        }

        private static GUIStyle BuildTitleStyle()
        {
            return new GUIStyle(EditorStyles.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        private static GUIStyle BuildSubtitleStyle()
        {
            return new GUIStyle(EditorStyles.wordWrappedLabel)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.88f, 0.90f, 0.93f, 1f) }
            };
        }

        private static GUIStyle BuildFooterStyle()
        {
            return new GUIStyle(EditorStyles.label)
            {
                fontSize = 11,
                normal = { textColor = new Color(0.93f, 0.78f, 0.47f, 1f) }
            };
        }

        private static GUIStyle BuildCardStyle()
        {
            return new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 12, 12),
                margin = new RectOffset(8, 8, 0, 0)
            };
        }

        private static GUIStyle BuildSectionTitleStyle()
        {
            return new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12
            };
        }

        private static GUIStyle BuildRichLabelStyle()
        {
            return new GUIStyle(EditorStyles.wordWrappedLabel)
            {
                richText = true
            };
        }

        private static GUIStyle BuildCodeStyle()
        {
            return new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = false,
                richText = false
            };
        }
    }
}
