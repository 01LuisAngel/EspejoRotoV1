#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Crea automáticamente Assets/Scenes/Main.unity la primera vez que se abre el proyecto.
[InitializeOnLoad]
public static class EspejoRotoSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static EspejoRotoSetup() { EditorApplication.delayCall += Auto; }

    static void Auto()
    {
        if (EditorApplication.isPlayingOrWillEnterPlayMode) return;
        if (!System.IO.File.Exists(ScenePath)) Create();
    }

    [MenuItem("Espejo Roto/Crear escena principal")]
    static void Create()
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("EspejoGame").AddComponent<EspejoRoto.EspejoGame>();
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(sc, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.Refresh();
        Debug.Log("Escena creada en " + ScenePath + ". Presiona Play.");
    }
}
#endif
