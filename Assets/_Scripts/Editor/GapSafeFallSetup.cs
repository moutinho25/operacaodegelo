using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// (13/12, a petición del usuario) Hueco entre la forma gris "PlataformaAlta (1)" y la repisa de la zona de
// reaparición (primera plataforma del Nivel 2): el nivel baja por ahí, pero con Fatal Fall Height = 5 la caída
// (≈16 unidades, comprobado en Play: "Muerte por caída: 16,4") mataba. Coloca la "Zona de caída segura"
// (SafeFallZone) cubriendo ese hueco de arriba abajo; si no existe, la crea. Solo en la escena abierta.
// Medidas en el mundo: borde derecho de la forma gris ≈ −10,8; borde izquierdo de la repisa ≈ −7,1;
// suelo de la repisa ≈ 41. La zona va de y = 12 a y = 44 para cubrir también el aterrizaje.
// Menú: Degelo → Poner caída segura en el hueco del Nivel 2
public static class GapSafeFallSetup
{
    static readonly Vector2 Center = new Vector2(-9f, 28f);
    static readonly Vector2 Size = new Vector2(4.4f, 32f);

    [MenuItem("Degelo/Poner caída segura en el hueco del Nivel 2")]
    private static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Caída segura", "Sal del modo Play primero.", "OK"); return; }

        SafeFallZone zone = null;
        foreach (SafeFallZone z in Object.FindObjectsByType<SafeFallZone>(FindObjectsInactive.Include))
            if (z.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene()) { zone = z; break; }

        GameObject go;
        if (zone == null)
        {
            go = new GameObject("Zona de caída segura");
            Undo.RegisterCreatedObjectUndo(go, "Zona de caída segura");
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            go.AddComponent<SafeFallZone>();
        }
        else
        {
            go = zone.gameObject;
            Undo.RecordObject(go.transform, "Zona de caída segura");
        }
        go.SetActive(true);
        go.transform.SetParent(null, true);
        go.transform.position = new Vector3(Center.x, Center.y, 0f);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        var box = go.GetComponent<BoxCollider2D>();
        Undo.RecordObject(box, "Tamaño");
        box.isTrigger = true;
        box.offset = Vector2.zero;
        box.size = Size;

        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
        Selection.activeGameObject = go;
        EditorUtility.DisplayDialog("Caída segura",
            "\"Zona de caída segura\" cubre el hueco entre la forma gris y la repisa (rectángulo verde). Caer por ahí ya no mata.\n\nEscena guardada.", "OK");
    }
}
