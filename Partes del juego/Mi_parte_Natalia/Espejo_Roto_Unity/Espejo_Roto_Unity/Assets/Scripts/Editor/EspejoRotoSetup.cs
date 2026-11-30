#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EspejoRoto.Editor
{
    /// Al abrir el proyecto por primera vez crea Assets/Scenes/Main.unity con el juego listo para pulsar Play.
    [InitializeOnLoad]
    public static class EspejoRotoSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static EspejoRotoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying) return;
                if (!File.Exists(ScenePath)) CreateScene();
            };
        }

        [MenuItem("Espejo Roto/Crear / reparar escena Main")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cam = new GameObject("Main Camera"); cam.tag = "MainCamera";
            Camera c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.orthographic = true;
            cam.AddComponent<AudioListener>();

            new GameObject("EspejoRoto").AddComponent<EspejoRotoGame>();

            EditorSceneManager.SaveScene(sc, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "Espejo Roto";
            PlayerSettings.companyName = "Espejo Roto";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            AssetDatabase.SaveAssets();
            Debug.Log("Espejo Roto: escena creada en " + ScenePath + ". Pulsa Play.");
        }
    }

    /// Importa el arte sin mipmaps ni escalado NPOT para que la UI se vea nítida.
    public class EspejoRotoTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Art/")) return;
            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
        }
    }
}
#endif
