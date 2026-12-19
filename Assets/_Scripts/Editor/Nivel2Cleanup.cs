using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Limpia del Nivel 2 lo que quedó del Nivel 1 al separar las escenas (16/12, a petición del usuario):
// las cuevas del fondo (Fondo1), las piezas de arriba, sus hitboxes y los pingüinos y muros que están por encima de la entrada.
// Se quedan las piezas 12 y 9 (techo y pared de la zona de reaparición), la 6 repetida de la izquierda y todo lo de abajo.
// El Nivel 1 no se toca (es otra escena). Enseña la lista antes de borrar; Ctrl+Z lo deshace.
// Al terminar vuelve a montar los fondos, para que se ajusten al nivel ya limpio.
// Menú: Degelo → Limpiar restos del Nivel 1 en el Nivel 2
public static class Nivel2Cleanup
{
    const string ScenePath = "Assets/_Scenes/Nivel2.unity";
    const string ArtRoot = "Arte Escenario 3";
    // Por encima de esta altura todo es del Nivel 1
    const float Level1MinY = 52f;

    static readonly string[] Pieces = { "1_0", "2_0", "3_0", "4_0", "5_0", "6_0", "7_1", "8_0", "11_0", "Hitboxes" };

    [MenuItem("Degelo/Limpiar restos del Nivel 1 en el Nivel 2")]
    private static void Clean()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Nivel 2", "Sal del modo Play primero.", "OK"); return; }
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        var targets = new List<GameObject>();
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            bool isCave = t.parent == null && t.name == "Fondo1";
            bool isPiece = t.parent != null && t.parent.parent == null && t.parent.name == ArtRoot && Pieces.Contains(t.name);
            if (isCave || isPiece || IsLooseAbove(t)) targets.Add(t.gameObject);
        }

        if (targets.Count > 0)
        {
            string list = string.Join("\n", targets.Select(g => "• " + (g.transform.parent != null ? g.transform.parent.name + " / " : "") + g.name));
            if (!EditorUtility.DisplayDialog("Limpiar el Nivel 2",
                    $"Se van a borrar del Nivel 2 estos {targets.Count} objetos del Nivel 1:\n\n{list}\n\nEl Nivel 1 no se toca.", "Borrar", "Cancelar")) return;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Limpiar restos del Nivel 1");
            foreach (GameObject g in targets) if (g != null) Undo.DestroyObjectImmediate(g);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        Nivel2Backgrounds.Setup();
    }

    // Pingüinos y muros sueltos que están enteros por encima de la entrada
    private static bool IsLooseAbove(Transform t)
    {
        if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) return false;
        if (!t.name.StartsWith("Pinguim") && !t.name.StartsWith("pared")) return false;
        float bottom = t.position.y;
        SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null) bottom = Mathf.Min(bottom, sr.bounds.min.y);
        // Con el objeto apagado el collider no da su tamaño; basta con el dibujo
        Collider2D col = t.GetComponentInChildren<Collider2D>();
        if (col != null && col.isActiveAndEnabled) bottom = Mathf.Min(bottom, col.bounds.min.y);
        return bottom > Level1MinY;
    }
}