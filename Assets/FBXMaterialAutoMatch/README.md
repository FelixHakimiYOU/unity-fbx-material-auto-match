# FBX Material Auto Match

Version: V1.0

Auto-match Unity materials for imported FBX assets by reading model material slots and searching nearby textures.

通过读取 FBX 的材质槽并搜索附近贴图，自动为 Unity 中导入的 FBX 匹配和更新材质。

Author: Felix.YOU  
From: Adelaide University

## What It Does

- Reads material slot names from an FBX
- Searches nearby `TEX`, current, parent, and `Textures` folders
- Matches common texture suffixes such as:
  - `AlbedoTransparency`, `BaseColor`, `Albedo`, `Diffuse`
  - `Normal`, `NormalOpenGL`, `NormalDX`
  - `MetallicSmoothness`, `MaskMap`, `Metallic`, `ORM`
  - `Emission`, `Emissive`
  - `AO`, `Occlusion`
- Creates or updates Unity materials
- Remaps materials back onto the FBX importer

## Unity Menu

- `Tools/FBX Material Auto Match/Window`
- `Tools/FBX Material Auto Match/Build Materials For Selected Model`
- `Tools/FBX Material Auto Match/Build Materials For Selection`
- `Tools/FBX Material Auto Match/Rebuild All Materials In Project`
- `Tools/FBX Material Auto Match/Verbose Logging`

## Usage Guide

1. Import your FBX model into the Unity project.
2. Place textures near the FBX, preferably in a `TEX` or `Textures` folder.
3. Recommended folder layout:

```text
AssetFolder/
  Model.fbx
  Materials/
  TEX/
    Model_SLOT_AlbedoTransparency.png
    Model_SLOT_Normal.png
    Model_SLOT_MetallicSmoothness.png
```

4. Select one FBX, multiple FBXs, or a folder in Unity.
5. Open `Tools/FBX Material Auto Match/Window`.
6. Click `Build Materials For Selected Model` or `Build Materials For Selection`.
7. If matching fails, enable `Verbose Logging` and review the Console.

## 使用说明

1. 把你的 FBX 模型导入到 Unity 项目中。
2. 把贴图放在 FBX 附近，推荐放在 `TEX` 或 `Textures` 文件夹里。
3. 推荐目录结构：

```text
AssetFolder/
  Model.fbx
  Materials/
  TEX/
    Model_材质槽_AlbedoTransparency.png
    Model_材质槽_Normal.png
    Model_材质槽_MetallicSmoothness.png
```

4. 在 Unity 里选中单个 FBX、多个 FBX，或者整个文件夹。
5. 打开 `Tools/FBX Material Auto Match/Window`。
6. 点击 `Build Materials For Selected Model` 或 `Build Materials For Selection`。
7. 如果匹配失败，开启 `Verbose Logging`，然后查看 Console 日志。

## Supported Matching Behavior

1. Strict match:  
   `model name + material slot name + texture suffix`

2. Fallback match:  
   `material slot name + texture suffix`

This helps with copied FBX files, renamed FBX files, and assets where the texture prefix does not exactly match the final imported FBX filename.

## Typical Folder Layout

```text
AssetFolder/
  Model.fbx
  Materials/
  TEX/
    Model_SLOT_AlbedoTransparency.png
    Model_SLOT_Normal.png
    Model_SLOT_MetallicSmoothness.png
```

The tool can also find textures in the parent folder when the FBX is inside a subfolder like `New fbx/`.

## Common Failure Reasons

- The FBX has no readable material slots
- The texture suffix naming is outside the supported suffix list
- Textures are imported into a folder outside the local search range
- Material slot names and texture names differ too much to normalize automatically
