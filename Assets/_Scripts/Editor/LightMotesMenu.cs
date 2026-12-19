using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pone en la escena el objeto de las luces mosquita para poder ajustarlo en el Inspector (sin él, el Nivel 1 usa los valores de fábrica)
public static class LightMotesMenu
{
    [MenuItem("Degelo/Poner luces mosquita en el nivel")]
    private static void AddBackground() => Add<LightMotes>("Luces mosquita");

    [MenuItem("Degelo/Poner mosquitas del jugador en el nivel")]
    private static void AddPlayer() => Add<PlayerFireflies>("Mosquitas del jugador");

    [MenuItem("Degelo/Poner viñeta en el nivel")]
    private static void AddVignette() => Add<ScreenVignette>("Viñeta");

    [MenuItem("Degelo/Poner efectos de profundidad en el nivel")]
    private static void AddDepth() => Add<DepthEffects>("Efectos de profundidad");

    [MenuItem("Degelo/Poner degradado en las paredes negras")]
    private static void AddWallFade() => Add<WallFade>("Degradado de paredes");

    private static void Add<T>(string objectName) where T : MonoBehaviour
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Luces", "Sal del modo Play primero.", "OK"); return; }
        T motes = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (motes == null)
        {
            motes = new GameObject(objectName).AddComponent<T>();
            Undo.RegisterCreatedObjectUndo(motes.gameObject, objectName);
            EditorSceneManager.MarkSceneDirty(motes.gameObject.scene);
        }
        Selection.activeGameObject = motes.gameObject;
    }
}