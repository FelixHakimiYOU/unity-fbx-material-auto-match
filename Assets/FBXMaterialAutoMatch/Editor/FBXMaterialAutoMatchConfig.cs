namespace FBXMaterialAutoMatch
{
    internal static class FBXMaterialAutoMatchConfig
    {
        public const string Version = "V1.0";
        public const string ShaderName = "Universal Render Pipeline/Lit";
        public const string DefaultMaterialsFolderName = "Materials";
        public const string TextureFolderName = "TEX";
        public const string VerboseLoggingEditorPrefKey = "FBXMaterialAutoMatch.VerboseLogging";

        public static readonly string[] AlbedoSuffixes =
        {
            "AlbedoTransparency",
            "BaseColor",
            "BaseMap",
            "Albedo",
            "Diffuse"
        };

        public static readonly string[] NormalSuffixes =
        {
            "Normal",
            "NormalOpenGL",
            "NormalDX"
        };

        public static readonly string[] MetallicSmoothnessSuffixes =
        {
            "MetallicSmoothness",
            "MaskMap",
            "Metallic",
            "ORM"
        };

        public static readonly string[] EmissionSuffixes =
        {
            "Emission",
            "Emissive"
        };

        public static readonly string[] OcclusionSuffixes =
        {
            "ao_)",
            "ao_)_xiugai",
            "AO",
            "Occlusion"
        };
    }
}
