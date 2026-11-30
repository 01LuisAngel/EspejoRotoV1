using UnityEditor;
using UnityEngine;

namespace EspejoRoto.EditorTools
{
    /// <summary>Importa los PNG de Assets/Sprites como Sprites nítidos y sin mipmaps.</summary>
    public class SpriteImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Sprites/")) Configure((TextureImporter)assetImporter);
        }

        /// <returns>true si hubo que cambiar la configuración.</returns>
        public static bool Configure(TextureImporter importer)
        {
            bool isModelTexture = System.IO.Path.GetFileName(importer.assetPath).StartsWith("tex_");
            TextureImporterType type = isModelTexture ? TextureImporterType.Default : TextureImporterType.Sprite;
            bool upToDate = importer.textureType == type
                            && importer.maxTextureSize == 4096
                            && importer.textureCompression == TextureImporterCompression.Uncompressed
                            && (isModelTexture || importer.spriteImportMode == SpriteImportMode.Single);
            if (upToDate) return false;

            importer.textureType = type;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = isModelTexture;
            if (isModelTexture) return true;

            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            return true;
        }
    }
}
