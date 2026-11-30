using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EspejoRoto.EditorTools
{
    // Evita que Unity reescale las imágenes a potencias de 2 al importarlas.
    public class TextureSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
        }
    }

    public static class Setup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [InitializeOnLoadMethod]
        static void AutoCreateScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || File.Exists(ScenePath)) return;
                CreateScene();
            };
        }

        [MenuItem("Espejo Roto/Crear escena Main y configurar Build")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.Refresh();
            Debug.Log("Espejo Roto: escena creada en " + ScenePath + ". Pulsa Play.");
        }

        [MenuItem("Espejo Roto/Reimportar imágenes")]
        public static void Reimport()
        {
            AssetDatabase.ImportAsset("Assets/Resources", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
