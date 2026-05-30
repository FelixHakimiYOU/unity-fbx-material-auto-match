using System.IO;
using UnityEditor;

namespace FBXMaterialAutoMatch
{
    internal sealed class FBXMaterialAutoMatchTexturePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            var fileName = Path.GetFileNameWithoutExtension(assetPath);

            if (FBXMaterialAutoMatchImporter.MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.NormalSuffixes))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                return;
            }

            if (FBXMaterialAutoMatchImporter.MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.MetallicSmoothnessSuffixes) ||
                FBXMaterialAutoMatchImporter.MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.OcclusionSuffixes))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                return;
            }

            if (FBXMaterialAutoMatchImporter.MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.AlbedoSuffixes) ||
                FBXMaterialAutoMatchImporter.MatchesAnySuffix(fileName, FBXMaterialAutoMatchConfig.EmissionSuffixes))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}
