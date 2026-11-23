using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wujin.EditorTools
{
    /// <summary>Resources/Art 与 Resources/Audio 自动导入设置（Tuanjie 1.11.1 · 微信小游戏 ASTC 4x4 无损锐利画质 + 9宫格自动切边）。</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 16;

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.ambisonic = false;
            var def = ai.defaultSampleSettings;
            def.loadType = assetPath.Contains("/bgm/")
                ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            def.compressionFormat = AudioCompressionFormat.Vorbis;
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
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;

            string stem = Path.GetFileNameWithoutExtension(assetPath);
            Vector4 border = GetNineSliceBorder(stem);

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = border;
            ti.SetTextureSettings(s);

            if (border != Vector4.zero)
            {
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = border;
            }
            else
            {
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (w > 0) ti.spritePixelsPerUnit = System.Math.Max(w, h);
            }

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

        public static Vector4 GetNineSliceBorder(string stem)
        {
            if (string.IsNullOrEmpty(stem)) return Vector4.zero;
            if (stem == "ui_panel_wood") return new Vector4(56, 56, 56, 56);
            if (stem == "ui_9s_parchment") return new Vector4(34, 38, 34, 34);
            if (stem == "ui_9s_modal_shell") return new Vector4(30, 32, 30, 30);
            if (stem == "ui_9s_header_blue") return new Vector4(38, 22, 38, 22);
            if (stem == "ui_9s_subrow") return new Vector4(18, 18, 18, 18);
            if (stem == "ui_9s_task_card") return new Vector4(22, 24, 22, 22);
            if (stem == "ui_9s_sec_gold" || stem == "ui_9s_sec_lavender") return new Vector4(18, 18, 18, 18);
            if (stem == "ui_9s_tray_stone") return new Vector4(36, 36, 36, 36);
            if (stem == "ui_9s_metal_bar") return new Vector4(26, 10, 26, 10);
            if (stem == "ui_9s_dark_pill") return new Vector4(28, 16, 28, 16);
            if (stem == "ui_9s_guide_blue") return new Vector4(28, 24, 28, 24);
            if (stem == "ui_9s_merch_card") return new Vector4(28, 66, 28, 28);
            if (stem == "ui_9s_board_frame") return new Vector4(44, 44, 44, 44);
            if (stem.StartsWith("ui_tile_")) return new Vector4(16, 16, 16, 16);
            if (stem.StartsWith("ui_9s_tab_")) return new Vector4(26, 18, 26, 18);
            if (stem.StartsWith("ui_9s_btn_")) return new Vector4(36, 18, 24, 20);
            return Vector4.zero;
        }
    }
}
