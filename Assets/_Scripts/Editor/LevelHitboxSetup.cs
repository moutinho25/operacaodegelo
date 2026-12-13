using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): pone las hitboxes del Nivel 1 siguiendo el hielo dibujado.
// Cada pieza (1_0, 2_0... dentro de "Arte Escenario 3") recibe un hijo "Hitboxes" con polígonos en coordenadas
// de la propia pieza: si se mueve la pieza, sus hitboxes van con ella.
// - Hielo: sólido, capa "Escenario". Un Composite Collider 2D en "Arte Escenario 3" une todas las piezas,
//   para que el jugador no se enganche en las juntas.
// - Pinchos: trigger con SpikeHazard (matan al tocarlos). Los dibujados en la pieza 1_0 (donde empieza el jugador) no llevan hitbox.
// - Carámbanos que cuelgan y gotas: solo dibujo, sin hitbox.
// Se puede usar las veces que haga falta: rehace las hitboxes desde cero. Ctrl+Z lo deshace.
// Menú: Degelo → Poner hitboxes del Nivel 1
public static class LevelHitboxSetup
{
    const string RootName = "Arte Escenario 3";
    const string GroupName = "Hitboxes";
    const string ReportPath = "Logs/HitboxesNivel1.txt";

    private struct Shape
    {
        public string piece, name; public bool spikes; public float[] xy;
        public Shape(string p, string n, bool s, float[] v) { piece = p; name = n; spikes = s; xy = v; }
    }

