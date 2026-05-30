# FBX Material Auto Match

Version: V1.0

`FBX Material Auto Match` is a Unity Editor tool for automatically matching FBX material slots with imported textures and updating Unity materials in one click.

`FBX Material Auto Match` 是一个 Unity 编辑器工具，用来自动匹配 FBX 的材质槽和已导入贴图，并一键更新 Unity 材质。

Author: Felix.YOU  
From: Adelaide University

## Features

- Auto-detects material slots from imported FBX assets
- Searches nearby `TEX`, current, parent, and `Textures` folders
- Supports both strict matching and fallback slot-only matching
- Creates or updates Unity materials automatically
- Remaps materials back onto the FBX importer
- Includes a visual editor window with English and Chinese usage instructions

## Supported Texture Suffixes

- Albedo: `AlbedoTransparency`, `BaseColor`, `BaseMap`, `Albedo`, `Diffuse`
- Normal: `Normal`, `NormalOpenGL`, `NormalDX`
- Metallic / Mask: `MetallicSmoothness`, `MaskMap`, `Metallic`, `ORM`
- Emission: `Emission`, `Emissive`
- AO / Occlusion: `ao_)`, `ao_)_xiugai`, `AO`, `Occlusion`

## Folder Layout

```text
Assets/
  FBXMaterialAutoMatch/
    Editor/
      FBXMaterialAutoMatchConfig.cs
      FBXMaterialAutoMatchImporter.cs
      FBXMaterialAutoMatchTexturePostprocessor.cs
      FBXMaterialAutoMatchWindow.cs
```

Typical asset layout:

```text
AssetFolder/
  Model.fbx
  Materials/
  TEX/
    Model_SLOT_AlbedoTransparency.png
    Model_SLOT_Normal.png
    Model_SLOT_MetallicSmoothness.png
```

## Installation

1. Copy the `Assets/FBXMaterialAutoMatch` folder into your Unity project.
2. Open Unity and wait for scripts to compile.
3. Open `Tools/FBX Material Auto Match/Window`.

## Usage

1. Import your FBX model into Unity.
2. Put textures near the FBX, preferably inside `TEX` or `Textures`.
3. Select one FBX, multiple FBXs, or a folder in the Project window.
4. Use:
   - `Build Selected Model`
   - `Build Selection`
   - `Rebuild All Materials In Project`
5. Enable `Verbose Logging` if matching needs debugging.

## 使用说明

1. 把 `Assets/FBXMaterialAutoMatch` 整个文件夹复制到 Unity 项目中。
2. 等待 Unity 编译完成。
3. 打开 `Tools/FBX Material Auto Match/Window`。
4. 导入你的 FBX，并把贴图尽量放在模型附近，推荐使用 `TEX` 或 `Textures` 文件夹。
5. 在 Project 窗口中选中单个 FBX、多个 FBX，或者整个文件夹。
6. 使用以下按钮：
   - `Build Selected Model`
   - `Build Selection`
   - `Rebuild All Materials In Project`
7. 如果匹配失败，开启 `Verbose Logging` 查看 Console 详细日志。

## Notes

- Best tested in Unity 6 with URP
- Works with copied or renamed FBX files through fallback matching
- Can handle cases where texture prefixes do not exactly match the final FBX name

## License

MIT License
