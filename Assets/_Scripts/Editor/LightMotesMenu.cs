using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pone en la escena el objeto de las luces mosquita para poder ajustarlo en el Inspector (sin él, el Nivel 1 usa los valores de fábrica)
public static class LightMotesMenu
{
    [MenuItem("Degelo/Poner luces mosquita en el nivel")]
    private static void Add()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Luces", "Sal del modo Play primero.", "OK"); return; }
        LightMotes motes = Object.FindAnyObjectByType<LightMotes>(FindObjectsInactive.Include);
        if (motes == null)
        {
            motes = new GameObject("Luces mosquita").AddComponent<LightMotes>();
            Undo.RegisterCreatedObjectUndo(motes.gameObject, "Luces mosquita");
            EditorSceneManager.MarkSceneDirty(motes.gameObject.scene);
        }
        Selection.activeGameObject = motes.gameObject;
    }
}