    // Puntos x, y en unidades locales de cada pieza.
    // 13/12: copiados de la escena (con los retoques a mano del usuario) y aplanados al crearlos con LevelHitboxFlatten.
    private static readonly Shape[] Shapes =
    {
        new Shape("1_0", "Pared, techo y repisa", false, new float[] { -4.7f, 5.41f, 4.5f, 5.41f, 4.478f, 4.815f, 4.153f, 4.317f, 3.144f, 4.359f, -0.37f, 4.437f, -0.94f, 3.69f, -1.46f, 2.93f, -2.14f, 2.29f, -2.46f, 1.53f, -2.35f, -0.39f, 2.289f, -0.369f, 3.154f, -0.391f, 3.115f, -1.238f, 1.26f, -1.31f, -2.62f, -1.31f, -3.46f, -2.35f, -3.86f, -3.07f, -3.86f, -4.75f, -4.7f, -5.39f }),
        new Shape("2_0", "Pared izquierda y techo", false, new float[] { -17.07f, -4.217f, -17.07f, 6.33f, -16.5f, 6.97f, -15.55f, 7.37f, -3.59f, 7.21f, -3.39f, 8.01f, -3.35f, 8.89f, -2.75f, 9.69f, -2.83f, 10.61f, -3.23f, 11.05f, -3.955f, 11.272f, -3.991f, 11.767f, -3.198f, 11.764f, -0.248f, 11.745f, 1.217f, 11.712f, 1.198f, 11.1f, -0.07f, 10.09f, -0.59f, 9.41f, -1.07f, 8.09f, -1.31f, 6.49f, -1.23f, 5.09f, -1.55f, 3.37f, -2.59f, 1.49f, -2.71f, 0.49f, -2.76f, -7.683f, -2.997f, -8.052f, -3.035f, -8.745f, -3.296f, -9.007f, -4.128f, -9.053f, -4.446f, -8.747f, -4.514f, -8.039f, -4.673f, -7.763f, -4.775f, -3.408f, -4.82f, -2.71f, -4.772f, -1.545f, -4.824f, 0.546f, -4.95f, 2.09f, -5.46f, 2.89f, -7.46f, 3.45f, -10.06f, 3.45f, -12.19f, 2.81f, -12.82f, 2.01f, -12.91f, -3.91f, -12.843f, -5.494f, -10.637f, -5.57f, -9.752f, -6.112f, -9.669f, -11.313f, 1.815f, -11.334f, 1.844f, -1.987f, 1.858f, -1.74f, 14.62f, -1.716f, 14.62f, -1.829f, 16.679f, -1.876f, 16.63f, -2.82f, 16.217f, -3.474f, 15.845f, -3.608f, 15.532f, -4.344f, 14.65f, -2.63f, 12.923f, -3.448f, 10.33f, -2.71f, 8.803f, -3.785f, 8.427f, -3.162f, 7.111f, -5.585f, 6.844f, -5.451f, 6.81f, -6.51f, 6.802f, -7.999f, 6.89f, -8.83f, 7.077f, -10.069f, 14.703f, -10.162f, 15.67f, -10.324f, 15.728f, -11.267f, 15.941f, -11.73f, 15.906f, -12.793f, 4.604f, -12.6f, 1.825f, -12.552f, 0.457f, -12.529f, 0.469f, -12.528f, -17.07f, -12.23f }),
        new Shape("2_0", "Pinchos techo (izq)", true, new float[] { -15.46f, 7.41f, -15.3f, 8.49f, -14.66f, 8.89f, -14.27f, 10.41f, -13.86f, 9.29f, -13.43f, 10.89f, -13.07f, 8.89f, -12.66f, 9.01f, -12.11f, 7.69f, -12.11f, 7.37f }),
        new Shape("2_0", "Pinchos techo (centro)", true, new float[] { -11.95f, 7.37f, -11.62f, 8.45f, -11.35f, 7.37f }),
        new Shape("2_0", "Pinchos techo (der)", true, new float[] { -10.27f, 7.37f, -9.79f, 8.77f, -9.27f, 8.17f, -8.51f, 8.77f, -8.19f, 9.81f, -7.54f, 9.09f, -6.87f, 9.81f, -6.43f, 9.97f, -5.66f, 9.57f, -5.43f, 7.85f, -4.87f, 8.37f, -4.22f, 9.37f, -4.03f, 7.29f }),
        new Shape("3_0", "Columna con repisas", false, new float[] { -5.82f, 12.76f, 5.74f, 12.76f, 4.62f, 10.64f, 0.38f, 10.8f, -1.02f, 10.04f, -1.34f, 9.04f, -1.9f, 8.88f, -1.66f, 8.28f, -1.7f, 6.96f, -1.353f, 5.526f, 1.232f, 5.492f, 2.058f, 5.48f, 2.067f, 3.541f, 2.057f, -9.249f, 2.082f, -10.93f, 3.856f, -10.946f, 3.956f, -10.935f, 4.26f, -10.939f, 4.258f, -11.302f, 1.16f, -11.292f, 0.646f, -10.482f, 0.144f, -9.64f, 0.158f, -8.03f, 0.26f, -5.64f, 0.361f, -3.476f, 0.444f, -2.048f, 0.3f, 2.68f, 0.06f, 2.88f, -3.3f, 3f, -3.86f, 4.04f, -3.86f, 4.76f, -2.94f, 5.76f, -2.86f, 6.76f, -3.14f, 7.64f, -3.9f, 8.16f, -4.5f, 9.04f, -5.02f, 10.84f, -5.82f, 11.68f }),
        new Shape("4_0", "Columna y plataforma", false, new float[] { -3.178f, 10.536f, -2.367f, 10.528f, 1.37f, 10.498f, 3.157f, 10.508f, 3.167f, 9.531f, 1.78f, 8.91f, 0.38f, 8.43f, -0.58f, 8.11f, -0.82f, 7.11f, -0.86f, 4.11f, -0.74f, 2.11f, -0.816f, 0.949f, -0.934f, -3.491f, -1.18f, -4.13f, -1.18f, -7.29f, -0.58f, -8.29f, -0.02f, -8.77f, -0.02f, -10.89f, -0.38f, -11.09f, -2.98f, -11.09f, -3.021f, -8.77f, -3.117f, -7.808f, -3.171f, -6.99f, -3.221f, -6.319f, -3.15f, 1.062f, -3.184f, 4.589f, -3.148f, 7.345f, -3.121f, 8.902f, -3.171f, 10.086f }),
        new Shape("4_0", "Pinchos 1", true, new float[] { -0.82f, 7.03f, 0.3f, 6.51f, -0.82f, 5.99f }),
        new Shape("4_0", "Pinchos 2", true, new float[] { -0.86f, 5.83f, -0.1f, 5.75f, 0.7f, 5.15f, 0.46f, 4.59f, 0.9f, 3.39f, 0.38f, 2.95f, -0.74f, 2.35f }),
        new Shape("4_0", "Pinchos 3", true, new float[] { -0.62f, 1.63f, 0.46f, 1.39f, 0.46f, 0.71f, -0.42f, -0.09f, 0.22f, -1.37f, 0.9f, -2.29f, 1.38f, -2.85f, 0.78f, -3.73f, -0.5f, -3.89f }),
        new Shape("4_0", "Pinchos 4", true, new float[] { -1.18f, -5.29f, 0.34f, -5.49f, 0.78f, -6.25f, -0.1f, -6.93f, -1.18f, -7.17f }),
        new Shape("4_0", "Pinchos 5", true, new float[] { -0.18f, -8.57f, 0.9f, -8.85f, 1.42f, -9.09f, 1.9f, -9.69f, 1.38f, -10.53f, -0.02f, -10.85f }),
        new Shape("5_0", "Pared derecha (arriba)", false, new float[] { -4.81f, 20.48f, 4.71f, 20.48f, 4.55f, 17.68f, 4.47f, 16.08f, 4.47f, -15.52f, 4.63f, -17.12f, 4.23f, -18.6f, 4.23f, -20.44f, 1.59f, -20.44f, -0.29f, -19.08f, 0.67f, -18.56f, 1.79f, -17.6f, 2.095f, -16.32f, 1.958f, -4.472f, 1.952f, -3.51f, 1.98f, -2.947f, 1.963f, -1.376f, 1.956f, -0.641f, 2.056f, 0.48f, 2.047f, 2.933f, 2.04f, 3.75f, 1.979f, 8.599f, 1.942f, 10.024f, 2.051f, 11.338f, 2.14f, 13.794f, 2.236f, 15.191f, 1.55f, 17.2f, 1.07f, 17.52f, 0.71f, 17.44f, 0.47f, 16.48f, -2.13f, 16.68f, -3.85f, 16.96f, -3.85f, 18.08f, -4.33f, 19.6f }),
        new Shape("5_0", "Pinchos repisa", true, new float[] { -0.13f, -18.92f, 0.47f, -18.16f, 0.87f, -17.48f, 1.35f, -16.68f, 1.47f, -17.52f, 1.71f, -17.6f, 0.67f, -18.52f }),
        new Shape("6_0", "Pared derecha (abajo)", false, new float[] { -0.01f, 14.78f, 3.11f, 16.18f, 3.19f, 13.38f, 3.27f, 11.38f, 4.11f, 9.58f, 4.11f, -11.02f, 4.35f, -14.22f, 4.63f, -16.14f, -4.306f, -16.14f, -4.347f, -14.868f, -4.35f, -14.56f, -4.299f, -12.66f, -3.546f, -12.555f, -0.169f, -12.571f, 0.438f, -11.244f, 0.662f, -10.139f, 1.765f, -9.395f, 1.878f, -8.477f, 1.84f, -6.972f, 1.838f, -4.201f, 1.838f, -3.859f, 1.827f, 10.796f, 1.23f, 12.26f, 0.63f, 13.58f }),
        new Shape("7_1", "Techo inferior y columna", false, new float[] { -11.705f, 9.409f, -1.478f, 9.19f, 11.04f, 10.08f, 11.048f, 9.739f, 11.027f, 8.101f, 11.027f, 5.12f, 10.88f, 2.72f, 10.88f, -0.08f, 10.917f, -1.88f, 10.92f, -2.88f, 10.982f, -3.578f, 11.024f, -3.917f, 11.061f, -5.355f, 10.963f, -6.48f, 11f, -7.68f, 10.76f, -10.32f, 8.48f, -10.32f, 7.64f, -9.88f, 7.68f, -8.48f, 7.92f, -7.6f, 8.8f, -7.48f, 8.8f, -4.96f, 6.96f, -4.48f, 6f, -3.6f, 5.4f, -2.92f, 5.88f, -2.6f, 8.04f, -2.6f, 8.08f, -2.08f, 8.04f, 2.52f, 7.84f, 3.12f, 7.84f, 5.52f, 7.2f, 6.64f, 6.6f, 7.56f, 5.6f, 8f, 3.6f, 8.4f, 0.6f, 8.4f, -0.8f, 7.84f, -2f, 7.64f, -3.2f, 7.72f, -10f, 8.12f, -11.52f, 8.92f }),
        new Shape("8_0", "Columna y repisa final", false, new float[] { -2.62f, 9.97f, -1.7f, 10.21f, 1.1f, 10.25f, 2.82f, 10.05f, 2.7f, 9.25f, 2.1f, 8.69f, 1.3f, 8.13f, -0.26f, 7.73f, -0.54f, 6.85f, -0.5f, -1.75f, -0.42f, -3.148f, 2.152f, -3.181f, 2.94f, -3.19f, 2.94f, -7.27f, 3.22f, -10.23f, -3.18f, -10.23f, -3.34f, -8.27f, -3.34f, -5.95f, -2.9f, -4.27f, -2.74f, -1.87f, -2.74f, 5.73f, -2.58f, 7.33f, -2.5f, 9.73f }),
        // 13/12: pieza 11 (formas en LevelPiece11Setup; si no existe 11_0 en la escena, se salta)
        new Shape("11_0", "Pared izquierda (abajo)", false, LevelPiece11Setup.Solid),
        new Shape("11_0", "Pinchos repisa gris", true, LevelPiece11Setup.Spikes),
        // 13/12: pieza 12 (formas en LevelPiece12Setup)
        new Shape("12_0", "Columnas y base", false, LevelPiece12Setup.Solid),
        new Shape("12_0", "Pinchos del foso", true, LevelPiece12Setup.Spikes),
    };

