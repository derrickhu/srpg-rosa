using UnityEditor;

namespace Wujin.EditorTools
{
    /// <summary>Resources/Art 与 Resources/Audio 自动导入设置（微信小游戏 ASTC 4x4 无损锐利画质）。</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 10;

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.ambisonic = false;
            var def = ai.defaultSampleSettings;
            def.loadType = assetPath.Contains("/bgm/")
                ? UnityEngine.AudioClipLoadType.Streaming
                : UnityEngine.AudioClipLoadType.DecompressOnLoad;
            def.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
            def.quality = 0.80f;
            ai.defaultSampleSettings = def;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = UnityEngine.SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);

            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            if (w > 0) ti.spritePixelsPerUnit = System.Math.Max(w, h);

            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WeixinMiniGame",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_4x4,
                textureCompression = TextureImporterCompression.CompressedHQ,
                compressionQuality = 100
            });
        }
    }
}
