using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Crea una "Zona de caída segura" (SafeFallZone) en el centro de la vista Scene, para colocarla en un hueco por el
// que el jugador tiene que poder caer sin morir (13/12, a petición del usuario). Se ve como un rectángulo verde
// en la escena; se mueve y se estira con la herramienta Rect (T) o cambiando Size en el BoxCollider2D.
// Menú: Degelo → Crear zona de caída segura
public static class SafeFallZoneSetup
{
    [MenuItem("Degelo/Crear zona de caída segura")]
    private static void Create()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Caída segura", "Sal del modo Play primero.", "OK"); return; }

        Vector3 pos = Vector3.zero;
        if (SceneView.lastActiveSceneView != null) pos = SceneView.lastActiveSceneView.pivot;
        pos.z = 0f;

        var go = new GameObject("Zona de caída segura");
        Undo.RegisterCreatedObjectUndo(go, "Zona de caída segura");
        go.transform.position = pos;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3f, 10f);
        go.AddComponent<SafeFallZone>();

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Caída segura",
            "He creado \"Zona de caída segura\" en el centro de la vista Scene (rectángulo verde).\n\n" +
            "Muévela al hueco y estírala (herramienta Rect, tecla T) para que cubra toda la caída, " +
            "desde arriba hasta casi el suelo donde aterrizas.\n\nGuarda la escena con Ctrl+S.", "OK");
    }
}