    [MenuItem("Degelo/Poner hitboxes del Nivel 1")]
    private static void Setup()
    {
        StringBuilder report = new StringBuilder();
        GameObject root = GameObject.Find(RootName);
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (EditorApplication.isPlaying || root == null || solidLayer < 0)
        {
            Finish(report.AppendLine($"NO HECHO: en Play={EditorApplication.isPlaying}, objeto={root != null}, capa Escenario={solidLayer}"));
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Poner hitboxes del Nivel 1");

        // Quitar las hitboxes de una pasada anterior
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == GroupName) Undo.DestroyObjectImmediate(t.gameObject);

        // Colliders de prueba que ya hubiera dentro del arte (sólidos o DeathZone): se apagan (no se borran)
        foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (c is CompositeCollider2D) continue;
            report.AppendLine($"Ya estaba: {PathOf(c.transform)} {c.GetType().Name} trigger={c.isTrigger} activo={c.enabled} {Describe(c.bounds)}");
            if (!c.enabled) continue;
            Undo.RecordObject(c, "Apagar collider de prueba");
            c.enabled = false;
            report.AppendLine("  -> apagado (lo sustituyen las hitboxes nuevas)");
        }

        // El composite usa la capa y el Rigidbody2D de su propio objeto
        Undo.RecordObject(root, "Capa Escenario");
        root.layer = solidLayer;
        Rigidbody2D body = root.GetComponent<Rigidbody2D>();
        if (body == null) body = Undo.AddComponent<Rigidbody2D>(root);
        Undo.RecordObject(body, "Rigidbody estático");
        body.bodyType = RigidbodyType2D.Static;
        CompositeCollider2D composite = root.GetComponent<CompositeCollider2D>();
        if (composite == null) composite = Undo.AddComponent<CompositeCollider2D>(root);
        Undo.RecordObject(composite, "Composite");
        // Polygons (relleno), no Outlines: un contorno hueco deja al jugador atascado dentro si lo atraviesa un poco
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        foreach (Shape s in Shapes)
        {
            Transform piece = root.transform.Find(s.piece);
            if (piece == null) { report.AppendLine($"FALTA la pieza {s.piece} ({s.name})"); continue; }

            if (!groups.TryGetValue(s.piece, out Transform group))
            {
                GameObject g = new GameObject(GroupName);
                Undo.RegisterCreatedObjectUndo(g, "Hitboxes");
                g.transform.SetParent(piece, false);
                g.layer = solidLayer;
                groups[s.piece] = group = g.transform;
            }

            GameObject go = new GameObject(s.name);
            Undo.RegisterCreatedObjectUndo(go, "Hitbox");
            go.transform.SetParent(group, false);

            Vector2[] points = new Vector2[s.xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(s.xy[i * 2], s.xy[i * 2 + 1]);

            // Suelos aplanados (un solo tramo horizontal; ver LevelHitboxFlatten)
            var list = new List<Vector2>(points);
            LevelHitboxFlatten.Apply(s.piece, s.name, list, null);
            points = list.ToArray();

            PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
            poly.pathCount = 1;
            poly.SetPath(0, points);

            if (s.spikes)
            {
                // En Default: en la capa "Escenario" el jugador los tomaría por suelo o pared
                go.layer = 0;
                poly.isTrigger = true;
                go.AddComponent<SpikeHazard>();
            }
            else
            {
                go.layer = solidLayer;
                poly.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
        }

        composite.GenerateGeometry();
        Physics2D.SyncTransforms();
        report.AppendLine($"HECHO: {Shapes.Length} hitboxes en {groups.Count} piezas. Composite: {composite.pathCount} contornos, {composite.pointCount} puntos, {Describe(composite.bounds)}");

        // Comprobaciones
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        BoxCollider2D box = player != null ? player.GetComponent<BoxCollider2D>() : null;
        if (box != null) report.AppendLine($"Jugador: {Describe(box.bounds)}, solidLayers={player.solidLayers.value}");
        foreach (Collider2D c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude))
        {
            if (c == box || c.transform.IsChildOf(root.transform) || !c.enabled) continue;
            if (composite.bounds.Intersects(c.bounds))
            {
                SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
                report.AppendLine($"Fuera del arte pero en la zona del nivel: {PathOf(c.transform)} trigger={c.isTrigger} visible={sr != null && sr.enabled} {Describe(c.bounds)}");
            }
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Finish(report);
    }

    private static void Finish(StringBuilder report)
    {
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log("Hitboxes del Nivel 1:\n" + report);
    }

    private static string Describe(Bounds b) =>
        $"x {b.min.x:0.00}..{b.max.x:0.00}, y {b.min.y:0.00}..{b.max.y:0.00}";

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}
