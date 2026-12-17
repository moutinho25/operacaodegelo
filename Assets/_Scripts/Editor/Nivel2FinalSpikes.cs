using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pinchos de roca del final del Nivel 2 (17/12): los de las paredes, las columnas y el techo no tenían hitbox.
// Menú: Degelo → Poner pinchos del final del Nivel 2. Cada zona (trigger + SpikeHazard) va dentro de la pieza que lleva
// el dibujo, en un hijo "Pinchos del final", y llega hasta la pared sólida. No toca nada más; repetirlo las rehace.
public static class Nivel2FinalSpikes
{
    const string ScenePath = "Assets/_Scenes/Nivel2.unity";
    const string GroupName = "Pinchos del final";

    private class Shape
    {
        public readonly string piece, name; public readonly float[] xy;
        public Shape(string p, string n, float[] v) { piece = p; name = n; xy = v; }
    }

    // Puntos (x, y) en unidades locales de cada pieza
    private static readonly Shape[] Shapes =
    {
        new Shape("N2_8_izq", "Pared izquierda (arriba)", new float[] { 2.93f, 13.68f, 5.41f, 13.77f, 6.13f, 12.51f, 5.41f, 11.7f, 2.93f, 11.61f }),
        new Shape("N2_8_izq", "Pared izquierda (abajo)", new float[] { 2.93f, -2.52f, 5.59f, -2.43f, 6.49f, -3.6f, 5.59f, -4.41f, 2.93f, -4.5f }),
        new Shape("N2_10", "Columna central (arriba)", new float[] { -14.58f, -13.05f, -16.56f, -12.96f, -17.37f, -14.22f, -16.47f, -15.03f, -15.39f, -15.21f, -14.58f, -15.21f }),
        new Shape("N2_9", "Columna central (abajo)", new float[] { -14.58f, -10.52f, -16.47f, -10.61f, -17.37f, -12.32f, -16.47f, -12.86f, -15.57f, -12.95f, -14.85f, -12.5f, -14.58f, -11.6f }),
        new Shape("N2_10", "Columna derecha (arriba)", new float[] { -1.89f, -4.77f, -3.69f, -4.77f, -4.95f, -5.67f, -3.87f, -6.39f, -2.61f, -6.57f, -1.89f, -6.57f }),
        new Shape("N2_9", "Columna derecha (abajo)", new float[] { -1.89f, -6.47f, -3.87f, -6.47f, -4.86f, -7.42f, -3.87f, -8.18f, -2.61f, -8.36f, -1.89f, -8.36f }),
        new Shape("N2_10", "Techo", new float[] { -1.8f, 9.36f, -1.62f, 8.1f, -0.99f, 7.56f, 1.53f, 7.56f, 2.25f, 8.55f, 2.34f, 9.36f }),
    };

    [MenuItem("Degelo/Poner pinchos del final del Nivel 2")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Pinchos", "Sal del modo Play primero.", "OK"); return; }
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        GameObject root = GameObject.Find("Arte Nivel 2");
        if (root == null) { EditorUtility.DisplayDialog("Pinchos", "No encuentro 'Arte Nivel 2' en la escena.", "OK"); return; }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Pinchos del final del Nivel 2");
        foreach (Transform piece in root.transform)
        {
            Transform old = piece.Find(GroupName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        int done = 0;
        foreach (Shape s in Shapes)
        {
            Transform piece = root.transform.Find(s.piece);
            if (piece == null) { Debug.LogWarning($"Pinchos: falta la pieza {s.piece} ({s.name})."); continue; }
            Transform group = piece.Find(GroupName);
            if (group == null)
            {
                group = new GameObject(GroupName).transform;
                Undo.RegisterCreatedObjectUndo(group.gameObject, GroupName);
                group.SetParent(piece, false);
            }
            // En la capa Default: en "Escenario" el jugador los tomaría por suelo o pared
            var go = new GameObject("Pinchos " + s.name);
            go.transform.SetParent(group, false);
            var poly = go.AddComponent<PolygonCollider2D>();
            var points = new Vector2[s.xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(s.xy[i * 2], s.xy[i * 2 + 1]);
            poly.SetPath(0, points);
            poly.isTrigger = true;
            go.AddComponent<SpikeHazard>();
            done++;
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Pinchos", $"Puestos {done} de {Shapes.Length} grupos de pinchos.\n\nGuarda la escena con Ctrl+S.", "OK");
    }
}
