using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Las piezas del Nivel 1 (Assets/_Sprites/NIVEL 1) se importaron con la escala por defecto de Unity
// (100 píxeles por unidad), pero los escenarios usan 180 (1080 px = una pantalla de alto con cameraSize 3).
// Por eso el nivel salía 1,8 veces más grande y la cámara parecía muy cerca.
// Este menú encoge el objeto que contiene las piezas (con sus colliders dentro) en vez de cambiar la
// importación, así todo lo ya colocado y ajustado sigue encajado. El jugador se mueve con el nivel.
// Menú: Degelo → Corregir escala del Nivel 1
public static class LevelScaleFix
{
    const string RootName = "Arte Escenario 3";   // objeto que contiene las piezas del Nivel 1
    const float ImportedPixelsPerUnit = 100f;     // escala con la que se importaron
    const float ScenarioPixelsPerUnit = 180f;     // escala de los escenarios del juego

    [MenuItem("Degelo/Corregir escala del Nivel 1")]
    private static void Fix()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Escala del Nivel 1", "Sal del modo Play primero.", "OK");
            return;
        }

        GameObject root = GameObject.Find(RootName);
        if (root == null)
        {
            EditorUtility.DisplayDialog("Escala del Nivel 1", $"No se encuentra \"{RootName}\" en la escena abierta.", "OK");
            return;
        }

        // Para no encogerlo dos veces
        if (Mathf.Abs(root.transform.localScale.x - 1f) > 0.01f)
        {
            EditorUtility.DisplayDialog("Escala del Nivel 1",
                $"\"{RootName}\" ya tiene Scale {root.transform.localScale.x:0.###}: parece que ya está corregido. No se ha cambiado nada.", "OK");
            return;
        }

        float k = ImportedPixelsPerUnit / ScenarioPixelsPerUnit;
        Vector3 center = root.transform.position;

        Undo.RecordObject(root.transform, "Corregir escala del Nivel 1");
        root.transform.localScale = new Vector3(k, k, 1f);

        // El jugador se mueve con el nivel (mismo punto del dibujo que antes)
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player != null)
        {
            Undo.RecordObject(player.transform, "Corregir escala del Nivel 1");
            Vector3 p = player.transform.position;
            player.transform.position = new Vector3(center.x + (p.x - center.x) * k, center.y + (p.y - center.y) * k, p.z);
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Escala del Nivel 1",
            $"Hecho: \"{RootName}\" tiene ahora Scale {k:0.###}.\n\n" +
            "Ahora usa Degelo → Montar sprites del pingüino para devolver el dibujo del pingüino a su tamaño y a su hitbox.\n\n" +
            $"Piezas nuevas: arrástralas DENTRO de \"{RootName}\" y saldrán ya a la escala correcta.\n\n" +
            "Guarda la escena con Ctrl+S.", "OK");
    }
}
